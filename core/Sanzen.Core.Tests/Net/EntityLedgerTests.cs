using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-010, ARCHITETTURA §6.1: le entità replicate le crea e le toglie l'ospite, ognuna col suo numero; un
/// oggetto a terra lo prende uno solo, il primo che lo chiede, e gli altri ricevono un rifiuto silenzioso.
/// </summary>
public sealed class EntityLedgerTests
{
    [Fact]
    public void EveryEntity_HasItsOwnNumber()
    {
        var ledger = new EntityLedger();

        var a = ledger.Add("test_pickup", collectible: true);
        var b = ledger.Add("test_mover", collectible: false);

        Assert.NotEqual(a, b);
        Assert.True(a > 0 && b > 0);
        Assert.Equal("test_mover", ledger.KindOf(b));
        Assert.Equal(2, ledger.Count);
    }

    [Fact]
    public void ARemovedEntity_IsGone_AndItsNumberIsNotReused()
    {
        var ledger = new EntityLedger();
        var a = ledger.Add("test_mover", collectible: false);

        Assert.True(ledger.Remove(a));
        Assert.False(ledger.Remove(a));
        Assert.False(ledger.Contains(a));
        Assert.NotEqual(a, ledger.Add("test_mover", collectible: false));
    }

    [Fact]
    public void TheFirstRequest_TakesTheItem_AndTheSecondIsRejected()
    {
        var ledger = new EntityLedger();
        var item = ledger.Add("test_pickup", collectible: true);

        Assert.Equal(ClaimResult.Claimed, ledger.TryClaim(item, 3));
        Assert.Equal(ClaimResult.AlreadyTaken, ledger.TryClaim(item, 2));
        Assert.Equal(ClaimResult.AlreadyTaken, ledger.TryClaim(item, 3));

        Assert.False(ledger.Contains(item));
        Assert.Equal(3, ledger.ClaimedBy(item));
    }

    [Fact]
    public void ManyRequestsInAnyOrder_OnlyOneWins()
    {
        var ledger = new EntityLedger();
        var items = Enumerable.Range(0, 20).Select(_ => ledger.Add("test_pickup", collectible: true)).ToArray();
        var random = new Random(7);
        var claims = items.SelectMany(item => new[] { 1, 2, 3, 4 }.Select(peer => (item, peer))).OrderBy(_ => random.Next()).ToArray();

        var winners = new Dictionary<int, int>();
        foreach (var (item, peer) in claims)
        {
            if (ledger.TryClaim(item, peer) == ClaimResult.Claimed)
            {
                Assert.False(winners.ContainsKey(item), $"oggetto {item} preso due volte");
                winners[item] = peer;
            }
        }

        Assert.Equal(items.Length, winners.Count);
        Assert.All(items, item => Assert.Equal(winners[item], ledger.ClaimedBy(item)));
    }

    [Fact]
    public void WhatIsNotAnItem_OrDoesNotExist_CannotBeTaken()
    {
        var ledger = new EntityLedger();
        var mover = ledger.Add("test_mover", collectible: false);

        Assert.Equal(ClaimResult.NotCollectible, ledger.TryClaim(mover, 2));
        Assert.True(ledger.Contains(mover));
        Assert.Equal(ClaimResult.Unknown, ledger.TryClaim(999, 2));
        Assert.Null(ledger.ClaimedBy(999));
    }

    [Fact]
    public void ARemovedItem_IsNotTakenAnymore()
    {
        var ledger = new EntityLedger();
        var item = ledger.Add("test_pickup", collectible: true);
        ledger.Remove(item);

        Assert.Equal(ClaimResult.Unknown, ledger.TryClaim(item, 2));
    }
}
