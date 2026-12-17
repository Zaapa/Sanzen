using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// La lavorazione delle ricette (SNZ-27, T-027, ARCHITETTURA §11.3): la Fucina, il Laboratorio e ogni struttura futura, senza
/// codice proprio. Lavora su <see cref="IItemContainer"/>, non sul personaggio: i materiali si prendono da un contenitore e il
/// prodotto va in un contenitore (in gioco il deposito della struttura, <see cref="StructureStores"/>, SNZ-216), e chiunque la può
/// chiamare. Il job che serve è quello scritto nella ricetta (E-1).
/// <para>Una lavorazione è tutta in un colpo: se mancano materiali, il job non è quello o il prodotto non entra tutto nel contenitore di
/// arrivo (<see cref="CraftingErrorCodes.StoreFull"/>), niente cambia. Se no toglie i materiali, nell'ordine della ricetta e ognuno dai
/// posti in ordine di lettura, poi mette il prodotto come una raccolta (<see cref="ItemRules.Move"/>: prima nelle pile uguali, poi nel
/// primo posto dove entra). Niente va a terra. Poi pubblica <see cref="ItemCrafted"/>.</para>
/// </summary>
/// <param name="recipes">Il registro delle ricette.</param>
/// <param name="rules">Le regole dei posti e delle pile.</param>
/// <param name="newInstanceId">Le identità delle pile del prodotto.</param>
/// <param name="publish">Dove si pubblica <see cref="ItemCrafted"/>.</param>
public sealed class CraftingRules(Registry<RecipeId, RecipeDef> recipes, ItemRules rules, Func<Guid> newInstanceId, Action<IDomainEvent> publish)
{
    private readonly Registry<RecipeId, RecipeDef> _recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
    private readonly ItemRules _rules = rules ?? throw new ArgumentNullException(nameof(rules));
    private readonly Func<Guid> _newInstanceId = newInstanceId ?? throw new ArgumentNullException(nameof(newInstanceId));
    private readonly Action<IDomainEvent> _publish = publish ?? throw new ArgumentNullException(nameof(publish));

    /// <summary>Le ricette della struttura <paramref name="structure"/>, nell'ordine di <c>ricette.json</c>.</summary>
    public IReadOnlyList<RecipeDef> RecipesAt(StructureId structure) => [.. _recipes.All.Where(recipe => recipe.StructureId == structure)];

    /// <summary>
    /// Le ricette della struttura <paramref name="structure"/> nella scheda <paramref name="category"/> (SNZ-253), nell'ordine di
    /// <c>ricette.json</c>; senza categoria («Tutto») tutte.
    /// </summary>
    public IReadOnlyList<RecipeDef> RecipesAt(StructureId structure, string? category) =>
        category is null ? RecipesAt(structure) : [.. RecipesAt(structure).Where(recipe => string.Equals(recipe.Category, category, StringComparison.Ordinal))];

    /// <summary>La ricetta <paramref name="recipeId"/>, se c'è.</summary>
    public RecipeDef? RecipeOf(RecipeId recipeId) => _recipes.TryGet(recipeId, out var recipe) ? recipe : null;

    /// <summary>I job che lavorano nella struttura <paramref name="structure"/>, quelli delle sue ricette, senza ripetizioni.</summary>
    public IReadOnlyList<JobId> JobsAt(StructureId structure) => [.. RecipesAt(structure).Select(recipe => recipe.Job).Distinct()];

    /// <summary>Vero se chi ha il job <paramref name="job"/> può lavorare almeno una ricetta della struttura.</summary>
    public bool CanUse(StructureId structure, JobId job) => JobsAt(structure).Contains(job);

    /// <summary>Quanti oggetti <paramref name="itemId"/> ci sono in <paramref name="container"/>, in tutte le pile.</summary>
    public int Count(IItemContainer container, ItemId itemId)
    {
        ArgumentNullException.ThrowIfNull(container);
        return container.Slots.Sum(pile => pile?.ItemId == itemId ? pile.Quantity : 0);
    }

    /// <summary>Vero se in <paramref name="container"/> ci sono tutti i materiali della ricetta, quanti ne servono.</summary>
    public bool HasMaterials(RecipeDef recipe, IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return recipe.Ingredients.All(ingredient => Count(container, ingredient.ItemId) >= ingredient.Quantity);
    }

    /// <summary>
    /// Chi ha il job <paramref name="job"/> lavora la ricetta <paramref name="recipeId"/> coi materiali di <paramref name="from"/>,
    /// e il prodotto va in <paramref name="to"/> (che può essere lo stesso contenitore). L'esito dice che cosa si è tolto e dove, e il
    /// prodotto, entrato tutto.
    /// </summary>
    public Result<CraftedItems> Craft(RecipeId recipeId, JobId job, IItemContainer from, IItemContainer to, Guid? crafterId = null)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (!_recipes.TryGet(recipeId, out var recipe))
        {
            return Failure(CraftingErrorCodes.UnknownRecipe, recipeId.Value);
        }

