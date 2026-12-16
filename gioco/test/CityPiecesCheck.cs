using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Il collaudo dei pezzi della città grande (SNZ-157), scritto dal tester e lanciato da strumenti/test-pezzi-citta. Nessun livello
/// del gioco li usa ancora (aspettano SNZ-143): la prova scrive in memoria un luogo di prova con tutti e venti, lo apre come
/// <c>--luogo</c> nella scena di prova e ci fa camminare il personaggio con l'input simulato. Ogni pezzo si costruisce e si vede;
/// contenimento, muri d'ala, parapetti, case, torre, bacheca, anta, palo e fontana fermano chi cammina contro di loro; sulla
/// scalinata larga e su tre rampe di strada in fila si sale camminando fino a +3; la lanterna fa la sua luce, senza ombra; la
/// fontana è la sua scena, con l'acqua che si muove. Il salto contro il parapetto e sul bordo della fontana si misura e si scrive
/// nel registro: lo giudica la lista di collaudo del livello.
/// </summary>
public static class CityPiecesCheck
{
    public const string Trial = "pezzi_citta_prova";
    private const int PhysicsFramesPerSecond = 60;

    // Quanto il mezzo del corpo deve restare lontano dalla faccia contro cui si cammina: il raggio è 0,42.
    private const float Kept = 0.3f;

    // Quanto può essere lontano dalla faccia chi si è fermato: più in là, a fermarlo è stato altro.
    private const float Near = 0.8f;

    private static readonly string[] New =
    [
        "fontana", "casa_schiera_6", "casa_schiera_7", "casa_schiera_8", "torre_guardia", "bacheca_incarichi", "insegna_gilda",
        "stendardo_gilda", "portone_gilda", "portone_gilda_anta", "scalinata_larga", "muro_ala", "rampa_strada", "muro_ala_rampa",
        "contenimento", "contenimento_cima", "parapetto", "parapetto_lungo", "parapetto_angolo", "lanterna_strada",
    ];

    // Una corsa contro un pezzo: da dove si parte, verso dove (x, z del mondo), la faccia (asse e valore) e il pezzo.
    private sealed record Lane(string Name, Vector3 From, Vector2 Way, bool AlongX, float Face, float Seconds = 2f);

    public static string LevelText()
    {
        const int width = 90, depth = 60, layers = 8;
        var cells = new Dictionary<(int X, int Layer, int Z), char>();
        for (var x = 0; x < width; x++)
        {
            for (var z = 0; z < depth; z++)
            {
                cells[(x, 0, z)] = 'e';
                if (x == 0 || z == 0 || x == width - 1 || z == depth - 1)
                {
                    for (var layer = 1; layer <= 4; layer++)
                    {
                        cells[(x, layer, z)] = 'C';
                    }
                }
            }
        }

        // Una fila di contenimento (x 25-29) e una di contenimento_cima (x 33-37), nella cella z 9: la faccia sud è a z 10.
        for (var x = 25; x <= 29; x++)
        {
            cells[(x, 1, 9)] = 'C';
        }

        for (var x = 33; x <= 37; x++)
        {
            cells[(x, 1, 9)] = 'K';
        }

        // Sotto i muri d'ala della seconda e della terza rampa di strada: una fila a +1 (z 42-47), due a +2 (z 36-41).
        foreach (var x in new[] { 25, 31 })
        {
            for (var z = 42; z <= 47; z++)
            {
                cells[(x, 1, z)] = 'C';
            }

            for (var z = 36; z <= 41; z++)
            {
                cells[(x, 1, z)] = 'C';
                cells[(x, 2, z)] = 'K';
            }
        }

        var text = new StringBuilder();
        text.AppendLine("sanzen-livello 1");
        text.AppendLine("// Scritto in memoria da gioco/test/CityPiecesCheck.cs (SNZ-157): i pezzi della città grande, in fila.");
        text.AppendLine($"nome {Trial}");
        text.AppendLine("tipo regione");
        text.AppendLine("ambiente aperto autunno");
        text.AppendLine("seme 157");
        text.AppendLine($"dimensioni {width} {layers} {depth}");
        text.AppendLine();
        text.AppendLine("legenda");
        text.AppendLine("e terreno_erba");
        text.AppendLine("C contenimento");
        text.AppendLine("K contenimento_cima");
        text.AppendLine();
        for (var layer = 0; layer < layers; layer++)
        {
            if (!cells.Keys.Any(cell => cell.Layer == layer))
            {
                continue;
            }

            text.AppendLine($"strato {layer}");
            for (var z = 0; z < depth; z++)
            {
                var row = new char[width];
                for (var x = 0; x < width; x++)
                {
                    row[x] = cells.TryGetValue((x, layer, z), out var symbol) ? symbol : '.';
                }

                text.AppendLine(new string(row));
            }

            text.AppendLine();
        }

        text.AppendLine("copie");
        foreach (var line in Copies())
        {
            text.AppendLine(line);
        }

        text.AppendLine();
        text.AppendLine("marcatori");
        text.AppendLine("inizio 45 1 15");
        return text.ToString();
    }

