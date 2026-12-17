using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.World;

/// <summary>Quanti oggetti <paramref name="ItemId"/>, in tutte le pile (SNZ-254: ciò che la grande cassa ha preso, o che non vi è entrato).</summary>
/// <param name="ItemId">L'oggetto.</param>
/// <param name="Quantity">Quanti.</param>
public sealed record ItemCount(ItemId ItemId, int Quantity);
