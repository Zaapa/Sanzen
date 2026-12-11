using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// I contenuti che citano i salvataggi di prova: una razza (con la vita), una classe, un job e due
/// oggetti, letti dal disco come nel gioco.
/// </summary>
public static class SaveTestContent
{
    public static ContentCatalog Catalog { get; } = new(
    [
        new ContentFile<ItemId, ItemDef>("oggetti.json"),
        new ContentFile<RaceId, TestRaceDef>("razze.json"),
        new ContentFile<ClassId, ClassDef>("classi.json"),
        new ContentFile<JobId, JobDef>("job.json"),
    ]);

    public static ContentDb Load(int humanMaxHealth = 100)
    {
        using var data = new TestDataDirectory()
            .Write("oggetti.json", """{ "entries": [ { "id": "iron_sword", "kind": "weapon" }, { "id": "healing_herb", "kind": "resource", "stackable": true }, { "id": "leather_armor", "kind": "armor" } ] }""")
            .Write("razze.json", $$"""{ "entries": [ { "id": "human", "maxHealth": {{humanMaxHealth}} } ] }""")
            .Write("classi.json", """{ "entries": [ { "id": "warrior" } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "blacksmith" } ] }""");
        return ContentLoader.Load(data.Source, Catalog).Value;
    }
}
