using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// L'icona di un modello (SNZ-199, ARCHITETTURA §7.4, «Le icone degli oggetti»), senza motore e senza finestra: i
/// triangoli del modello a riposo (<see cref="ModelMeshBuilder"/>) visti di tre quarti da davanti a destra e
/// dall'alto, in proiezione ortogonale, con la stessa luce per tutti; il modello riempie il riquadro, il fondo è
/// trasparente e un contorno scuro di un pixel lo stacca da ogni fondo. Le texture si leggono al texel più vicino,
/// come nel gioco. Gli stessi triangoli e le stesse texture danno sempre gli stessi pixel.
/// </summary>
public static class IconRenderer
{
    /// <summary>I pixel di una cella dell'inventario: un oggetto di 2 × 1 celle ha un'icona di 128 × 64.</summary>
    public const int PixelsPerCell = 64;

    /// <summary>Lo spazio fra il modello e il bordo, in pixel: il contorno ci sta dentro.</summary>
    public const int Margin = 3;

    /// <summary>Il colore del contorno, RGBA.</summary>
    public static readonly IReadOnlyList<byte> OutlineColor = [0x1a, 0x14, 0x10, 0xff];

    // La camera: girata di 45° verso destra (+X) e alzata di 30°, guarda il davanti del modello (−Z).
    private const float YawDegrees = 45;
    private const float PitchDegrees = 30;

    // La luce, da sopra e da sinistra: il sopra è il più chiaro, la faccia a destra dell'icona la più scura. Il modello
    // guarda −Z, e di tre quarti il suo davanti sta a destra dell'icona e il suo fianco destro (+X) a sinistra.
    private const float Ambient = 0.5f;
    private const float Diffuse = 0.5f;
    private static readonly Vector3 TowardLight = Vector3.Normalize(new Vector3(0.55f, 1f, -0.25f));

    // Un texel con meno di metà opacità non si disegna, come il taglio dell'alfa nel gioco.
    private const byte OpaqueFrom = 128;

    private static readonly Vector3 TowardCamera = Vector3.Normalize(new Vector3(
        MathF.Sin(float.DegreesToRadians(YawDegrees)) * MathF.Cos(float.DegreesToRadians(PitchDegrees)),
        MathF.Sin(float.DegreesToRadians(PitchDegrees)),
        -MathF.Cos(float.DegreesToRadians(YawDegrees)) * MathF.Cos(float.DegreesToRadians(PitchDegrees))));

    private static readonly Vector3 ScreenRight = Vector3.Normalize(Vector3.Cross(-TowardCamera, Vector3.UnitY));
    private static readonly Vector3 ScreenUp = Vector3.Cross(ScreenRight, -TowardCamera);

