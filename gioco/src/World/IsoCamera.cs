using Godot;

namespace Sanzen.World;

/// <summary>
/// La camera isometrica (ARCHITETTURA §7.3, T-004): ortogonale, con la rotazione fissata nella
/// scena, segue il bersaglio (il personaggio del giocatore locale) restando a
/// <see cref="Distance"/> lungo il proprio asse Z. Solo presentazione: nessuna regola.
/// </summary>
public partial class IsoCamera : Camera3D
{
    /// <summary>Il percorso del nodo da seguire.</summary>
    [Export]
    public NodePath TargetPath { get; set; } = new();

    /// <summary>Il nodo da seguire; se manca, la camera sta ferma.</summary>
    public Node3D? Target { get; set; }

    /// <summary>La distanza dal bersaglio lungo l'asse di vista (in metri; con la proiezione ortogonale conta solo per il ritaglio).</summary>
    [Export]
    public float Distance { get; set; }

    public override void _Ready()
    {
        Target ??= GetNodeOrNull<Node3D>(TargetPath);
        Follow();
    }

    public override void _Process(double delta) => Follow();

    private void Follow()
    {
        if (Target is null)
        {
            return;
        }

        GlobalPosition = Target.GlobalPosition + (GlobalBasis.Z * Distance);
    }
}
