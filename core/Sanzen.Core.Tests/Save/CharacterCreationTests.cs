using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// T-013: la creazione del personaggio. Il nome da 1 a 16 caratteri, gli elenchi di razze, classi e job
/// dai registri nell'ordine dei file (anche con una classe di prova in più), il personaggio salvato con
/// razza, classe e job come ID, uno solo per membro, e due membri con la stessa classe e lo stesso job.
/// </summary>
public sealed class CharacterCreationTests
{
    private static readonly Guid CampaignId = Guid.Parse("13131313-2222-4333-8444-555555555555");
    private static readonly Guid OtherMemberId = Guid.Parse("7a7a7a7a-0b8d-4c3e-9a51-2d7e8f90ab12");
    private static readonly CharacterLocation Start = new("test_play", 0f, 0f, 0f);

    [Theory]
    [InlineData("A", "A")]
    [InlineData("  Aiko  ", "Aiko")]
    [InlineData("Sedici caratteri", "Sedici caratteri")]
    [InlineData("àèìòùàèìòùàèìòù", "àèìòùàèìòùàèìòù")]
    public void ANameFromOneToSixteenCharactersIsValidAndTrimmed(string name, string expected)
    {
        var result = CharacterName.Validate(name);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors));
        Assert.Equal(expected, result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AnEmptyNameIsRefused(string name)
    {
        var result = CharacterName.Validate(name);

        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterNameEmpty, result.Errors[0].Code);
        Assert.False(CharacterName.IsValid(name));
    }

    [Fact]
    public void ANameOfSeventeenCharactersIsRefused()
    {
        var result = CharacterName.Validate("Diciassette carat");

        Assert.Equal(16, CharacterName.MaxLength);
        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterNameTooLong, result.Errors[0].Code);
    }

    [Fact]
    public void ACharacterOutsideTheBasicPlaneCountsAsOne()
    {
        // Sedici caratteri, di cui uno fuori dal piano di base (due unità UTF-16): come li conta il campo di Godot.
        Assert.True(CharacterName.IsValid("Aiko \U0001F338 di Kyoto!"));
        Assert.False(CharacterName.IsValid("Aiko \U0001F338 di Kyoto!!"));
    }

    [Theory]
    [InlineData("Ai\nko", "Aiko")]
    [InlineData("Ai\tko", "Aiko")]
    [InlineData("\u200BAi\u202Eko\u200D", "Aiko")]
    [InlineData("\u0007 Aiko \r\n", "Aiko")]
    public void ControlAndFormatCharactersAreRemovedFromTheName(string name, string expected)
    {
        Assert.Equal(expected, CharacterName.Validate(name).Value);
    }

    [Theory]
    [InlineData("\u200B")]
    [InlineData(" \n\t\u202E ")]
    public void ANameOfOnlyInvisibleCharactersIsEmpty(string name)
    {
        Assert.Equal(SaveErrorCodes.CharacterNameEmpty, CharacterName.Validate(name).Errors[0].Code);
    }

    [Fact]
    public void TheLimitCountsTheCleanedName()
    {
        // Sedici caratteri visibili, con spazi ai bordi e caratteri invisibili in mezzo: valido.
        Assert.Equal("Sedici caratteri", CharacterName.Validate("   Sedici\u200B caratteri\n  ").Value);
        Assert.Equal(SaveErrorCodes.CharacterNameTooLong, CharacterName.Validate("  abcdefghij abcdefghij").Errors[0].Code);
    }

    [Theory]
    [InlineData("  abcdefghij abcdefghij", "abcdefghij abcde")]
    [InlineData("  Ai\nko ", "Aiko ")]
    [InlineData("\u200B", "")]
    [InlineData("Aiko \U0001F338 di Kyoto!!", "Aiko \U0001F338 di Kyoto!")]
    public void TheFieldKeepsAtMostSixteenCleanedCharacters(string typed, string expected)
    {
        Assert.Equal(expected, CharacterName.FitField(typed));
    }

    [Theory]
    [InlineData("Valle\ndei ciliegi\u200B", "Valledei ciliegi")]
    [InlineData("  \tValle  ", "Valle")]
    public void TheCampaignNameIsCleanedToo(string name, string expected)
    {
        using var data = CreationData();
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, Load(data));

        Assert.Equal(expected, store.New(CampaignId, name, "0.1.0", SampleCampaigns.Morning).Value.Name);
        Assert.Equal(expected, NameText.Clean(name));
    }

    [Fact]
    public void ACampaignNameOfOnlyInvisibleCharactersIsEmpty()
    {
        using var data = CreationData();
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, Load(data));

        Assert.Equal(SaveErrorCodes.CampaignNameEmpty, store.New(CampaignId, "\u200B\n", "0.1.0", SampleCampaigns.Morning).Errors[0].Code);
        Assert.False(CampaignStore.IsValidName("\u202E"));
    }

    [Fact]
    public void TheChoicesComeFromTheRegistriesInFileOrderWithTheDerivedKeys()
    {
        using var data = CreationData();
        var choices = CharacterChoices.From(Load(data));

        Assert.Equal(["human"], choices.Races.Select(choice => choice.Id));
        Assert.Equal(["warrior", "archer"], choices.Classes.Select(choice => choice.Id));
        Assert.Equal(["blacksmith", "alchemist"], choices.Jobs.Select(choice => choice.Id));
        Assert.Equal(new CharacterChoice("archer", "class.archer.name", "class.archer.desc"), choices.Classes[1]);
        Assert.Equal(new CharacterChoice("alchemist", "job.alchemist.name", "job.alchemist.desc"), choices.Jobs[1]);
        Assert.Equal(new CharacterChoice("human", "race.human.name", "race.human.desc"), choices.Races[0]);
        Assert.True(choices.IsComplete);
    }

    [Fact]
    public void ATestClassAddedToTheFileAppearsAmongTheChoices()
    {
        using var data = CreationData();
        data.Write("classi.json", """{ "entries": [ { "id": "warrior" }, { "id": "test_mage" }, { "id": "archer" } ] }""");

        var choices = CharacterChoices.From(Load(data));

        Assert.Equal(["warrior", "test_mage", "archer"], choices.Classes.Select(choice => choice.Id));
        Assert.Equal("class.test_mage.desc", choices.Classes[1].DescriptionKey);
    }

    [Fact]
    public void WithoutAClassTheChoicesAreNotComplete()
    {
        using var data = CreationData();
        data.Write("classi.json", """{ "entries": [] }""");

        Assert.False(CharacterChoices.From(Load(data)).IsComplete);
    }

    [Theory]
    [InlineData("""{ "entries": [ { "id": "warrior" }, { "id": "archer" } ] }""", "warrior")]
    [InlineData("""{ "entries": [ { "id": "archer" }, { "id": "warrior" } ] }""", "archer")]
    public void TheStartingClassIsTheFirstBaseClassOfTheFile(string classes, string expected)
    {
        // SNZ-352: alla creazione la classe non si sceglie più; il personaggio nasce con la prima classe base, e la classe della run la sceglie all'altare.
        using var data = CreationData();
        data.Write("classi.json", classes);

        Assert.Equal(expected, CharacterChoices.From(Load(data)).StartingClass);
    }

    [Fact]
    public void WithoutAClassThereIsNoStartingClass()
    {
        using var data = CreationData();
        data.Write("classi.json", """{ "entries": [] }""");

        Assert.Null(CharacterChoices.From(Load(data)).StartingClass);
    }

    [Fact]
    public void ASubclassIsRefusedAtTheCreation()
    {
        // SNZ-352, RF-141: si nasce con una classe base; una sottoclasse (con la classe madre, SNZ-346) non si prende creando il personaggio, neanche da un client.
        using var data = CreationData();
        data.Write("classi.json", """{ "entries": [ { "id": "warrior" }, { "id": "berserker", "parent": "warrior" } ] }""");

        var result = CharacterCreation.Add(Empty(), Load(data), Request(SampleCampaigns.MemberId, "Aiko", "berserker", "blacksmith"));

        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterChoiceUnknown, result.Errors[0].Code);
        Assert.Contains("characterClass", result.Errors[0].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void RacesClassesAndJobsHaveADescriptionKey()
    {
        using var data = CreationData();
        var keys = ContentTextKeys.For(Load(data)).Select(key => key.Key).ToList();

        Assert.Contains("class.warrior.desc", keys);
        Assert.Contains("job.blacksmith.desc", keys);
        Assert.Contains("race.human.name", keys);
        Assert.Contains("race.human.desc", keys);
    }

    [Fact]
    public void TheCreatedCharacterIsSavedWithRaceClassAndJobAsIds()
    {
        using var data = CreationData();
        using var saves = new TestSaveDirectory();
        var content = Load(data);
        var store = new CampaignStore(saves.Storage, content);
        var campaign = store.New(CampaignId, "Valle", "0.1.0", SampleCampaigns.Morning).Value;

        var created = CharacterCreation.Add(campaign, content, Request(SampleCampaigns.MemberId, "  Aiko ", "archer", "alchemist"));
        Assert.True(created.IsSuccess, string.Join("; ", created.Errors));
        store.Save(created.Value, SampleCampaigns.Morning);

        var reloaded = store.Load(CampaignId).Value;
        var member = Assert.Single(reloaded.Members);
        Assert.Equal(new CampaignMember(SampleCampaigns.MemberId, "Ada"), member);
        var character = Assert.Single(reloaded.Characters);
        Assert.Equal(SampleCampaigns.CharacterId, character.CharacterId);
        Assert.Equal(SampleCampaigns.MemberId, character.MemberId);
        Assert.Equal("Aiko", character.Name);
        Assert.Equal(new RaceId("human"), character.Race);
        Assert.Equal(new ClassId("archer"), character.CharacterClass);
        Assert.Equal(new JobId("alchemist"), character.Job);
        Assert.Empty(character.Inventory);
        Assert.Equal(Start, character.Location);

        var json = saves.Read(CampaignStore.PathOf(CampaignId));
        Assert.Contains("\"race\": \"human\"", json, StringComparison.Ordinal);
        Assert.Contains("\"characterClass\": \"archer\"", json, StringComparison.Ordinal);
        Assert.Contains("\"job\": \"alchemist\"", json, StringComparison.Ordinal);
        Assert.Equal("Valle", Assert.Single(store.List()).Campaign!.Name);
    }

    [Fact]
    public void ANewCampaignIsNotWrittenUntilItIsSaved()
    {
        using var data = CreationData();
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, Load(data));

        var campaign = store.New(CampaignId, "  Valle ", "0.1.0", SampleCampaigns.Morning);

        Assert.True(campaign.IsSuccess);
        Assert.Equal("Valle", campaign.Value.Name);
        Assert.Empty(store.List());
        Assert.Equal(SaveErrorCodes.CampaignNameEmpty, store.New(CampaignId, " ", "0.1.0", SampleCampaigns.Morning).Errors[0].Code);
    }

    [Fact]
    public void TwoMembersCanChooseTheSameClassAndTheSameJob()
    {
        using var data = CreationData();
        var content = Load(data);
        var campaign = Empty();

        var first = CharacterCreation.Add(campaign, content, Request(SampleCampaigns.MemberId, "Aiko", "warrior", "blacksmith")).Value;
        var second = CharacterCreation.Add(first, content, Request(OtherMemberId, "Bo", "warrior", "blacksmith") with { CharacterId = Guid.NewGuid() });

        Assert.True(second.IsSuccess, string.Join("; ", second.Errors));
        Assert.Equal(2, second.Value.Characters.Count);
        Assert.Equal(2, second.Value.Members.Count);
        Assert.All(second.Value.Characters, character => Assert.Equal(new ClassId("warrior"), character.CharacterClass));
        Assert.All(second.Value.Characters, character => Assert.Equal(new JobId("blacksmith"), character.Job));
    }

    [Fact]
    public void AMemberCreatesOneCharacterOnlySoClassAndJobDoNotChange()
    {
        using var data = CreationData();
        var content = Load(data);
        var first = CharacterCreation.Add(Empty(), content, Request(SampleCampaigns.MemberId, "Aiko", "warrior", "blacksmith")).Value;

        var again = CharacterCreation.Add(first, content, Request(SampleCampaigns.MemberId, "Aiko", "archer", "alchemist") with { CharacterId = Guid.NewGuid() });

        Assert.False(again.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterAlreadyCreated, again.Errors[0].Code);
        Assert.Equal(new ClassId("warrior"), Assert.Single(first.Characters).CharacterClass);
    }

    [Theory]
    [InlineData("elf", "warrior", "blacksmith", "race")]
    [InlineData("human", "mage", "blacksmith", "characterClass")]
    [InlineData("human", "warrior", "farmer", "job")]
    public void AChoiceThatIsNotInTheRegistriesIsRefused(string race, string characterClass, string job, string field)
    {
        using var data = CreationData();

        var result = CharacterCreation.Add(Empty(), Load(data), Request(SampleCampaigns.MemberId, "Aiko", characterClass, job) with { Race = new RaceId(race) });

        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterChoiceUnknown, result.Errors[0].Code);
        Assert.Contains(field, result.Errors[0].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AnInvalidNameIsRefusedByTheCreationToo()
    {
        using var data = CreationData();

        var result = CharacterCreation.Add(Empty(), Load(data), Request(SampleCampaigns.MemberId, "  ", "warrior", "blacksmith"));

        Assert.Equal(SaveErrorCodes.CharacterNameEmpty, result.Errors[0].Code);
    }

    [Fact]
    public void TheRealDataOfferOneRaceTwoClassesAndTheTwoJobs()
    {
        var choices = CharacterChoices.From(ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

        Assert.Single(choices.Races);
        Assert.Equal(["warrior", "archer"], choices.Classes.Select(choice => choice.Id));
        Assert.Equal(["blacksmith", "alchemist"], choices.Jobs.Select(choice => choice.Id));
        Assert.Equal("warrior", choices.StartingClass);
    }

    [Fact]
    public void ANewGameIsWrittenOnceWithItsFirstCharacter()
    {
        using var data = CreationData();
        using var saves = new TestSaveDirectory();
        var content = Load(data);
        var store = new CampaignStore(saves.Storage, content);

        var created = NewGame.Create(store, content, CampaignId, " Valle ", Request(SampleCampaigns.MemberId, "Aiko", "warrior", "alchemist"), "0.1.0", SampleCampaigns.Morning);

        Assert.True(created.IsSuccess, string.Join("; ", created.Errors));
        Assert.Equal(1, created.Value.Revision);
        var entry = Assert.Single(store.List());
        Assert.Equal("Valle", entry.Campaign!.Name);
        Assert.Equal("Aiko", Assert.Single(entry.Campaign.Characters).Name);
    }

    [Fact]
    public void TheRequestOfTheScreenBecomesTheCharacterOfTheMember()
    {
        var request = new NewGameRequest("Valle", "Aiko", new RaceId("human"), new ClassId("archer"), new JobId("blacksmith"));
        var member = new CampaignMember(SampleCampaigns.MemberId, "Ada");

        var character = request.ToCharacter(SampleCampaigns.CharacterId, member, Start);

        Assert.Equal(new NewCharacter(SampleCampaigns.CharacterId, member, "Aiko", new RaceId("human"), new ClassId("archer"), new JobId("blacksmith"), Start), character);
    }

    [Fact]
    public void ANewGameWithAWrongChoiceWritesNothing()
    {
        using var data = CreationData();
        using var saves = new TestSaveDirectory();
        var content = Load(data);
        var store = new CampaignStore(saves.Storage, content);

        var created = NewGame.Create(store, content, CampaignId, "Valle", Request(SampleCampaigns.MemberId, "Aiko", "mage", "alchemist"), "0.1.0", SampleCampaigns.Morning);

        Assert.False(created.IsSuccess);
        Assert.Empty(store.List());
    }

    [Theory]
    [InlineData("Valle", "Aiko", true)]
    [InlineData("Valle", "", false)]
    [InlineData("Valle", "   ", false)]
    [InlineData("", "Aiko", false)]
    [InlineData("Valle", "Diciassette carat", false)]
    public void CreateIsAvailableOnlyWithBothNamesValid(string campaignName, string characterName, bool expected)
    {
        using var data = CreationData();

        Assert.Equal(expected, NewGame.CanCreate(campaignName, characterName, CharacterChoices.From(Load(data))));
    }

    [Fact]
    public void CreateIsNotAvailableWithoutChoices()
    {
        using var data = CreationData();
        data.Write("job.json", """{ "entries": [] }""");

        Assert.False(NewGame.CanCreate("Valle", "Aiko", CharacterChoices.From(Load(data))));
    }

    [Fact]
    public void TheCreationErrorsAreTranslatedInBothLanguages()
    {
        var table = TranslationTable.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "testi", "testi.csv"))).Value;
        string[] codes =
        [
            SaveErrorCodes.CharacterNameEmpty,
            SaveErrorCodes.CharacterNameTooLong,
            SaveErrorCodes.CharacterChoiceUnknown,
            SaveErrorCodes.CharacterAlreadyCreated,
        ];

        foreach (var code in codes)
        {
            foreach (var language in Languages.Supported)
            {
                Assert.True(table.Has($"error.{code}", language), $"manca error.{code} in {language}");
            }
        }
    }

    private static NewCharacter Request(Guid memberId, string name, string characterClass, string job) =>
        new(SampleCampaigns.CharacterId, new CampaignMember(memberId, "Ada"), name, new RaceId("human"), new ClassId(characterClass), new JobId(job), Start);

    private static Campaign Empty() =>
        new(CampaignSchema.CurrentVersion, CampaignId, "Valle", 0, SampleCampaigns.Morning, "0.1.0", CampaignTime.Start, [], []);

    private static TestDataDirectory CreationData() =>
        new TestDataDirectory()
            .WriteEmptyFiles(ContentCatalog.Standard)
            .Write("razze.json", """{ "entries": [ { "id": "human" } ] }""")
            .Write("classi.json", """{ "entries": [ { "id": "warrior" }, { "id": "archer" } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "blacksmith" }, { "id": "alchemist" } ] }""");

    private static ContentDb Load(TestDataDirectory data)
    {
        var loaded = ContentLoader.Load(data.Source);
        Assert.True(loaded.IsSuccess, string.Join("; ", loaded.Errors));
        return loaded.Value;
    }
}
