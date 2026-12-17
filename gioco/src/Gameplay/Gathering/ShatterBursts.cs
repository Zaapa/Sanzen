using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Models;
using Sanzen.World;
using CoreVector2 = System.Numerics.Vector2;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay.Gathering;

/// <summary>
/// Le schegge e la polvere di un distruttibile che si rompe (SNZ-244). Ascolta <see cref="GatheringBoard.Broken"/>, che ogni PC sente quando
/// l'ospite toglie il segno a tutti: nessun messaggio in più, e le vede chi ha costruito quel luogo, anche chi non l'ha colpito. Quanti pezzi,
/// quanto durano, a che forza schizzano e quanto sono grandi lo dice la voce di <c>raccolta.json</c> (<see cref="ShatterDef"/>); i colori
/// vengono dal modello intero dell'oggetto (<see cref="ModelColors"/>), letti una volta quando il posto si costruisce; come volano, la
/// scena. I pezzi stanno in due sciami fatti una volta (<see cref="ShardSwarm"/>): rompere non crea memoria.
/// </summary>
public partial class ShatterBursts : Node3D
{
    public const string NodeName = "ShatterBursts";

    public const string Scene = "res://scenes/visual/shatter_bits.tscn";

    private static readonly double[] WholeCell = [-0.5, 0, -0.5, 0.5, 1, 0.5];

    private readonly Dictionary<(PieceId Piece, int Most), Palette> _palettes = [];
    private ShardSwarm _shards = null!;
    private ShardSwarm _dust = null!;

    /// <summary>La polvere, in metri di lato.</summary>
    [Export]
    public float DustSize { get; set; }

    /// <summary>Quanto la polvere è più chiara del colore medio del modello, da 0 a 1.</summary>
    [Export]
    public float DustLighten { get; set; }

    /// <summary>A che parte della forza dei pezzi va la polvere.</summary>
    [Export]
    public float DustSpeedShare { get; set; }

    /// <summary>Che parte del tempo dei pezzi dura la polvere.</summary>
    [Export]
    public float DustSecondsShare { get; set; }

    /// <summary>Il colore di un modello di cui non si leggono i colori.</summary>
    [Export]
    public Color Fallback { get; set; }

    /// <summary>I posti e i segni di questo PC; senza, non ascolta niente (la preparazione di un luogo).</summary>
    public GatheringBoard? Board { get; set; }

    /// <summary>I dati: i pezzi e le loro scatole.</summary>
    public ContentDb? Content { get; set; }

    /// <summary>Quante rotture ha mostrato.</summary>
    public int Bursts { get; private set; }

    /// <summary>La chiave dell'ultima rottura mostrata.</summary>
    public string LastKey { get; private set; } = string.Empty;

    public ShardSwarm Shards => GetNode<ShardSwarm>("Shards");

    public ShardSwarm Dust => GetNode<ShardSwarm>("Dust");

    public override void _Ready()
    {
        (_shards, _dust) = (Shards, Dust);
    }

    public override void _EnterTree()
    {
        if (Board is { } board)
        {
            board.Changed += Prepare;
            board.Broken += OnBroken;
        }
    }

    public override void _ExitTree()
    {
        if (Board is { } board)
        {
            board.Changed -= Prepare;
            board.Broken -= OnBroken;
        }
    }

    /// <summary>I colori del modello di <paramref name="look"/>, come li prendono i pezzi; <c>null</c> se non si rompe con un effetto.</summary>
    public IReadOnlyList<Color>? ColorsOf(GatheringLook look) =>
        look?.Definition is { Shatter: { } shatter } definition && PaletteOf(definition.Piece, shatter.Colors) is { } palette ? palette.Colors : null;

