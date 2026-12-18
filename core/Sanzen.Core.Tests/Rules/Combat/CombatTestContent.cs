using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>
/// I contenuti di prova del combattimento (T-018), letti dal disco come nel gioco: una classe con attacco base
/// e modificatori, un'arma, un'armatura, una pozione che cura 30 e un elisir che cura 60 (SNZ-220), un'abilità che
/// rinforza a tempo. Parametri di <see cref="TestParameters"/>: vita 100, danno 5, +12 vita e +3 danno per livello.
/// </summary>
internal static class CombatTestContent
{
    public static readonly AbilityId Strike = new("test_strike");
    public static readonly AbilityId Rage = new("test_rage");
    public static readonly AbilityId Shot = new("test_shot");

    /// <summary>Un colpo senza ricarica che costa 20 di stamina (SNZ-246).</summary>
    public static readonly AbilityId Heavy = new("test_heavy");

    /// <summary>Un colpo con mezzo secondo di ricarica che costa 20 di stamina (SNZ-246): con la stamina finita la ricarica è più lunga.</summary>
    public static readonly AbilityId Swing = new("test_swing");

    /// <summary>La prima abilità della classe di prova (SNZ-297): su di sé, 30 di stamina, 4 secondi di ricarica.</summary>
    public static readonly AbilityId Burst = new("test_burst");

    /// <summary>La seconda abilità della classe di prova (SNZ-297): su di sé, 15 di stamina, 2 secondi di ricarica.</summary>
    public static readonly AbilityId Brace = new("test_brace");

    /// <summary>
    /// Il turbine di prova (SNZ-299): un cerchio di 3 m, 40 di stamina, 10 s di ricarica; dura 1 s, coi colpi a 0,23 e 0,6 s da 0,9 volte il danno, e
    /// l'ultimo spinge via di 1 m in 0,2 s; metà passo finché dura.
    /// </summary>
    public static readonly AbilityId Whirl = new("test_whirl");

    /// <summary>
    /// Il balzo del protettore di prova (SNZ-300): verso un compagno entro 12 m (al più 3 m più in alto), si atterra a 1,2 m da lui, da soli 6 m in
    /// avanti; 30 di stamina, 16 s; il volo dura 0,5 s e all'atterraggio provoca entro 8 m per 5 s e protegge per 4 s entro 4 m.
    /// </summary>
    public static readonly AbilityId Leap = new("test_leap");

    /// <summary>
    /// La freccia di fuoco di prova (SNZ-301): si incocca, vola come <c>test_shot</c> con la sua freccia, 35 di stamina, 8 s; colpisce col danno pieno e
    /// mette in fiamme per 5 s, un colpo al secondo da 0,4 volte il danno.
    /// </summary>
    public static readonly AbilityId Fire = new("test_fire");

    /// <summary>La freccia di ghiaccio di prova (SNZ-301): si incocca, 40 di stamina, 12 s; colpisce per 0,8 del danno e congela per 3 s.</summary>
    public static readonly AbilityId Frost = new("test_frost");
    public static readonly ItemId Potion = new("test_potion");
    public static readonly ItemId Elixir = new("test_elixir");

    /// <summary>Una pozione senza cura, con un modificatore a tempo (SNZ-28).</summary>
    public static readonly ItemId Vigor = new("test_vigor");
    public static readonly ItemId Ore = new("test_ore");
    public static readonly ItemId Sword = new("test_sword");
    public static readonly ItemId Armor = new("test_armor");

    public const string Abilities = """
        { "entries": [
          { "id": "test_strike", "targeting": { "shape": "melee_arc", "range": 2, "arcDegrees": 90 }, "cooldownSeconds": 1,
            "effects": [ { "type": "damage" } ] },
          { "id": "test_rage", "targeting": { "shape": "self" }, "cooldownSeconds": 5,
            "effects": [ { "type": "modifier", "stat": "damage", "kind": "multiply", "value": 0.5, "durationSeconds": 3 } ] },
          { "id": "test_shot", "targeting": { "shape": "projectile", "projectile": "test_arrow", "launchHeight": 1.5 }, "cooldownSeconds": 0.5,
            "effects": [ { "type": "damage" } ] },
          { "id": "test_heavy", "targeting": { "shape": "melee_arc", "range": 2, "arcDegrees": 90 }, "cooldownSeconds": 0, "staminaCost": 20,
            "effects": [ { "type": "damage" } ] },
          { "id": "test_swing", "targeting": { "shape": "melee_arc", "range": 2, "arcDegrees": 90 }, "cooldownSeconds": 0.5, "staminaCost": 20,
            "effects": [ { "type": "damage" } ] },
          { "id": "test_burst", "targeting": { "shape": "self" }, "cooldownSeconds": 4, "staminaCost": 30,
            "effects": [ { "type": "modifier", "stat": "damage", "kind": "add", "value": 1, "durationSeconds": 2 } ] },
          { "id": "test_brace", "targeting": { "shape": "self" }, "cooldownSeconds": 2, "staminaCost": 15,
            "effects": [ { "type": "modifier", "stat": "damage", "kind": "add", "value": 1, "durationSeconds": 1 } ] },
          { "id": "test_whirl", "targeting": { "shape": "circle", "radius": 3, "height": 1.5 }, "cooldownSeconds": 10, "staminaCost": 40,
            "durationSeconds": 1, "pulses": [0.23, 0.6], "paceShare": 0.5, "gesture": "test_spin",
            "effects": [ { "type": "damage", "scale": 0.9 }, { "type": "knockback", "metres": 1, "seconds": 0.2, "lastPulse": true } ] },
          { "id": "test_leap", "targeting": { "shape": "ally", "range": 12, "maxRise": 3, "landGap": 1.2, "soloMetres": 6, "arcHeight": 1 },
            "cooldownSeconds": 16, "staminaCost": 30, "durationSeconds": 0.5, "pulses": [0.5], "gesture": "test_leap",
            "effects": [ { "type": "taunt", "radius": 8, "seconds": 5 }, { "type": "guard_ally", "seconds": 4, "keepMetres": 4 } ] },
          { "id": "test_fire", "targeting": { "shape": "projectile", "projectile": "test_fire_arrow", "launchHeight": 1.5 }, "cooldownSeconds": 8, "staminaCost": 35,
            "nocks": true, "effects": [ { "type": "damage" }, { "type": "burn", "seconds": 5, "tickSeconds": 1, "scalePerTick": 0.4 } ] },
          { "id": "test_frost", "targeting": { "shape": "projectile", "projectile": "test_arrow", "launchHeight": 1.5 }, "cooldownSeconds": 12, "staminaCost": 40,
            "nocks": true, "effects": [ { "type": "damage", "scale": 0.8 }, { "type": "freeze", "seconds": 3 } ] }
        ] }
        """;

