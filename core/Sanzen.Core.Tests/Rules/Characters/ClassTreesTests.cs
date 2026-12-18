using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Rules.Combat;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-345 (D-90, RF-139): l'albero della classe. Sbloccare un nodo coi punti e i prerequisiti toglie il costo dai punti di quella classe e
// lo segna; altrimenti è un no col motivo e niente cambia. I punti di una classe si spendono solo nel suo albero; un potenziamento vale
// solo nelle run con quella classe; punti e nodi restano alla morte e al reset.
public class ClassTreesTests
{
    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");

    private static readonly ClassNodeId Tough = new("x_tough");
    private static readonly ClassNodeId Strong = new("x_strong");
    private static readonly ClassNodeId Keen = new("x_keen");

    // Un albero di prova: un nodo da 1 senza prerequisiti, uno da 2 che lo richiede; l'altra classe ha il suo, con un nodo da 1.
    private static readonly ClassDef Fighter = new(new ClassId("x_fighter"))
    {
        Tree =
        [
            new ClassNodeDef(Tough, 1, new ModifierNodeEffectDef(StatId.MaxHealth, ModifierKind.Add, 10)),
            new ClassNodeDef(Strong, 2, new ModifierNodeEffectDef(StatId.Damage, ModifierKind.Add, 3)) { Requires = [Tough] },
        ],
    };

    private static readonly ClassDef Hunter = new(new ClassId("x_hunter"))
    {
        Tree = [new ClassNodeDef(Keen, 1, new ModifierNodeEffectDef(StatId.Damage, ModifierKind.Add, 5))],
    };

    [Fact]
    public void WithPointsAndPrerequisites_UnlockingTakesTheCostAndMarksTheNode()
    {
        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 4);

        var first = ClassTrees.Unlock(book, Fighter, Tough);
        var second = ClassTrees.Unlock(first.Value, Fighter, Strong);

