namespace Sanzen.Core.Levels;

/// <summary>Una cella piena di uno strato. Il giro, in quarti, è quello scritto nella legenda o in <c>giri</c>, se c'è.</summary>
public readonly record struct LevelCell(int X, int Layer, int Z, string Piece, int? Quarter);
