using System.Text.Json.Nodes;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Models;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-121: l'aspetto del personaggio. Si salva con lui e viaggia in rete; chi non ce l'ha, o ce l'ha rovinato, prende
/// quello di partenza senza errori; le voci vengono dai dati.
/// </summary>
public sealed class AppearanceTests
{
    private static readonly CharacterAppearance Chosen = SampleCampaigns.Appearance;

    private static readonly CharacterAppearance Starting = new(
        new("skin_clay"), new("hair_short"), new("hair_brown"), new("shirt"), new("cloth_linen"), new("trousers"), new("cloth_blue"), new("low_shoes"), new("cloth_linen"),
        new("eyes_large"), new("eyes_green"), new("beard_none"));

    // Ciò che può arrivare dalla rete, o da un file toccato a mano, al posto di un aspetto.
    public static TheoryData<string> Ruined =>
    [
        "null",
        "7",
        "\"rosso\"",
        "[]",
        "{}",
        """{ "skin": null, "hair": 3, "top": ["shirt"] }""",
        """{ "skin": "skin_clay", "hair": "\ud800", "top": "shirt" }""",
        """{ "skin": "\udc00x", "hair": "hair_long", "top": "shirt" }""",
        """{ "skin": "skin_clay", "hair": "hair_long", "hairDye": "hair_black", "top": "crown_of_thorns", "topDye": "cloth_red", "bottom": "trousers", "bottomDye": "cloth_red", "shoes": "low_shoes", "shoesDye": "cloth_red" }""",
        """{ "skin": "cloth_red", "hair": "hair_long", "hairDye": "hair_black", "top": "shirt", "topDye": "cloth_red", "bottom": "trousers", "bottomDye": "cloth_red", "shoes": "low_shoes", "shoesDye": "cloth_red" }""",
        """{ "skin": "skin_dark", "hair": "hair_long", "hairDye": "hair_black", "top": "trousers", "topDye": "cloth_red", "bottom": "shirt", "bottomDye": "cloth_red", "shoes": "low_shoes", "shoesDye": "cloth_red" }""",
    ];

    [Fact]
    public void TheStartingAppearance_IsTheFirstEntryOfEveryPart_WithItsOwnDye() =>
        Assert.Equal(Starting, Appearances.Starting(SaveTestContent.Load()));

    [Fact]
    public void TheAppearance_IsSavedWithTheCharacter()
    {
        var text = CampaignCodec.Write(SampleCampaigns.WithCharacter(Empty()));

        Assert.Equal(Chosen, CampaignCodec.Read(text, SaveTestContent.Load()).Value.Characters[0].Appearance);
    }

