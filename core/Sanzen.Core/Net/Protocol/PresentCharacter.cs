namespace Sanzen.Core.Net.Protocol;

/// <summary>Chi gioca la pedina del peer <paramref name="Peer"/>: il suo personaggio e il nome che gli ha dato.</summary>
public sealed record PresentCharacter(int Peer, Guid CharacterId, string Name);
