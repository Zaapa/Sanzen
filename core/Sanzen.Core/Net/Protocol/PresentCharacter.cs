using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Net.Protocol;

/// <summary>Chi gioca la pedina del peer <paramref name="Peer"/>: il suo personaggio e il nome che gli ha dato.</summary>
/// <param name="Armed">Se ha un'arma indossata: la sua pedina colpisce con quella, non a pugni (SNZ-92).</param>
/// <param name="CharacterClass">L'ID della classe, coi cui pezzi si arma la sua pedina (SNZ-5). Una che qui non c'è si legge lo stesso, e non dà pezzi.</param>
/// <param name="Appearance">L'aspetto, con cui si veste la sua pedina (SNZ-121).</param>
public sealed record PresentCharacter(int Peer, Guid CharacterId, string Name, bool Armed, string CharacterClass, CharacterAppearance? Appearance = null);
