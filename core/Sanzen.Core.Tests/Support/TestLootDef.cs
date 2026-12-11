using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Tests.Support;

/// <summary>Voce di bottino di prova: un riferimento a un oggetto e una probabilità.</summary>
public sealed record TestLootDef(ItemId ItemId, double Chance = 1.0);
