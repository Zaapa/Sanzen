using System;
using Sanzen.Core.Data.Ids;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// Chi decide la lavorazione, finto (SNZ-27): risponde a ogni richiesta col codice <see cref="Code"/>, anche nessuno, senza cambiare
/// niente. Serve a vedere che la schermata dice «Pronto» solo per una lavorazione riuscita. Quello vero è <c>MatchItems</c>.
/// </summary>
public sealed class FakeRecipeWork : IRecipeWork
{
    public event Action<string?>? Answered;

    public event Action? InventoryChanged;

    /// <summary>Il codice della risposta.</summary>
    public string? Code { get; set; }

    public void Craft(RecipeId recipe)
    {
        InventoryChanged?.Invoke();
        Answered?.Invoke(Code);
    }
}