    private static IEnumerable<string> Copies() =>
    [
        // Fila A, a z 10: chi cammina a nord da z 14.
        "parapetto 5 0 10 0",
        "parapetto_lungo 12 0 10 0",
        // L'angolo chiude una L: un parapetto a ovest (x 17,5-18,5) e uno girato a sud (z 10,5-11,5).
        "parapetto 18 0 10 0",
        "parapetto_angolo 19 0 10 0",
        "parapetto 19 0 11 90",
        "lanterna_strada 42 0 10 0",
        "bacheca_incarichi 48 0 10 0",
        "portone_gilda_anta 54 0 10 0",
        "parapetto 60 0 10 90",
        "parapetto_lungo 70 0 10 0",
        "parapetto_lungo 72 0 10 0",
        "insegna_gilda 80 0 10 0",
        "stendardo_gilda 84 0 10 0",
        "portone_gilda 80 0 18 0",
        // Fila B, il fronte a z 30.
        "casa_schiera_6 8 0 30 0",
        "casa_schiera_7 20 0 30 0",
        "casa_schiera_8 34 0 30 0",
        "torre_guardia 50 0 30 0",
        "fontana 70 0 30 0",
        // Fila C: la scalinata larga coi due muri d'ala (piede a z 54, cima a z 48), e tre rampe di strada da 0 a +3 (z 54 → 36).
        "scalinata_larga 6.5 0 48.5 0",
        "muro_ala 5.5 0 48.5 0",
        "muro_ala 11.5 0 48.5 0",
        "rampa_strada 26.5 0 48.5 0",
        "rampa_strada 26.5 1 42.5 0",
        "rampa_strada 26.5 2 36.5 0",
        "muro_ala_rampa 25.5 0 48.5 0",
        "muro_ala_rampa 31.5 0 48.5 0",
        "muro_ala_rampa 25.5 1 42.5 0",
        "muro_ala_rampa 31.5 1 42.5 0",
        "muro_ala_rampa 25.5 2 36.5 0",
        "muro_ala_rampa 31.5 2 36.5 0",
    ];

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var files = LevelFiles.ReadAll().Append(($"prova/{Trial}.livello", LevelText())).ToList();
        var loaded = LevelLibrary.Load(files, content);
        if (!loaded.IsSuccess)
        {
            return [.. loaded.Errors.Select(error => $"il luogo di prova non si legge: {error}")];
        }

        var play = testPlayScene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = true;
        play.Levels = loaded.Value;
        play.Interactions = GameComposition.Interactions(content);
        host.AddChild(play);
        await Frames(host, 3);
        try
        {
            var trial = play.GetNode<LevelTrial>("LevelTrial");
            if (trial.Go(Trial) is { } refused)
            {
                return [$"il luogo di prova non si apre: {refused}"];
            }

            await Frames(host, 3);
            var corner = trial.Shown!.Position;
            failures.AddRange(EveryPieceIsBuilt(trial.Level!));
            failures.AddRange(TheLantern(trial.Level!));
            failures.AddRange(TheFountainScene(trial.Level!));
            failures.AddRange(await TheLanes(host, play, corner));
            failures.AddRange(await TheStairs(host, play, corner));
            failures.AddRange(await TheStreetRamps(host, play, corner));
            failures.AddRange(await OutOfTheBasin(host, play, corner));
            await TheJumps(host, play, corner);
        }
        finally
        {
            ReleaseAll();
            host.RemoveChild(play);
            play.Free();
        }

