using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay.Enemies;

/// <summary>
/// Le mosse di un boss (SNZ-40), accanto al suo <see cref="Enemy"/>: le regole sono di Sanzen.Core (<see cref="BossMoves"/>, <see cref="BossRing"/>,
/// <see cref="BossShow"/>) e i numeri dei dati (<see cref="BossDef"/>); qui si eseguono e si mostrano. Il codice non conosce il Re dei Lumi: conosce i
/// tipi di mossa.
/// <para><b>Su chi decide</b> (l'ospite, o da soli questo PC): quando il cervello vuole attaccare sceglie la mossa (<see cref="Begin"/>) e la porta
/// avanti col suo tempo, che il rallentamento e il gelo accorciano e il congelamento ferma (<see cref="Step"/>). La Giravolta avanza dritta con
/// <c>MoveAndSlide</c>, quindi non passa i muri, e colpisce coi colpi della sua abilità a colpi; se va a vuoto può inciampare, e per la durata
/// dell'inciampo è scoperto (<see cref="Combatant.Expose"/>). Il Salto fa partire l'anello di fuoco, che brucia chi ha i piedi a terra. L'Editto fa
/// nascere i suoi ai punti <c>editto</c> della sala. Il buio lo fa riapparire in un punto libero lontano dai giocatori, e si riaccende col colore
/// della mossa dopo, che parte appena finita la riaccensione.</para>
/// <para><b>Su ogni PC</b> il gesto arriva nel byte dei gesti del nemico (<see cref="Show"/>): le due animazioni insieme, quella del modello e quella
/// della luce (<c>Lantern</c>, che cambia il colore, senza mescolare), l'anello che si allarga, e il buio: le luci attorno a lui si spengono e
/// l'ambiente si fa nero, e restano i suoi occhi, che fanno luce da sé. Così tutti vedono le stesse mosse, gli stessi colori e lo stesso buio.</para>
/// <para>Dalla SNZ-394 il buio è nero per davvero: sopra il mondo il velo (<see cref="BossVeil"/>) lascia solo i suoi occhi, per almeno 3 s, col
/// lampo breve prima dell'attacco; quando lo dicono le regole (<see cref="BossDarkness"/>), contando dal gesto che arriva. Chi entra mentre è buio
/// lo vede subito (<see cref="Join"/>). L'Editto chiama di più con più giocatori, e mai più di quanti ne vuole vivi insieme (<see cref="BossMoves.Summoned"/>).</para>
/// </summary>
public partial class BossFighter : Node
{
    public const string NodeName = "BossFighter";

    private const string RingScene = "res://scenes/gameplay/fire_ring.tscn";

    // Dove cerca un punto per riapparire: giri attorno al suo posto, a questi raggi, con tanti punti per giro.
    private static readonly float[] ReappearRadii = [4f, 7f, 10f, 13f, 16f];
    private const int ReappearSpokes = 16;

    // Il punto per riapparire: il pavimento sotto, piano, e il corpo che ci sta, poco sopra.
    private const float ProbeUp = 3f;
    private const float ProbeDown = 8f;
    private const float FlatUp = 0.8f;
    private const float OverGround = 0.15f;
    private const uint Solid = 1 | 2;

    // Senza i punti editto, a quanti metri attorno a lui nascono quelli che chiama.
    private const float AroundMetres = 3f;

    // Quanto si guarda sotto i piedi di chi l'anello può bruciare.
    private const float FeetProbe = 6f;

    private Enemy _enemy = null!;
    private BossDef _boss = null!;
    private Simulation _simulation = null!;

