using System.Numerics;

namespace Sanzen.Core.Events;

/// <summary>
/// Un nemico è stato ucciso (ARCHITETTURA §11.3, T-014): dove, cioè il luogo e il punto, e quanta
/// esperienza dà. L'esperienza la sceglie chi pubblica l'evento: oggi è il valore di base
/// <c>progression.experiencePerKill</c> di <c>parametri.json</c> (l'unico produttore è il comando di prova
/// della scena di prova); quando i nemici esisteranno (T-021) sarà la quantità della definizione della
/// specie, senza che chi distribuisce l'esperienza cambi. I campi che serviranno ad altri (la specie, chi
/// ha colpito) li aggiunge la card che pubblica l'evento dal combattimento.
/// </summary>
/// <param name="LocationId">Il luogo dell'uccisione, come in <c>characters[].location.locationId</c> del salvataggio.</param>
/// <param name="Position">Il punto dell'uccisione, in metri, nelle coordinate del luogo.</param>
/// <param name="Experience">L'esperienza che ricevono i personaggi vicini; 0 o più.</param>
public sealed record EnemyKilled(string LocationId, Vector3 Position, int Experience) : IDomainEvent;
