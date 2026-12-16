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
    /// <summary>
    /// La risposta a una lavorazione chiesta da un client: la richiesta all'ospite non c'è ancora nel protocollo, quindi per ora lavora
    /// solo chi decide (da soli o l'ospite).
    /// </summary>
    const string HostOnly = "crafting_host_only";

    /// <summary>La risposta a una lavorazione riuscita il cui prodotto, in tutto o in parte, non è entrato ed è a terra accanto.</summary>
    const string CraftedOnGround = "crafting_left_on_ground";

    /// <summary>Chiede di lavorare la ricetta <paramref name="recipe"/> coi materiali dell'inventario.</summary>
    void Craft(RecipeId recipe);

    /// <summary>La risposta: <c>null</c> se è andata, <see cref="CraftedOnGround"/> se è andata ma a terra, o il codice da tradurre con <c>error.&lt;codice&gt;</c>.</summary>
    event Action<string?>? Answered;

    /// <summary>L'inventario del personaggio di questo PC è cambiato.</summary>
    event Action? InventoryChanged;
}
