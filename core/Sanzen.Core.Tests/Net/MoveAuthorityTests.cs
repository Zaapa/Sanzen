using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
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

    [Fact]
    public void AStepAtTheMovementSpeed_IsAccepted()
    {
        var authority = new MoveAuthority(Spawn, Speed);

        // Il passo che fa Movement.Velocity in 33 ms, nella direzione «destra» della camera isometrica.
        var velocity = Movement.Velocity(new CoreVector2(1, 0), MathF.PI / 4, Speed);
        var step = new BodyState(1033, velocity.X * 0.033f, 0, 3 + (velocity.Y * 0.033f), 0.5f);
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 3, 0)));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, step));

        Assert.Equal(step, authority.LastGood);
    }

    [Fact]
    public void AWalkAtTheMovementSpeed_IsAlwaysAccepted()
    {
        var authority = new MoveAuthority(Spawn, Speed);
        var x = 0f;
        for (var stamp = 1000; stamp <= 11_000; stamp += 33)
        {
            Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(stamp, x, 0, 3, 0)));
            x += Speed * 0.033f;
        }
    }

    [Fact]
    public void AJumpFasterThanTheSpeed_IsRejected_AndTheClientGoesBack()
    {
        var authority = new MoveAuthority(Spawn, Speed);
        var good = new BodyState(1000, 0.1f, 0, 3, 0);
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, good));

        // Dieci metri in 33 ms.
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1033, 10.1f, 0, 3, 0)));

        Assert.Equal(good, authority.LastGood);
        Assert.Equal(1, authority.Epoch);
    }

    [Fact]
    public void AfterACorrection_TheOldStatesInFlightAreIgnored_AndTheNewOnesCount()
    {
        var authority = new MoveAuthority(Spawn, Speed);
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1000, 30, 0, 3, 0)));

        // Partiti prima che la correzione arrivasse: della vecchia epoca, in silenzio.
        Assert.Equal(MoveVerdict.Stale, authority.Submit(0, new BodyState(1033, 30.1f, 0, 3, 0)));
        Assert.Equal(1, authority.Epoch);

        // Il client è tornato all'ultima posizione buona e riparte da lì.
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, new BodyState(1200, 0.05f, 0, 3, 0)));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(1, new BodyState(1233, 0.2f, 0, 3, 0)));
    }

    [Fact]
    public void AnOldOrRepeatedState_IsStale()
    {
        var authority = new MoveAuthority(Spawn, Speed);
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 3, 0)));
        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1066, 0.3f, 0, 3, 0)));

        Assert.Equal(MoveVerdict.Stale, authority.Submit(0, new BodyState(1033, 0.15f, 0, 3, 0)));
        Assert.Equal(MoveVerdict.Stale, authority.Submit(0, new BodyState(1066, 0.3f, 0, 3, 0)));
        Assert.Equal(1066, authority.LastGood.Stamp);
    }

    [Fact]
    public void TheFirstStateFarFromTheSpawnPoint_IsRejected()
    {
        var authority = new MoveAuthority(Spawn, Speed);

        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(5000, 8, 0, 3, 0)));
        Assert.Equal(Spawn, authority.LastGood);
    }

    [Fact]
    public void ANonFiniteState_IsRejected()
    {
        var authority = new MoveAuthority(Spawn, Speed);

        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1000, float.NaN, 0, 3, 0)));
    }

    [Fact]
    public void AStateFromAFutureEpoch_IsStale()
    {
        var authority = new MoveAuthority(Spawn, Speed);

        Assert.Equal(MoveVerdict.Stale, authority.Submit(3, new BodyState(1000, 0, 0, 3, 0)));
        Assert.Equal(0, authority.Epoch);
    }
}
