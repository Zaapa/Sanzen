using System.Text.RegularExpressions;

namespace Sanzen.Core.Tests.Architecture;

/// <summary>
/// La tabella dei confini dei moduli di <c>Sanzen.Core</c> (ARCHITETTURA §11.4), controllata sul
/// testo dei sorgenti: per ogni file, il modulo è la sua cartella; ogni <c>using</c> e ogni nome
/// qualificato <c>Sanzen.Core.…</c> nomina un modulo, che deve essere ammesso dalla tabella.
/// </summary>
public static partial class ModuleBoundaries
{
    private const string Root = "Sanzen.Core";

    private static readonly HashSet<string> BaseAreas = new(StringComparer.Ordinal) { "Stats", "Inventory", "Time" };

    private static readonly HashSet<string> FunctionAreas = new(StringComparer.Ordinal)
    {
        "Combat", "Ai", "Characters", "Crafting", "Economy", "Building", "World", "Dungeon", "Death", "Evolution", "Toasts", "Dialogue", "Guild",
    };

    /// <summary>Controlla un file: <paramref name="relativePath"/> è relativo a <c>core/Sanzen.Core</c>.</summary>
    public static IReadOnlyList<string> Check(string relativePath, string source)
    {
        var path = relativePath.Replace('\\', '/');
        var violations = new List<string>();
        var from = ModuleOfPath(path);
        if (from is null)
        {
            violations.Add($"{path}: la cartella non è nella tabella di ARCHITETTURA §11.4");
            return violations;
        }

        var code = StripComments(source);

        foreach (Match declaration in NamespaceDeclaration().Matches(code))
        {
            var declared = ModuleOfNamespace(declaration.Groups["name"].Value);
            if (declared != from)
            {
                violations.Add($"{path}: namespace {declaration.Groups["name"].Value} fuori dalla sua cartella ({from.Name})");
            }
        }

        foreach (Match directive in UsingDirective().Matches(code))
        {
            var target = directive.Groups["name"].Value;
            if (!IsAllowed(from, target))
            {
                violations.Add($"{path}: using {target} vietato ({from.Name} non può usare {Describe(target)})");
            }
        }

        var withoutDirectives = NamespaceDeclaration().Replace(UsingDirective().Replace(code, string.Empty), string.Empty);
        foreach (Match reference in QualifiedName().Matches(withoutDirectives))
        {
            var target = reference.Value;
            if (!IsAllowed(from, target))
            {
                violations.Add($"{path}: riferimento a {target} vietato ({from.Name} non può usare {Describe(target)})");
            }
        }

        return violations;
    }

    /// <summary>Controlla tutti i sorgenti C# di una cartella <c>core/Sanzen.Core</c>, esclusi bin e obj.</summary>
    public static IReadOnlyList<string> CheckDirectory(string coreDirectory)
    {
        var violations = new List<string>();
        foreach (var file in Directory.EnumerateFiles(coreDirectory, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(coreDirectory, file).Replace('\\', '/');
            if (relative.StartsWith("bin/", StringComparison.Ordinal) || relative.StartsWith("obj/", StringComparison.Ordinal))
            {
                continue;
            }

            violations.AddRange(Check(relative, File.ReadAllText(file)));
        }

        return violations;
    }

    private static bool IsAllowed(Module from, string targetNamespace)
    {
        var to = ModuleOfNamespace(targetNamespace);
        if (to is null)
        {
            return false;
        }

        if (to == from)
        {
            return true;
        }

        return from.Kind switch
        {
            ModuleKind.Common => false,
            ModuleKind.Data => to.Kind is ModuleKind.Common,
            ModuleKind.Events => to.Kind is ModuleKind.Common || IsDataIds(targetNamespace),
            ModuleKind.BaseArea => to.Kind is ModuleKind.Common or ModuleKind.Data or ModuleKind.Events or ModuleKind.BaseArea,
            ModuleKind.FunctionArea => to.Kind is ModuleKind.Common or ModuleKind.Data or ModuleKind.Events or ModuleKind.BaseArea
                || IsSimState(targetNamespace),
            // E i luoghi (SNZ-170): la nascita di un piano del dungeon unisce le regole e i .livello.
            ModuleKind.Sim => to.Kind is ModuleKind.Common or ModuleKind.Data or ModuleKind.Events or ModuleKind.BaseArea or ModuleKind.FunctionArea or ModuleKind.Levels,
            ModuleKind.Save => to.Kind is ModuleKind.Common or ModuleKind.Data or ModuleKind.Sim,
            ModuleKind.NetProtocol => to.Kind is ModuleKind.Common || IsDataIds(targetNamespace),
            ModuleKind.Models => to.Kind is ModuleKind.Common,

            // Gli aggiornamenti del gioco (ARCHITETTURA §12.4, A-47).
            ModuleKind.Update => to.Kind is ModuleKind.Common,

            // I pezzi e gli errori dei dati (ARCHITETTURA A-39).
            ModuleKind.Levels => to.Kind is ModuleKind.Common or ModuleKind.Data,

            // Net/Relay (ARCHITETTURA §7.2, A-27): i messaggi del relay, usati anche da relay/; non
            // usano nient'altro di Sanzen.Core.
            ModuleKind.NetRelay => false,
            _ => false,
        };
    }

    // «Events anche gli ID di Data», «Net/Protocol: gli ID di Data».
    private static bool IsDataIds(string targetNamespace) => HasPrefix(targetNamespace, $"{Root}.Data.Ids");

    // «Aree di funzione: … e i tipi di stato di Sim».
    private static bool IsSimState(string targetNamespace) => HasPrefix(targetNamespace, $"{Root}.Sim.State");

    private static bool HasPrefix(string name, string prefix) =>
        name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal);

