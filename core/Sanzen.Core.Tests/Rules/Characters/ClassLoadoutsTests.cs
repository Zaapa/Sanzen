using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Rules.Combat;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-351 (la persona, 19/12/2026): la configurazione della classe alla gilda. Le abilità sbloccate della classe si mettono nei posti della
// run; la scelta si salva per classe, nel libro del personaggio, e il combattente la usa. Senza scelta i posti sono le abilità della classe
// in ordine, come prima.
public class ClassLoadoutsTests
{
    private const int Slots = 4;

    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");

    private static readonly AbilityId Spin = new("x_spin");
    private static readonly AbilityId Leap = new("x_leap");
    private static readonly AbilityId Roar = new("x_roar");
    private static readonly AbilityId Snipe = new("x_snipe");

    private static readonly ClassNodeId RoarNode = new("x_roar_node");
    private static readonly ClassNodeId Tough = new("x_tough");

    // Due abilità della classe, una terza che si sblocca con un nodo; l'altra classe ha la sua.
    private static readonly ClassDef Fighter = new(new ClassId("x_fighter"))
    {
        Abilities = [Spin, Leap],
        Tree =
        [
            new ClassNodeDef(Tough, 1, new ModifierNodeEffectDef(StatId.MaxHealth, ModifierKind.Add, 10)),
            new ClassNodeDef(RoarNode, 2, new AbilityNodeEffectDef(Roar)),
        ],
    };

    private static readonly ClassDef Hunter = new(new ClassId("x_hunter")) { Abilities = [Snipe] };

    private static ClassBook WithRoar() =>
        ClassTrees.Unlock(ClassTrees.AddPoints(ClassBook.Empty, Fighter.Id, 2), Fighter, RoarNode).Value;

    [Fact]
    public void WithoutAChoice_TheSlotsAreTheClassAbilitiesInOrder_ThenEmpty()
    {
        Assert.Equal([Spin, Leap, null, null], ClassLoadouts.SlotsOf(ClassBook.Empty, Fighter, Slots));
    }

    [Fact]
    public void TheAvailableAbilities_AreThoseOfTheClass_AndThoseOfTheUnlockedNodes()
    {
        Assert.Equal([Spin, Leap], ClassLoadouts.Available(ClassBook.Empty, Fighter));
        Assert.Equal([Spin, Leap, Roar], ClassLoadouts.Available(WithRoar(), Fighter));
    }

    [Fact]
    public void AnUnlockedAbility_GoesInTheChosenSlot_ForThatClassOnly()
    {
        var assigned = ClassLoadouts.Assign(WithRoar(), Fighter, 2, Roar, Slots);

        Assert.True(assigned.IsSuccess, string.Join("; ", assigned.Errors));
        Assert.Equal([Spin, Leap, Roar, null], ClassLoadouts.SlotsOf(assigned.Value, Fighter, Slots));
        Assert.Equal([Snipe, null, null, null], ClassLoadouts.SlotsOf(assigned.Value, Hunter, Slots));
    }

    [Fact]
    public void AnAbilityAlreadyInAnotherSlot_SwapsWithTheOneThere()
    {
        var assigned = ClassLoadouts.Assign(ClassBook.Empty, Fighter, 1, Spin, Slots);

        Assert.Equal([Leap, Spin, null, null], ClassLoadouts.SlotsOf(assigned.Value, Fighter, Slots));
    }

    [Fact]
    public void ASlot_CanBeEmptied()
    {
        var emptied = ClassLoadouts.Assign(ClassBook.Empty, Fighter, 0, null, Slots);

        Assert.Equal([null, Leap, null, null], ClassLoadouts.SlotsOf(emptied.Value, Fighter, Slots));
    }

    [Fact]
    public void ALockedAbility_OrASlotThatIsNotThere_IsRefused_AndNothingChanges()
    {
        var locked = ClassLoadouts.Assign(ClassBook.Empty, Fighter, 2, Roar, Slots);
        var outside = ClassLoadouts.Assign(ClassBook.Empty, Fighter, Slots, Spin, Slots);

        Assert.Equal((ClassLoadoutErrorCodes.NotUnlocked, Roar.Value), (Assert.Single(locked.Errors).Code, locked.Errors[0].Detail));
        Assert.Equal(ClassLoadoutErrorCodes.UnknownSlot, Assert.Single(outside.Errors).Code);
    }

    [Fact]
    public void AChosenAbilityThatIsNoLongerAvailable_LeavesItsSlotEmpty()
    {
        var book = ClassBook.Empty.With(Fighter.Id, new ClassStanding(0, [], [Roar, Spin, Spin, Snipe]));

        Assert.Equal([null, Spin, null, null], ClassLoadouts.SlotsOf(book, Fighter, Slots));
    }

    [Fact]
    public void UnlockingAndGainingPoints_KeepTheChoice()
    {
        var chosen = ClassLoadouts.Assign(ClassBook.Empty, Fighter, 0, null, Slots).Value;

        var later = ClassTrees.Unlock(ClassTrees.AddPoints(chosen, Fighter.Id, 1), Fighter, Tough).Value;

        Assert.Equal([null, Leap, null, null], ClassLoadouts.SlotsOf(later, Fighter, Slots));
    }

    [Fact]
    public void AClassWithOnlyAChoice_StaysInTheBook_AndTheChoiceCountsForEquality()
    {
        var chosen = ClassLoadouts.Assign(ClassBook.Empty, Fighter, 1, Spin, Slots).Value;

        Assert.Single(chosen.Standings);
        Assert.NotEqual(ClassBook.Empty, chosen);
        Assert.Equal(chosen, ClassLoadouts.Assign(ClassBook.Empty, Fighter, 1, Spin, Slots).Value);
    }

    [Fact]
    public void TheCombatant_UsesTheChosenSlots_AndFollowsAChange()
    {
        var parameters = CombatTestContent.Content.Parameters;
        var chosen = ClassLoadouts.Assign(WithRoar(), Fighter, 0, Roar, Slots).Value;

        var fighter = PlayerCombatants.Create(Aiko, Fighter, 1, EquipmentBonus.None, parameters, chosen);
        Assert.Equal([Roar, Leap, null, null], Enumerable.Range(0, Slots).Select(fighter.Abilities.InSlot));

        var changed = ClassLoadouts.Assign(chosen, Fighter, 3, Spin, Slots).Value;
        PlayerCombatants.Refresh(fighter, 1, EquipmentBonus.None, parameters.Progression, Fighter, changed, abilitySlots: Slots);

        Assert.Equal([Roar, Leap, null, Spin], Enumerable.Range(0, Slots).Select(fighter.Abilities.InSlot));
        Assert.True(fighter.Abilities.IsSlotted(Spin));
    }

    [Fact]
    public void AnEmptiedSlot_IsNoLongerUsable()
    {
        var slots = new AbilitySlots();
        slots.SlotAt(2, Roar);

        slots.ClearSlot(2);

        Assert.Null(slots.InSlot(2));
        Assert.False(slots.IsSlotted(Roar));
    }
}
