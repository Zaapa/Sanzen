using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using Sanzen.Core.Net.Relay;
using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// SNZ-295 (docs/proposte/SERVER_DEDICATO.md §6.4; SV-6, S-3, S-4, R-1, R-4 del parere di sicurezza): la partita fissa del server
/// dedicato. Numero e segreto dalla configurazione (il codice non cambia), <c>CLAIM</c> e <c>RENEW</c> con l'HMAC della chiave del
/// server, nessuna risposta a un <c>CLAIM</c> non valido, la ripresa che invalida il gettone vecchio, un affitto da rinnovare invece
/// della chiusura dopo 12 ore, fuori dai limiti delle partite di casa.
/// </summary>
public sealed class RelayFixedMatchTests
{
    [Fact]
    public void Claim_WithTheServerKey_GivesTheConfiguredNumberAndSecret_ANewToken_AndA12HourLease()
    {
        var relay = new RelayHarness(fixedMatch: true);

        var claimed = relay.Claim();

        Assert.NotNull(claimed);
        Assert.Equal((RelayHarness.FixedNumber, RelayHarness.FixedSecret), (claimed!.MatchId, claimed.MatchSecret));
        Assert.NotEqual(0ul, claimed.HostToken);
        Assert.NotEqual(claimed.MatchSecret, claimed.HostToken);
        Assert.Equal(12u * 3600, claimed.LeaseSeconds);
        Assert.Equal(1, relay.Engine.MatchCount);
    }

    [Fact]
    public void AfterARelayRestart_TheClaimGivesTheSameNumberAndSecret_SoTheInviteCodeDoesNotChange()
    {
        var first = new RelayHarness(fixedMatch: true).Claim()!;
        var second = new RelayHarness(fixedMatch: true).Claim()!;

        Assert.Equal((first.MatchId, first.MatchSecret), (second.MatchId, second.MatchSecret));
    }

    [Fact]
    public void Claim_ForANumberNotInTheConfiguration_HasNoAnswer_AndCountsAsAWrongCredential()
    {
        var relay = new RelayHarness(fixedMatch: true);

        for (var i = 0; i < 5; i++)
        {
            Assert.Null(relay.Claim(request: relay.ClaimRequest(number: RelayHarness.FixedNumber + 1)));
            Assert.Empty(relay.Sender.Sent);
        }

        // Cinque credenziali sbagliate in un minuto: l'indirizzo è bloccato, anche per il CLAIM giusto.
        Assert.Null(relay.Claim());
        Assert.Empty(relay.Sender.Sent);
        Assert.Equal(0, relay.Engine.MatchCount);
    }

    [Fact]
    public void Claim_WithAWrongKey_OrTheGroupKey_HasNoAnswer_AndCountsAsAWrongCredential()
    {
        var relay = new RelayHarness(fixedMatch: true);
        var wrong = RelayHarness.ServerKey.ToArray();
        wrong[0] ^= 1;

        Assert.Null(relay.Claim(request: relay.ClaimRequest(key: wrong)));
        Assert.Empty(relay.Sender.Sent);
        Assert.Null(relay.Claim(request: relay.ClaimRequest(key: RelayHarness.Key)));
        Assert.Empty(relay.Sender.Sent);
        for (var i = 0; i < 3; i++)
        {
            relay.Claim(request: relay.ClaimRequest(key: wrong));
        }

        Assert.Null(relay.Claim());
        Assert.Equal(0, relay.Engine.MatchCount);
    }

    [Fact]
    public void AClaimSignature_SentAsARenew_IsNotAccepted()
    {
        var relay = new RelayHarness(fixedMatch: true);
        var claimed = relay.Claim()!;
        var renew = RelayFixedRequest.Claim(RelayHarness.ServerKey, RelayHarness.FixedNumber, 999, relay.Time.GetUtcNow().ToUnixTimeSeconds()).Encode();
        renew[2] = (byte)RelayMessageKind.Renew;
        BinaryPrimitives.WriteUInt64BigEndian(renew.AsSpan(8), claimed.HostToken);
        relay.Sender.Sent.Clear();

        relay.Control(RelayHarness.ServerControl, renew);

        Assert.Empty(relay.Sender.Sent);
    }