    [Theory]
    [MemberData(nameof(Ruined))]
    public void ARuinedAppearance_InASave_BecomesTheStartingOne_AndTheCampaignOpens(string appearance)
    {
        var read = CampaignCodec.Read(SavedWith(appearance), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(Starting, read.Value.Characters[0].Appearance);
        Assert.Equal("Aiko", read.Value.Characters[0].Name);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ACharacterFromBefore_OpensWithTheStartingAppearance(int version)
    {
        var text = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"campaign.v{version}.json"));

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.Equal(Starting, read.Value.Characters[0].Appearance);
        Assert.Contains("\"appearance\"", CampaignCodec.Write(read.Value), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSampleOfThisVersion_KeepsItsAppearance()
    {
        var text = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", "campaign.v6.json"));

        Assert.Equal(Chosen, CampaignCodec.Read(text, SaveTestContent.Load()).Value.Characters[0].Appearance);
    }

    // SNZ-147: chi aveva già scelto pelle e vestiti li tiene, e ha gli occhi di partenza.
    [Fact]
    public void ACharacterWithoutEyes_KeepsTheRest_AndGetsTheStartingEyes()
    {
        var text = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", "campaign.v4.json"));

        Assert.Equal(Chosen with { Eyes = Starting.Eyes, EyesDye = Starting.EyesDye, Beard = Starting.Beard }, CampaignCodec.Read(text, SaveTestContent.Load()).Value.Characters[0].Appearance);
    }

    // SNZ-151: chi c'era prima delle barbe non ne ha, e il resto è suo.
    [Fact]
    public void ACharacterFromBeforeTheBeards_OpensWithoutABeard_AndKeepsTheRest()
    {
        var text = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", "campaign.v5.json"));

        Assert.Equal(Chosen with { Beard = new("beard_none") }, CampaignCodec.Read(text, SaveTestContent.Load()).Value.Characters[0].Appearance);
    }

    // Una barba che qui non c'è, dalla rete o da un salvataggio: nessuna barba, nessun errore, e il resto com'era.
    [Theory]
    [InlineData("beard_of_bees")]
    [InlineData("hair_short")]
    [InlineData("")]
    [InlineData(null)]
    public void AnUnknownBeard_IsNoBeard_AndNothingElseChanges(string? beard)
    {
        var content = SaveTestContent.Load();
        var look = Chosen with { Beard = beard is null ? default : new(beard) };
        var present = PresentCharacters.FromBytes(new PresentCharacters([new PresentCharacter(1, Guid.NewGuid(), "Aiko", true, "warrior", look)]).ToBytes());

        Assert.False(Appearances.IsValid(content, look));
        Assert.Equal(Chosen with { Beard = new("beard_none") }, Appearances.OrStarting(content, present!.Characters[0].Appearance));
        Assert.Equal(Chosen with { Beard = new("beard_none") }, Created(content, look).Appearance);
    }

    [Theory]
    [InlineData("eyes_none", "eyes_blue")]
    [InlineData("eyes_button", "cloth_red")]
    [InlineData(null, null)]
    public void WrongEyes_BecomeTheStartingOnes_AndNothingElseChanges(string? eyes, string? dye)
    {
        var content = SaveTestContent.Load();
        var look = Chosen with { Eyes = eyes is null ? default : new(eyes), EyesDye = dye is null ? default : new(dye) };

        Assert.False(Appearances.IsValid(content, look));
        Assert.Equal(Chosen with { Eyes = Starting.Eyes, EyesDye = Starting.EyesDye }, Appearances.OrStarting(content, look));
    }

    [Fact]
    public void TheHost_KeepsTheChosenAppearance_AndGivesTheStartingOne_ToAWrongOne()
    {
        var content = SaveTestContent.Load();

        Assert.Equal(Chosen, Created(content, Chosen).Appearance);
        Assert.Equal(Starting, Created(content, null).Appearance);
        Assert.Equal(Starting, Created(content, Chosen with { Top = new("crown_of_thorns") }).Appearance);
    }

    // L'aspetto si sceglie creando il personaggio: un rapporto del client non lo cambia.
    [Fact]
    public void AReport_DoesNotChangeTheAppearance()
    {
        var campaign = SampleCampaigns.WithCharacter(Empty());
        var reported = campaign.Characters[0] with { Appearance = Starting, JobExperience = 1 };

        var updated = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId, reported).Value;

        Assert.Equal(Chosen, updated.Characters[0].Appearance);
    }

    [Fact]
    public void TheChoiceOfTheScreen_ReachesTheNewCharacter()
    {
        var request = new NewGameRequest("Valle", "Aiko", new("human"), new("warrior"), new("blacksmith"), Chosen);

        var character = request.ToCharacter(Guid.NewGuid(), new CampaignMember(Guid.NewGuid(), "Ada"), new CharacterLocation("base_camp", 0f, 0f, 0f));

        Assert.Equal(Chosen, character.Appearance);
    }

    [Fact]
    public void TheAppearance_GoesThroughTheNet()
    {
        var request = new CharacterCreateRequest("Aiko", "human", "warrior", "blacksmith", Chosen);
        var present = new PresentCharacters([new PresentCharacter(1, Guid.NewGuid(), "Aiko", true, "warrior", Chosen)]);

        Assert.Equal(Chosen, CharacterCreateRequest.FromBytes(request.ToBytes())!.Appearance);
        Assert.Equal(present.Characters, PresentCharacters.FromBytes(present.ToBytes())!.Characters);
        Assert.True(NetProtocol.Version >= 17, "il protocollo di prima non sa della barba (SNZ-151)");
    }

    [Theory]
    [MemberData(nameof(Ruined))]
    public void ARuinedAppearance_FromTheNet_IsReadWithoutErrors_AndBecomesTheStartingOne(string appearance)
    {
        var content = SaveTestContent.Load();
        byte[] json = [.. System.Text.Encoding.UTF8.GetBytes($$"""{ "name": "Aiko", "race": "human", "characterClass": "warrior", "job": "blacksmith", "appearance": {{appearance}} }""")];

        var request = CharacterCreateRequest.FromBytes([CharacterCreateRequest.TypeId, .. json]);

        Assert.NotNull(request);
        Assert.Equal(Starting, Created(content, request.Appearance).Appearance);
    }

    // Quattro personaggi coi nomi e gli ID più lunghi che ci sono: l'elenco dei presenti deve arrivare.
    [Fact]
    public void FourPresentCharacters_WithTheLongestIds_FitInAMessage()
    {
        var id = new string('a', Sanzen.Core.Common.ContentIdFormat.MaxLength);
        var look = new CharacterAppearance(new(id), new(id), new(id), new(id), new(id), new(id), new(id), new(id), new(id), new(id), new(id), new(id));
        var name = string.Concat(Enumerable.Repeat("\U0001F600", CharacterName.MaxLength));
        var present = new PresentCharacters([.. Enumerable.Range(1, NetProtocol.MaxPlayers).Select(_ => new PresentCharacter(int.MaxValue, Guid.NewGuid(), name, true, id, look))]);

        Assert.NotNull(PresentCharacters.FromBytes(present.ToBytes()));
    }

    [Fact]
    public void ARandomAppearance_IsAlwaysOneThatCanBeWorn_AndReachesEveryEntry()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var random = new Random(121);
        var seen = new HashSet<string>();
        for (var turn = 0; turn < 500; turn++)
        {
            var look = Appearances.Random(content, random.Next);
            Assert.True(Appearances.IsValid(content, look), look.ToString());
            seen.UnionWith([look.Skin.Value, look.Hair.Value, look.HairDye.Value, look.Top.Value, look.TopDye.Value, look.Bottom.Value, look.Shoes.Value, look.Eyes.Value, look.EyesDye.Value, look.Beard.Value]);
        }

        Assert.Superset(content.Wearables.All.Select(wearable => wearable.Id.Value).Concat(content.Dyes.All.Select(dye => dye.Id.Value)).Concat(content.Eyes.All.Select(eyes => eyes.Id.Value)).ToHashSet(), seen);
    }

