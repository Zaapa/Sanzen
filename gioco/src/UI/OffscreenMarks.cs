using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;
using CoreVector2 = System.Numerics.Vector2;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.UI;

/// <summary>
/// I segni di ciò che la camera non mostra (SNZ-94, RF-104): il nome e la vita sopra i compagni inquadrati, anche dietro
/// un muro, e sul bordo chi non lo è; la parte da cui arriva un colpo; chi sta per colpire da fuori schermo. Chi vuole un
/// segno dà il tipo e un punto del mondo, qualcuno da seguire o una direzione; i compagni li dice <see cref="Companions"/>.
/// <para>
/// A ogni fotogramma decide quali segni ci sono e dove (<see cref="Shown"/>), dopo la camera e le pedine, che nella scena
/// vengono prima; li disegna <see cref="MarkPainter"/>. I conti sono di Sanzen.Core (<see cref="ScreenView"/>,
/// <see cref="ScreenBox"/>). Un segno non sta sul mirino, sui riquadri dell'HUD (il gruppo <see cref="HudGroup"/>) né su
/// un altro segno: va nel posto libero più vicino. Con una schermata aperta non ce n'è nessuno. Non prende il mouse né il
/// fuoco, e a regime non fa nascere oggetti.
/// </para>
/// </summary>
public partial class OffscreenMarks : CanvasLayer
{
    /// <summary>Il testo di un compagno fuori schermo, con <c>{name}</c> e <c>{distance}</c>.</summary>
    public const string AwayKey = "hud.companion_away";

    /// <summary>Il gruppo dei riquadri fissi dell'HUD: chi ne aggiunge uno lo mette qui, e i segni gli girano attorno.</summary>
    public const string HudGroup = "hud_box";

    private const int MaxTimed = 8;

    // Due colpi da meno di così, in metri, sono dalla stessa parte: un arco solo, che ricomincia.
    private const float SamePlace = 0.25f;

    // Di un compagno basta un pezzo inquadrato: il petto, la testa o i piedi, in metri dai piedi.
    private static readonly float[] BodyHeights = [1f, 1.7f, 0.1f];

    private readonly TimedMark[] _timed = new TimedMark[MaxTimed];
    private readonly List<CompanionInSight> _companions = [];
    private readonly List<CompanionText> _texts = [];
    private readonly List<ShownMark> _shown = [];
    private readonly List<Control> _hud = [];
    private ScreenBox[] _taken = new ScreenBox[16];
    private int _takenCount;
    private MarkPainter _painter = null!;
    private Camera3D? _camera;
    private Node3D? _player;
    private PointerControl? _pointer;
    private GameEvents? _events;
    private CombatState? _fighters;
    private Guid _characterId;

    [Export]
    public NodePath CameraPath { get; set; } = new();

    [Export]
    public NodePath PlayerPath { get; set; } = new();

    [Export]
    public NodePath PointerPath { get; set; } = new();

    /// <summary>Per quanto si vede un colpo subito.</summary>
    [Export]
    public double BlowSeconds { get; set; }

    /// <summary>Quanto i segni stanno lontani dai bordi della finestra, in pixel.</summary>
    [Export]
    public float Margin { get; set; }

    /// <summary>Lo spazio libero attorno al mirino: il diametro in pixel su uno schermo di 1080 righe.</summary>
    [Export]
    public float CrosshairClearance { get; set; }

    /// <summary>L'altezza, dai piedi di un compagno, su cui poggia il suo nome.</summary>
    [Export]
    public float NameHeight { get; set; }

    /// <summary>Chi dice quali compagni ci sono; senza, non ce n'è nessuno.</summary>
    public ICompanionSight? Companions { get; set; }

    /// <summary>I segni di questo fotogramma.</summary>
    public IReadOnlyList<ShownMark> Shown => _shown;