        Assert.True(second.IsSuccess, string.Join("; ", second.Errors));
        Assert.Equal(1, second.Value.Of(Fighter.Id).Points);
        Assert.Equal([Tough, Strong], second.Value.Of(Fighter.Id).Unlocked);
    }

    [Fact]
    public void WithoutEnoughPoints_ItIsRefused_AndNothingChanges()
    {
        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 1);
        book = ClassTrees.Unlock(book, Fighter, Tough).Value;

        var refused = ClassTrees.Unlock(book, Fighter, Strong);

        var error = Assert.Single(refused.Errors);
        Assert.Equal((ClassTreeErrorCodes.NotEnoughPoints, Strong.Value), (error.Code, error.Detail));
        Assert.Equal(0, book.Of(Fighter.Id).Points);
        Assert.False(book.Of(Fighter.Id).Has(Strong));
    }

    [Fact]
    public void WithoutThePrerequisite_ItIsRefused_NamingTheNodeNeededFirst()
    {
        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 5);

        var refused = ClassTrees.Unlock(book, Fighter, Strong);

        var error = Assert.Single(refused.Errors);
        Assert.Equal((ClassTreeErrorCodes.Requires, Tough.Value), (error.Code, error.Detail));
        Assert.Equal(5, book.Of(Fighter.Id).Points);
        Assert.Empty(book.Of(Fighter.Id).Unlocked);
    }

    [Fact]
    public void ANodeAlreadyUnlockedOrNotInTheTree_IsRefused()
    {
        var book = ClassTrees.Unlock(ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 5), Fighter, Tough).Value;

        Assert.Equal(ClassTreeErrorCodes.AlreadyUnlocked, Assert.Single(ClassTrees.Unlock(book, Fighter, Tough).Errors).Code);
        Assert.Equal(ClassTreeErrorCodes.UnknownNode, Assert.Single(ClassTrees.Unlock(book, Fighter, Keen).Errors).Code);
    }

    [Fact]
    public void ThePointsOfAClass_AreSpentOnlyInItsTree()
    {
        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 3);

        var refused = ClassTrees.Unlock(book, Hunter, Keen);
        var unlocked = ClassTrees.Unlock(book, Fighter, Tough).Value;

        Assert.Equal(ClassTreeErrorCodes.NotEnoughPoints, Assert.Single(refused.Errors).Code);
        Assert.Equal(2, unlocked.Of(Fighter.Id).Points);
        Assert.Equal(0, unlocked.Of(Hunter.Id).Points);
        Assert.Empty(unlocked.Of(Hunter.Id).Unlocked);
    }

    [Fact]
    public void AnUpgrade_CountsOnlyInTheRunsWithItsClass()
    {
        var parameters = CombatTestContent.Content.Parameters;
        var book = ClassTrees.Unlock(ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 1), Fighter, Tough).Value;

        var asFighter = PlayerCombatants.Create(Aiko, Fighter, 1, EquipmentBonus.None, parameters, book);
        var asHunter = PlayerCombatants.Create(Aiko, Hunter, 1, EquipmentBonus.None, parameters, book);
        var without = PlayerCombatants.Create(Aiko, Fighter, 1, EquipmentBonus.None, parameters);

        Assert.Equal(without.Health.Max + 10, asFighter.Health.Max);
        Assert.Equal(without.Health.Max, asHunter.Health.Max);
        Assert.Contains(asFighter.Stats.Modifiers, modifier => modifier.Source == ModifierSources.ClassTree && modifier.Value == 10);
    }

    // SNZ-346, D5: i potenziamenti sbloccati nell'albero della classe madre valgono anche nelle run con la sottoclasse (e con la sua
    // sottoclasse); non il contrario, e non quelli di un'altra classe.
    [Fact]
    public void TheUpgradesOfTheParentClass_CountAlsoInTheRunsWithTheSubclass()
    {
        var parameters = CombatTestContent.Content.Parameters;
        var berserker = new ClassDef(new ClassId("x_berserker"))
        {
            Parent = Fighter.Id,
            Tree = [new ClassNodeDef(new ClassNodeId("x_fury"), 1, new ModifierNodeEffectDef(StatId.Damage, ModifierKind.Add, 2))],
        };
        var raging = new ClassDef(new ClassId("x_raging")) { Parent = berserker.Id };
        var classes = new Dictionary<ClassId, ClassDef> { [Fighter.Id] = Fighter, [Hunter.Id] = Hunter, [berserker.Id] = berserker, [raging.Id] = raging };
        var book = ClassTrees.Unlock(ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 1), Fighter, Tough).Value;
        book = ClassTrees.Unlock(ClassTrees.AddPoints(book, berserker.Id, 1), berserker, new ClassNodeId("x_fury")).Value;
        book = ClassTrees.Unlock(ClassTrees.AddPoints(book, Hunter.Id, 1), Hunter, Keen).Value;

        ClassTreeBonus Bonus(ClassDef run)
        {
            var sums = default(ClassTreeBonus);
            ClassTrees.AddModifiers(book, run, id => classes.GetValueOrDefault(id), ref sums);
            return sums;
        }

        Assert.Equal((10.0, 2.0), (Bonus(berserker).MaxHealthAdd, Bonus(berserker).DamageAdd));
        Assert.Equal((10.0, 2.0), (Bonus(raging).MaxHealthAdd, Bonus(raging).DamageAdd));
        Assert.Equal((10.0, 0.0), (Bonus(Fighter).MaxHealthAdd, Bonus(Fighter).DamageAdd));
        Assert.Equal((0.0, 5.0), (Bonus(Hunter).MaxHealthAdd, Bonus(Hunter).DamageAdd));

        var asBerserker = PlayerCombatants.Create(Aiko, berserker, 1, EquipmentBonus.None, parameters, book, id => classes.GetValueOrDefault(id));
        var plain = PlayerCombatants.Create(Aiko, berserker, 1, EquipmentBonus.None, parameters);
        Assert.Equal(plain.Health.Max + 10, asBerserker.Health.Max);
    }

    [Fact]
    public void ANodeUnlockedDuringTheRun_CountsAtTheNextStep()
    {
        var parameters = CombatTestContent.Content.Parameters;
        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 1);
        var fighter = PlayerCombatants.Create(Aiko, Fighter, 1, EquipmentBonus.None, parameters, book);
        var before = fighter.Health.Max;

        PlayerCombatants.Refresh(fighter, 1, EquipmentBonus.None, parameters.Progression, Fighter, ClassTrees.Unlock(book, Fighter, Tough).Value);

        Assert.Equal(before + 10, fighter.Health.Max);
    }

    [Fact]
    public void TheHostDecides_OnTheProgressOfTheCharacter()
    {
        var progression = new CharacterProgression();
        progression.Track(Aiko, CharacterProgress.Start);
        progression.AddClassPoints(Aiko, Fighter.Id, 1);

        var refused = progression.UnlockNode(Aiko, Fighter, Strong);
        var unlocked = progression.UnlockNode(Aiko, Fighter, Tough);

        Assert.False(refused.IsSuccess);
        Assert.True(unlocked.IsSuccess);
        Assert.Same(unlocked.Value, progression.ProgressOf(Aiko).Classes);
        Assert.Equal(0, progression.ProgressOf(Aiko).Book.Of(Fighter.Id).Points);
        Assert.Equal((1, 0), (progression.ProgressOf(Aiko).Level, progression.ProgressOf(Aiko).Experience));
    }

    [Fact]
    public void PointsAndNodes_StayAfterDeathAndTheReset()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        var content = ContentLoader.Load(data.Source);
        Assert.True(content.IsSuccess, string.Join("\n", content.Errors));
        var simulation = SimulationBuilder.CreateStandard(content.Value).Build();
        var progression = simulation.State.Progression;
        var book = ClassTrees.Unlock(ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 3), Fighter, Tough).Value;
        progression.Track(Aiko, new CharacterProgress(1, 0, 0, book));

        simulation.Events.Publish(new PlayerKilled(Aiko, Guid.NewGuid(), "dungeon_valley", Vector3.Zero));
        simulation.Events.Publish(new DayStarted(8));
        progression.Leave(Aiko);

        Assert.Same(book, progression.ProgressOf(Aiko).Classes);
        Assert.Equal(2, progression.ProgressOf(Aiko).Book.Of(Fighter.Id).Points);
    }

    [Fact]
    public void TheBook_ListsOnlyClassesWithPointsOrNodes_InIdOrder()
    {
        var book = ClassTrees.AddPoints(ClassTrees.AddPoints(ClassBook.Empty, Hunter.Id, 1), Fighter.Id, 2);
        book = ClassTrees.AddPoints(book, new ClassId("x_idle"), 0);

        Assert.Equal([Fighter.Id, Hunter.Id], book.Standings.Select(pair => pair.Key));
    }
}