    // Chi decide.
    private Phase _phase;
    private int _move = -1;
    private int _next = -1;
    private double _clock;
    private bool _engaged;
    private double _rest;
    private bool _cast;
    private bool _acted;
    private int _hitsBefore;
    private Vector3 _way;
    private Guid _target;
    private Vector3 _targetAt;
    private int _counter;
    private BossMoveKind? _last;
    private Vector3 _ringCentre;
    private double _ring = -1;
    private BossRingDef? _ringDef;
    private Combatant? _ringCaster;
    private Core.Data.Ids.AbilityId _ringAbility;
    private readonly HashSet<Guid> _burnt = [];
    private readonly List<CoreVector3> _free = [];
    private readonly List<CoreVector3> _players = [];
    private readonly List<Enemy> _summoned = [];
    private int _forced = -1;

    // Su ogni PC.
    private BossShow _shown;
    private double _showClock = -1;
    private double _showLength;
    private bool _ringShown;
    private bool _isDark;
    private bool _lightsOff;
    private BossVeil? _veil;
    private readonly List<Light3D> _darkened = [];
    private Godot.Environment? _environment;
    private float _ambient;

    private enum Phase
    {
        Idle,
        Move,
        Stumble,
        Dark,
        Relight,
    }

    /// <summary>Il boss dei dati.</summary>
    public BossDef Boss => _boss;

    /// <summary>Su chi decide: se può cominciare una mossa.</summary>
    public bool IsReady => _phase == Phase.Idle && _rest <= 0;

    /// <summary>Su chi decide: se sta facendo una mossa, l'inciampo, il buio o la riaccensione.</summary>
    public bool IsBusy => _phase != Phase.Idle;

    /// <summary>Su chi decide: la mossa in corso, col suo numero in <see cref="BossDef.Moves"/>; −1 se non ce n'è una.</summary>
    public int Move => _phase == Phase.Idle ? -1 : _move;

    /// <summary>Su chi decide: quante mosse ha cominciato, e quante volte è inciampato.</summary>
    public (int Moves, int Stumbles) Made { get; private set; }

    /// <summary>Su chi decide: quante volte l'anello ha bruciato qualcuno, e quanti ne ha chiamati l'Editto.</summary>
    public (int Burnt, int Summoned) Done { get; private set; }

    /// <summary>
    /// Su ogni PC: se lo scontro è in corso, dalla prima mossa finché il boss non cade o lo scontro non è perso (SNZ-399); lo dice il byte dei gesti
    /// che manda chi decide, quindi lo sa anche chi entra dopo (<see cref="Join"/>).
    /// </summary>
    public bool IsEngaged => _engaged;

    /// <summary>Su ogni PC: l'ultimo gesto mostrato.</summary>
    public BossShow Shown => _shown;

    /// <summary>Su ogni PC: se è buio, dal lampione spento fino alla riaccensione.</summary>
    public bool IsDark => _isDark;

    /// <summary>Su ogni PC: quante luci ha spento il buio.</summary>
    public int Darkened => _darkened.Count;

    /// <summary>Su ogni PC: come si vede adesso la sala (SNZ-394).</summary>
    public BossShade Shade { get; private set; }

    /// <summary>Su ogni PC: il velo nero, se il buio l'ha già messo.</summary>
    public BossVeil? Veil => _veil;

    /// <summary>Su chi decide: quanti di quelli chiamati dall'Editto sono vivi.</summary>
    public int SummonedAlive => AliveSummoned();

    /// <summary>
    /// Su chi decide, per la console di prova (SNZ-394): da adesso le sue mosse sono solo quella col numero <paramref name="move"/> in
    /// <see cref="BossDef.Moves"/>, quando il cervello vuole attaccare; dopo il buio, che non segue il buio, la prima mossa con la riaccensione. Falso
    /// se il numero non c'è.
    /// </summary>
    public bool Force(int move)
    {
        if (move < 0 || move >= _boss.Moves.Count)
        {
            return false;
        }

        _forced = move;
        return true;
    }

    /// <summary>Su ogni PC: se il gesto mostrato tiene ancora la sua animazione, e il nemico non torna a stare fermo o a camminare.</summary>
    public bool HoldsClip => _isDark || (_showClock >= 0 && _showClock < _showLength);

