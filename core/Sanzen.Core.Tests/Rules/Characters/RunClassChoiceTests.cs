using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Stats;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-350 (ND-08, ND-10, D-91, RF-140): la classe della run si sceglie all'altare, prima di entrare nel dungeon, fra le classi sbloccate del
// personaggio; quella della run di prima è proposta. Si sceglie solo fuori dal dungeon: durante la run la classe non cambia. Nessun ID nel codice.
public class RunClassChoiceTests
{
    private static readonly ClassNodeId Tough = new("x_tough");
    private static readonly ClassNodeId Fury = new("x_fury");

    private static readonly ClassDef Fighter = new(new ClassId("x_fighter"))
    {
        Tree =
        [
            new ClassNodeDef(Tough, 1, new ModifierNodeEffectDef(StatId.MaxHealth, ModifierKind.Add, 10)),
            new ClassNodeDef(Fury, 1, new SubclassNodeEffectDef(new ClassId("x_raider"))) { Requires = [Tough] },
        ],
    };

    private static readonly ClassDef Raider = new(new ClassId("x_raider")) { Parent = Fighter.Id };

    private static readonly ClassDef Shooter = new(new ClassId("x_shooter"));

    private static readonly ClassDef[] All = [Fighter, Raider, Shooter];

    private static ClassBook WithRaider()
    {
        var book = ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 2);
        book = ClassTrees.Unlock(book, Fighter, Tough).Value;
        return ClassTrees.Unlock(book, Fighter, Fury).Value;
    }

    [Fact]
    public void TheOptions_AreTheUnlockedClasses_InTheOrderOfTheFile()
    {
        Assert.Equal([Fighter.Id, Shooter.Id], RunClassChoice.Options(ClassBook.Empty, All).Select(each => each.Id));
        Assert.Equal([Fighter.Id, Raider.Id, Shooter.Id], RunClassChoice.Options(WithRaider(), All).Select(each => each.Id));
    }

    [Fact]
    public void TheClassOfTheRunBefore_IsProposed_IfItIsStillUnlocked()
    {
        Assert.Equal(Shooter.Id, RunClassChoice.Proposed(RunClassChoice.Options(ClassBook.Empty, All), Shooter.Id));
        Assert.Equal(Raider.Id, RunClassChoice.Proposed(RunClassChoice.Options(WithRaider(), All), Raider.Id));

        // Una classe che non è fra quelle sbloccate (o che i dati non hanno più): la prima.
        Assert.Equal(Fighter.Id, RunClassChoice.Proposed(RunClassChoice.Options(ClassBook.Empty, All), Raider.Id));
        Assert.Equal(Fighter.Id, RunClassChoice.Proposed(RunClassChoice.Options(ClassBook.Empty, All), new ClassId("x_gone")));
        Assert.Null(RunClassChoice.Proposed([], Fighter.Id));
    }

    [Fact]
    public void AnUnlockedClass_OutsideTheDungeon_CanBeChosen()
    {
        Assert.Null(RunClassChoice.WhyNot(ClassBook.Empty, All, Shooter.Id, inDungeon: false));
        Assert.Null(RunClassChoice.WhyNot(WithRaider(), All, Raider.Id, inDungeon: false));
    }

    [Fact]
    public void AClassThatIsNotThere_OrNotUnlocked_OrDuringTheRun_IsRefused_WithItsCode()
    {
        Assert.Equal(RunClassErrorCodes.UnknownClass, RunClassChoice.WhyNot(ClassBook.Empty, All, new ClassId("x_gone"), inDungeon: false));
        Assert.Equal(RunClassErrorCodes.Locked, RunClassChoice.WhyNot(ClassBook.Empty, All, Raider.Id, inDungeon: false));
        Assert.Equal(RunClassErrorCodes.InRun, RunClassChoice.WhyNot(ClassBook.Empty, All, Shooter.Id, inDungeon: true));
    }
}
