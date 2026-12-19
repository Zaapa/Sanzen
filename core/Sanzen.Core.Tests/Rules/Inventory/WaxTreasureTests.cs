using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Inventory;

// SNZ-392: il bottino unico del Re dei Lumi, coi dati veri. Ucciso, lascia sempre uno e uno solo dei tre pezzi di cera (spada, arco,
// corazza), scelto a caso, più il bottino di prima; i tre pezzi stanno nettamente sopra quelli comuni e hanno un tratto proprio, che
// indossati vale nelle statistiche del personaggio.
public class WaxTreasureTests
{
    private static readonly ItemId[] WaxPieces = [new("wax_sword"), new("wax_bow"), new("wax_armor")];

    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    private static StageDef King => Real.Value.Species.Get(new SpeciesId("goblin_king")).Stages[0];

    [Fact]
    public void RealData_TheKingOfLightsAlwaysLeavesOneWaxPieceBesidesHisOldLoot()
    {
        var random = new Random(392);
        var seen = new HashSet<ItemId>();
        for (var kill = 0; kill < 600; kill++)
        {
            var dropped = LootTable.Roll(King, random.NextDouble);

            var unique = Assert.Single(dropped, drop => WaxPieces.Contains(drop.Item));
            Assert.Equal(1, unique.Quantity);
            seen.Add(unique.Item);
            foreach (var entry in King.Loot.Where(entry => entry.Chance >= 1.0))
            {
                Assert.Contains(dropped, drop => drop.Item == entry.ItemId);
            }
        }

        Assert.Equal(WaxPieces.ToHashSet(), seen);
    }

    [Fact]
    public void LootPick_ChoosesOneEntryByItsWeight()
    {
        var stage = King with
        {
            Loot = [],
            LootPick = [new(new ItemId("coin"), 2, 1), new(new ItemId("wax_bow"), 1, 3)],
        };

        // Peso totale 4: sotto 0,25 la prima voce, da lì la seconda.
        Assert.Equal([(new ItemId("coin"), 2)], LootTable.Roll(stage, () => 0.2));
        Assert.Equal([(new ItemId("wax_bow"), 1)], LootTable.Roll(stage, () => 0.25));
        Assert.Equal([(new ItemId("wax_bow"), 1)], LootTable.Roll(stage, () => 0.999));
    }

    [Fact]
    public void RealData_TheWaxPiecesStandWellAboveTheCommonOnesAndHaveATraitOfTheirOwn()
    {
        var items = Real.Value.Items.All.ToList();
        foreach (var id in WaxPieces)
        {
            var piece = Real.Value.Items.Get(id);
            var common = items.Where(item => item.Kind == piece.Kind && item.Slot == piece.Slot && item.ClassTags.SequenceEqual(piece.ClassTags) && !WaxPieces.Contains(item.Id)).ToList();
            Assert.NotEmpty(common);
            Assert.NotEmpty(piece.Modifiers);
            Assert.False(string.IsNullOrEmpty(piece.Model), $"{id}: senza modello");
            if (piece.Kind == ItemKind.Weapon)
            {
                Assert.True(piece.Damage >= common.Max(item => item.Damage) * 1.5, $"{id}: danno {piece.Damage}");
                Assert.False(string.IsNullOrEmpty(piece.Held), $"{id}: non si vede in mano");
            }
            else
            {
                Assert.True(piece.DamageReduction >= common.Max(item => item.DamageReduction) * 1.5, $"{id}: riduzione {piece.DamageReduction}");
                Assert.Contains(piece.Wear, worn => worn.Socket == "socket_busto");
            }
        }
    }

    [Fact]
    public void RealData_TheTraitOfAWornPieceCountsInTheCharacterStats()
    {
        var content = Real.Value;
        var rules = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid);
        var armor = content.Items.Get(new ItemId("wax_armor"));
        var equipment = new CharacterEquipment(null, new ItemPile(Guid.NewGuid(), armor.Id, 1));
        var warrior = content.Classes.All.First(each => each.Tags.Contains("melee"));
        var bare = PlayerCombatants.Create(Guid.NewGuid(), warrior, 1, EquipmentBonus.None, content.Parameters);

        var bonus = rules.BonusOf(equipment);
        var dressed = PlayerCombatants.Create(Guid.NewGuid(), warrior, 1, bonus, content.Parameters);

        var expected = new WornModifiers();
        foreach (var modifier in armor.Modifiers)
        {
            expected = expected.Plus(modifier.Stat, modifier.Kind, modifier.Value);
        }

        Assert.Equal(expected, bonus.Modifiers);
        Assert.NotEqual(default, bonus.Modifiers);
        Assert.Equal(bare.Stats.Value(StatId.MaxHealth) + expected.MaxHealthAdd, dressed.Stats.Value(StatId.MaxHealth), 3);
        Assert.Equal(bare.Stats.Value(StatId.DamageReduction) + armor.DamageReduction + expected.DamageReductionAdd, dressed.Stats.Value(StatId.DamageReduction), 3);
        Assert.Equal(bare.Stats.Value(StatId.Damage) + expected.DamageAdd, dressed.Stats.Value(StatId.Damage), 3);
    }
}
