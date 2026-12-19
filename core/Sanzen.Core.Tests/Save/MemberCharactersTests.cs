using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// T-011, RF-03, RF-04, D-42: il personaggio di ogni membro nella partita dell'ospite. Il membro ritrova il
/// suo (o non ne ha, e lo crea), non prende quello di un altro, esce salvato come l'ha lasciato e dove era, anche
/// in un dungeon, e ricomincia da lì; in un dungeon è protetto per qualche secondo; se il punto non è più valido,
/// ricomincia dal campo base.
/// </summary>
public sealed class MemberCharactersTests
{
    private static readonly Guid OtherMember = Guid.Parse("7a7a7a7a-0b8d-4c3e-9a51-2d7e8f90ab12");
    private static readonly Guid OtherCharacter = Guid.Parse("8b8b8b8b-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly CharacterLocation BaseCamp = new("test_play", 0f, 0f, 3f);
    private static readonly CharacterLocation InDungeon = new("dungeon_di_prova", 30f, -4f, 12f);
    private static readonly WorldPlaces Places = new(BaseCamp, at => at.LocationId is "test_play" or "dungeon_di_prova", id => id == "dungeon_di_prova");

    [Fact]
    public void AMember_FindsTheirOwnCharacter_ANewMemberHasNone()
    {
        var campaign = TwoMembers();

        Assert.Equal(SampleCampaigns.CharacterId, MemberCharacters.Of(campaign, SampleCampaigns.MemberId)?.CharacterId);
        Assert.Equal(OtherCharacter, MemberCharacters.Of(campaign, OtherMember)?.CharacterId);
        Assert.Null(MemberCharacters.Of(campaign, Guid.NewGuid()));
    }

    [Theory]
    [InlineData("test_play")]
    [InlineData("dungeon_di_prova")]
    public void AReturningMember_AppearsWhereTheyLeft_InAnyPlace_WithEverythingElseUnchanged(string locationId)
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;
        var last = new CharacterLocation(locationId, 4.5f, 0f, -2f);

        var left = MemberCharacters.Leave(campaign, SampleCampaigns.MemberId, last);
        var arrived = MemberCharacters.Of(MemberCharacters.Arrive(left, SampleCampaigns.MemberId, Places), SampleCampaigns.MemberId)!;

        Assert.Equal(own with { Location = last }, arrived);
    }

    [Theory]
    [InlineData("luogo_tolto", 1f, 0f, 1f)]
    [InlineData("test_play", float.NaN, 0f, 1f)]
    [InlineData("test_play", 1f, float.PositiveInfinity, 1f)]
    [InlineData("test_play", 1f, 0f, float.NegativeInfinity)]
    public void AReturningMember_WhoseLastPointIsNoLongerValid_AppearsAtTheBaseCamp(string locationId, float x, float y, float z)
    {
        var campaign = MemberCharacters.Leave(TwoMembers(), SampleCampaigns.MemberId, new CharacterLocation(locationId, x, y, z));

        var arrived = MemberCharacters.Of(MemberCharacters.Arrive(campaign, SampleCampaigns.MemberId, Places), SampleCampaigns.MemberId)!;

        Assert.Equal(BaseCamp, arrived.Location);
    }

    // ND-01, D-50: la regione esce dal gioco. Chi era nella regione, in un salvataggio di prima, ricomincia davanti al portale della città;
    // chi ha un punto rotto in un luogo che c'è ancora, al campo base come prima; e senza il portale in città, al campo base.
    [Theory]
    [InlineData("regione", 120f, 4f, 87f, true)]
    [InlineData("regione_della_valle", 1f, 0f, 1f, true)]
    [InlineData("test_play", float.NaN, 0f, 1f, false)]
    public void AReturningMember_FromThePlaceThatLeftTheGame_AppearsInFrontOfTheTownPortal(string locationId, float x, float y, float z, bool atTheAltar)
    {
        var altar = new CharacterLocation("citta", 29.5f, 0f, 3.5f);
        var places = Places with { Altar = altar, Knows = id => id is "test_play" or "dungeon_di_prova" or "citta" };
        var campaign = MemberCharacters.Leave(TwoMembers(), SampleCampaigns.MemberId, new CharacterLocation(locationId, x, y, z));

        var arrived = MemberCharacters.Of(MemberCharacters.Arrive(campaign, SampleCampaigns.MemberId, places), SampleCampaigns.MemberId)!;
        var withoutPortal = MemberCharacters.Of(MemberCharacters.Arrive(campaign, SampleCampaigns.MemberId, places with { Altar = null }), SampleCampaigns.MemberId)!;

        Assert.Equal(atTheAltar ? altar : BaseCamp, arrived.Location);
        Assert.Equal(BaseCamp, withoutPortal.Location);
    }

    [Fact]
    public void OnlyWhoStartsInADungeon_IsProtected_ForTheSecondsOfTheParameter()
    {
        var parameters = new DungeonParameters(600, 4, new DungeonFloorParameters(8, 4, 6, 1, 3, 1, 2, 0.6, 0.3, 0.5, [20, 40, 60, 80]), new DungeonRestParameters(0.1, 2, 3));

        Assert.Equal(4, MemberCharacters.ProtectionSeconds(InDungeon, Places, parameters));
        Assert.Equal(0, MemberCharacters.ProtectionSeconds(BaseCamp, Places, parameters));
    }

