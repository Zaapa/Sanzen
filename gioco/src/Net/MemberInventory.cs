using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Net;

/// <summary>
/// Sull'ospite, l'inventario di un membro in partita: una copia da cambiare e poi tenere con
/// <see cref="IMemberCharacters.Store"/>, e il registro dei cambi che il client non ha ancora applicato.
/// </summary>
public sealed record MemberInventory(SessionSeat Seat, CharacterInventory Inventory, InventoryLedger Ledger);
