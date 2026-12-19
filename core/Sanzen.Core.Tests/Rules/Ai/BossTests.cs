using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Ai;

/// <summary>
/// SNZ-40: il Re dei Lumi, il boss dell'ultimo piano. Le sue mosse stanno nei dati (<c>boss</c> nello stadio di <c>specie.json</c>), ognuna col suo
/// tipo; le regole dicono quale fa, se inciampa, dove riappare dopo il buio, chi brucia l'anello di fuoco, come si scrive il gesto nel byte che porta
/// la rete; e, per le abilità di classe, che il turbine non lo sposta e che scoperto prende più danno.
/// </summary>
public sealed class BossTests
{
    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    private static StageDef King => Real.Value.Species.Get(new SpeciesId("goblin_king")).Stages[0];

    private static BossDef Boss => King.Boss!;

    private static BossMoveDef MoveOf(BossMoveKind kind) => Boss.Moves.Single(move => move.Kind == kind);

    private static int IndexOf(BossMoveKind kind) => Boss.Moves.ToList().FindIndex(move => move.Kind == kind);

    // ------------------------------------------------------------------------------------------------ i dati

    [Fact]
    public void RealData_TheKingIsTheBossOfTheFirstDungeon_WithMoreHealthThanTheGoblins_AndHisFourMoves()
    {
        var goblins = Real.Value.Species.Get(new SpeciesId("goblin")).Stages;

        Assert.Equal(new SpeciesId("goblin_king"), Real.Value.Biomes.Get(new BiomeId("primo_dungeon")).Boss);
        Assert.Equal(StageRank.Boss, King.Rank);
        Assert.True(goblins.All(stage => King.BaseStats.MaxHealth > stage.BaseStats.MaxHealth));
        Assert.Equal([BossMoveKind.Sweep, BossMoveKind.Vault, BossMoveKind.Edict, BossMoveKind.Darkness], Boss.Moves.Select(move => move.Kind));

        // Ogni mossa ha il suo colore: la sua clip della luce, diversa dalle altre e dalla luce di sempre.
        var lanterns = Boss.Moves.Select(move => move.Lantern).ToList();
        Assert.Equal(lanterns.Count, lanterns.Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain("idle", lanterns);
    }

    [Fact]
    public void RealData_TheDarkIsTotalForAtLeastThreeSeconds_AndTheMoveAfterLeavesTimeToReact()
    {
        var dark = MoveOf(BossMoveKind.Darkness);

        // SNZ-394: il buio è totale per davvero, e dura almeno 3 s (la persona, 19/12/2026).
        Assert.Equal(3, BossDef.LeastDarkSeconds);
        Assert.InRange(dark.DarkSeconds, BossDef.LeastDarkSeconds, BossDef.MostDarkSeconds);

        // Dopo il buio: la riaccensione intera, poi la preparazione della mossa, prima che arrivi un colpo.
        var sweep = MoveOf(BossMoveKind.Sweep);
        var strike = Real.Value.Abilities.Get(sweep.Ability!.Value).WindupSeconds!.Value;
        Assert.True(dark.Dark!.Seconds - dark.Dark.LitSeconds + strike >= 1.5, "dalla luce al primo colpo almeno 1,5 s");
        Assert.True(dark.Dark.AwayMetres >= sweep.Advance!.MetresAt(sweep.Advance.EndSeconds), "riappare più lontano di quanto avanza girando");
    }

    [Fact]
    public void RealData_TheWhirlwindDoesNotPushHim()
    {
        Assert.Equal(1, King.StatusResist!.Push);
    }

    [Theory]
    [InlineData("""{ "engageMetres": 9, "restSeconds": 1, "moves": [] }""", "stages[0].boss.moves")]
    [InlineData("""{ "engageMetres": 9, "restSeconds": 1, "moves": [ { "kind": "vault", "clip": "a", "lantern": "b", "seconds": 2, "weight": 1, "minMetres": 0, "maxMetres": 9, "ability": "x_bite", "atSeconds": 1 } ] }""", "stages[0].boss.moves[0].ring")]
    [InlineData("""{ "engageMetres": 9, "restSeconds": 1, "moves": [ { "kind": "edict", "clip": "a", "lantern": "b", "seconds": 2, "weight": 1, "minMetres": 0, "maxMetres": 9, "atSeconds": 1, "summon": { "speciesId": "nobody", "count": 2, "mostAllies": 4 } } ] }""", "stages[0].boss.moves[0].summon.speciesId")]
    [InlineData("""{ "engageMetres": 9, "restSeconds": 1, "moves": [ { "kind": "darkness", "clip": "a", "lantern": "b", "seconds": 4, "weight": 1, "minMetres": 0, "maxMetres": 9, "atSeconds": 0.5, "dark": { "darkSeconds": 6, "clip": "r", "lantern": "r", "seconds": 1, "litSeconds": 0.5, "awayMetres": 6, "reachMetres": 30 } } ] }""", "stages[0].boss.moves[0].dark.darkSeconds")]
    [InlineData("""{ "engageMetres": 9, "restSeconds": 1, "moves": [ { "kind": "darkness", "clip": "a", "lantern": "b", "seconds": 2, "weight": 1, "minMetres": 0, "maxMetres": 9, "atSeconds": 1.5, "dark": { "darkSeconds": 0.5, "clip": "r", "lantern": "r", "seconds": 1, "litSeconds": 0.2, "awayMetres": 6, "reachMetres": 30 } } ] }""", "stages[0].boss.moves[0].dark.darkSeconds")]
    [InlineData("""{ "engageMetres": 9, "restSeconds": 1, "moves": [ { "kind": "darkness", "clip": "a", "lantern": "b", "seconds": 2, "weight": 1, "minMetres": 0, "maxMetres": 9, "atSeconds": 0.5, "dark": { "darkSeconds": 2.5, "clip": "r", "lantern": "r", "seconds": 1, "litSeconds": 0.2, "awayMetres": 6, "reachMetres": 30, "flashSeconds": 0.2, "flashLeadSeconds": 4.0 } } ] }""", "stages[0].boss.moves[0].dark.flashLeadSeconds")]
    [InlineData("""{ "engageMetres": 9, "restSeconds": 1, "moves": [ { "kind": "edict", "clip": "a", "lantern": "b", "seconds": 2, "weight": 1, "minMetres": 0, "maxMetres": 9, "atSeconds": 1, "summon": { "speciesId": "x_king", "count": 2, "perPlayer": 9, "mostAllies": 4 } } ] }""", "stages[0].boss.moves[0].summon.perPlayer")]
    public void Load_AWrongBoss_IsAnErrorNamingTheField(string boss, string field)
    {
        var result = Read($$""", "boss": {{boss}}""");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors.Cast<ContentError>(), error => error.File == "specie.json" && error.Field == field);
    }

