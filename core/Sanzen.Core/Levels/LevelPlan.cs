using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Levels;

/// <summary>
/// Un luogo pronto da costruire (ARCHITETTURA §7.5, SNZ-108): ogni pezzo al suo posto, edifici compresi, e ciò che ferma.
/// Non c'è niente a caso che non venga dal seme: due PC con gli stessi file hanno le stesse scatole e le stesse copie.
/// </summary>
/// <param name="Level">Il luogo com'è scritto.</param>
/// <param name="Pieces">I pezzi. Quelli sparsi sono mescolati: toglierne dalla coda li dirada dappertutto.</param>
/// <param name="Boxes">Le scatole: le celle piene vicine stanno in una sola, così non restano spigoli dentro un muro.</param>
/// <param name="Guards">Ciò che non si vede e ferma solo il personaggio: sopra le cose alte, dove saltando non si deve salire (SNZ-118).</param>
/// <param name="Ramps">Le scale.</param>
/// <param name="Lights">Le luci senza un pezzo.</param>
/// <param name="Markers">I marcatori, anche quelli degli edifici.</param>
public sealed record LevelPlan(
    Level Level,
    IReadOnlyList<PlacedPiece> Pieces,
    IReadOnlyList<LevelBox> Boxes,
    IReadOnlyList<LevelBox> Guards,
    IReadOnlyList<LevelRamp> Ramps,
    IReadOnlyList<PlacedLight> Lights,
    IReadOnlyList<LevelMarker> Markers)
{
    /// <summary>
    /// Le misure della tipologia che la stanza del dungeon dichiara (SNZ-168), da <c>tipologie_stanze.json</c>; <c>null</c> se non ne dice
    /// nessuna, e per gli altri luoghi.
    /// </summary>
    public RoomTypeDef? RoomType { get; init; }

    /// <summary>Dove si comincia: il mezzo della cella, alla quota del suo strato, del marcatore <c>inizio</c>, o <c>null</c> se non c'è.</summary>
    public (float X, float Y, float Z)? Start =>
        Markers.FirstOrDefault(marker => marker.Kind == LevelMarkerKind.Start) is { } start ? (start.X + 0.5f, start.Layer - 1f, start.Z + 0.5f) : null;
}
