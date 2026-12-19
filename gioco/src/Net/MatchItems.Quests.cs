using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Rules.Inventory;
using CoreError = Sanzen.Core.Common.Error;

namespace Sanzen.Net;

/// <summary>Il bancone della gilda (SNZ-367): gli oggetti che una consegna toglie dallo zaino e quelli del premio che ci mette.</summary>
public sealed partial class MatchItems
{
    /// <summary>
    /// Chi decide: il peer <paramref name="peer"/> consegna una quest al bancone. <paramref name="turnIn"/> la giudica con le regole
    /// (<c>Sim/QuestDesk</c>), sapendo quanti oggetti di un tipo ha lo zaino del peer adesso; se passa, in un colpo solo si tolgono dallo zaino gli
    /// oggetti di una raccolta (<see cref="QuestPayout.Taken"/>) e ci entrano le monete, nell'oggetto <paramref name="coin"/>, e gli oggetti del
    /// premio, a pile piene; ciò che non entra va a terra accanto a lui, non perso. Si salva una volta (col diario cambiato), poi il peer sa i
    /// suoi cambi uno per uno. La risposta alla consegna la dà chi chiama. Senza personaggio il no è <see cref="NoCharacterCode"/>.
    /// </summary>
    public Result<QuestPayout> DecideQuestTurnIn(int peer, Func<Func<ItemId, int>, Result<QuestPayout>> turnIn, ItemId coin)
    {
        ArgumentNullException.ThrowIfNull(turnIn);
        if (PartyOf(peer) is not { } party)
        {
            return Result<QuestPayout>.Failure([new CoreError(NoCharacterCode, $"peer {peer}")]);
        }

        var paid = turnIn(item => party.Inventory.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity));
        if (!paid.IsSuccess)
        {
            return paid;
        }

        var changes = new List<InventoryChange>();
        if (paid.Value.Taken is { } taken)
        {
            var missing = taken.Count;
            for (var slot = 0; slot < party.Inventory.Slots.Count && missing > 0; slot++)
            {
                if (party.Inventory.Slots[slot] is not { } pile || pile.ItemId != taken.ItemId)
                {
                    continue;
                }

                var removed = rules.Remove(party.Inventory, slot, Math.Min(missing, pile.Quantity));
                if (!removed.IsSuccess)
                {
                    throw new InvalidOperationException($"La consegna non toglie il posto {slot}: {removed.Errors[0]}");
                }

                missing -= removed.Value.Quantity;
                if (party.Member is { } member)
                {
                    changes.Add(member.Ledger.Took(slot, removed.Value));
                }
            }
        }

        var reward = paid.Value.Items.Select(item => (item.ItemId, item.Count)).ToList();
        if (paid.Value.Coins > 0)
        {
            reward.Insert(0, (coin, paid.Value.Coins));
        }

        foreach (var (item, count) in reward)
        {
            Reward(party, item, count, changes);
        }

        var notSaved = party.Member is { } changed ? match.Session!.Characters!.Store([changed]) : SaveOwn();
        if (notSaved is not null)
        {
            GD.PrintErr($"{Tag} consegna della quest {paid.Value.Quest.Id.Value} del peer {peer}: partita NON salvata ({notSaved})");
        }

        GD.Print($"{Tag} il peer {peer} consegna {paid.Value.Quest.Id.Value}: {string.Join(", ", reward.Select(each => $"{each.ItemId.Value} ×{each.Count}"))}"
            + (paid.Value.Taken is { } given ? $", dallo zaino {given.ItemId.Value} ×{given.Count}" : string.Empty));
        foreach (var change in changes)
        {
            Tell(peer, change, false, null);
        }

        if (party.Member is null)
        {
            Tell(peer, null, false, null);
        }

        return paid;
    }

    // Nello zaino di chi consegna, a pile piene come «dai» (DecideGift); ciò che non entra a terra accanto a lui.
    private void Reward(Party party, ItemId item, int count, List<InventoryChange> changes)
    {
        var most = rules.MaxStackOf(item);
        for (var left = count; left > 0; left -= most)
        {
            var pile = new ItemPile(Guid.NewGuid(), item, Math.Min(left, most));
            var refused = rules.Apply(new InventoryChange(0, null, pile), party.Inventory);
            var placed = refused.IsSuccess ? pile.Quantity - refused.Value : 0;
            if (placed > 0 && party.Member is { } member)
            {
                changes.Add(member.Ledger.Added(pile with { Quantity = placed }));
            }

            if (placed < pile.Quantity)
            {
                Spill(party.Peer, pile with { Quantity = pile.Quantity - placed });
            }
        }
    }
}
