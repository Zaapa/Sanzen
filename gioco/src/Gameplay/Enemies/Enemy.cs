using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay.Enemies;

/// <summary>
/// Un nemico in partita (SNZ-21): uno stadio di una specie di <c>specie.json</c>, col suo aspetto, il suo combattente di Sanzen.Core e il
/// suo cervello (<see cref="IEnemyBrain"/>). Il codice non conosce le specie: tutto viene dallo stadio (E-1).
/// <para>È un'entità dell'ospite (ARCHITETTURA §6.1): chi decide (l'ospite, o da soli questo PC) lo fa pensare con ciò che raccoglie
/// <see cref="EnemyPack"/>, lo muove, prepara l'attacco fino all'istante del colpo della sua abilità (<see cref="EnemyAttack"/>) e
/// colpisce come i giocatori (<see cref="AbilityCaster"/>); se l'attacco ha lo spostamento (<c>lunge</c>, SNZ-175), al distacco fissa
/// la direzione e porta il corpo in avanti con la strada dei dati. Gli altri PC lo vedono dove dice l'ospite, coi gesti che conta
/// (<see cref="Gestures"/>) e la vita che manda. A vita zero fa l'animazione della morte, e dopo <c>enemies.corpseSeconds</c> chi decide
/// lo toglie.</para>
/// <para>Se una sua botta è parata alla perfezione da uno scudo (SNZ-190) barcolla: chi decide interrompe l'attacco e lo tiene fermo finché le regole
/// dicono che barcolla (<see cref="Combatant.IsStaggered"/>), e su ogni PC il gesto si interrompe e il corpo ondeggia all'indietro
/// (<see cref="ShowStagger"/>).</para>
/// <para>Se lo stadio ha le tattiche (SNZ-223, <c>tactics</c>), chi decide lo fa schivare: quando un colpo sta per prenderlo il riflesso di
/// Sanzen.Core (<see cref="DodgeReflex"/>) dice se lo vede arrivare e da che parte va, e lui ci va per <c>dodgeSeconds</c>, senza che i colpi lo
/// tocchino. Gli altri PC lo vedono spostarsi dove dice l'ospite, e il velo della schivata arriva a tutti con la sua vita.</para>
/// <para>L'aspetto può avere, accanto a <c>Model</c>, un secondo <see cref="AnimationPlayer"/>, <c>Glow</c>, con animazioni degli stessi
/// nomi (le luci che pulsano, SNZ-175): parte insieme a quella del modello, se ce l'ha. Quello del boss si chiama <c>Lantern</c> (SNZ-40), e parte
/// senza mescolare: è il colore della luce.</para>
/// <para>Uno stadio con le mosse del boss (SNZ-40, <c>boss</c> in <c>specie.json</c>) non attacca con la prima abilità: le sue mosse le sceglie, le
/// esegue e le mostra <see cref="BossFighter"/>, e il numero dei gesti porta anche quale. Non lo sposta la spinta dei colpi (la sua resistenza), e
/// il congelamento ferma la sua mossa invece di toglierla.</para>
/// </summary>
public partial class Enemy : CharacterBody3D, IShownGestures, IShownMark
{
    /// <summary>Il tipo di entità replicata; il testo è <c>specie/stadio/identità</c>.</summary>
    public const string Kind = "enemy";

    private const string Scene = "res://scenes/gameplay/enemy.tscn";
    private const char Separator = '/';

    // Sotto questa velocità, in m/s, sta fermo.
    private const float StillSpeed = 0.3f;

    private static readonly StringName IdleClip = "idle";
    private static readonly StringName WalkClip = "walk";
    private static readonly StringName AttackClip = "attack";
    private static readonly StringName DeathClip = "death";

    // Come si vede che barcolla (SNZ-190), solo aspetto: per quanto ondeggia, di quanti gradi all'indietro al massimo, e quante volte.
    private const double StaggerShowSeconds = 0.6;
    private const float StaggerDegrees = 14f;
    private const float StaggerSways = 1.5f;

