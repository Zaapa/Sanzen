using Godot;
using Sanzen.Boot;
using Sanzen.Core.Models;

namespace Sanzen.Gameplay;

/// <summary>
/// La pergamena con la mappa del dungeon in mano (SNZ-243), sul corpo di ogni personaggio che la tiene, per sé e per gli altri: il modello
/// <c>mod_pergamena_mappa</c> nella mano destra (un <see cref="BoneAttachment3D"/> su <see cref="Bone"/>, come la spada), col disegno della mappa
/// (<see cref="Picture"/>, che fa chi la mostra) come materiale della sua superficie <see cref="DrawingSurface"/>. Compare, si apre, si chiude e
/// sparisce coi gesti del personaggio (<see cref="Follow"/>, secondo <see cref="MapScrollOpening"/>): aprendola il foglio (l'osso
/// <see cref="Sheet"/>) si allarga in X da 0 a 1 e il rullo sinistro (<see cref="Roller"/>) va indietro di <see cref="RollerTravel"/> metri del
/// modello. Le misure e i tempi stanno in <c>map_scroll.tscn</c>.
/// </summary>
public partial class MapScroll : Node3D
{
    /// <summary>La scena della pergamena.</summary>
    public const string Scene = "res://scenes/gameplay/map_scroll.tscn";

    private Skeleton3D _rig = null!;
    private MeshInstance3D _mesh = null!;
    private Node3D? _center;
    private MapScrollOpening _opening = null!;
    private int _surface = -1;
    private int _sheet = -1;
    private int _roller = -1;
    private Vector3 _rollerRest;
    private Texture2D? _shown;

    /// <summary>
    /// Il disegno della mappa, lo stesso per tutte le pergamene di questo PC: quello del piano in cui si è (<see cref="World.DungeonMapShow"/>);
    /// <c>null</c>, la pergamena ha la sua carta chiara.
    /// </summary>
    public static Texture2D? Picture { get; set; }

    /// <summary>L'osso del personaggio che la tiene: la mano destra.</summary>
    [Export]
    public string Bone { get; set; } = string.Empty;

    /// <summary>La superficie del modello su cui va il disegno della mappa: si chiama come il suo PNG.</summary>
    [Export]
    public string DrawingSurface { get; set; } = string.Empty;

    /// <summary>L'osso del foglio, che si allarga aprendola.</summary>
    [Export]
    public string Sheet { get; set; } = string.Empty;

    /// <summary>L'osso del rullo sinistro, che si allontana aprendola.</summary>
    [Export]
    public string Roller { get; set; } = string.Empty;

    /// <summary>Il marcatore al centro del disegno: +Z esce dalla faccia, +Y va verso la cima.</summary>
    [Export]
    public string Center { get; set; } = string.Empty;

    /// <summary>Quanto si sposta il rullo sinistro dalla pergamena chiusa a quella aperta, in metri del modello.</summary>
    [Export]
    public float RollerTravel { get; set; }

    /// <summary>Il foglio più stretto, chiuso: una scala nulla non si può girare.</summary>
    [Export]
    public float LeastSheet { get; set; }

    /// <summary><see cref="MapScrollOpening.ShowAt"/>.</summary>
    [Export]
    public float ShowAt { get; set; }

    /// <summary><see cref="MapScrollOpening.OpenFrom"/>.</summary>
    [Export]
    public float OpenFrom { get; set; }

    /// <summary><see cref="MapScrollOpening.OpenSeconds"/>.</summary>
    [Export]
    public float OpenSeconds { get; set; }

    /// <summary><see cref="MapScrollOpening.HideAt"/>.</summary>
    [Export]
    public float HideAt { get; set; }

    /// <summary>Il materiale del disegno: ci va <see cref="Picture"/>.</summary>
    [Export]
    public StandardMaterial3D? Drawing { get; set; }

    /// <summary>Quanto è aperta, da 0 (arrotolata) a 1.</summary>
    public float Openness { get; private set; }

    /// <summary>Dove sta il centro del disegno, nel mondo: +Z esce dalla faccia, verso chi la legge.</summary>
    public Transform3D MapCenter => _center?.GlobalTransform ?? GlobalTransform;

    /// <summary>Se sulla faccia della mappa c'è il disegno di <see cref="Picture"/>.</summary>
    public bool ShowsPicture => _surface >= 0 && Picture is not null && _mesh.GetSurfaceOverrideMaterial(_surface) is StandardMaterial3D material && material.AlbedoTexture == Picture;

    /// <summary>Mette la pergamena, nascosta, nella mano del corpo <paramref name="body"/> (la scena col modello in <c>Model/Skeleton3D</c>).</summary>
    public static MapScroll Attach(Node3D body)
    {
        var scroll = GameScenes.Instantiate<MapScroll>(Scene);
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        var mount = new BoneAttachment3D { Name = "AttachMap", BoneName = scroll.Bone };
        skeleton.AddChild(mount);
        scroll.Visible = false;
        mount.AddChild(scroll);
        return scroll;
    }

    public override void _Ready()
    {
        _rig = GetNode<Skeleton3D>("Model/Skeleton3D");
        _mesh = _rig.GetNode<MeshInstance3D>("Mesh");
        _center = FindChild(Center, true, false) as Node3D;
        _surface = _mesh.Mesh is ArrayMesh mesh ? mesh.SurfaceFindByName(DrawingSurface) : -1;
        (_sheet, _roller) = (_rig.FindBone(Sheet), _rig.FindBone(Roller));
        _rollerRest = _roller >= 0 ? _rig.GetBoneRest(_roller).Origin : Vector3.Zero;
        _opening = new MapScrollOpening(ShowAt, OpenFrom, OpenSeconds, HideAt);
        if (_surface < 0 || _sheet < 0 || _roller < 0 || _center is null)
        {
            GD.PushError($"La pergamena della mappa non ha la superficie {DrawingSurface}, le ossa {Sheet} e {Roller} o il marcatore {Center}.");
        }

        Open(0f);
    }

    /// <summary>La pergamena al punto <paramref name="time"/> del gesto <paramref name="gesture"/> (<see cref="CharacterMotion.MapGesture"/>).</summary>
    public void Follow(string? gesture, float time)
    {
        var (shown, openness) = _opening.At(gesture, time);
        Visible = shown;
        if (shown && openness != Openness)
        {
            Open(openness);
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible || ReferenceEquals(_shown, Picture) || _surface < 0)
        {
            return;
        }

        _shown = Picture;
        if (Picture is not null && Drawing is not null)
        {
            Drawing.AlbedoTexture = Picture;
            _mesh.SetSurfaceOverrideMaterial(_surface, Drawing);
        }
        else
        {
            _mesh.SetSurfaceOverrideMaterial(_surface, null);
        }
    }

    private void Open(float openness)
    {
        Openness = openness;
        if (_sheet >= 0)
        {
            _rig.SetBonePoseScale(_sheet, new Vector3(Mathf.Max(openness, LeastSheet), 1f, 1f));
        }

        if (_roller >= 0)
        {
            _rig.SetBonePosePosition(_roller, _rollerRest + new Vector3(RollerTravel * (1f - openness), 0f, 0f));
        }
    }
}
