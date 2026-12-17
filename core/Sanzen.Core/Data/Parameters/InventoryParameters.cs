namespace Sanzen.Core.Data.Parameters;

/// <summary>L'inventario del personaggio (<c>inventory</c> in <c>parametri.json</c>, T-015, SNZ-198).</summary>
/// <param name="Width">Quante colonne ha la griglia dell'inventario di un personaggio; maggiore di 0.</param>
/// <param name="Height">Quante righe ha la griglia dell'inventario di un personaggio; maggiore di 0.</param>
/// <param name="GiveDistance">Entro quale distanza, in metri del mondo, si dà un oggetto a un compagno; maggiore di 0.</param>
/// <param name="PickUpDistance">Entro quale distanza, in metri del mondo, si raccoglie un oggetto da terra; maggiore di 0.</param>
/// <param name="Grades">Quanto aggiunge il grado di un oggetto, per tipo (SNZ-272).</param>
/// <remarks>Quanti oggetti stanno in una pila lo dice ogni oggetto, col suo <c>maxStack</c> in <c>oggetti.json</c> (SNZ-198).</remarks>
public sealed record InventoryParameters(int Width, int Height, double GiveDistance, double PickUpDistance, ItemGradeParameters Grades);
