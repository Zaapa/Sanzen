using System.Numerics;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// Un nemico è stato ucciso in un piano del dungeon (SNZ-365, BACHECA_QUEST §3 tipi 1 e 2): è l'<see cref="EnemyKilled"/> come lo ascoltano le
/// quest, col piano e con chi era nel piano, per il conto del gruppo (§1, «Col gruppo»). Lo pubblica <c>Sim/DungeonDeeds</c>, dopo l'uccisione.
/// </summary>
/// <param name="LocationId">Il luogo del piano, <c>&lt;bioma&gt;/piano_&lt;n&gt;</c>.</param>
/// <param name="Floor">Il numero del piano, da 1.</param>
/// <param name="Species">La specie del nemico; <c>null</c> se l'uccisione non la dice (il comando di prova).</param>
/// <param name="Stage">Lo stadio del nemico; <c>null</c> come la specie.</param>
/// <param name="Present">I personaggi che erano nel piano, nell'ordine in cui sono entrati in partita.</param>
public sealed record EnemyKilledOnFloor(string LocationId, int Floor, SpeciesId? Species, StageId? Stage, IReadOnlyList<Guid> Present) : IDomainEvent
{
    /// <summary>Il nemico morto, come lo conosce il combattimento; <c>null</c> dal comando di prova.</summary>
    public Guid? EnemyId { get; init; }

    /// <summary>Chi ha dato il colpo; <c>null</c> dal comando di prova.</summary>
    public Guid? KillerId { get; init; }

    /// <summary>Il punto dell'uccisione, in metri, nelle coordinate del luogo (SNZ-347: i punti della run vanno a chi era vicino).</summary>
    public Vector3 Position { get; init; }
}
