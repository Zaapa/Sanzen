using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// La configurazione della classe (SNZ-351, la persona il 19/12/2026): alla gilda, le abilità sbloccate di una classe si mettono nei posti
/// della run, quanti ne dice <c>combat.abilitySlots</c>. La scelta è per classe e sta nel libro del personaggio
/// (<see cref="ClassStanding.Slots"/>), quindi si salva con lui; senza scelta i posti sono le abilità della classe in ordine, come prima.
/// <para>Sbloccate sono le abilità della classe (<c>abilities</c> di <c>classi.json</c>) senza un nodo che le sblocca, e quelle dei nodi
/// sbloccati del suo albero (<see cref="AbilityNodeEffectDef"/>): dalla SNZ-348 (ND-05) un'abilità della classe col suo nodo aspetta il nodo
/// (<see cref="ClassTrees.IsAbilityUnlocked"/>), anche nei posti senza scelta.</para>
/// Nessuna regola guarda gli ID di classi o abilità (E-1).
/// </summary>
public static class ClassLoadouts
{
    /// <summary>
    /// Le abilità di <paramref name="characterClass"/> che il personaggio può mettere nei posti: prima quelle della classe, poi quelle dei nodi
    /// sbloccati, nell'ordine dell'albero.
    /// </summary>
    public static IReadOnlyList<AbilityId> Available(ClassBook book, ClassDef characterClass)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterClass);
        var available = new List<AbilityId>();
        foreach (var ability in characterClass.Abilities.Concat(characterClass.Tree.Select(node => node.Effect).OfType<AbilityNodeEffectDef>().Select(unlocks => unlocks.Ability)))
        {
            if (!available.Contains(ability) && IsAvailable(book, characterClass, ability))
            {
                available.Add(ability);
            }
        }

        return available;
    }

    /// <summary>Se <paramref name="ability"/> si può mettere in un posto di <paramref name="characterClass"/>. Non alloca niente.</summary>
    public static bool IsAvailable(ClassBook book, ClassDef characterClass, AbilityId ability)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterClass);
        for (var index = 0; index < characterClass.Abilities.Count; index++)
        {
            if (characterClass.Abilities[index] == ability)
            {
                return ClassTrees.IsAbilityUnlocked(book, characterClass, ability);
            }
        }

        var standing = book.Of(characterClass.Id);
        for (var index = 0; index < characterClass.Tree.Count; index++)
        {
            if (characterClass.Tree[index] is { Effect: AbilityNodeEffectDef unlocks } node && unlocks.Ability == ability && standing.Has(node.Id))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// L'abilità del posto <paramref name="slot"/> (da 0) di <paramref name="characterClass"/>, o <c>null</c> se è vuoto. Con una scelta, quella
    /// del posto, se è ancora sbloccata e non sta già in un posto prima (un salvataggio con dati vecchi); senza, l'abilità della classe di quel
    /// posto, se è sbloccata (SNZ-348). Si chiede a ogni passo: non alloca niente.
    /// </summary>
    public static AbilityId? InSlot(ClassBook book, ClassDef characterClass, int slot)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterClass);
        if (slot < 0)
        {
            return null;
        }

        if (book.Of(characterClass.Id).Slots is not { } chosen)
        {
            return slot < characterClass.Abilities.Count && ClassTrees.IsAbilityUnlocked(book, characterClass, characterClass.Abilities[slot]) ? characterClass.Abilities[slot] : null;
        }

        if (slot >= chosen.Count || chosen[slot] is not { } ability || !IsAvailable(book, characterClass, ability))
        {
            return null;
        }

        for (var before = 0; before < slot; before++)
        {
            if (chosen[before] == ability)
            {
                return null;
            }
        }

        return ability;
    }

    /// <summary>I <paramref name="slotCount"/> posti di <paramref name="characterClass"/>, ognuno con la sua abilità o <c>null</c> (<see cref="InSlot"/>).</summary>
    public static IReadOnlyList<AbilityId?> SlotsOf(ClassBook book, ClassDef characterClass, int slotCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slotCount);
        var slots = new AbilityId?[slotCount];
        for (var slot = 0; slot < slotCount; slot++)
        {
            slots[slot] = InSlot(book, characterClass, slot);
        }

        return slots;
    }

    /// <summary>
    /// <paramref name="book"/> con <paramref name="ability"/> nel posto <paramref name="slot"/> di <paramref name="characterClass"/>, o col posto
    /// svuotato se è <c>null</c>; se l'abilità era in un altro posto, lì va quella che c'era (si scambiano). Gli altri posti, i punti, i nodi e
    /// le altre classi non cambiano. Il no: <see cref="ClassLoadoutErrorCodes.UnknownSlot"/> per un posto che non c'è,
    /// <see cref="ClassLoadoutErrorCodes.NotUnlocked"/> (col suo ID) per un'abilità che il personaggio non ha sbloccato.
    /// </summary>
    public static Result<ClassBook> Assign(ClassBook book, ClassDef characterClass, int slot, AbilityId? ability, int slotCount)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterClass);
        if (slot < 0 || slot >= slotCount)
        {
            return Result<ClassBook>.Failure([new Error(ClassLoadoutErrorCodes.UnknownSlot, slot.ToString(CultureInfo.InvariantCulture))]);
        }

        if (ability is { } wanted && !IsAvailable(book, characterClass, wanted))
        {
            return Result<ClassBook>.Failure([new Error(ClassLoadoutErrorCodes.NotUnlocked, wanted.Value)]);
        }

        var slots = SlotsOf(book, characterClass, slotCount).ToArray();
        var from = ability is null ? -1 : Array.IndexOf(slots, ability);
        if (from >= 0)
        {
            slots[from] = slots[slot];
        }

        slots[slot] = ability;
        return Result<ClassBook>.Success(book.With(characterClass.Id, book.Of(characterClass.Id).WithSlots(slots)));
    }
}
