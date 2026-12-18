using System.Numerics;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// Un nemico è stato ucciso (ARCHITETTURA §11.3, T-014): dove, cioè il luogo e il punto, e quanta
/// esperienza dà. L'esperienza la sceglie chi pubblica l'evento: oggi è il valore di base
/// <c>progression.experiencePerKill</c> di <c>parametri.json</c> (l'unico produttore è il comando di prova
/// della scena di prova e il combattimento, T-018, col valore che il gioco dà al nemico di prova); quando i
/// nemici esisteranno (T-021) sarà la quantità della definizione della specie, senza che chi distribuisce
/// l'esperienza cambi. Dal combattimento l'evento dice anche chi è morto e chi l'ha ucciso, e la sua specie, il suo stadio e se è un boss
/// (SNZ-365: le quest di caccia e il boss vinto li ascoltano, col piano, in <see cref="EnemyKilledOnFloor"/> e <see cref="BossDefeated"/>).
/// </summary>
/// <param name="LocationId">Il luogo dell'uccisione, come in <c>characters[].location.locationId</c> del salvataggio.</param>
/// <param name="Position">Il punto dell'uccisione, in metri, nelle coordinate del luogo.</param>
/// <param name="Experience">L'esperienza che ricevono i personaggi vicini; 0 o più.</param>
public sealed record EnemyKilled(string LocationId, Vector3 Position, int Experience) : IDomainEvent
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
