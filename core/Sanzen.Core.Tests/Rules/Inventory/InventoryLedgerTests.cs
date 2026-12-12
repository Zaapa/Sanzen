using System.Numerics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Tests.Rules.Inventory;

/// <summary>
/// RF-13, ARCHITETTURA §6.5: gli oggetti che l'ospite sposta fra i membri, coi rapporti dei client che arrivano
/// in ritardo. Nessun oggetto torna, nessuno si perde: ciò che non entra più è detto, e va a terra.
/// </summary>
public sealed class InventoryLedgerTests
{
    private static readonly ItemId Ore = InventoryTestContent.Ore;
    private static readonly ItemId Sword = InventoryTestContent.Sword;

    [Fact]
    public void PickingUp_NeedsToBeNear()
    {
        var rules = InventoryTestContent.NewRules();
        var ground = new LooseItems();
        rules.Add(ground, Ore, 3);
        var inventory = InventoryTestContent.NewInventory();

        var far = rules.PickUp(ground, 0, 3, inventory, Vector3.Zero, new Vector3(1.6f, 0f, 0f));
        var near = rules.PickUp(ground, 0, 3, inventory, Vector3.Zero, new Vector3(1.4f, 0f, 0f));

        Assert.Equal(InventoryErrorCodes.PickUpTooFar, Assert.Single(far.Errors).Code);
        Assert.Equal(3, near.Value);
        Assert.Empty(ground.Piles);
    }

    [Fact]
    public void ALateReport_DoesNotBringBackAnItemGivenAway()
    {
        var rules = InventoryTestContent.NewRules();
        var ledger = new InventoryLedger(rules);
        var before = Holding((Ore, 5), (Sword, 1));
        ledger.Took(0, before.Slots[0]!);

        // Il rapporto è partito prima che il client sapesse: ha ancora il minerale.
        var late = ledger.Read(before, applied: 0, []);

        Assert.True(late.IsSuccess);
        Assert.Equal(0, Count(late.Value.Inventory, Ore));
        Assert.Equal(1, Count(late.Value.Inventory, Sword));
        Assert.Equal(5, Count(before, Ore));
    }

    [Fact]
    public void ALateReport_DoesNotLoseAnItemReceived_AndTheReportAfterIsTakenAsItIs()
    {
        var rules = InventoryTestContent.NewRules();
        var ledger = new InventoryLedger(rules);
        var inbox = new InventoryInbox(rules);
        var client = Holding((Ore, 2));
        var change = ledger.Added(new ItemPile(InventoryTestContent.Id(90), Ore, 4));

        var late = ledger.Read(client, inbox.Applied, inbox.Spilled);
        ledger.Accept(late.Value);
        Assert.Equal(6, Count(late.Value.Inventory, Ore));
        Assert.Single(ledger.Pending);

        Assert.Equal(0, inbox.Apply(change, client).Value);
        var current = ledger.Read(client, inbox.Applied, inbox.Spilled);
        ledger.Accept(current.Value);

        Assert.Equal(6, Count(current.Value.Inventory, Ore));
        Assert.Empty(ledger.Pending);
    }

    [Fact]
    public void WhatNoLongerFits_IsSaidByTheClient_AndFallsOnce()
    {
        var rules = InventoryTestContent.NewRules();
        var ledger = new InventoryLedger(rules);
        var inbox = new InventoryInbox(rules);

        // Per l'ospite c'era un posto; intanto il client l'ha riempito.
        var client = Holding((Sword, 1), (Sword, 1), (Sword, 1), (Sword, 1));
        var change = ledger.Added(new ItemPile(InventoryTestContent.Id(90), Ore, 4));

        var late = ledger.Read(client, 0, []);
        ledger.Accept(late.Value);
        Assert.Empty(late.Value.Spilled);
        Assert.Equal(4, Assert.Single(ledger.Unplaced).Quantity);

        Assert.Equal(4, inbox.Apply(change, client).Value);
        var told = ledger.Read(client, inbox.Applied, inbox.Spilled);
        ledger.Accept(told.Value);
        Assert.Equal((Ore, 4), (told.Value.Spilled[0].ItemId, told.Value.Spilled[0].Quantity));
        Assert.Empty(ledger.Unplaced);

        // Il client lo ripete in ogni rapporto: a terra ci va una volta sola.
        Assert.Empty(ledger.Read(client, inbox.Applied, inbox.Spilled).Value.Spilled);
    }

