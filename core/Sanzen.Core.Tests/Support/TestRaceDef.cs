using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Tests.Support;

/// <summary>Razza di prova con un valore (la vita), per vedere che il salvataggio non ne porta una copia.</summary>
public sealed record TestRaceDef(RaceId Id, int MaxHealth) : IContentDef<RaceId>;
