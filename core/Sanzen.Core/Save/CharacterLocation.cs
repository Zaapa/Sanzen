namespace Sanzen.Core.Save;

/// <summary>Dove sta un personaggio: il luogo e la posizione dentro il luogo, in metri.</summary>
public sealed record CharacterLocation(string LocationId, float X, float Y, float Z);
