using Godot;
using Sanzen.Boot;

namespace Sanzen.Gameplay;

/// <summary>
/// La pergamena con la mappa del dungeon in mano (SNZ-243), sul corpo di ogni personaggio che la tiene, per sé e per gli altri: un piano col
/// disegno della mappa (<see cref="Picture"/>, che fa chi la mostra). <b>Segnaposto</b> finché il voxel artist non fa il modello e la posa
/// <c>map_hold</c>: se lo scheletro ha il socket <see cref="Socket"/> la pergamena sta lì, come le armi in mano; se no davanti al petto, dall'osso
/// <see cref="Bone"/> più <see cref="Ahead"/> in avanti e <see cref="Up"/> in su, girata col corpo e inclinata di <see cref="TiltDegrees"/> verso gli
/// occhi. Le misure stanno in <c>map_scroll.tscn</c>.
/// </summary>
public partial class MapScroll : Node3D
{
    /// <summary>La scena della pergamena.</summary>
    public const string Scene = "res://scenes/gameplay/map_scroll.tscn";

    private Node3D _body = null!;
    private Skeleton3D _skeleton = null!;
    private int _bone = -1;
    private bool _onSocket;
    private Texture2D? _shown;

    /// <summary>
    /// Il disegno della mappa, lo stesso per tutte le pergamene di questo PC: quello del piano in cui si è (<see cref="World.DungeonMapShow"/>);
    /// <c>null</c>, la pergamena è bianca.
    /// </summary>
    public static Texture2D? Picture { get; set; }

    /// <summary>L'osso da cui si misura il segnaposto.</summary>
    [Export]
    public string Bone { get; set; } = string.Empty;

    /// <summary>Il nome del socket della pergamena nel modello, quando ci sarà: un <see cref="BoneAttachment3D"/> sotto lo scheletro.</summary>
    [Export]
    public string Socket { get; set; } = string.Empty;

    /// <summary>Quanto davanti all'osso, in metri, nella direzione in cui guarda il corpo.</summary>
    [Export]
    public float Ahead { get; set; }

    /// <summary>Quanto sopra l'osso, in metri.</summary>
    [Export]
    public float Up { get; set; }

    /// <summary>Quanto è inclinata verso gli occhi, in gradi: 0 è dritta in piedi, 90 distesa.</summary>
    [Export]
    public float TiltDegrees { get; set; }

    /// <summary>Il piano col disegno.</summary>
    private MeshInstance3D Sheet => GetNode<MeshInstance3D>("Sheet");

    /// <summary>Mette la pergamena, nascosta, sul corpo <paramref name="body"/> (la scena col modello in <c>Model/Skeleton3D</c>).</summary>
    public static MapScroll Attach(Node3D body)
    {
        var scroll = GameScenes.Instantiate<MapScroll>(Scene);
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        (scroll._body, scroll._skeleton, scroll.Visible) = (body, skeleton, false);
        if (skeleton.GetNodeOrNull<BoneAttachment3D>(scroll.Socket) is { } socket)
        {
            scroll._onSocket = true;
            socket.AddChild(scroll);
        }
        else
        {
            scroll.TopLevel = true;
            body.AddChild(scroll);
        }

        return scroll;
    }

    /// <summary>Mostra o nasconde la pergamena.</summary>
    public void Show(bool shown) => Visible = shown;

    /// <summary>Dove sta il segnaposto adesso, nel mondo; sul socket, la sua posizione.</summary>
    public Transform3D Placement
    {
        get
        {
            if (_onSocket)
            {
                return GlobalTransform;
            }

            _bone = _bone >= 0 ? _bone : _skeleton.FindBone(Bone);
            var anchor = _bone >= 0 ? (_skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(_bone)).Origin : _body.GlobalPosition;
            var turn = new Basis(Vector3.Up, _body.GlobalRotation.Y);
            var basis = turn * new Basis(Vector3.Right, -Mathf.DegToRad(TiltDegrees));
            return new Transform3D(basis, anchor + (turn * new Vector3(0f, Up, -Ahead)));
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        if (!_onSocket)
        {
            GlobalTransform = Placement;
        }

        if (!ReferenceEquals(_shown, Picture) && Sheet.MaterialOverride is StandardMaterial3D material)
        {
            _shown = Picture;
            material.AlbedoTexture = Picture;
        }
    }
}
