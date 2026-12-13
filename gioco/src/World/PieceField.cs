using System.Linq;
using Godot;
using Sanzen.Boot;

namespace Sanzen.World;

/// <summary>
/// Tante copie di un pezzo d'ambiente disegnate insieme, senza collisione (SNZ-6): il terreno, i muri e l'erba alta della
/// piazza campione, che è ancora una scena. I luoghi scritti nei <c>.livello</c> usano <see cref="PieceBlock"/>. Con <see cref="ThinWithGraphics"/> le copie calano
/// con la distanza visibile della grafica, e si riempiono di nuovo subito alzandola: l'ordine di <see cref="Places"/> è
/// sparso, quindi si diradano dappertutto.
/// </summary>
public partial class PieceField : MultiMeshInstance3D
{
    /// <summary>Il modello, un <c>amb_*.bbmodel</c> con un gruppo solo.</summary>
    [Export]
    public PackedScene Model { get; set; } = null!;

    /// <summary>
    /// Dove sta ogni copia: x, y, z in metri e il giro attorno a y in gradi. Nella scena si scrive
    /// <c>PackedVector4Array(…)</c>: scritta <c>Array[Vector4]([…])</c> il progetto la legge lo stesso, ma
    /// l'esportazione la perde, e nel gioco esportato non resta nessuna copia (SNZ-6).
    /// </summary>
    [Export]
    public Vector4[] Places { get; set; } = [];

    [Export]
    public bool ThinWithGraphics { get; set; }

    /// <summary>La parte che resta con la distanza corta (Bassa), da 0 a 1: ciò che è solo di contorno può sparire.</summary>
    [Export]
    public float LowShare { get; set; } = 0.5f;

    /// <summary>Che cosa manca perché le copie si vedano, o <c>null</c> se c'è tutto.</summary>
    public string? Missing()
    {
        if (Places.Length == 0)
        {
            return "nessun posto";
        }

        if (Multimesh is not { Mesh: { } mesh } copies || copies.InstanceCount != Places.Length || (copies.VisibleInstanceCount == 0 && LowShare > 0f))
        {
            return $"{Multimesh?.InstanceCount ?? 0} copie per {Places.Length} posti, visibili {Multimesh?.VisibleInstanceCount ?? 0}";
        }

        if (mesh.GetSurfaceCount() == 0 || mesh.GetAabb().Size.Length() < 0.1f)
        {
            return "la mesh è vuota";
        }

        if (MaterialOverride is null && Enumerable.Range(0, mesh.GetSurfaceCount()).Any(index => mesh.SurfaceGetMaterial(index) is not BaseMaterial3D { AlbedoTexture: not null, AlbedoColor.A: 1f }))
        {
            return "un materiale manca, non ha la texture o è trasparente";
        }

        if (MaterialOverride is ShaderMaterial moving && (moving.Shader is not { } shader || shader.GetShaderUniformList().Count == 0))
        {
            return "lo shader non si compila";
        }

        return IsVisibleInTree() ? null : "il nodo è nascosto";
    }

    public override void _Ready()
    {
        if (Places.Length == 0)
        {
            GD.PushError($"[campioni] {Name}: nessun posto, non si disegna niente");
        }

        var model = Model.Instantiate();
        var fields = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = model.GetNode<MeshInstance3D>("Mesh").Mesh,
            InstanceCount = Places.Length,
        };
        model.Free();
        for (var index = 0; index < Places.Length; index++)
        {
            var place = Places[index];
            fields.SetInstanceTransform(index, new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(place.W)), new Vector3(place.X, place.Y, place.Z)));
        }

        Multimesh = fields;
        if (ThinWithGraphics)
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
            Core.Data.Graphics.ViewDistance.Short => LowShare,
            Core.Data.Graphics.ViewDistance.Medium => 0.75f,
            _ => 1f,
        };
        Multimesh.VisibleInstanceCount = Mathf.CeilToInt(Places.Length * share);
    }
}
