using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Levels;

namespace Sanzen.World;

/// <summary>
/// Le copie di un pezzo in un blocco di celle di un luogo, disegnate insieme (SNZ-108): è il blocco a uscire di vista, o a stare
/// troppo lontano. Quelle che si diradano calano con la distanza visibile della grafica, e tornano subito alzandola: le copie
/// sparse sono già in ordine sparso.
/// </summary>
public partial class PieceBlock : MultiMeshInstance3D
{
    // Tre righe di quattro numeri per copia: la trasformazione, come la vuole MultiMesh.Buffer.
    private const int Numbers = 12;

    private PlacedPiece[] _placed = [];

    // Le copie nascoste da Show: il motore senza finestra non tiene le trasformazioni della MultiMesh, e le prove le leggono da qui.
    private readonly HashSet<int> _hidden = [];

    public PieceDef Piece { get; private init; } = null!;

    public int Copies { get; private init; }

    /// <summary>
    /// Il riquadro delle copie, nel blocco (SNZ-266): quello che il motore calcola per la <c>MultiMesh</c>, che senza finestra non c'è. Lo
    /// usano le prove che stimano che cosa entra nel campo della camera.
    /// </summary>
    public Aabb Bounds { get; private init; }

    public static PieceBlock Create(PieceLook look, PieceDef piece, IReadOnlyList<PlacedPiece> copies)
    {
        var buffer = new float[copies.Count * Numbers];
        var each = look.Mesh!.GetAabb();
        Aabb? bounds = null;
        for (var index = 0; index < copies.Count; index++)
        {
            var transform = LevelPlace.TransformOf(copies[index]);
            Write(transform, buffer, index * Numbers);
            var box = transform * each;
            bounds = bounds is { } before ? before.Merge(box) : box;
        }

        return new PieceBlock
        {
            _placed = [.. copies],
            Piece = piece,
            Copies = copies.Count,
            Bounds = bounds ?? default,
            Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = look.Mesh, InstanceCount = copies.Count, Buffer = buffer },
            MaterialOverride = look.MaterialOverride,
            ExtraCullMargin = look.ExtraCullMargin,
            CastShadow = piece.CastsShadow ? ShadowCastingSetting.On : ShadowCastingSetting.Off,
        };
    }

    /// <summary>Che cosa manca perché le copie si vedano, o <c>null</c> se c'è tutto.</summary>
    public string? Missing()
    {
        if (Multimesh is not { Mesh: { } mesh } copies || copies.InstanceCount != Copies || Copies == 0 || (copies.VisibleInstanceCount == 0 && Piece.LowShare != 0))
        {
            return $"{Multimesh?.InstanceCount ?? 0} copie su {Copies}, visibili {Multimesh?.VisibleInstanceCount ?? 0}";
        }

        if (mesh.GetSurfaceCount() == 0 || mesh.GetAabb().Size.Length() < 0.1f)
        {
            return "la mesh è vuota";
        }

        var materials = MaterialOverride is { } one ? [one] : Enumerable.Range(0, mesh.GetSurfaceCount()).Select(mesh.SurfaceGetMaterial);
        foreach (var material in materials)
        {
            if (material is ShaderMaterial moving ? moving.Shader is not { } shader || shader.GetShaderUniformList().Count == 0 || moving.GetShaderParameter("colori").AsGodotObject() is not Texture2D
                : material is not BaseMaterial3D { AlbedoTexture: not null, AlbedoColor.A: 1f })
            {
                return "un materiale manca, non ha la texture, è trasparente o il suo shader non si compila";
            }
        }

        return IsVisibleInTree() ? null : "il nodo è nascosto";
    }

    /// <summary>
    /// Nasconde la copia <paramref name="placed"/>, o la rimette al suo posto (<paramref name="shown"/>): il lavoro a mano (SNZ-334) mette al suo
    /// posto una copia che si muove. Falso se il blocco non ha quella copia.
    /// </summary>
    public bool Show(PlacedPiece placed, bool shown)
    {
        var index = Array.IndexOf(_placed, placed);
        if (index < 0)
        {
            return false;
        }

        Multimesh.SetInstanceTransform(index, shown ? LevelPlace.TransformOf(placed) : new Transform3D(new Basis(Vector3.Zero, Vector3.Zero, Vector3.Zero), LevelPlace.TransformOf(placed).Origin));
        _ = shown ? _hidden.Remove(index) : _hidden.Add(index);
        return true;
    }

    /// <summary>Se la copia <paramref name="placed"/> si vede (<see cref="Show"/>); <c>null</c> se il blocco non ha quella copia.</summary>
    public bool? IsShown(PlacedPiece placed)
    {
        var index = Array.IndexOf(_placed, placed);
        return index < 0 ? null : !_hidden.Contains(index);
    }

    public override void _Ready()
    {
        // La distanza si misura dal mezzo del blocco: l'ultima copia deve sparire oltre quella voluta, non prima.
        if (Piece.VisibleTo is { } metres)
        {
            VisibilityRangeEnd = (float)metres + (GetAabb().Size.Length() / 2f);
        }

        if (Piece.LowShare is not null)
        {
            GraphicsOptions.Changed += Thin;
            Thin();
        }
    }

    public override void _ExitTree() => GraphicsOptions.Changed -= Thin;

    // LowShare con la distanza corta (Bassa), tre quarti con la media, tutte con la lunga (Alta).
    private void Thin()
    {
        var share = GraphicsOptions.Values?.ViewDistance switch
        {
            Core.Data.Graphics.ViewDistance.Short => (float)Piece.LowShare!,
            Core.Data.Graphics.ViewDistance.Medium => 0.75f,
            _ => 1f,
        };
        Multimesh.VisibleInstanceCount = Mathf.CeilToInt(Copies * share);
    }

    private static void Write(Transform3D at, float[] buffer, int start)
    {
        for (var row = 0; row < 3; row++)
        {
            buffer[start + (row * 4)] = at.Basis.Column0[row];
            buffer[start + (row * 4) + 1] = at.Basis.Column1[row];
            buffer[start + (row * 4) + 2] = at.Basis.Column2[row];
            buffer[start + (row * 4) + 3] = at.Origin[row];
        }
    }
}
