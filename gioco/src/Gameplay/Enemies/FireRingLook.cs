using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Ai;

namespace Sanzen.Gameplay.Enemies;

/// <summary>
/// Come si vede l'anello di fuoco del Salto del lampione (SNZ-40), su ogni PC: un anello sul pavimento che si allarga col fronte delle regole
/// (<see cref="BossRing.Radius"/>), largo quanto brucia, e sparisce quando il fronte ha passato il raggio più grande. Solo aspetto: chi brucia lo
/// decide chi fa pensare il boss (<see cref="BossFighter"/>).
/// </summary>
public partial class FireRingLook : MeshInstance3D
{
    // Quanti spicchi ha l'anello, e quanti lati la sua sezione: tanti da sembrare tondo, pochi per un effetto che dura un paio di secondi.
    private const int Segments = 64;
    private const int Sides = 6;

    private BossRingDef _ring = null!;
    private TorusMesh _torus = null!;
    private double _seconds;

    /// <summary>Quanti secondi sono passati dalla partenza.</summary>
    public double Seconds => _seconds;

    /// <summary>Il raggio del fronte adesso, in metri.</summary>
    public float Radius => (float)BossRing.Radius(_ring, _seconds);

    /// <summary>Lo fa partire sotto <paramref name="parent"/>, col centro in <paramref name="centre"/>.</summary>
    public static FireRingLook Start(FireRingLook look, Node parent, Vector3 centre, BossRingDef ring)
    {
        look._ring = ring;
        look.Name = "FireRing";
        parent.AddChild(look);
        look.GlobalPosition = centre;
        return look;
    }

    public override void _Ready()
    {
        _torus = new TorusMesh { Rings = Segments, RingSegments = Sides };
        Mesh = _torus;
        Shape();
    }

    public override void _PhysicsProcess(double delta)
    {
        _seconds += delta;
        if (!BossRing.IsAlive(_ring, _seconds))
        {
            QueueFree();
            return;
        }

        Shape();
    }

    private void Shape()
    {
        var half = (float)_ring.WidthMetres / 2f;
        var radius = Radius;
        _torus.InnerRadius = Mathf.Max(0.01f, radius - half);
        _torus.OuterRadius = Mathf.Max(_torus.InnerRadius + 0.02f, radius + half);
    }
}
