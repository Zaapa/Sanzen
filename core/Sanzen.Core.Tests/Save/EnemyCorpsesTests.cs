using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-214: un nemico ucciso non sparge il bottino a terra. Resta il suo corpo, con dentro il bottino tirato alla morte; senza bottino non
/// resta niente da salvare. Il corpo si salva con la specie e lo stadio; nella regione sparisce dopo i giorni di <c>enemies.corpseDays</c>,
/// nel dungeon resta fino al reset. Svuotato, sparisce come quello di un personaggio.
/// </summary>
public sealed class EnemyCorpsesTests
{
    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);
    private static readonly Guid CorpseId = Guid.Parse("21421421-2222-4333-8444-555555555555");
    private static readonly Guid Goblin = Guid.Parse("a1a1a1a1-2222-4333-8444-555555555555");
    private static readonly CorpseEnemy Kind = new(new SpeciesId("goblin"), new StageId("base"));
    private static readonly CharacterLocation Fallen = new("regione", 4.5f, 0f, -2.25f);
    private static readonly ItemStack Coins = new(Guid.Parse("c0c0c0c0-2222-4333-8444-555555555555"), new ItemId("coin"), 3);

    [Fact]
    public void Fall_LeavesTheEnemyCorpseWithItsLoot_AndNoLootLeavesNothing()
    {
        var before = Empty();

        var after = Corpses.Fall(before, Goblin, Kind, Fallen, 3, CorpseId, [Coins]);

        var corpse = Assert.Single(Corpses.Of(after));
        Assert.Equal((CorpseId, Goblin, Fallen, 3, Kind), (corpse.CorpseId, corpse.CharacterId, corpse.Location, corpse.GameDay, corpse.Enemy));
        Assert.Equal([Coins], corpse.Items);
        Assert.Equal(before with { Corpses = after.Corpses }, after);
        Assert.Same(before, Corpses.Fall(before, Goblin, Kind, Fallen, 3, CorpseId, []));
    }

    [Fact]
    public void ThePlayersCorpse_IsNotAnEnemy()
    {
        var dead = Corpses.Die(SampleCampaigns.WithCharacter(Empty()), SampleCampaigns.CharacterId, Fallen, 3, CorpseId);

        Assert.Null(Assert.Single(Corpses.Of(dead)).Enemy);
    }

    [Theory]
    [InlineData(4, false, false)]
    [InlineData(5, false, true)]
    [InlineData(6, true, true)]
    public void Expire_AnEnemyCorpseOfTheRegion_GoesAfterItsOwnDays_AndOneInTheDungeonStays(int today, bool isPlayerGone, bool isEnemyGone)
    {
        var player = Corpses.Die(SampleCampaigns.WithCharacter(Empty()), SampleCampaigns.CharacterId, Fallen, 3, Guid.NewGuid());
        var enemy = Corpses.Fall(player, Goblin, Kind, Fallen, 3, CorpseId, [Coins]);
        var both = Corpses.Fall(enemy, Guid.NewGuid(), Kind, new CharacterLocation("dungeon", 1f, 0f, 1f), 3, Guid.NewGuid(), [Coins]);

        var (after, gone) = Corpses.Expire(both, today, 3, 2, place => place == "dungeon");

        Assert.Equal(isPlayerGone, gone.Any(corpse => corpse.Enemy is null));
        Assert.Equal(isEnemyGone, gone.Any(corpse => corpse.CorpseId == CorpseId));
        Assert.Contains(Corpses.Of(after), corpse => corpse.Location.LocationId == "dungeon");
    }

    [Fact]
    public void Loot_EmptiesAnEnemyCorpse_LikeAnyOther()
    {
        var fallen = Corpses.Fall(Empty(), Goblin, Kind, Fallen, 3, CorpseId, [Coins, Coins with { ItemInstanceId = Guid.NewGuid() }]);

        var looted = Corpses.Loot(fallen, CorpseId, [Coins]);

        Assert.Equal(Kind, Assert.Single(Corpses.Of(looted)).Enemy);
        Assert.Empty(Corpses.Of(Corpses.Loot(looted, CorpseId, [])));
    }

    [Fact]
    public void AnEnemyCorpse_IsSavedAndReadBack_AndAnUnknownSpeciesOrStageIsUnreadable()
    {
        var fallen = Corpses.Fall(Empty(), Goblin, Kind, Fallen, 3, CorpseId, [Coins]);

        var read = CampaignCodec.Read(CampaignCodec.Write(fallen), Real.Value);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(Corpses.Of(fallen).Single() with { Items = [] }, Corpses.Of(read.Value).Single() with { Items = [] });
        Assert.Equal([Coins], Corpses.Of(read.Value).Single().Items);

        var species = fallen with { Corpses = [Corpses.Of(fallen)[0] with { Enemy = Kind with { Species = new SpeciesId("moon_wolf") } }] };
        Assert.Contains("corpses[0].enemy.species", Assert.Single(CampaignCodec.Read(CampaignCodec.Write(species), Real.Value).Errors).Detail, StringComparison.Ordinal);
        var stage = fallen with { Corpses = [Corpses.Of(fallen)[0] with { Enemy = Kind with { Stage = new StageId("elder") } }] };
        Assert.Contains("corpses[0].enemy.stage", Assert.Single(CampaignCodec.Read(CampaignCodec.Write(stage), Real.Value).Errors).Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void ACampaignOfVersion11_HasOnlyCorpsesOfCharacters()
    {
        var root = new System.Text.Json.Nodes.JsonObject { ["schemaVersion"] = 11, ["corpses"] = new System.Text.Json.Nodes.JsonArray() };

        new CampaignV11ToV12().Apply(root);

        Assert.True(CampaignSchema.CurrentVersion >= 12);
        Assert.Equal("[]", root["corpses"]!.ToJsonString());
    }

    // SNZ-214: le pile del bottino nel corpo, ognuna con la sua identità e mai oltre la pila più grande dell'oggetto.
    [Fact]
    public void Piles_SplitTheLootByTheLargestStack_WithANewInstanceEach()
    {
        var next = 0;
        Guid NewId() => new($"00000000-0000-4000-8000-{++next:D12}");
        var largest = new Dictionary<ItemId, int> { [new ItemId("coin")] = 999, [new ItemId("iron_sword")] = 1, [new ItemId("ore")] = 4 };

        var piles = LootTable.Piles([(new ItemId("coin"), 3), (new ItemId("iron_sword"), 2), (new ItemId("ore"), 9)], item => largest[item], NewId);

        Assert.Equal(
            [("coin", 3), ("iron_sword", 1), ("iron_sword", 1), ("ore", 4), ("ore", 4), ("ore", 1)],
            piles.Select(pile => (pile.ItemId.Value, pile.Quantity)));
        Assert.Equal(piles.Count, piles.Select(pile => pile.ItemInstanceId).Distinct().Count());
    }

    private static Campaign Empty() => new(CampaignSchema.CurrentVersion, Guid.Parse("21421421-3333-4333-8444-555555555555"), "Prova SNZ-214", 4,
        SampleCampaigns.Morning, "0.1.0", CampaignTime.Start, [], []);
}
