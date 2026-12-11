using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;

namespace Sanzen.Core.Tests.Support;

/// <summary>Catalogo di prova: due file, con definizioni che hanno riferimenti e probabilità.</summary>
public static class TestCatalog
{
    public static ContentCatalog Create() => new(
    [
        new ContentFile<ItemId, TestItemDef>("oggetti.json"),
        new ContentFile<SpeciesId, TestMonsterDef>("specie.json"),
    ]);
}
