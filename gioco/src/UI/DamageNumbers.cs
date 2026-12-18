using System;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.UI;

/// <summary>
/// I numeri del danno sopra nemici e alleati (SNZ-225): quando qualcuno è colpito, curato, para alla perfezione o schiva, sopra la sua testa compare
/// il numero (o il segno), che sale e svanisce. Il valore e il tipo li dà Sanzen.Core (<see cref="DamageNumber"/>), dai fatti di chi decide: sul client
/// arrivano con la vita detta dall'ospite, quindi tutti vedono lo stesso numero dello stesso colpo. Le corsie, la salita e la dissolvenza sono di
/// <see cref="DamageNumberBoard"/>; qui si mettono a schermo, coi tipi del tema «Forgia» (<c>DamageEnemyLabel</c>…).
/// <para>
/// Il colpo compare quando si vede arrivare (<see cref="GameEvents.BlowLanded"/>), nel punto sopra la testa di quel momento. Con la voce delle Opzioni
/// spenta (<see cref="DamageNumberOptions"/>) o una schermata aperta non se ne vede nessuno. Le etichette nascono tutte all'inizio: a regime, a
/// ogni fotogramma, non nasce niente.
/// </para>
/// </summary>
public partial class DamageNumbers : CanvasLayer
{
    /// <summary>La chiave del testo di una cura, con <c>{amount}</c>.</summary>
    public const string HealKey = "hud.damage.heal";

    /// <summary>La chiave del segno della parata perfetta.</summary>
    public const string ParryKey = "hud.damage.parry";

    /// <summary>La chiave del segno della schivata.</summary>
    public const string DodgeKey = "hud.damage.dodge";

    /// <summary>La chiave della parola del colpo preso da chi protegge (SNZ-298).</summary>
    public const string CoveredKey = "hud.damage.covered";

    private static readonly StringName EnemyType = "DamageEnemyLabel";
    private static readonly StringName AllyType = "DamageAllyLabel";
    private static readonly StringName HealType = "DamageHealLabel";
    private static readonly StringName ParryType = "DamageParryLabel";
    private static readonly StringName DodgeType = "DamageDodgeLabel";
    private static readonly StringName BurnType = "DamageBurnLabel";
    private static readonly StringName CoveredType = "DamageCoveredLabel";

    private DamageNumberBoard _board = null!;
    private Label[] _labels = [];
    private Vector3[] _anchors = [];
    private Control _numbers = null!;
    private Camera3D? _camera;
    private PointerControl? _pointer;
    private GameEvents? _events;
    private Func<Guid, CombatTeam?> _teamOf = _ => null;
    private Func<Guid, Vector3?> _headOf = _ => null;

    [Export]
    public NodePath CameraPath { get; set; } = new();

    [Export]
    public NodePath PointerPath { get; set; } = new();

    /// <summary>Quanto dura un numero, in secondi: meno di uno.</summary>
    [Export]
    public double Seconds { get; set; }

    /// <summary>Quanti numeri possono stare a schermo insieme.</summary>
    [Export]
    public int Capacity { get; set; }

    /// <summary>Quante corsie ha ogni bersaglio, per i colpi ravvicinati.</summary>
    [Export]
    public int Lanes { get; set; }

    /// <summary>Di quanto sale un numero, in pixel su uno schermo di 1080 righe.</summary>
    [Export]
    public float RisePixels { get; set; }

    /// <summary>Il passo fra le corsie, in colonne e righe (<see cref="DamageNumberBoard.LaneOffset"/>), in pixel su uno schermo di 1080 righe.</summary>
    [Export]
    public Vector2 LaneStep { get; set; }

    /// <summary>A quanti metri dai piedi compare sopra un personaggio: sopra il suo nome, se è un compagno.</summary>
    [Export]
    public float BodyHeight { get; set; }

    /// <summary>A quanti metri sopra gli occhi compare sopra un nemico, che ha la sua altezza.</summary>
    [Export]
    public float AboveEyes { get; set; }

    /// <summary>Un numero è comparso sopra qualcuno (per chi lo guarda da fuori, come le prove).</summary>
    public event Action<Guid, DamageNumber>? NumberShown;

    /// <summary>I numeri a schermo, per posto.</summary>
    public DamageNumberBoard Board => _board;

    /// <summary>L'etichetta del posto <paramref name="slot"/>.</summary>
    public Label LabelAt(int slot) => _labels[slot];

