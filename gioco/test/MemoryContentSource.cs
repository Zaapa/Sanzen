using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Loading;

namespace Sanzen.Tests;

/// <summary>Sorgente dei dati in memoria, per le prove di livello 2 con dati sbagliati.</summary>
public sealed class MemoryContentSource(IReadOnlyDictionary<string, string> files) : IContentSource
{
    /// <summary>
    /// Ogni file del catalogo vuoto e i parametri del gioco (letti da <paramref name="dataDirectory"/>),
    /// salvo i file dati.
    /// </summary>
    public static MemoryContentSource WithEmptyFiles(string dataDirectory, IReadOnlyDictionary<string, string> overrides)
    {
        var files = ContentCatalog.Standard.Files.ToDictionary(file => file.FileName, _ => "{ \"entries\": [] }");
        var parameters = $"{dataDirectory}/{ContentLoader.ParametersFile}";
        if (FileAccess.FileExists(parameters))
        {
            files[ContentLoader.ParametersFile] = FileAccess.GetFileAsString(parameters);
        }

        foreach (var (name, text) in overrides)
        {
            files[name] = text;
        }

        return new MemoryContentSource(files);
    }

    /// <summary>
    /// I file veri di <paramref name="dataDirectory"/> (definizioni e parametri), salvo quelli dati: una
    /// cartella dati di prova che aggiunge un contenuto ai dati del gioco senza toccarli (T-013).
    /// </summary>
    public static MemoryContentSource FromDirectory(string dataDirectory, IReadOnlyDictionary<string, string> overrides)
    {
        var files = new Dictionary<string, string>();
        foreach (var name in ContentCatalog.Standard.Files.Select(file => file.FileName).Append(ContentLoader.ParametersFile))
        {
            var path = $"{dataDirectory}/{name}";
            if (FileAccess.FileExists(path))
            {
                files[name] = FileAccess.GetFileAsString(path);
            }
        }

        foreach (var (name, text) in overrides)
        {
            files[name] = text;
        }

        return new MemoryContentSource(files);
    }

    public bool TryReadText(string fileName, [NotNullWhen(true)] out string? text) =>
        files.TryGetValue(fileName, out text);
}
