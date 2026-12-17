namespace Sanzen.Core.Events;

/// <summary>
/// Qualcuno ha ripreso vita da una cura (SNZ-225: il numero sopra di lui). Lo pubblica chi decide quando un effetto <c>heal</c> rende dei punti;
/// sul client lo ricava dalla vita detta dall'ospite (<see cref="Rules.Combat.DamageNumber.HealIn"/>).
/// </summary>
/// <param name="TargetId">Chi si è curato.</param>
/// <param name="Amount">I punti resi davvero, più di 0.</param>
/// <param name="HealthLeft">La vita dopo la cura.</param>
public sealed record CombatantHealed(Guid TargetId, int Amount, int HealthLeft) : IDomainEvent;
