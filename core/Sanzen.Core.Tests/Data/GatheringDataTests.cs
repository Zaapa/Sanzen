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
}
