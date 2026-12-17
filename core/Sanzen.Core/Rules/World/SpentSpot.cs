namespace Sanzen.Core.Rules.World;

/// <summary>Un nodo consumato o un distruttibile rotto (SNZ-34): la sua chiave e il giorno di gioco da cui è di nuovo intero.</summary>
/// <param name="Key">Il luogo e il marcatore (<c>Levels/GatheringMarkers.KeyOf</c>).</param>
/// <param name="ReadyDay">Il giorno di gioco in cui torna com'era.</param>
public sealed record SpentSpot(string Key, int ReadyDay);