    /// <summary>Da quanti metri dal bersaglio comincia una mossa.</summary>
    public double EngageMetres => _boss.EngageMetres;

    /// <summary>Su ogni PC: fra quanti secondi dall'inizio del gesto mostrato arriva il primo colpo, per il segno da fuori schermo (T-070).</summary>
    public double StrikeSeconds { get; private set; }

    /// <summary>Lo mette accanto al nemico <paramref name="enemy"/>, col boss <paramref name="boss"/>.</summary>
    public static BossFighter For(Enemy enemy, BossDef boss, Simulation simulation)
    {
        ArgumentNullException.ThrowIfNull(enemy);
        return new BossFighter { Name = NodeName, _enemy = enemy, _boss = boss, _simulation = simulation };
    }

    public override void _ExitTree() => Relight();

    // ---------------------------------------------------------------------------------------------- chi decide

    /// <summary>
    /// Su chi decide, quando il cervello vuole attaccare <paramref name="target"/>, che sta in <paramref name="targetAt"/>: sceglie la mossa e la
    /// comincia. Falso se nessuna va bene da lì.
    /// </summary>
    public bool Begin(Guid target, Vector3 targetAt, int allies, double roll)
    {
        if (!IsReady)
        {
            return false;
        }

        var distance = Flat(targetAt - _enemy.GlobalPosition);
        var move = _forced >= 0 ? _forced : BossMoves.Choose(_boss, distance, roll, _last, Math.Max(allies, AliveSummoned()));
        if (move < 0)
        {
            return false;
        }

        (_target, _targetAt) = (target, targetAt);
        Start(move);
        return true;
    }

    /// <summary>
    /// Su chi decide, a ogni passo: il tempo della mossa, a <paramref name="pace"/> (0 congelato), con ciò che sente <paramref name="perception"/>; e
    /// l'anello, che brucia anche finita la mossa. Restituisce se è impegnato, la velocità in piano e dove guarda.
    /// </summary>
    public (bool Busy, Vector3 Velocity, Vector3? Face) Step(AiPerception perception, double delta, double pace, Func<double> roll)
    {
        ArgumentNullException.ThrowIfNull(perception);
        ArgumentNullException.ThrowIfNull(roll);
        BurnWithTheRing(perception, delta);
        if (_phase == Phase.Idle)
        {
            _rest = Math.Max(0, _rest - (delta * pace));
            return (false, Vector3.Zero, null);
        }

        var before = _clock;
        _clock += delta * pace;
        var move = _boss.Moves[_move];
        switch (_phase)
        {
            case Phase.Move:
                return Moving(move, perception, before, delta, roll);
            case Phase.Stumble when _clock >= move.Stumble!.Seconds:
                End();
                return (false, Vector3.Zero, null);
            case Phase.Dark when _clock >= move.Dark!.DarkSeconds:
                // Il buio è durato: si riaccende col colore della mossa dopo, che parte finita la riaccensione.
                (_phase, _clock) = (Phase.Relight, 0);
                Tell(new BossShow(BossShowKind.Relight, _next));
                break;
            case Phase.Relight when _clock >= DarkOf().Seconds:
                _targetAt = PlaceOf(perception, _target) ?? _targetAt;
                Start(_next);
                break;
        }

        return (true, Vector3.Zero, _phase == Phase.Move ? _targetAt : null);
    }