    private Simulation _simulation = null!;
    private GameEvents _events = null!;
    private EnemyParameters _parameters = null!;
    private Action<Enemy>? _gone;
    private AnimationPlayer? _animation;
    private AnimationPlayer? _glow;
    private bool _glowBlends = true;
    private Hurtbox _hurtbox = null!;
    private AbilityCaster _caster = null!;
    private CollisionShape3D _collision = null!;
    private Vector3 _lastPlace;
    private byte _shownGestures;
    private double _attackClock = -1;
    private AbilityDef? _attack;
    private bool _struck;
    private double _lungeShare;
    private Vector3 _lungeWay;
    private Guid _target;
    private Vector3 _targetAt;
    private double _corpse;
    private Vector3? _home;
    private EnemyPack? _pack;
    private StringName? _clip;
    private double _staggerShown = -1;
    private EnemyTactics? _tactics;
    private DodgeReflex? _reflex;
    private Vector3 _dodgeWay;
    private double _dodgeLeft;

    // La spinta di un colpo (SNZ-299): la velocità in piano e per quanto ancora.
    private Vector3 _pushVelocity;
    private double _pushLeft;

    /// <summary>Quanto in fretta si gira, in gradi al secondo.</summary>
    [Export]
    public float TurnDegreesPerSecond { get; set; }

    /// <summary>Quanto lo tira giù il peso, in m/s².</summary>
    [Export]
    public float Gravity { get; set; }

    /// <summary>A che altezza ha gli occhi, e da dove sente, in metri.</summary>
    [Export]
    public float EyeHeight { get; set; }

    /// <summary>In quanto un'animazione sfuma nell'altra, in secondi.</summary>
    [Export]
    public double BlendSeconds { get; set; }

    /// <summary>La specie.</summary>
    public SpeciesDef Species { get; private set; } = null!;

    /// <summary>Lo stadio, con i numeri, i sensi e il cervello.</summary>
    public StageDef Stage { get; private set; } = null!;

    /// <summary>Il combattente di Sanzen.Core, lo stesso su ogni PC.</summary>
    public Combatant Combatant { get; private set; } = null!;

    /// <summary>Se questo PC lo fa pensare e lo muove: l'ospite, o da soli.</summary>
    public bool IsDeciding { get; private set; }

    /// <summary>Il cervello dello stadio.</summary>
    public IEnemyBrain Brain { get; private set; } = null!;

    /// <summary>Ciò che ricorda il cervello.</summary>
    public AiMemory Memory { get; private set; } = AiMemory.Start;

    /// <summary>Che cosa ha deciso l'ultima volta; <c>null</c> finché non ha pensato.</summary>
    public AiIntent? Intent { get; private set; }

    /// <summary>
    /// L'icona sopra di lui (SNZ-222): chi lo fa pensare la ricava dal cervello a ogni passo (<see cref="Core.Rules.Ai.Awareness.Of"/>); sugli altri PC
    /// arriva con lo stato del nemico, nel byte di <see cref="Mark"/> (SNZ-234). La mostra <see cref="UI.AwarenessMarks"/>.
    /// </summary>
    public Awareness Awareness { get; set; }

    /// <summary>Le icone dei suoi stati, con l'arco che si svuota (SNZ-302): le legge <see cref="UI.AwarenessMarks"/>, una per nemico e riusata.</summary>
    public StatusDial StatusDial { get; } = new();

    /// <summary>L'icona in un byte (<see cref="IShownMark"/>, <see cref="Core.Rules.Ai.Awareness.Pack"/>): così la porta la rete.</summary>
    public byte Mark
    {
        get => Awareness.Pack();
        set => Awareness = Awareness.Unpack(value);
    }

    /// <summary>Il suo posto, dove torna; lo dà chi lo fa nascere, se no è dove nasce.</summary>
    public Vector3 Home
    {
        get => _home ?? GlobalPosition;
        set => _home = value;
    }

    /// <summary>I punti della sua pattuglia; vuoto se sta fermo.</summary>
    public IReadOnlyList<CoreVector3> Patrol { get; set; } = [];

    /// <summary>Quanti attacchi ha cominciato, modulo 256 (<see cref="IShownGestures"/>).</summary>
    public byte Gestures { get; set; }

    /// <summary>Quanti attacchi ha mostrato su questo PC.</summary>
    public int AttacksShown { get; private set; }

    /// <summary>Vero dalla morte, mentre sta a terra.</summary>
    public bool IsDying { get; private set; }

