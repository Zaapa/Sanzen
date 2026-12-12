using Godot;
using Sanzen.Boot;

namespace Sanzen.World;

/// <summary>
/// Le foglie che cadono attorno al campo base (SNZ-6): tutte con la distanza visibile lunga (Alta), metà con la media,
/// nessuna con la corta (Bassa). Le muove la scheda video; qui si guarda solo la scelta della grafica.
/// </summary>
public partial class FallingLeaves : GpuParticles3D
{
    public override void _Ready()
    {
        GraphicsOptions.Changed += Thin;
        Thin();
    }

    public override void _ExitTree() => GraphicsOptions.Changed -= Thin;

    private void Thin()
    {
        var distance = GraphicsOptions.Values?.ViewDistance;
        AmountRatio = distance == Core.Data.Graphics.ViewDistance.Medium ? 0.5f : 1f;
        Visible = Emitting = distance != Core.Data.Graphics.ViewDistance.Short;
    }
}
