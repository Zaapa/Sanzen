using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Che parte fa un pezzo nel piano (SNZ-39, ARCHITETTURA §7.5 «La composizione di un piano»): il campo <c>role</c> del gruppo di stanze.
/// È la struttura del piano, come il <c>tipo</c> di un <c>.livello</c>, non un contenuto: le stanze vere sono i pezzi dei dati.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<RoomRole>))]
public enum RoomRole
{
    /// <summary>L'ingresso del piano: uno per piano, il primo del percorso principale.</summary>
    Entrance,

    /// <summary>Una stanza normale: sul percorso principale o su una deviazione. Il parametro <c>rooms</c> le conta.</summary>
    Room,

    /// <summary>Un corridoio, fra due pezzi che non possono confinare da soli.</summary>
    Corridor,

    /// <summary>Il passaggio al piano dopo: la fine del percorso principale, tranne all'ultimo piano.</summary>
    Passage,

    /// <summary>La stanza del boss: la fine del percorso principale dell'ultimo piano.</summary>
    Boss,

    /// <summary>Il vicolo col premio, in fondo a una deviazione.</summary>
    Reward,

    /// <summary>La zona segreta, in fondo a una deviazione, mai sul percorso principale.</summary>
    Secret,

    /// <summary>
    /// La stanza di riposo (SNZ-171, DG-13): una per piano, fuori dal percorso principale, in fondo a un ramo che parte da una stanza del percorso o
    /// dall'ingresso. Dentro non si combatte, e dal suo punto <c>estrazione</c> si torna in città.
    /// </summary>
    Rest,
}
