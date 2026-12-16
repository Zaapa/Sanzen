namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Ciò che l'ospite vede nel suo mondo attorno a uno stato mandato da un client (SNZ-110): lo misura la fisica di Godot,
/// e <see cref="MoveAuthority"/> lo giudica.
/// </summary>
/// <param name="IsSupported">C'è un pavimento, o una rampa, subito sotto i piedi.</param>
/// <param name="CrossesFloor">Fra l'ultima posizione buona e questa c'è di mezzo un solaio.</param>
/// <param name="FitsStanding">Lì un corpo in piedi ci sta (SNZ-112): sotto un ostacolo basso no.</param>
/// <param name="FloorBefore">La quota del pavimento sotto l'ultima posizione buona (SNZ-118), o <c>null</c> se non ce n'è vicino.</param>
/// <param name="Floor">E quella sotto questa.</param>
/// <param name="FitsBody">Il corpo, nella posa che il client dice, non è dentro un muro, un'anta o una lastra, né ci passa in mezzo fra l'ultima
/// posizione buona e questa (SNZ-127): vale per ogni posa, anche per chi si dice accovacciato, in scivolata, in salto o in dash.</param>
public readonly record struct Footing(bool IsSupported, bool CrossesFloor, bool FitsStanding = true, float? FloorBefore = null, float? Floor = null, bool FitsBody = true);
