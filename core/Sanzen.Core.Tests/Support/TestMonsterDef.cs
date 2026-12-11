using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Specie di prova con un bottino: ogni voce cita un oggetto (riferimento al registro degli oggetti)
/// e ha una probabilità fra 0 e 1.
/// </summary>
public sealed record TestMonsterDef(SpeciesId Id, string Visual, IReadOnlyList<TestLootDef> Loot) : IContentDef<SpeciesId>
{
    public void Validate(ValidationScope scope)
    {
        for (var index = 0; index < Loot.Count; index++)
        {
            scope.RequireReference(Loot[index].ItemId, $"loot[{index}].itemId");
            scope.RequireProbability(Loot[index].Chance, $"loot[{index}].chance");
        }
    }
}
