using System.Text.Json.Serialization;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client entrato (T-011): il suo personaggio (<see cref="Character"/>), oppure la richiesta di
/// crearlo (<see cref="MustCreate"/>, la prima volta in questa partita), oppure il motivo per cui la creazione
/// chiesta non è passata (<see cref="Refusal"/>, un codice da tradurre con <c>error.&lt;codice&gt;</c>).
/// </summary>
public sealed record CharacterOffer(NetCharacter? Character, string? Refusal)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 3;

    public static CharacterOffer Create { get; } = new(null, null);

    [JsonIgnore]
    public bool MustCreate => Character is null && Refusal is null;

    public static CharacterOffer Of(NetCharacter character)
    {
        ArgumentNullException.ThrowIfNull(character);
        return new CharacterOffer(character, null);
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
