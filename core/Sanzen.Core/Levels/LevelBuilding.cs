namespace Sanzen.Core.Levels;

/// <summary>Un edificio messo in un luogo: la sua cella con x e z più piccoli, anche da girato, e il giro in quarti.</summary>
public sealed record LevelBuilding(string Name, int X, int Z, int Quarter, int Line)
{
    /// <summary>
    /// Di quanti metri, cioè strati, sta più in alto del terreno (SNZ-143): il suo strato 0 è lo strato <see cref="Quota"/> del luogo.
    /// Senza, 0.
    /// </summary>
    public int Quota { get; init; }
}
