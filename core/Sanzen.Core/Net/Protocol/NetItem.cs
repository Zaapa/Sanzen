namespace Sanzen.Core.Net.Protocol;

/// <summary>Una pila di oggetti in viaggio (T-011): l'identità dell'istanza, l'ID dell'oggetto come testo e la quantità.</summary>
public sealed record NetItem(Guid ItemInstanceId, string ItemId, int Quantity);