    public const string Projectiles = """
        { "entries": [
          { "id": "test_arrow", "visual": "test_arrow", "minSpeed": 10, "maxSpeed": 50, "gravity": 10, "length": 1, "impact": "stick", "flightSeconds": 8, "stuckSeconds": 10 },
          { "id": "test_star", "visual": "test_star", "minSpeed": 20, "maxSpeed": 20, "gravity": 0, "length": 0.2, "radius": 0.15, "impact": "bounce", "bounciness": 0.5,
            "flightSeconds": 3, "spinDegreesPerSecond": 720, "spinAxis": "up" },
          { "id": "test_fire_arrow", "visual": "test_fire_arrow", "standIn": "test_arrow", "minSpeed": 10, "maxSpeed": 50, "gravity": 10, "length": 1, "impact": "stick",
            "flightSeconds": 8, "stuckSeconds": 10 }
        ] }
        """;

    public const string Items = """
        { "entries": [
          { "id": "test_ore", "kind": "resource", "maxStack": 10 },
          { "id": "test_potion", "kind": "potion", "maxStack": 10, "heal": 30 },
          { "id": "test_elixir", "kind": "potion", "maxStack": 5, "heal": 60 },
          { "id": "test_vigor", "kind": "potion", "maxStack": 10,
            "effects": [ { "type": "modifier", "stat": "damage", "kind": "add", "value": 4, "durationSeconds": 30 } ] },
          { "id": "test_sword", "kind": "weapon", "slot": "weapon", "damage": 6 },
          { "id": "test_armor", "kind": "armor", "slot": "chest", "damageReduction": 2 }
        ] }
        """;

    public const string Classes = """
        { "entries": [
          { "id": "test_warrior", "tags": ["melee"], "basicAttack": "test_strike", "abilities": ["test_burst", "test_brace"],
            "modifiers": [ { "stat": "damage", "kind": "add", "value": 2 }, { "stat": "max_health", "kind": "multiply", "value": 0.1 } ],
            "stamina": { "max": 50, "perSecond": 10 },
            "guard": { "arcDegrees": 120, "reduction": 0.75, "staminaPerBlock": 20, "paceShare": 0.5,
              "parrySeconds": 0.2, "parryRearmSeconds": 0.5, "raiseSeconds": 0.2, "staggerSeconds": 1, "riposteSeconds": 1.5, "riposteScale": 2 } },
          { "id": "test_plain" },
          { "id": "test_archer", "tags": ["ranged"], "basicAttack": "test_shot", "abilities": ["test_fire", "test_frost"], "stamina": { "max": 100, "perSecond": 20 } }
        ] }
        """;

    public static ContentDb Content { get; } = Load();

    public static ClassDef Warrior => Content.Classes.Get(new ClassId("test_warrior"));

    /// <summary>Una classe senza attacco e senza scudo.</summary>
    public static ClassDef Plain => Content.Classes.Get(new ClassId("test_plain"));

    /// <summary>La classe che tira (SNZ-301): l'attacco base è <c>test_shot</c>, i posti hanno le frecce da incoccare, 100 di stamina.</summary>
    public static ClassDef Archer => Content.Classes.Get(new ClassId("test_archer"));

    public static Simulation NewSimulation() => SimulationBuilder.CreateStandard(Content).Build();

    /// <summary>Un personaggio di livello <paramref name="level"/> della classe di prova, con spada e armatura se richieste.</summary>
    public static Combatant Player(Guid id, int level = 1, bool armed = false) =>
        PlayerCombatants.Create(id, Warrior, level, armed ? new EquipmentBonus(6, 2) : EquipmentBonus.None, Content.Parameters);

    /// <summary>Un nemico di prova: 30 di vita, 4 di danno, 1 di riduzione, 25 di esperienza.</summary>
    public static Combatant Enemy(Guid id, int maxHealth = 30) =>
        new(id, CombatTeam.Enemies, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double>
        {
            [StatId.MaxHealth] = maxHealth,
            [StatId.Damage] = 4,
            [StatId.DamageReduction] = 1,
        }))
        {
            ExperienceReward = 25,
        };

    public static Guid Id(int number) => new($"00000000-0000-0000-0000-{number:D12}");

    public static Vector3 Here { get; } = new(1f, 0f, 2f);

    private static ContentDb Load()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("abilita.json", Abilities)
            .Write("proiettili.json", Projectiles)
            .Write("oggetti.json", Items)
            .Write("classi.json", Classes);
        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
