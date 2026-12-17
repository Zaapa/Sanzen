using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 (ARCHITETTURA §11.2, «Aspetto»): ogni <c>visual</c> citato nelle definizioni ha la sua
/// scena <c>res://scenes/visual/&lt;visual&gt;.tscn</c>, e ogni <c>vfx</c> la sua in
/// <c>res://scenes/vfx/</c>. Un errore nomina la definizione e la scena mancante. Ogni oggetto ha la sua icona e il
/// modello che nomina (SNZ-199); un oggetto senza modello è un avviso. Il <c>visual</c> di una struttura (SNZ-26) non è una scena ma
/// l'edificio che si mette sul lotto, <c>res://livelli/edifici/&lt;visual&gt;.livello</c>: che stia nei lotti lo controlla Core.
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

        // SNZ-199: il modello di un oggetto c'è, e ogni oggetto ha la sua icona; senza modello l'icona è quella di ripiego.
        failures.AddRange(
            from item in content.Value.Items.All
            where item.Model is not null && !ResourceLoader.Exists($"res://asset/modelli/{item.Model}.bbmodel")
            select $"oggetti.json · {item.Id.Value}: manca il modello {item.Model}.bbmodel");
        failures.AddRange(
            from item in content.Value.Items.All
            where !ResourceLoader.Exists(ItemIcon.PathOf(item.Id))
            select $"oggetti.json · {item.Id.Value}: manca l'icona {ItemIcon.PathOf(item.Id)} (strumenti/icone)");
        foreach (var item in content.Value.Items.All.Where(item => item.Model is null))
        {
            GD.Print($"[test-game] avviso: oggetti.json · {item.Id.Value}: senza modello, ha l'icona di ripiego");
        }

        // Il controllo stesso: una scena che non c'è va trovata, con la definizione che la cita.
        var probe = MissingScenes([new VisualReference("specie.json", "prova_mancante", VisualKind.Vfx, "scena_inesistente")]);
        if (probe.Count != 1 || !probe[0].Contains("prova_mancante", StringComparison.Ordinal)
            || !probe[0].Contains("res://scenes/vfx/scena_inesistente.tscn", StringComparison.Ordinal))
        {
            failures.Add("il controllo delle scene d'aspetto non trova una scena mancante");
        }

        return failures;
    }

    private const string StructuresFile = "strutture.json";

    public static IReadOnlyList<string> MissingScenes(IEnumerable<VisualReference> references) =>
        references
            .Select(reference => (Reference: reference, Path: ScenePath(reference)))
            .Where(item => item.Reference.File == StructuresFile ? !Godot.FileAccess.FileExists(item.Path) : !ResourceLoader.Exists(item.Path))
            .Select(item => $"{item.Reference.File} · {item.Reference.EntryId}: manca la scena {item.Path}")
            .ToList();

    private static string ScenePath(VisualReference reference) => reference.Kind switch
    {
        _ when reference.File == StructuresFile => $"res://livelli/edifici/{reference.Name}.livello",
        VisualKind.Vfx => $"res://scenes/vfx/{reference.Name}.tscn",
        _ => $"res://scenes/visual/{reference.Name}.tscn",
    };
}
