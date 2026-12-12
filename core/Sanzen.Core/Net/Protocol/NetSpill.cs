namespace Sanzen.Core.Net.Protocol;

/// <summary>Nel rapporto del client: quanti oggetti del cambio <paramref name="Number"/> dell'ospite non gli sono entrati nell'inventario.</summary>
public sealed record NetSpill(int Number, int Quantity);