    /// <param name="model">Il modello, a riposo.</param>
    /// <param name="textures">Le texture del modello, nell'ordine di <see cref="BlockModel.Textures"/>.</param>
    /// <param name="cellsWide">Le celle in larghezza.</param>
    /// <param name="cellsHigh">Le celle in altezza.</param>
    public static RgbaImage Render(BlockModel model, IReadOnlyList<RgbaImage> textures, int cellsWide, int cellsHigh)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(textures);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellsWide);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellsHigh);
        var image = new RgbaImage(cellsWide * PixelsPerCell, cellsHigh * PixelsPerCell);
        var surfaces = ModelMeshBuilder.Build(model);
        if (!surfaces.Any(surface => surface.Positions.Count > 0))
        {
            return image;
        }

        var frame = Frame.Fit(surfaces, image.Width, image.Height);
        var depth = new float[image.Width * image.Height];
        Array.Fill(depth, float.PositiveInfinity);
        foreach (var surface in surfaces)
        {
            var texture = textures[surface.Texture];
            for (var index = 0; index + 2 < surface.Indices.Count; index += 3)
            {
                DrawTriangle(image, depth, frame, surface, texture, index);
            }
        }

        return WithOutline(image);
    }

    private static void DrawTriangle(RgbaImage image, float[] depth, Frame frame, ModelSurface surface, RgbaImage texture, int first)
    {
        int a = surface.Indices[first], b = surface.Indices[first + 1], c = surface.Indices[first + 2];
        var normal = surface.Normals[a];
        if (Vector3.Dot(normal, TowardCamera) <= 1e-4f)
        {
            return;
        }

        var shade = Ambient + (Diffuse * MathF.Max(0, Vector3.Dot(normal, TowardLight)));
        Vector3 pa = frame.ToPixel(surface.Positions[a]), pb = frame.ToPixel(surface.Positions[b]), pc = frame.ToPixel(surface.Positions[c]);
        var area = Edge(pa, pb, pc);
        if (MathF.Abs(area) < 1e-6f)
        {
            return;
        }

        Vector2 ua = surface.Uvs[a], ub = surface.Uvs[b], uc = surface.Uvs[c];
        var low = Vector2.Min(ua, Vector2.Min(ub, uc));
        var high = Vector2.Max(ua, Vector2.Max(ub, uc));
        int texelLeft = (int)MathF.Round(low.X * texture.Width), texelRight = Math.Max(texelLeft, (int)MathF.Round(high.X * texture.Width) - 1);
        int texelTop = (int)MathF.Round(low.Y * texture.Height), texelBottom = Math.Max(texelTop, (int)MathF.Round(high.Y * texture.Height) - 1);

        var left = Math.Max(0, (int)MathF.Floor(MathF.Min(pa.X, MathF.Min(pb.X, pc.X))));
        var right = Math.Min(image.Width - 1, (int)MathF.Ceiling(MathF.Max(pa.X, MathF.Max(pb.X, pc.X))));
        var top = Math.Max(0, (int)MathF.Floor(MathF.Min(pa.Y, MathF.Min(pb.Y, pc.Y))));
        var bottom = Math.Min(image.Height - 1, (int)MathF.Ceiling(MathF.Max(pa.Y, MathF.Max(pb.Y, pc.Y))));
        for (var y = top; y <= bottom; y++)
        {
            for (var x = left; x <= right; x++)
            {
                var point = new Vector3(x + 0.5f, y + 0.5f, 0);
                float wa = Edge(pb, pc, point) / area, wb = Edge(pc, pa, point) / area, wc = Edge(pa, pb, point) / area;
                if (wa < -1e-5f || wb < -1e-5f || wc < -1e-5f)
                {
                    continue;
                }

                var distance = (wa * pa.Z) + (wb * pb.Z) + (wc * pc.Z);
                var at = (y * image.Width) + x;
                if (distance >= depth[at])
                {
                    continue;
                }

                var uv = (wa * ua) + (wb * ub) + (wc * uc);
                var texelX = Math.Clamp((int)MathF.Floor(uv.X * texture.Width), texelLeft, texelRight);
                var texelY = Math.Clamp((int)MathF.Floor(uv.Y * texture.Height), texelTop, texelBottom);
                var color = texture.At(Math.Clamp(texelX, 0, texture.Width - 1), Math.Clamp(texelY, 0, texture.Height - 1));
                if (color[3] < OpaqueFrom)
                {
                    continue;
                }

                depth[at] = distance;
                var pixel = image.Pixels.AsSpan(at * 4, 4);
                for (var channel = 0; channel < 3; channel++)
                {
                    pixel[channel] = (byte)Math.Clamp((int)MathF.Round(color[channel] * shade), 0, 255);
                }

                pixel[3] = byte.MaxValue;
            }
        }
    }

    // Il doppio dell'area del triangolo a, b, p sul piano dello schermo, col segno.
    private static float Edge(Vector3 a, Vector3 b, Vector3 p) => ((b.X - a.X) * (p.Y - a.Y)) - ((b.Y - a.Y) * (p.X - a.X));

    // Ogni pixel trasparente che tocca il modello, anche d'angolo, diventa contorno.
    private static RgbaImage WithOutline(RgbaImage image)
    {
        var outlined = new RgbaImage(image.Width, image.Height, (byte[])image.Pixels.Clone());
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                if (image.At(x, y)[3] == 0 && TouchesModel(image, x, y))
                {
                    for (var channel = 0; channel < 4; channel++)
                    {
                        outlined.Pixels[(((y * image.Width) + x) * 4) + channel] = OutlineColor[channel];
                    }
                }
            }
        }

        return outlined;
    }

    private static bool TouchesModel(RgbaImage image, int x, int y)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < image.Width && ny < image.Height && image.At(nx, ny)[3] != 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Dove va il modello: il riquadro dei suoi punti visti dalla camera, ingrandito fino a toccare il margine.
    private readonly record struct Frame(Vector2 Center, float Scale, Vector2 ImageCenter)
    {
        public static Frame Fit(IReadOnlyList<ModelSurface> surfaces, int width, int height)
        {
            var low = new Vector2(float.PositiveInfinity);
            var high = new Vector2(float.NegativeInfinity);
            foreach (var position in surfaces.SelectMany(surface => surface.Positions))
            {
                var onScreen = new Vector2(Vector3.Dot(position, ScreenRight), Vector3.Dot(position, ScreenUp));
                low = Vector2.Min(low, onScreen);
                high = Vector2.Max(high, onScreen);
            }

            var size = Vector2.Max(high - low, new Vector2(1e-6f));
            var scale = MathF.Min((width - (2 * Margin)) / size.X, (height - (2 * Margin)) / size.Y);
            return new Frame((low + high) / 2, scale, new Vector2(width / 2f, height / 2f));
        }

        // In pixel, con y in giù; z è la distanza dalla camera, che cresce allontanandosi.
        public Vector3 ToPixel(Vector3 position) => new(
            ImageCenter.X + ((Vector3.Dot(position, ScreenRight) - Center.X) * Scale),
            ImageCenter.Y - ((Vector3.Dot(position, ScreenUp) - Center.Y) * Scale),
            -Vector3.Dot(position, TowardCamera));
    }
}
