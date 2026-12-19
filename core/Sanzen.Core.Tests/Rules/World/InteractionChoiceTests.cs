using System.Numerics;
using Sanzen.Core.Rules.World;

namespace Sanzen.Core.Tests.Rules.World;

/// <summary>
/// Quale interazione invita (ARCHITETTURA §7.3, SNZ-30): solo quelle a portata del personaggio; fra più d'una, la più vicina al
/// centro dello schermo, cioè a dove guarda la camera.
/// </summary>
public class InteractionChoiceTests
{
    private static readonly Vector3 Body = new(0f, 1f, 0f);
    private static readonly Vector3 Eye = new(0f, 2f, 3f);
    private static readonly Vector3 North = new(0f, 0f, -1f);

    [Fact]
    public void NothingInReach_NoInvitation()
    {
        Assert.Null(InteractionChoice.Pick(Body, Eye, North, [], 2.5f));
        Assert.Null(InteractionChoice.Pick(Body, Eye, North, [new Vector3(0f, 1f, -2.6f), new Vector3(3f, 1f, 0f)], 2.5f));
    }

    [Fact]
    public void ASpotWithoutAPoint_IsSkipped_AndTheNextInReachInvites() =>
        Assert.Equal(1, InteractionChoice.Pick(Body, Eye, North, [new Vector3(float.NaN, float.NaN, float.NaN), new Vector3(0f, 1f, -2f)], 2.5f));

    [Fact]
    public void TheOneInReach_Invites_EvenBehindTheCamera() =>
        Assert.Equal(1, InteractionChoice.Pick(Body, Eye, North, [new Vector3(0f, 1f, -4f), new Vector3(0f, 1f, 2f)], 2.5f));

    [Fact]
    public void ReachIsMeasuredFromTheBody_NotFromTheCamera() =>
        Assert.Null(InteractionChoice.Pick(Body, new Vector3(0f, 2f, -4f), North, [new Vector3(0f, 1f, -4f)], 2.5f));

    // Un soppalco sopra la testa non è a portata: la distanza è nello spazio, non in pianta.
    [Fact]
    public void AnotherFloor_IsOutOfReach() =>
        Assert.Null(InteractionChoice.Pick(Body, Eye, North, [new Vector3(0f, 5.5f, -0.5f)], 2.5f));

    [Fact]
    public void AmongMany_TheClosestToTheCentreOfTheScreen_WinsOverTheNearest()
    {
        // La prima è più vicina al corpo ma di lato; la seconda è più lontana, ma dritta davanti alla camera.
        var spots = new[] { new Vector3(1.2f, 1f, 0.2f), new Vector3(0.1f, 1f, -2.2f) };

        Assert.Equal(1, InteractionChoice.Pick(Body, Eye, North, spots, 2.5f));
        Assert.Equal(0, InteractionChoice.Pick(Body, Eye, Vector3.Normalize(spots[0] - Eye), spots, 2.5f));
    }

    [Fact]
    public void TheSameAngle_ThenTheNearest_ThenTheFirst()
    {
        Assert.Equal(1, InteractionChoice.Pick(Body, Eye, North, [new Vector3(0f, 2f, -2f), new Vector3(0f, 2f, -1f)], 2.5f));
        Assert.Equal(0, InteractionChoice.Pick(Body, Eye, North, [new Vector3(0f, 2f, -1f), new Vector3(0f, 2f, -1f)], 2.5f));
    }

    [Fact]
    public void ALookWithoutDirection_IsRefused() =>
        Assert.Throws<ArgumentException>(() => InteractionChoice.Pick(Body, Eye, Vector3.Zero, [Body], 2.5f));

    // Gli inviti che scelgono insieme hanno portate diverse (SNZ-43 con SNZ-203: raccogliere a 3 m, rianimare a 1,8 m): ogni posto si
    // conta con la sua, e fra quelli a portata vince sempre il più vicino al centro dello schermo.
    [Fact]
    public void EachSpot_HasItsOwnReach()
    {
        // Il primo, dritto davanti, sta a 2,2 m: fuori dalla sua portata di 1,8, invita il secondo, di lato ma con la portata di 3.
        var spots = new[] { new Vector3(0f, 1f, -2.2f), new Vector3(1.5f, 1f, -1f) };
        Assert.Equal(1, InteractionChoice.Pick(Body, Eye, North, spots, [1.8f, 3f]));

        // Con il primo a portata, vince lui: è il più vicino al centro dello schermo.
        Assert.Equal(0, InteractionChoice.Pick(Body, Eye, North, spots, [2.5f, 3f]));
        Assert.Throws<ArgumentException>(() => InteractionChoice.Pick(Body, Eye, North, spots, [3f]));
    }

    // SNZ-400: l'ospite giudica il passaggio chiesto da un client con la stessa portata dell'invito, nello spazio.
    [Fact]
    public void IsInReach_OnlyWithinTheReach_InSpace()
    {
        Assert.True(InteractionChoice.IsInReach(Body, [new Vector3(9f, 1f, 9f), new Vector3(0f, 1f, -2.5f)], 2.5f));
        Assert.False(InteractionChoice.IsInReach(Body, [new Vector3(0f, 1f, -2.6f)], 2.5f));
        Assert.False(InteractionChoice.IsInReach(Body, [new Vector3(0f, 5.5f, -0.5f)], 2.5f));
        Assert.False(InteractionChoice.IsInReach(Body, [], 2.5f));
        Assert.False(InteractionChoice.IsInReach(Body, [new Vector3(float.NaN, float.NaN, float.NaN)], 2.5f));
        Assert.False(InteractionChoice.IsInReach(new Vector3(float.NaN, 1f, 0f), [Body], 2.5f));
    }
}
