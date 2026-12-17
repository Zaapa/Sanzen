namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Chi può far eseguire all'ospite un comando della console di prova (SNZ-213): solo un client collegato che è entrato coi comandi di
/// prova (<see cref="JoinRequest.DebugCommands"/>), e solo se li ha anche l'ospite, che li esegue sulla sua partita.
/// </summary>
public static class DebugCommandPolicy
{
    public static bool Allows(bool hostHasCommands, SessionSeat? seat) => hostHasCommands && seat is { Connected: true, DebugCommands: true };
}
