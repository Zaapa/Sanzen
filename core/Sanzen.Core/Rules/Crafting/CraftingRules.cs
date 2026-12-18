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

    /// <summary>
    /// Quanti oggetti <paramref name="itemId"/> ci sono fra <paramref name="container"/> e la riserva <paramref name="reserve"/> (SNZ-254: lo
    /// zaino e la grande cassa del gruppo); senza riserva, solo nel contenitore.
    /// </summary>
    public int Count(IItemContainer container, IItemContainer? reserve, ItemId itemId) => Count(container, itemId) + (reserve is null ? 0 : Count(reserve, itemId));

    /// <summary>Vero se in <paramref name="container"/> ci sono tutti i materiali della ricetta, quanti ne servono.</summary>
    public bool HasMaterials(RecipeDef recipe, IItemContainer container) => HasMaterials(recipe, container, null);

    /// <summary>Vero se fra <paramref name="container"/> e la riserva <paramref name="reserve"/> ci sono tutti i materiali della ricetta (SNZ-254).</summary>
    public bool HasMaterials(RecipeDef recipe, IItemContainer container, IItemContainer? reserve)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return recipe.Ingredients.All(ingredient => Count(container, reserve, ingredient.ItemId) >= ingredient.Quantity);
    }

    /// <summary>
    /// Chi ha il job <paramref name="job"/> lavora la ricetta <paramref name="recipeId"/> coi materiali di <paramref name="from"/>,
    /// e il prodotto va in <paramref name="to"/> (che può essere lo stesso contenitore). Con la riserva <paramref name="reserve"/> (SNZ-254:
    /// la grande cassa del gruppo) i materiali che in <paramref name="from"/> non bastano si prendono da lì: prima tutti quelli di
    /// <paramref name="from"/>, poi la riserva, ognuno nei suoi posti in ordine di lettura. L'esito dice che cosa si è tolto e dove, e il
    /// prodotto, entrato tutto.
    /// </summary>
    public Result<CraftedItems> Craft(RecipeId recipeId, JobId job, IItemContainer from, IItemContainer to, IItemContainer? reserve = null, Guid? crafterId = null)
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

        if (ReferenceEquals(reserve, from) || ReferenceEquals(reserve, to))
        {
            throw new ArgumentException("La riserva è un contenitore a parte.", nameof(reserve));
        }

        if (!HasMaterials(recipe, from, reserve))
        {
            return Failure(CraftingErrorCodes.MissingMaterials, recipe.Id.Value);
        }

        var fromBefore = from.Slots.ToArray();
        var toBefore = to.Slots.ToArray();
        var reserveBefore = reserve?.Slots.ToArray();
        var taken = new List<TakenPile>();
        var fromReserve = new List<TakenPile>();
        foreach (var ingredient in recipe.Ingredients)
        {
            var missing = Take(from, ingredient.ItemId, ingredient.Quantity, taken);
            if (missing > 0 && reserve is not null)
            {
                Take(reserve, ingredient.ItemId, missing, fromReserve);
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
            if (reserve is not null)
            {
                Restore(reserve, reserveBefore!);
            }

            return Failure(CraftingErrorCodes.StoreFull, $"{recipe.Product.ItemId.Value} ×{recipe.Product.Quantity}");
        }

        _publish(new ItemCrafted(recipe.Id, recipe.StructureId, recipe.Product.ItemId, recipe.Product.Quantity) { CrafterId = crafterId });
        return Result<CraftedItems>.Success(new CraftedItems(recipe.Id, taken, product) { FromReserve = fromReserve });
    }

    /// <summary>
    /// Se chi ha il job <paramref name="job"/> può cominciare il lavoro a mano della ricetta <paramref name="recipeId"/> (SNZ-275,
    /// MINIGIOCO_FABBRO §6, passo 1): la ricetta c'è e ha il suo <c>handwork</c>, il job è quello, fra <paramref name="from"/> e la riserva
    /// <paramref name="reserve"/> ci sono tutti i materiali e il prodotto entra in <paramref name="to"/> (il deposito pieno ferma il lavoro
    /// prima della colata, non alla fine), contando la boccetta in più possibile di un lavoro che imbottiglia (SNZ-281,
    /// MINIGIOCO_ALCHIMISTA §7, <see cref="HandworkRules.MostExtraProducts"/>). <c>null</c> se sì, se no l'errore; niente cambia, e niente si
    /// toglie ancora.
    /// </summary>
    public Error? CanStartHandwork(RecipeId recipeId, JobId job, IItemContainer from, IItemContainer to, IItemContainer? reserve = null)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (!_recipes.TryGet(recipeId, out var recipe))
        {
            return new Error(CraftingErrorCodes.UnknownRecipe, recipeId.Value);
        }

        if (recipe.Handwork is null)
        {
            return new Error(CraftingErrorCodes.NoHandwork, recipe.Id.Value);
        }

        if (recipe.Job != job)
        {
            return new Error(CraftingErrorCodes.WrongJob, $"{recipe.Id.Value} vuole {recipe.Job.Value}, non {job.Value}");
        }

        if (!HasMaterials(recipe, from, reserve))
        {
            return new Error(CraftingErrorCodes.MissingMaterials, recipe.Id.Value);
        }

        // Il prodotto si prova a mettere, poi il deposito torna com'era.
        var quantity = recipe.Product.Quantity + (recipe.Handwork.Bottles ? HandworkRules.MostExtraProducts : 0);
        var toBefore = to.Slots.ToArray();
        var product = new ItemPile(_newInstanceId(), recipe.Product.ItemId, quantity);
        var bench = new LooseItems();
        bench.Set(0, product);
        var moved = _rules.Move(bench, 0, product.Quantity, to);
        Restore(to, toBefore);
        return moved.IsSuccess && moved.Value == product.Quantity
            ? null
            : new Error(CraftingErrorCodes.StoreFull, $"{recipe.Product.ItemId.Value} ×{quantity}");
    }

    /// <summary>
    /// La colata di un lavoro a mano (SNZ-275, §6, passo 2): toglie i materiali <paramref name="materials"/> (quelli della ricetta meno il
    /// risparmio, <see cref="HandworkRules.MaterialsToTake"/>) da <paramref name="from"/> e, per ciò che non basta, dalla riserva
    /// <paramref name="reserve"/>, come <see cref="Craft"/>. Se non ci sono più tutti (qualcuno ha preso dalla grande cassa) il no è
    /// <see cref="CraftingErrorCodes.MissingMaterials"/> e niente cambia.
    /// </summary>
    public Result<TakenMaterials> TakeMaterials(IReadOnlyList<RecipeItem> materials, IItemContainer from, IItemContainer? reserve = null)
    {
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentNullException.ThrowIfNull(from);
        if (ReferenceEquals(reserve, from))
        {
            throw new ArgumentException("La riserva è un contenitore a parte.", nameof(reserve));
        }

        foreach (var material in materials.GroupBy(material => material.ItemId))
        {
            if (Count(from, reserve, material.Key) < material.Sum(each => each.Quantity))
            {
                return Result<TakenMaterials>.Failure([new Error(CraftingErrorCodes.MissingMaterials, material.Key.Value)]);
            }
        }

        var taken = new List<TakenPile>();
        var fromReserve = new List<TakenPile>();
        foreach (var material in materials)
        {
            var missing = Take(from, material.ItemId, material.Quantity, taken);
            if (missing > 0 && reserve is not null)
            {
                Take(reserve, material.ItemId, missing, fromReserve);
            }
        }

        return Result<TakenMaterials>.Success(new TakenMaterials(taken, fromReserve));
    }

    /// <summary>
    /// La consegna di un lavoro a mano (SNZ-275, §6, passo 3 e l'interruzione dopo la colata): il prodotto della ricetta
    /// <paramref name="recipeId"/>, col grado <paramref name="grade"/>, entra tutto in <paramref name="to"/> (il deposito della struttura) come
    /// una raccolta, e si pubblica <see cref="ItemCrafted"/> con l'esperienza <paramref name="experience"/> per <paramref name="crafterId"/>. I
    /// materiali li ha già tolti la colata. Se il prodotto non entra tutto il no è <see cref="CraftingErrorCodes.StoreFull"/> e niente cambia.
    /// <paramref name="extraProducts"/> sono i prodotti in più dello stesso grado, oltre la quantità della ricetta: la boccetta in più di un
    /// lavoro che imbottiglia (SNZ-281, <see cref="HandworkOutcome.ExtraProducts"/>).
    /// </summary>
    public Result<ItemPile> Deliver(RecipeId recipeId, ItemGrade grade, IItemContainer to, Guid? crafterId, int experience, int extraProducts = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(extraProducts);
        ArgumentNullException.ThrowIfNull(to);
        if (!_recipes.TryGet(recipeId, out var recipe))
        {
            return Result<ItemPile>.Failure([new Error(CraftingErrorCodes.UnknownRecipe, recipeId.Value)]);
        }

        var toBefore = to.Slots.ToArray();
        var quantity = recipe.Product.Quantity + extraProducts;
        var product = new ItemPile(_newInstanceId(), recipe.Product.ItemId, quantity, grade);
        var bench = new LooseItems();
        bench.Set(0, product);
        var moved = _rules.Move(bench, 0, product.Quantity, to);
        if (!moved.IsSuccess || moved.Value < product.Quantity)
        {
            Restore(to, toBefore);
            return Result<ItemPile>.Failure([new Error(CraftingErrorCodes.StoreFull, $"{recipe.Product.ItemId.Value} ×{quantity}")]);
        }

        _publish(new ItemCrafted(recipe.Id, recipe.StructureId, recipe.Product.ItemId, quantity) { CrafterId = crafterId, Experience = experience });
        return Result<ItemPile>.Success(product);
    }

    // Toglie fino a «quantity» oggetti «item» da «container», posto per posto in ordine di lettura, e li scrive in «taken»: quanti mancano.
    private int Take(IItemContainer container, ItemId item, int quantity, List<TakenPile> taken)
    {
        var missing = quantity;
        for (var slot = 0; slot < container.Slots.Count && missing > 0; slot++)
        {
            if (container.Slots[slot] is not { } pile || pile.ItemId != item)
            {
                continue;
            }

            var removed = _rules.Remove(container, slot, Math.Min(missing, pile.Quantity));
            if (!removed.IsSuccess)
            {
                throw new InvalidOperationException($"Il materiale del posto {slot} non si toglie: {removed.Errors[0]}");
            }

            taken.Add(new TakenPile(slot, removed.Value));
            missing -= removed.Value.Quantity;
        }

        return missing;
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
