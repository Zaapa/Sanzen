using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei luoghi costruiti dai <c>.livello</c> (SNZ-108): ogni ambiente ha la sua scena; un edificio sta in un luogo nei
/// quattro giri, con la porta libera, i muri pieni, gli arredi e la luce; un file sbagliato ferma il gioco con la schermata
/// degli errori, che dice file e riga; una scala è una rampa alta come dice il piano; se un luogo non si costruisce si torna al menu con l'avviso.
/// </summary>
public static class LevelPlaceCheck
{
    public static async Task<List<string>> Run(Node host, PackedScene mainScene, string dataDirectory)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource(dataDirectory)).Value;
        var files = LevelFiles.ReadAll();
        var library = LevelLibrary.Load(files, content);
        if (!library.IsSuccess || !files.Any(file => file.File == "edifici/casa.livello"))
        {
            return [$"luoghi: {files.Count} file letti da {LevelFiles.Directory}, {library.Errors.Count} errori"];
        }

        failures.AddRange(
            from level in library.Value.All
            where level.Kind != LevelKind.Building && !ResourceLoader.Exists(LevelPlace.SurroundingsScene(level.Surroundings))
            select $"luoghi: {level.File} vuole l'ambiente {level.Surroundings}, che non c'è");
        foreach (var degrees in new[] { 0, 90, 180, 270 })
        {
            var meadow = LevelLibrary.Load([.. files, ("prato.livello", Meadow(degrees))], content);
            failures.AddRange(meadow.IsSuccess ? await AHouseStandsThere(host, meadow.Value.PlanOf("prato"), degrees) : [$"luoghi: il prato con la casa a {degrees} gradi non si legge: {meadow.Errors[0]}"]);
        }

        failures.AddRange(await StairsAreRamps(host, library.Value.PlanOf("casa")));
        failures.AddRange(await AWrongFileStopsTheGame(host, mainScene, files));
        failures.AddRange(await APlaceThatDoesNotOpenGoesBackToTheMenu(host, mainScene, files, ("ambiente chiuso cripta", "ambiente chiuso luna")));
        failures.AddRange(await APlaceThatDoesNotOpenGoesBackToTheMenu(host, mainScene, files, ("inizio 5 1 16", "nemico 5 1 16")));
        return failures;
    }

    private static async Task<List<string>> AHouseStandsThere(Node host, LevelPlan plan, int degrees)
    {
        var place = LevelPlace.Build(plan);
        place.Position = new Vector3(-600f, 0f, 0f);
        host.AddChild(place);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);

        var failures = place.Blocks().Where(block => block.Missing() is not null).Select(block => $"luoghi: casa a {degrees} gradi, {block.Name}: {block.Missing()}").ToList();
        var space = place.GetWorld3D().DirectSpaceState;
        var door = plan.Markers.Single(marker => marker.Kind == LevelMarkerKind.Exit);
        var cells = door.Cells.ToList();
        var threshold = place.Position + new Vector3(cells.Average(cell => cell.X + 0.5f), 1.2f, cells.Average(cell => cell.Z + 0.5f));
        var outwards = door.Side switch
        {
            LevelSide.North => Vector3.Forward,
            LevelSide.West => Vector3.Left,
            LevelSide.South => Vector3.Back,
            _ => Vector3.Right,
        };

        // Dalla soglia: fuori e dentro per 3 m non c'è niente, di lato c'è il muro, sopra l'architrave.
        var aside = outwards.Cross(Vector3.Up);
        if (Hits(space, threshold, outwards * 3f) || Hits(space, threshold, outwards * -3f))
        {
            failures.Add($"luoghi: con la casa a {degrees} gradi la porta è chiusa");
        }

        if (!Hits(space, threshold, aside * 2f) || !Hits(space, threshold, aside * -2f) || !Hits(space, threshold, Vector3.Up * 2.5f))
        {
            failures.Add($"luoghi: con la casa a {degrees} gradi la porta non ha i muri attorno");
        }

        // Da dentro, tolta la porta, si incontra sempre qualcosa: muri, soffitto, pavimento.
        var middle = threshold - (outwards * 5f);
        var open = from x in new[] { -1, 0, 1 }
                   from y in new[] { -1, 0, 1 }
                   from z in new[] { -1, 0, 1 }
                   let towards = new Vector3(x, y, z)
                   where towards != Vector3.Zero && !towards.IsEqualApprox(outwards) && !Hits(space, middle, towards * 12f)
                   select towards;
        failures.AddRange(open.Select(towards => $"luoghi: da dentro la casa a {degrees} gradi si vede fuori, verso {towards}"));

        // Ogni copia sta dove dice il piano, e la torcia ha la sua luce davanti, dalla parte della stanza.
        var torch = plan.Pieces.Single(placed => placed.Piece.Id.Value == "torcia");
        var lights = place.GetChildren().OfType<FlickeringLight>().ToList();
        var ahead = lights.Count == 1 ? (lights[0].Position - new Vector3(torch.X, lights[0].Position.Y, torch.Z)).Normalized() : Vector3.Zero;
        if (lights.Count != 1 || lights[0].Flame is null || !ahead.IsEqualApprox(outwards) || !lights[0].DistanceFadeEnabled)
        {
            failures.Add($"luoghi: con la casa a {degrees} gradi ci sono {lights.Count} luci, la prima verso {ahead} e non verso la porta ({outwards})");
        }

        host.RemoveChild(place);
        place.Free();
        return failures;
    }

    // Una scala ferma corpi e camera come il suo piano inclinato, nei quattro versi; una vetrata ferma gli uni e l'altra.
    private static async Task<List<string>> StairsAreRamps(Node host, LevelPlan any)
    {
        var ramps = Enum.GetValues<LevelSide>().Select((side, index) => side is LevelSide.North or LevelSide.South
            ? new LevelRamp(20f * index, 0f, 0f, (20f * index) + 2f, 5f, 6f, side, true, true)
            : new LevelRamp(20f * index, 0f, 0f, (20f * index) + 6f, 5f, 2f, side, true, true)).ToList();
        var place = LevelPlace.Build(any with { Pieces = [], Lights = [], Ramps = ramps, Boxes = [new LevelBox(0f, 0f, 20f, 4f, 3f, 21f, true, true, false, true)] });
        place.Position = new Vector3(-600f, 0f, 0f);
        host.AddChild(place);
        await Frames(host, 2);
        var space = place.GetWorld3D().DirectSpaceState;
        var failures = new List<string>();
        foreach (var layer in new[] { ThirdPersonCamera.CameraLayer, 1u })
        {
            foreach (var ramp in ramps)
            {
                foreach (var (x, z) in from i in new[] { 0.1f, 0.5f, 0.9f } from k in new[] { 0.1f, 0.5f, 0.9f } select (Mathf.Lerp(ramp.X0, ramp.X1, i), Mathf.Lerp(ramp.Z0, ramp.Z1, k)))
                {
                    var from = place.Position + new Vector3(x, 9f, z);
                    using var ray = PhysicsRayQueryParameters3D.Create(from, from + (Vector3.Down * 12f), layer);
                    var hit = space.IntersectRay(ray);
                    if (hit.Count == 0 || Mathf.Abs(hit["position"].AsVector3().Y - ramp.HeightAt(x, z)) > 0.01f)
                    {
                        failures.Add($"luoghi: la scala verso {ramp.Up}, strato {layer}, in ({x}, {z}) non è alta {ramp.HeightAt(x, z)}");
                    }
                }
            }

            using var across = PhysicsRayQueryParameters3D.Create(place.Position + new Vector3(2f, 1f, 18f), place.Position + new Vector3(2f, 1f, 24f), layer);
            if (space.IntersectRay(across).Count == 0)
            {
                failures.Add($"luoghi: la vetrata non ferma lo strato {layer}");
            }
        }

        host.RemoveChild(place);
        place.Free();
        return failures;
    }

    private static async Task<List<string>> AWrongFileStopsTheGame(Node host, PackedScene mainScene, List<(string File, string Text)> files)
    {
        var main = mainScene.Instantiate<Main>();
        main.LevelSource = [.. files, ("prova/rotto.livello", Meadow(0).Replace("nome prato", "nome rotto", StringComparison.Ordinal).Replace("casa 4 4 0", "castello 4 4 0", StringComparison.Ordinal))];
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var text = main.GetChildren().OfType<ContentErrorsScreen>().FirstOrDefault()?.ListText;
        var failures = main.Simulation is null && text == $"prova/rotto.livello:{BuildingLine} · edifici · Edificio che non esiste (castello)" ? new List<string>()
            : [$"luoghi: un file sbagliato non ferma il gioco con la sua riga: «{text ?? "nessuna schermata"}»"];
        host.RemoveChild(main);
        main.Free();
        return failures;
    }

    private static async Task<List<string>> APlaceThatDoesNotOpenGoesBackToTheMenu(Node host, PackedScene mainScene, List<(string File, string Text)> files, (string Right, string Wrong) mistake)
    {
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        main.LevelSource = [.. files.Select(file => (file.File, file.Text.Replace(mistake.Right, mistake.Wrong, StringComparison.Ordinal)))];
        host.AddChild(main);
        await Frames(host, 2);
        main.StartTestPlay();
        await Frames(host, 8);
        var failures = new List<string>();
        var samples = main.World.GetChild(0).GetNode<StyleSamples>("StyleSamples");

        // Un luogo buono: la schermata copre mentre nasce, e poi si toglie.
        host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = StyleSamples.CampKey, Pressed = true });
        var covered = main.Loading.Covers;
        await Frames(host, 8);
        if (!covered || main.Loading.Covers || samples.Level is null)
        {
            failures.Add($"luoghi: aprendo il campo «Caricamento…» non copre ({covered}) o non si toglie ({main.Loading.Covers}), luogo {samples.Level?.Name ?? "nessuno"}");
        }

        var orphans = Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = StyleSamples.DungeonKey, Pressed = true });
        await Frames(host, 8);
        if (main.Loading.Covers || main.Menu is not { } menu || main.World.GetChildCount() != 0 || menu.Tr(menu.Notice.Text) != "La partita non si è aperta")
        {
            failures.Add($"luoghi: se un luogo non si costruisce non si torna al menu con l'avviso (schermata {main.Loading.Covers}, menu {main.Menu is not null}, scene {main.World.GetChildCount()})");
        }

        var lost = Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount) - orphans;
        if (lost > 0)
        {
            failures.Add($"luoghi: con «{mistake.Wrong}» ciò che non si apre resta in memoria: {lost} nodi");
        }

        host.RemoveChild(main);
        main.Free();
        return failures;
    }

    // Un prato 20 × 20 con la casa in mezzo; la casa è 10 × 12, quindi girata occupa 12 × 10.
    private static string Meadow(int degrees) => $"""
        sanzen-livello 1
        nome prato
        tipo regione
        ambiente aperto autunno
        dimensioni 20 2 20
        legenda
        e terreno_erba 0
        edifici
        casa 4 4 {degrees}
        strato 0
        {string.Join('\n', Enumerable.Repeat(new string('e', 20), 20))}
        marcatori
        inizio 1 1 1
        """;

    private const int BuildingLine = 9;

    private static bool Hits(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 along)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(from, from + along, ThirdPersonCamera.CameraLayer);
        return space.IntersectRay(ray).Count > 0;
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
