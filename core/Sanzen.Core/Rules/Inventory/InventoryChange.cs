namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Un cambio dell'inventario di un membro deciso dall'ospite (ARCHITETTURA §6.5): una pila tolta da un posto
/// (<paramref name="TakenFrom"/>, per ciò che ha lasciato a terra o dato) o una pila aggiunta (raccolta o
/// ricevuta). L'ospite li numera da 1, senza salti, per ogni membro; il client li applica in ordine.
/// </summary>
/// <param name="Number">Il numero d'ordine, per quel membro.</param>
/// <param name="TakenFrom">Il posto da cui si toglie; <c>null</c> se la pila si aggiunge.</param>
/// <param name="Pile">Che cosa e quanto.</param>
public sealed record InventoryChange(int Number, int? TakenFrom, ItemPile Pile);
