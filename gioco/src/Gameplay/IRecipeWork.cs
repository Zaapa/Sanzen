using System;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Gameplay;

/// <summary>
/// Lavorare una ricetta, come lo chiede la schermata della lavorazione (SNZ-27): la stessa strada degli altri scambi di oggetti
/// (<see cref="IItemExchange"/>). Decide l'ospite (da soli, questo PC), con <c>Rules/Crafting</c> sull'inventario del personaggio:
/// ogni richiesta ha la sua risposta (<see cref="Answered"/>), e fino ad allora l'inventario non cambia.
/// </summary>
public interface IRecipeWork
{
    /// <summary>La risposta a una lavorazione riuscita: il prodotto è tutto nell'inventario. Solo questa e <see cref="CraftedOnGround"/> sono riuscite.</summary>
    const string Crafted = "crafting_done";

    /// <summary>
    /// Il rifiuto di chi decide quando non può lavorare per quel personaggio: non c'è la lavorazione, il personaggio non c'è o non ha un
    /// posto o un job. Chi è morto ha invece <c>items_dead</c>, come per gli altri oggetti.
    /// </summary>
    const string Unavailable = "crafting_unavailable";

    /// <summary>La risposta a una lavorazione riuscita il cui prodotto, in tutto o in parte, non è entrato ed è a terra accanto.</summary>
    const string CraftedOnGround = "crafting_left_on_ground";

    /// <summary>Chiede di lavorare la ricetta <paramref name="recipe"/> coi materiali dell'inventario.</summary>
    void Craft(RecipeId recipe);

    /// <summary>La risposta: <see cref="Crafted"/> o <see cref="CraftedOnGround"/> se è andata, se no il codice del rifiuto da tradurre con <c>error.&lt;codice&gt;</c>.</summary>
    event Action<string?>? Answered;

    /// <summary>L'inventario del personaggio di questo PC è cambiato.</summary>
    event Action? InventoryChanged;
}
