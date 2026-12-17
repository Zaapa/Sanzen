using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Building;

/// <summary>Un oggetto del costo che chi costruisce non ha abbastanza: quale, e quanti ne mancano.</summary>
public sealed record MissingItem(ItemId ItemId, int Quantity);
