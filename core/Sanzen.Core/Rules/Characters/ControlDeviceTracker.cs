namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Il dispositivo attivo del giocatore locale (ARCHITETTURA §7.3, T-004): è l'ultimo usato; un
/// controller collegato diventa attivo, e scollegando l'ultimo i comandi tornano a tastiera e
/// mouse, senza riavviare. Chi legge l'input dice che cosa è successo; qui si decide soltanto.
/// </summary>
public sealed class ControlDeviceTracker
{
    /// <summary>Il dispositivo attivo è cambiato; arriva col nuovo dispositivo.</summary>
    public event Action<ControlDevice>? Changed;

    public ControlDevice Active { get; private set; } = ControlDevice.KeyboardMouse;

    public void KeyboardMouseUsed() => Activate(ControlDevice.KeyboardMouse);

    public void GamepadUsed() => Activate(ControlDevice.Gamepad);

    public void GamepadConnected() => Activate(ControlDevice.Gamepad);

    public void GamepadDisconnected(int gamepadsStillConnected)
    {
        if (gamepadsStillConnected == 0)
        {
            Activate(ControlDevice.KeyboardMouse);
        }
    }

    private void Activate(ControlDevice device)
    {
        if (device == Active)
        {
            return;
        }

        Active = device;
        Changed?.Invoke(device);
    }
}
