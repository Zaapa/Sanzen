using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// Un boss è stato vinto in un piano del dungeon (SNZ-365, BACHECA_QUEST §3 tipi 4 e 18): un nemico di rango <c>boss</c> (<c>specie.json</c>)
/// ucciso, col piano e con chi era nel piano. Quello dell'ultimo piano completa il dungeon (<see cref="ClearsDungeon"/>, RF-115). Lo pubblica
/// <c>Sim/DungeonDeeds</c>, dopo l'<see cref="EnemyKilled"/> e l'<see cref="EnemyKilledOnFloor"/>.
/// </summary>
/// <param name="LocationId">Il luogo del piano, <c>&lt;bioma&gt;/piano_&lt;n&gt;</c>.</param>
/// <param name="Floor">Il numero del piano, da 1.</param>
/// <param name="Species">La specie del boss.</param>
/// <param name="Stage">Il suo stadio.</param>
/// <param name="Present">I personaggi che erano nel piano, nell'ordine in cui sono entrati in partita.</param>
public sealed record BossDefeated(string LocationId, int Floor, SpeciesId? Species, StageId? Stage, IReadOnlyList<Guid> Present) : IDomainEvent
{
    /// <summary>Se il boss stava nell'ultimo piano del dungeon: vincerlo completa il dungeon.</summary>
    public bool ClearsDungeon { get; init; }

    /// <summary>Il boss morto, come lo conosce il combattimento.</summary>
    public Guid? EnemyId { get; init; }

    /// <summary>Chi ha dato il colpo.</summary>
    public Guid? KillerId { get; init; }
}