    public override void _Ready()
    {
        _painter = GetNode<MarkPainter>("Painter");
        _painter.Marks = _shown;
        _camera = GetNodeOrNull<Camera3D>(CameraPath);
        _player = GetNodeOrNull<Node3D>(PlayerPath);
        _pointer = GetNodeOrNull<PointerControl>(PointerPath);
        Visible = false;
        foreach (var node in GetTree().GetNodesInGroup(HudGroup))
        {
            if (node is Control box)
            {
                _hud.Add(box);
            }
        }
    }

    public override void _ExitTree() => Unbind();

    /// <summary>Da ora i segni sono quelli attorno al personaggio <paramref name="characterId"/>.</summary>
    public void Bind(GameEvents events, CombatState fighters, Guid characterId, ICompanionSight? companions)
    {
        ArgumentNullException.ThrowIfNull(events);
        Unbind();
        (_events, _fighters, _characterId, Companions) = (events, fighters, characterId, companions);
        events.CombatantDamaged += OnDamaged;
    }

    /// <summary>Per <paramref name="seconds"/> secondi c'è il segno <paramref name="kind"/> dalla parte di <paramref name="point"/>.</summary>
    /// <param name="kind"><see cref="MarkKind.Blow"/> o <see cref="MarkKind.Threat"/>: i compagni hanno il loro da sé.</param>
    /// <param name="point">Il punto del mondo.</param>
    /// <param name="seconds">Per quanto.</param>
    public void Show(MarkKind kind, Vector3 point, double seconds) => Add(new TimedMark(kind, point, null, seconds, seconds));

    /// <summary>Come con un punto, ma il segno segue <paramref name="source"/>; chiesto di nuovo ricomincia.</summary>
    public void Show(MarkKind kind, Node3D source, double seconds)
    {
        ArgumentNullException.ThrowIfNull(source);
        Add(new TimedMark(kind, source.GlobalPosition, source, seconds, seconds));
    }

    /// <summary>Come con un punto, per ciò di cui si sa solo da che parte del mondo sta.</summary>
    public void ShowTowards(MarkKind kind, Vector3 direction, double seconds) =>
        Show(kind, (_player?.GlobalPosition ?? Vector3.Zero) + (direction.Normalized() * 1000f), seconds);

    /// <summary>Via i segni che seguono <paramref name="source"/> (ha colpito, o ha smesso).</summary>
    public void Hide(Node3D source)
    {
        for (var i = 0; i < _timed.Length; i++)
        {
            if (_timed[i].Source == source)
            {
                _timed[i] = default;
            }
        }
    }

    public override void _Process(double delta)
    {
        // Col gioco fermo questo nodo continua a vivere, se no i segni resterebbero dietro al menu; il tempo però è fermo.
        if (!GetTree().Paused)
        {
            Age(delta);
        }

        var visible = _events is not null && _pointer is not { IsScreenOpen: true };
        Visible = visible;
        var hadMarks = _shown.Count > 0;
        _shown.Clear();
        if (visible && _camera is not null && _player is not null)
        {
            Arrange(_camera, _player.GlobalPosition);
        }

        if (hadMarks || _shown.Count > 0)
        {
            _painter.QueueRedraw();
        }
    }

    private void Arrange(Camera3D camera, Vector3 player)
    {
        var size = ToCore(_painter.GetViewportRect().Size);
        var rotation = camera.GlobalRotation;
        var view = new ScreenView(ToCore(camera.GlobalPosition), new AimDirection(rotation.Y, rotation.X), Mathf.DegToRad(camera.Fov), size);
        var area = new ScreenBox(Margin, Margin, size.X - (2f * Margin), size.Y - (2f * Margin));
        var clearance = CrosshairClearance * size.Y / 1080f;
        _takenCount = 0;
        Take(ScreenBox.Around(size / 2f, new CoreVector2(clearance)));
        foreach (var box in _hud)
        {
            if (IsInstanceValid(box) && box.IsInsideTree() && box.IsVisibleInTree())
            {
                var rect = box.GetGlobalRect();
                Take(new ScreenBox(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y));
            }
        }

        ArrangeTimed(view, area, ToCore(player), clearance / 2f);
        _companions.Clear();
        Companions?.AddTo(_companions);
        foreach (var companion in _companions)
        {
            Place(companion, view, area, player);
        }
    }