    /// <summary>Se sta preparando un attacco: dal gesto al colpo.</summary>
    public bool IsWindingUp => _attackClock >= 0 && !_struck;

    /// <summary>Se l'attacco lo sta portando in avanti (<c>lunge</c>): dal distacco alla fine della strada, con la direzione fissata.</summary>
    public bool IsLunging => _attackClock >= 0 && _attack?.Lunge is { } lunge && _attackClock >= lunge.TakeoffSeconds && _attackClock < lunge.EndSeconds;

    /// <summary>
    /// Come combatte (SNZ-223): di base le tattiche dello stadio; <c>null</c> combatte da fermo e non schiva, come prima. Le prove le tolgono a
    /// un nemico che deve stare davanti al personaggio.
    /// </summary>
    public EnemyTactics? Tactics
    {
        get => _tactics;
        set => (_tactics, _reflex) = (value, value is null ? null : new DodgeReflex(value));
    }

    /// <summary>Il caso delle schivate, fra 0 e 1 (SNZ-223): di base a caso davvero; una prova lo fissa.</summary>
    public Func<double> Roll { get; set; } = Random.Shared.NextDouble;

    /// <summary>Quante schivate ha fatto, su chi decide (SNZ-223).</summary>
    public int DodgesMade { get; private set; }

    /// <summary>Se sta schivando: da quando ha visto arrivare il colpo, per <c>dodgeSeconds</c> (SNZ-223).</summary>
    public bool IsDodging => _dodgeLeft > 0;

    /// <summary>Quante volte ha mostrato di barcollare su questo PC (SNZ-190).</summary>
    public int StaggersShown { get; private set; }

    /// <summary>Le mosse del boss (SNZ-40), se lo stadio ne ha; <c>null</c> per un nemico che attacca con la prima abilità.</summary>
    public BossFighter? Boss { get; private set; }

    /// <summary>Le animazioni delle sue luci (<c>Glow</c>, o <c>Lantern</c> del boss); <c>null</c> se l'aspetto non ne ha.</summary>
    public AnimationPlayer? Glow => _glow;

    /// <summary>L'ultima animazione fatta partire: <c>idle</c>, <c>walk</c>, <c>attack</c> o <c>death</c>.</summary>
    public string? Clip => _clip;

    /// <summary>L'animazione dell'aspetto; <c>null</c> se l'aspetto non ne ha.</summary>
    public AnimationPlayer? Animation => _animation;

    public HitFlash HitFlash => GetNode<HitFlash>("HitFlash");

    /// <summary>Dove ha gli occhi, nel mondo.</summary>
    public Vector3 Eyes => GlobalPosition + (Vector3.Up * EyeHeight);

    /// <summary>
    /// Il testo della sua entità. <paramref name="healthMultiplier"/> è quello dei giocatori collegati alla sua nascita (SNZ-22): chi lo fa nascere
    /// lo dice a tutti, così ogni PC gli dà la stessa vita massima; a 1 il testo non lo porta.
    /// </summary>
    public static string DetailOf(SpeciesId species, StageId stage, Guid id, double healthMultiplier = 1) =>
        $"{species.Value}{Separator}{stage.Value}{Separator}{id:D}"
        + (healthMultiplier == 1 ? string.Empty : $"{Separator}{healthMultiplier.ToString("R", CultureInfo.InvariantCulture)}");