    [Fact]
    public void AnOpenSignedWithTheServerKey_IsRefused_AndNeverGetsTheFixedMatch()
    {
        var relay = new RelayHarness(fixedMatch: true);

        relay.Control(RelayHarness.HostControl, relay.OpenRequest(key: RelayHarness.ServerKey));

        Assert.True(RelayRefusal.TryDecode(relay.LastTo(RelayHarness.HostControl), out var refusal));
        Assert.Equal(RelayRefusalCode.BadKey, refusal!.Code);
        Assert.Equal(0, relay.Engine.MatchCount);
    }

    [Fact]
    public void TheSameClaim_Replayed_HasNoAnswer_AndDoesNotTakeTheMatchOver()
    {
        var relay = new RelayHarness(fixedMatch: true);
        var request = relay.ClaimRequest();
        var claimed = relay.Claim(request: request)!;

        Assert.Null(relay.Claim(RelayHarness.Client(7), request));
        Assert.Empty(relay.Sender.Sent);

        Assert.Equal([], relay.Poll(RelayHarness.AsOpened(claimed), RelayHarness.ServerControl));
        Assert.True(RelayPending.TryDecode(relay.LastTo(RelayHarness.ServerControl), out _));
    }

    [Theory]
    [InlineData(-61)]
    [InlineData(61)]
    public void Claim_MoreThan60SecondsAway_IsRefusedClockSkew(int offset)
    {
        var relay = new RelayHarness(fixedMatch: true);

        relay.Claim(request: relay.ClaimRequest(unixSeconds: relay.Time.GetUtcNow().ToUnixTimeSeconds() + offset));

        Assert.True(RelayRefusal.TryDecode(relay.LastTo(RelayHarness.ServerControl), out var refusal));
        Assert.Equal(RelayRefusalCode.ClockSkew, refusal!.Code);
        Assert.Equal(0, relay.Engine.MatchCount);
    }

    [Fact]
    public void ASecondClaim_TakesTheMatchOver_ClosesItsLinks_AndTheOldTokenNoLongerWorks()
    {
        var relay = new RelayHarness(fixedMatch: true);
        var first = relay.Claim()!;
        var match = RelayHarness.AsOpened(first);
        relay.Join(RelayHarness.Client(1), match);
        var port = relay.Poll(match, RelayHarness.ServerControl).Single();
        relay.Bind(match, port);
        Assert.Equal(1, relay.Engine.LinkCount);

        var second = relay.Claim(RelayHarness.Client(9))!;

        Assert.NotEqual(first.HostToken, second.HostToken);
        Assert.Equal(0, relay.Engine.LinkCount);
        Assert.Equal(1, relay.Engine.MatchCount);
        Assert.Contains(relay.Log.Lines, l => l.Contains($"partita fissa {RelayHarness.FixedNumber} ripresa", StringComparison.Ordinal) && l.Contains("riprese dall'avvio 1", StringComparison.Ordinal));

        // Il gettone vecchio: «ripresa da un altro», a POLL e a RENEW, e mai un blocco per chi lo aveva.
        for (var i = 0; i < 6; i++)
        {
            relay.Sender.Sent.Clear();
            relay.Control(RelayHarness.ServerControl, new RelayPoll(first.MatchId, first.HostToken).Encode());
            Assert.True(RelayRefusal.TryDecode(relay.LastTo(RelayHarness.ServerControl), out var refusal));
            Assert.Equal(RelayRefusalCode.TakenOver, refusal!.Code);
            relay.Advance(TimeSpan.FromSeconds(1));
        }

        relay.Sender.Sent.Clear();
        relay.Control(RelayHarness.ServerControl, relay.RenewRequest(first.HostToken));
        Assert.True(RelayRefusal.TryDecode(relay.LastTo(RelayHarness.ServerControl), out var renewRefusal));
        Assert.Equal(RelayRefusalCode.TakenOver, renewRefusal!.Code);

        // Il gettone nuovo vale.
        Assert.Equal([], relay.Poll(RelayHarness.AsOpened(second), RelayHarness.Client(9)));
        Assert.True(RelayPending.TryDecode(relay.LastTo(RelayHarness.Client(9)), out _));
    }

