using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>
/// SNZ-297 (la persona, 18/12, D1): sul controller le abilità sono il dorsale sinistro tenuto più X (posto 0) o Y (posto 1); il dorsale toccato da solo
/// resta il cambio di spalla, al rilascio. Col dorsale tenuto X e Y sono delle abilità, non interagiscono e non estraggono le armi, e restano loro
/// finché non si rilasciano.
/// </summary>
public sealed class AbilityChordTests
{
    private readonly AbilityChord _chord = new();

    [Fact]
    public void TheShoulderTouchedAlone_SwapsTheShoulder_OnRelease()
    {
        _chord.Press();

        Assert.True(_chord.IsHeld);
        Assert.True(_chord.Release());
        Assert.False(_chord.IsHeld);
    }

    [Fact]
    public void WithTheShoulderHeld_XAndYAreTheAbilities_AndTheReleaseDoesNotSwap()
    {
        _chord.Press();

        Assert.True(_chord.PressFace(0));
        Assert.True(_chord.PressFace(1));
        Assert.False(_chord.Release());
    }

    [Fact]
    public void WithoutTheShoulder_XAndYAreNotAbilities_AndAreLeftToTheirCommands()
    {
        Assert.False(_chord.PressFace(0));
        Assert.False(_chord.Claims(0));
        Assert.False(_chord.Release());
    }

    [Fact]
    public void AFaceButtonPressedWithTheShoulder_StaysTheAbility_UntilItIsReleased()
    {
        _chord.Press();
        Assert.True(_chord.Claims(0) && _chord.Claims(1));
        _chord.PressFace(0);
        _chord.Release();

        Assert.True(_chord.Claims(0));
        Assert.False(_chord.Claims(1));
        _chord.ReleaseFace(0);
        Assert.False(_chord.Claims(0));
    }

    [Fact]
    public void ALostRelease_DoesNotSwap_AndTheNextTouchDoes()
    {
        _chord.Press();
        _chord.Cancel();

        Assert.False(_chord.IsHeld);
        Assert.False(_chord.Release());
        _chord.Press();
        _chord.Press(); // l'eco del pulsante tenuto non ricomincia
        Assert.True(_chord.Release());
    }

    [Fact]
    public void AnEchoOfTheShoulder_AfterAnAbility_DoesNotMakeTheReleaseASwap()
    {
        _chord.Press();
        _chord.PressFace(1);
        _chord.Press();

        Assert.False(_chord.Release());
    }
}
