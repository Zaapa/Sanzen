using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.World;

/// <summary>Ciò che la grande cassa ha preso dal posto <paramref name="Slot"/> dello zaino (SNZ-254): la pila, con quanti ne sono usciti.</summary>
/// <param name="Slot">Il posto dello zaino.</param>
/// <param name="Pile">La pila del posto, con la quantità uscita.</param>
public sealed record DepositedPile(int Slot, ItemPile Pile);