    [Fact]
    public void ARandomWrongToken_OnTheFixedMatch_IsStillUnknownMatch()
    {
        var relay = new RelayHarness(fixedMatch: true);
        var claimed = relay.Claim()!;

        relay.Control(RelayHarness.Client(3), new RelayPoll(claimed.MatchId, claimed.HostToken ^ 1).Encode());

        Assert.True(RelayRefusal.TryDecode(relay.LastTo(RelayHarness.Client(3)), out var refusal));
        Assert.Equal(RelayRefusalCode.UnknownMatch, refusal!.Code);
    }

    [Fact]
    public void TheFixedMatch_DoesNotCloseAfter12Hours_WhileItIsRenewedEveryHour()
    {
        var relay = new RelayHarness(fixedMatch: true);
        var claimed = relay.Claim()!;
        var match = RelayHarness.AsOpened(claimed);

        for (var minute = 1; minute <= 13 * 60; minute++)
        {
            for (var s = 0; s < 6; s++)
            {
                relay.Poll(match, RelayHarness.ServerControl);
                relay.Advance(TimeSpan.FromSeconds(10));
            }

            if (minute % 60 == 0)
            {
                relay.Sender.Sent.Clear();
                relay.Control(RelayHarness.ServerControl, relay.RenewRequest(claimed.HostToken));
                Assert.True(RelayRenewed.TryDecode(relay.LastTo(RelayHarness.ServerControl), out var renewed));
                Assert.Equal(12u * 3600, renewed!.LeaseSeconds);
            }
        }

        Assert.Equal(1, relay.Engine.MatchCount);
        Assert.DoesNotContain(relay.Log.Lines, l => l.Contains("chiusa", StringComparison.Ordinal));
    }

    [Fact]
    public void WithoutARenew_TheFixedMatchClosesWhenTheLeaseRunsOut()
    {
        var relay = new RelayHarness(fixedMatch: true);
        var match = RelayHarness.AsOpened(relay.Claim()!);

        for (var step = 0; step < (12 * 360) - 1; step++)
        {
            relay.Poll(match, RelayHarness.ServerControl);
            relay.Advance(TimeSpan.FromSeconds(10));
        }

        Assert.Equal(1, relay.Engine.MatchCount);
        relay.Poll(match, RelayHarness.ServerControl);
        relay.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(0, relay.Engine.MatchCount);
        Assert.Contains(relay.Log.Lines, l => l.Contains($"partita {RelayHarness.FixedNumber} chiusa (affitto scaduto)", StringComparison.Ordinal));
    }

    [Fact]
    public void ARenewWithAWrongKey_HasNoAnswer_AndCounts()
    {
        var relay = new RelayHarness(fixedMatch: true);
        var claimed = relay.Claim()!;
        var wrong = RelayHarness.ServerKey.ToArray();
        wrong[15] ^= 0x80;
        relay.Sender.Sent.Clear();

        relay.Control(RelayHarness.ServerControl, relay.RenewRequest(claimed.HostToken, key: wrong));

        Assert.Empty(relay.Sender.Sent);
    }

