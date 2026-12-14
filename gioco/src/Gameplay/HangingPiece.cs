using Godot;

namespace Sanzen.Gameplay;

/// <summary>
/// Un pezzo lungo che pende dal suo osso, come il fodero dal fianco (ARCHITETTURA §7.4 «Le armi riposte»): sta dove la scena della classe lo
/// mette, ma chi è a terra, in scivolata o morto, non lo pianta nel pavimento. La punta si ferma alla quota dei piedi, e il pezzo gira attorno
/// al suo punto d'attacco finché non ci sta, verso dietro.
/// </summary>
public partial class HangingPiece : Node3D
{
    // Dopo l'animatore, che mette in posa le ossa.
    private const int AfterTheAnimator = 101;

    private Skeleton3D _skeleton = null!;
    private int _bone;

    /// <summary>La punta, nelle coordinate di questo nodo.</summary>
    [Export]
    public Vector3 Tip { get; set; }

    /// <summary>Dove sta sull'osso in piedi: lo dice la scena della classe.</summary>
    public Transform3D Place { get; set; } = Transform3D.Identity;

    /// <summary>Quanto è girato adesso verso la mano che estrae ciò che tiene, sul suo perno.</summary>
    public Quaternion Lean { get; set; } = Quaternion.Identity;

    public override void _Ready()
    {
        ProcessPriority = AfterTheAnimator;
        var mount = GetParent<BoneAttachment3D>();
        _skeleton = mount.GetParent<Skeleton3D>();
        _bone = _skeleton.FindBone(mount.BoneName);
        Transform = Place;
    }

    public override void _Process(double delta)
    {
        // Nello scheletro: i piedi sono a quota zero.
        var place = Place * new Transform3D(new Basis(Lean), Vector3.Zero);
        var posed = _skeleton.GetBoneGlobalPose(_bone) * place;
        var blade = posed.Basis * Tip;
        var down = -posed.Origin.Y;
        if (blade.Y >= down)
        {
            Transform = place;
            return;
        }

        var length = blade.Length();
        var across = new Vector3(blade.X, 0f, blade.Z) + new Vector3(0f, 0f, length / 2f);
        var rise = Mathf.Clamp(down, -length, length);
        var wanted = (across.Normalized() * Mathf.Sqrt((length * length) - (rise * rise))) + new Vector3(0f, rise, 0f);
        var turned = new Transform3D(new Basis(new Quaternion(blade / length, wanted.Normalized())) * posed.Basis, posed.Origin);
        Transform = _skeleton.GetBoneGlobalPose(_bone).AffineInverse() * turned;
    }
}
