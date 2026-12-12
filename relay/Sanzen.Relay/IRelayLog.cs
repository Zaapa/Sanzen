namespace Sanzen.Relay;

/// <summary>
/// Il log del relay: solo le righe di servizio di RELAY.md §5.3, mai un indirizzo IP intero, una chiave o
/// un segreto (le righe le compone <see cref="RelayEngine"/>).
/// </summary>
public interface IRelayLog
{
    void Write(string line);
}
