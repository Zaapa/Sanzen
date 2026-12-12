namespace Sanzen.Core.Net.Protocol;

/// <summary>Chi gioca la pedina del peer <paramref name="Peer"/>: il suo personaggio e il nome che gli ha dato.</summary>
/// <param name="Armed">Se ha un'arma indossata: la sua pedina colpisce con quella, non a pugni (SNZ-92).</param>
public sealed record PresentCharacter(int Peer, Guid CharacterId, string Name, bool Armed);
