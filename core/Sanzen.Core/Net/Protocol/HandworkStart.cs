namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-275, MINIGIOCO_FABBRO §6, passo 1): il suo personaggio comincia il lavoro a mano della ricetta
/// <paramref name="RecipeId"/>. L'ospite controlla job, portata, materiali, il deposito e che la struttura sia libera, e risponde con
/// <see cref="HandworkAnswer"/>: col seme della sequenza, o col no. Niente si toglie ancora.
/// </summary>
/// <param name="RecipeId">La ricetta, come in <c>ricette.json</c>.</param>
public sealed record HandworkStart(string RecipeId)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 32;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge o non nomina una ricetta (l'ospite risponde di no).</summary>
    public static HandworkStart? FromBytes(byte[]? data) =>
        NetMessage.Read<HandworkStart>(TypeId, data) is { RecipeId.Length: > 0 } request ? request : null;
}
