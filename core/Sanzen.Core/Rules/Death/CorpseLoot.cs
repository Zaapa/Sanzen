using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Death;

/// <summary>Un corpo da svuotare (SNZ-43): di chi è, dove sta e ciò che porta, nell'ordine in cui lo porta.</summary>
/// <param name="OwnerId">Il personaggio morto.</param>
/// <param name="Position">Dove sta il corpo.</param>
/// <param name="Items">Ciò che porta.</param>
public sealed record LootableCorpse(Guid OwnerId, Vector3 Position, IReadOnlyList<ItemPile> Items);

/// <summary>Chi prende da un corpo (SNZ-43).</summary>
/// <param name="CharacterId">Il suo personaggio.</param>
/// <param name="Position">Dove sta.</param>
/// <param name="BarredFromOwnCorpse">
/// Se il luogo del proprio corpo gli è chiuso: chi è morto nel dungeon non rientra fino al mattino (T-044, SNZ-44). Vale solo per il
/// proprio corpo; finché SNZ-44 non c'è, è sempre falso.
/// </param>
public sealed record Looter(Guid CharacterId, Vector3 Position, bool BarredFromOwnCorpse);

/// <summary>L'esito di una presa da un corpo: ciò che vi resta, ciò che è passato a chi prende, e se qualcosa non gli è entrato.</summary>
/// <param name="Left">Ciò che resta al corpo, nell'ordine di prima; vuoto, il corpo sparisce.</param>
/// <param name="Taken">Ciò che è passato, pila per pila, con la quantità entrata.</param>
/// <param name="Partial">Vero se qualcosa di ciò che si chiedeva non è entrato ed è rimasto al corpo.</param>
public sealed record LootedCorpse(IReadOnlyList<ItemPile> Left, IReadOnlyList<ItemPile> Taken, bool Partial);

/// <summary>
/// Prendere dal corpo di chi è morto (SNZ-43, D-10, RF-81): una pila alla volta o tutto, nei limiti dell'inventario di chi prende, con le
/// regole dei posti e delle pile di <see cref="ItemRules"/>. Ciò che si prende è di chi lo prende: per restituirlo bisogna darlo (T-015).
/// Si prende da dove si raccoglie un oggetto a terra (<c>inventory.pickUpDistance</c>). Il proprio corpo si svuota come quello di un
/// compagno, ma non se il suo luogo è chiuso (<see cref="Looter.BarredFromOwnCorpse"/>). Una richiesta dice che cosa ha visto: se il corpo
/// non lo porta più, è <see cref="CorpseErrorCodes.Changed"/> e niente cambia, così la stessa cosa non si prende due volte.
/// </summary>
/// <param name="rules">Le regole dei posti, delle pile e delle distanze.</param>
public sealed class CorpseLoot(ItemRules rules)
{
    /// <summary>
    /// Prende la pila <paramref name="slot"/> del corpo, che chi chiede ha visto come <paramref name="quantity"/> oggetti
    /// <paramref name="itemId"/>: quanto entra in <paramref name="to"/>, il resto rimane al corpo.
    /// </summary>
    public Result<LootedCorpse> TakeOne(LootableCorpse corpse, int slot, ItemId itemId, int quantity, Looter looter, IItemContainer to)
    {
        ArgumentNullException.ThrowIfNull(corpse);
        ArgumentNullException.ThrowIfNull(looter);
        ArgumentNullException.ThrowIfNull(to);
        if (Refusal(corpse, looter) is { } refused)
        {
            return Result<LootedCorpse>.Failure([refused]);
        }

        if (slot < 0 || slot >= corpse.Items.Count || corpse.Items[slot] is not { } seen || seen.ItemId != itemId || seen.Quantity != quantity)
        {
            return Result<LootedCorpse>.Failure([new Error(CorpseErrorCodes.Changed, $"il corpo non porta {itemId.Value}×{quantity} al posto {slot}")]);
        }

        var body = Body(corpse);
        var moved = rules.Move(body, slot, quantity, to);
        return moved.IsSuccess
            ? Result<LootedCorpse>.Success(new LootedCorpse(body.Piles, [seen with { Quantity = moved.Value }], moved.Value < quantity))
            : Result<LootedCorpse>.Failure(moved.Errors);
    }

    /// <summary>Prende tutto ciò che entra in <paramref name="to"/>, pila per pila nell'ordine del corpo; il resto rimane al corpo.</summary>
    public Result<LootedCorpse> TakeAll(LootableCorpse corpse, Looter looter, IItemContainer to)
    {
        ArgumentNullException.ThrowIfNull(corpse);
        ArgumentNullException.ThrowIfNull(looter);
        ArgumentNullException.ThrowIfNull(to);
        if (Refusal(corpse, looter) is { } refused)
        {
            return Result<LootedCorpse>.Failure([refused]);
        }

        var body = Body(corpse);
        var taken = new List<ItemPile>();
        IReadOnlyList<Error> full = [];
        for (var slot = 0; slot < corpse.Items.Count; slot++)
        {
            var pile = corpse.Items[slot];
            var moved = rules.Move(body, slot, pile.Quantity, to);
            if (moved.IsSuccess)
            {
                taken.Add(pile with { Quantity = moved.Value });
            }
            else
            {
                full = moved.Errors;
            }
        }

        return taken.Count == 0 && full.Count > 0
            ? Result<LootedCorpse>.Failure(full)
            : Result<LootedCorpse>.Success(new LootedCorpse(body.Piles, taken, body.Piles.Count > 0));
    }

    // Il proprio corpo in un luogo chiuso, o un corpo lontano: no, prima di guardare che cosa porta.
    private Error? Refusal(LootableCorpse corpse, Looter looter)
    {
        if (looter.CharacterId == corpse.OwnerId && looter.BarredFromOwnCorpse)
        {
            return new Error(CorpseErrorCodes.Unreachable, $"il luogo del corpo di {looter.CharacterId:D} è chiuso");
        }

        return rules.CanPickUp(looter.Position, corpse.Position)
            ? null
            : new Error(InventoryErrorCodes.PickUpTooFar, $"distanza {Vector3.Distance(looter.Position, corpse.Position)}");
    }

    private static LooseItems Body(LootableCorpse corpse)
    {
        var body = new LooseItems();
        for (var slot = 0; slot < corpse.Items.Count; slot++)
        {
            body.Set(slot, corpse.Items[slot]);
        }

        return body;
    }
}