    private void ArrangeTimed(in ScreenView view, ScreenBox area, CoreVector3 player, float clearRadius)
    {
        foreach (var mark in _timed)
        {
            if (mark.Left <= 0)
            {
                continue;
            }

            var point = ToCore(mark.Point);
            if (mark.Kind == MarkKind.Blow)
            {
                // Rispetto al personaggio, non alla camera: chi gli sta addosso alle spalle può essere inquadrato.
                _shown.Add(new ShownMark(MarkKind.Blow, ScreenBox.Around(view.Size / 2f, new CoreVector2(2f * _painter.OuterRadius(clearRadius))))
                {
                    Bearing = view.BearingOf(player, point),
                    Strength = (float)Math.Min(1, 2 * mark.Left / mark.Seconds),
                });
            }
            else if (!IsBodyInView(view, point))
            {
                var direction = view.DirectionTo(point + CoreVector3.UnitY);
                var (box, side) = ScreenView.AtEdge(area, direction, ToCore(_painter.ThreatSize));
                _shown.Add(new ShownMark(MarkKind.Threat, Settle(box, area)) { Side = side, Direction = direction });
            }
        }
    }

    private void Place(in CompanionInSight companion, in ScreenView view, ScreenBox area, Vector3 player)
    {
        var feet = ToCore(companion.Position);
        var text = TextOf(companion);
        if (IsBodyInView(view, feet))
        {
            PlaceInView(companion, text, view, area);
            return;
        }

        text.Update(this, Mathf.RoundToInt(player.DistanceTo(companion.Position)));
        var direction = view.DirectionTo(feet + CoreVector3.UnitY);
        var size = new CoreVector2(Math.Max(text.AwaySize.X, _painter.PointerSize), text.AwaySize.Y + _painter.PointerSize);
        var (edge, side) = ScreenView.AtEdge(area, direction, size);
        _shown.Add(new ShownMark(MarkKind.CompanionAway, Settle(edge, area))
        {
            Who = companion.CharacterId,
            Side = side,
            Direction = direction,
            Text = text.Away,
        });
    }

    private void PlaceInView(in CompanionInSight companion, CompanionText text, in ScreenView view, ScreenBox area)
    {
        // Con la testa dietro la camera e i piedi inquadrati, il nome sta dove si vede il resto.
        var feet = ToCore(companion.Position);
        if (!view.TryProject(feet + new CoreVector3(0f, NameHeight - companion.Lowered, 0f), out var above) && !view.TryProject(feet + CoreVector3.UnitY, out above))
        {
            view.TryProject(feet, out above);
        }

        var size = new CoreVector2(Math.Max(text.NameSize.X, _painter.BarSize.X), text.NameSize.Y + _painter.BarSize.Y);
        var box = new ScreenBox(above.X - (size.X / 2f), above.Y - size.Y, size.X, size.Y).Within(area);
        _shown.Add(new ShownMark(MarkKind.CompanionInView, Settle(box, area))
        {
            Who = companion.CharacterId,
            Text = companion.Name,
            Health = companion.MaxHealth > 0 ? Math.Clamp((float)companion.Health / companion.MaxHealth, 0f, 1f) : -1f,
        });
    }

    private static bool IsBodyInView(in ScreenView view, CoreVector3 feet)
    {
        foreach (var height in BodyHeights)
        {
            if (view.IsInView(feet + new CoreVector3(0f, height, 0f)))
            {
                return true;
            }
        }

        return false;
    }

    private ScreenBox Settle(ScreenBox box, ScreenBox area)
    {
        var settled = box.ClearOf(_taken.AsSpan(0, _takenCount), area);
        Take(settled);
        return settled;
    }