        return failures;
    }

    // Ogni pezzo nuovo è nel piano e si vede: un blocco con la mesh e i materiali, o la sua scena.
    private static List<string> EveryPieceIsBuilt(LevelPlace level)
    {
        var failures = new List<string>();
        var blocks = level.Blocks().ToList();
        foreach (var id in New)
        {
            var copies = level.Plan.Pieces.Count(placed => placed.Piece.Id.Value == id);
            if (copies == 0)
            {
                failures.Add($"{id}: non è nel piano del luogo di prova");
                continue;
            }

            var mine = blocks.Where(block => block.Piece.Id.Value == id).ToList();
            // Un modello con un locatore (la presa della luce) è una scena per copia, non un blocco.
            var scenes = level.GetChildren().OfType<Node3D>().Where(node => node is not PieceBlock && node.SceneFilePath == $"res://asset/modelli/amb_{id}.bbmodel").ToList();
            foreach (var scene in scenes)
            {
                if (scene.GetNodeOrNull<MeshInstance3D>("Mesh") is not { Mesh: { } sceneMesh } shown || sceneMesh.GetSurfaceCount() == 0 || !shown.IsVisibleInTree())
                {
                    failures.Add($"{id}: la scena della copia non ha una mesh che si vede");
                }
                else
                {
                    GD.Print($"[pezzi-città] {id}: una scena, {sceneMesh.GetSurfaceCount()} superfici, aabb {sceneMesh.GetAabb().Size}, nodi {string.Join(" ", scene.GetChildren().Select(child => $"{child.Name}:{child.GetType().Name}"))}");
                }
            }

            if (mine.Count == 0 && scenes.Count == 0)
            {
                failures.Add($"{id}: nessun blocco disegnato");
            }

            foreach (var missing in mine.Select(block => block.Missing()).OfType<string>())
            {
                failures.Add($"{id}: {missing}");
            }

            GD.Print($"[pezzi-città] {id}: {copies} copie in {mine.Count} blocchi, aabb {mine.FirstOrDefault()?.Multimesh.Mesh.GetAabb().Size}");
        }

        return failures;
    }

    // La luce della lanterna: in 42 3,25 10, #ffbd75, forza 1,6, portata 7, senza ombra; il pezzo non si disegna oltre i 18 m.
    private static List<string> TheLantern(LevelPlace level)
    {
        var failures = new List<string>();
        var lights = level.GetChildren().OfType<OmniLight3D>().Where(light => light.Position.DistanceTo(new Vector3(42f, 3.25f, 10f)) < 0.01f).ToList();
        if (lights.Count != 1)
        {
            failures.Add($"lanterna_strada: {lights.Count} luci in 42 3,25 10, invece di una");
        }

        foreach (var light in lights)
        {
            GD.Print($"[pezzi-città] lanterna_strada: luce {light.GetType().Name} forza {light.LightEnergy} portata {light.OmniRange} ombra {light.ShadowEnabled} colore {light.LightColor.ToHtml(false)} sfuma {light.DistanceFadeEnabled}");
            if (Math.Abs(light.LightEnergy - 1.6f) > 0.001f || Math.Abs(light.OmniRange - 7f) > 0.001f || light.ShadowEnabled
                || light.LightColor.ToHtml(false) != "ffbd75" || light is FlickeringLight)
            {
                failures.Add($"lanterna_strada: la luce è forza {light.LightEnergy}, portata {light.OmniRange}, ombra {light.ShadowEnabled}, colore {light.LightColor.ToHtml(false)}, {light.GetType().Name} (attesi 1,6, 7, senza ombra, ffbd75, ferma)");
            }
        }

        // Una copia che è una scena sua (il modello ha la presa della luce) smette di disegnarsi a visibleTo, come un blocco, su ogni mesh.
        var scenes = level.GetChildren().OfType<Node3D>().Where(node => node.SceneFilePath == "res://asset/modelli/amb_lanterna_strada.bbmodel").ToList();
        if (scenes.Count == 0)
        {
            failures.Add("lanterna_strada: nessuna copia come scena, il controllo di visibleTo non ha niente da guardare");
        }

        foreach (var scene in scenes)
        {
            var meshes = scene.FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>().ToList();
            foreach (var mesh in meshes)
            {
                var half = mesh.GetAabb().Size.Length() / 2f;
                if (mesh.VisibilityRangeEnd < 18f || mesh.VisibilityRangeEnd > 18f + half + 0.01f)
                {
                    failures.Add($"lanterna_strada: la mesh {mesh.Name} di una copia smette di disegnarsi a {mesh.VisibilityRangeEnd} m, non a 18 (più mezzo pezzo)");
                }
            }

            GD.Print($"[pezzi-città] lanterna_strada: copia come scena, {meshes.Count} mesh, non si disegnano oltre {string.Join(", ", meshes.Select(mesh => mesh.VisibilityRangeEnd))} m (18 più mezzo pezzo)");
        }

        foreach (var block in level.Blocks().Where(block => block.Piece.Id.Value == "lanterna_strada"))
        {
            var half = block.GetAabb().Size.Length() / 2f;
            GD.Print($"[pezzi-città] lanterna_strada: non si disegna oltre {block.VisibilityRangeEnd} m (18 più mezzo blocco, {half})");
            if (block.VisibilityRangeEnd < 18f || block.VisibilityRangeEnd > 18f + half + 0.01f)
            {
                failures.Add($"lanterna_strada: si smette di disegnarla a {block.VisibilityRangeEnd} m, non a 18 (più mezzo blocco)");
            }
        }

        return failures;
    }

    // La fontana è la scena di visual/: le sue copie stanno in un blocco, e la mesh del blocco ha la seconda superficie con l'acqua
    // del laghetto, il cui shader va col tempo; la pietra resta il materiale del modello.
    private static List<string> TheFountainScene(LevelPlace level)
    {
        var failures = new List<string>();
        var look = PieceLook.OfScene("res://scenes/visual/amb_fontana.tscn");
        var fountains = level.Blocks().Where(block => block.Piece.Id.Value == "fontana").ToList();
        if (fountains.Count != 1 || fountains[0].Copies != 1)
        {
            return [$"fontana: {fountains.Count} blocchi della fontana nel luogo, invece di uno con una copia"];
        }

        if (fountains[0].Multimesh is not { Mesh: { } mesh } || mesh != look.Mesh)
        {
            return ["fontana: il blocco non disegna la mesh della scena visual/amb_fontana"];
        }

        var placed = level.Plan.Pieces.Single(piece => piece.Piece.Id.Value == "fontana");
        var at = new Vector3(placed.X, placed.Y, placed.Z);
        GD.Print($"[pezzi-città] fontana: un blocco, copia in {at}, {mesh.GetSurfaceCount()} superfici, aabb {mesh.GetAabb().Size}, superficie 1 {mesh.SurfaceGetMaterial(1)?.ResourcePath}");
        if (at.DistanceTo(new Vector3(70f, 0f, 30f)) > 0.01f)
        {
            failures.Add($"fontana: la copia sta in {at}, non in 70 0 30");
        }

        if (mesh.GetSurfaceCount() != 2)
        {
            failures.Add($"fontana: la mesh ha {mesh.GetSurfaceCount()} superfici, non 2 (pietra e acqua)");
        }
        else if (mesh.SurfaceGetMaterial(1) is not ShaderMaterial { Shader: { } shader } water || !shader.Code.Contains("TIME", StringComparison.Ordinal)
            || water.ResourcePath != "res://asset/materiali/acqua_laghetto.tres")
        {
            failures.Add("fontana: sulla seconda superficie non c'è l'acqua del laghetto, che si muove col tempo");
        }
        else if (mesh.SurfaceGetMaterial(0) is ShaderMaterial)
        {
            failures.Add("fontana: anche la pietra ha il materiale dell'acqua");
        }

        if (fountains[0].Missing() is { } missing)
        {
            failures.Add($"fontana: {missing}");
        }

        return failures;
    }

    private static async Task<List<string>> TheLanes(Node host, TestPlay play, Vector3 corner)
    {
        var north = new Vector2(0f, -1f);
        var south = new Vector2(0f, 1f);
        var east = new Vector2(1f, 0f);
        var west = new Vector2(-1f, 0f);
        Lane[] lanes =
        [
            new("parapetto, da sud", new(5f, 0f, 13f), north, false, 10.25f),
            new("parapetto, da nord", new(5f, 0f, 7f), south, false, 9.75f),
            new("parapetto_lungo, da sud, al suo capo est", new(13.2f, 0f, 13f), north, false, 10.25f),
            new("parapetto_angolo, da nord", new(18.9f, 0f, 7f), south, false, 9.75f),
            new("parapetto_angolo, da est", new(22f, 0f, 10f), west, true, 19.25f),
            new("parapetto_angolo, da est, sulla gamba", new(22f, 0f, 10.4f), west, true, 19.25f),
            new("parapetto girato di 90 gradi, da ovest", new(57f, 0f, 10f), east, true, 59.75f),
            new("parapetto girato di 90 gradi, da est", new(63f, 0f, 10f), west, true, 60.25f),
            new("contenimento, da sud", new(27.5f, 0f, 13f), north, false, 10f),
            new("contenimento, da nord", new(27.5f, 0f, 6f), south, false, 9f),
            new("contenimento, da ovest", new(22f, 0f, 9.5f), east, true, 25f),
            new("contenimento_cima, da sud", new(35.5f, 0f, 13f), north, false, 10f),
            new("contenimento_cima, da est", new(41f, 0f, 9.5f), west, true, 38f),
            new("palo della lanterna_strada, da sud", new(42f, 0f, 13f), north, false, 10.15f),
            new("bacheca_incarichi, da sud", new(48.5f, 0f, 13f), north, false, 10.5f),
            new("portone_gilda_anta, da sud", new(54.6f, 0f, 13f), north, false, 10.125f),
            new("casa_schiera_6, dal fronte", new(8f, 0f, 34f), north, false, 30f),
            new("casa_schiera_6, dal retro", new(8f, 0f, 20f), south, false, 24.5f),
            new("casa_schiera_6, dal fianco ovest", new(2f, 0f, 27f), east, true, 5f),
            new("casa_schiera_7, dal fronte", new(20f, 0f, 34f), north, false, 30f),
            new("casa_schiera_7, dal retro", new(20f, 0f, 20f), south, false, 24.5f),
            new("casa_schiera_8, dal fronte", new(34f, 0f, 34f), north, false, 30f),
            new("casa_schiera_8, dal fianco est", new(41f, 0f, 27f), west, true, 38f),
            new("torre_guardia, dal fronte", new(50f, 0f, 34f), north, false, 30f),
            new("torre_guardia, dal retro", new(50f, 0f, 18f), south, false, 22f),
            new("torre_guardia, dal fianco ovest", new(43f, 0f, 26f), east, true, 46f),
            new("bordo della fontana, da sud", new(70f, 0f, 36f), north, false, 32.5f),
            new("bordo della fontana, da est", new(76f, 0f, 30f), west, true, 72.5f),
            new("bordo della fontana, da nord", new(70f, 0f, 24f), south, false, 27.5f),
            new("colonna della fontana, da dentro la vasca", new(70f, 0f, 31.5f), north, false, 30.625f, 2f),
            new("muro_ala della scalinata, da fuori, a ovest", new(2f, 0f, 53f), east, true, 5.25f),
            new("muro_ala_rampa, da fuori, a est", new(35f, 0f, 53f), west, true, 31.75f),
        ];

        var failures = new List<string>();
        foreach (var lane in lanes)
        {
            foreach (var run in new[] { false, true })
            {
                await PutPlayer(host, play, corner + lane.From);
                var (min, max, _) = await Walk(host, play, lane.Way, run, lane.Seconds, corner);
                var end = play.Player.GlobalPosition - corner;
                var along = lane.AlongX ? lane.Way.X : lane.Way.Y;
                var reached = along < 0f ? (lane.AlongX ? min.X : min.Z) : (lane.AlongX ? max.X : max.Z);
                var gap = along < 0f ? reached - lane.Face : lane.Face - reached;
                var how = run ? "correndo" : "camminando";
                GD.Print($"[pezzi-città] {lane.Name}, {how}: il mezzo del corpo arriva a {gap:0.000} m dalla faccia, si finisce in {end}");
                if (gap < Kept)
                {
                    failures.Add($"{lane.Name}, {how}: non ferma, il mezzo del corpo arriva a {gap:0.00} m dalla faccia (si finisce in {end})");
                }
                else if (gap > Near)
                {
                    failures.Add($"{lane.Name}, {how}: ci si ferma a {gap:0.00} m dalla faccia, prima del pezzo (si finisce in {end})");
                }
            }
        }

        // In diagonale dentro la L del parapetto_angolo: si resta dentro, a sud del braccio (10,25) e a ovest della gamba (18,75).
        foreach (var run in new[] { false, true })
        {
            await PutPlayer(host, play, corner + new Vector3(16.8f, 0f, 12.4f));
            var (min, max, end) = await Walk(host, play, new Vector2(1f, -1f), run, 2f, corner);
            GD.Print($"[pezzi-città] dentro la L del parapetto_angolo, {(run ? "correndo" : "camminando")}: z più a nord {min.Z:0.000}, x più a est {max.X:0.000}, si finisce in {end}");
            if (min.Z < 10.25f + Kept || max.X > 18.75f - Kept)
            {
                failures.Add($"parapetto_angolo: in diagonale dentro la L non ferma (z più a nord {min.Z:0.00}, x più a est {max.X:0.00})");
            }
        }

        // In diagonale contro lo spigolo smusso della vasca: nessuno entra nella vasca camminando.
        foreach (var (from, way, name) in new[]
        {
            (new Vector3(74.5f, 0f, 34.5f), new Vector2(-1f, -1f), "sud-est"),
            (new Vector3(65.5f, 0f, 25.5f), new Vector2(1f, 1f), "nord-ovest"),
        })
        {
            await PutPlayer(host, play, corner + from);
            var inside = false;
            await Walk(host, play, way, true, 3f, corner, at => inside |= Math.Abs(at.X - 70f) < 2f && Math.Abs(at.Z - 30f) < 2f && at.Y < 0.5f);
            if (inside)
            {
                failures.Add($"fontana: correndo in diagonale da {name} contro lo spigolo smusso si entra nella vasca");
            }
        }

        return failures;
    }

    // Su per la scalinata larga, camminando e correndo, fino alla cima a +3 (z 48); e dalla scala i muri d'ala fermano di lato.
    private static async Task<List<string>> TheStairs(Node host, TestPlay play, Vector3 corner)
    {
        var failures = new List<string>();
        foreach (var run in new[] { false, true })
        {
            foreach (var x in new[] { 6.5f, 9f, 10.5f })
            {
                await PutPlayer(host, play, corner + new Vector3(x, 0f, 57f));
                var top = float.NaN;
                var frame = 0;
                var (_, max, _) = await Walk(host, play, new Vector2(0f, -1f), run, 4f, corner, at =>
                {
                    frame++;
                    if (float.IsNaN(top) && at.Y > 2.9f)
                    {
                        top = frame / (float)PhysicsFramesPerSecond;
                    }
                });
                GD.Print($"[pezzi-città] scalinata_larga, x {x}, {(run ? "correndo" : "camminando")}: più in alto a {max.Y:0.000}, a +2,9 dopo {top:0.00} s");
                if (max.Y < 2.9f)
                {
                    failures.Add($"scalinata_larga: {(run ? "correndo" : "camminando")} a nord da x {x} si arriva solo a +{max.Y:0.00}, non in cima a +3");
                }
            }
        }

        // Di lato, a metà scala (z 51, +1,5): contro il muro d'ala a ovest (faccia 5,75) e a est (11,25).
        foreach (var (way, face, name) in new[] { (new Vector2(-1f, 0f), 5.75f, "ovest"), (new Vector2(1f, 0f), 11.25f, "est") })
        {
            await PutPlayer(host, play, corner + new Vector3(8.5f, 1.7f, 51f));
            var (min, max, _) = await Walk(host, play, way, true, 3f, corner);
            var gap = way.X < 0f ? min.X - face : face - max.X;
            GD.Print($"[pezzi-città] muro_ala {name}, dalla scala: il mezzo del corpo a {gap:0.000} m dalla faccia");
            if (gap < Kept)
            {
                failures.Add($"muro_ala {name}: dalla scalinata, correndo di lato, non ferma ({gap:0.00} m dalla faccia)");
            }
        }

        return failures;
    }

    // Su per tre rampe di strada in fila (0 → +1 → +2 → +3, z 54 → 36); e dalla rampa i muri d'ala fermano di lato, a ogni quota.
    private static async Task<List<string>> TheStreetRamps(Node host, TestPlay play, Vector3 corner)
    {
        var failures = new List<string>();
        foreach (var run in new[] { false, true })
        {
            foreach (var x in new[] { 26.5f, 28.5f, 30.5f })
            {
                await PutPlayer(host, play, corner + new Vector3(x, 0f, 57f));
                var (_, max, _) = await Walk(host, play, new Vector2(0f, -1f), run, 8f, corner);
                GD.Print($"[pezzi-città] rampa_strada per tre, x {x}, {(run ? "correndo" : "camminando")}: più in alto a {max.Y:0.000}");
                if (max.Y < 2.9f)
                {
                    failures.Add($"rampa_strada: {(run ? "correndo" : "camminando")} a nord da x {x} per tre moduli si arriva solo a +{max.Y:0.00}, non a +3");
                }
            }
        }

        // Di lato, su ogni modulo: contro i muri d'ala a ovest (faccia 25,75) e a est (31,25).
        foreach (var (z, ground) in new[] { (51f, 0f), (45f, 1f), (39f, 2f) })
        {
            foreach (var (way, face, name) in new[] { (new Vector2(-1f, 0f), 25.75f, "ovest"), (new Vector2(1f, 0f), 31.25f, "est") })
            {
                await PutPlayer(host, play, corner + new Vector3(28.5f, ground + 0.7f, z));
                var (min, max, _) = await Walk(host, play, way, true, 3f, corner);
                var gap = way.X < 0f ? min.X - face : face - max.X;
                GD.Print($"[pezzi-città] muro_ala_rampa {name} a +{ground}, dalla rampa: il mezzo del corpo a {gap:0.000} m dalla faccia");
                if (gap < Kept)
                {
                    failures.Add($"muro_ala_rampa {name} a +{ground}: dalla rampa, correndo di lato, non ferma ({gap:0.00} m dalla faccia)");
                }
            }
        }

        return failures;
    }

    // Il salto: contro il parapetto lungo (alto 1) e sul bordo della fontana (alto 0,625). Si misura soltanto.
    private static async Task TheJumps(Node host, TestPlay play, Vector3 corner)
    {
        foreach (var run in new[] { false, true })
        {
            foreach (var before in new[] { 0.6f, 1.0f, 1.4f, 1.8f, 2.2f, 2.6f, 3.0f, 3.4f })
            {
                await PutPlayer(host, play, corner + new Vector3(71.5f, 0f, 17f));
                var (min, max, _) = await Walk(host, play, new Vector2(0f, -1f), run, 3f, corner, null, at => at.Z < 10.25f + before);
                var over = min.Z < 9.75f;
                GD.Print($"[pezzi-città] salto contro il parapetto lungo, {(run ? "correndo" : "camminando")}, staccando a {before} m dalla faccia: {(over ? "PASSA" : "non passa")}, z più a nord {min.Z:0.000} (faccia sud 10,25, nord 9,75), più in alto {max.Y:0.000}, si finisce in {play.Player.GlobalPosition - corner}");
            }
        }

        await PutPlayer(host, play, corner + new Vector3(70f, 0f, 36f));
        var (minF, maxF, _) = await Walk(host, play, new Vector2(0f, -1f), false, 2f, corner, null, at => at.Z < 33.4f);
        GD.Print($"[pezzi-città] salto sul bordo della fontana: z più a nord {minF.Z:0.000}, più in alto {maxF.Y:0.000}, si finisce in {play.Player.GlobalPosition - corner}");
    }

    // Dalla vasca si esce: camminando il bordo ferma, saltando si torna fuori.
    private static async Task<List<string>> OutOfTheBasin(Node host, TestPlay play, Vector3 corner)
    {
        var failures = new List<string>();
        await PutPlayer(host, play, corner + new Vector3(70f, 0f, 31.2f));
        var (_, walked, _) = await Walk(host, play, new Vector2(0f, 1f), false, 2f, corner);
        if (walked.Z > 2f + 30f - Kept)
        {
            failures.Add($"fontana: da dentro la vasca, camminando a sud, il bordo non ferma (z più a sud {walked.Z:0.00})");
        }

        await PutPlayer(host, play, corner + new Vector3(70f, 0f, 30.9f));
        var (_, _, end) = await Walk(host, play, new Vector2(0f, 1f), false, 2f, corner, null, at => at.Z > 31.1f);
        GD.Print($"[pezzi-città] dalla vasca, camminando a sud: z più a sud {walked.Z:0.000}; saltando si finisce in {end}");
        if (end.Z < 32.5f + Kept || Math.Abs(end.Y) > 0.05f)
        {
            failures.Add($"fontana: da dentro la vasca, saltando verso sud, non si esce (si finisce in {end})");
        }

        return failures;
    }

    // Cammina nella direzione del mondo (x, z) con la camera girata a nord; dice il punto minimo e massimo toccati, dall'angolo.
    private static async Task<(Vector3 Min, Vector3 Max, Vector3 End)> Walk(Node host, TestPlay play, Vector2 way, bool run, float seconds, Vector3 corner, Action<Vector3>? watch = null, Func<Vector3, bool>? jumpWhen = null)
    {
        var actions = new List<string>();
        if (way.X > 0.1f)
        {
            actions.Add("move_right");
        }

        if (way.X < -0.1f)
        {
            actions.Add("move_left");
        }

        if (way.Y > 0.1f)
        {
            actions.Add("move_down");
        }

        if (way.Y < -0.1f)
        {
            actions.Add("move_up");
        }

        if (run)
        {
            actions.Add("run");
        }

        var pitch = play.Camera.LookPitch;
        var min = Vector3.One * float.PositiveInfinity;
        var max = Vector3.One * float.NegativeInfinity;
        play.Camera.SetLook(0f, pitch);
        foreach (var action in actions)
        {
            Input.ActionPress(action);
        }

        var frames = (int)(seconds * PhysicsFramesPerSecond);
        var jumped = jumpWhen is null;
        for (var frame = 0; frame < frames; frame++)
        {
            play.Camera.SetLook(0f, pitch);
            if (!jumped && jumpWhen!(play.Player.GlobalPosition - corner))
            {
                jumped = true;
                // Come JumpCheck: il tasto premuto e lasciato, nello stesso passo.
                host.GetViewport().PushInput(new InputEventAction { Action = "jump", Pressed = true });
                host.GetViewport().PushInput(new InputEventAction { Action = "jump", Pressed = false });
            }

            await PhysicsFrames(host, 1);
            var at = play.Player.GlobalPosition - corner;
            min = min.Min(at);
            max = max.Max(at);
            watch?.Invoke(at);
        }

        ReleaseAll();
        await PhysicsFrames(host, 20);
        var end = play.Player.GlobalPosition - corner;
        return (min.Min(end), max.Max(end), end);
    }

    private static void ReleaseAll()
    {
        foreach (var action in new[] { "move_left", "move_right", "move_up", "move_down", "run", "crouch", "jump", "dash" })
        {
            Input.ActionRelease(action);
        }
    }

    private static async Task PutPlayer(Node host, TestPlay play, Vector3 at)
    {
        play.Player.GlobalPosition = at;
        play.Player.Velocity = Vector3.Zero;
        await PhysicsFrames(host, 2);
        play.Player.GlobalPosition = at;
        play.Player.Velocity = Vector3.Zero;
        await PhysicsFrames(host, 10);
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task PhysicsFrames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