    // ------------------------------------------------------------------------------------------------ la scelta

    [Fact]
    public void Choose_NearHimAllFourCanCome_FarOnlyThoseThatReach()
    {
        var near = Enumerable.Range(0, 100).Select(roll => Boss.Moves[BossMoves.Choose(Boss, 2, roll / 100.0, null, 0)].Kind).ToHashSet();
        var far = Enumerable.Range(0, 100).Select(roll => Boss.Moves[BossMoves.Choose(Boss, 10, roll / 100.0, null, 0)].Kind).ToHashSet();

        Assert.Equal([BossMoveKind.Sweep, BossMoveKind.Edict, BossMoveKind.Darkness], near.Order());
        Assert.Equal([BossMoveKind.Vault, BossMoveKind.Edict, BossMoveKind.Darkness], far.Order());
        Assert.Equal(-1, BossMoves.Choose(Boss, 40, 0.5, null, 0));
    }

    [Fact]
    public void Choose_TheDarkNeverFollowsTheDark_AfterItOnlyAMoveWithItsRelight_AndTheEdictWaitsWhileHisMenAreMany()
    {
        for (var roll = 0.0; roll <= 1; roll += 0.01)
        {
            Assert.NotEqual(BossMoveKind.Darkness, Boss.Moves[BossMoves.Choose(Boss, 2, roll, BossMoveKind.Darkness, 0)].Kind);
            Assert.NotNull(Boss.Moves[BossMoves.Choose(Boss, 2, roll, null, 0, afterDark: true)].Relight);
            Assert.NotEqual(BossMoveKind.Edict, Boss.Moves[BossMoves.Choose(Boss, 2, roll, null, MoveOf(BossMoveKind.Edict).Summon!.MostAllies)].Kind);
        }
    }

    [Fact]
    public void Choose_FollowsTheWeights()
    {
        // Vicino ci sono Giravolta 4, Editto 1,5 e buio 1: su 6,5.
        Assert.Equal(BossMoveKind.Sweep, Boss.Moves[BossMoves.Choose(Boss, 2, 0.6, null, 0)].Kind);
        Assert.Equal(BossMoveKind.Edict, Boss.Moves[BossMoves.Choose(Boss, 2, 0.7, null, 0)].Kind);
        Assert.Equal(BossMoveKind.Darkness, Boss.Moves[BossMoves.Choose(Boss, 2, 0.99, null, 0)].Kind);
    }