    private void Take(ScreenBox box)
    {
        if (_takenCount == _taken.Length)
        {
            Array.Resize(ref _taken, _taken.Length * 2);
        }

        _taken[_takenCount++] = box;
    }

    private CompanionText TextOf(in CompanionInSight companion)
    {
        foreach (var known in _texts)
        {
            if (known.Who == companion.CharacterId && known.Name == companion.Name)
            {
                return known;
            }
        }

        var text = new CompanionText(companion.CharacterId, companion.Name, ToCore(_painter.Measure(companion.Name)));
        _texts.Add(text);
        return text;
    }

    private void Add(TimedMark mark)
    {
        if (mark.Kind is not (MarkKind.Blow or MarkKind.Threat))
        {
            throw new ArgumentException($"il segno {mark.Kind} non si accende da fuori", nameof(mark));
        }

        // Lo stesso di prima ricomincia; se no un posto vuoto, o quello che sta per finire.
        var place = 0;
        for (var i = 0; i < _timed.Length; i++)
        {
            var other = _timed[i];
            if (other.Left > 0 && other.Kind == mark.Kind && other.Source == mark.Source && (mark.Source is not null || other.Point.DistanceTo(mark.Point) < SamePlace))
            {
                place = i;
                break;
            }

            place = other.Left < _timed[place].Left ? i : place;
        }

        _timed[place] = mark;
    }

    private void Age(double delta)
    {
        for (var i = 0; i < _timed.Length; i++)
        {
            var mark = _timed[i];
            if (mark.Left <= 0)
            {
                continue;
            }

            // Chi si seguiva può sparire nel frattempo.
            var gone = mark.Source is { } source && (!IsInstanceValid(source) || !source.IsInsideTree());
            _timed[i] = gone || mark.Left <= delta ? default : mark with { Left = mark.Left - delta, Point = mark.Source?.GlobalPosition ?? mark.Point };
        }
    }

    // Il colpo dice chi l'ha dato, e dove sta lo sa anche il client: i nemici sono entità dell'ospite. Il punto resta
    // quello di quel momento, anche se chi ha colpito poi si sposta.
    private void OnDamaged(CombatantDamaged damaged)
    {
        if (damaged.TargetId == _characterId && _fighters!.TryGet(damaged.SourceId, out var source))
        {
            Show(MarkKind.Blow, new Vector3(source.Position.X, source.Position.Y, source.Position.Z), BlowSeconds);
        }
    }

    private void Unbind()
    {
        if (_events is not null)
        {
            _events.CombatantDamaged -= OnDamaged;
            _events = null;
        }
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    private static CoreVector2 ToCore(Vector2 vector) => new(vector.X, vector.Y);

    /// <summary>Un segno che dura: di che tipo, da dove, chi segue, quanto gli resta e quanto dura in tutto.</summary>
    private readonly record struct TimedMark(MarkKind Kind, Vector3 Point, Node3D? Source, double Left, double Seconds);

    /// <summary>I testi di un compagno e quanto sono grandi: si rifanno solo quando cambiano la distanza in metri o la lingua.</summary>
    private sealed class CompanionText(Guid who, string name, CoreVector2 nameSize)
    {
        private string? _language;
        private int _meters;

        public Guid Who { get; } = who;

        public string Name { get; } = name;

        public CoreVector2 NameSize { get; } = nameSize;

        public string Away { get; private set; } = string.Empty;

        public CoreVector2 AwaySize { get; private set; }

        public void Update(OffscreenMarks marks, int meters)
        {
            if (_meters == meters && _language == Localization.Language)
            {
                return;
            }

            (_meters, _language) = (meters, Localization.Language);
            Away = TextTemplate.Fill(marks.Tr(AwayKey), new Dictionary<string, string>
            {
                ["name"] = Name,
                ["distance"] = meters.ToString(CultureInfo.InvariantCulture),
            });
            AwaySize = ToCore(marks._painter.Measure(Away));
        }
    }
}
