using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using Sanzen.World;
using CoreVector3 = System.Numerics.Vector3;
using Noise = Sanzen.Core.Rules.Ai.Noise;

namespace Sanzen.Gameplay.Enemies;

/// <summary>
/// I sensi e il bottino dei nemici di un luogo (SNZ-21), su chi decide: a ogni passo raccoglie i giocatori vivi, con un raggio per sapere
/// se un muro li copre, e i rumori che fanno (i passi, la corsa, lo scatto, l'atterraggio; i colpi che arrivano e le frecce che si
/// piantano), e li dà a ogni nemico (<see cref="Enemy.Think"/>), che decide col suo cervello. Chi si mette in allerta avvisa i vicini
/// entro il suo <c>senses.alertRadius</c>, al passo dopo. Ognuno sa dove stanno gli altri (SNZ-223), per combattere senza ammassarsi. Quanto rumore fa un corpo, e se arriva, lo dice Sanzen.Core
/// (<see cref="Noise"/>). Quando un nemico muore si tira il suo bottino (<see cref="LootTable"/>), che resta nel suo corpo (SNZ-214): il corpo
/// lo fa nascere chi compone la scena.
/// Sui client non fa niente: lì i nemici li muove l'ospite.
/// </summary>
public partial class EnemyPack : Node
{
    /// <summary>Il gruppo in cui sta, per chi deve dirgli un rumore (le frecce).</summary>
    public const string Group = "enemy_pack";

    /// <summary>Il nome del nodo.</summary>
    public const string NodeName = "EnemyPack";

    private readonly List<Enemy> _enemies = [];
    private readonly List<FighterBody> _players = [];
    private readonly List<Combatant> _fighters = [];
    private readonly List<SensedPlayer> _sensed = [];
    private readonly List<HeardNoise> _heard = [];
    private readonly List<SensedAlly> _allies = [];
    private readonly List<(CoreVector3 At, double Radius)> _noises = [];
    private readonly List<(CoreVector3 At, double Radius)> _comingNoises = [];
    private readonly Dictionary<Guid, (Vector3 At, bool IsAirborne)> _lastBodies = [];
    private readonly Dictionary<Enemy, CoreVector3> _alarms = [];
    private readonly List<(Enemy From, CoreVector3 Point)> _raised = [];
    private readonly Dictionary<Guid, Guid> _hurtBy = [];
    private readonly Random _random = new();
    private Simulation? _simulation;
    private GameEvents? _events;
    private NoiseParameters? _noise;
    private string _downedPrey = KnockoutParameters.EnemiesEngaged;
    private RayCast3D _ray = null!;

    /// <summary>A che altezza si guarda il petto di un giocatore, e si sente un rumore, in metri.</summary>
    [Export]
    public float ChestHeight { get; set; } = 1f;

    /// <summary>Se questo PC fa pensare i nemici: l'ospite, o da soli.</summary>
    public bool IsDeciding { get; set; } = true;

    /// <summary>I giocatori che combattono qui, coi loro corpi: li riempie chi compone la scena.</summary>
    public Action<List<FighterBody>>? FillPlayers { get; set; }

    /// <summary>Il nome del luogo che sta in un punto del mondo.</summary>
    public Func<Vector3, string>? PlaceAt { get; set; }

    /// <summary>Fa nascere per tutti un nemico col testo <see cref="Enemy.DetailOf"/>, dove e girato come detto; <c>null</c> se non nasce.</summary>
    public Func<string, Vector3, float, Enemy?>? Spawn { get; set; }

    /// <summary>Un nemico è morto col bottino detto, già tirato (SNZ-214): chi compone la scena ne fa il corpo, per tutti.</summary>
    public Action<Enemy, IReadOnlyList<ItemPile>>? Fall { get; set; }

    /// <summary>Il caso del bottino, un numero fra 0 (compreso) e 1 alla volta: le prove lo scelgono.</summary>
    public Func<double>? Roll { get; set; }

    /// <summary>Un nemico comincia a preparare un attacco, su ogni PC: chi compone la scena accende l'avviso a chi può prenderlo.</summary>
    public Action<Enemy>? AttackBegun { get; set; }

    /// <summary>
    /// I punti con nome del luogo aperto (SNZ-40, <see cref="Core.Levels.BossPoints"/>), nel mondo: i punti <c>rinforzo</c> della sala del boss. Li dà
    /// chi apre il luogo, su ogni PC.
    /// </summary>
    public IReadOnlyList<(string Name, Vector3 At)> Points { get; set; } = [];

