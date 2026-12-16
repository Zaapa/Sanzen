using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-010, ARCHITETTURA §6.1 (A-04): il client muove il proprio personaggio e manda all'ospite posizione e
/// direzione; l'ospite le accetta se sono plausibili per la velocità del parametro, scarta in silenzio
/// quelle vecchie o fuori ordine e, per una non plausibile, riporta il client all'ultima posizione buona.
/// </summary>
public sealed class MoveAuthorityTests
{
    private const float Speed = 5f;
    private static readonly BodyState Spawn = new(0, 0, 0, 3, 0);

    // L'orologio dell'ospite è un altro: qui l'arrivo sull'ospite è l'istante del client più questo.
    private const long HostClock = 40_000;

    [Fact]
    public void AStepAtTheMovementSpeed_IsAccepted()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        // Il passo che fa Movement.Velocity in 33 ms, nella direzione «destra» della camera girata di 45°.
        var velocity = Movement.Velocity(new CoreVector2(1, 0), MathF.PI / 4, Speed);
        var step = new BodyState(1033, velocity.X * 0.033f, 0, 3 + (velocity.Y * 0.033f), 0.5f);
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 3, 0), 1000 + HostClock));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, step, step.Stamp + HostClock));

        Assert.Equal(step, authority.LastGood);
    }

    [Fact]
    public void AWalkAtTheMovementSpeed_IsAlwaysAccepted()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        var x = 0f;
        for (var stamp = 1000; stamp <= 11_000; stamp += 33)
        {
            Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(stamp, x, 0, 3, 0), stamp + HostClock));
            x += Speed * 0.033f;
        }
    }

    // SNZ-42: rinato al letto, il personaggio è lì per l'ospite; gli stati partiti da dov'era morto non contano, quelli dal letto sì.
    [Fact]
    public void ARespawn_IsANewEpochAtTheBed_AndTheStatesFromTheCorpseAreStale()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 3, 0), 1000 + HostClock));

        authority.Respawn(new BodyState(0, 2040.5f, 1f, 30.5f, 0), 1100 + HostClock);

        Assert.Equal((1, 2040.5f), (authority.Epoch, authority.LastGood.X));
        Assert.Equal(MoveVerdict.Stale, authority.Submit(0, new BodyState(1133, 0, 0, 3, 0), 1133 + HostClock));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, new BodyState(1200, 2040.5f, 1f, 30.5f, 0), 1300 + HostClock));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, new BodyState(1233, 2040.6f, 1f, 30.5f, 0), 1333 + HostClock));
    }

    // SNZ-24: un viaggio che l'ospite ha controllato sposta l'ultima posizione buona, ma non regala strada da lì in poi.
    [Fact]
    public void ATravel_IsTheNewGoodPosition_AndGivesNoCredit()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 3, 0), 1000 + HostClock));

        authority.Arrive(new BodyState(1033, 2000, 0, 30, 0), 1033 + HostClock);

        Assert.Equal((0, 2000f), (authority.Epoch, authority.LastGood.X));
        Assert.True(authority.IsStale(0, 1033));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1066, 2000.1f, 0, 30, 0), 1066 + HostClock));
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1099, 2000.8f, 0, 30, 0), 1099 + HostClock));
        Assert.Equal(2000.1f, authority.LastGood.X);
    }

    [Fact]
    public void AJumpFasterThanTheSpeed_IsRejected_AndTheClientGoesBack()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        var good = new BodyState(1000, 0.1f, 0, 3, 0);
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, good, good.Stamp + HostClock));

        // Dieci metri in 33 ms.
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1033, 10.1f, 0, 3, 0), 1033 + HostClock));

        Assert.Equal(good, authority.LastGood);
        Assert.Equal(1, authority.Epoch);
    }

    [Fact]
    public void AfterACorrection_TheOldStatesInFlightAreIgnored_AndTheNewOnesCount()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1000, 30, 0, 3, 0), 1000 + HostClock));

        // Partiti prima che la correzione arrivasse: della vecchia epoca, in silenzio.
        Assert.Equal(MoveVerdict.Stale, authority.Submit(0, new BodyState(1033, 30.1f, 0, 3, 0), 1033 + HostClock));
        Assert.Equal(1, authority.Epoch);

        // Il client è tornato all'ultima posizione buona e riparte da lì.
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, new BodyState(1200, 0.05f, 0, 3, 0), 1200 + HostClock));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, new BodyState(1233, 0.2f, 0, 3, 0), 1233 + HostClock));
    }

    [Fact]
    public void AnOldOrRepeatedState_IsStale()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 3, 0), 1000 + HostClock));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1066, 0.3f, 0, 3, 0), 1066 + HostClock));

        Assert.Equal(MoveVerdict.Stale, authority.Submit(0, new BodyState(1033, 0.15f, 0, 3, 0), 1033 + HostClock));
        Assert.Equal(MoveVerdict.Stale, authority.Submit(0, new BodyState(1066, 0.3f, 0, 3, 0), 1066 + HostClock));
        Assert.Equal(1066, authority.LastGood.Stamp);
    }

    [Fact]
    public void TheFirstStateFarFromTheSpawnPoint_IsRejected()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(5000, 8, 0, 3, 0), 5000 + HostClock));
        Assert.Equal(Spawn, authority.LastGood);
    }

    [Fact]
    public void ANonFiniteState_IsRejected()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1000, float.NaN, 0, 3, 0), 1000 + HostClock));
    }

    [Fact]
    public void AStateFromAFutureEpoch_IsStale()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        Assert.Equal(MoveVerdict.Stale, authority.Submit(3, new BodyState(1000, 0, 0, 3, 0), 1000 + HostClock));
        Assert.Equal(0, authority.Epoch);
    }

    [Fact]
    public void AStampFromTheFuture_DoesNotBuyDistance()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 3, 0), 41_000));

        // Fermo, poi un'ora dopo sull'orologio del client ma 33 ms dopo per l'ospite, a 10 km.
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1000 + 3_600_000, 10_000, 0, 3, 0), 41_033));
        Assert.Equal(0f, authority.LastGood.X);
    }

    [Fact]
    public void AClockThatRunsFaster_IsCaughtWithinTheMargin()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        // Il client dichiara 66 ms ogni 33 veri e corre al doppio della velocità: passo per passo sembra
        // plausibile, ma il suo orologio supera quello dell'ospite oltre il margine.
        var verdicts = new List<MoveVerdict>();
        var x = 0f;
        for (var step = 0; step < 60; step++)
        {
            verdicts.Add(authority.Submit(0, new BodyState(1000 + (step * 66), x, 0, 3, 0), 41_000 + (step * 33)));
            x += Speed * 0.066f;
        }

        var firstRejected = verdicts.IndexOf(MoveVerdict.Rejected);
        Assert.InRange(firstRejected, 1, (int)(MoveAuthority.ClockMarginMsec / 33) + 2);
    }

    [Fact]
    public void LateAndBunchedArrivals_AreNotRejected()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        var x = 0f;
        for (var step = 0; step < 300; step++)
        {
            // Ritardi di rete fra 5 e 200 ms, a volte tre stati che arrivano insieme.
            var delay = step % 37 == 0 ? 200 : 5 + (step * 7 % 40);
            var stamp = 1000 + (step * 33);
            Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(stamp, x, 0, 3, 0), stamp + HostClock + delay));
            x += Speed * 0.033f;
        }
    }

    [Fact]
    public void ThreeTimesTheSpeedAt30Hz_IsRejected()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        var verdicts = Walk(authority, steps: 30, intervalMsec: 33, speed: 3 * Speed);

        Assert.Contains(MoveVerdict.Rejected, verdicts);
        Assert.True(authority.LastGood.X < 2f, $"arrivato a {authority.LastGood.X} m");
    }

    [Fact]
    public void AMessageEveryMillisecond_DoesNotBuyDistance()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        // 0,5 m a messaggio, un messaggio al millisecondo: 500 m/s con l'orologio giusto.
        var verdicts = Walk(authority, steps: 200, intervalMsec: 1, speed: 500f);

        Assert.Contains(MoveVerdict.Rejected, verdicts);
        Assert.True(authority.LastGood.X <= MoveAuthority.DistanceSlack + 0.01f, $"arrivato a {authority.LastGood.X} m");
    }

    [Fact]
    public void ManyFastMessages_AtTheRightSpeed_AreAccepted()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        Assert.All(Walk(authority, steps: 2000, intervalMsec: 1, speed: Speed), verdict => Assert.Equal(MoveVerdict.Accepted, verdict));
    }

    [Fact]
    public void AClockAFewThousandthsFaster_ForHalfAnHour_IsCaught()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        // Un orologio dello 0,1 % più veloce per 30 minuti: senza un tetto alla deriva darebbe 1,8 s in più.
        var verdicts = Walk(authority, steps: 30 * 60 * 30, intervalMsec: 33, speed: Speed, clientRate: 1.001);

        Assert.Contains(MoveVerdict.Rejected, verdicts);
    }

    [Fact]
    public void TheDriftBetweenTwoRealClocks_ForHalfAnHour_IsNotRejected()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));

        // 50 parti per milione: due PC normali.
        Assert.All(Walk(authority, steps: 30 * 60 * 30, intervalMsec: 33, speed: Speed, clientRate: 1.00005),
            verdict => Assert.Equal(MoveVerdict.Accepted, verdict));
    }

    // Un client che cammina in linea retta: ogni intervallo dell'ospite, l'orologio del client avanza di
    // intervallo × clientRate e il personaggio di speed × il tempo dichiarato.
    private static List<MoveVerdict> Walk(MoveAuthority authority, int steps, int intervalMsec, float speed, double clientRate = 1.0)
    {
        var verdicts = new List<MoveVerdict>();
        for (var step = 0; step < steps; step++)
        {
            var host = 41_000L + ((long)step * intervalMsec);
            var stamp = 1000L + (long)Math.Round(step * intervalMsec * clientRate);
            var x = speed * (stamp - 1000) / 1000f;
            var verdict = authority.Submit(authority.Epoch, new BodyState(stamp, x, 0, 3, 0), host);
            verdicts.Add(verdict);
            if (verdict == MoveVerdict.Rejected)
            {
                break;
            }
        }

        return verdicts;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(33)]
    public void AlternatingAnAbsurdStateAndAHalfMetreStep_StaysWithinTheSpeed(int intervalMsec)
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 3, 0), 41_000));

        // Senza aspettare la correzione: uno stato assurdo (rifiutato), poi uno a +0,5 m dall'ultima
        // posizione buona con l'epoca nuova, e così via.
        var stamp = 1000L;
        var host = 41_000L;
        for (var cycle = 0; cycle < 1000; cycle++)
        {
            stamp += intervalMsec;
            host += intervalMsec;
            authority.Submit(authority.Epoch, new BodyState(stamp, 1e6f, 0, 3, 0), host);
            stamp += intervalMsec;
            host += intervalMsec;
            var good = authority.LastGood;
            authority.Submit(authority.Epoch, good with { Stamp = stamp, X = good.X + MoveAuthority.DistanceSlack }, host);
        }

        var allowed = (Speed * (host - 41_000) / 1000f * (1 + MoveAuthority.SpeedTolerance)) + MoveAuthority.DistanceSlack;
        Assert.True(authority.LastGood.X <= allowed, $"arrivato a {authority.LastGood.X} m in {host - 41_000} ms (consentiti {allowed})");
    }

    // SNZ-123. Chi si fa respingere apposta riparte con un'àncora nuova: il quarto di secondo che l'orologio può avere in più non torna ogni volta.
    [Theory]
    [InlineData(0)]
    [InlineData(33)]
    [InlineData(200)]
    public void BeingRejectedOnPurpose_DoesNotGiveTheClockMarginAgain(int waitMsec)
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        var (stamp, host, x) = (1000L, 41_000L, 0f);
        while (host < 51_000)
        {
            authority.Submit(authority.Epoch, new BodyState(++stamp, float.NaN, 0, 3, 0), host);
            host += waitMsec;
            x = authority.LastGood.X;
            authority.Submit(authority.Epoch, new BodyState(++stamp, x + (Speed * waitMsec / 1000f), 0, 3, 0), host);
            x = authority.LastGood.X;
            stamp += MoveAuthority.ClockMarginMsec;
            authority.Submit(authority.Epoch, new BodyState(stamp, x + (Speed * MoveAuthority.ClockMarginMsec / 1000f), 0, 3, 0), host);
            host += 10;
        }

        var allowed = (Speed * 10.25f * (1 + MoveAuthority.SpeedTolerance)) + MoveAuthority.DistanceSlack;
        Assert.True(authority.LastGood.X <= allowed, $"arrivato a {authority.LastGood.X} m in 10 s (consentiti {allowed})");
    }

    // Un errore di un momento non diventa una raffica: il credito che c'era resta, e chi riparte un po' in fretta passa.
    [Fact]
    public void AfterARejection_TheCreditThatWasThereRemains_AndNothingIsAdded()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        var start = new BodyState(1000, 0, 0, 3, 0);
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, start, 41_000));
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, start with { Stamp = 1033, X = 20f }, 41_033));

        Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, start with { Stamp = 1066, X = 0.4f }, 41_066));
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(1, start with { Stamp = 1099, X = 1.1f }, 41_099));
    }

    [Fact]
    public void AnHonestClientCorrectedOnce_WalksNormallyAgain()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        var x = 0f;
        for (var step = 0; step < 30; step++)
        {
            Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000 + (step * 33), x, 0, 3, 0), 41_000 + (step * 33)));
            x += Speed * 0.033f;
        }

        // Un salto (per esempio un teletrasporto del motore): rifiutato al passo 30.
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1000 + (30 * 33), x + 20, 0, 3, 0), 41_000 + (30 * 33)));

        // Gli stati partiti prima della correzione sono vecchi; la correzione arriva dopo 60 ms, il client
        // torna all'ultima posizione buona e da lì cammina.
        Assert.Equal(MoveVerdict.Stale, authority.Submit(0, new BodyState(1000 + (31 * 33), x + 20.2f, 0, 3, 0), 41_000 + (31 * 33)));
        var back = authority.LastGood.X;
        for (var step = 0; step < 100; step++)
        {
            var stamp = 1000 + (30 * 33) + 60 + 33 + (step * 33);
            var position = back + (Speed * (step + 1) * 0.033f);
            Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, new BodyState(stamp, position, 0, 3, 0), stamp + 40_000 + 10));
        }
    }

    // SNZ-92: chi è morto resta dov'è e girato com'è, e il tempo da morto non diventa distanza.
    [Fact]
    public void WhoCannotMove_StaysWhereHeIs_AndGainsNoDistance()
    {
        var authority = new MoveAuthority(Spawn, TestMovement.At(Speed));
        var good = new BodyState(1000, 0.1f, 0, 3, 1);
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, good, 1000 + HostClock));

        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, good with { Stamp = 1033, Yaw = 2 }, 1033 + HostClock, canMove: false));
        Assert.Equal(good with { Stamp = 1033 }, authority.LastGood);

        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, good with { Stamp = 1066, X = 0.2f }, 1066 + HostClock, canMove: false));
        Assert.Equal(1, authority.Epoch);
        for (var stamp = 1100; stamp <= 11_000; stamp += 33)
        {
            Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, good with { Stamp = stamp }, stamp + HostClock, canMove: false));
        }

        Assert.Equal(MoveVerdict.Rejected, authority.Submit(1, good with { Stamp = 11_033, X = 2 }, 11_033 + HostClock));
    }
}
