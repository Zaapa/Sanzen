namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-345): il suo personaggio vuole sbloccare il nodo <paramref name="Node"/> dell'albero di
/// <paramref name="Class"/>. Decide l'ospite, con <c>Rules/Characters/ClassTrees</c> e coi punti che il personaggio ha nella partita, mai con
/// quelli che dice il client; risponde con <see cref="ClassNodeAnswer"/>, anche se è un no, e il libro nuovo arriva con <see cref="ProgressUpdate"/>.
/// </summary>
public sealed record ClassNodeRequest(string Class, string Node)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 39;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge o non nomina classe e nodo (l'ospite risponde di no).</summary>
    public static ClassNodeRequest? FromBytes(byte[]? data) =>
        NetMessage.Read<ClassNodeRequest>(TypeId, data) is { Class.Length: > 0, Node.Length: > 0 } request ? request : null;
}
