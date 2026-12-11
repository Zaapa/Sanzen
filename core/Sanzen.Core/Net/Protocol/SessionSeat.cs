namespace Sanzen.Core.Net.Protocol;

/// <summary>Un posto della partita ospitata: il peer, il membro che lo occupa e se il collegamento è completo.</summary>
public sealed record SessionSeat(int PeerId, Guid MemberId, string? DisplayName, bool Connected);