    private (bool Busy, Vector3 Velocity, Vector3? Face) Moving(BossMoveDef move, AiPerception perception, double before, double delta, Func<double> roll)
    {
        var velocity = Vector3.Zero;
        var takeoff = move.Advance?.TakeoffSeconds ?? move.AtSeconds;
        if (_clock < takeoff)
        {
            // Fino al distacco si gira verso chi colpirà; dopo va dritto, senza correggere: chi si sposta di lato lo schiva.
            _targetAt = PlaceOf(perception, _target) ?? _targetAt;
        }
        else if (before < takeoff || _way == Vector3.Zero)
        {
            _way = -_enemy.GlobalBasis.Z with { Y = 0f };
            _way = _way.LengthSquared() > 1e-6f ? _way.Normalized() : Vector3.Forward;
        }

        if (move.Advance is { } advance && _clock > advance.TakeoffSeconds && before < advance.EndSeconds && delta > 0)
        {
            var metres = advance.MetresAt(_clock) - advance.MetresAt(Math.Max(before, advance.TakeoffSeconds));
            velocity = _way * (float)(metres / delta);
        }

        if (move.Ability is { } ability && !_cast && _clock >= _simulation.Content.Abilities.Get(ability).WindupSeconds.GetValueOrDefault(move.AtSeconds) && move.Kind == BossMoveKind.Sweep)
        {
            // La Giravolta: i colpi della sua abilità a colpi, attorno a lui dove si trova, come il turbine dei giocatori.
            _cast = true;
            _hitsBefore = _enemy.Caster.Pulsed.Hits;
            _enemy.Caster.Cast(ability, new Core.Rules.Characters.AimDirection(_enemy.GlobalRotation.Y, 0f));
        }

        if (!_acted && _clock >= move.AtSeconds && move.Kind != BossMoveKind.Sweep)
        {
            _acted = true;
            Act(move, perception, roll);
        }

        if (move.Stumble is { } stumble && _clock >= stumble.FromSeconds && before < stumble.FromSeconds
            && BossMoves.Stumbles(move, _enemy.Caster.Pulsed.Hits > _hitsBefore, roll()))
        {
            // La Giravolta è andata a vuoto: inciampa, ed è scoperto per tutto l'inciampo.
            (_phase, _clock) = (Phase.Stumble, 0);
            _enemy.Combatant.Expose(stumble.Seconds, stumble.DamageTakenScale);
            Made = (Made.Moves, Made.Stumbles + 1);
            Tell(new BossShow(BossShowKind.Stumble, -1));
            return (true, Vector3.Zero, null);
        }

        if (_clock >= move.Seconds)
        {
            if (move.Kind == BossMoveKind.Darkness)
            {
                (_phase, _clock) = (Phase.Dark, 0);
            }
            else
            {
                End();
                return (false, Vector3.Zero, null);
            }
        }

        return (true, velocity, _clock < takeoff ? _targetAt : _enemy.GlobalPosition + _way);
    }

    // L'istante della mossa: il Salto batte, l'Editto chiama, il buio spegne.
    private void Act(BossMoveDef move, AiPerception perception, Func<double> roll)
    {
        switch (move.Kind)
        {
            case BossMoveKind.Vault:
                var feet = _enemy.GlobalPosition;
                var centre = BossRing.Centre(move.Ring!, ToCore(feet), _enemy.GlobalRotation.Y);
                (_ringCentre, _ring, _ringDef, _ringCaster, _ringAbility) = (FromCore(centre), 0, move.Ring, _enemy.Combatant, move.Ability!.Value);
                _burnt.Clear();
                break;
            case BossMoveKind.Edict:
                Summon(move.Summon!, perception.Players.Count, Math.Max(perception.Allies.Count, AliveSummoned()));
                break;
            case BossMoveKind.Darkness:
                Vanish(perception, roll);
                break;
        }
    }

    // L'anello, su chi decide: brucia una volta chi ha i piedi a terra quando il fronte gli passa sotto.
    private void BurnWithTheRing(AiPerception perception, double delta)
    {
        if (_ring < 0 || _ringDef is not { } ring || _ringCaster is not { } caster)
        {
            return;
        }

        var before = _ring;
        _ring += delta;
        for (var index = 0; index < perception.Players.Count; index++)
        {
            var player = perception.Players[index];
            var at = FromCore(player.Position);
            if (_burnt.Contains(player.Id) || !BossRing.Crosses(ring, before, _ring, Flat(at - _ringCentre), AboveFloor(at))
                || !_simulation.State.Combat.TryGet(player.Id, out var fighter))
            {
                continue;
            }

            _burnt.Add(player.Id);
            var hit = _simulation.Abilities.Pulse(caster, _ringAbility, 0, 1, [fighter], ToCore(_ringCentre));
            Done = (Done.Burnt + (hit.IsSuccess ? hit.Value.Targets.Count : 0), Done.Summoned);
        }

        if (!BossRing.IsAlive(ring, _ring))
        {
            _ring = -1;
        }
    }

