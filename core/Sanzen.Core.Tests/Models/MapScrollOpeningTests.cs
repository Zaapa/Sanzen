using System.Globalization;
using System.Text.RegularExpressions;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

/// <summary>
/// SNZ-243: la pergamena della mappa durante i gesti, coi valori del gioco (<c>map_scroll.tscn</c>) e le clip di <c>base_animazioni.bbmodel</c>:
/// estraendola compare arrotolata e si apre alla fine di <c>map_draw</c>; in mano è aperta; riponendola si chiude e sparisce prima della fine di
/// <c>map_stow</c>.
/// </summary>
public sealed partial class MapScrollOpeningTests
{
    private static readonly MapScrollOpening Opening = SceneOpening();

    [Fact]
    public void Draw_ShowsItRolled_ThenOpensItByTheEndOfTheClip()
    {
        var draw = Clip(CharacterMotion.MapDraw);

        Assert.Equal((false, 0f), Opening.At(CharacterMotion.MapDraw, 0f));
        Assert.False(Opening.At(CharacterMotion.MapDraw, Opening.ShowAt - 0.01f).IsShown);
        Assert.Equal((true, 0f), Opening.At(CharacterMotion.MapDraw, Opening.ShowAt + 0.01f));
        Assert.Equal((true, 0f), Opening.At(CharacterMotion.MapDraw, Opening.OpenFrom));
        Assert.InRange(Opening.At(CharacterMotion.MapDraw, Opening.OpenFrom + (Opening.OpenSeconds / 2f)).Openness, 0.4f, 0.6f);
        var (shown, openness) = Opening.At(CharacterMotion.MapDraw, draw.Length);
        Assert.True(shown && openness > 0.995f, $"alla fine di map_draw la pergamena è aperta per {openness:0.000}");
        Assert.True(Opening.OpenFrom + Opening.OpenSeconds <= draw.Length + 0.01f, "la pergamena si apre dopo la fine di map_draw");
    }

    [Fact]
    public void Hold_KeepsItOpen_AndWithoutAGestureThereIsNone()
    {
        Assert.Equal((true, 1f), Opening.At(CharacterMotion.MapHold, 1.3f));
        Assert.Equal((false, 0f), Opening.At(null, 0f));
        Assert.Equal((false, 0f), Opening.At("shield_hold", 0f));
    }

    [Fact]
    public void Stow_ClosesIt_ThenHidesItBeforeTheEndOfTheClip()
    {
        var stow = Clip(CharacterMotion.MapStow);

        Assert.Equal((true, 1f), Opening.At(CharacterMotion.MapStow, 0f));
        Assert.Equal((true, 0f), Opening.At(CharacterMotion.MapStow, Opening.OpenSeconds));
        Assert.True(Opening.At(CharacterMotion.MapStow, Opening.HideAt - 0.01f).IsShown);
        Assert.False(Opening.At(CharacterMotion.MapStow, Opening.HideAt).IsShown);
        Assert.True(Opening.OpenSeconds < Opening.HideAt && Opening.HideAt < stow.Length, "la pergamena sparisce prima di essere chiusa o dopo la fine di map_stow");
    }

    private static PoseClip Clip(string name)
    {
        var animations = ModelAnimationTests.ReadAnimations();
        return PoseClips.Sample(animations, animations.Animations.Single(animation => animation.Name == name));
    }

    private static MapScrollOpening SceneOpening()
    {
        var scene = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "scenes", "gameplay", "map_scroll.tscn"));
        var values = Setting().Matches(scene).ToDictionary(
            match => match.Groups[1].Value, match => float.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
        return new MapScrollOpening(values["ShowAt"], values["OpenFrom"], values["OpenSeconds"], values["HideAt"]);
    }

    [GeneratedRegex(@"(?m)^(\w+) = ([\d.]+)\r?$")]
    private static partial Regex Setting();
}
