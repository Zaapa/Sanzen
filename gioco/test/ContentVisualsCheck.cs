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
/// l'edificio che si mette sul lotto, <c>res://livelli/edifici/&lt;visual&gt;.livello</c>: che stia nei lotti lo controlla Core. Un proiettile con
/// l'aspetto di ripiego (SNZ-301, <c>standIn</c>) senza la sua scena è un avviso, se la scena del ripiego c'è.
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

        // SNZ-301: un proiettile la cui scena non c'è ancora si vede con quella di ripiego; senza nemmeno quella, è un errore.
        var standIns = content.Value.Projectiles.All.Where(projectile => projectile.StandIn is not null).ToDictionary(projectile => projectile.Id.Value, projectile => projectile.StandIn!);
        var standingIn = content.Value.VisualReferences
            .Where(reference => reference.File == ProjectilesFile && standIns.ContainsKey(reference.EntryId) && !ResourceLoader.Exists(ScenePath(reference)))
            .ToList();
        failures.AddRange(MissingScenes(content.Value.VisualReferences.Except(standingIn)));
        foreach (var reference in standingIn)
        {
            var standIn = $"res://scenes/visual/{standIns[reference.EntryId]}.tscn";
            if (ResourceLoader.Exists(standIn))
            {
                GD.Print($"[test-game] avviso: {ProjectilesFile} · {reference.EntryId}: manca la scena {ScenePath(reference)}, si vede con {standIn}");
            }
            else
            {
                failures.Add($"{ProjectilesFile} · {reference.EntryId}: mancano la scena {ScenePath(reference)} e quella di ripiego {standIn}");
            }
        }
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
    private const string ProjectilesFile = "proiettili.json";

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
