namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-27): il suo personaggio lavora la ricetta <paramref name="RecipeId"/> coi materiali del suo inventario.
/// Decide l'ospite, con <c>Rules/Crafting</c> e col job che il personaggio ha nella partita: consuma, consegna (ciò che non entra a terra
/// accanto) e salva, poi manda i cambi e la risposta, <see cref="InventoryUpdate"/>, anche se è un no.
/// </summary>
/// <param name="RecipeId">La ricetta, come in <c>ricette.json</c>.</param>
public sealed record CraftRequest(string RecipeId)
{
    /// <summary>Il numero di tipo stabile del messaggio (il 20 resta agli altri rami di oggi).</summary>
    public const byte TypeId = 21;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge o non nomina una ricetta (l'ospite risponde di no).</summary>
    public static CraftRequest? FromBytes(byte[]? data) =>
        NetMessage.Read<CraftRequest>(TypeId, data) is { RecipeId.Length: > 0 } request ? request : null;
}
