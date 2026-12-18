using Sanzen.Core.Net.Relay;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-295 (SERVER_DEDICATO.md §6.4 punto 7; R-2 e R-3 del parere di sicurezza): i tempi del server dedicato verso la partita fissa.
/// <c>CLAIM</c> subito, poi dopo 5 s raddoppiando fino a 60 s senza smettere; <c>RENEW</c> ogni ora; di nuovo il <c>CLAIM</c> se il relay
/// tace per 30 s o dice che la partita non c'è; mai più di una richiesta di tentativo ogni 5 s; una riga per cambio di stato.
/// </summary>
public sealed class FixedMatchPlanTests
{
    [Fact]
    public void WithoutAnswers_ClaimsAt0_5_15_35_75_135_195_AndNeverStops()
    {
        var plan = new FixedMatchPlan(0);

        var claims = Claims(plan, 0, 400);

        Assert.Equal([0, 5, 15, 35, 75, 135, 195, 255, 315, 375], claims);
        Assert.Equal(FixedMatchStatus.Unreachable, plan.TakeChange());
    }

    [Fact]
    public void RetriesNeverSendMoreThanOneRequestEvery5Seconds_SoTheRelayNeverBlocksTheServer()
    {
        var plan = new FixedMatchPlan(0);

        var claims = Claims(plan, 0, 3600);

        Assert.All(claims.Zip(claims.Skip(1)), pair => Assert.True(pair.Second - pair.First >= FixedMatchPlan.FirstRetrySeconds));
        // Il relay blocca dopo 5 credenziali sbagliate in 60 s: con una chiave sbagliata il server non ne manda mai 5 in un minuto.
        Assert.All(claims, t => Assert.True(claims.Count(u => u >= t && u < t + 60) < 5));
    }

    [Fact]
    public void ARelayThatAnswersTheProbeButNotTheClaim_IsARefusedKey()
    {
        var plan = new FixedMatchPlan(0);
        Assert.Equal(FixedMatchAction.Claim, plan.Next(0));
        plan.RelayAnswered();

        Assert.Equal(FixedMatchAction.Claim, plan.Next(5));
        Assert.Equal(FixedMatchStatus.RefusedKey, plan.TakeChange());
    }

    [Fact]
    public void Claimed_RenewsEveryHour_AndPollsKeepItOpen()
    {
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        plan.Claimed(0.1);
        Assert.Equal(FixedMatchStatus.Open, plan.TakeChange());

        for (var t = 1.0; t < 3600; t += 1)
        {
            plan.Answered(t);
            Assert.Equal(FixedMatchAction.None, plan.Next(t));
        }

        plan.Answered(3600.1);
        Assert.Equal(FixedMatchAction.Renew, plan.Next(3600.1));
        plan.Renewed(3600.2);
        Assert.Equal(FixedMatchAction.None, plan.Next(3601));
        Assert.Null(plan.TakeChange());
        plan.Answered(7200.2);
        Assert.Equal(FixedMatchAction.Renew, plan.Next(7200.2));
    }

    [Fact]
    public void AnUnansweredRenew_IsRetriedAfter5_10_20Seconds()
    {
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        plan.Claimed(0);
        var renews = new List<double>();
        for (var t = 3600.0; t < 3640; t += 0.5)
        {
            plan.Answered(t);
            if (plan.Next(t) == FixedMatchAction.Renew)
            {
                renews.Add(t);
            }
        }

        Assert.Equal([3600, 3605, 3615, 3635], renews);
        Assert.True(plan.IsOpen);
    }

    [Fact]
    public void ThirtySecondsWithoutAnswers_LosesTheMatch_AndClaimsAgainAtOnce()
    {
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        plan.Claimed(0);
        plan.TakeChange();

        Assert.Equal(FixedMatchAction.None, plan.Next(29.9));
        Assert.Equal(FixedMatchAction.Claim, plan.Next(30));
        Assert.False(plan.IsOpen);
        Assert.Equal(FixedMatchStatus.Unreachable, plan.TakeChange());
        Assert.Equal(FixedMatchAction.None, plan.Next(34.9));
        Assert.Equal(FixedMatchAction.Claim, plan.Next(35));
    }