    private static Module? ModuleOfPath(string relativePath)
    {
        var segments = relativePath.Split('/');
        if (segments.Length == 1)
        {
            return new Module(ModuleKind.Root, "radice");
        }

        return ModuleOf(segments[..^1]);
    }

    private static Module? ModuleOfNamespace(string name)
    {
        if (name == Root)
        {
            return new Module(ModuleKind.Root, "radice");
        }

        if (!name.StartsWith(Root + ".", StringComparison.Ordinal))
        {
            return null;
        }

        return ModuleOf(name[(Root.Length + 1)..].Split('.'));
    }

    private static Module? ModuleOf(string[] segments)
    {
        switch (segments[0])
        {
            case "Common": return new Module(ModuleKind.Common, "Common");
            case "Data": return new Module(ModuleKind.Data, "Data");
            case "Events": return new Module(ModuleKind.Events, "Events");
            case "Sim": return new Module(ModuleKind.Sim, "Sim");
            case "Save": return new Module(ModuleKind.Save, "Save");
            case "Levels": return new Module(ModuleKind.Levels, "Levels");
            case "Models": return new Module(ModuleKind.Models, "Models");
            case "Update": return new Module(ModuleKind.Update, "Update");
            case "Net" when segments.Length > 1 && segments[1] == "Protocol":
                return new Module(ModuleKind.NetProtocol, "Net/Protocol");
            case "Net" when segments.Length > 1 && segments[1] == "Relay":
                return new Module(ModuleKind.NetRelay, "Net/Relay");
            case "Rules" when segments.Length > 1 && BaseAreas.Contains(segments[1]):
                return new Module(ModuleKind.BaseArea, $"Rules/{segments[1]}");
            case "Rules" when segments.Length > 1 && FunctionAreas.Contains(segments[1]):
                return new Module(ModuleKind.FunctionArea, $"Rules/{segments[1]}");
            default: return null;
        }
    }

    private static string Describe(string targetNamespace) => ModuleOfNamespace(targetNamespace)?.Name ?? targetNamespace;

    private static string StripComments(string source) => Comment().Replace(source, string.Empty);

    [GeneratedRegex(@"/\*.*?\*/|//[^\n]*", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"^\s*namespace\s+(?<name>[\w.]+)\s*[;{]?", RegexOptions.Multiline)]
    private static partial Regex NamespaceDeclaration();

    [GeneratedRegex(@"^\s*(global\s+)?using\s+(static\s+)?(\w+\s*=\s*)?(?<name>Sanzen\.Core(\.\w+)*)", RegexOptions.Multiline)]
    private static partial Regex UsingDirective();

    [GeneratedRegex(@"\bSanzen\.Core(\.\w+)*")]
    private static partial Regex QualifiedName();

    private enum ModuleKind
    {
        Root,
        Common,
        Data,
        Events,
        BaseArea,
        FunctionArea,
        Sim,
        Save,
        NetProtocol,
        NetRelay,
        Levels,
        Models,
        Update,
    }

    private sealed record Module(ModuleKind Kind, string Name);
}
