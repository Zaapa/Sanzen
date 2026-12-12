namespace Sanzen.Core.Levels;

/// <summary>Un pezzo sparso a caso, col seme del luogo, sulle celle di pavimento fatte di certi pezzi: quanti per cella.</summary>
public sealed record LevelSowing(string Piece, float PerCell, IReadOnlyList<string> On, int Line);
