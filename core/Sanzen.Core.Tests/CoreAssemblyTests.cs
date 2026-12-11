namespace Sanzen.Core.Tests;

public class CoreAssemblyTests
{
    // ARCHITETTURA §4, regola 3: le regole di gioco stanno in Sanzen.Core, che non fa riferimento a Godot.
    [Fact]
    public void Core_DoesNotReferenceGodot()
    {
        var references = typeof(AssemblyMarker).Assembly.GetReferencedAssemblies();

        var godotReferences = references
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => name.StartsWith("Godot", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Empty(godotReferences);
    }
}
