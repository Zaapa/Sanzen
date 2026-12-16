using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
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
/// <see cref="EnemyPack"/>, lo muove, prepara l'attacco per <c>enemies.windupSeconds</c> e colpisce con la sua abilità come i
/// giocatori (<see cref="AbilityCaster"/>). Gli altri PC lo vedono dove dice l'ospite, coi gesti che conta (<see cref="Gestures"/>) e
/// la vita che manda. A vita zero fa l'animazione della morte, e dopo <c>enemies.corpseSeconds</c> chi decide lo toglie.</para>
/// </summary>
public partial class Enemy : CharacterBody3D, IShownGestures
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

    private Simulation _simulation = null!;
    private GameEvents _events = null!;
    private EnemyParameters _parameters = null!;
    private Action<Enemy>? _gone;
    private AnimationPlayer? _animation;
    private Hurtbox _hurtbox = null!;
    private AbilityCaster _caster = null!;
    private CollisionShape3D _collision = null!;
    private Vector3 _lastPlace;
    private byte _shownGestures;
    private double _windup;
    private Guid _target;
    private Vector3 _targetAt;
    private double _corpse;
    private Vector3? _home;
    private EnemyPack? _pack;
    private StringName? _clip;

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

    /// <summary>Se sta preparando un attacco.</summary>
    public bool IsWindingUp => _windup > 0;

    /// <summary>L'ultima animazione fatta partire: <c>idle</c>, <c>walk</c>, <c>attack</c> o <c>death</c>.</summary>
    public string? Clip => _clip;

    /// <summary>L'animazione dell'aspetto; <c>null</c> se l'aspetto non ne ha.</summary>
    public AnimationPlayer? Animation => _animation;

    public HitFlash HitFlash => GetNode<HitFlash>("HitFlash");

    /// <summary>Dove ha gli occhi, nel mondo.</summary>
    public Vector3 Eyes => GlobalPosition + (Vector3.Up * EyeHeight);

    /// <summary>Il testo della sua entità.</summary>
    public static string DetailOf(SpeciesId species, StageId stage, Guid id) => $"{species.Value}{Separator}{stage.Value}{Separator}{id:D}";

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
        if (parts.Length != 3 || !Guid.TryParse(parts[2], out var id)
            || !simulation.Content.Species.TryGet(new SpeciesId(parts[0]), out var species) || species.StageOf(new StageId(parts[1])) is not { } stage
            || !simulation.Strategies.TryGet<IEnemyBrain>(stage.Brain, out var brain))
        {
            GD.PushError($"[nemici] nemico che questo PC non conosce: {detail}");
            return null;
        }

        var enemy = GameScenes.Instantiate<Enemy>(Scene);
        (enemy._simulation, enemy._events, enemy._parameters, enemy._gone) = (simulation, events, simulation.Content.Parameters.Enemies, gone);
        (enemy.Species, enemy.Stage, enemy.Brain, enemy.IsDeciding) = (species, stage, brain, isDeciding);
        enemy.Combatant = EnemyCombatants.Create(id, species, stage, simulation.Content.Parameters.Progression);
        var look = GameScenes.Instantiate<Node3D>($"res://scenes/visual/{stage.Visual}.tscn");
        look.Name = "Visual";
        enemy.AddChild(look);
        return enemy;
    }

    public override void _Ready()
    {
        _hurtbox = GetNode<Hurtbox>("Hurtbox");
        _caster = GetNode<AbilityCaster>("AbilityCaster");
        _collision = GetNode<CollisionShape3D>("Collision");
        _animation = GetNodeOrNull<AnimationPlayer>("Visual/Model/AnimationPlayer");
        _simulation.State.Combat.Add(Combatant);
        _hurtbox.Combatant = Combatant;
        HitFlash.Bind(_events, Combatant.Id);
        if (IsDeciding)
        {
            _caster.Bind(_simulation, Combatant);
        }

        _home ??= GlobalPosition;
        _lastPlace = GlobalPosition;
        _shownGestures = Gestures;
        Play(IdleClip);
        _pack = GetTree().GetFirstNodeInGroup(EnemyPack.Group) as EnemyPack;
        _pack?.Join(this);
    }

    public override void _ExitTree()
    {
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
        var self = new EnemySelf(ToCore(at), GlobalRotation.Y, ToCore(Home), Patrol, Stage.Senses, AttackRange, Memory);
        var intent = Brain.Decide(perception, self);
        (Memory, Intent) = (intent.Memory, intent);
        Execute(intent, perception, delta);
        return intent;
    }

    /// <summary>Fin dove arriva il suo attacco, in metri: la portata della prima abilità dello stadio.</summary>
    public double Reach => _simulation.Content.Abilities.Get(Stage.Abilities[0]).Targeting.Range;

    /// <summary>Quanto dura il gesto che prepara un attacco, in secondi (<c>enemies.windupSeconds</c>).</summary>
    public double WindupSeconds => _parameters.WindupSeconds;

    // Da dove attacca: la portata, un poco meno per arrivare davvero (enemies.attackReach).
    private double AttackRange => Reach * _parameters.AttackReach;

    private void Execute(AiIntent intent, AiPerception perception, double delta)
    {
        var seconds = (float)delta;
        var velocity = Vector3.Zero;
        Vector3? face = intent.LookAt is { } look ? FromCore(look) : intent.Destination is { } to ? FromCore(to) : null;
        if (_windup > 0)
        {
            // Mentre prepara il colpo resta fermo, girato verso chi colpirà.
            _windup -= delta;
            _targetAt = PlaceOf(perception, _target) ?? _targetAt;
            face = _targetAt;
            if (_windup <= 0)
            {
                Strike();
            }
        }
        else if (intent.Attack is { } target && Combatant.Abilities.IsReady(Stage.Abilities[0]))
        {
            (_windup, _target, _targetAt) = (_parameters.WindupSeconds, target, PlaceOf(perception, target) ?? GlobalPosition);
            Gestures++;
        }
        else if (intent.Destination is { } destination && intent.Pace != AiPace.Stand)
        {
            var way = (FromCore(destination) - GlobalPosition) with { Y = 0f };
            var speed = (float)(Stage.BaseStats.MoveSpeed * (intent.Pace == AiPace.Run ? 1 : _parameters.WalkShare));
            velocity = way.LengthSquared() > 1e-6f ? way.Normalized() * speed : Vector3.Zero;
        }

        if (face is { } towards && (towards - GlobalPosition) with { Y = 0f } is var flat && flat.LengthSquared() > 1e-4f)
        {
            var wanted = Mathf.Atan2(-flat.X, -flat.Z);
            var turn = Mathf.DegToRad(TurnDegreesPerSecond) * seconds;
            var yaw = Rotation.Y + Mathf.Clamp(Mathf.Wrap(wanted - Rotation.Y, -Mathf.Pi, Mathf.Pi), -turn, turn);
            Rotation = new Vector3(0f, yaw, 0f);
        }

        Velocity = velocity with { Y = IsOnFloor() ? 0f : Velocity.Y - (Gravity * seconds) };
        MoveAndSlide();
    }

    // Il colpo, alla fine del gesto: con l'abilità, come i giocatori.
    private void Strike()
    {
        var way = _targetAt - GlobalPosition;
        _caster.Cast(Stage.Abilities[0], new AimDirection(Mathf.Atan2(-way.X, -way.Z), 0f));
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

        if (Gestures != _shownGestures)
        {
            _shownGestures = Gestures;
            AttacksShown++;
            _animation?.Stop();
            Play(AttackClip);
            _pack?.ShowAttack(this);
            return;
        }

        if (_animation is null || _clip == AttackClip && _animation.IsPlaying())
        {
            return;
        }

        var clip = speed > StillSpeed ? WalkClip : IdleClip;
        if (_clip != clip)
        {
            Play(clip);
        }
    }

    // Su ogni PC: l'animazione dell'aspetto, se ce l'ha.
    private void Play(StringName clip)
    {
        _clip = clip;
        _animation?.Play(clip, BlendSeconds);
    }

    private void Die()
    {
        IsDying = true;
        _windup = 0;
        _corpse = _parameters.CorpseSeconds;
        _hurtbox.Combatant = null;
        _collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        Play(DeathClip);
        _pack?.Leave(this);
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
