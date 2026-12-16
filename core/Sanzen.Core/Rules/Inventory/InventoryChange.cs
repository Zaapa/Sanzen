namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Un cambio dell'inventario di un membro deciso dall'ospite (ARCHITETTURA §6.5): una pila tolta da un posto
/// (<paramref name="TakenFrom"/>, per ciò che ha lasciato a terra o dato), una pila aggiunta (raccolta o
/// ricevuta), o, con tutti e due i posti, una pila spostata nella griglia (SNZ-198). L'ospite li numera da 1, senza salti, per ogni
/// membro; il client li applica in ordine.
/// </summary>
/// <param name="Number">Il numero d'ordine, per quel membro.</param>
/// <param name="TakenFrom">Il posto da cui si toglie; <c>null</c> se la pila si aggiunge.</param>
/// <param name="Pile">Che cosa e quanto.</param>
/// <param name="PutAt">Con <paramref name="TakenFrom"/>, il posto in cui la pila si sposta (<see cref="ItemRules.Arrange"/>); se no <c>null</c>.</param>
public sealed record InventoryChange(int Number, int? TakenFrom, ItemPile Pile, int? PutAt = null);