    [Fact]
    public void ChangesApplyInOrder_AndOnlyOnce()
    {
        var rules = InventoryTestContent.NewRules();
        var inbox = new InventoryInbox(rules);
        var client = InventoryTestContent.NewInventory();
        var first = new InventoryChange(1, null, new ItemPile(InventoryTestContent.Id(90), Ore, 4));
        var third = first with { Number = 3 };

        Assert.False(inbox.Apply(third, client).IsSuccess);
        Assert.True(inbox.Apply(first, client).IsSuccess);
        Assert.False(inbox.Apply(first, client).IsSuccess);
        Assert.Equal(4, Count(client, Ore));
        Assert.Equal(1, inbox.Applied);
    }

    [Fact]
    public void AReportThatDoesNotAddUp_IsRefused()
    {
        var rules = InventoryTestContent.NewRules();
        var ledger = new InventoryLedger(rules);
        var client = Holding((Ore, 5));
        ledger.Took(0, client.Slots[0]!);
        ledger.Added(new ItemPile(InventoryTestContent.Id(90), Ore, 2));

        Refused(client, 3, []);
        Refused(client, -1, []);
        Refused(client, 2, [new InventorySpill(2, 3)]);
        Refused(client, 2, [new InventorySpill(2, 1), new InventorySpill(2, 2)]);
        Refused(client, 2, [new InventorySpill(2, 0)]);
        Refused(client, 2, [new InventorySpill(1, 1)]);
        Refused(client, 1, [new InventorySpill(2, 1)]);

        // L'oggetto ceduto non c'è più nel posto da cui l'ospite l'ha tolto: non si può riapplicare.
        Refused(Holding((Sword, 1), (Ore, 5)), 0, []);

        ledger.Accept(ledger.Read(client, 1, []).Value);
        Refused(client, 0, []);

        void Refused(CharacterInventory reported, int applied, IReadOnlyList<InventorySpill> spilled) =>
            Assert.Equal(InventoryErrorCodes.ReportMismatch, Assert.Single(ledger.Read(reported, applied, spilled).Errors).Code);
    }

    /// <summary>
    /// Due membri e il terreno, coi messaggi nei due versi che viaggiano in ordine ma con ritardi a caso; ognuno
    /// intanto riordina e mette da parte (come chi si toglie l'armatura). A ogni passo l'ospite ha, fra i due
    /// inventari, il terreno e ciò che sta per cadere, esattamente gli oggetti dell'inizio; alla fine client e
    /// ospite sono uguali.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(2026)]
    public void WithDelaysInBothDirections_NothingIsDuplicatedNorLost(int seed)
    {
        var random = new Random(seed);
        var rules = InventoryTestContent.NewRules();
        var ground = new LooseItems();
        Member[] members = [new(rules, Holding((Ore, 9), (Sword, 1), (Sword, 1), (Sword, 1))), new(rules, Holding((Ore, 7), (Sword, 1), (Sword, 1), (Sword, 1)))];
        var total = Total();

        for (var step = 0; step < 4000; step++)
        {
            var one = members[random.Next(2)];
            var other = one == members[0] ? members[1] : members[0];
            switch (random.Next(7))
            {
                case 0:
                    one.AskToGive(random);
                    break;
                case 1:
                    one.Rearrange(random);
                    break;
                case 2:
                    HostAnswers(one, other, random);
                    break;
                case 3:
                    one.ReadReport(ground);
                    break;
                case 4 or 5:
                    one.ReadUpdate();
                    break;
                default:
                    HostPicksUp(one, random);
                    break;
            }

            Assert.Equal(total, Total());
        }

        for (var round = 0; round < 10; round++)
        {
            foreach (var member in members)
            {
                while (member.ToHost.Count > 0)
                {
                    HostAnswers(member, member == members[0] ? members[1] : members[0], random);
                    member.ReadReport(ground);
                }

                while (member.ToClient.Count > 0)
                {
                    member.ReadUpdate();
                }
            }
        }

        Assert.Equal(total, Total());
        foreach (var member in members)
        {
            Assert.Equal(member.Client.Slots.Select(pile => (pile?.ItemId, pile?.Quantity)), member.Host.Slots.Select(pile => (pile?.ItemId, pile?.Quantity)));
            Assert.Empty(member.Ledger.Unplaced);
        }

        (int Ore, int Sword) Total() => (Sum(Ore), Sum(Sword));

        int Sum(ItemId item) => ground.Piles.Where(pile => pile.ItemId == item).Sum(pile => pile.Quantity)
            + members.Sum(member => Count(member.Host, item) + member.HostAside.Where(pile => pile.ItemId == item).Sum(pile => pile.Quantity)
                + member.Ledger.Unplaced.Where(pile => pile.ItemId == item).Sum(pile => pile.Quantity));

        void HostAnswers(Member from, Member to, Random random)
        {
            if (from.ToHost.Count == 0 || from.ToHost.Peek() is not Ask ask)
            {
                return;
            }

            from.ToHost.Dequeue();
            var pile = from.Host.Slots[ask.Slot];
            IItemContainer target = ask.ToGround ? ground : to.Host;
            var moved = pile is null ? 0 : rules.Move(from.Host, ask.Slot, pile.Quantity, target) is { IsSuccess: true } result ? result.Value : 0;
            Assert.Equal(ask.Item, pile?.ItemId);
            from.ToClient.Enqueue((moved > 0 ? from.Ledger.Took(ask.Slot, pile! with { Quantity = moved }) : null, true));
            if (moved > 0 && !ask.ToGround)
            {
                to.ToClient.Enqueue((to.Ledger.Added(pile! with { ItemInstanceId = Guid.NewGuid(), Quantity = moved }), false));
            }
        }

        void HostPicksUp(Member member, Random random)
        {
            if (ground.Piles.Count == 0)
            {
                return;
            }

            var slot = ground.Slots.ToList().FindIndex(pile => pile is not null);
            var pile = ground.Slots[slot]!;
            if (rules.PickUp(ground, slot, pile.Quantity, member.Host) is { IsSuccess: true } picked)
            {
                member.ToClient.Enqueue((member.Ledger.Added(pile with { ItemInstanceId = Guid.NewGuid(), Quantity = picked.Value }), false));
            }
        }
    }

