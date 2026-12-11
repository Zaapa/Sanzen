using System.Collections.Generic;
using Sanzen.Gameplay;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Tests;

/// <summary>
/// I compagni finti delle prove di T-016: al posto del mondo dicono chi c'è intorno al personaggio, e la prova
/// li sposta vicino o lontano per vedere «Dai» accendersi e spegnersi.
/// </summary>
public sealed class FakeCompanions : ICompanionLocator
{
    public CoreVector3 Giver { get; set; } = CoreVector3.Zero;

    public List<Companion> Companions { get; } = [];

    public CompanionsAround Around() => new(Giver, [.. Companions]);
}
