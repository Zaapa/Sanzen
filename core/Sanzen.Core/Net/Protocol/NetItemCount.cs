namespace Sanzen.Core.Net.Protocol;

/// <summary>Quanti oggetti <paramref name="ItemId"/>, in viaggio (SNZ-254): l'ID dell'oggetto come testo e la quantità.</summary>
public sealed record NetItemCount(string ItemId, int Quantity);