    // ------------------------------------------------------------------------------------------------ l'inciampo

    [Fact]
    public void Stumbles_OnlyIfTheSweepHitNobody_AndTheCaseWants()
    {
        var sweep = MoveOf(BossMoveKind.Sweep);

        Assert.True(BossMoves.Stumbles(sweep, hitAnyone: false, roll: 0.1));
        Assert.False(BossMoves.Stumbles(sweep, hitAnyone: false, roll: 0.9));
        Assert.False(BossMoves.Stumbles(sweep, hitAnyone: true, roll: 0.0));
        Assert.False(BossMoves.Stumbles(MoveOf(BossMoveKind.Vault), hitAnyone: false, roll: 0.0));
        Assert.InRange(sweep.Stumble!.Seconds, 1.5, 2.5);
    }

    [Fact]
    public void Exposed_HeTakesMoreDamage_ForTheStumble_ThenAsBefore()
    {
        var player = Player(Id(1));
        var king = Enemy(Id(2), maxHealth: 500);
        var before = Damage.Amount(player, king, 1);

        king.Expose(2.333, 1.5);
        var exposed = Damage.Amount(player, king, 1);
        king.Tick(2.4);

        Assert.True(exposed > before);
        Assert.Equal((int)Math.Round(((before + 1) * 1.5) - 1, MidpointRounding.AwayFromZero), exposed); // 1 di riduzione dopo il moltiplicatore
        Assert.Equal(before, Damage.Amount(player, king, 1));
    }

    // ------------------------------------------------------------------------------------------------ il buio

    [Fact]
    public void Reappear_NeverOnAPlayer_OnlyFarFromAll_OrStaysWhereHeIs()
    {
        var dark = MoveOf(BossMoveKind.Darkness).Dark!;
        Vector3[] players = [new(0, 0, 0), new(10, 0, 0)];
        Vector3[] free = [new(1, 0, 0), new(5, 0, 1), new(5, 0, 8), new(10, 0, 3), new(-7, 0, 0)];

        for (var roll = 0.0; roll <= 1; roll += 0.05)
        {
            var spot = BossMoves.Reappear(dark, free, players, roll)!.Value;
            Assert.All(players, player => Assert.True(BossMoves.Flat(spot - player) >= dark.AwayMetres));
        }

        Assert.Null(BossMoves.Reappear(dark, [new(1, 0, 0), new(9, 0, 0)], players, 0.5));
    }

    [Fact]
    public void TheDark_IsBlackFromTheLightsOutToTheRelight_WithTheShortFlashBeforeTheAttack_ThenLit()
    {
        var move = MoveOf(BossMoveKind.Darkness);
        var dark = move.Dark!;
        var relight = move.Seconds + dark.DarkSeconds; // la riaccensione comincia qui, dall'inizio della mossa
        var flashFrom = relight - dark.FlashLeadSeconds - dark.FlashSeconds;

        Assert.InRange(dark.FlashSeconds, 0.05, 0.5);
        Assert.Equal(BossShade.Lit, BossDarkness.During(move, 0));
        Assert.Equal(BossShade.Lit, BossDarkness.During(move, move.AtSeconds - 0.01));
        Assert.Equal(BossShade.Black, BossDarkness.During(move, move.AtSeconds));
        Assert.Equal(BossShade.Black, BossDarkness.During(move, flashFrom - 0.01));
        Assert.Equal(BossShade.Flash, BossDarkness.During(move, flashFrom + (dark.FlashSeconds / 2)));
        Assert.Equal(BossShade.Black, BossDarkness.During(move, flashFrom + dark.FlashSeconds + 0.01));
        Assert.Equal(BossShade.Black, BossDarkness.During(move, relight + 5)); // finché chi decide non dice la riaccensione

        Assert.Equal(BossShade.Black, BossDarkness.Relighting(dark, 0));
        Assert.Equal(BossShade.Black, BossDarkness.Relighting(dark, dark.LitSeconds - 0.01));
        Assert.Equal(BossShade.Lit, BossDarkness.Relighting(dark, dark.LitSeconds));

        // Tutto nero, lampo escluso, per almeno 3 s.
        var black = Enumerable.Range(0, 1000).Select(step => move.AtSeconds + (step * (move.DarkSeconds / 1000)))
            .Count(seconds => seconds < relight ? BossDarkness.During(move, seconds) == BossShade.Black : BossDarkness.Relighting(dark, seconds - relight) == BossShade.Black);
        Assert.True(black * (move.DarkSeconds / 1000) >= BossDef.LeastDarkSeconds - dark.FlashSeconds - 0.01, $"nero per {black * (move.DarkSeconds / 1000):0.00} s");
    }

