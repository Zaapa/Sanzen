namespace Sanzen.Core.Levels;

/// <summary>Un edificio messo in un luogo: la sua cella con x e z più piccoli, anche da girato, e il giro in quarti.</summary>
public sealed record LevelBuilding(string Name, int X, int Z, int Quarter, int Line);
