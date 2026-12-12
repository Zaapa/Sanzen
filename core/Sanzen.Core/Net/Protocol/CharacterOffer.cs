using System.Text.Json.Serialization;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client entrato (T-011): il suo personaggio (<see cref="Character"/>), oppure la richiesta di
/// crearlo (<see cref="MustCreate"/>, la prima volta in questa partita), oppure il motivo per cui la creazione
/// chiesta non è passata (<see cref="Refusal"/>, un codice da tradurre con <c>error.&lt;codice&gt;</c>). Col
/// personaggio viaggiano il punto da cui comincia (<see cref="Place"/>: l'ultimo in cui era, o il campo base) e
/// i secondi in cui non subisce danni (<see cref="ProtectionSeconds"/>, D-42): li decide l'ospite.
/// </summary>
public sealed record CharacterOffer(NetCharacter? Character, string? Refusal, NetPlace? Place = null, double ProtectionSeconds = 0)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 3;

    public static CharacterOffer Create { get; } = new(null, null);

    [JsonIgnore]
    public bool MustCreate => Character is null && Refusal is null;

    public static CharacterOffer Of(NetCharacter character, NetPlace place, double protectionSeconds)
    {
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(place);
        return new CharacterOffer(character, null, place, protectionSeconds);
    }

    public static CharacterOffer Refused(string code)
    {
        ArgumentException.ThrowIfNullOrEmpty(code);
        return new CharacterOffer(null, code);
    }

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>L'offerta letta dai byte, o <c>null</c> se non si legge (il client la scarta).</summary>
    public static CharacterOffer? FromBytes(byte[]? data) => NetMessage.Read<CharacterOffer>(TypeId, data, NetMessage.MaxCharacterLength);
}
