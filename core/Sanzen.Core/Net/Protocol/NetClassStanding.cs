namespace Sanzen.Core.Net.Protocol;

/// <summary>Come sta un personaggio con una classe, come viaggia (SNZ-345): l'ID della classe, i punti non spesi e i nodi sbloccati, come testo, col costo pagato.</summary>
public sealed record NetClassStanding(string Class, int Points, IReadOnlyList<NetUnlockedNode> Unlocked);

/// <summary>Un nodo sbloccato come viaggia (SNZ-345): l'ID e i punti che è costato.</summary>
public sealed record NetUnlockedNode(string Node, int Cost);
