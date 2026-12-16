using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Gameplay.Enemies;

/// <summary>Un giocatore che combatte, col suo corpo come si vede qui e ciò che serve a sapere quanto rumore fa (SNZ-21).</summary>
/// <param name="Fighter">Il suo combattente.</param>
/// <param name="Body">Il suo corpo.</param>
/// <param name="IsLow">Se è accovacciato.</param>
/// <param name="Impulse">Lo slancio che sta facendo.</param>
/// <param name="IsAirborne">Se è in aria.</param>
public readonly record struct FighterBody(Combatant Fighter, Node3D Body, bool IsLow, ImpulseKind Impulse, bool IsAirborne);
