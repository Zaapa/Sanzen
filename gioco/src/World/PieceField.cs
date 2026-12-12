using Godot;
using Sanzen.Boot;

namespace Sanzen.World;

/// <summary>
/// Tante copie di un pezzo d'ambiente disegnate insieme, senza collisione (SNZ-6): il terreno, i muri e l'erba alta delle
/// scene campione, finché i luoghi veri non escono dai <c>.livello</c>. Con <see cref="ThinWithGraphics"/> le copie calano
/// con la distanza visibile della grafica, e si riempiono di nuovo subito alzandola: l'ordine di <see cref="Places"/> è
/// sparso, quindi si diradano dappertutto.
/// </summary>
public partial class PieceField : MultiMeshInstance3D
{
    /// <summary>Il modello, un <c>amb_*.bbmodel</c> con un gruppo solo.</summary>
    [Export]
    public PackedScene Model { get; set; } = null!;

    /// <summary>Dove sta ogni copia: x, y, z in metri e il giro attorno a y in gradi.</summary>
    [Export]
    public Vector4[] Places { get; set; } = [];

    [Export]
    public bool ThinWithGraphics { get; set; }

    public override void _Ready()
    {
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

    // Metà con la distanza corta (Bassa), tre quarti con la media, tutte con la lunga (Alta).
    private void Thin()
    {
        var share = GraphicsOptions.Values?.ViewDistance switch
        {
            Core.Data.Graphics.ViewDistance.Short => 0.5f,
            Core.Data.Graphics.ViewDistance.Medium => 0.75f,
            _ => 1f,
        };
        Multimesh.VisibleInstanceCount = Mathf.CeilToInt(Places.Length * share);
    }
}
