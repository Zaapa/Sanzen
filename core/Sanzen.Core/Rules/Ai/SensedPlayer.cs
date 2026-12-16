using System.Numerics;

namespace Sanzen.Core.Rules.Ai;

/// <summary>Un giocatore vivo nello stesso luogo di un nemico (SNZ-21), come lo misura il gioco.</summary>
/// <param name="Id">Il suo combattente.</param>
/// <param name="Position">Dove sta, in metri.</param>
/// <param name="IsInClearView">Se fra gli occhi del nemico e lui non c'è un muro.</param>
public readonly record struct SensedPlayer(Guid Id, Vector3 Position, bool IsInClearView);
