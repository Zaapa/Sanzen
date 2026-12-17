namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Un posto della partita ospitata: il peer, il membro che lo occupa, se il collegamento è completo e se il client è entrato coi comandi
/// di prova (SNZ-213).
/// </summary>
public sealed record SessionSeat(int PeerId, Guid MemberId, string? DisplayName, bool Connected, bool DebugCommands = false);