    [Fact]
    public void TheFixedMatch_IsNotCountedInMaxMatches_NorClosedByAnOpenFromTheSameAddress()
    {
        var relay = new RelayHarness(new RelayLimits { MaxMatches = 1 }, fixedMatch: true);
        relay.Claim(RelayHarness.HostControl);

        var opened = relay.Open(RelayHarness.HostControl);

        Assert.NotNull(opened);
        Assert.Equal(2, relay.Engine.MatchCount);
        Assert.Null(relay.Open(RelayHarness.Client(4)));
        Assert.DoesNotContain(relay.Log.Lines, l => l.Contains($"partita {RelayHarness.FixedNumber} chiusa", StringComparison.Ordinal));
    }

    [Fact]
    public void AnOpen_NeverGetsTheFixedNumber_EvenWhenTheFixedMatchIsNotClaimed()
    {
        var first = new byte[4];
        new Random(67).NextBytes(first);
        var nextRandomId = BinaryPrimitives.ReadUInt32BigEndian(first);
        var relay = new RelayHarness(fixedMatch: true, fixedNumber: nextRandomId);

        var opened = relay.Open()!;

        Assert.NotEqual(nextRandomId, opened.MatchId);
    }

    [Fact]
    public void TheFixedMatch_HasItsOwnLinks_AndTheFifthPlayerHearsMatchFull()
    {
        var relay = new RelayHarness(new RelayLimits { MaxLinksPerMatch = 2 }, fixedMatch: true, fixedLinks: 4);
        var match = RelayHarness.AsOpened(relay.Claim()!);

        for (var c = 1; c <= 5; c++)
        {
            relay.Join(RelayHarness.Client(c), match);
        }

        Assert.Equal(4, relay.Poll(match, RelayHarness.ServerControl).Count);
        relay.Control(RelayHarness.Client(5), new RelayAsk(match.MatchId, match.MatchSecret).Encode());
        Assert.True(RelayRefusal.TryDecode(relay.LastTo(RelayHarness.Client(5)), out var refusal));
        Assert.Equal(RelayRefusalCode.MatchFull, refusal!.Code);
    }

    [Fact]
    public void TheHourlyLine_SaysTheFixedMatchStateAndTheTakeOvers()
    {
        var relay = new RelayHarness(fixedMatch: true);
        relay.Claim();
        var second = RelayHarness.AsOpened(relay.Claim()!);

        for (var step = 0; step < 361; step++)
        {
            relay.Poll(second, RelayHarness.ServerControl);
            relay.Advance(TimeSpan.FromSeconds(10));
        }

        Assert.Contains(relay.Log.Lines, l => l.StartsWith($"partita fissa {RelayHarness.FixedNumber}: aperta", StringComparison.Ordinal)
            && l.Contains("riprese dall'avvio 1", StringComparison.Ordinal));
    }

    [Fact]
    public void TheLog_OfTheFixedMatch_HasNoSecretTokenNorKey()
    {
        var relay = new RelayHarness(fixedMatch: true);
        relay.Engine.LogStart();
        var first = relay.Claim()!;
        var second = relay.Claim()!;
        relay.Control(RelayHarness.ServerControl, relay.RenewRequest(second.HostToken));
        relay.Advance(TimeSpan.FromHours(1));
        relay.Engine.Stop();

        var all = string.Join('\n', relay.Log.Lines);
        Assert.Contains("partita fissa", all, StringComparison.Ordinal);
        foreach (var secret in new[] { RelayHarness.FixedSecret, first.HostToken, second.HostToken })
        {
            Assert.DoesNotContain(secret.ToString(CultureInfo.InvariantCulture), all, StringComparison.Ordinal);
            Assert.DoesNotContain(secret.ToString("X", CultureInfo.InvariantCulture), all, StringComparison.OrdinalIgnoreCase);
        }

        Assert.DoesNotContain(Convert.ToHexString(RelayHarness.ServerKey), all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(IPAddress.Parse("192.0.2.80").ToString(), all, StringComparison.Ordinal);
    }
}
