namespace Sanzen.Core.Net.Protocol;

/// <summary>Dall'ospite al client: il livello e l'esperienza del suo personaggio, e l'esperienza del suo job (SNZ-273), e le sue classi coi punti e i nodi sbloccati (SNZ-345), quando entra e a ogni cambio (SNZ-92).</summary>
public sealed record ProgressUpdate(Guid CharacterId, int Level, int Experience, int JobExperience = 0, IReadOnlyList<NetClassStanding>? Classes = null)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 12;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il livello letto dai byte, o <c>null</c> se non si legge.</summary>
    public static ProgressUpdate? FromBytes(byte[]? data) => NetMessage.Read<ProgressUpdate>(TypeId, data);
}
