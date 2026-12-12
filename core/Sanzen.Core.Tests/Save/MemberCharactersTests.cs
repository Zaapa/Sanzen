using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// T-011, RF-03, RF-04, D-42: il personaggio di ogni membro nella partita dell'ospite. Il membro ritrova il
/// suo (o non ne ha, e lo crea), non prende quello di un altro, entra al campo base, ed esce salvato come l'ha
/// lasciato; se esce in un dungeon, è salvato al campo base con ciò che ha addosso.
/// </summary>
public sealed class MemberCharactersTests
{
    private static readonly Guid OtherMember = Guid.Parse("7a7a7a7a-0b8d-4c3e-9a51-2d7e8f90ab12");
    private static readonly Guid OtherCharacter = Guid.Parse("8b8b8b8b-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly CharacterLocation BaseCamp = new("test_play", 0f, 0f, 0f);

    [Fact]
    public void AMember_FindsTheirOwnCharacter_ANewMemberHasNone()
    {
        var campaign = TwoMembers();

        Assert.Equal(SampleCampaigns.CharacterId, MemberCharacters.Of(campaign, SampleCampaigns.MemberId)?.CharacterId);
        Assert.Equal(OtherCharacter, MemberCharacters.Of(campaign, OtherMember)?.CharacterId);
        Assert.Null(MemberCharacters.Of(campaign, Guid.NewGuid()));
    }

    [Fact]
    public void AJoiningMember_AppearsAtTheBaseCamp_WithEverythingElseUnchanged()
    {
        var campaign = TwoMembers();
        var before = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;

        var arrived = MemberCharacters.Of(MemberCharacters.Arrive(campaign, SampleCampaigns.MemberId, BaseCamp), SampleCampaigns.MemberId)!;

        Assert.Equal(BaseCamp, arrived.Location);
        Assert.Equal(before with { Location = BaseCamp }, arrived);
    }

    [Fact]
    public void AReport_UpdatesLevelExperienceInventoryAndEquipment_OfTheMembersOwnCharacter()
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;
        var sword = own.Inventory[0]!;
        var reported = own with
        {
            Level = 4,
            Experience = 410,
            Inventory = [null, null, own.Inventory[2]],
            Equipment = new CampaignEquipment(sword, null),
            Location = new CharacterLocation("altrove", 99f, 0f, 99f),
        };

        var result = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId, reported);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors));
        var saved = MemberCharacters.Of(result.Value, SampleCampaigns.MemberId)!;
        Assert.Equal(4, saved.Level);
        Assert.Equal(410, saved.Experience);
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
            own with { Inventory = [new ItemStack(Guid.NewGuid(), new ItemId("spada_che_non_esiste"), 1)] });

        Assert.False(result.IsSuccess);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, result.Errors[0].Code);
    }

    [Fact]
    public void ALeavingMember_IsSavedWhereTheyLeft_WithWhatTheyCarry()
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;
        var leftAt = new CharacterLocation("test_play", 4.5f, 0f, -2f);

        var left = MemberCharacters.Of(MemberCharacters.Leave(campaign, SampleCampaigns.MemberId, leftAt, _ => false, BaseCamp), SampleCampaigns.MemberId)!;

        Assert.Equal(own with { Location = leftAt }, left);
    }

    [Fact]
    public void ALeavingMember_WithoutAKnownPosition_KeepsTheLastOne()
    {
        var campaign = TwoMembers();

        var left = MemberCharacters.Leave(campaign, SampleCampaigns.MemberId, null, _ => false, BaseCamp);

        Assert.Equal(campaign, left);
    }

    [Fact]
    public void AMemberLeavingInsideADungeon_IsSavedAtTheBaseCamp_WithWhatTheyCarry()
    {
        var campaign = TwoMembers();
        var own = MemberCharacters.Of(campaign, SampleCampaigns.MemberId)!;
        var inDungeon = new CharacterLocation("dungeon_di_prova", 30f, -4f, 12f);

        var left = MemberCharacters.Of(
            MemberCharacters.Leave(campaign, SampleCampaigns.MemberId, inDungeon, location => location == "dungeon_di_prova", BaseCamp),
            SampleCampaigns.MemberId)!;

        Assert.Equal(own with { Location = BaseCamp }, left);
        Assert.Equal(own.Inventory, left.Inventory);
        Assert.Equal(own.Equipment, left.Equipment);
    }

    [Fact]
    public void LeavingOrArriving_WithoutACharacter_ChangesNothing()
    {
        var campaign = TwoMembers();
        var stranger = Guid.NewGuid();

        Assert.Equal(campaign, MemberCharacters.Arrive(campaign, stranger, BaseCamp));
        Assert.Equal(campaign, MemberCharacters.Leave(campaign, stranger, BaseCamp, _ => false, BaseCamp));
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
