using System.Text.Json.Serialization;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite agli altri client: un giocatore ha usato un'abilità, accettata (SNZ-92). Serve solo a mostrare il gesto e, per un'abilità con un
/// proiettile, la freccia che parte (SNZ-20): i colpi li dice <see cref="HealthUpdate"/>. A chi l'ha chiesta non arriva, perché il suo gesto è
/// già partito.
/// </summary>
/// <param name="CharacterId">Il personaggio che l'ha usata.</param>
/// <param name="AbilityId">L'abilità, come testo.</param>
/// <param name="Yaw">L'imbardata della mira con cui l'ospite l'ha decisa, in radianti.</param>
/// <param name="Pitch">L'inclinazione della mira, in radianti.</param>
/// <param name="Draw">La carica con cui l'ospite ha fatto partire il proiettile, da 0 a 1 (1 se non ne ha).</param>
public sealed record AbilityUsed(Guid CharacterId, string AbilityId, float Yaw, float Pitch, float Draw)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 13;

    /// <summary>Vero se la mira e la carica sono numeri finiti: se no il client mostra il gesto, e non il proiettile.</summary>
    [JsonIgnore]
    public bool IsFinite => float.IsFinite(Yaw) && float.IsFinite(Pitch) && float.IsFinite(Draw);

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il gesto letto dai byte, o <c>null</c> se non si legge.</summary>
    public static AbilityUsed? FromBytes(byte[]? data) => NetMessage.Read<AbilityUsed>(TypeId, data);
}
