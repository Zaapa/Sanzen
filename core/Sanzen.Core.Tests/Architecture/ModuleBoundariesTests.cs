using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Architecture;

// ARCHITETTURA §11.4: i confini dei moduli di Sanzen.Core, letti dal testo dei sorgenti.
public class ModuleBoundariesTests
{
    [Fact]
    public void CoreSources_RespectTheModuleTable()
    {
        var violations = ModuleBoundaries.CheckDirectory(RepositoryPaths.CoreSources);

        Assert.True(violations.Count == 0, "Confini di ARCHITETTURA §11.4 violati:\n" + string.Join("\n", violations));
    }

    [Fact]
    public void FunctionArea_UsingAnotherFunctionArea_IsAViolationNamingFileAndUsing()
    {
        const string source = """
            using Sanzen.Core.Rules.Economy;

            namespace Sanzen.Core.Rules.Combat;

            public sealed class Damage { }
            """;

        var violation = Assert.Single(ModuleBoundaries.Check("Rules/Combat/Damage.cs", source));

        Assert.Contains("Rules/Combat/Damage.cs", violation, StringComparison.Ordinal);
        Assert.Contains("using Sanzen.Core.Rules.Economy", violation, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Rules/Combat/Damage.cs", "Sanzen.Core.Rules.Combat", "Sanzen.Core.Rules.Stats")]
    [InlineData("Rules/Combat/Damage.cs", "Sanzen.Core.Rules.Combat", "Sanzen.Core.Sim.State")]
    [InlineData("Rules/Combat/Effects/Heal.cs", "Sanzen.Core.Rules.Combat.Effects", "Sanzen.Core.Rules.Combat")]
    [InlineData("Rules/Stats/StatBlock.cs", "Sanzen.Core.Rules.Stats", "Sanzen.Core.Rules.Inventory")]
    [InlineData("Events/PlayerKilled.cs", "Sanzen.Core.Events", "Sanzen.Core.Data.Ids")]
    [InlineData("Data/Loading/Loader.cs", "Sanzen.Core.Data.Loading", "Sanzen.Core.Data.Ids")]
    [InlineData("Sim/SimulationBuilder.cs", "Sanzen.Core.Sim", "Sanzen.Core.Rules.Economy")]
    [InlineData("Sim/DungeonFloorBirth.cs", "Sanzen.Core.Sim", "Sanzen.Core.Levels")]
    [InlineData("Save/SaveFile.cs", "Sanzen.Core.Save", "Sanzen.Core.Sim")]
    [InlineData("Net/Protocol/Join.cs", "Sanzen.Core.Net.Protocol", "Sanzen.Core.Data.Ids")]
    [InlineData("Models/Mesh.cs", "Sanzen.Core.Models", "Sanzen.Core.Common")]
    [InlineData("Levels/Level.cs", "Sanzen.Core.Levels", "Sanzen.Core.Data.Definitions")]
    [InlineData("Update/ManifestVerifier.cs", "Sanzen.Core.Update", "Sanzen.Core.Common")]
    public void AllowedDependencies_PassTheCheck(string path, string ownNamespace, string used)
    {
        Assert.Empty(ModuleBoundaries.Check(path, $"using {used};\n\nnamespace {ownNamespace};\n"));
    }

    [Theory]
    [InlineData("Common/Result.cs", "Sanzen.Core.Common", "Sanzen.Core.Data")]
    [InlineData("Data/Loading/Loader.cs", "Sanzen.Core.Data.Loading", "Sanzen.Core.Events")]
    [InlineData("Events/PlayerKilled.cs", "Sanzen.Core.Events", "Sanzen.Core.Data.Loading")]
    [InlineData("Rules/Stats/StatBlock.cs", "Sanzen.Core.Rules.Stats", "Sanzen.Core.Rules.Combat")]
    [InlineData("Rules/Stats/StatBlock.cs", "Sanzen.Core.Rules.Stats", "Sanzen.Core.Sim.State")]
    [InlineData("Rules/Combat/Damage.cs", "Sanzen.Core.Rules.Combat", "Sanzen.Core.Sim")]
    [InlineData("Sim/SimulationBuilder.cs", "Sanzen.Core.Sim", "Sanzen.Core.Save")]
    [InlineData("Save/SaveFile.cs", "Sanzen.Core.Save", "Sanzen.Core.Events")]
    [InlineData("Net/Protocol/Join.cs", "Sanzen.Core.Net.Protocol", "Sanzen.Core.Data.Registries")]
    [InlineData("Levels/Level.cs", "Sanzen.Core.Levels", "Sanzen.Core.Models")]
    [InlineData("Update/ManifestVerifier.cs", "Sanzen.Core.Update", "Sanzen.Core.Data.Parameters")]
    [InlineData("Data/Parameters/UpdateParameters.cs", "Sanzen.Core.Data.Parameters", "Sanzen.Core.Update")]
    public void ForbiddenDependencies_AreViolations(string path, string ownNamespace, string used)
    {
        var violation = Assert.Single(ModuleBoundaries.Check(path, $"using {used};\n\nnamespace {ownNamespace};\n"));

        Assert.Contains(path, violation, StringComparison.Ordinal);
        Assert.Contains($"using {used}", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void QualifiedNameOfAForbiddenModule_IsAViolation()
    {
        const string source = """
            namespace Sanzen.Core.Rules.Combat;

            public sealed class Damage
            {
                public Sanzen.Core.Rules.Economy.Price? Price { get; init; }
            }
            """;

        var violation = Assert.Single(ModuleBoundaries.Check("Rules/Combat/Damage.cs", source));

        Assert.Contains("Sanzen.Core.Rules.Economy", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void NamespaceOutsideItsFolder_IsAViolation()
    {
        var violation = Assert.Single(ModuleBoundaries.Check("Rules/Combat/Price.cs", "namespace Sanzen.Core.Rules.Economy;\n"));

        Assert.Contains("Rules/Combat/Price.cs", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void FolderOutsideTheTable_IsAViolation()
    {
        Assert.Single(ModuleBoundaries.Check("Helpers/Util.cs", "namespace Sanzen.Core.Helpers;\n"));
    }

    [Fact]
    public void Comments_AreNotDependencies()
    {
        const string source = """
            // using Sanzen.Core.Rules.Economy;
            namespace Sanzen.Core.Rules.Combat;

            /// <summary>Non usa Sanzen.Core.Rules.Economy: lo nomina soltanto.</summary>
            public sealed class Damage { }
            """;

        Assert.Empty(ModuleBoundaries.Check("Rules/Combat/Damage.cs", source));
    }
}
