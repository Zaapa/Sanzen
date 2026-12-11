using System.Collections.Generic;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay;

/// <summary>Il personaggio di questo PC e i compagni nel suo luogo, in un momento (T-016).</summary>
/// <param name="Giver">Dove si trova il personaggio di questo PC, che dà.</param>
/// <param name="Companions">I compagni nello stesso luogo, vicini o lontani.</param>
public sealed record CompanionsAround(CoreVector3 Giver, IReadOnlyList<Companion> Companions)
{
    /// <summary>Nessun compagno: la partita da soli.</summary>
    public static CompanionsAround None { get; } = new(CoreVector3.Zero, []);
}
