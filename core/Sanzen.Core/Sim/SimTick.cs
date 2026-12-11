namespace Sanzen.Core.Sim;

/// <summary>Un passo della simulazione: il suo numero e la durata in secondi.</summary>
public readonly record struct SimTick(long Number, double DeltaSeconds);
