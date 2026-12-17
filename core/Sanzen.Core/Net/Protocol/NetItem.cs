namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Una pila di oggetti in viaggio (T-011): l'identità dell'istanza, l'ID dell'oggetto come testo, la quantità e il grado (SNZ-272), che decide
/// l'ospite, come testo: quello del salvataggio (<c>"common"</c>, <c>"fine"</c>…). Un grado che non c'è non è una pila, per chi la riceve.
/// </summary>
public sealed record NetItem(Guid ItemInstanceId, string ItemId, int Quantity, string Grade);
