using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Levels;
using Sanzen.World;

namespace Sanzen.Gameplay.Enemies;

/// <summary>
/// La grata dell'ingresso della sala del boss (SNZ-40), su ogni PC: aperta non ferma nessuno; quando lo scontro comincia scende e chiude il vano
/// (lo strato dei corpi, non quello della camera); quando il boss cade, o lo scontro è perso (SNZ-399), risale.
/// <para>Dalla SNZ-399 è fatta dei due modelli veri: l'aperta è la copia che il livello posa nel vano (<see cref="BossGrates"/>), la chiusa il suo
/// pezzo <see cref="PieceDef.Closed"/>, con le sue scatole. Allo scontro la copia aperta si nasconde e la chiusa scende da dove stava l'aperta; a
/// scontro finito risale e torna l'aperta. Un vano senza la copia ha ancora le sbarre provvisorie, larghe quanto il vano.</para>
/// </summary>
public partial class BossGrate : Node3D
{
    public const string Scene = "res://scenes/gameplay/boss_grate.tscn";

    // L'aspetto provvisorio, senza il modello: le sbarre ogni Spacing metri, spesse Bar, alte Height; due traverse. Quanto ci mette a scendere o a salire.
    private const float Height = 3f;
    private const float Spacing = 0.25f;
    private const float Bar = 0.07f;
    private const double DropSeconds = 0.35;
    private const uint BodiesLayer = 1;
    private const uint CameraLayer = 2;

    private StaticBody3D _body = null!;
    private Node3D _bars = null!;
    private float _width;
    private Tween? _moving;
    private LevelPlace? _level;
    private PlacedPiece? _open;
    private PieceDef? _closed;
    private float _rise = Height;
    private uint _layer = BodiesLayer;

    /// <summary>Vero se chiude il vano.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>Il modello della grata chiusa, o <c>null</c> se il vano ha le sbarre provvisorie.</summary>
    public Node3D? ClosedModel { get; private set; }

    /// <summary>La copia della grata aperta posata dal livello, o <c>null</c> se il vano non ne ha una.</summary>
    public PlacedPiece? OpenCopy => _open;

    /// <summary>Se la copia aperta si vede; <c>null</c> se non c'è.</summary>
    public bool? IsOpenCopyShown => _open is { } open && _level is { } level
        ? level.Blocks().Select(block => block.IsShown(open)).FirstOrDefault(shown => shown is not null) ?? level.SceneOf(open)?.Visible
        : null;

    /// <summary>
    /// La mette aperta sotto <paramref name="parent"/>, col mezzo del vano in <paramref name="centre"/> (i piedi), larga <paramref name="width"/>
    /// metri, girata lungo z se <paramref name="alongZ"/>. Con <paramref name="model"/> (SNZ-399) sta invece dove sta la copia aperta del livello, e
    /// chiusa è il suo pezzo chiuso.
    /// </summary>
    public static BossGrate Add(LevelPlace parent, Vector3 centre, bool alongZ, int width, (PlacedPiece Open, PieceDef Closed)? model = null)
    {
        var grate = GameScenes.Instantiate<BossGrate>(Scene);
        grate._width = width;
        grate.Name = $"BossGrate{parent.GetChildCount()}";
        if (model is var (open, closed))
        {
            (grate._level, grate._open, grate._closed) = (parent, open, closed);
            grate.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(open.Degrees)), new Vector3(open.X, open.Y, open.Z));
        }
        else
        {
            grate.Position = centre;
            grate.Rotation = new Vector3(0f, alongZ ? Mathf.Pi / 2f : 0f, 0f);
        }

        parent.AddChild(grate);
        return grate;
    }

    public override void _Ready()
    {
        _body = GetNode<StaticBody3D>("Body");
        _bars = GetNode<Node3D>("Bars");
        var sample = GetNode<MeshInstance3D>("Bars/Sample");
        if (_open is { } open && _closed is { } closed && PieceLook.Of(closed) is { } look)
        {
            sample.Free();
            AddModel(open, closed, look);
        }
        else
        {
            var material = sample.MaterialOverride;
            sample.Free();
            AddBars(material);
        }

        (_body.CollisionLayer, _body.CollisionMask) = (0, 0);
        (_bars.Position, _bars.Visible) = (new Vector3(0f, _rise, 0f), false);
    }

    /// <summary>Scende e chiude il vano.</summary>
    public void Close()
    {
        if (IsClosed || !IsInsideTree())
        {
            return;
        }

        IsClosed = true;
        _body.CollisionLayer = _layer;
        ShowOpenCopy(false);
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
        Move(_rise, () =>
        {
            _bars.Visible = false;
            ShowOpenCopy(true);
        });
    }

    // La grata chiusa dei dati, al posto della copia aperta: la scena del suo modello, le sue scatole, e di quanto la copia aperta sta più in alto (la
    // differenza fra il fondo delle due mesh), da cui scende.
    private void AddModel(PlacedPiece open, PieceDef closed, PieceLook look)
    {
        var model = GameScenes.Instantiate<Node3D>(look.Scene);
        model.Name = "Model";
        model.Scale = Vector3.One * open.Scale;
        LevelPlace.LimitSight(model, closed);
        _bars.AddChild(model);
        ClosedModel = model;
        IReadOnlyList<IReadOnlyList<double>> boxes = closed.Boxes ?? [[-0.5, 0, -0.5, 0.5, 1, 0.5]]; // senza, la cella intera
        foreach (var box in boxes)
        {
            var (from, to) = (new Vector3((float)box[0], (float)box[1], (float)box[2]) * open.Scale, new Vector3((float)box[3], (float)box[4], (float)box[5]) * open.Scale);
            _body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = to - from }, Position = (from + to) / 2f });
        }

        _layer = (closed.BlocksWalk ? BodiesLayer : 0) | (closed.BlocksCamera ? CameraLayer : 0);
        var bottoms = (PieceLook.Of(open.Piece)?.Mesh?.GetAabb().Position.Y, look.Mesh?.GetAabb().Position.Y);
        _rise = bottoms is ({ } up, { } down) ? (up - down) * open.Scale : 0f;
    }

    private void AddBars(Material? material)
    {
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
    }

    // La copia aperta del livello: nel suo blocco di copie, o la sua scena.
    private void ShowOpenCopy(bool shown)
    {
        if (_open is not { } open || _level is not { } level)
        {
            return;
        }

        if (!level.Blocks().Any(block => block.Show(open, shown)) && level.SceneOf(open) is { } scene)
        {
            scene.Visible = shown;
        }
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
