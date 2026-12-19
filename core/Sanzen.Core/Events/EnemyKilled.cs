using System.Numerics;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// Un nemico è stato ucciso (ARCHITETTURA §11.3, T-014): dove, cioè il luogo e il punto. Dalla SNZ-348 (ND-05, D-90) non dà più esperienza a
/// nessuno: lo contano la run (SNZ-347) e le quest. Lo pubblicano il combattimento e il comando di prova della scena di prova. Dal combattimento
/// l'evento dice anche chi è morto e chi l'ha ucciso, e la sua specie, il suo stadio e se è un boss (SNZ-365: le quest di caccia e il boss vinto
/// li ascoltano, col piano, in <see cref="EnemyKilledOnFloor"/> e <see cref="BossDefeated"/>).
/// </summary>
/// <param name="LocationId">Il luogo dell'uccisione, come in <c>characters[].location.locationId</c> del salvataggio.</param>
/// <param name="Position">Il punto dell'uccisione, in metri, nelle coordinate del luogo.</param>
public sealed record EnemyKilled(string LocationId, Vector3 Position) : IDomainEvent
{
    /// <summary>Il nemico morto, come lo conosce il combattimento; <c>null</c> dal comando di prova.</summary>
    public Guid? EnemyId { get; init; }

    /// <summary>Chi ha dato il colpo; <c>null</c> dal comando di prova.</summary>
    public Guid? KillerId { get; init; }

    /// <summary>La specie del nemico morto (SNZ-365); <c>null</c> dal comando di prova e per chi non ha specie.</summary>
    public SpeciesId? Species { get; init; }

    /// <summary>Il suo stadio (SNZ-365); <c>null</c> come la specie.</summary>
    public StageId? Stage { get; init; }

    /// <summary>Se il suo stadio è di rango <c>boss</c> (<c>specie.json</c>, SNZ-365): un boss morto in un piano è un <see cref="BossDefeated"/>.</summary>
    public bool IsBoss { get; init; }
}
