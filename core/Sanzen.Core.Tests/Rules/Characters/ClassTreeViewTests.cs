using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Stats;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-351 (ND-09, RF-139, D-91): ciò che la schermata dell'albero chiede alle regole. Lo stato di ogni nodo (sbloccato, disponibile, bloccato
// col motivo), le classi sbloccate del personaggio (le base e le sottoclassi sbloccate in un albero) e i gradini dell'albero, dai prerequisiti.
// Nessun ID nel codice: le classi e i nodi di prova sono questi.
public class ClassTreeViewTests
{
    private static readonly ClassNodeId Tough = new("x_tough");
    private static readonly ClassNodeId Strong = new("x_strong");
    private static readonly ClassNodeId Keen = new("x_keen");
    private static readonly ClassNodeId Rage = new("x_rage");
    private static readonly ClassNodeId Fury = new("x_fury");

    private static readonly ClassDef Fighter = new(new ClassId("x_fighter"))
    {
        Tree =
        [
            new ClassNodeDef(Tough, 1, new ModifierNodeEffectDef(StatId.MaxHealth, ModifierKind.Add, 10)),
            new ClassNodeDef(Keen, 2, new ModifierNodeEffectDef(StatId.Damage, ModifierKind.Add, 3)),
            new ClassNodeDef(Strong, 2, new ModifierNodeEffectDef(StatId.Damage, ModifierKind.Add, 3)) { Requires = [Tough] },
            new ClassNodeDef(Fury, 3, new SubclassNodeEffectDef(new ClassId("x_raider"))) { Requires = [Strong, Keen] },
        ],
    };

    private static readonly ClassDef Raider = new(new ClassId("x_raider"))
    {
        Parent = Fighter.Id,
        Tree = [new ClassNodeDef(Rage, 1, new ModifierNodeEffectDef(StatId.Damage, ModifierKind.Add, 5))],
    };

    private static readonly ClassDef Shooter = new(new ClassId("x_shooter"));

    private static readonly ClassDef[] All = [Fighter, Raider, Shooter];

    [Fact]
    public void AnUnlockedNode_IsUnlocked()
    {
        var book = ClassTrees.Unlock(ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 1), Fighter, Tough).Value;

        var status = ClassTrees.StatusOf(book, Fighter, Tough);

        Assert.Equal(ClassNodeState.Unlocked, status.State);
        Assert.Null(status.Reason);
    }

    [Fact]
    public void ANodeWithItsPrerequisitesAndThePoints_IsAvailable()
    {
        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 2);

        Assert.Equal(new ClassNodeStatus(ClassNodeState.Available, null), ClassTrees.StatusOf(book, Fighter, Keen));
    }

    [Fact]
    public void ANodeWithoutItsPrerequisite_IsLocked_NamingTheNodeNeededFirst()
    {
        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 9);

        var status = ClassTrees.StatusOf(book, Fighter, Strong);

        Assert.Equal(ClassNodeState.Locked, status.State);
        Assert.Equal((ClassTreeErrorCodes.Requires, Tough.Value), (status.Reason?.Code, status.Reason?.Detail));
    }

    [Fact]
    public void ANodeWithoutEnoughPoints_IsLocked_ForThePoints()
    {
        var status = ClassTrees.StatusOf(ClassBook.Empty, Fighter, Keen);

        Assert.Equal(ClassNodeState.Locked, status.State);
        Assert.Equal(ClassTreeErrorCodes.NotEnoughPoints, status.Reason?.Code);
    }

    [Fact]
    public void TheUnlockedClasses_AreTheBaseOnes_UntilTheSubclassNodeIsUnlocked()
    {
        Assert.Equal([Fighter.Id, Shooter.Id], ClassTrees.UnlockedClasses(ClassBook.Empty, All).Select(each => each.Id));

        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 8);
        foreach (var node in new[] { Tough, Keen, Strong, Fury })
        {
            book = ClassTrees.Unlock(book, Fighter, node).Value;
        }

        Assert.Equal([Fighter.Id, Raider.Id, Shooter.Id], ClassTrees.UnlockedClasses(book, All).Select(each => each.Id));
    }

    [Fact]
    public void TheTiers_FollowThePrerequisites_InTheOrderOfTheFile()
    {
        var tiers = ClassTrees.Tiers(Fighter);

        Assert.Equal(
            [[Tough, Keen], [Strong], [Fury]],
            tiers.Select(tier => tier.Select(node => node.Id).ToArray()).ToArray());
    }

    [Fact]
    public void ATreeWithoutPrerequisites_HasOneTier_AndAnEmptyTreeNone()
    {
        Assert.Single(ClassTrees.Tiers(Raider));
        Assert.Empty(ClassTrees.Tiers(Shooter));
    }
}