    /// <summary>Il nemico dal testo della sua entità; <c>null</c> se il testo non nomina uno stadio dei dati o il suo cervello non c'è.</summary>
    /// <param name="detail">Il testo, da <see cref="DetailOf"/>.</param>
    /// <param name="simulation">La simulazione di questo PC.</param>
    /// <param name="events">I fatti, per il lampo dei colpi.</param>
    /// <param name="isDeciding">Se questo PC lo fa pensare.</param>
    /// <param name="gone">È morto e sta a terra da abbastanza: chi decide lo toglie per tutti.</param>
    public static Enemy? Create(string detail, Simulation simulation, GameEvents events, bool isDeciding, Action<Enemy> gone)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(events);
        var parts = (detail ?? string.Empty).Split(Separator);
        var healthMultiplier = 1.0;
        if (parts.Length is < 3 or > 4 || !Guid.TryParse(parts[2], out var id)
            || (parts.Length == 4 && (!double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out healthMultiplier) || !double.IsFinite(healthMultiplier) || healthMultiplier <= 0))
            || !simulation.Content.Species.TryGet(new SpeciesId(parts[0]), out var species) || species.StageOf(new StageId(parts[1])) is not { } stage
            || !simulation.Strategies.TryGet<IEnemyBrain>(stage.Brain, out var brain))
        {
            GD.PushError($"[nemici] nemico che questo PC non conosce: {detail}");
            return null;
        }

        var enemy = GameScenes.Instantiate<Enemy>(Scene);
        (enemy._simulation, enemy._events, enemy._parameters, enemy._gone) = (simulation, events, simulation.Content.Parameters.Enemies, gone);
        (enemy.Species, enemy.Stage, enemy.Brain, enemy.IsDeciding) = (species, stage, brain, isDeciding);
        enemy.Combatant = EnemyCombatants.Create(id, species, stage, healthMultiplier);
        enemy.Tactics = stage.Tactics;
        var look = GameScenes.Instantiate<Node3D>($"res://scenes/visual/{stage.Visual}.tscn");
        look.Name = "Visual";
        enemy.AddChild(look);
        if (stage.Body is { } body)
        {
            enemy.Fit(body);
        }

        if (stage.Boss is { } boss)
        {
            enemy.Boss = BossFighter.For(enemy, boss, simulation);
            enemy.AddChild(enemy.Boss);
        }

        return enemy;
    }

    // La capsula dello stadio al posto di quella della scena; quella da colpire resta più larga dello stesso tanto.
    private void Fit(EnemyBody body)
    {
        var collision = GetNode<CollisionShape3D>("Collision");
        var hurtbox = GetNode<CollisionShape3D>("Hurtbox/Collision");
        var margin = ((CapsuleShape3D)hurtbox.Shape).Radius - ((CapsuleShape3D)collision.Shape).Radius;
        var (radius, height) = ((float)body.Radius, (float)body.Height);
        collision.Shape = new CapsuleShape3D { Radius = radius, Height = height };
        collision.Position = Vector3.Up * (height / 2f);
        hurtbox.Shape = new CapsuleShape3D { Radius = radius + margin, Height = height + (2f * margin) };
        hurtbox.Position = Vector3.Up * (height / 2f);
        EyeHeight = (float)body.EyeHeight;
    }

    public override void _Ready()
    {
        _hurtbox = GetNode<Hurtbox>("Hurtbox");
        _caster = GetNode<AbilityCaster>("AbilityCaster");
        _collision = GetNode<CollisionShape3D>("Collision");
        _animation = GetNodeOrNull<AnimationPlayer>("Visual/Model/AnimationPlayer");
        _glow = GetNodeOrNull<AnimationPlayer>("Visual/Glow");
        if (_glow is null && GetNodeOrNull<AnimationPlayer>("Visual/Lantern") is { } lantern)
        {
            (_glow, _glowBlends) = (lantern, false); // la luce del boss non si mescola: è il suo colore (SNZ-40)
        }

        _simulation.State.Combat.Add(Combatant);
        _hurtbox.Combatant = Combatant;
        HitFlash.Bind(_events, Combatant.Id);
        if (IsDeciding)
        {
            _caster.Bind(_simulation, Combatant);
            Combatant.Evade = Evade;
            _events.CombatantKnockedBack += OnKnockedBack;
        }

        _home ??= GlobalPosition;
        _lastPlace = GlobalPosition;
        _shownGestures = Gestures;
        Play(IdleClip);
        _pack = GetTree().GetFirstNodeInGroup(EnemyPack.Group) as EnemyPack;
        _pack?.Join(this);
        if (!IsDeciding && Gestures != 0)
        {
            Boss?.Join(Gestures); // SNZ-394: chi entra a scontro in corso vede il buio che c'è già
        }
    }

    public override void _ExitTree()
    {
        _events.CombatantKnockedBack -= OnKnockedBack;
        _simulation.State.Combat.Remove(Combatant.Id);
        _pack?.Leave(this);
    }

    /// <summary>Su chi decide, a ogni passo: pensa con ciò che ha sentito e fa ciò che ha deciso. Restituisce la decisione.</summary>
    public AiIntent? Think(AiPerception perception, double delta)
    {
        if (!IsDeciding || IsDying || Combatant.Health.IsDead)
        {
            return null;
        }

        var at = GlobalPosition;
        _reflex?.Step(delta);
        var self = new EnemySelf(ToCore(at), GlobalRotation.Y, ToCore(Home), Patrol, Stage.Senses, AttackRange, Memory)
        {
            Id = Combatant.Id,
            Tactics = Tactics,
            Chance = Roll(),
            HealthShare = Combatant.Health.Max > 0 ? (double)Combatant.Health.Current / Combatant.Health.Max : 0,
            IsAttackReady = Boss?.IsReady ?? Combatant.Abilities.IsReady(Stage.Abilities[0]),
            TauntedBy = Combatant.Statuses.TauntedBy, // provocato dal balzo del protettore (SNZ-300)
        };
        var intent = Brain.Decide(perception, self);
        (Memory, Intent, Awareness) = (intent.Memory, intent, Awareness.Of(intent.Memory, _parameters));
        Execute(intent, perception, delta);
        return intent;
    }

    // L'attacco: la prima abilità dello stadio.
    private AbilityDef Attack => _simulation.Content.Abilities.Get(Stage.Abilities[0]);

    /// <summary>Fin dove arriva il suo attacco, in metri: la portata della prima abilità dello stadio e la strada che fa prima del colpo.</summary>
    public double Reach => Boss?.EngageMetres ?? EnemyAttack.Reach(Attack, _parameters);

    /// <summary>Quanto dura il gesto che prepara un attacco, in secondi: l'istante del colpo dell'abilità, o <c>enemies.windupSeconds</c>.</summary>
    public double WindupSeconds => Boss?.StrikeSeconds ?? EnemyAttack.StrikeSeconds(Attack, _parameters);

    // Da dove attacca: la portata, un poco meno per arrivare davvero (enemies.attackReach); il boss da dove comincia le sue mosse.
    private double AttackRange => Boss?.EngageMetres ?? Reach * _parameters.AttackReach;

    /// <summary>Chi colpisce per lui: le mosse del boss lo usano (SNZ-40).</summary>
    internal AbilityCaster Caster => _caster;

    /// <summary>Il branco del luogo, se c'è: l'Editto del boss ci fa nascere i suoi (SNZ-40).</summary>
    internal EnemyPack? Pack => _pack;

    private void Execute(AiIntent intent, AiPerception perception, double delta)
    {
        var seconds = (float)delta;
        if (_pushLeft > 0)
        {
            // Spinto via da un colpo (SNZ-299): l'attacco in preparazione è perso, e va dove lo porta la spinta.
            (_attackClock, _attack) = (-1, null);
            _pushLeft -= delta;
            Velocity = _pushVelocity with { Y = IsOnFloor() ? 0f : Velocity.Y - (Gravity * seconds) };
            SlideOutsideShelter(seconds);
            return;
        }

        if (Boss is { } fighter)
        {
            // Il boss (SNZ-40): barcollando o congelato la sua mossa si ferma, non si toglie; rallentato va più piano. Se il gruppo è tutto KO lo
            // scontro è perso: non comincia altre mosse, e finita quella in corso torna calmo (SNZ-399).
            var lost = _pack?.IsLost(this) == true;
            if (lost)
            {
                fighter.Calm();
            }

            var paused = Combatant.IsStaggered || Combatant.Statuses.IsFrozen;
            if (!paused && !lost && intent.Attack is { } prey && fighter.IsReady)
            {
                fighter.Begin(prey, PlaceOf(perception, prey) ?? GlobalPosition, perception.Allies.Count, Roll());
            }

            var (busy, along, facing) = fighter.Step(perception, delta, paused ? 0 : Combatant.Statuses.PaceShare, Roll);
            if (busy || paused)
            {
                Turn(facing, seconds);
                Velocity = along with { Y = IsOnFloor() ? 0f : Velocity.Y - (Gravity * seconds) };
                SlideOutsideShelter(seconds);
                return;
            }
        }

        if (Combatant.IsStaggered || Combatant.Statuses.IsFrozen)
        {
            // Barcolla (SNZ-190), o è congelato (SNZ-298): l'attacco è finito, e sta dov'è.
            (_attackClock, _attack) = (-1, null);
            Velocity = Vector3.Zero with { Y = IsOnFloor() ? 0f : Velocity.Y - (Gravity * seconds) };
            SlideOutsideShelter(seconds);
            return;
        }

        // Rallentato o col gelo (SNZ-298): il passo e il ritmo dell'attacco perdono la loro parte.
        var pace = Combatant.Statuses.PaceShare;
        var velocity = Vector3.Zero;
        Vector3? face = intent.LookAt is { } look ? FromCore(look) : intent.Destination is { } to ? FromCore(to) : null;
        if (_dodgeLeft > 0 && Tactics is { } tactics)
        {
            // Schiva (SNZ-223): dritto dove ha deciso il riflesso, con la strada dei dati, guardando ancora chi combatte.
            velocity = _dodgeWay * (float)(tactics.DodgeMetres / tactics.DodgeSeconds);
            _dodgeLeft = Math.Max(0, _dodgeLeft - delta);
        }
        else if (_attackClock >= 0 && _attack is { } attack)
        {
            velocity = Attacking(attack, perception, delta * pace) * (float)pace;
            face = attack.Lunge is { } lunge && _attackClock >= lunge.TakeoffSeconds ? GlobalPosition + _lungeWay : _targetAt;
        }
        else if (Boss is null && intent.Attack is { } target && Combatant.Abilities.IsReady(Stage.Abilities[0]))
        {
            (_attackClock, _attack, _struck, _target, _targetAt) = (0, Attack, false, target, PlaceOf(perception, target) ?? GlobalPosition);
            Gestures++;
        }
        else if (intent.Destination is { } destination && intent.Pace != AiPace.Stand)
        {
            var way = (FromCore(destination) - GlobalPosition) with { Y = 0f };
            var speed = (float)(Stage.BaseStats.MoveSpeed * (intent.Pace == AiPace.Run ? 1 : _parameters.WalkShare) * pace);
            velocity = way.LengthSquared() > 1e-6f ? way.Normalized() * speed : Vector3.Zero;
        }

        Turn(face, seconds);
        Velocity = velocity with { Y = IsOnFloor() ? 0f : Velocity.Y - (Gravity * seconds) };
        SlideOutsideShelter(seconds);
    }

    // Il passo, ma non dentro una stanza di riposo (SNZ-171): il nemico si ferma alla soglia, e cade o sale come prima.
    private void SlideOutsideShelter(float seconds)
    {
        var to = GlobalPosition + ((Velocity with { Y = 0f }) * seconds);
        if (_simulation.State.Shelters.Blocks(Combatant.LocationId, ToCore(GlobalPosition), ToCore(to)))
        {
            Velocity = Vector3.Zero with { Y = Velocity.Y };
        }

        MoveAndSlide();
    }

    // Si gira verso face, se c'è, non più in fretta di TurnDegreesPerSecond.
    private void Turn(Vector3? face, float seconds)
    {
        if (face is { } towards && (towards - GlobalPosition) with { Y = 0f } is var flat && flat.LengthSquared() > 1e-4f)
        {
            var wanted = Mathf.Atan2(-flat.X, -flat.Z);
            var turn = Mathf.DegToRad(TurnDegreesPerSecond) * seconds;
            var yaw = Rotation.Y + Mathf.Clamp(Mathf.Wrap(wanted - Rotation.Y, -Mathf.Pi, Mathf.Pi), -turn, turn);
            Rotation = new Vector3(0f, yaw, 0f);
        }
    }

    /// <summary>Quante volte è stato spinto via da un colpo (SNZ-299), su chi decide.</summary>
    public int KnockedBack { get; private set; }

    // Su chi decide: un colpo lo spinge via (SNZ-299), in piano, lontano da dove è partito; dritto all'indietro se è partito da dove sta lui.
    private void OnKnockedBack(CombatantKnockedBack knocked)
    {
        if (knocked.TargetId != Combatant.Id || IsDying)
        {
            return;
        }

        var away = (GlobalPosition - FromCore(knocked.From)) with { Y = 0f };
        away = away.LengthSquared() > 1e-6f ? away.Normalized() : GlobalBasis.Z;
        (_pushVelocity, _pushLeft) = (away * (float)(knocked.Metres / knocked.Seconds), knocked.Seconds);
        KnockedBack++;
    }

    // Su chi decide, quando un colpo di attacker sta per prenderlo (Combatant.Evade): se lo vede arrivare e il caso vuole, lo schiva. I secondi
    // in cui i colpi non lo toccano; 0 se non schiva.
    private double Evade(Combatant attacker)
    {
        if (_reflex is null || Tactics is not { } tactics || IsDying || !IsInsideTree())
        {
            return 0;
        }

        var isBusy = _attackClock >= 0 || _dodgeLeft > 0 || Combatant.IsStaggered || Combatant.Statuses.IsFrozen;
        if (_reflex.TryDodge(Stage.Senses, ToCore(GlobalPosition), GlobalRotation.Y, attacker.Position, isBusy, Roll(), Roll()) is not { } way)
        {
            return 0;
        }

        (_dodgeWay, _dodgeLeft) = (FromCore(way), tactics.DodgeSeconds);
        DodgesMade++;
        return tactics.DodgeSeconds;
    }

    // Un passo dell'attacco: fino al distacco resta fermo, girato verso chi colpirà; dal distacco va dritto con la strada dei dati,
    // accorciata se il bersaglio è più vicino, e chi si sposta di lato lo schiva. Il colpo all'istante dell'abilità. Restituisce la velocità.
    private Vector3 Attacking(AbilityDef attack, AiPerception perception, double delta)
    {
        var (before, strike) = (_attackClock, EnemyAttack.StrikeSeconds(attack, _parameters));
        _attackClock += delta;
        var velocity = Vector3.Zero;
        if (attack.Lunge is { } lunge)
        {
            if (before < lunge.TakeoffSeconds)
            {
                _targetAt = PlaceOf(perception, _target) ?? _targetAt;
            }

            if (before < lunge.TakeoffSeconds && _attackClock >= lunge.TakeoffSeconds)
            {
                var way = (_targetAt - GlobalPosition) with { Y = 0f };
                _lungeWay = way.LengthSquared() > 1e-6f ? way.Normalized() : -GlobalBasis.Z;
                _lungeShare = EnemyAttack.LungeShare(lunge, strike, way.Length());
            }

            if (_attackClock > lunge.TakeoffSeconds)
            {
                var metres = EnemyAttack.LungeMetres(lunge, _lungeShare, Math.Max(before, lunge.TakeoffSeconds), _attackClock);
                velocity = _lungeWay * (float)(metres / Math.Max(delta, 1e-3));
            }
        }
        else if (!_struck)
        {
            _targetAt = PlaceOf(perception, _target) ?? _targetAt;
        }

        if (!_struck && _attackClock >= strike)
        {
            _struck = true;
            Strike(attack);
        }

        if (_attackClock >= EnemyAttack.BusySeconds(attack, _parameters))
        {
            (_attackClock, _attack) = (-1, null);
        }

        return velocity;
    }

    // Il colpo, all'istante dell'abilità: come i giocatori, verso chi colpisce o, se balza, dritto dove balza.
    private void Strike(AbilityDef attack)
    {
        var way = attack.Lunge is not null ? _lungeWay : _targetAt - GlobalPosition;
        _caster.Cast(attack.Id, new AimDirection(Mathf.Atan2(-way.X, -way.Z), 0f));
    }

    public override void _PhysicsProcess(double delta)
    {
        var at = GlobalPosition;
        var speed = ((at - _lastPlace) with { Y = 0f }).Length() / (float)Math.Max(delta, 1e-3);
        _lastPlace = at;
        if (!IsDeciding)
        {
            // Sui client il combattente sta dove l'ospite fa vedere il nemico: da lì arriva il segno di un suo colpo (OffscreenMarks).
            Combatant.MoveTo(Combatant.LocationId, ToCore(at));
        }

        if (IsDying)
        {
            _corpse -= delta;
            if (_corpse <= 0 && IsDeciding)
            {
                var gone = _gone;
                _gone = null;
                gone?.Invoke(this);
            }

            return;
        }

        if (Combatant.Health.IsDead && _events.IsBlowComing?.Invoke(Combatant.Id) != true)
        {
            Die();
            return;
        }

        Sway(delta);
        if (Gestures != _shownGestures)
        {
            _shownGestures = Gestures;
            if (Boss is { } boss)
            {
                boss.Show(Gestures); // quale gesto lo dice il byte stesso (SNZ-40); il byte calmo non è un gesto (SNZ-399)
                if (!BossShow.IsEngaged(Gestures))
                {
                    return;
                }
            }
            else
            {
                _animation?.Stop();
                Play(AttackClip);
            }

            AttacksShown++;
            _pack?.ShowAttack(this);
            return;
        }

        if (_animation is null || (_clip == AttackClip && _animation.IsPlaying()) || Boss?.HoldsClip == true)
        {
            return;
        }

        var clip = speed > StillSpeed ? WalkClip : IdleClip;
        if (_clip != clip)
        {
            Play(clip);
        }
    }

    /// <summary>Su ogni PC: una sua botta è stata parata alla perfezione (SNZ-190). Il gesto dell'attacco si interrompe e il corpo ondeggia all'indietro.</summary>
    public void ShowStagger()
    {
        if (IsDying)
        {
            return;
        }

        StaggersShown++;
        _staggerShown = 0;
        _animation?.Stop();
        Play(IdleClip);
    }

    // L'ondeggiare di chi barcolla: all'indietro e di nuovo, sempre meno.
    private void Sway(double delta)
    {
        if (_staggerShown < 0 || GetNodeOrNull<Node3D>("Visual") is not { } look)
        {
            return;
        }

        _staggerShown += delta;
        var share = (float)Math.Min(1, _staggerShown / StaggerShowSeconds);
        var lean = share >= 1f ? 0f : Mathf.DegToRad(StaggerDegrees) * (1f - share) * Mathf.Sin(share * StaggerSways * Mathf.Tau);
        look.Rotation = look.Rotation with { X = Mathf.Abs(lean) };
        _staggerShown = share >= 1f ? -1 : _staggerShown;
    }

    // Su ogni PC: l'animazione dell'aspetto, e quella delle sue luci, se ce l'ha.
    private void Play(StringName clip)
    {
        _clip = clip;
        _animation?.Play(clip, BlendSeconds);
        if (_glow?.HasAnimation(clip) == true)
        {
            _glow.Play(clip, _glowBlends ? BlendSeconds : 0);
        }
    }

    /// <summary>
    /// Su ogni PC, un gesto del boss (SNZ-40): la clip <paramref name="model"/> del modello, mescolata in <paramref name="blend"/> secondi, e insieme
    /// <paramref name="lantern"/> della luce, che non si mescola. Partono e si interrompono insieme.
    /// </summary>
    internal void PlayBoss(string model, string lantern, double blend)
    {
        _clip = model;
        _animation?.Play(model, blend);
        if (_glow?.HasAnimation(lantern) == true)
        {
            _glow.Play(lantern, 0);
        }
    }

    /// <summary>Su ogni PC: le animazioni vanno al passo <paramref name="pace"/> del combattente, rallentato o fermo (SNZ-40, il gelo sul boss).</summary>
    internal void ShowPace(float pace)
    {
        if (_animation is not null && _clip != DeathClip)
        {
            _animation.SpeedScale = pace;
        }

        if (_glow is not null && _clip != DeathClip)
        {
            _glow.SpeedScale = pace;
        }
    }

    private void Die()
    {
        IsDying = true;
        (_attackClock, _attack, _dodgeLeft) = (-1, null, 0);
        _corpse = _parameters.CorpseSeconds;
        _hurtbox.Combatant = null;
        _collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        if (Boss is { } boss)
        {
            boss.Fell(); // la luce torna; e il branco lo dice a chi apre l'uscita (SNZ-40)
            ShowPace(1f);
        }

        Play(DeathClip);
        _pack?.Leave(this);
        if (Boss is not null)
        {
            _pack?.BossFell?.Invoke(this);
        }
    }

    private static Vector3? PlaceOf(AiPerception perception, Guid id)
    {
        for (var index = 0; index < perception.Players.Count; index++)
        {
            if (perception.Players[index].Id == id)
            {
                return FromCore(perception.Players[index].Position);
            }
        }

        return null;
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    private static Vector3 FromCore(CoreVector3 vector) => new(vector.X, vector.Y, vector.Z);
}
