using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;

namespace Sanzen.Core.Tests.Support;

/// <summary>Partite di prova, coi contenuti di <see cref="SaveTestContent"/>.</summary>
public static class SampleCampaigns
{
    public static readonly Guid MemberId = Guid.Parse("6f1c2a4e-0b8d-4c3e-9a51-2d7e8f90ab12");
    public static readonly Guid CharacterId = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");
    public static readonly Guid SwordInstance = Guid.Parse("a1b2c3d4-e5f6-4789-8abc-def012345678");
    public static readonly Guid HerbInstance = Guid.Parse("b2c3d4e5-f6a7-4890-9bcd-ef0123456789");
    public static readonly CharacterAppearance Appearance = new(
        new("skin_dark"), new("hair_long"), new("hair_black"), new("tunic"), new("cloth_red"), new("shorts"), new("cloth_linen"), new("low_shoes"), new("cloth_blue"),
        new("eyes_button"), new("eyes_blue"), new("beard_full"));

    public static readonly DateTimeOffset Morning = new(2026, 12, 11, 9, 30, 0, TimeSpan.FromHours(1));

    /// <summary>La partita <paramref name="campaign"/> con un membro e il suo personaggio, al giorno <paramref name="gameDay"/>.</summary>
    public static Campaign WithCharacter(Campaign campaign, int gameDay = 3, string raceId = "human", string itemId = "iron_sword") =>
        campaign with
        {
            Time = new CampaignTime(gameDay, 615, ((gameDay - 1) * 1440L) + 615),
            Members = [new CampaignMember(MemberId, "Aiko")],
            Characters =
            [
                new CampaignCharacter(
                    CharacterId,
                    MemberId,
                    "Aiko",
                    new RaceId(raceId),
                    new ClassId("warrior"),
                    new JobId("blacksmith"),
                    [
                        new PlacedStack(0, 0, new ItemStack(SwordInstance, new ItemId(itemId), 1)),
                        new PlacedStack(2, 0, new ItemStack(HerbInstance, new ItemId("healing_herb"), 7)),
                    ],
                    CampaignEquipment.Empty,
                    new CharacterLocation("base_camp", 12.25f, 0.5f, -3.75f),
                    Level: 3,
                    Experience: 260,
                    Appearance),
            ],
        };
}
