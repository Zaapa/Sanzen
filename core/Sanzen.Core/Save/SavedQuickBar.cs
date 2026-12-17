using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Il rombo delle scorciatoie che un personaggio ha sistemato su questo PC (SNZ-220, <c>settings.json</c> dalla versione 5): gli
/// oggetti dei quattro posti, su, destra, giù e sinistra, con <c>null</c> per un posto vuoto. Un personaggio senza voce non l'ha
/// ancora sistemato.
/// </summary>
public sealed record SavedQuickBar(Guid CharacterId, IReadOnlyList<ItemId?> Items);