    /// <summary>Il distruttibile <paramref name="look"/> si rompe qui: i pezzi e la polvere dal suo volume.</summary>
    public void Burst(GatheringLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (look.Definition is not { Shatter: { } shatter } definition || PaletteOf(definition.Piece, shatter.Colors) is not { } palette)
        {
            return;
        }

        Bursts++;
        LastKey = look.Key;
        var box = Content is { } content && content.Pieces.TryGet(definition.Piece, out var piece) && piece.Boxes is { Count: > 0 } boxes ? boxes[0] : WholeCell;
        var shape = look.GlobalTransform;
        var ground = look.GlobalPosition.Y;
        var center = shape * new Vector3((float)(box[0] + box[3]) / 2f, (float)(box[1] + box[4]) / 2f, (float)(box[2] + box[5]) / 2f);
        var (speed, seconds) = ((float)shatter.Speed, (float)shatter.Seconds);
        var size = new Vector3((float)shatter.Size[0], (float)shatter.Size[1], (float)shatter.Size[2]);
        for (var left = Mathf.RoundToInt(shatter.Pieces * _shards.Share); left > 0; left--)
        {
            var at = shape * Inside(box, _shards, 0f);
            var away = Away(at, center, _shards);
            var velocity = (away * (speed * (0.6f + (0.4f * _shards.Dice())))) + (Vector3.Up * (speed * (0.75f + (0.25f * _shards.Dice()))));
            _shards.Emit(at, velocity, ground, size * (0.85f + (0.15f * _shards.Dice())), palette.Pick(_shards.Dice()), seconds * (0.85f + (0.15f * _shards.Dice())));
        }

        var dust = Vector3.One * DustSize;
        for (var left = Mathf.RoundToInt(shatter.Dust * _dust.Share); left > 0; left--)
        {
            var at = shape * Inside(box, _dust, 0.5f);
            var away = Away(at, center, _dust);
            var velocity = (away * (speed * DustSpeedShare * (0.6f + (0.4f * _dust.Dice())))) + (Vector3.Up * (speed * DustSpeedShare * 0.5f * (1f + _dust.Dice())));
            _dust.Emit(at, velocity, ground, dust * (0.8f + (0.2f * _dust.Dice())), palette.Dust, seconds * DustSecondsShare * (0.85f + (0.15f * _dust.Dice())));
        }
    }

    /// <summary>Per la preparazione di un luogo: un pezzo e un cubetto di polvere fermi, così il primo disegno non è mentre si gioca.</summary>
    public void ShowSample()
    {
        Shards.ShowSample(Fallback);
        Dust.ShowSample(Fallback);
    }

    // Un posto si costruisce: i suoi colori si leggono adesso, sotto «Caricamento…», e non quando si rompe.
    private void Prepare(string key)
    {
        if (Board?.Looks.GetValueOrDefault(key) is { Definition: { Shatter: { } shatter } definition })
        {
            PaletteOf(definition.Piece, shatter.Colors);
        }
    }

    private void OnBroken(string key)
    {
        if (IsInsideTree() && Board?.Looks.GetValueOrDefault(key) is { } look && IsInstanceValid(look) && look.IsInsideTree())
        {
            Burst(look);
        }
    }

    // Un punto a caso nella scatola, dal basso: from 0 tutta l'altezza, 0.5 solo la metà di sotto.
    private static Vector3 Inside(IReadOnlyList<double> box, ShardSwarm dice, float from)
    {
        var (x, y, z) = ((dice.Dice() + 1f) / 2f, (dice.Dice() + 1f) / 2f * (1f - from), (dice.Dice() + 1f) / 2f);
        return new Vector3(
            Mathf.Lerp((float)box[0], (float)box[3], x), Mathf.Lerp((float)box[1], (float)box[4], y), Mathf.Lerp((float)box[2], (float)box[5], z));
    }

    // Fuori dal mezzo dell'oggetto, in piano; dal mezzo esatto, in un verso a caso.
    private static Vector3 Away(Vector3 at, Vector3 center, ShardSwarm dice)
    {
        var away = new Vector3(at.X - center.X, 0f, at.Z - center.Z);
        if (away.IsZeroApprox())
        {
            away = new Vector3(dice.Dice(), 0f, dice.Dice());
        }

        return away.IsZeroApprox() ? Vector3.Forward : away.Normalized();
    }