    public override void _Ready()
    {
        _board = new DamageNumberBoard(Capacity, Lanes, Seconds);
        _numbers = GetNode<Control>("Numbers");
        _camera = GetNodeOrNull<Camera3D>(CameraPath);
        _pointer = GetNodeOrNull<PointerControl>(PointerPath);
        _labels = new Label[Capacity];
        _anchors = new Vector3[Capacity];
        for (var slot = 0; slot < Capacity; slot++)
        {
            var label = new Label
            {
                Name = $"Number{slot}",
                Visible = false,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            _numbers.AddChild(label);
            _labels[slot] = label;
        }
    }

    public override void _ExitTree() => Unbind();

    /// <summary>
    /// Da ora mostra i fatti di <paramref name="events"/>. <paramref name="teamOf"/> dice la squadra di chi combatte qui (<c>null</c> per chi non
    /// combatte qui, come i compagni sul client), <paramref name="headOf"/> il punto sopra la testa di chi si vede, da cui parte il numero (<c>null</c> se
    /// qui non si vede: <see cref="BodyHeight"/> e <see cref="AboveEyes"/>).
    /// </summary>
    public void Bind(GameEvents events, Func<Guid, CombatTeam?> teamOf, Func<Guid, Vector3?> headOf)
    {
        ArgumentNullException.ThrowIfNull(events);
        Unbind();
        (_events, _teamOf, _headOf) = (events, teamOf, headOf);
        events.BlowLanded += OnBlowLanded;
        events.CombatantDodged += OnDodged;
        events.CombatantHealed += OnHealed;
    }

    public override void _Process(double delta)
    {
        if (!GetTree().Paused)
        {
            _board.Advance(delta);
        }

        var shown = _events is not null && DamageNumberOptions.Shown && _pointer is not { IsScreenOpen: true } && _camera is not null;
        Visible = shown;
        if (!shown)
        {
            return;
        }

        var scale = _numbers.GetViewportRect().Size.Y / 1080f;
        for (var slot = 0; slot < _labels.Length; slot++)
        {
            var number = _board[slot];
            var label = _labels[slot];
            if (!number.IsLive || _camera!.IsPositionBehind(_anchors[slot]))
            {
                label.Visible = false;
                continue;
            }

            var (column, row) = DamageNumberBoard.LaneOffset(number.Lane);
            var lift = new Vector2(column * LaneStep.X, -((row * LaneStep.Y) + (number.Rise * RisePixels))) * scale;
            label.Position = _camera.UnprojectPosition(_anchors[slot]) + lift - (label.Size / 2f);
            label.Modulate = new Color(1f, 1f, 1f, number.Alpha);
            label.Visible = true;
        }
    }

    private void Show(Guid target, DamageNumber number)
    {
        if (!DamageNumberOptions.Shown || _headOf(target) is not { } head)
        {
            return;
        }

        var slot = _board.Add(target, number);
        _anchors[slot] = head;
        var label = _labels[slot];
        label.ThemeTypeVariation = number.Kind switch
        {
            DamageNumberKind.AllyDamage => AllyType,
            DamageNumberKind.Heal => HealType,
            DamageNumberKind.Parry => ParryType,
            DamageNumberKind.Dodge => DodgeType,
            DamageNumberKind.Burn => BurnType,
            DamageNumberKind.Covered => CoveredType,
            _ => EnemyType,
        };
        label.Text = number.Kind switch
        {
            DamageNumberKind.Heal => Tr(HealKey).Replace("{amount}", Value(number), StringComparison.Ordinal),
            DamageNumberKind.Parry => Tr(ParryKey),
            DamageNumberKind.Dodge => Tr(DodgeKey),
            DamageNumberKind.Covered => Tr(CoveredKey),
            _ => Value(number),
        };
        label.ResetSize();
        label.Visible = false;
        NumberShown?.Invoke(target, number);
    }

    private static string Value(DamageNumber number) => number.Value.ToString(CultureInfo.CurrentCulture);

    private void OnBlowLanded(CombatantDamaged damaged) => Show(damaged.TargetId, DamageNumber.Of(damaged, _teamOf(damaged.TargetId)));

    private void OnDodged(CombatantDodged dodged) => Show(dodged.TargetId, DamageNumber.Dodged);

    private void OnHealed(CombatantHealed healed) => Show(healed.TargetId, DamageNumber.Of(healed));

    private void Unbind()
    {
        if (_events is not null)
        {
            _events.BlowLanded -= OnBlowLanded;
            _events.CombatantDodged -= OnDodged;
            _events.CombatantHealed -= OnHealed;
            _events = null;
        }
    }
}
