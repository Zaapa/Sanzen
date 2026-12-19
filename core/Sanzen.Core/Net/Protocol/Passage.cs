namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Un passaggio del dungeon che un client chiede all'ospite di usare (SNZ-400, <c>protocolVersion</c> 48): il portale della città, la discesa al
/// piano dopo, l'uscita verso l'altare (dall'ingresso del piano 1 o dopo il boss). L'ospite guarda che il personaggio di chi chiede sia a portata di
/// uno di quel tipo (<see cref="Rules.World.InteractionChoice.IsInReach"/>) e lo usa lui, portando tutti.
/// </summary>
public enum Passage
{
    /// <summary>Il portale dell'altare della città: porta nel piano 1.</summary>
    Portal = 1,

    /// <summary>La discesa: porta al piano dopo.</summary>
    Descent = 2,

    /// <summary>L'uscita: porta davanti al portale dell'altare della città.</summary>
    Exit = 3,
}

/// <summary>Il passaggio come viaggia nella RPC: un numero.</summary>
public static class Passages
{
    /// <summary>Il passaggio del numero <paramref name="value"/>, o <c>null</c> se non è uno di quelli.</summary>
    public static Passage? Read(int value) => value is >= (int)Passage.Portal and <= (int)Passage.Exit ? (Passage)value : null;
}
