using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Il tasto rapido della pozione (T-018, RF-22): beve la prima pozione dell'inventario, cioè la prima pila di
/// un oggetto <c>potion</c> con <c>heal</c> maggiore di 0 o con degli <c>effects</c> (SNZ-28), e ne consuma una. Cura con
/// l'effetto <c>heal</c> (il suo gestore registrato), della quantità scritta nell'oggetto: un numero in un posto solo (E-3);
/// poi fa gli altri effetti della pozione, coi gestori delle abilità. Senza pozioni, da morti o da KO non succede niente e
/// non si consuma niente; a vita piena nemmeno, se la pozione cura soltanto. Cura ed effetti sono quelli del grado della pila (SNZ-282,
/// <see cref="ItemGradeParameters.PotionEffects"/>).
/// <para>
/// SNZ-383: coi tempi del combattimento (<paramref name="timing"/>) la pozione si beve in <see cref="CombatParameters.DrinkSeconds"/>
/// (<see cref="CombatStatuses.IsDrinking"/>: più piano, senza attaccare, con la fialetta alla bocca) e la cura arriva poi un po' per volta
/// (<see cref="PotionMending"/>), in tutto quella della pozione. La pozione si toglie subito, e un colpo non interrompe né il bere né la cura: la
/// pozione non va persa. Mentre si beve non si beve un'altra. Gli altri effetti arrivano subito. Senza tempi la cura arriva tutta insieme.
/// </para>
/// </summary>
public sealed class Potions(Registry<ItemId, ItemDef> items, ItemRules rules, AbilityService abilities, CombatParameters? timing = null)
{
    private readonly Registry<ItemId, ItemDef> _items = items ?? throw new ArgumentNullException(nameof(items));
    private readonly ItemRules _rules = rules ?? throw new ArgumentNullException(nameof(rules));
    private readonly AbilityService _abilities = abilities ?? throw new ArgumentNullException(nameof(abilities));

    /// <summary>Quante pozioni da bere ci sono in <paramref name="container"/>.</summary>
    public int Count(IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);
        var count = 0;
        for (var slot = 0; slot < container.Slots.Count; slot++)
        {
            count += container.Slots[slot] is { } pile && IsDrinkable(pile) ? pile.Quantity : 0;
        }