        if (recipe.Job != job)
        {
            return Failure(CraftingErrorCodes.WrongJob, $"{recipe.Id.Value} vuole {recipe.Job.Value}, non {job.Value}");
        }

        if (!HasMaterials(recipe, from))
        {
            return Failure(CraftingErrorCodes.MissingMaterials, recipe.Id.Value);
        }

        var fromBefore = from.Slots.ToArray();
        var toBefore = to.Slots.ToArray();
        var taken = new List<TakenPile>();
        foreach (var ingredient in recipe.Ingredients)
        {
            var missing = ingredient.Quantity;
            for (var slot = 0; slot < from.Slots.Count && missing > 0; slot++)
            {
                if (from.Slots[slot] is not { } pile || pile.ItemId != ingredient.ItemId)
                {
                    continue;
                }

                var removed = _rules.Remove(from, slot, Math.Min(missing, pile.Quantity));
                if (!removed.IsSuccess)
                {
                    throw new InvalidOperationException($"Il materiale del posto {slot} non si toglie: {removed.Errors[0]}");
                }

                taken.Add(new TakenPile(slot, removed.Value));
                missing -= removed.Value.Quantity;
            }
        }

        // Il prodotto arriva come una raccolta (SNZ-216): dal banco di lavoro al deposito, tutto o niente. Se non entra tutto, si torna
        // com'era: i materiali restano e la lavorazione non parte. Niente va a terra.
        var product = new ItemPile(_newInstanceId(), recipe.Product.ItemId, recipe.Product.Quantity);
        var bench = new LooseItems();
        bench.Set(0, product);
        var moved = _rules.Move(bench, 0, product.Quantity, to);
        if (!moved.IsSuccess || moved.Value < product.Quantity)
        {
            Restore(to, toBefore);
            Restore(from, fromBefore);
            return Failure(CraftingErrorCodes.StoreFull, $"{recipe.Product.ItemId.Value} ×{recipe.Product.Quantity}");
        }

        _publish(new ItemCrafted(recipe.Id, recipe.StructureId, recipe.Product.ItemId, recipe.Product.Quantity) { CrafterId = crafterId });
        return Result<CraftedItems>.Success(new CraftedItems(recipe.Id, taken, product));
    }

    /// <summary>
    /// Dal deposito allo zaino (SNZ-216): la pila del posto <paramref name="slot"/> di <paramref name="store"/>, vista come
    /// <paramref name="seenQuantity"/> oggetti <paramref name="seen"/>, entra in <paramref name="to"/> come una raccolta (prima nelle pile
    /// uguali, poi nel primo posto dove entra). Se la pila non è più quella vista (<see cref="CraftingErrorCodes.StoreChanged"/>) o nello
    /// zaino non entra niente (<see cref="InventoryErrorCodes.InventoryFull"/>) niente cambia; se ne entra solo una parte, il resto resta
    /// nel deposito. L'esito è ciò che è entrato, con l'identità della pila se è entrata tutta.
    /// </summary>
    public Result<ItemPile> TakeFromStore(IItemContainer store, int slot, ItemId seen, int seenQuantity, IItemContainer to)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(to);
        if (slot < 0 || slot >= store.Slots.Count || store.Slots[slot] is not { } pile || pile.ItemId != seen || pile.Quantity != seenQuantity)
        {
            return Result<ItemPile>.Failure([new Error(CraftingErrorCodes.StoreChanged, $"posto {slot}: {seen.Value} ×{seenQuantity}")]);
        }

        var refused = _rules.Apply(new InventoryChange(0, null, pile), to);
        var placed = refused.IsSuccess ? pile.Quantity - refused.Value : 0;
        if (placed == 0)
        {
            return Result<ItemPile>.Failure([new Error(InventoryErrorCodes.InventoryFull, $"{seen.Value} non entra")]);
        }

        store.Set(slot, placed == pile.Quantity ? null : pile with { Quantity = pile.Quantity - placed });
        return Result<ItemPile>.Success(pile with { Quantity = placed });
    }

    // Un contenitore torna com'era: prima si vuota, poi si rimette ogni pila al suo posto (in una griglia l'ordine conta).
    private static void Restore(IItemContainer container, ItemPile?[] before)
    {
        for (var slot = 0; slot < container.Slots.Count; slot++)
        {
            if (container.Slots[slot] is not null)
            {
                container.Set(slot, null);
            }
        }

        for (var slot = 0; slot < before.Length; slot++)
        {
            if (before[slot] is { } pile)
            {
                container.Set(slot, pile);
            }
        }
    }

    private static Result<CraftedItems> Failure(string code, string detail) => Result<CraftedItems>.Failure([new Error(code, detail)]);
}
