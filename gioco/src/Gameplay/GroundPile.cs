using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>Una pila a terra: il numero dell'entità nel mondo, uguale per tutti, e che cosa c'è.</summary>
public sealed record GroundPile(int Id, ItemPile Pile);
