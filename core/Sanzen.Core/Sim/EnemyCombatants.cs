using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Rules.Stats;

namespace Sanzen.Core.Sim;

/// <summary>
/// Un nemico come combattente (SNZ-21, E-2): le basi dal suo stadio di <c>specie.json</c>, le abilità dello stadio, la specie e lo stadio
/// per gli eventi, il rango e la resistenza agli stati (SNZ-298). Lo stesso su ogni PC, dalla stessa identità. Sta in Sim come <see cref="PlayerCombatants"/>: unisce i dati e il
/// combattimento. Le mutazioni (T-048) si aggiungeranno come fonte.
/// </summary>
public static class EnemyCombatants
{
    /// <summary>
    /// Il combattente del nemico <paramref name="id"/>, dello stadio <paramref name="stage"/> di <paramref name="species"/>, con la vita piena.
    /// <paramref name="healthMultiplier"/> moltiplica la vita massima dello stadio: quello dei giocatori collegati alla nascita (SNZ-22,
    /// <see cref="PlayerScaling.HealthMultiplier"/>), che chi lo fa nascere dice a tutti.
    /// </summary>
    public static Combatant Create(Guid id, SpeciesDef species, StageDef stage, ProgressionParameters progression, double healthMultiplier = 1)
    {
        ArgumentNullException.ThrowIfNull(species);
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentNullException.ThrowIfNull(progression);
        var stats = new Rules.Stats.Stats(new Dictionary<StatId, double>
        {
            [StatId.MaxHealth] = PlayerScaling.MaxHealth(stage.BaseStats.MaxHealth, healthMultiplier),
            [StatId.Damage] = stage.BaseStats.Damage,
            [StatId.DamageReduction] = stage.BaseStats.DamageReduction,
        });
        return new Combatant(id, CombatTeam.Enemies, stats, stage.Abilities)
        {
            Species = species.Id,
            Stage = stage.Id,
            ExperienceReward = progression.ExperiencePerKill,
            Rank = stage.Rank,
            StatusResist = stage.StatusResist ?? StatusResistDef.None,
        };
    }
}
