namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (T-011): il suo personaggio com'è ora, a ogni salvataggio del client. Vale per
/// l'inventario e l'equipaggiamento, che il client indossa e toglie da sé (T-015); il livello e l'esperienza li
/// tiene l'ospite (SNZ-92) e qui non contano. L'ospite tiene il rapporto solo se il personaggio è di quel membro e
/// non cambia nome, razza, classe o job; un rapporto che non torna si scarta in silenzio.
/// <para>Gli oggetti che l'ospite ha spostato (ARCHITETTURA §6.5) il client li sa dopo: <paramref name="Applied"/>
/// dice fin dove ha applicato i cambi dell'ospite (<see cref="InventoryUpdate"/>), e <paramref name="Spilled"/>
/// che cosa non gli è entrato.</para>
/// </summary>
public sealed record CharacterReport(NetCharacter Character, int Applied, IReadOnlyList<NetSpill> Spilled)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 5;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il rapporto letto dai byte, o <c>null</c> se non si legge (l'ospite lo scarta).</summary>
    public static CharacterReport? FromBytes(byte[]? data) => NetMessage.Read<CharacterReport>(TypeId, data, NetMessage.MaxCharacterLength);
}