    // La schermata: avanti per tutte le voci di una scelta si torna da dove si è partiti, e cambia solo quella.
    [Fact]
    public void SteppingThroughEverySlot_ShowsEveryChoice_AndComesBack()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var start = Appearances.Starting(content);
        foreach (var slot in AppearanceSlots.All)
        {
            var choices = AppearanceSlots.Choices(content, slot);
            var look = start;
            var seen = new List<string>();
            foreach (var _ in choices)
            {
                Assert.True(Appearances.IsValid(content, look), $"{slot}: {look}");
                Assert.Equal(start, AppearanceSlots.With(look, slot, AppearanceSlots.Chosen(start, slot)));
                seen.Add(AppearanceSlots.Chosen(look, slot));
                look = AppearanceSlots.Step(content, look, slot, 1);
            }

            Assert.Equal(start, look);
            Assert.Equal(choices.Order(), seen.Order());
            Assert.Equal(start, AppearanceSlots.Step(content, AppearanceSlots.Step(content, start, slot, -1), slot, 1));
        }
    }

    // SNZ-195: l'anteprima di una voce porta i pezzi di partenza, i colori scelti e la voce al suo posto; cambia solo coi colori.
    [Fact]
    public void APreview_HasTheStartingPieces_TheChosenColors_AndThePiece()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var start = Appearances.Starting(content);
        foreach (var slot in AppearanceSlots.All.Where(slot => !AppearanceSlots.IsDye(slot)))
        {
            foreach (var id in AppearanceSlots.Choices(content, slot))
            {
                var preview = AppearanceSlots.Preview(content, Chosen, slot, id);
                Assert.Equal(id, AppearanceSlots.Chosen(preview, slot));
                Assert.Equal((Chosen.Skin, Chosen.HairDye, Chosen.EyesDye, Chosen.TopDye, Chosen.BottomDye, Chosen.ShoesDye), (preview.Skin, preview.HairDye, preview.EyesDye, preview.TopDye, preview.BottomDye, preview.ShoesDye));
                foreach (var other in AppearanceSlots.All.Where(other => other != slot && !AppearanceSlots.IsDye(other)))
                {
                    Assert.Equal(AppearanceSlots.Chosen(start, other), AppearanceSlots.Chosen(preview, other));
                }

                // Un altro pezzo scelto non la cambia; un altro colore sì.
                Assert.Equal(preview, AppearanceSlots.Preview(content, Chosen with { Hair = start.Hair, Top = start.Top, Beard = start.Beard }, slot, id));
                Assert.NotEqual(preview, AppearanceSlots.Preview(content, Chosen with { Skin = new("skin_test") }, slot, id));
            }
        }
    }

    [Fact]
    public void TheGameData_HasSomethingToChoose_AndEveryToneIsInThePalette()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;

        Assert.True(Appearances.IsValid(content, Appearances.Starting(content)));
        Assert.True(Appearances.Of(content, WearablePart.Hair).Count >= 4 && Appearances.Of(content, WearablePart.Hair).Any(hair => hair.Model is null));
        Assert.True(Appearances.Of(content, WearablePart.Top).Count >= 3 && Appearances.Of(content, WearablePart.Bottom).Count >= 3);
        Assert.True(Appearances.Of(content, WearablePart.Shoes).Count >= 2);
        Assert.True(Appearances.Of(content, WearablePart.Beard).Count >= 6 && content.Wearables.Get(Appearances.Starting(content).Beard).Model is null, "si parte senza barba (SNZ-151)");
        Assert.True(Appearances.Of(content, DyeUse.Skin).Count >= 5 && Appearances.Of(content, DyeUse.Hair).Count >= 6 && Appearances.Of(content, DyeUse.Cloth).Count >= 6);
        var palette = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.Models, ModelFolderVerifier.Palette)))!["colors"]!.AsArray()
            .Select(color => color!["color"]!.GetValue<string>()).ToHashSet();

        // La pelle non ha il colore della camicia di lino: se no, vestito, il personaggio sembra nudo (SNZ-120).
        Assert.Empty(Appearances.Of(content, DyeUse.Skin).Where(skin => Appearances.Of(content, DyeUse.Cloth).Any(cloth => Distance(skin.Tones[1], cloth.Tones[1]) < 12)).Select(skin => skin.Id));
        Assert.Subset(palette, content.Dyes.All.SelectMany(dye => dye.Tones.Concat(dye.Mouth ?? []).Concat(dye.Brows?.SelectMany(brow => brow.Tones) ?? [])).Concat(DyeDef.SkinKeys).Concat(DyeDef.ClothKeys).ToHashSet());

        static double Distance(string a, string b) => Math.Sqrt(new[] { 1, 3, 5 }.Sum(at => Math.Pow(Convert.ToInt32(a.Substring(at, 2), 16) - Convert.ToInt32(b.Substring(at, 2), 16), 2)));
    }

    [Theory]
    [InlineData("""{ "id": "shirt", "part": "top", "model": "m", "dye": "cloth_none" }""", "dye", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "id": "shirt", "part": "top", "model": "m", "dye": "hair_brown" }""", "dye", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "shirt", "part": "hat", "model": "m", "dye": "cloth_linen" }""", "part", ContentErrorCodes.InvalidValue)]
    public void AWrongWearable_IsNamed(string entry, string field, string code)
    {
        using var data = SaveTestContent.Data().Write("vestiti.json", $$"""{ "entries": [ {{entry}} ] }""");

        var error = Assert.IsType<ContentError>(Assert.Single(ContentLoader.Load(data.Source, SaveTestContent.Catalog).Errors));
        Assert.Equal(("shirt", field, code), (error.EntryId, error.Field, error.Code));
    }

    [Theory]
    [InlineData("""["#ffffff", "#eeeeee", "#dddddd"]""")]
    [InlineData("""["#ffffff", "#eeeeee", "#dddddd", "#CCCCCC"]""")]
    [InlineData("""["#ffffff", "#eeeeee", "#dddddd", null]""")]
    [InlineData("""["#ffffff", "#eeeeee", "#dddddd", "cccccc"]""")]
    public void AWrongDye_IsNamed(string tones)
    {
        using var data = SaveTestContent.Data().Write("vestiti.json", """{ "entries": [] }""")
            .Write("tinte.json", $$"""{ "entries": [ { "id": "cloth_x", "use": "cloth", "tones": {{tones}} } ] }""");

        var error = Assert.IsType<ContentError>(Assert.Single(ContentLoader.Load(data.Source, SaveTestContent.Catalog).Errors));
        Assert.Equal(("cloth_x", "tones", ContentErrorCodes.InvalidValue), (error.EntryId, error.Field, error.Code));
    }

    private static CampaignCharacter Created(ContentDb content, CharacterAppearance? appearance)
    {
        var character = new NewCharacter(
            Guid.NewGuid(), new CampaignMember(Guid.NewGuid(), "Ada"), "Aiko", new("human"), new("warrior"), new("blacksmith"), new CharacterLocation("base_camp", 0f, 0f, 0f), appearance);
        return CharacterCreation.Add(Empty(), content, character).Value.Characters[0];
    }

    private static string SavedWith(string appearance)
    {
        var root = JsonNode.Parse(CampaignCodec.Write(SampleCampaigns.WithCharacter(Empty())))!;
        root["characters"]![0]!["appearance"] = "@aspetto@";

        // Il testo si innesta com'è: un testo spezzato non passa da un nodo.
        return root.ToJsonString().Replace("\"@aspetto@\"", appearance, StringComparison.Ordinal);
    }

    private static Campaign Empty() =>
        new(CampaignSchema.CurrentVersion, Guid.NewGuid(), "Valle", 0, SampleCampaigns.Morning, "0.1.0", CampaignTime.Start, [], []);
}
