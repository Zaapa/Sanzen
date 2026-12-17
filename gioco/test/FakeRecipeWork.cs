using System;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// Chi decide la lavorazione, finto (SNZ-27, SNZ-216): risponde a ogni richiesta col codice <see cref="Code"/>, anche nessuno, senza cambiare
/// niente, e ricorda che cosa gli si è chiesto. Serve a vedere che la schermata dice «Pronto» solo per una lavorazione riuscita, e che
/// cosa chiede. Quello vero è <c>MatchItems</c>.
/// </summary>
public sealed class FakeRecipeWork : IRecipeWork
{
    public event Action<string?>? Answered;

    public event Action? InventoryChanged;

    public event Action? StoresChanged;

    /// <summary>Il codice della risposta.</summary>
    public string? Code { get; set; }

    public StructureStores? Stores { get; set; }

    /// <summary>La grande cassa finta (SNZ-254); senza, nessuna.</summary>
    public IItemContainer? Reserve { get; set; }

    /// <summary>L'ultima ricetta chiesta, o <c>null</c>.</summary>
    public RecipeId? Asked { get; private set; }

    /// <summary>L'ultima pila chiesta dal deposito, o <c>null</c>.</summary>
    public (StructureId Structure, int Slot)? AskedTake { get; private set; }

    public void Craft(RecipeId recipe)
    {
        Asked = recipe;
        InventoryChanged?.Invoke();
        Answered?.Invoke(Code);
    }

    public void TakeFromStore(StructureId structure, int slot)
    {
        AskedTake = (structure, slot);
        InventoryChanged?.Invoke();
        StoresChanged?.Invoke();
        Answered?.Invoke(Code);
    }
}
