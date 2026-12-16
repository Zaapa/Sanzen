using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Dungeon;

namespace Sanzen.Core.Tests.Rules.Dungeon;

/// <summary>
/// Un gruppo di stanze di prova (SNZ-39), finché le stanze vere non arrivano con SNZ-38: le parti che il compositore vuole, con uscite e
/// punti come li darebbero i <c>.livello</c>. Non sono contenuti del gioco.
/// </summary>
internal static class SampleRooms
{
    public const string GroupJson = """
        { "entries": [
          { "id": "ingresso", "role": "entrance", "neighbors": ["corridor"], "variants": 2 },
          { "id": "passaggio", "role": "passage", "neighbors": ["corridor"], "apart": ["entrance"] },
          { "id": "trono", "role": "boss", "neighbors": ["corridor"], "fight": true },
          { "id": "corridoio_dritto", "role": "corridor", "neighbors": ["entrance", "room", "passage", "boss", "reward", "secret"] },
          { "id": "corridoio_curva", "role": "corridor", "neighbors": ["entrance", "room", "passage", "boss", "reward", "secret"], "variants": 2 },
          { "id": "sala_grande", "role": "room", "neighbors": ["corridor"], "fight": true, "variants": 3 },
          { "id": "sala_media", "role": "room", "neighbors": ["corridor"], "fight": true, "variants": 2 },
          { "id": "sala_stretta", "role": "room", "neighbors": ["corridor"], "fight": true },
          { "id": "enigma", "role": "room", "neighbors": ["corridor"] },
          { "id": "salto", "role": "room", "neighbors": ["corridor"] },
          { "id": "tesoro", "role": "reward", "neighbors": ["corridor"] },
          { "id": "cripta_nascosta", "role": "secret", "neighbors": ["corridor"] }
        ] }
        """;

    private static readonly RoomSide[] All = [RoomSide.North, RoomSide.West, RoomSide.South, RoomSide.East];

    public static readonly IReadOnlyDictionary<string, RoomShape> Shapes = new Dictionary<string, RoomShape>(StringComparer.Ordinal)
    {
        ["ingresso"] = new([RoomSide.North, RoomSide.South, RoomSide.East], 0, 1, 2),
        ["passaggio"] = new([RoomSide.North, RoomSide.South], 0, 0, 1),
        ["trono"] = new([RoomSide.South], 1, 2, 0),
        ["corridoio_dritto"] = new([RoomSide.North, RoomSide.South], 0, 0, 1),
        ["corridoio_curva"] = new([RoomSide.North, RoomSide.East], 0, 1, 0),
        ["sala_grande"] = new(All, 3, 2, 2),
        ["sala_media"] = new([RoomSide.North, RoomSide.South, RoomSide.East], 2, 1, 3),
        ["sala_stretta"] = new([RoomSide.North, RoomSide.South], 4, 1, 1),
        ["enigma"] = new(All, 0, 1, 1),
        ["salto"] = new([RoomSide.North, RoomSide.South, RoomSide.West], 0, 1, 0),
        ["tesoro"] = new([RoomSide.South], 0, 2, 1),
        ["cripta_nascosta"] = new([RoomSide.West], 0, 1, 0),
    };

    public static readonly DungeonFloorParameters Parameters = new(
        Rooms: 8, MainPathMin: 4, MainPathMax: 6, DeviationsMin: 1, DeviationsMax: 3, SecretZones: 1, FightStreak: 2,
        EnemyChance: 0.6, LootChance: 0.3, BreakableChance: 0.5, ThemeBlend: [20, 40, 60, 80]);

    /// <summary>Un bioma di prova di 10 piani, con le specie divise per piani come nel primo dungeon e un tema solo.</summary>
    public static readonly BiomeDef Biome = new(
        new BiomeId("bioma_prova"),
        RoomGraphComposer.Name,
        10,
        [
            new BiomeSpeciesDef(new SpeciesId("larva"), 3, [1, 4]),
            new BiomeSpeciesDef(new SpeciesId("ragno"), 2, [1, 4]),
            new BiomeSpeciesDef(new SpeciesId("goblin"), 1, [5, 10]),
        ],
        [Theme("tema_prova", 1, 10, "gruppo_prova")]);

    public static RoomGroup Group => GroupNamed("gruppo_prova");

    /// <summary>Lo stesso gruppo di prova con un altro nome: le stanze di prova di un altro tema (SNZ-186).</summary>
    public static RoomGroup GroupNamed(string name) => RoomGroup.Read(name, GroupJson, piece => Shapes.GetValueOrDefault(piece), Parameters).Value;

    /// <summary>Un tema di prova, coi pezzi del dungeon di oggi.</summary>
    public static BiomeThemeDef Theme(string id, int from, int to, string group) => new(
        id,
        [from, to],
        group,
        id,
        new BiomeThemePiecesDef(new PieceId("muro_pietra_scura"), new PieceId("pavimento_pietra_scura"), new PieceId("soffitto_pietra_scura")));

    /// <summary>Il bioma di prova con un tema ogni 5 piani: i gruppi si chiamano come i temi.</summary>
    public static BiomeDef Themed(params string[] themes) => Biome with
    {
        Floors = 5 * themes.Length,
        Species = [new BiomeSpeciesDef(new SpeciesId("larva"), 1, [1, 5 * themes.Length])],
        Themes = themes.Select((theme, index) => Theme(theme, (5 * index) + 1, 5 * (index + 1), theme)).ToList(),
    };

    /// <summary>
    /// Il gruppo più stretto che compone ancora: un pezzo per parte, un corridoio, una stanza di combattimento e una senza, a 3 uscite,
    /// quante ne vuole la deviazione che i parametri rendono obbligata. Niente zone segrete.
    /// </summary>
    public static RoomGroup Narrow => new("gruppo_stretto",
    [
        new RoomPiece("ingresso", RoomRole.Entrance, false, [RoomRole.Corridor], [], 1, new([RoomSide.North], 0, 0, 0)),
        new RoomPiece("passaggio", RoomRole.Passage, false, [RoomRole.Corridor], [RoomRole.Entrance], 1, new([RoomSide.South], 0, 0, 0)),
        new RoomPiece("trono", RoomRole.Boss, true, [RoomRole.Corridor], [], 1, new([RoomSide.South], 1, 1, 0)),
        new RoomPiece("corridoio", RoomRole.Corridor, false, [RoomRole.Entrance, RoomRole.Room, RoomRole.Passage, RoomRole.Boss, RoomRole.Reward], [], 1, new([RoomSide.North, RoomSide.South], 0, 0, 0)),
        new RoomPiece("sala", RoomRole.Room, true, [RoomRole.Corridor], [], 1, new([RoomSide.North, RoomSide.South, RoomSide.East], 1, 0, 0)),
        new RoomPiece("enigma", RoomRole.Room, false, [RoomRole.Corridor], [], 1, new([RoomSide.North, RoomSide.South, RoomSide.West], 0, 0, 0)),
        new RoomPiece("tesoro", RoomRole.Reward, false, [RoomRole.Corridor], [], 1, new([RoomSide.South], 0, 1, 0)),
    ]);
}