    private static CharacterInventory Holding(params (ItemId Item, int Quantity)[] piles) =>
        new(InventoryTestContent.Parameters.Slots, piles.Select(pile => new ItemPile(Guid.NewGuid(), pile.Item, pile.Quantity)));

    private static int Count(IItemContainer container, ItemId item) =>
        container.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity);

    private sealed record Ask(int Slot, ItemId Item, bool ToGround);

    private sealed record Report(CharacterInventory Inventory, IReadOnlyList<ItemPile> Aside, int Applied, IReadOnlyList<InventorySpill> Spilled);

    /// <summary>Un membro: com'è per l'ospite, com'è da lui, e i messaggi in viaggio nei due versi.</summary>
    private sealed class Member(ItemRules rules, CharacterInventory start)
    {
        private readonly InventoryInbox _inbox = new(rules);
        private List<ItemPile> _aside = [];
        private bool _asking;

        public CharacterInventory Client { get; } = new(start.Slots.Count, start.Slots);

        public CharacterInventory Host { get; private set; } = new(start.Slots.Count, start.Slots);

        public IReadOnlyList<ItemPile> HostAside { get; private set; } = [];

        public InventoryLedger Ledger { get; } = new(rules);

        public Queue<object> ToHost { get; } = [];

        public Queue<(InventoryChange? Change, bool Answer)> ToClient { get; } = [];

        public void AskToGive(Random random)
        {
            var slot = random.Next(Client.Slots.Count);
            if (!_asking && Client.Slots[slot] is { } pile)
            {
                _asking = true;
                ToHost.Enqueue(new Ask(slot, pile.ItemId, random.Next(2) == 0));
                Tell();
            }
        }

        /// <summary>Come indossare e togliere: un oggetto esce dai posti, o ci torna; mai con una richiesta in corso.</summary>
        public void Rearrange(Random random)
        {
            if (_asking)
            {
                Tell();
                return;
            }

            var slot = random.Next(Client.Slots.Count);
            if (Client.Slots[slot] is { } pile && _aside.Count < 1)
            {
                _aside = [.. _aside, pile];
                Client.Set(slot, null);
            }
            else if (Client.Slots[slot] is null && _aside.Count > 0)
            {
                Client.Set(slot, _aside[0]);
                _aside = _aside[1..];
            }

            Tell();
        }

        public void ReadReport(LooseItems ground)
        {
            if (ToHost.Count == 0 || ToHost.Peek() is not Report report)
            {
                return;
            }

            ToHost.Dequeue();
            var reading = Ledger.Read(report.Inventory, report.Applied, report.Spilled);
            Assert.True(reading.IsSuccess, string.Join("; ", reading.Errors));
            Ledger.Accept(reading.Value);
            Host = reading.Value.Inventory;
            HostAside = report.Aside;
            foreach (var pile in reading.Value.Spilled)
            {
                ground.Set(ground.Slots.Count - 1, pile);
            }
        }

        public void ReadUpdate()
        {
            if (!ToClient.TryDequeue(out var update))
            {
                return;
            }

            if (update.Change is not null)
            {
                Assert.True(_inbox.Apply(update.Change, Client).IsSuccess);
            }

            _asking &= !update.Answer;
            Tell();
        }

        private void Tell() => ToHost.Enqueue(new Report(new CharacterInventory(Client.Slots.Count, Client.Slots), _aside, _inbox.Applied, [.. _inbox.Spilled]));
    }
}
