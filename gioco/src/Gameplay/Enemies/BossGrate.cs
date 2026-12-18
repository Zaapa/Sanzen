using Godot;
using Sanzen.Boot;

namespace Sanzen.Gameplay.Enemies;

/// <summary>
/// La grata dell'ingresso della sala del boss (SNZ-40), su ogni PC: aperta, sta su nel vano e non ferma nessuno; quando lo scontro comincia scende
/// e chiude il vano (lo strato dei corpi, non quello della camera); quando il boss cade risale. Le sbarre le fa qui, larghe quanto il vano: è un
/// aspetto provvisorio, finché il modello della grata non c'è.
/// </summary>
public partial class BossGrate : Node3D
{
    public const string Scene = "res://scenes/gameplay/boss_grate.tscn";

    // L'aspetto: le sbarre ogni Spacing metri, spesse Bar, alte Height; due traverse; quanto ci mette a scendere o a salire.
    private const float Height = 3f;
    private const float Spacing = 0.25f;
    private const float Bar = 0.07f;
    private const double DropSeconds = 0.35;
    private const uint BodiesLayer = 1;

    private StaticBody3D _body = null!;
    private Node3D _bars = null!;
    private float _width;
    private Tween? _moving;

    /// <summary>Vero se chiude il vano.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>
    /// La mette aperta sotto <paramref name="parent"/>, col mezzo del vano in <paramref name="centre"/> (i piedi), larga <paramref name="width"/>
    /// metri, girata lungo z se <paramref name="alongZ"/>.
    /// </summary>
    public static BossGrate Add(Node3D parent, Vector3 centre, bool alongZ, int width)
    {
        var grate = GameScenes.Instantiate<BossGrate>(Scene);
        grate._width = width;
        grate.Name = $"BossGrate{parent.GetChildCount()}";
        grate.Position = centre;
        grate.Rotation = new Vector3(0f, alongZ ? Mathf.Pi / 2f : 0f, 0f);
        parent.AddChild(grate);
        return grate;
    }

    public override void _Ready()
    {
        _body = GetNode<StaticBody3D>("Body");
        _bars = GetNode<Node3D>("Bars");
        var material = GetNode<MeshInstance3D>("Bars/Sample").MaterialOverride;
        GetNode("Bars/Sample").Free();
        var count = Mathf.Max(2, Mathf.RoundToInt(_width / Spacing));
        for (var index = 0; index < count; index++)
        {
            var x = (-_width / 2f) + ((index + 0.5f) * _width / count);
            _bars.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(Bar, Height, Bar) }, Position = new Vector3(x, Height / 2f, 0f), MaterialOverride = material });
        }

        foreach (var y in new[] { 0.6f, Height - 0.4f })
        {
            _bars.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(_width, Bar, Bar * 1.5f) }, Position = new Vector3(0f, y, 0f), MaterialOverride = material });
        }

        _body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(_width, Height, 0.3f) }, Position = new Vector3(0f, Height / 2f, 0f) });
        (_body.CollisionLayer, _body.CollisionMask) = (0, 0);
        (_bars.Position, _bars.Visible) = (new Vector3(0f, Height, 0f), false);
    }

    /// <summary>Scende e chiude il vano.</summary>
    public void Close()
    {
        if (IsClosed || !IsInsideTree())
        {
            return;
        }

        IsClosed = true;
        _body.CollisionLayer = BodiesLayer;
        _bars.Visible = true;
        Move(0f, null);
    }

    /// <summary>Risale e apre il vano.</summary>
    public void Open()
    {
        if (!IsClosed || !IsInsideTree())
        {
            return;
        }

        IsClosed = false;
        _body.CollisionLayer = 0;
        Move(Height, () => _bars.Visible = false);
    }

    private void Move(float y, System.Action? then)
    {
        _moving?.Kill();
        _moving = CreateTween();
        _moving.TweenProperty(_bars, "position:y", y, DropSeconds);
        if (then is not null)
        {
            _moving.TweenCallback(Callable.From(then));
        }
    }
}
