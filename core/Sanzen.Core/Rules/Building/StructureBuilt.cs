namespace Sanzen.Core.Rules.Building;

/// <summary>
/// Che cosa ha fatto una costruzione (SNZ-26): la struttura sul suo lotto e le pile pagate, posto per posto e nell'ordine in cui si
/// sono tolte. Chi decide per un membro (l'ospite) ripete nel registro del membro le stesse mosse, nello stesso ordine.
/// </summary>
public sealed record StructureBuilt(BuiltStructure Built, IReadOnlyList<PaidPile> Paid);
