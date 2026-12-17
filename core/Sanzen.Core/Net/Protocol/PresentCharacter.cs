using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Net.Protocol;

/// <summary>Chi gioca la pedina del peer <paramref name="Peer"/>: il suo personaggio e il nome che gli ha dato.</summary>
/// <param name="Armed">Se ha un'arma indossata: la sua pedina colpisce con quella, non a pugni (SNZ-92).</param>
/// <param name="CharacterClass">L'ID della classe, coi cui pezzi si arma la sua pedina (SNZ-5). Una che qui non c'è si legge lo stesso, e non dà pezzi.</param>
/// <param name="Appearance">L'aspetto, con cui si veste la sua pedina (SNZ-121).</param>
/// <param name="Worn">
/// Gli ID degli oggetti che indossa (SNZ-209), con cui si vedono i pezzi sulla sua pedina; <c>null</c> o vuota se non indossa niente. Uno che
/// qui non c'è si legge lo stesso, e non si vede.
/// </param>
public sealed record PresentCharacter(int Peer, Guid CharacterId, string Name, bool Armed, string CharacterClass, CharacterAppearance? Appearance = null, IReadOnlyList<string>? Worn = null);