    [Fact]
    public void TheRelayWithoutTheMatch_IsGone_AndTheServerClaimsAtOnce()
    {
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        plan.Claimed(0);
        plan.TakeChange();

        plan.Refused(RelayRefusalCode.UnknownMatch, 100);

        Assert.Equal(FixedMatchStatus.Gone, plan.TakeChange());
        Assert.Equal(FixedMatchAction.Claim, plan.Next(100));
        plan.Claimed(100.1);
        Assert.Equal(FixedMatchStatus.Open, plan.TakeChange());
    }

    [Fact]
    public void TakenOverByAnother_IsWrittenAsSuch_AndTheServerClaimsAfter5Seconds()
    {
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        plan.Claimed(0);
        plan.TakeChange();

        plan.Refused(RelayRefusalCode.TakenOver, 100);

        Assert.Equal(FixedMatchStatus.TakenOver, plan.TakeChange());
        Assert.Contains("ripresa da un altro", FixedMatchPlan.Describe(FixedMatchStatus.TakenOver), StringComparison.Ordinal);
        Assert.Equal(FixedMatchAction.None, plan.Next(104.9));
        Assert.Equal(FixedMatchAction.Claim, plan.Next(105));
    }

    [Fact]
    public void AfterTwoClaimsInARow_ATakeOverWithin30Seconds_IsTheServersOwnLateClaim_NotAnotherOne()
    {
        // Un relay lento: il primo CLAIMED arriva dopo il secondo CLAIM, e il server tiene il gettone che il secondo ha superato.
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        Assert.Equal(FixedMatchAction.Claim, plan.Next(5));
        plan.Claimed(5.2);
        plan.Claimed(5.3);
        plan.TakeChange();

        plan.Refused(RelayRefusalCode.TakenOver, 6);

        Assert.Equal(FixedMatchStatus.LateOwnClaim, plan.TakeChange());
        Assert.DoesNotContain("da un altro", FixedMatchPlan.Describe(FixedMatchStatus.LateOwnClaim), StringComparison.Ordinal);
        Assert.Equal(FixedMatchAction.Claim, plan.Next(6));
    }

    [Fact]
    public void AfterTwoClaimsInARow_ATakeOverAfter30Seconds_IsAnotherOne()
    {
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        plan.Next(5);
        plan.Claimed(5.2);
        plan.TakeChange();
        plan.Answered(35);

        plan.Refused(RelayRefusalCode.TakenOver, 35.3);

        Assert.Equal(FixedMatchStatus.TakenOver, plan.TakeChange());
    }

    [Fact]
    public void AfterASingleClaim_ATakeOverAtOnce_IsAnotherOne()
    {
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        plan.Claimed(0.1);
        plan.TakeChange();

        plan.Refused(RelayRefusalCode.TakenOver, 1);

        Assert.Equal(FixedMatchStatus.TakenOver, plan.TakeChange());
    }

    [Fact]
    public void AClockRefusal_IsWrittenOnce_AndTheClaimGoesOnWithTheBackoff()
    {
        var plan = new FixedMatchPlan(0);
        plan.Next(0);
        plan.Refused(RelayRefusalCode.ClockSkew, 0.1);
        Assert.Equal(FixedMatchStatus.RefusedClock, plan.TakeChange());
        Assert.Equal(FixedMatchAction.Claim, plan.Next(5));
        plan.Refused(RelayRefusalCode.ClockSkew, 5.1);

        Assert.Null(plan.TakeChange());
        Assert.Equal(FixedMatchAction.None, plan.Next(14.9));
        Assert.Equal(FixedMatchAction.Claim, plan.Next(15));
    }

    private static List<double> Claims(FixedMatchPlan plan, double from, double to)
    {
        var claims = new List<double>();
        for (var t = from; t <= to; t += 0.25)
        {
            if (plan.Next(t) == FixedMatchAction.Claim)
            {
                claims.Add(t);
            }
        }

        return claims;
    }
}
