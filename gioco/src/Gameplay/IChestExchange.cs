using System;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Le casse che si aprono (SNZ-241), come le chiede la schermata dell'inventario: la stessa strada da soli, sull'ospite e sul client. Decide
/// l'ospite (da soli, questo PC); le risposte arrivano con <see cref="IItemExchange.Answered"/>, e fino ad allora l'oggetto resta dov'è.
/// </summary>
public interface IChestExchange
{
    /// <summary>La cassa <c>key</c> è cambiata su questo PC (l'ha detto l'ospite, o l'ha decisa questo PC).</summary>
    event Action<string>? ChestChanged;

    /// <summary>La cassa <paramref name="key"/> come la sa questo PC, ogni pila al suo posto; <c>null</c> finché l'ospite non l'ha detta.</summary>
    CharacterInventory? ChestOf(string key);

    /// <summary>Se il personaggio di questo PC può usare la cassa <paramref name="key"/> da dove sta.</summary>
    bool CanReachChest(string key);

    /// <summary>Apre la cassa <paramref name="key"/>: chiede all'ospite com'è.</summary>
    void OpenChest(string key);

    /// <summary>Chiede di prendere dalla cassa <paramref name="key"/> la pila del posto <paramref name="slot"/>, o tutto con <c>null</c>.</summary>
    void TakeFromChest(string key, int? slot);

    /// <summary>Chiede di mettere nella cassa <paramref name="key"/> la pila del posto <paramref name="slot"/> dello zaino, per intero.</summary>
    void PutInChest(string key, int slot);
}