        return count;
    }

    /// <summary>Il posto della pozione che si beve per prima; −1 se non ce n'è. Senza allocare: l'HUD lo chiede a ogni fotogramma.</summary>
    public int FirstSlot(IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(container);
        for (var slot = 0; slot < container.Slots.Count; slot++)
        {
            if (IsDrinkable(container.Slots[slot]))
            {
                return slot;
            }
        }

        return -1;
    }

    /// <summary>
    /// Se <paramref name="drinker"/> può bere adesso: ha una pozione, è vivo, non è KO (SNZ-203) e non ha la vita piena, a meno
    /// che la prima pozione faccia anche altro (SNZ-28).
    /// </summary>
    public bool CanDrink(Combatant drinker, IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(drinker);
        var slot = FirstSlot(container);
        return slot >= 0 && !drinker.Health.IsDead && !drinker.Health.IsDown && !drinker.Statuses.IsDrinking
            && (drinker.Health.Current < drinker.Health.Max || _items.Get(container.Slots[slot]!.ItemId).Effects.Count > 0);
    }

    /// <summary><paramref name="drinker"/> beve una pozione da <paramref name="container"/>; l'esito dice quale.</summary>
    public Result<ItemId> Drink(Combatant drinker, IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(drinker);
        ArgumentNullException.ThrowIfNull(container);
        return DrinkFrom(drinker, container, FirstSlot(container));
    }

    /// <summary>Se <paramref name="item"/> è una pozione da bere: un oggetto <c>potion</c> con <c>heal</c> maggiore di 0 o con degli <c>effects</c>.</summary>
    public bool IsDrinkable(ItemId item) => _items.TryGet(item, out var definition) && IsDrinkable(definition);

    /// <summary>Quante <paramref name="item"/> da bere ci sono in <paramref name="container"/> (SNZ-220: il numero di una scorciatoia).</summary>
    public int Count(IItemContainer container, ItemId item)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (!IsDrinkable(item))
        {
            return 0;
        }

        var count = 0;
        for (var slot = 0; slot < container.Slots.Count; slot++)
        {
            count += container.Slots[slot] is { } pile && pile.ItemId == item ? pile.Quantity : 0;
        }

        return count;
    }

    /// <summary>
    /// Il posto di <paramref name="container"/> con la <paramref name="item"/> da bere più forte (SNZ-282, D-2: quella del grado più alto, e fra
    /// due dello stesso grado la prima); −1 se non ce n'è. Senza allocare: l'HUD lo chiede a ogni fotogramma.
    /// </summary>
    public int FirstSlot(IItemContainer container, ItemId item)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (!IsDrinkable(item))
        {
            return -1;
        }

        var best = -1;
        for (var slot = 0; slot < container.Slots.Count; slot++)
        {
            if (container.Slots[slot] is { } pile && pile.ItemId == item && (best < 0 || pile.Grade > container.Slots[best]!.Grade))
            {
                best = slot;
            }
        }

        return best;
    }

    /// <summary>Se <paramref name="drinker"/> può bere adesso proprio <paramref name="item"/>: le stesse regole di <see cref="CanDrink(Combatant, IItemContainer)"/>.</summary>
    public bool CanDrink(Combatant drinker, IItemContainer container, ItemId item)
    {
        ArgumentNullException.ThrowIfNull(drinker);
        return Count(container, item) > 0 && !drinker.Health.IsDead && !drinker.Health.IsDown && !drinker.Statuses.IsDrinking
            && (drinker.Health.Current < drinker.Health.Max || _items.Get(item).Effects.Count > 0);
    }

    /// <summary><paramref name="drinker"/> beve una <paramref name="item"/> da <paramref name="container"/> (SNZ-220: la scorciatoia del rombo), con le stesse regole.</summary>
    public Result<ItemId> Drink(Combatant drinker, IItemContainer container, ItemId item)
    {
        ArgumentNullException.ThrowIfNull(drinker);
        ArgumentNullException.ThrowIfNull(container);
        return DrinkFrom(drinker, container, FirstSlot(container, item));
    }

    private Result<ItemId> DrinkFrom(Combatant drinker, IItemContainer container, int slot)
    {
        if (slot < 0)
        {
            return Result<ItemId>.Failure([new Error(CombatErrorCodes.NoPotion, "nessuna pozione nell'inventario")]);
        }

        if (drinker.Health.IsDead)
        {
            return Result<ItemId>.Failure([new Error(CombatErrorCodes.CasterDead, "da morti non si beve")]);
        }

        if (drinker.Health.IsDown)
        {
            return Result<ItemId>.Failure([new Error(CombatErrorCodes.CasterDown, "da KO non si beve")]);
        }

        if (drinker.Statuses.IsDrinking)
        {
            return Result<ItemId>.Failure([new Error(CombatErrorCodes.Drinking, "si sta già bevendo")]);
        }

        var pile = container.Slots[slot]!;
        var potion = _items.Get(pile.ItemId);
        if (drinker.Health.Current >= drinker.Health.Max && potion.Effects.Count == 0)
        {
            return Result<ItemId>.Failure([new Error(CombatErrorCodes.HealthFull, "a vita piena la pozione non si beve")]);
        }

        foreach (var effect in _rules.Grades.PotionEffects(potion, pile.Grade))
        {
            if (timing is not null && effect is HealEffectDef heal)
            {
                drinker.Mending.Begin(heal.Amount, timing.DrinkSeconds, timing.PotionHealSeconds, timing.PotionHealTickSeconds, _abilities.Publish);
            }
            else
            {
                _abilities.ApplyEffect(drinker, drinker, effect);
            }
        }

        if (timing is not null)
        {
            drinker.Statuses.Drink(timing.DrinkSeconds);
        }

        var removed = _rules.Remove(container, slot, 1);
        if (!removed.IsSuccess)
        {
            throw new InvalidOperationException($"La pozione del posto {slot} non si toglie: {removed.Errors[0]}");
        }

        return Result<ItemId>.Success(potion.Id);
    }

    private static bool IsDrinkable(ItemDef item) => item.Kind == ItemKind.Potion && (item.Heal > 0 || item.Effects.Count > 0);

    private bool IsDrinkable(ItemPile? pile) =>
        pile is not null && _items.TryGet(pile.ItemId, out var item) && IsDrinkable(item);
}
