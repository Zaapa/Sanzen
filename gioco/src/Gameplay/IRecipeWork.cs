using System;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Lavorare una ricetta e prendere dal deposito della struttura, come lo chiede la schermata della lavorazione (SNZ-27, SNZ-216): la
/// stessa strada degli altri scambi di oggetti (<see cref="IItemExchange"/>). Decide l'ospite (da soli, questo PC), con
/// <c>Rules/Crafting</c>: il prodotto va nel deposito della struttura (<see cref="Stores"/>), mai a terra, e dal deposito una pila va nello
/// zaino. Ogni richiesta ha la sua risposta (<see cref="Answered"/>), e fino ad allora l'inventario non cambia.
/// </summary>
public interface IRecipeWork
{
    /// <summary>La risposta a una lavorazione riuscita: il prodotto è nel deposito. Solo questa è una riuscita della lavorazione.</summary>
    const string Crafted = "crafting_done";

    /// <summary>La risposta a una pila presa dal deposito, entrata nello zaino (tutta o in parte).</summary>
    const string Taken = "crafting_taken";

    /// <summary>
    /// Il rifiuto di chi decide quando non può lavorare per quel personaggio: non c'è la lavorazione, il personaggio non c'è o non ha un
    /// posto o un job, o la struttura non ha deposito. Chi è morto ha invece <c>items_dead</c>, come per gli altri oggetti.
    /// </summary>
    const string Unavailable = "crafting_unavailable";

    /// <summary>I depositi delle strutture come li vede questo PC: sull'ospite (e da soli) quelli veri, sul client come li dice l'ospite.</summary>
    StructureStores? Stores { get; }

    /// <summary>
    /// La grande cassa del luogo come la vede questo PC (SNZ-254): i suoi materiali contano con quelli dello zaino, e lavorare li prende da lì
    /// dopo lo zaino. <c>null</c> se non c'è. Quando cambia lo dice <see cref="StoresChanged"/>.
    /// </summary>
    IItemContainer? Reserve { get; }

    /// <summary>Chiede di lavorare la ricetta <paramref name="recipe"/> coi materiali dell'inventario.</summary>
    void Craft(RecipeId recipe);

    /// <summary>Chiede di mettere nello zaino la pila del posto <paramref name="slot"/> del deposito della struttura <paramref name="structure"/>.</summary>
    void TakeFromStore(StructureId structure, int slot);

    /// <summary>
    /// La risposta: <see cref="Crafted"/> o <see cref="Taken"/> se è andata, se no il codice del rifiuto da tradurre con
    /// <c>error.&lt;codice&gt;</c>.
    /// </summary>
    event Action<string?>? Answered;

    /// <summary>L'inventario del personaggio di questo PC è cambiato.</summary>
    event Action? InventoryChanged;

    /// <summary>Un deposito è cambiato.</summary>
    event Action? StoresChanged;
}
