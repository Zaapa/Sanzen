using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-42, D-05, D-22: alla morte tutto ciò che il personaggio ha addosso passa al suo corpo, nel punto della morte; livello, esperienza
/// e tutto il resto della partita non cambiano. Fuori dal dungeon il corpo sparisce dopo i giorni del parametro; nel dungeon resta.
/// </summary>
public sealed class CorpsesTests
{
    private static readonly Guid CorpseId = Guid.Parse("e5f6a7b8-c9d0-4123-8ef0-123456789012");
    private static readonly Guid Bruno = Guid.Parse("8b8b8b8b-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly CharacterLocation Fallen = new("regione", 40.5f, 2f, -7.25f);
    private static readonly ItemStack Sword = new(Guid.Parse("c3d4e5f6-a7b8-4901-8cde-f01234567890"), new ItemId("iron_sword"), 1);
    private static readonly ItemStack Armor = new(Guid.Parse("d4e5f6a7-b8c9-4012-9def-012345678901"), new ItemId("leather_armor"), 1);

    [Fact]
    public void Die_MovesEverythingWornAndCarriedToTheCorpse_AndNothingElseChanges()
    {
        var before = Party();
        var aiko = before.Characters[0];

        var after = Corpses.Die(before, SampleCampaigns.CharacterId, Fallen, 3, CorpseId);

        var corpse = Assert.Single(Corpses.Of(after));
        Assert.Equal((CorpseId, SampleCampaigns.CharacterId, Fallen, 3), (corpse.CorpseId, corpse.CharacterId, corpse.Location, corpse.GameDay));
        Assert.Equal([aiko.Inventory[0]!, aiko.Inventory[2]!, Sword, Armor], corpse.Items);
        var dead = after.Characters[0];
        Assert.Equal(aiko.Inventory.Count, dead.Inventory.Count);
        Assert.All(dead.Inventory, Assert.Null);
        Assert.Equal(CampaignEquipment.Empty, dead.Equipment);
        Assert.Equal(aiko with { Inventory = dead.Inventory, Equipment = dead.Equipment }, dead);

        // Il resto della partita com'era: chi non è morto, i membri, il tempo, il nome; e così sarà il baule condiviso (SNZ-25).
        Assert.Same(before.Characters[1], after.Characters[1]);
        Assert.Equal(before with { Characters = after.Characters, Corpses = after.Corpses }, after);
    }

    [Fact]
    public void DyingTwice_LeavesTwoCorpses_TheSecondEmpty_AndAStrangerChangesNothing()
    {
        var once = Corpses.Die(Party(), SampleCampaigns.CharacterId, Fallen, 3, CorpseId);
        var twice = Corpses.Die(once, SampleCampaigns.CharacterId, Fallen with { X = 1f }, 4, Guid.NewGuid());

        Assert.Equal(2, Corpses.Of(twice).Count);
        Assert.Empty(Corpses.Of(twice)[1].Items);
        Assert.Same(twice, Corpses.Die(twice, Guid.NewGuid(), Fallen, 4, Guid.NewGuid()));
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(9, true)]
    public void Expire_RemovesTheCorpsesOfTheRegion_AfterTheDays_AndKeepsThoseOfTheDungeon(int today, bool isGone)
    {
        var region = Corpses.Die(Party(), SampleCampaigns.CharacterId, Fallen, 3, CorpseId);
        var both = Corpses.Die(region, Bruno, new CharacterLocation("dungeon", 1f, 0f, 1f), 3, Guid.NewGuid());

        var (after, gone) = Corpses.Expire(both, today, 2, place => place == "dungeon");

        Assert.Equal(isGone ? [CorpseId] : [], gone.Select(corpse => corpse.CorpseId));
        Assert.Equal(isGone ? 1 : 2, Corpses.Of(after).Count);
        Assert.Contains(Corpses.Of(after), corpse => corpse.CharacterId == Bruno);
    }

    [Fact]
    public void Loot_LeavesWhatIsLeft_AndAnEmptiedCorpseIsGone_AndAnUnknownCorpseChangesNothing()
    {
        var both = Corpses.Die(Corpses.Die(Party(), SampleCampaigns.CharacterId, Fallen, 3, CorpseId), Bruno, Fallen, 3, Guid.NewGuid());
        var other = Corpses.Of(both)[1];

        var looted = Corpses.Loot(both, CorpseId, [Armor]);
        var emptied = Corpses.Loot(looted, CorpseId, []);

        Assert.Equal([Armor], Corpses.Of(looted)[0].Items);
        Assert.Equal((CorpseId, Fallen, 3), (Corpses.Of(looted)[0].CorpseId, Corpses.Of(looted)[0].Location, Corpses.Of(looted)[0].GameDay));
        Assert.Same(other, Corpses.Of(looted)[1]);
        Assert.Equal([other], Corpses.Of(emptied));
        Assert.Equal(both with { Corpses = looted.Corpses }, looted);
        Assert.Same(emptied, Corpses.Loot(emptied, CorpseId, [Armor]));
    }

    [Fact]
    public void TheCorpses_AreSavedAndReadBack_AndAnUnknownItemOnACorpseIsUnreadable()
    {
        var content = SaveTestContent.Load();
        var dead = Corpses.Die(Party(), SampleCampaigns.CharacterId, Fallen, 3, CorpseId);

        var read = CampaignCodec.Read(CampaignCodec.Write(dead), content);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var (written, back) = (Corpses.Of(dead).Single(), Corpses.Of(read.Value).Single());
        Assert.Equal((written.CorpseId, written.CharacterId, written.Location, written.GameDay), (back.CorpseId, back.CharacterId, back.Location, back.GameDay));
        Assert.Equal(written.Items, back.Items);

        var broken = dead with { Corpses = [Corpses.Of(dead)[0] with { Items = [Sword with { ItemId = new ItemId("moon_blade") }] }] };
        var error = Assert.Single(CampaignCodec.Read(CampaignCodec.Write(broken), content).Errors);
        Assert.Contains("corpses[0].items[0].itemId", error.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void ACampaignOfVersion6_HasNoCorpses()
    {
        var root = new System.Text.Json.Nodes.JsonObject { ["schemaVersion"] = 6 };

        new CampaignV6ToV7().Apply(root);

        Assert.Equal("[]", root["corpses"]!.ToJsonString());
    }

    // Aiko, con la spada e l'erba nell'inventario e l'arma e l'armatura indosso, e Bruno, a mani vuote.
    private static Campaign Party()
    {
        var empty = new Campaign(CampaignSchema.CurrentVersion, Guid.Parse("13131313-2222-4333-8444-555555555555"), "Prova SNZ-42", 4,
            SampleCampaigns.Morning, "0.1.0", CampaignTime.Start, [], []);
        var one = SampleCampaigns.WithCharacter(empty);
        var aiko = one.Characters[0] with { Equipment = new CampaignEquipment(Sword, Armor) };
        var bruno = aiko with { CharacterId = Bruno, Name = "Bruno", Inventory = [null, null], Equipment = CampaignEquipment.Empty, Level = 2, Experience = 120 };
        return one with { Characters = [aiko, bruno] };
    }
}
