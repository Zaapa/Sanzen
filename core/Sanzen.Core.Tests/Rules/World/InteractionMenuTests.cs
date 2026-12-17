using System.Numerics;
using Sanzen.Core.Rules.World;

namespace Sanzen.Core.Tests.Rules.World;

/// <summary>
/// L'elenco delle interazioni a portata (SNZ-217): con più d'una compare un piccolo elenco, in ordine dalla più vicina al centro dello
/// schermo, e la scelta di partenza è quella di <see cref="InteractionChoice"/>; la rotellina (o la croce) la sposta, e la scelta resta
/// sulla stessa cosa finché è a portata, anche se la camera gira; se ne vedono al più tante righe quante dice il tema.
/// </summary>
public class InteractionMenuTests
{
    private static readonly Vector3 Body = new(0f, 1f, 0f);
    private static readonly Vector3 Eye = new(0f, 2f, 3f);
    private static readonly Vector3 North = new(0f, 0f, -1f);

    // Davanti, un po' a destra, a sinistra e dietro: tutti a portata di 2,5 m.
    private static readonly Vector3[] Points = [new(0f, 1f, -2f), new(1f, 1f, -1.5f), new(-1.5f, 1f, -1f), new(0f, 1f, 2f)];
    private static readonly string[] Names = ["davanti", "destra", "sinistra", "dietro"];

    private static InteractionMenu<string> Menu(int rows = 4) => new(rows);

    private static void Update(InteractionMenu<string> menu, Vector3 look, IReadOnlyList<Vector3> points, IReadOnlyList<string> names, float reach = 2.5f) =>
        menu.Update(Body, Eye, look, points, [.. points.Select(_ => reach)], names);

    private static List<string> Rows(InteractionMenu<string> menu) => [.. Enumerable.Range(0, menu.Count).Select(row => menu.ItemAt(row))];

    [Fact]
    public void NothingInReach_NoRows_NoChoice()
    {
        var menu = Menu();
        Update(menu, North, Points, Names, reach: 0.5f);

        Assert.Equal(0, menu.Count);
        Assert.Null(menu.Selected);
        Assert.Null(menu.SelectedItem);
        Assert.False(menu.Scroll(1));
    }

    [Fact]
    public void TheRows_GoFromTheCentreOfTheScreen_AndTheFirstIsTheChoiceOfToday()
    {
        var menu = Menu();
        Update(menu, North, Points, Names);

        Assert.Equal(["davanti", "destra", "sinistra", "dietro"], Rows(menu));
        Assert.Equal(0, menu.Selected);
        Assert.Equal(InteractionChoice.Pick(Body, Eye, North, Points, 2.5f), menu.SelectedIndex);
        Assert.Equal("davanti", menu.SelectedItem);
    }

    [Fact]
    public void OneInReach_IsOneRow_AndTheWheelDoesNothing()
    {
        var menu = Menu();
        Update(menu, North, [Points[0]], [Names[0]]);

        Assert.Equal(1, menu.Count);
        Assert.False(menu.Scroll(1));
        Assert.Equal("davanti", menu.SelectedItem);
    }

    [Fact]
    public void TheWheel_MovesTheChoice_AndGoesRoundAtTheEnds()
    {
        var menu = Menu();
        Update(menu, North, Points, Names);

        Assert.True(menu.Scroll(1));
        Assert.Equal("destra", menu.SelectedItem);
        Assert.Equal(1, menu.SelectedIndex);
        Assert.True(menu.Scroll(-2));
        Assert.Equal("dietro", menu.SelectedItem);
        Assert.True(menu.Scroll(1));
        Assert.Equal("davanti", menu.SelectedItem);
    }

    [Fact]
    public void TheChoiceOfTheWheel_StaysOnTheSameThing_WhileTheCameraTurns()
    {
        var menu = Menu();
        Update(menu, North, Points, Names);
        menu.Scroll(2);
        Assert.Equal("sinistra", menu.SelectedItem);

        // La camera gira verso destra: le righe cambiano ordine, la scelta no.
        Update(menu, Vector3.Normalize(Points[1] - Eye), Points, Names);
        Assert.Equal("destra", menu.ItemAt(0));
        Assert.Equal("sinistra", menu.SelectedItem);
        Assert.Equal(2, menu.SelectedIndex);
    }

    [Fact]
    public void WhenTheChosenGoesOutOfReach_TheChoiceGoesBackToTheCentre()
    {
        var menu = Menu();
        Update(menu, North, Points, Names);
        menu.Scroll(2);

        Update(menu, North, [Points[0], Points[1]], [Names[0], Names[1]]);
        Assert.Equal("davanti", menu.SelectedItem);

        // E ritorna lui: la scelta resta al centro, quella della rotellina è finita.
        Update(menu, North, Points, Names);
        Assert.Equal("davanti", menu.SelectedItem);
    }

    [Fact]
    public void WithoutTheWheel_TheChoiceFollowsTheCentreOfTheScreen()
    {
        var menu = Menu();
        Update(menu, North, Points, Names);
        Update(menu, Vector3.Normalize(Points[2] - Eye), Points, Names);

        Assert.Equal("sinistra", menu.SelectedItem);
    }

    [Fact]
    public void AtMostTheRowsOfTheTheme_AreShown_AndTheChoiceIsAlwaysAmongThem()
    {
        var menu = Menu(rows: 2);
        Update(menu, North, Points, Names);
        Assert.Equal((0, 2), (menu.Top, menu.Shown));

        menu.Scroll(2);
        Assert.Equal((1, 2), (menu.Top, menu.Shown));
        menu.Scroll(1);
        Assert.Equal((2, 2), (menu.Top, menu.Shown));
        menu.Scroll(1);
        Assert.Equal((0, 2), (menu.Top, menu.Shown));
        Assert.Equal(0, menu.Selected);
    }

    [Fact]
    public void FewerThanTheRows_AllAreShown()
    {
        var menu = Menu(rows: 5);
        Update(menu, North, Points, Names);

        Assert.Equal((0, 4), (menu.Top, menu.Shown));
    }

    [Fact]
    public void AReachForEachSpot_IsNeeded_AndAtLeastOneRow()
    {
        var menu = Menu();
        Assert.Throws<ArgumentException>(() => menu.Update(Body, Eye, North, Points, [2.5f], Names));
        Assert.Throws<ArgumentException>(() => menu.Update(Body, Eye, North, Points, [2.5f, 2.5f, 2.5f, 2.5f], ["uno"]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new InteractionMenu<string>(0));
    }
}