    [Fact]
    public void AReport_UpdatesInventoryAndEquipment_ButNotLevelNorExperience_OfTheMembersOwnCharacter()
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;
        var sword = own.Inventory[0].Item;
        var reported = own with
        {
            Level = 4,
            Experience = 410,
            Inventory = [own.Inventory[1]],
            Equipment = new CampaignEquipment(Weapon: sword),
            Location = new CharacterLocation("altrove", 99f, 0f, 99f),
        };

        var result = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId, reported);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors));
        var saved = MemberCharacters.Of(result.Value, SampleCampaigns.MemberId)!;

        // SNZ-92: un rapporto che alza il livello non vale, lo tiene l'ospite.
        Assert.Equal((own.Level, own.Experience), (saved.Level, saved.Experience));
        Assert.Equal(reported.Inventory, saved.Inventory);
        Assert.Equal(sword, saved.Equipment.Weapon);

        // Dove sta il personaggio lo sa l'ospite, non il rapporto del client.
        Assert.Equal(own.Location, saved.Location);
        Assert.Equal(MemberCharacters.Of(campaign, OtherMember), MemberCharacters.Of(result.Value, OtherMember));
    }

    [Fact]
    public void AMember_CannotReportTheCharacterOfAnother()
    {
        var campaign = TwoMembers();
        var others = MemberCharacters.Of(campaign, OtherMember)!;

        var result = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId, others with { Level = 9, MemberId = SampleCampaigns.MemberId });

        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterNotYours, result.Errors[0].Code);
    }

    [Fact]
    public void AReport_OfAnUnknownCharacter_IsRefused()
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;

        var result = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId, own with { CharacterId = Guid.NewGuid() });

        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterNotYours, result.Errors[0].Code);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("class")]
    [InlineData("job")]
    [InlineData("race")]
    public void AReport_CannotChangeNameRaceClassOrJob(string field)
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;
        var changed = field switch
        {
            "name" => own with { Name = "Altro" },
            "class" => own with { CharacterClass = new ClassId("mage") },
            "job" => own with { Job = new JobId("alchemist") },
            _ => own with { Race = new RaceId("elf") },
        };

        var result = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId, changed);

        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterIdentityChanged, result.Errors[0].Code);
    }

    [Fact]
    public void AReport_WithAnItemTheRegistriesDoNotHave_IsRefused()
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;

        var result = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId,
            own with { Inventory = [new PlacedStack(0, 0, new ItemStack(Guid.NewGuid(), new ItemId("spada_che_non_esiste"), 1))] });

        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, result.Errors[0].Code);
    }

    [Fact]
    public void ALeavingMember_IsSavedWhereTheyLeft_WithWhatTheyCarry()
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;
        var leftAt = new CharacterLocation("test_play", 4.5f, 0f, -2f);

        var left = MemberCharacters.Of(MemberCharacters.Leave(campaign, SampleCampaigns.MemberId, leftAt), SampleCampaigns.MemberId)!;

        Assert.Equal(own with { Location = leftAt }, left);
    }

    [Fact]
    public void ALeavingMember_WithoutAKnownPosition_KeepsTheLastOne()
    {
        var campaign = TwoMembers();

        var left = MemberCharacters.Leave(campaign, SampleCampaigns.MemberId, null);

        Assert.Equal(campaign, left);
    }

    [Fact]
    public void LeavingOrArriving_WithoutACharacter_ChangesNothing()
    {
        var campaign = TwoMembers();
        var stranger = Guid.NewGuid();

        Assert.Equal(campaign, MemberCharacters.Arrive(campaign, stranger, Places));
        Assert.Equal(campaign, MemberCharacters.Leave(campaign, stranger, BaseCamp));
    }

    [Fact]
    public void AMemberJoiningForTheFirstTime_CreatesTheirCharacter_OnlyOnce()
    {
        var campaign = TwoMembers();
        var newcomer = new CampaignMember(Guid.NewGuid(), "Nuovo");
        var content = SaveTestContent.Load();
        var first = new NewCharacter(Guid.NewGuid(), newcomer, "Nuovo", new RaceId("human"), new ClassId("warrior"), new JobId("blacksmith"), BaseCamp);

        var created = CharacterCreation.Add(campaign, content, first);
        Assert.True(created.IsSuccess, string.Join("; ", created.Errors));
        Assert.Equal(first.CharacterId, MemberCharacters.Of(created.Value, newcomer.MemberId)?.CharacterId);

        var again = CharacterCreation.Add(created.Value, content, first with { CharacterId = Guid.NewGuid() });
        Assert.False(again.IsSuccess);
        Assert.Equal(SaveErrorCodes.CharacterAlreadyCreated, again.Errors[0].Code);
    }

    private static Campaign TwoMembers()
    {
        var empty = new Campaign(CampaignSchema.CurrentVersion, Guid.Parse("13131313-2222-4333-8444-555555555555"), "Prova T-011", 4,
            SampleCampaigns.Morning, "0.1.0", CampaignTime.Start, [], []);
        var one = SampleCampaigns.WithCharacter(empty);
        var mine = one.Characters[0];
        var other = mine with
        {
            CharacterId = OtherCharacter,
            MemberId = OtherMember,
            Name = "Bruno",
            Inventory = [],
            Level = 2,
            Experience = 120,
        };
        return one with
        {
            Members = [.. one.Members, new CampaignMember(OtherMember, "Bruno")],
            Characters = [.. one.Characters, other],
        };
    }
}