    /// <summary>Su ogni PC: un boss è caduto (SNZ-40). Chi apre il luogo ci apre l'uscita.</summary>
    public Action<Enemy>? BossFell { get; set; }

    /// <summary>Su ogni PC: un boss comincia lo scontro, alla sua prima mossa (SNZ-40). Chi apre il luogo ci sbarra l'ingresso della sala.</summary>
    public Action<Enemy>? BossEngaged { get; set; }

    /// <summary>
    /// Quanti giocatori sono collegati adesso (SNZ-22): da soli 1, in gruppo quelli che l'ospite ha dentro, sul server dedicato senza contarlo.
    /// Si legge a ogni nascita, così chi nasce dopo un ingresso o un'uscita usa la riga nuova e chi è già nato non cambia. Lo dà chi compone la
    /// scena; senza, 1.
    /// </summary>
    public Func<int>? Players { get; set; }

    /// <summary>
    /// Su ogni PC: lo scontro con un boss è perso (SNZ-399), tutto il gruppo è KO; il boss torna calmo fino alla sua prossima mossa. Chi apre il luogo
    /// ci riapre l'ingresso della sala.
    /// </summary>
    public Action<Enemy>? BossCalmed { get; set; }

    /// <summary>
    /// Su chi decide (SNZ-399): se lo scontro col boss <paramref name="boss"/> è perso, cioè nel suo luogo nessun giocatore di questo passo è in
    /// piedi (<see cref="Knockouts.AnyoneStanding"/>).
    /// </summary>
    public bool IsLost(Enemy boss)
    {
        ArgumentNullException.ThrowIfNull(boss);
        _fighters.Clear();
        for (var index = 0; index < _players.Count; index++)
        {
            _fighters.Add(_players[index].Fighter);
        }

        return !Knockouts.AnyoneStanding(_fighters, boss.Combatant.LocationId);
    }

    /// <summary>A che velocità cammina un giocatore (<c>player.moveSpeed</c>): oltre, corre.</summary>
    public double WalkSpeed { get; set; }

    /// <summary>I nemici vivi che pensano qui.</summary>
    public IReadOnlyList<Enemy> Enemies => _enemies;

    /// <summary>I rumori sentiti nell'ultimo passo: dove e fin dove.</summary>
    public IReadOnlyList<(CoreVector3 At, double Radius)> LastNoises => _noises;

    public override void _Ready()
    {
        AddToGroup(Group);
        _ray = new RayCast3D { Name = "Sight", Enabled = false, TopLevel = true, CollisionMask = ThirdPersonCamera.CameraLayer, HitFromInside = true };
        AddChild(_ray);
    }

