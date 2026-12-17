using System.Numerics;

namespace Sanzen.Core.Rules.Ai;

/// <summary>Un altro nemico vivo che pensa nello stesso luogo (SNZ-223): nella mischia non gli si ammassa addosso, e conta per lo svantaggio.</summary>
/// <param name="Id">Il suo combattente.</param>
/// <param name="Position">Dove sta, in metri.</param>
public readonly record struct SensedAlly(Guid Id, Vector3 Position);
