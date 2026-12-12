namespace Sanzen.Core.Data.Parameters;

/// <summary>L'inventario del personaggio (<c>inventory</c> in <c>parametri.json</c>, T-015).</summary>
/// <param name="Slots">Quanti posti ha l'inventario di un personaggio; maggiore di 0.</param>
/// <param name="MaxStack">Quanti oggetti uguali e impilabili stanno in un posto; maggiore di 0.</param>
/// <param name="GiveDistance">Entro quale distanza, in metri del mondo, si dà un oggetto a un compagno; maggiore di 0.</param>
/// <param name="PickUpDistance">Entro quale distanza, in metri del mondo, si raccoglie un oggetto da terra; maggiore di 0.</param>
public sealed record InventoryParameters(int Slots, int MaxStack, double GiveDistance, double PickUpDistance);
