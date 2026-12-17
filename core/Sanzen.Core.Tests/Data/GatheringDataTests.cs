using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

/// <summary>
/// I nodi di risorse e i distruttibili nei dati (SNZ-34, <c>raccolta.json</c>): ogni marcatore della raccolta ha almeno una voce, e
/// una voce senza pezzo, senza giorni, un nodo che non dà niente o un distruttibile senza vita sono errori con la loro riga.
/// </summary>
public class GatheringDataTests
{
    private static readonly ContentCatalog Catalog = new(
    [
        new ContentFile<ItemId, ItemDef>("oggetti.json"),
        new ContentFile<PieceId, PieceDef>("pezzi.json"),
        new ContentFile<GatheringId, GatheringDef>("raccolta.json"),
    ]);

    [Fact]
    public void TheGameData_HaveEveryKind_WithItsResource()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(content.IsSuccess, string.Join("\n", content.Errors));
        var all = content.Value.Gatherings.All;
        Assert.All(Enum.GetValues<GatheringKind>(), kind => Assert.Contains(all, entry => entry.Kind == kind));
        Assert.Contains(all, entry => entry.Kind == GatheringKind.OreNode && entry.Loot[0].ItemId.Value == "iron_ore");
        Assert.Contains(all, entry => entry.Kind == GatheringKind.HerbNode && entry.Loot[0].ItemId.Value == "healing_herb");
    }

    [Fact]
    public void AWrongEntry_IsAnErrorOfItsField()
    {
        using var data = new TestDataDirectory()
            .Write("oggetti.json", """{ "entries": [ { "id": "iron_ore", "kind": "resource", "maxStack": 20 } ] }""")
            .Write("pezzi.json", """{ "entries": [ { "id": "nodo_minerale" } ] }""")
            .Write("raccolta.json", """
                { "entries": [
                  { "id": "ore", "kind": "ore_node", "piece": "nodo_minerale", "days": 0, "loot": [] },
                  { "id": "crate", "kind": "breakable", "piece": "cassa", "days": 1, "loot": [ { "itemId": "iron_ore", "count": [1], "chance": 0.5 } ] }
                ] }
                """);

        var errors = ContentLoader.Load(data.Source, Catalog).Errors.OfType<ContentError>().Where(error => error.File == "raccolta.json").ToList();

        Assert.Contains(errors, error => error.EntryId == "ore" && error.Field == "days" && error.Code == ContentErrorCodes.OutOfRange);
        Assert.Contains(errors, error => error.EntryId == "ore" && error.Field == "loot");
        Assert.Contains(errors, error => error.EntryId == "crate" && error.Field == "piece" && error.Code == ContentErrorCodes.UnknownReference);
        Assert.Contains(errors, error => error.EntryId == "crate" && error.Field == "health");
    }

    // SNZ-241, SNZ-261: una cassa (store) sta su un baule o sulla grande cassa, mai su un distruttibile; non ha vita né bottino suo, e tira [da, a] voci dal luogo; draws senza store no.
    [Fact]
    public void AWrongChest_IsAnErrorOfItsField()
    {
        using var data = new TestDataDirectory()
            .Write("oggetti.json", """{ "entries": [ { "id": "iron_ore", "kind": "resource", "maxStack": 20 } ] }""")
            .Write("pezzi.json", """{ "entries": [ { "id": "cassa" }, { "id": "nodo_minerale" } ] }""")
            .Write("raccolta.json", """
                { "entries": [
                  { "id": "crate", "kind": "breakable", "piece": "cassa", "days": 1, "health": 2, "store": { "width": 0, "height": 2 }, "draws": [3, 1],
                    "loot": [ { "itemId": "iron_ore", "count": [1], "chance": 0.5 } ] },
                  { "id": "ore_chest", "kind": "ore_node", "piece": "nodo_minerale", "days": 1, "loot": [], "store": { "width": 2, "height": 2 } },
                  { "id": "empty_chest", "kind": "chest", "piece": "cassa", "days": 1, "loot": [] },
                  { "id": "ore", "kind": "ore_node", "piece": "nodo_minerale", "days": 1, "draws": [1], "loot": [ { "itemId": "iron_ore", "count": [1], "chance": 1 } ] },
                  { "id": "good", "kind": "chest", "piece": "cassa", "days": 1, "loot": [], "store": { "width": 2, "height": 2 }, "draws": [0, 2] }
                ] }
                """);

        var errors = ContentLoader.Load(data.Source, Catalog).Errors.OfType<ContentError>().Where(error => error.File == "raccolta.json").ToList();

        Assert.Contains(errors, error => error.EntryId == "crate" && error.Field == "store" && error.Code == ContentErrorCodes.InvalidValue);
        Assert.Contains(errors, error => error.EntryId == "empty_chest" && error.Field == "store" && error.Code == ContentErrorCodes.MissingField);
        Assert.Contains(errors, error => error.EntryId == "crate" && error.Field == "health");
        Assert.Contains(errors, error => error.EntryId == "crate" && error.Field == "loot");
        Assert.Contains(errors, error => error.EntryId == "crate" && error.Field == "draws");
        Assert.Contains(errors, error => error.EntryId == "crate" && error.Field == "store.width");
        Assert.Contains(errors, error => error.EntryId == "ore_chest" && error.Field == "store");
        Assert.Contains(errors, error => error.EntryId == "ore" && error.Field == "draws");
        Assert.DoesNotContain(errors, error => error.EntryId == "good");
    }

    // SNZ-244: ogni distruttibile che si rompe, nei dati del gioco, schizza pezzi e polvere.
    [Fact]
    public void TheGameData_BreakablesThatBreak_Shatter()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(content.IsSuccess, string.Join("\n", content.Errors));
        var breaking = content.Value.Gatherings.All.Where(entry => entry.Kind == GatheringKind.Breakable && !entry.IsChest).ToList();
        Assert.NotEmpty(breaking);
        Assert.All(breaking, entry => Assert.True(entry.Shatter is { Pieces: > 0, Seconds: > 0 }, $"{entry.Id.Value} si rompe senza schegge"));
        Assert.All(content.Value.Gatherings.All.Where(entry => entry.Kind != GatheringKind.Breakable || entry.IsChest), entry => Assert.Null(entry.Shatter));
    }

    // SNZ-244: pezzi, durata, forza, misura e colori fuori misura sono errori del loro campo; un nodo o una cassa non si rompono.
    [Fact]
    public void AWrongShatter_IsAnErrorOfItsField()
    {
        using var data = new TestDataDirectory()
            .Write("oggetti.json", """{ "entries": [ { "id": "iron_ore", "kind": "resource", "maxStack": 20 } ] }""")
            .Write("pezzi.json", """{ "entries": [ { "id": "cassa" }, { "id": "nodo_minerale" } ] }""")
            .Write("raccolta.json", """
                { "entries": [
                  { "id": "barrel", "kind": "breakable", "piece": "cassa", "days": 1, "health": 1, "loot": [],
                    "shatter": { "pieces": 0, "dust": -1, "seconds": 0, "speed": 0, "size": [0.1, 0.1], "colors": 0 } },
                  { "id": "ore", "kind": "ore_node", "piece": "nodo_minerale", "days": 1, "loot": [ { "itemId": "iron_ore", "count": [1], "chance": 1 } ],
                    "shatter": { "pieces": 4, "dust": 2, "seconds": 2, "speed": 3, "size": [0.1, 0.1, 0.1], "colors": 2 } },
                  { "id": "chest", "kind": "breakable", "piece": "cassa", "days": 1, "loot": [], "store": { "width": 2, "height": 2 },
                    "shatter": { "pieces": 4, "dust": 2, "seconds": 2, "speed": 3, "size": [0.1, 0.1, 0.1], "colors": 2 } },
                  { "id": "good", "kind": "breakable", "piece": "cassa", "days": 1, "health": 1, "loot": [],
                    "shatter": { "pieces": 4, "dust": 0, "seconds": 2, "speed": 3, "size": [0.05, 0.05, 0.2], "colors": 3 } }
                ] }
                """);

        var errors = ContentLoader.Load(data.Source, Catalog).Errors.OfType<ContentError>().Where(error => error.File == "raccolta.json").ToList();

        foreach (var field in (string[])["pieces", "dust", "seconds", "speed", "size", "colors"])
        {
            Assert.Contains(errors, error => error.EntryId == "barrel" && error.Field == $"shatter.{field}" && error.Code == ContentErrorCodes.OutOfRange);
        }

        Assert.Contains(errors, error => error.EntryId == "ore" && error.Field == "shatter");
        Assert.Contains(errors, error => error.EntryId == "chest" && error.Field == "shatter");
        Assert.DoesNotContain(errors, error => error.EntryId == "good");
    }

    // SNZ-254: la grande cassa del gruppo ha la sua griglia, e solo una cassa raccoglie dallo zaino; la regola del deposito ha almeno un
    // tipo e quanti restano non è negativo; la scala è positiva.
    [Fact]
    public void AWrongGroupChest_IsAnErrorOfItsField()
    {
        using var data = new TestDataDirectory()
            .Write("oggetti.json", """{ "entries": [ { "id": "iron_ore", "kind": "resource", "maxStack": 20 } ] }""")
            .Write("pezzi.json", """{ "entries": [ { "id": "cassa" }, { "id": "nodo_minerale" } ] }""")
            .Write("raccolta.json", """
                { "entries": [
                  { "id": "bare", "kind": "group_chest", "piece": "cassa", "days": 1, "loot": [] },
                  { "id": "ore", "kind": "ore_node", "piece": "nodo_minerale", "days": 1, "scale": 0, "deposit": { "kinds": ["resource"], "keep": [] },
                    "loot": [ { "itemId": "iron_ore", "count": [1], "chance": 1 } ] },
                  { "id": "wrong", "kind": "group_chest", "piece": "cassa", "days": 1, "loot": [], "store": { "width": 4, "height": 4 },
                    "deposit": { "kinds": [], "keep": [ { "kind": "potion", "count": -1 } ] } },
                  { "id": "good", "kind": "group_chest", "piece": "cassa", "days": 1, "loot": [], "scale": 1.5, "store": { "width": 4, "height": 4 },
                    "deposit": { "kinds": ["resource", "potion"], "keep": [ { "kind": "potion", "count": 2 } ] } }
                ] }
                """);

        var errors = ContentLoader.Load(data.Source, Catalog).Errors.OfType<ContentError>().Where(error => error.File == "raccolta.json").ToList();

        Assert.Contains(errors, error => error.EntryId == "bare" && error.Field == "store");
        Assert.Contains(errors, error => error.EntryId == "ore" && error.Field == "scale");
        Assert.Contains(errors, error => error.EntryId == "ore" && error.Field == "deposit");
        Assert.Contains(errors, error => error.EntryId == "wrong" && error.Field == "deposit.kinds");
        Assert.Contains(errors, error => error.EntryId == "wrong" && error.Field == "deposit.keep[0].count");
        Assert.DoesNotContain(errors, error => error.EntryId == "good");
    }
}
