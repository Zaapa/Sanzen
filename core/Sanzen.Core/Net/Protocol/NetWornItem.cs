namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Una pila indossata come viaggia (SNZ-209): il posto dell'equipaggiamento come testo, quello di <c>slot</c> in <c>oggetti.json</c>
/// (<c>"head"</c>, <c>"offhand"</c>…), e la pila. Un posto che non c'è, o un oggetto che non va in quel posto, l'ospite lo respinge.
/// </summary>
public sealed record NetWornItem(string Slot, NetItem Item);
