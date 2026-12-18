namespace Sanzen.Core.Net.Protocol;

/// <summary>Come sta un personaggio con una classe, come viaggia (SNZ-345): l'ID della classe, i punti non spesi e i nodi sbloccati, come testo.</summary>
public sealed record NetClassStanding(string Class, int Points, IReadOnlyList<string> Unlocked);