    [Fact]
    public void TheDark_WithoutTheFlash_StaysBlackAllTheTime()
    {
        var move = MoveOf(BossMoveKind.Darkness);
        var plain = move with { Dark = move.Dark! with { FlashSeconds = 0 } };

        for (var seconds = plain.AtSeconds; seconds < plain.Seconds + plain.Dark!.DarkSeconds; seconds += 0.01)
        {
            Assert.Equal(BossShade.Black, BossDarkness.During(plain, seconds));
        }

        Assert.Equal(BossShade.Lit, BossDarkness.During(MoveOf(BossMoveKind.Sweep), 1));
    }

    // ------------------------------------------------------------------------------------------------ l'Editto

    [Fact]
    public void TheEdict_CallsMoreWithMorePlayers_NeverMoreThanHisMostAlive()
    {
        var summon = MoveOf(BossMoveKind.Edict).Summon!;

        Assert.Equal(4, summon.MostAllies);
        Assert.Equal(2, summon.Count);
        Assert.Equal(1, summon.PerPlayer);
        Assert.Equal(2, BossMoves.Summoned(summon, players: 1, allies: 0));
        Assert.Equal(3, BossMoves.Summoned(summon, players: 2, allies: 0));
        Assert.Equal(4, BossMoves.Summoned(summon, players: 4, allies: 0));
        Assert.Equal(1, BossMoves.Summoned(summon, players: 2, allies: 3));
        Assert.Equal(0, BossMoves.Summoned(summon, players: 4, allies: 4));
        Assert.Equal(0, BossMoves.Summoned(summon, players: 4, allies: 7));
        Assert.Equal(2, BossMoves.Summoned(summon, players: 0, allies: 0)); // almeno uno gioca: chi lo vede
    }

    // ------------------------------------------------------------------------------------------------ l'anello di fuoco

    [Fact]
    public void TheRing_BurnsWhoIsOnTheFloorWhenTheFrontPasses_NotWhoJumps_NotWhoIsBeyond()
    {
        var ring = MoveOf(BossMoveKind.Vault).Ring!;

        // A 6 m/s il fronte arriva a 3 m a 0,5 s.
        Assert.False(BossRing.Crosses(ring, 0.30, 0.35, 3, 0));
        Assert.True(BossRing.Crosses(ring, 0.45, 0.50, 3, 0));
        Assert.False(BossRing.Crosses(ring, 0.45, 0.50, 3, ring.ClearMetres + 0.1));
        Assert.False(BossRing.Crosses(ring, 0.70, 0.75, 3, 0));
        Assert.False(BossRing.Crosses(ring, 5, 6, ring.MostMetres + 1, 0));
        Assert.Equal(ring.MostMetres, BossRing.Radius(ring, 100));
        Assert.False(BossRing.IsAlive(ring, 100));
    }

    [Fact]
    public void TheRing_StartsAtTheFootOfTheLamppost_RightAndAheadOfHim()
    {
        var ring = MoveOf(BossMoveKind.Vault).Ring!;

        var centre = BossRing.Centre(ring, new Vector3(2, 1, 3), 0f);

        Assert.Equal(new Vector3(2 + (float)ring.Right, 1, 3 - (float)ring.Ahead), centre);
    }

    // ------------------------------------------------------------------------------------------------ il gesto in rete

