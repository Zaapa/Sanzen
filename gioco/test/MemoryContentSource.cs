using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Loading;

namespace Sanzen.Tests;

/// <summary>Sorgente dei dati in memoria, per le prove di livello 2 con dati sbagliati.</summary>
public sealed class MemoryContentSource(IReadOnlyDictionary<string, string> files) : IContentSource
{
    // I file dei dati che non sono definizioni, e i pezzi, i mercanti, le tipologie delle stanze e le strutture: senza, i luoghi del gioco
    // avrebbero solo errori (SNZ-108, SNZ-30, SNZ-168, SNZ-27). Le strutture costano oggetti e hanno un job (SNZ-26): vengono anche quelli.
    // Il bancone della gilda nomina il dialogo della segretaria (SNZ-368): vengono anche i dialoghi.
    private static readonly string[] OtherFiles = [ContentLoader.ParametersFile, GraphicsReader.FileName, DaylightReader.FileName, "pezzi.json", "mercanti.json", "tipologie_stanze.json", "strutture.json", "job.json", "oggetti.json", "dialoghi.json"];

    /// <summary>
    /// Ogni file del catalogo vuoto, i parametri, la grafica, la luce, i pezzi, i mercanti, le tipologie delle stanze, le strutture e i dialoghi del gioco, coi
    /// job e gli oggetti che le strutture nominano (letti da <paramref name="dataDirectory"/>), salvo i file dati.
    /// </summary>
    public static MemoryContentSource WithEmptyFiles(string dataDirectory, IReadOnlyDictionary<string, string> overrides)
    {
        var files = ContentCatalog.Standard.Files.ToDictionary(file => file.FileName, _ => "{ \"entries\": [] }");
        foreach (var name in OtherFiles)
        {
            files[name] = FileAccess.GetFileAsString($"{dataDirectory}/{name}");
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
        foreach (var name in ContentCatalog.Standard.Files.Select(file => file.FileName).Concat(OtherFiles))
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
