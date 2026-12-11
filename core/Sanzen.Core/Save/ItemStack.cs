using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Una pila di oggetti (ARCHITETTURA §8.2): l'identità dell'istanza (serve ai conflitti di raccolta),
/// l'ID dell'oggetto e la quantità.
/// </summary>
public sealed record ItemStack(Guid ItemInstanceId, ItemId ItemId, int Quantity);
