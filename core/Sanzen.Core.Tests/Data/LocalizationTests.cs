using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// T-003 / RNF-01: ogni testo a schermo viene dalla tabella di traduzioni italiano/inglese.
public class LocalizationTests
{
    private const string Csv = "keys,it,en\nmenu.main.host,Ospita,Host\nmenu.main.quit,Esci,\n";

    [Theory]
    [InlineData("it", "en_US", "it")]
    [InlineData("en", "it_IT", "en")]
    [InlineData(null, "it_IT", "it")]
    [InlineData(null, "it", "it")]
    [InlineData(null, "IT-it", "it")]
    [InlineData(null, "en_GB", "en")]
    [InlineData(null, "de_DE", "en")]
    [InlineData(null, "", "en")]
    [InlineData("fr", "it_IT", "it")]
    [InlineData("", "de_DE", "en")]
    public void Resolve_SavedChoiceThenSystemLanguageThenEnglish(string? saved, string system, string expected)
    {
        Assert.Equal(expected, Languages.Resolve(saved, system));
    }

    [Fact]
    public void Translate_ReturnsTheTextInTheRequestedLanguage()
    {
        var table = TranslationTable.Parse(Csv).Value;

        Assert.Equal("Ospita", table.Translate("menu.main.host", "it"));
        Assert.Equal("Host", table.Translate("menu.main.host", "en"));
    }

    [Fact]
    public void Translate_MissingKeyOrEmptyCell_ShowsTheKeyNotABlank()
    {
        var table = TranslationTable.Parse(Csv).Value;

        Assert.Equal("menu.nope", table.Translate("menu.nope", "it"));
        Assert.Equal("menu.main.quit", table.Translate("menu.main.quit", "en"));
        Assert.False(table.Has("menu.main.quit", "en"));
        Assert.True(table.Has("menu.main.quit", "it"));
    }

    [Fact]
    public void Parse_HandlesQuotesCommasAndLineBreaksInsideCells()
    {
        var table = TranslationTable.Parse("keys,it,en\r\na.b,\"Uno, due\",\"Say \"\"hi\"\"\"\r\nc.d,\"riga\nnuova\",x\r\n").Value;

        Assert.Equal("Uno, due", table.Translate("a.b", "it"));
        Assert.Equal("Say \"hi\"", table.Translate("a.b", "en"));
        Assert.Equal("riga\nnuova", table.Translate("c.d", "it"));
    }

    [Theory]
    [InlineData("chiavi,it,en\na,b,c\n")]
    [InlineData("keys,it,en\na,b\n")]
    [InlineData("keys,it,en\na,b,c\na,d,e\n")]
    [InlineData("keys,it,en\n,b,c\n")]
    [InlineData("")]
    public void Parse_WrongTable_IsAnError(string csv)
    {
        var result = TranslationTable.Parse(csv);

        Assert.False(result.IsSuccess);
        Assert.Equal("invalid_translation_table", result.Errors[0].Code);
    }

    [Fact]
    public void ContentTextKeys_AreDerivedFromTypeAndId()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        data.Write("specie.json", """
            { "entries": [ { "id": "goblin", "stages": [ { "id": "veteran", "visual": "goblin", "brain": "chaser", "abilities": ["war_cry"],
              "baseStats": { "maxHealth": 1, "damage": 1, "moveSpeed": 1 },
              "senses": { "sightDistance": 1, "sightDegrees": 90, "hearing": 1, "giveUpDistance": 2, "alertRadius": 0, "grudgeSeconds": 0 } } ] } ] }
            """);
        data.Write("abilita.json", """{ "entries": [ { "id": "war_cry", "targeting": { "shape": "self" }, "cooldownSeconds": 0, "effects": [ { "type": "heal", "amount": 1 } ] } ] }""");
        data.Write("oggetti.json", """{ "entries": [ { "id": "iron_ore", "kind": "resource" } ] }""");
        data.Write("job.json", """{ "entries": [ { "id": "smith" } ] }""");
        data.Write("strutture.json", """
            { "entries": [
              { "id": "forge", "job": "smith", "cost": [ { "itemId": "iron_ore", "quantity": 1 } ], "visual": "forge", "categories": [ "weapons", "tools" ] },
              { "id": "anvil", "job": "smith", "cost": [ { "itemId": "iron_ore", "quantity": 1 } ], "visual": "anvil", "categories": [ "weapons" ] }
            ] }
            """);
        var db = ContentLoader.Load(data.Source).Value;

