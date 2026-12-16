namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// I numeri della composizione di un piano del dungeon (<c>dungeon.floor</c> in <c>parametri.json</c>, SNZ-39, ARCHITETTURA §7.5
/// «La composizione di un piano»). Le regole stanno nei dati del gruppo di stanze; qui ci sono solo i numeri.
/// </summary>
/// <param name="Rooms">Quante stanze normali ha un piano, sul percorso principale e sulle deviazioni; almeno 1.</param>
/// <param name="MainPathMin">Il meno di stanze normali sul percorso principale, fra l'ingresso e il passaggio o il boss; almeno 1.</param>
/// <param name="MainPathMax">Il più: fra <c>mainPathMin</c> e <c>rooms</c>.</param>
/// <param name="DeviationsMin">Il meno di deviazioni, ognuna chiusa da un vicolo col premio; almeno 0.</param>
/// <param name="DeviationsMax">Il più: almeno <c>deviationsMin</c>, e almeno 1 se le stanze possono restare fuori dal percorso.</param>
/// <param name="SecretZones">Quante deviazioni finiscono in una zona segreta invece che nel vicolo col premio; almeno 0.</param>
/// <param name="FightStreak">Quante stanze di combattimento di fila, al più, sul percorso principale; almeno 1.</param>
/// <param name="EnemyChance">La probabilità che un punto <c>nemico</c> di una stanza di combattimento abbia un nemico, fra 0 e 1.</param>
/// <param name="LootChance">La probabilità che un punto <c>bottino</c> abbia il bottino, fra 0 e 1 (nel vicolo col premio c'è sempre).</param>
/// <param name="BreakableChance">La probabilità che un punto <c>distruttibile</c> abbia l'oggetto, fra 0 e 1.</param>
/// <param name="ThemeBlend">
/// Il passaggio graduale fra due temi (SNZ-186): nei piani che precedono il primo piano di un tema, la percentuale di stanze normali che
/// vengono già da lui, da 0 a 100; l'ultimo valore è del piano subito prima del cambio, il penultimo di quello prima, e così via. Il primo
/// piano di un tema è sempre tutto suo. Le stanze del tema dopo sono <c>rooms × percentuale / 100</c>, arrotondato.
/// </param>
public sealed record DungeonFloorParameters(
    int Rooms,
    int MainPathMin,
    int MainPathMax,
    int DeviationsMin,
    int DeviationsMax,
    int SecretZones,
    int FightStreak,
    double EnemyChance,
    double LootChance,
    double BreakableChance,
    IReadOnlyList<int> ThemeBlend);