    /// <summary>Da ora segue i fatti di <paramref name="simulation"/>.</summary>
    public void Bind(Simulation simulation, GameEvents events)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(events);
        Unbind();
        (_simulation, _events, _noise) = (simulation, events, simulation.Content.Parameters.Noise);
        _downedPrey = simulation.Content.Parameters.Knockout.Enemies;
        events.CombatantDamaged += OnDamaged;
        events.EnemyKilled += OnEnemyKilled;
    }

    public override void _ExitTree() => Unbind();

    /// <summary>Un nemico comincia a pensare qui.</summary>
    public void Join(Enemy enemy)
    {
        if (!_enemies.Contains(enemy))
        {
            _enemies.Add(enemy);
        }
    }

    /// <summary>Un nemico non pensa più (morto, o uscito).</summary>
    public void Leave(Enemy enemy) => _enemies.Remove(enemy);

    /// <summary>Su ogni PC: <paramref name="enemy"/> ha cominciato a preparare un attacco (<see cref="AttackBegun"/>).</summary>
    public void ShowAttack(Enemy enemy) => AttackBegun?.Invoke(enemy);

    /// <summary>Un rumore in <paramref name="at"/>, che si sente fino a <paramref name="radius"/> metri: lo sentono i nemici al prossimo passo.</summary>
    public void Hear(Vector3 at, double radius) => _comingNoises.Add((ToCore(at), radius));

    /// <summary>Una freccia, o un altro proiettile, si è piantata in <paramref name="at"/>.</summary>
    public void HearImpact(Vector3 at)
    {
        if (_noise is not null)
        {
            Hear(at, _noise.Impact);
        }
    }

    /// <summary>
    /// Comando di prova (SNZ-21): un nemico per ogni stadio di ogni specie dei dati, in fila a <paramref name="distance"/> metri davanti a
    /// <paramref name="from"/> verso <paramref name="yaw"/>, girati dall'altra parte; il primo fa la pattuglia avanti e indietro. Quanti ne
    /// sono nati.
    /// </summary>
    public int SpawnEveryStage(Vector3 from, float yaw, float distance, float spacing)
    {
        if (_simulation is null || Spawn is null || !IsDeciding)
        {
            return 0;
        }

        var ahead = new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        var side = ahead.Cross(Vector3.Up);
        var born = 0;
        foreach (var species in _simulation.Content.Species.All)
        {
            // Il boss no (SNZ-40): ha la sua sala, e il comando «boss» della console porta da lui.
            foreach (var stage in species.Stages.Where(stage => stage.Boss is null))
            {
                var at = from + (ahead * distance) + (side * (spacing * (born - 1)));
                if (Spawn(Enemy.DetailOf(species.Id, stage.Id, Guid.NewGuid(), HealthNow), at, yaw) is { } enemy)
                {
                    enemy.Home = at;
                    if (born == 0)
                    {
                        enemy.Patrol = [ToCore(at), ToCore(at + (ahead * (spacing * 2)))];
                    }

                    born++;
                }
            }
        }

        return born;
    }

    /// <summary>
    /// Il comando di prova «nemico» (SNZ-213): <paramref name="count"/> nemici della specie, al primo stadio dei dati, in fila a
    /// <paramref name="distance"/> metri davanti a <paramref name="from"/> verso <paramref name="yaw"/>, girati verso di lui. Quanti ne sono nati.
    /// </summary>
    public int SpawnSpecies(SpeciesId species, int count, Vector3 from, float yaw, float distance, float spacing)
    {
        if (_simulation is null || Spawn is null || !IsDeciding || !_simulation.Content.Species.TryGet(species, out var definition) || definition.Stages.Count == 0)
        {
            return 0;
        }

        var ahead = new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        var side = ahead.Cross(Vector3.Up);
        var born = 0;
        for (var index = 0; index < count; index++)
        {
            var at = from + (ahead * distance) + (side * (spacing * (index - ((count - 1) / 2f))));
            if (Spawn(Enemy.DetailOf(species, definition.Stages[0].Id, Guid.NewGuid(), HealthNow), at, yaw + Mathf.Pi) is { } enemy)
            {
                enemy.Home = at;
                born++;
            }
        }

        return born;
    }

    /// <summary>
    /// Un nemico della specie, al primo stadio dei dati, nel punto <paramref name="at"/> e girato di <paramref name="yaw"/>, che resta lì: un
    /// punto <c>nemico</c> di un piano del dungeon (SNZ-170). Lo fa nascere chi decide, per tutti; <c>null</c> se non nasce.
    /// </summary>
    /// <remarks>La vita massima segue i giocatori collegati in questo momento (SNZ-22, <see cref="PlayerScaling"/>).</remarks>
    public Enemy? SpawnAt(SpeciesId species, Vector3 at, float yaw)
    {
        if (_simulation is null || Spawn is null || !IsDeciding || !_simulation.Content.Species.TryGet(species, out var definition) || definition.Stages.Count == 0)
        {
            return null;
        }

        if (Spawn(Enemy.DetailOf(species, definition.Stages[0].Id, Guid.NewGuid(), HealthNow), at, yaw) is not { } enemy)
        {
            return null;
        }

        enemy.Home = at;
        return enemy;
    }

    /// <summary>
    /// I nemici di un punto <c>nemico</c> pieno del piano <paramref name="floor"/> del dungeon (SNZ-22): quanti ne dicono la fascia del piano e i
    /// giocatori collegati (<see cref="PlayerScaling.EnemiesAt"/>), il primo sul punto e gli altri in cerchio attorno, a <c>spreadMeters</c> l'uno
    /// dall'altro. Il boss nasce da solo. Li fa nascere chi decide, per tutti; quelli nati.
    /// </summary>
    public List<Enemy> SpawnPoint(SpeciesId species, Vector3 at, float yaw, int floor)
    {
        var born = new List<Enemy>();
        if (_simulation is null || !_simulation.Content.Species.TryGet(species, out var definition) || definition.Stages.Count == 0)
        {
            return born;
        }

        var difficulty = _simulation.Content.Difficulty;
        var count = definition.Stages[0].Boss is not null ? 1 : PlayerScaling.EnemiesAt(difficulty, floor, PlayersNow, _random.NextDouble());

        // In cerchio attorno al punto: con n nemici sul cerchio, il raggio che li tiene a spreadMeters fra vicini.
        var around = count - 1;
        var radius = around <= 1 ? difficulty.SpreadMeters : difficulty.SpreadMeters / (2 * Mathf.Sin(Mathf.Pi / around));
        for (var index = 0; index < count; index++)
        {
            var angle = around == 0 ? 0f : (Mathf.Tau * (index - 1) / around) + yaw;
            var place = index == 0 ? at : at + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (float)radius;
            if (SpawnAt(species, place, yaw) is { } enemy)
            {
                born.Add(enemy);
            }
        }

        return born;
    }

    // Per quanto si moltiplica la vita di chi nasce adesso (SNZ-22): ogni nemico che nasce qui, dai punti dei piani, dai comandi di prova o
    // chiamato dal boss.
    private double HealthNow => _simulation is null ? 1 : PlayerScaling.HealthMultiplier(_simulation.Content.Difficulty, PlayersNow);

    /// <summary>I giocatori collegati adesso (<see cref="Players"/>), almeno 1: il server dedicato vuoto ha la riga di 1.</summary>
    public int PlayersNow => Math.Max(1, Players?.Invoke() ?? 1);

    public override void _PhysicsProcess(double delta)
    {
        if (!IsDeciding || _simulation is null || _noise is null)
        {
            _comingNoises.Clear();
            return;
        }

        _players.Clear();
        FillPlayers?.Invoke(_players);
        CollectNoises(delta);
        for (var index = 0; index < _enemies.Count; index++)
        {
            var enemy = _enemies[index];
            var at = enemy.GlobalPosition;
            enemy.Combatant.MoveTo(PlaceAt?.Invoke(at) ?? enemy.Combatant.LocationId, ToCore(at));
            var perception = Perceive(enemy, delta);
            if (enemy.Think(perception, delta) is { RaisesAlarm: true } intent && enemy.Stage.Senses.AlertRadius > 0)
            {
                _raised.Add((enemy, intent.Memory.Point));
            }
        }

        _alarms.Clear();
        _hurtBy.Clear();
        foreach (var (from, point) in _raised)
        {
            var radius = from.Stage.Senses.AlertRadius;
            for (var index = 0; index < _enemies.Count; index++)
            {
                var other = _enemies[index];
                if (other != from && other.GlobalPosition.DistanceSquaredTo(from.GlobalPosition) <= radius * radius)
                {
                    _alarms[other] = point;
                }
            }
        }

        _raised.Clear();
    }

    // Che cosa vede e che cosa sente un nemico in questo passo. Le liste sono le stesse a ogni passo: il cervello decide subito e non le tiene.
    private AiPerception Perceive(Enemy enemy, double delta)
    {
        _sensed.Clear();
        _heard.Clear();
        var eyes = enemy.Eyes;
        var senses = enemy.Stage.Senses;
        var reach = senses.GiveUpDistance;
        var memory = enemy.Memory;
        var isChasing = memory.Mode == AiMode.Chase;
        Guid? hurtBy = _hurtBy.TryGetValue(enemy.Combatant.Id, out var hurter) ? hurter : null;
        for (var index = 0; index < _players.Count; index++)
        {
            var player = _players[index];
            var id = player.Fighter.Id;
            var body = player.Body.GlobalPosition;

            // Oltre la rinuncia si sente solo chi l'ha colpito, finché non lo molla (senses.grudgeSeconds).
            var isGrudge = id == hurtBy || (isChasing && id == memory.Target && memory.GrudgeSeconds > 0);
            if (player.Fighter.Health.IsDead || (body.DistanceSquaredTo(eyes) > reach * reach && !isGrudge))
            {
                continue;
            }

            // Chi è KO (SNZ-203) lo vede solo chi lo finisce (knockout.enemies): di base chi lo inseguiva e l'aveva a portata.
            var isEngaged = isChasing && id == memory.Target && body.DistanceSquaredTo(enemy.GlobalPosition) <= enemy.Reach * enemy.Reach;
            if (!Knockouts.Hunts(_downedPrey, player.Fighter.Health.IsDown, isEngaged))
            {
                continue;
            }

            // Il raggio contro i muri solo per chi potrebbe vedere: chi insegue guarda tutti, se no chi l'ha colpito e chi ha nello sguardo.
            var at = ToCore(body);
            var looks = isChasing || id == hurtBy || Sight.Covers(senses, ToCore(enemy.GlobalPosition), enemy.GlobalRotation.Y, at);
            _sensed.Add(new SensedPlayer(id, at, looks && !Blocked(eyes, body + (Vector3.Up * ChestHeight)), player.Body.GlobalRotation.Y));
        }

        // Gli altri nemici vivi di qui (SNZ-223): nella mischia non si ammassano, e contano per lo svantaggio.
        _allies.Clear();
        for (var index = 0; index < _enemies.Count; index++)
        {
            var other = _enemies[index];
            if (other != enemy && !other.IsDying && other.GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition) <= reach * reach)
            {
                _allies.Add(new SensedAlly(other.Combatant.Id, ToCore(other.GlobalPosition)));
            }
        }

        var hearing = enemy.Stage.Senses.Hearing;
        for (var index = 0; index < _noises.Count; index++)
        {
            var (noiseAt, radius) = _noises[index];
            var place = FromCore(noiseAt);
            var loudest = radius * hearing;
            if (loudest <= 0 || place.DistanceSquaredTo(eyes) > loudest * loudest)
            {
                continue;
            }

            _heard.Add(new HeardNoise(noiseAt, radius, Blocked(place + (Vector3.Up * ChestHeight), eyes)));
        }

        return new AiPerception(_sensed, _heard, delta)
        {
            Alarm = _alarms.TryGetValue(enemy, out var alarm) ? alarm : null,
            HurtBy = hurtBy,
            Allies = _allies,
        };
    }

    // I rumori di questo passo: quelli detti dai fatti, e quelli dei corpi dei giocatori.
    private void CollectNoises(double delta)
    {
        _noises.Clear();
        _noises.AddRange(_comingNoises);
        _comingNoises.Clear();
        for (var index = 0; index < _players.Count; index++)
        {
            var player = _players[index];
            var at = player.Body.GlobalPosition;
            var hasLanded = false;
            var speed = 0.0;
            if (_lastBodies.TryGetValue(player.Fighter.Id, out var last))
            {
                speed = ((at - last.At) with { Y = 0f }).Length() / Math.Max(delta, 1e-3);
                hasLanded = last.IsAirborne && !player.IsAirborne;
            }

            _lastBodies[player.Fighter.Id] = (at, player.IsAirborne);
            var radius = player.Fighter.Health.IsDead || player.Fighter.Health.IsDown ? 0 : Noise.OfBody(speed, WalkSpeed, player.IsLow, player.Impulse, hasLanded, _noise!);
            if (radius > 0)
            {
                _noises.Add((ToCore(at), radius));
            }
        }
    }

    private bool Blocked(Vector3 from, Vector3 to)
    {
        _ray.GlobalPosition = from;
        _ray.TargetPosition = to - from;
        _ray.ForceRaycastUpdate();
        return _ray.IsColliding();
    }

    // Un colpo si sente; e chi lo prende, se è un nemico, sa da chi viene. Un nemico la cui botta è parata alla perfezione barcolla, su ogni PC (SNZ-190).
    private void OnDamaged(CombatantDamaged damaged)
    {
        if (damaged.Guard == GuardOutcome.Parried)
        {
            _enemies.Find(enemy => enemy.Combatant.Id == damaged.SourceId)?.ShowStagger();
        }

        if (!IsDeciding || _simulation is null || _noise is null || !_simulation.State.Combat.TryGet(damaged.TargetId, out var target))
        {
            return;
        }

        _comingNoises.Add((target.Position, _noise.Blow));
        if (target.Team == CombatTeam.Enemies && _simulation.State.Combat.TryGet(damaged.SourceId, out var source) && source.Team == CombatTeam.Players)
        {
            _hurtBy[damaged.TargetId] = damaged.SourceId;
        }
    }

    // Il bottino del nemico morto, tirato adesso, resta nel suo corpo (SNZ-214).
    private void OnEnemyKilled(EnemyKilled kill)
    {
        if (!IsDeciding || _simulation is null || kill.EnemyId is not { } id)
        {
            return;
        }

        var dead = _enemies.Find(enemy => enemy.Combatant.Id == id);
        if (dead is null)
        {
            return;
        }

        var items = _simulation.Content.Items;
        var rolled = LootTable.Roll(dead.Stage, Roll ?? _random.NextDouble); // SNZ-392: anche il pezzo scelto (lootPick)
        var loot = LootTable.Piles(rolled, item => items.TryGet(item, out var known) ? known.MaxStack : 1, Guid.NewGuid);
        Fall?.Invoke(dead, loot);
        GD.Print($"[nemici] {dead.Species.Id}/{dead.Stage.Id} ucciso da {kill.KillerId:D}: {loot.Count} pile di bottino");
    }

    private void Unbind()
    {
        if (_events is not null)
        {
            _events.CombatantDamaged -= OnDamaged;
            _events.EnemyKilled -= OnEnemyKilled;
            _events = null;
        }
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    private static Vector3 FromCore(CoreVector3 vector) => new(vector.X, vector.Y, vector.Z);
}