    private Palette? PaletteOf(PieceId id, int most)
    {
        if (_palettes.TryGetValue((id, most), out var known))
        {
            return known;
        }

        if (Content is not { } content || !content.Pieces.TryGet(id, out var piece) || PieceLook.Of(piece) is not { } look)
        {
            return null;
        }

        var colors = ModelColors.Measure(Surfaces(look), most);
        var palette = colors is null ? Palette.Single(Fallback) : Palette.Of(colors, DustLighten);
        if (colors is null)
        {
            GD.PushWarning($"[Sanzen] rotture: del modello di {id.Value} non si leggono i colori");
        }

        _palettes[(id, most)] = palette;
        return palette;
    }

    // Le superfici del pezzo come le disegna il motore, con la loro texture.
    private static List<PaintedSurface> Surfaces(PieceLook look)
    {
        var surfaces = new List<PaintedSurface>();
        if (look.Mesh is { } mesh)
        {
            AddSurfaces(mesh, null, surfaces);
            return surfaces;
        }

        var root = GameScenes.Instantiate<Node3D>(look.Scene);
        foreach (var node in root.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            if (node is MeshInstance3D { Mesh: { } own } instance)
            {
                AddSurfaces(own, instance, surfaces);
            }
        }

        root.Free();
        return surfaces;
    }

    private static void AddSurfaces(Mesh mesh, MeshInstance3D? instance, List<PaintedSurface> surfaces)
    {
        for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
        {
            var material = instance?.GetActiveMaterial(surface) ?? mesh.SurfaceGetMaterial(surface);
            if (material is not BaseMaterial3D { AlbedoTexture: { } texture } || Pixels(texture) is not { } image)
            {
                continue;
            }

            using var arrays = mesh.SurfaceGetArrays(surface);
            var corners = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uvs = arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if (uvs.Length != corners.Length)
            {
                continue;
            }

            surfaces.Add(new PaintedSurface(
                image,
                Array.ConvertAll(corners, corner => new CoreVector3(corner.X, corner.Y, corner.Z)),
                Array.ConvertAll(uvs, uv => new CoreVector2(uv.X, uv.Y)),
                indices));
        }
    }

    private static RgbaImage? Pixels(Texture2D texture)
    {
        using var image = texture.GetImage();
        if (image is null || image.IsEmpty())
        {
            return null;
        }

        if (image.IsCompressed())
        {
            image.Decompress();
        }

        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        return new RgbaImage(image.GetWidth(), image.GetHeight(), image.GetData());
    }

    // I colori dei pezzi, con le loro parti sommate per sceglierne uno senza creare memoria, e quello della polvere.
    private sealed class Palette
    {
        private Palette(Color[] colors, float[] upTo, Color dust) => (Colors, UpTo, Dust) = (colors, upTo, dust);

        public Color[] Colors { get; }

        public float[] UpTo { get; }

        public Color Dust { get; }

        public static Palette Single(Color color) => new([color], [1f], color);

        public static Palette Of(ModelColors colors, float lighten)
        {
            var count = colors.Main.Count;
            var (shown, upTo, sum) = (new Color[count], new float[count], 0f);
            for (var index = 0; index < count; index++)
            {
                var color = colors.Main[index];
                shown[index] = Color.Color8(color.R, color.G, color.B);
                upTo[index] = sum += (float)color.Share;
            }

            var mean = Color.Color8(colors.Mean.R, colors.Mean.G, colors.Mean.B);
            return new Palette(shown, upTo, mean.Lerp(Godot.Colors.White, lighten));
        }

        // Un colore a caso, con la sua parte: dice fra −1 e 1.
        public Color Pick(float dice)
        {
            var at = (dice + 1f) / 2f * UpTo[^1];
            for (var index = 0; index < UpTo.Length; index++)
            {
                if (at <= UpTo[index])
                {
                    return Colors[index];
                }
            }

            return Colors[^1];
        }
    }
}