    // Quanto stanno sopra il pavimento i piedi di chi sta in at: chi salta più dell'anello non brucia.
    private float AboveFloor(Vector3 at)
    {
        var space = _enemy.GetWorld3D().DirectSpaceState;
        var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(at + (Vector3.Up * 0.1f), at + (Vector3.Down * FeetProbe), 2u));
        return hit.Count == 0 ? 0f : Mathf.Max(0f, at.Y - hit["position"].AsVector3().Y);
    }

    // L'Editto: i suoi, ai punti editto della sala più vicini a lui, o attorno a lui; più giocatori, più goblin; mai oltre quanti ne vuole vivi insieme.
    private void Summon(BossSummonDef summon, int players, int allies)
    {
        var count = BossMoves.Summoned(summon, players, allies);
        if (_enemy.Pack is not { } pack || count <= 0)
        {
            return;
        }

        var spots = new List<Vector3>();
        foreach (var (name, at) in pack.Points)
        {
            if (name == Core.Levels.BossPoints.Summon) // i rinforzi li ha solo la sala del boss
            {
                spots.Add(at);
            }
        }

        spots.Sort((a, b) => a.DistanceSquaredTo(_enemy.GlobalPosition).CompareTo(b.DistanceSquaredTo(_enemy.GlobalPosition)));
        for (var index = 0; index < count; index++)
        {
            var at = spots.Count > 0 ? spots[index % spots.Count]
                : _enemy.GlobalPosition + (Vector3.Forward.Rotated(Vector3.Up, _enemy.GlobalRotation.Y + (Mathf.Tau * index / count)) * AroundMetres);
            if (pack.SpawnAt(summon.SpeciesId, at, _enemy.GlobalRotation.Y) is { } called)
            {
                _summoned.Add(called);
                Done = (Done.Burnt, Done.Summoned + 1);
            }
        }
    }

    // Il buio: riappare in un punto libero lontano da ogni giocatore, e sceglie già la mossa dopo, che ha la sua riaccensione.
    private void Vanish(AiPerception perception, Func<double> roll)
    {
        _players.Clear();
        foreach (var player in perception.Players)
        {
            _players.Add(player.Position);
        }

        FindFree();
        if (BossMoves.Reappear(DarkOf(), _free, _players, roll()) is { } spot)
        {
            _enemy.GlobalPosition = FromCore(spot);
            _enemy.Combatant.MoveTo(_enemy.Combatant.LocationId, spot);
        }

        var targetAt = PlaceOf(perception, _target) ?? _targetAt;
        var after = BossMoves.Choose(_boss, Flat(targetAt - _enemy.GlobalPosition), roll(), BossMoveKind.Darkness, Math.Max(perception.Allies.Count, AliveSummoned()), afterDark: true);
        _next = _forced < 0 && after >= 0 ? after : _forced >= 0 && _boss.Moves[_forced].Relight is not null ? _forced : FirstRelit();
        _targetAt = targetAt;
    }

    // Quelli dell'Editto ancora vivi: chi è morto o se n'è andato non conta più.
    private int AliveSummoned()
    {
        _summoned.RemoveAll(one => !IsInstanceValid(one) || !one.IsInsideTree() || one.IsDying || one.Combatant.Health.IsDead);
        return _summoned.Count;
    }

    private int FirstRelit()
    {
        for (var index = 0; index < _boss.Moves.Count; index++)
        {
            if (_boss.Moves[index].Relight is not null)
            {
                return index;
            }
        }

        return 0;
    }

    // I punti liberi attorno al suo posto: col pavimento piano sotto, il corpo che ci sta, e che dal suo posto si vedono (la stessa sala).
    private void FindFree()
    {
        _free.Clear();
        var space = _enemy.GetWorld3D().DirectSpaceState;
        var home = _enemy.Home;
        var shape = _enemy.GetNode<CollisionShape3D>("Collision");
        foreach (var radius in ReappearRadii)
        {
            for (var spoke = 0; spoke < ReappearSpokes; spoke++)
            {
                var flat = home + (Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * spoke / ReappearSpokes) * radius);
                var over = flat + (Vector3.Up * ProbeUp);
                if (space.IntersectRay(PhysicsRayQueryParameters3D.Create(home + (Vector3.Up * ProbeUp), over, 2u)).Count > 0)
                {
                    continue; // dietro un muro: non è la sua sala
                }

                var ground = space.IntersectRay(PhysicsRayQueryParameters3D.Create(over, over + (Vector3.Down * ProbeDown), 2u));
                if (ground.Count == 0 || ground["normal"].AsVector3().Y < FlatUp)
                {
                    continue;
                }

                var at = ground["position"].AsVector3();
                var room = new PhysicsShapeQueryParameters3D
                {
                    Shape = shape.Shape,
                    Transform = new Transform3D(Basis.Identity, at + shape.Position + (Vector3.Up * OverGround)),
                    CollisionMask = Solid,
                    Exclude = [_enemy.GetRid()],
                };
                if (space.IntersectShape(room, 1).Count == 0)
                {
                    _free.Add(ToCore(at));
                }
            }
        }
    }

    private void Start(int move)
    {
        (_phase, _move, _clock, _cast, _acted, _way) = (Phase.Move, move, 0, false, false, Vector3.Zero);
        Made = (Made.Moves + 1, Made.Stumbles);
        Tell(new BossShow(BossShowKind.Move, move));
    }

    private void End()
    {
        _last = _boss.Moves[_move].Kind;
        (_phase, _rest) = (Phase.Idle, _boss.RestSeconds);
    }

    // Il gesto, per tutti: nel byte dei gesti del nemico, che la rete porta.
    private void Tell(BossShow show) => _enemy.Gestures = show.Pack(_boss, ++_counter);

    private BossDarkDef DarkOf()
    {
        foreach (var move in _boss.Moves)
        {
            if (move.Dark is { } dark)
            {
                return dark;
            }
        }

        throw new InvalidOperationException("Il boss non ha il buio.");
    }

    // ---------------------------------------------------------------------------------------------- su ogni PC

    /// <summary>Su ogni PC: è cominciato il gesto del byte <paramref name="packed"/>. Partono le due animazioni, e l'anello o il buio quando è ora.</summary>
    public void Show(byte packed)
    {
        if (!BossShow.IsEngaged(packed))
        {
            Calmed();
            return;
        }

        var show = BossShow.Unpack(_boss, packed);
        if (show.Kind == BossShowKind.None)
        {
            return;
        }

        (_shown, _showClock, _ringShown) = (show, 0, false);
        Engage(); // la prima mossa: comincia lo scontro, e l'ingresso si sbarra

        switch (show.Kind)
        {
            case BossShowKind.Move:
                var move = _boss.Moves[show.Move];
                _showLength = move.Seconds;
                StrikeSeconds = move.Kind == BossMoveKind.Sweep && move.Ability is { } ability
                    ? _simulation.Content.Abilities.Get(ability).WindupSeconds.GetValueOrDefault(move.AtSeconds) : move.AtSeconds;
                _enemy.PlayBoss(move.Clip, move.Lantern, _enemy.BlendSeconds);
                break;
            case BossShowKind.Stumble:
                var stumble = SweepStumble();
                _showLength = stumble.Seconds;
                _enemy.PlayBoss(stumble.Clip, stumble.Lantern, 0);
                break;
            case BossShowKind.Relight:
                var dark = DarkOf();
                _showLength = dark.Seconds;
                _enemy.PlayBoss(dark.Clip, _boss.Moves[show.Move].Relight ?? dark.Lantern, 0);
                break;
        }
    }

    /// <summary>
    /// Su ogni PC, quando il boss compare qui a scontro in corso (chi entra dopo, SNZ-394): se il gesto <paramref name="packed"/> è il buio, è già
    /// buio anche qui, subito, fino alla riaccensione che dice chi decide.
    /// </summary>
    public void Join(byte packed)
    {
        if (!BossShow.IsEngaged(packed) || _enemy.Combatant.Health.IsDead)
        {
            return;
        }

        Engage(); // SNZ-399: chi entra a scontro in corso vede la grata chiusa
        var show = BossShow.Unpack(_boss, packed);
        if (show.Kind != BossShowKind.Move || _boss.Moves[show.Move] is not { Dark: not null } move || _enemy.Combatant.Health.IsDead)
        {
            return;
        }

        Show(packed);
        _showClock = move.AtSeconds;
        Darken(move.Dark!);
    }

    /// <summary>
    /// Su chi decide (SNZ-399): lo scontro è perso, tutto il gruppo è KO. Finita la mossa in corso torna calmo: il byte dei gesti diventa
    /// <see cref="BossShow.Calm"/>, e su ogni PC la grata si riapre; la prossima mossa ricomincia lo scontro.
    /// </summary>
    public void Calm()
    {
        if (_phase != Phase.Idle || !BossShow.IsEngaged(_enemy.Gestures))
        {
            return;
        }

        _counter = 0;
        _enemy.Gestures = BossShow.Calm;
    }

    private void Engage()
    {
        if (!_engaged)
        {
            _engaged = true;
            _enemy.Pack?.BossEngaged?.Invoke(_enemy);
        }
    }

    private void Calmed()
    {
        if (_engaged)
        {
            _engaged = false;
            _enemy.Pack?.BossCalmed?.Invoke(_enemy);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_showClock < 0)
        {
            return;
        }

        var pace = _enemy.Combatant.Statuses.PaceShare;
        _showClock += delta * pace;
        _enemy.ShowPace((float)pace);
        if (_shown.Kind == BossShowKind.Move && _boss.Moves[_shown.Move] is var move)
        {
            if (move.Ring is { } ring && !_ringShown && _showClock >= move.AtSeconds)
            {
                _ringShown = true;
                var centre = BossRing.Centre(ring, ToCore(_enemy.GlobalPosition), _enemy.GlobalRotation.Y);
                FireRingLook.Start(GameScenes.Instantiate<FireRingLook>(RingScene), _enemy.GetParent<Node>(), FromCore(centre), ring);
            }

            if (move.Dark is { } dark)
            {
                ShowShade(dark, BossDarkness.During(move, _showClock));
            }
        }
        else if (_shown.Kind == BossShowKind.Relight && _isDark)
        {
            ShowShade(DarkOf(), BossDarkness.Relighting(DarkOf(), _showClock));
        }

        if (_showClock >= _showLength && !_isDark)
        {
            _showClock = -1;
            _enemy.ShowPace(1f);
        }
    }

    /// <summary>Su ogni PC, quando muore: la luce torna e niente resta in sospeso.</summary>
    public void Fell()
    {
        Relight();
        (_showClock, _ring) = (-1, -1);
        _phase = Phase.Idle;
    }

    // Come si vede la sala, dalle regole: il nero col velo e le luci spente, il lampo con le luci accese per un attimo, o la luce di nuovo.
    private void ShowShade(BossDarkDef dark, BossShade shade)
    {
        if (shade == Shade && (shade != BossShade.Black || _isDark))
        {
            return;
        }

        switch (shade)
        {
            case BossShade.Black when !_isDark:
                Darken(dark);
                break;
            case BossShade.Black:
                LightsOff(dark);
                CoverWith(true, dark);
                Shade = BossShade.Black;
                break;
            case BossShade.Flash:
                LightsOn();
                CoverWith(false, dark);
                Shade = BossShade.Flash;
                break;
            default:
                Relight();
                break;
        }
    }

    // Il buio: il velo nero su tutto, tranne i suoi occhi; sotto, le luci attorno a lui si spengono e l'ambiente si fa nero.
    private void Darken(BossDarkDef dark)
    {
        Relight();
        _isDark = true;
        Shade = BossShade.Black;
        LightsOff(dark);
        CoverWith(true, dark);
    }

    // Il velo, messo la prima volta che serve: sotto l'interfaccia, sopra il mondo.
    private void CoverWith(bool covering, BossDarkDef dark)
    {
        if (_veil is null && !covering)
        {
            return;
        }

        if (_veil is null)
        {
            var layer = GameScenes.Instantiate<CanvasLayer>(BossVeil.ScenePath);
            AddChild(layer);
            _veil = layer.GetNode<BossVeil>("Veil");
        }

        _veil.Cover(covering, _enemy, dark.Eyes);
    }

    // Si spengono le luci attorno a lui, tranne quelle dei corpi (la sua lanterna la spegne la sua animazione), e l'ambiente si fa nero.
    private void LightsOff(BossDarkDef dark)
    {
        if (_lightsOff)
        {
            return;
        }

        _lightsOff = true;
        // Le luci del gruppo «buio» della sala (SNZ-353), se ce ne sono attorno; senza, ogni luce entro la portata che non stia su un corpo.
        var reach = (float)dark.ReachMetres;
        var grouped = _enemy.GetTree().GetNodesInGroup(Sanzen.World.LevelPlace.LightGroup(Core.Levels.BossPoints.DarkGroup))
            .OfType<Light3D>().Where(light => light.GlobalPosition.DistanceTo(_enemy.GlobalPosition) <= reach).ToList();
        IEnumerable<Node> candidates = grouped.Count > 0 ? grouped : _enemy.GetTree().Root.FindChildren("*", nameof(Light3D), true, false);
        foreach (var found in candidates)
        {
            if (found is Light3D light and not DirectionalLight3D && light.Visible && light.IsVisibleInTree()
                && light.GlobalPosition.DistanceTo(_enemy.GlobalPosition) <= reach && !OnABody(light))
            {
                light.Visible = false;
                _darkened.Add(light);
            }
        }

        if (_enemy.GetWorld3D()?.Environment is { } environment)
        {
            (_environment, _ambient) = (environment, environment.AmbientLightEnergy);
            environment.AmbientLightEnergy = 0f;
        }
    }

    private void Relight()
    {
        LightsOn();
        if (_veil is not null && IsInstanceValid(_veil))
        {
            _veil.Cover(false, _enemy, null);
        }

        _isDark = false;
        Shade = BossShade.Lit;
    }

    private void LightsOn()
    {
        _lightsOff = false;
        foreach (var light in _darkened)
        {
            if (IsInstanceValid(light))
            {
                light.Visible = true;
            }
        }

        _darkened.Clear();
        if (_environment is { } environment)
        {
            environment.AmbientLightEnergy = _ambient;
            _environment = null;
        }
    }

    private static bool OnABody(Node light)
    {
        for (var node = light.GetParent(); node is not null; node = node.GetParent())
        {
            if (node is CharacterBody3D)
            {
                return true;
            }
        }

        return false;
    }

    private BossStumbleDef SweepStumble()
    {
        foreach (var move in _boss.Moves)
        {
            if (move.Stumble is { } stumble)
            {
                return stumble;
            }
        }

        throw new InvalidOperationException("Il boss non inciampa.");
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

    private static float Flat(Vector3 offset) => (offset with { Y = 0f }).Length();

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    private static Vector3 FromCore(CoreVector3 vector) => new(vector.X, vector.Y, vector.Z);
}
