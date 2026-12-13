using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 (ARCHITETTURA §11.2, «Aspetto»): ogni <c>visual</c> citato nelle definizioni ha la sua
/// scena <c>res://scenes/visual/&lt;visual&gt;.tscn</c>, e ogni <c>vfx</c> la sua in
/// <c>res://scenes/vfx/</c>. Un errore nomina la definizione e la scena mancante.
/// </summary>
public static class ContentVisualsCheck
{
    public static IReadOnlyList<string> Run(string dataDirectory)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource(dataDirectory));
        if (!content.IsSuccess)
        {
            failures.Add($"i dati di {dataDirectory} hanno {content.Errors.Count} errori: {content.Errors[0]}");
            return failures;
        }

        failures.AddRange(MissingScenes(content.Value.VisualReferences));
        failures.AddRange(
            from piece in content.Value.Pieces.All
            where piece.Model is not null && !ResourceLoader.Exists($"res://asset/modelli/{piece.Model}.bbmodel")
            select $"pezzi.json · {piece.Id.Value}: manca il modello {piece.Model}.bbmodel");

        // Il controllo stesso: una scena che non c'è va trovata, con la definizione che la cita.
        var probe = MissingScenes([new VisualReference("specie.json", "prova_mancante", VisualKind.Vfx, "scena_inesistente")]);
        if (probe.Count != 1 || !probe[0].Contains("prova_mancante", StringComparison.Ordinal)
            || !probe[0].Contains("res://scenes/vfx/scena_inesistente.tscn", StringComparison.Ordinal))
        {
            failures.Add("il controllo delle scene d'aspetto non trova una scena mancante");
        }

        return failures;
    }

    public static IReadOnlyList<string> MissingScenes(IEnumerable<VisualReference> references) =>
        references
            .Select(reference => (Reference: reference, Path: ScenePath(reference)))
            .Where(item => !ResourceLoader.Exists(item.Path))
            .Select(item => $"{item.Reference.File} · {item.Reference.EntryId}: manca la scena {item.Path}")
            .ToList();

    private static string ScenePath(VisualReference reference) => reference.Kind switch
    {
        VisualKind.Vfx => $"res://scenes/vfx/{reference.Name}.tscn",
        _ => $"res://scenes/visual/{reference.Name}.tscn",
    };
}
