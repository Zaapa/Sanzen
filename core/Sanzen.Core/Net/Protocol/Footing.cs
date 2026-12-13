namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Ciò che l'ospite vede nel suo mondo attorno a uno stato mandato da un client (SNZ-110): lo misura la fisica di Godot,
/// e <see cref="MoveAuthority"/> lo giudica.
/// </summary>
/// <param name="IsSupported">C'è un pavimento, o una rampa, subito sotto i piedi.</param>
/// <param name="CrossesFloor">Fra l'ultima posizione buona e questa c'è di mezzo un solaio.</param>
/// <param name="FitsStanding">Lì un corpo in piedi ci sta (SNZ-112): sotto un ostacolo basso no.</param>
public readonly record struct Footing(bool IsSupported, bool CrossesFloor, bool FitsStanding = true);
