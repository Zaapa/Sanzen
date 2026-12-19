namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client: la crescita del suo personaggio, cioè l'esperienza del suo job (SNZ-273) e le sue classi coi punti e i nodi sbloccati
/// (SNZ-345), quando entra e a ogni cambio (SNZ-92). Livello ed esperienza non ci sono più (SNZ-348, <c>protocolVersion</c> 47).
/// </summary>
public sealed record ProgressUpdate(Guid CharacterId, int JobExperience = 0, IReadOnlyList<NetClassStanding>? Classes = null)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 12;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La crescita letta dai byte, o <c>null</c> se non si legge.</summary>
    public static ProgressUpdate? FromBytes(byte[]? data) => NetMessage.Read<ProgressUpdate>(TypeId, data);
}
