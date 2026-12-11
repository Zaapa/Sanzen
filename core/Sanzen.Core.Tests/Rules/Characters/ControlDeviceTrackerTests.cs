using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-004 e ARCHITETTURA §7.3: il dispositivo attivo è l'ultimo usato; collegando o scollegando il
// controller i comandi passano all'altro dispositivo senza riavviare.
public class ControlDeviceTrackerTests
{
    [Fact]
    public void AtStart_TheKeyboardAndMouseAreActive()
    {
        Assert.Equal(ControlDevice.KeyboardMouse, new ControlDeviceTracker().Active);
    }

    [Fact]
    public void UsingTheGamepad_MakesItActive_AndTheKeyboardTakesItBack()
    {
        var tracker = new ControlDeviceTracker();

        tracker.GamepadUsed();
        Assert.Equal(ControlDevice.Gamepad, tracker.Active);

        tracker.KeyboardMouseUsed();
        Assert.Equal(ControlDevice.KeyboardMouse, tracker.Active);
    }

    [Fact]
    public void ConnectingAGamepad_MakesItActive()
    {
        var tracker = new ControlDeviceTracker();

        tracker.GamepadConnected();

        Assert.Equal(ControlDevice.Gamepad, tracker.Active);
    }

    [Fact]
    public void DisconnectingTheLastGamepad_GivesTheControlsBackToKeyboardAndMouse()
    {
        var tracker = new ControlDeviceTracker();
        tracker.GamepadConnected();

        tracker.GamepadDisconnected(gamepadsStillConnected: 0);

        Assert.Equal(ControlDevice.KeyboardMouse, tracker.Active);
    }

    [Fact]
    public void DisconnectingOneOfTwoGamepads_KeepsTheGamepadActive()
    {
        var tracker = new ControlDeviceTracker();
        tracker.GamepadConnected();
        tracker.GamepadConnected();

        tracker.GamepadDisconnected(gamepadsStillConnected: 1);

        Assert.Equal(ControlDevice.Gamepad, tracker.Active);
    }

    [Fact]
    public void DisconnectingAGamepad_WhileUsingTheKeyboard_KeepsTheKeyboard()
    {
        var tracker = new ControlDeviceTracker();
        tracker.GamepadConnected();
        tracker.KeyboardMouseUsed();

        tracker.GamepadDisconnected(gamepadsStillConnected: 0);

        Assert.Equal(ControlDevice.KeyboardMouse, tracker.Active);
    }

    [Fact]
    public void ChangingDevice_RaisesChanged_OnlyWhenItReallyChanges()
    {
        var tracker = new ControlDeviceTracker();
        var seen = new List<ControlDevice>();
        tracker.Changed += seen.Add;

        tracker.KeyboardMouseUsed();
        tracker.GamepadUsed();
        tracker.GamepadUsed();
        tracker.GamepadDisconnected(gamepadsStillConnected: 0);

        Assert.Equal([ControlDevice.Gamepad, ControlDevice.KeyboardMouse], seen);
    }
}
