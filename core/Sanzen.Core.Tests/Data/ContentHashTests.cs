using Sanzen.Core.Data.Loading;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// ARCHITETTURA §11.5: contentHash, SHA-256 di parametri.json e dei file di definizioni, in ordine di
// nome, con gli a capo normalizzati a LF, esclusi i testi.
public class ContentHashTests
{
    private const string Items = """
        {
          "entries": [
            { "id": "sword", "value": 3 }
          ]
        }
        """;

    [Fact]
    public void ContentHash_IsTheSameWithCrlfOrLf()
    {
        var lf = HashOf(Items.ReplaceLineEndings("\n"), parameters: TestParameters.Valid.ReplaceLineEndings("\n"));
        var crlf = HashOf(Items.ReplaceLineEndings("\r\n"), parameters: TestParameters.Valid.ReplaceLineEndings("\r\n"));

        Assert.Equal(lf, crlf);
        Assert.Matches("^[0-9a-f]{64}$", lf);
    }

    [Fact]
    public void ContentHash_ChangesWhenADefinitionValueChanges()
    {
        Assert.NotEqual(HashOf(Items), HashOf(Items.Replace("3", "4", StringComparison.Ordinal)));
    }

    [Fact]
    public void ContentHash_ChangesWhenParametersChange()
    {
        Assert.NotEqual(HashOf(Items, parameters: TestParameters.With(maxHealth: 100)), HashOf(Items, parameters: TestParameters.With(maxHealth: 120)));
    }

    [Fact]
    public void ContentHash_DoesNotChangeWithTheTextTable()
    {
        var before = HashOf(Items, texts: "keys,it,en\nitem.sword.name,Spada,Sword\n");
        var after = HashOf(Items, texts: "keys,it,en\nitem.sword.name,Spadone,Greatsword\n");

        Assert.Equal(before, after);
    }

    [Fact]
    public void ContentHash_DependsOnFileNames_NotOnlyOnContents()
    {
        // Lo stesso testo in due file diversi non dà la stessa impronta di un file solo.
        var single = ContentHash.Compute([("a.json", "{}"), ("b.json", "")]);
        var moved = ContentHash.Compute([("a.json", ""), ("b.json", "{}")]);

        Assert.NotEqual(single, moved);
    }

    private static string HashOf(string items, string? parameters = null, string? texts = null)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(TestCatalog.Create()).Write("oggetti.json", items);
        if (parameters is not null)
        {
            data.Write("parametri.json", parameters);
        }

        if (texts is not null)
        {
            data.Write("testi.csv", texts);
        }

        var result = ContentLoader.Load(data.Source, TestCatalog.Create());
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value.ContentHash;
    }
}
