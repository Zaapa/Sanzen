namespace Sanzen.Core.Levels;

/// <summary>
/// Un luogo, una stanza o un edificio com'è scritto nel suo <c>.livello</c> (ARCHITETTURA §7.5), letto da
/// <see cref="LevelReader"/>. Le celle sono di 1 m; lo strato 0 è il pavimento, e ci si cammina sopra.
/// </summary>
/// <param name="File">Il file, da <c>gioco/livelli/</c>: lo nominano gli errori.</param>
/// <param name="Name">Il nome, uguale a quello del file.</param>
/// <param name="Kind">Che cos'è.</param>
/// <param name="Indoor">Se è al chiuso (§7.6).</param>
/// <param name="Surroundings">L'ambiente (cielo, luce, nebbia), che Godot apre come scena; vuoto per un edificio.</param>
/// <param name="Width">Quante celle lungo x.</param>
/// <param name="Layers">Quanti strati.</param>
/// <param name="Depth">Quante celle lungo z.</param>
/// <param name="Seed">Il seme di ciò che è a caso.</param>
/// <param name="Legend">I pezzi della legenda, ognuno con la sua riga.</param>
/// <param name="Cells">Le celle piene, per strato.</param>
/// <param name="Copies">I pezzi messi al centimetro.</param>
/// <param name="Sowings">I pezzi sparsi.</param>
/// <param name="Buildings">Gli edifici.</param>
/// <param name="Markers">I marcatori.</param>
public sealed record Level(
    string File,
    string Name,
    LevelKind Kind,
    bool Indoor,
    string Surroundings,
    int Width,
    int Layers,
    int Depth,
    int Seed,
    IReadOnlyDictionary<string, int> Legend,
    IReadOnlyList<LevelCell> Cells,
    IReadOnlyList<LevelCopy> Copies,
    IReadOnlyList<LevelSowing> Sowings,
    IReadOnlyList<LevelBuilding> Buildings,
    IReadOnlyList<LevelMarker> Markers)
{
    /// <summary>
    /// La tipologia di una stanza del dungeon (SNZ-168), scritta dopo il tipo: <c>tipo stanza media</c>. Le sue misure sono in
    /// <c>tipologie_stanze.json</c>; <c>null</c> se la riga non la dice, e per gli altri tipi.
    /// </summary>
    public LevelRoomType? RoomType { get; init; }
}
