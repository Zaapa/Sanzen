using Godot;
using Sanzen.Core;

namespace Sanzen.Boot;

/// <summary>
/// Radice della scena di prova di T-001. Non ha regole: registra nel log che la scena e la
/// libreria Sanzen.Core sono caricate (la riga la cercano le prove headless di strumenti/).
/// </summary>
public partial class Main : Node3D
{
    public override void _Ready()
    {
        var coreName = typeof(AssemblyMarker).Assembly.GetName();
        GD.Print($"[Sanzen] scena di prova pronta ({coreName.Name} {coreName.Version})");
    }
}