        var keys = ContentTextKeys.For(db).Select(key => key.Key).ToList();

        // SNZ-253: una categoria delle ricette ha il suo nome, una volta sola anche se due strutture la nominano.
        Assert.Single(keys, key => key == "recipe_category.weapons.name");
        Assert.Contains("recipe_category.tools.name", keys);

        // T-015: un oggetto ha nome e descrizione, che l'inventario mostra.
        Assert.Contains("item.iron_ore.name", keys);
        Assert.Contains("item.iron_ore.desc", keys);

        Assert.Contains("species.goblin.name", keys);
        Assert.Contains("ability.war_cry.name", keys);
        Assert.Contains("ability.war_cry.desc", keys);
        Assert.DoesNotContain("species.goblin.desc", keys);

        // SNZ-21: ogni stadio ha il suo nome.
        Assert.Contains("species.goblin.stage.veteran.name", keys);
    }

    [Fact]
    public void MissingContentTexts_NamesTypeIdAndLanguage()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        data.Write("mercanti.json", """{ "entries": [ { "id": "goblin" } ] }""");
        var db = ContentLoader.Load(data.Source).Value;

        var complete = TranslationTable.Parse("keys,it,en\nmerchant.goblin.name,Goblin,Goblin\n").Value;
        var withoutEnglish = TranslationTable.Parse("keys,it,en\nmerchant.goblin.name,Goblin,\n").Value;
        var withoutKey = TranslationTable.Parse("keys,it,en\nother.key,a,b\n").Value;

        Assert.Empty(TranslationCheck.MissingContentTexts(complete, db));
        var english = Assert.Single(TranslationCheck.MissingContentTexts(withoutEnglish, db));
        Assert.Contains("merchant", english);
        Assert.Contains("goblin", english);
        Assert.Contains("en", english);
        Assert.Equal(2, TranslationCheck.MissingContentTexts(withoutKey, db).Count);
    }

    [Fact]
    public void RepositoryTable_HasTextsForEveryDefinitionOfTheRealData()
    {
        var table = LoadRepositoryTable();
        var db = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;

        Assert.Empty(TranslationCheck.MissingContentTexts(table, db));
    }

    [Fact]
    public void RepositoryTable_TranslatesTheContentErrorsScreenInBothLanguages()
    {
        var table = LoadRepositoryTable();

        Assert.Empty(TranslationCheck.MissingContentErrorTexts(table));
        foreach (var language in Languages.Supported)
        {
            Assert.NotEqual("boot.content_errors.title", table.Translate("boot.content_errors.title", language));
            foreach (var code in TranslationCheck.ContentErrorCodeValues)
            {
                Assert.NotEqual($"error.content.{code}", table.Translate($"error.content.{code}", language));
            }
        }
    }

    [Fact]
    public void ContentErrorCodeValues_AreAllTheCodesOfContentErrorCodes()
    {
        Assert.Equal(12, TranslationCheck.ContentErrorCodeValues.Count); // SNZ-345: cycle
        Assert.Contains(ContentErrorCodes.UnknownField, TranslationCheck.ContentErrorCodeValues);
        Assert.Contains(ContentErrorCodes.OutOfRange, TranslationCheck.ContentErrorCodeValues);
    }

    [Fact]
    public void TheLanguageIsSavedInTheLocalSettingsKeepingTheOtherFields()
    {
        using var saves = new TestSaveDirectory();
        var store = new SettingsStore(saves.Storage);
        var first = store.LoadOrCreate(Guid.NewGuid).Value with { DisplayName = "Ada" };
        Assert.Null(first.Language);

        store.Save(first with { Language = Languages.English });

        var reloaded = new SettingsStore(saves.Storage).LoadOrCreate(Guid.NewGuid).Value;
        Assert.Equal(Languages.English, reloaded.Language);
        Assert.Equal(first.MemberId, reloaded.MemberId);
        Assert.Equal("Ada", reloaded.DisplayName);
        Assert.Equal(Languages.English, Languages.Resolve(reloaded.Language, "it_IT"));
    }

    [Fact]
    public void AnUnsupportedSavedLanguageFallsBackToTheSystemOne()
    {
        Assert.Equal(Languages.Italian, Languages.Resolve("fr", "it_IT"));
        Assert.Equal(Languages.English, Languages.Resolve(null, "de_DE"));
    }

    private static TranslationTable LoadRepositoryTable()
    {
        var text = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "testi", "testi.csv"));
        var result = TranslationTable.Parse(text);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