    [Fact]
    public void TheShow_FitsInTheByte_AndEveryPcReadsTheSameMoveStumbleAndRelight()
    {
        var shows = Enumerable.Range(0, Boss.Moves.Count).Select(move => new BossShow(BossShowKind.Move, move))
            .Append(new BossShow(BossShowKind.Stumble, -1))
            .Concat(Enumerable.Range(0, Boss.Moves.Count).Where(move => Boss.Moves[move].Relight is not null).Select(move => new BossShow(BossShowKind.Relight, move)))
            .ToList();

        Assert.Equal(8, shows.Count);
        for (var counter = 1; counter < 70; counter++)
        {
            foreach (var show in shows)
            {
                // SNZ-399: il numero dei gesti non torna mai a zero, che vuol dire «nessuno scontro»; due gesti di fila non hanno lo stesso numero.
                var packed = show.Pack(Boss, counter);
                Assert.Equal(show, BossShow.Unpack(Boss, packed));
                Assert.InRange(BossShow.Counter(packed), 1, 31);
                Assert.True(BossShow.IsEngaged(packed));
                Assert.NotEqual(BossShow.Counter(show.Pack(Boss, counter - 1 == 0 ? 31 : counter - 1)), BossShow.Counter(packed));
            }
        }

        Assert.Equal(BossShowKind.Relight, BossShow.Unpack(Boss, new BossShow(BossShowKind.Relight, IndexOf(BossMoveKind.Edict)).Pack(Boss, 3)).Kind);
        Assert.Throws<ArgumentOutOfRangeException>(() => new BossShow(BossShowKind.Relight, IndexOf(BossMoveKind.Darkness)).Pack(Boss, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BossShow(BossShowKind.Move, 0).Pack(Boss, 0));
    }

    // SNZ-399: il byte «calmo» dice a ogni PC, anche a chi entra dopo, che lo scontro non c'è (prima della prima mossa, o dopo il gruppo tutto KO).
    [Fact]
    public void TheCalmByte_SaysNoFight_AndNoGesture()
    {
        Assert.False(BossShow.IsEngaged(BossShow.Calm));
        Assert.False(BossShow.IsEngaged(default));
        Assert.True(BossShow.IsEngaged(new BossShow(BossShowKind.Move, 0).Pack(Boss, 32)));
    }

    // SNZ-399: lo scontro è perso quando nel luogo del boss nessun giocatore è in piedi: tutti KO o morti. Chi è altrove non conta.
    [Fact]
    public void TheFight_IsLost_WhenNobodyInTheBossPlaceStands()
    {
        var (hero, friend, away) = (Player(Id(1)), Player(Id(2)), Player(Id(3)));
        hero.MoveTo("sala", Vector3.Zero);
        friend.MoveTo("sala", Vector3.One);
        away.MoveTo("citta", Vector3.Zero);
        Combatant[] players = [hero, friend, away];
        Assert.True(Knockouts.AnyoneStanding(players, "sala"));

        hero.Health.Lose(hero.Health.Current);
        hero.Health.Down();
        Assert.True(Knockouts.AnyoneStanding(players, "sala")); // l'amico è ancora in piedi

        friend.Health.Lose(friend.Health.Current);
        Assert.True(friend.Health.IsDead);
        Assert.False(Knockouts.AnyoneStanding(players, "sala")); // uno KO e uno morto; chi è in città non conta
        Assert.False(Knockouts.AnyoneStanding([], "sala"));
        Assert.False(Knockouts.AnyoneStanding([Enemy(Id(4))], "sala"));

        hero.Health.Rescue(1);
        Assert.True(Knockouts.AnyoneStanding(players, "sala"));
    }

    // ------------------------------------------------------------------------------------------------ le abilità di classe sul boss

    [Fact]
    public void TheWhirlwind_HurtsHimButDoesNotPushHim_AndPushesTheGoblinsAsBefore()
    {
        var events = new List<IDomainEvent>();
        var simulation = SimulationBuilder.CreateStandard(Content).Subscribe<CombatantKnockedBack>(events.Add).Subscribe<CombatantDamaged>(events.Add).Build();
        var player = Player(Id(1));
        var goblin = Enemy(Id(2));
        var king = new Combatant(Id(3), CombatTeam.Enemies, Enemy(Id(9)).Stats) { StatusResist = new StatusResistDef { Push = 1 } };
        var half = new Combatant(Id(4), CombatTeam.Enemies, Enemy(Id(9)).Stats) { StatusResist = new StatusResistDef { Push = 0.75 } };

        simulation.Abilities.Pulse(player, Whirl, 1, 2, [goblin, king, half], Here);

        Assert.Equal(3, events.OfType<CombatantDamaged>().Count());
        var pushed = events.OfType<CombatantKnockedBack>().ToDictionary(knocked => knocked.TargetId, knocked => knocked.Metres);
        Assert.Equal(new Dictionary<Guid, double> { [goblin.Id] = 1.0, [half.Id] = 0.25 }, pushed);
    }

    private static Sanzen.Core.Common.Result<ContentDb> Read(string stageFields)
    {
        var species = $$"""
            { "entries": [ { "id": "x_king", "stages": [ { "id": "base", "visual": "x_king", "brain": "chaser",
              "baseStats": { "maxHealth": 120, "damage": 3, "moveSpeed": 2 },
              "senses": { "sightDistance": 8, "sightDegrees": 120, "hearing": 1, "giveUpDistance": 16, "alertRadius": 6, "grudgeSeconds": 0 },
              "abilities": ["x_bite"]{{stageFields}} } ] } ] }
            """;
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("abilita.json", """{ "entries": [ { "id": "x_bite", "targeting": { "shape": "melee_arc", "range": 1.2, "arcDegrees": 60 }, "cooldownSeconds": 2, "effects": [ { "type": "damage" } ] } ] }""")
            .Write("specie.json", species);
        return ContentLoader.Load(data.Source);
    }
}
