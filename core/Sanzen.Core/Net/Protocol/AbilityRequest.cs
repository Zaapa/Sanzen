using System.Text.Json.Serialization;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite: il suo personaggio usa un'abilità (SNZ-92, ARCHITETTURA §6.1). Dice dove mira, non da dove:
/// la posizione è l'ultima buona che ha l'ospite. Una richiesta che non passa ha un <see cref="AbilityRefusal"/>.
/// </summary>
/// <param name="Number">Il numero progressivo, da 1 a ogni ingresso: uno già visto non vale.</param>
/// <param name="AbilityId">L'abilità, come testo.</param>
/// <param name="Yaw">L'imbardata della mira, in radianti.</param>
/// <param name="Pitch">L'inclinazione della mira, in radianti (in mischia non conta).</param>
public sealed record AbilityRequest(int Number, string AbilityId, float Yaw, float Pitch)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 9;

    /// <summary>Vero se la mira è fatta di numeri finiti (nel JSON un numero troppo grande si legge infinito).</summary>
    [JsonIgnore]
    public bool IsFinite => float.IsFinite(Yaw) && float.IsFinite(Pitch);

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge (l'ospite risponde di no).</summary>
    public static AbilityRequest? FromBytes(byte[]? data) => NetMessage.Read<AbilityRequest>(TypeId, data);
}
