using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Sanzen.Core.Data.Loading;

namespace Sanzen.Tests;

/// <summary>Sorgente dei dati in memoria, per le prove di livello 2 con dati sbagliati.</summary>
public sealed class MemoryContentSource(IReadOnlyDictionary<string, string> files) : IContentSource
{
    /// <summary>Ogni file del catalogo vuoto, salvo quelli dati.</summary>
    public static MemoryContentSource WithEmptyFiles(IReadOnlyDictionary<string, string> overrides)
    {
        var files = ContentCatalog.Standard.Files.ToDictionary(file => file.FileName, _ => "{ \"entries\": [] }");
        foreach (var (name, text) in overrides)
        {
            files[name] = text;
        }

        return new MemoryContentSource(files);
    }

    public bool TryReadText(string fileName, [NotNullWhen(true)] out string? text) =>
        files.TryGetValue(fileName, out text);
}
