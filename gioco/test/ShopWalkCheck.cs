using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Il collaudo delle botteghe dei mestieri (SNZ-158), scritto dal tester e lanciato da strumenti/test-botteghe. Le botteghe non
/// hanno nomi fissi: la prova le trova nel campione <c>prova/botteghe_campione</c> (con gli edifici che monta), una per ogni
/// <c>uscita</c> verso sud, e di ognuna ricava dalle scatole del luogo il vano della porta, il fronte, il banco sull'asse della
/// porta, i muri ai lati e il posto del mercante (il marcatore <c>mercante</c>, o la riga in commento del campione). Il campione
/// ha davanti solo lo sporto di 1 m: la prova lo apre così com'è e ci entra dallo sporto, poi ne scrive in memoria una copia con
/// gli stessi lotti e 14 m di strada davanti, e sulla strada, se i pezzi ci sono, la bocca dell'androne (<c>arco_androne</c>) e la
/// tettoia del dehors (<c>tettoia_dehors</c>). Lì il personaggio, con l'input simulato, entra in ogni bottega camminando e
/// correndo, va contro banco, muri, stipiti e fronte (saltando e scattando, anche in volo), sta in quattro davanti al banco (tre
/// corpi fermi al posto dei compagni), va al posto del mercante e ne esce; passa sotto l'arco e sotto la tettoia. A ogni passo
/// della fisica il corpo non deve entrare in nessuna scatola che ferma chi cammina.
/// </summary>
public static class ShopWalkCheck
{
    public const string Sample = "botteghe_campione";
    public const string Trial = "botteghe_campione_strada";
    private const int PhysicsFramesPerSecond = 60;

    // Le righe di strada aggiunte davanti allo sporto.
    private const int StreetRows = 14;

    // Quanto il mezzo del corpo deve restare lontano dalla faccia contro cui si cammina, e quanto può esserlo chi si è fermato.
    private const float Kept = 0.3f;
    private const float Near = 0.8f;

    // Di quanto il corpo può entrare in una scatola: il margine del motore e poco altro.
    private const float MostInside = 0.03f;

    // Fin dove si sale saltando, per le regole del gioco (LevelMeasures.Climb, ARCHITETTURA §7.5).
    private const float Climb = 1.05f;

    // Una bottega trovata nel luogo: tutto in metri dall'angolo; il fronte guarda a sud (+z).
    private sealed record Lot(
        string Name, float Cx, float DoorHalf, float FrontInner, float FrontOuter, float CounterBack, float CounterFront, float CounterTop,
        float CounterWest, float CounterEast, float WallWest, float WallEast, Vector2 Merchant, float SideX)
    {
        public float Street => FrontOuter + 5f;

        public float FreeHalf => ((CounterEast - CounterWest) / 2f) + 1f;

        public float[] Spots => [Cx - (FreeHalf * 0.75f), Cx - (FreeHalf * 0.25f), Cx + (FreeHalf * 0.25f), Cx + (FreeHalf * 0.75f)];

        // I punti del fronte da provare: accanto agli stipiti e a metà fra stipite e muro, dai due lati.
        public float[] Fronts => [Cx - DoorHalf - 0.6f, Cx + DoorHalf + 0.6f, (WallWest + Cx - DoorHalf) / 2f, (WallEast + Cx + DoorHalf) / 2f];
    }

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var files = LevelFiles.ReadAll();
        var sample = files.FirstOrDefault(file => file.File == $"prova/{Sample}.livello");
        if (sample.Text is null)
        {
            return [$"il campione prova/{Sample}.livello non c'è"];
        }

        var first = LevelLibrary.Load(files, content);
        if (!first.IsSuccess)
        {
            return [.. first.Errors.Select(error => $"i luoghi non si leggono: {error}")];
        }

        var doors = Exits(first.Value.PlanOf(Sample)).Select(exit => exit.X + (exit.Width / 2f)).ToList();
        var (text, arch, roof) = LevelText(sample.Text, doors, content);
        var loaded = LevelLibrary.Load(files.Append(($"prova/{Trial}.livello", text)).ToList(), content);
        if (!loaded.IsSuccess)
        {
            return [.. loaded.Errors.Select(error => $"la copia con la strada non si legge: {error}")];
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
            var radius = ((CapsuleShape3D)play.Player.GetNode<CollisionShape3D>("Collision").Shape).Radius;

            // Il campione com'è: si entra dallo sporto.
            if (trial.Go(Sample) is { } refusedSample)
            {
                return [$"il campione non si apre: {refusedSample}"];
            }

            await Frames(host, 3);
            var (lots, found) = Discover(trial.Level!.Plan, sample.Text);
            failures.AddRange(found);
            if (lots.Count == 0)
            {
                return [.. failures, "nel campione non c'è nessuna bottega con l'uscita verso sud"];
            }

            var watch = new Watch(trial.Level!.Plan, radius, failures);
            failures.AddRange(TheStaticMeasures(trial.Level!.Plan, lots));
            failures.AddRange(await FromTheEaves(host, play, trial.Shown!.Position, watch, lots));

            // La copia con la strada.
            if (trial.Go(Trial) is { } refused)
            {
                return [.. failures, $"la copia con la strada non si apre: {refused}"];
            }

            await Frames(host, 3);
            var corner = trial.Shown!.Position;
            var (copyLots, _) = Discover(trial.Level!.Plan, sample.Text);
            if (copyLots.Count != lots.Count)
            {
                failures.Add($"nella copia con la strada le botteghe sono {copyLots.Count}, nel campione {lots.Count}");
            }

            watch = new Watch(trial.Level!.Plan, radius, failures);
            foreach (var lot in copyLots)
            {
                failures.AddRange(await Entering(host, play, corner, watch, lot));
                failures.AddRange(await TheFront(host, play, corner, watch, lot));
                failures.AddRange(await TheJambs(host, play, corner, watch, lot));
                failures.AddRange(await FourAtTheCounter(host, play, trial.Shown!, corner, watch, lot, radius));
                failures.AddRange(await TheMerchant(host, play, corner, watch, lot));
                failures.AddRange(await OnTheCounter(host, play, corner, watch, lot));
            }

            if (arch is { } archAt)
            {
                failures.AddRange(await TheArch(host, play, corner, watch, archAt));
            }
            else
            {
                GD.Print("[botteghe] NOTA: arco_androne non c'è fra i pezzi, o la strada non ha posto: l'arco non si prova");
            }

            if (roof is { } roofAt)
            {
                failures.AddRange(await TheAwning(host, play, corner, watch, roofAt));
            }
            else
            {
                GD.Print("[botteghe] NOTA: tettoia_dehors non c'è fra i pezzi, o la strada non ha posto: la tettoia non si prova");
            }
        }
        finally
        {
            ReleaseAll();
            host.RemoveChild(play);
            play.Free();
        }

        return failures;
    }

    private static IEnumerable<LevelMarker> Exits(LevelPlan plan) => plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit && marker.Side == LevelSide.South);

    /// <summary>
    /// La copia del campione con la strada davanti; sulla strada, lontano dalle porte, l'arco e la tettoia, se i pezzi ci sono.
    /// I lotti restano gli stessi, cella per cella.
    /// </summary>
    private static (string Text, Vector2? Arch, Vector2? Roof) LevelText(string sample, List<float> doors, ContentDb content)
    {
        var lines = sample.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();
        int width = 0, depth = 0;
        for (var index = 0; index < lines.Count; index++)
        {
            if (lines[index].StartsWith("nome ", StringComparison.Ordinal))
            {
                lines[index] = $"nome {Trial}";
            }
            else if (lines[index].StartsWith("dimensioni ", StringComparison.Ordinal))
            {
                var parts = lines[index].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                width = int.Parse(parts[1], CultureInfo.InvariantCulture);
                depth = int.Parse(parts[3], CultureInfo.InvariantCulture);
                lines[index] = $"dimensioni {parts[1]} {parts[2]} {depth + StreetRows}";
            }
        }

        var layer = lines.IndexOf("strato 0");
        var last = layer + 1;
        while (last + 1 < lines.Count && lines[last + 1].Length > 0)
        {
            last++;
        }

        // La strada è dello stesso pezzo dell'ultima fila del campione (lo sporto).
        var street = lines[last];
        lines.InsertRange(last + 1, Enumerable.Repeat(street, StreetRows));

        // Dove mettere arco e tettoia: a 7 e a 6 m almeno da ogni porta, e a 10 m l'uno dall'altra.
        float? Free(float away, float? other)
        {
            for (var x = 8f; x <= width - 8f; x += 0.5f)
            {
                if (doors.All(door => Math.Abs(door - x) >= away) && (other is null || Math.Abs(other.Value - x) >= 10f))
                {
                    return x;
                }
            }

            return null;
        }

        var added = new List<string>();
        Vector2? arch = null, roof = null;
        if (content.Pieces.TryGet(new PieceId("arco_androne"), out _) && Free(7f, null) is { } archX)
        {
            arch = new Vector2(archX, depth + 9f);
            added.Add($"arco_androne {Format(arch.Value.X)} 0 {Format(arch.Value.Y)} 0");
        }

        if (content.Pieces.TryGet(new PieceId("tettoia_dehors"), out _) && Free(6f, arch?.X) is { } roofX)
        {
            roof = new Vector2(roofX, depth + 7f);
            added.Add($"tettoia_dehors {Format(roof.Value.X)} 0 {Format(roof.Value.Y)} 0");
        }

        lines.InsertRange(lines.IndexOf("copie") + 1, added);
        lines.Insert(1, "// Scritto in memoria da gioco/test/ShopWalkCheck.cs (SNZ-158): il campione delle botteghe con la strada davanti.");
        return (string.Join('\n', lines), arch, roof);
    }

    private static string Format(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    // Le botteghe del luogo, dalle uscite verso sud e dalle scatole che fermano.
    private static (List<Lot> Lots, List<string> Failures) Discover(LevelPlan plan, string sampleText)
    {
        var lots = new List<Lot>();
        var failures = new List<string>();
        var solid = plan.Boxes.Where(box => box.Walk).ToList();
        var commented = sampleText.Split('\n').Select(line => line.Trim())
            .Where(line => line.StartsWith("// mercante ", StringComparison.Ordinal))
            .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Select(parts => new Vector2(float.Parse(parts[2], CultureInfo.InvariantCulture) + 0.5f, float.Parse(parts[4], CultureInfo.InvariantCulture) + 0.5f))
            .ToList();
        var merchants = plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Merchant).Select(marker => new Vector2(marker.X + 0.5f, marker.Z + 0.5f)).Concat(commented).ToList();
        foreach (var exit in plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit))
        {
            var name = $"bottega con la porta in x {exit.X}-{exit.X + exit.Width}";
            if (exit.Side != LevelSide.South)
            {
                GD.Print($"[botteghe] NOTA: {name} guarda a {exit.Side}: la prova cammina solo nelle botteghe col fronte a sud");
                continue;
            }

            var cx = exit.X + (exit.Width / 2f);
            var half = exit.Width / 2f;

            // Il fronte: la scatola accanto allo stipite ovest, nella fila dell'uscita.
            var jamb = solid.Where(box => Overlaps(box, cx - half - 0.6f, cx - half - 0.4f, 0f, 2f, exit.Z + 0.1f, exit.Z + 0.9f)).ToList();
            if (jamb.Count == 0)
            {
                failures.Add($"{name}: accanto allo stipite ovest non c'è un muro");
                continue;
            }

            var (frontInner, frontOuter) = (jamb.Min(box => box.Z0), jamb.Max(box => box.Z1));

            // Il banco: la scatola bassa più vicina alla porta, sull'asse della porta, e quelle accanto con la stessa faccia.
            var axis = solid.Where(box => box.Y0 < 0.5f && box.Y1 <= Climb + 0.5f && box.X0 < cx + 0.3f && box.X1 > cx - 0.3f && box.Z1 <= frontInner - 1f).ToList();
            if (axis.Count == 0)
            {
                failures.Add($"{name}: sull'asse della porta non c'è un banco");
                continue;
            }

            var face = axis.Max(box => box.Z1);
            var row = solid.Where(box => Math.Abs(box.Z1 - face) < 0.02f && box.Y0 < 0.5f && box.Y1 <= Climb + 0.5f).OrderBy(box => box.X0).ToList();
            float west = cx, east = cx;
            bool grew;
            do
            {
                grew = false;
                foreach (var box in row.Where(box => box.X0 <= east + 0.02f && box.X1 >= west - 0.02f && (box.X0 < west || box.X1 > east)))
                {
                    (west, east, grew) = (Math.Min(west, box.X0), Math.Max(east, box.X1), true);
                }
            }
            while (grew);
            var counter = row.Where(box => box.X0 >= west - 0.02f && box.X1 <= east + 0.02f).ToList();

            // I muri ai lati, a 2 m davanti al banco: le facce alte più vicine all'asse.
            var across = solid.Where(box => box.Y1 > 3f && box.Y0 < 1f && box.Z0 < face + 2f && box.Z1 > face + 2f).ToList();
            var wallWest = across.Where(box => box.X1 <= cx).Select(box => box.X1).DefaultIfEmpty(cx - half - 4f).Max();
            var wallEast = across.Where(box => box.X0 >= cx).Select(box => box.X0).DefaultIfEmpty(cx + half + 4f).Min();
            var merchant = merchants.Where(at => at.X > wallWest && at.X < wallEast && at.Y < face).OrderBy(at => Math.Abs(at.X - cx)).Cast<Vector2?>().FirstOrDefault();
            if (merchant is null)
            {
                GD.Print($"[botteghe] NOTA: {name}: né marcatore mercante né riga in commento; si usa la cella subito dietro il banco, sull'asse della porta (pianta, §11)");
                merchant = new Vector2(MathF.Floor(cx) + 0.5f, MathF.Floor(counter.Min(box => box.Z0)) - 0.5f);
            }

            var lot = new Lot(name, cx, half, frontInner, frontOuter, counter.Min(box => box.Z0), face, counter.Max(box => box.Y1), west, east, wallWest, wallEast,
                merchant.Value, east + Math.Min(1.3f, (wallEast - east) / 2f));
            GD.Print($"[botteghe] {name}: porta {2 * half} m, fronte z {frontInner}-{frontOuter}, banco x {west}-{east}, z {lot.CounterBack}-{face}, alto {lot.CounterTop}, a {frontInner - face:0.00} m dalla porta; muri x {wallWest}-{wallEast}; mercante in {merchant.Value}");
            lots.Add(lot);
        }

        return (lots, failures);
    }

    // Le misure che non chiedono di camminare: il vano della porta libero fino a 4 m, lo spazio davanti al banco libero 4 m.
    private static List<string> TheStaticMeasures(LevelPlan plan, List<Lot> lots)
    {
        var failures = new List<string>();
        var walls = plan.Boxes.Where(box => box.Walk).ToList();
        foreach (var lot in lots)
        {
            var door = walls.Where(box => Overlaps(box, lot.Cx - lot.DoorHalf, lot.Cx + lot.DoorHalf, 0.01f, 4f, lot.FrontInner, lot.FrontOuter)).ToList();
            if (door.Count > 0)
            {
                failures.Add($"{lot.Name}: nel vano della porta ({2 * lot.DoorHalf} × 4 m) c'è una scatola che ferma: {door[0]}");
            }

            var front = walls.Where(box => Overlaps(box, lot.Cx - lot.FreeHalf, lot.Cx + lot.FreeHalf, 0.01f, 2f, lot.CounterFront + 0.01f, lot.CounterFront + 4f)).ToList();
            if (front.Count > 0)
            {
                failures.Add($"{lot.Name}: davanti al banco ({2 * lot.FreeHalf} × 4 m) c'è una scatola che ferma: {front[0]}");
            }

            var guards = plan.Guards.Count(guard => Overlaps(guard, lot.CounterWest, lot.CounterEast, 0f, lot.CounterTop + 2f, lot.CounterBack, lot.CounterFront));
            GD.Print($"[botteghe] {lot.Name}: vano della porta libero: {door.Count == 0}; {2 * lot.FreeHalf} × 4 m liberi davanti al banco: {front.Count == 0}; guardie del salto subito sopra il banco: {guards}");
        }

        return failures;
    }

    // Il campione com'è: dallo sporto (davanti al fronte) si entra e si arriva al banco, camminando e correndo.
    private static async Task<List<string>> FromTheEaves(Node host, TestPlay play, Vector3 corner, Watch watch, List<Lot> lots)
    {
        var failures = new List<string>();
        foreach (var run in new[] { false, true })
        {
            foreach (var lot in lots)
            {
                watch.Label = $"campione, {lot.Name}, dallo sporto, {Gait(run)}";
                await PutPlayer(host, play, corner + new Vector3(lot.Cx, 0f, lot.FrontOuter + 0.5f));
                var (min, _, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), run, 3f);
                failures.AddRange(Stopped(watch.Label, min.Z - lot.CounterFront, end, "dalla faccia del banco"));
            }
        }

        return failures;
    }

    // Dalla strada dritti a nord, sull'asse della porta e rasente gli stipiti: si entra e ci si ferma contro il banco.
    private static async Task<List<string>> Entering(Node host, TestPlay play, Vector3 corner, Watch watch, Lot lot)
    {
        var failures = new List<string>();
        var aside = lot.DoorHalf - 0.5f;
        foreach (var run in new[] { false, true })
        {
            foreach (var dx in new[] { 0f, -aside, aside })
            {
                watch.Label = $"{lot.Name}, dalla strada a nord da x {lot.Cx + dx}, {Gait(run)}";
                await PutPlayer(host, play, corner + new Vector3(lot.Cx + dx, 0f, lot.Street));
                var (min, _, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), run, run ? 2.5f : 3.5f);
                failures.AddRange(Stopped(watch.Label, min.Z - lot.CounterFront, end, "dalla faccia del banco"));
            }
        }

        // Saltando proprio sotto la porta (la tavola dell'insegna sta sopra): si entra lo stesso e la testa non entra nel muro.
        foreach (var dx in new[] { 0f, -aside, aside })
        {
            watch.Label = $"{lot.Name}, correndo e saltando sotto la porta da x {lot.Cx + dx}";
            await PutPlayer(host, play, corner + new Vector3(lot.Cx + dx, 0f, lot.Street));
            var (min, max, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), true, 2.5f, at => at.Z < lot.FrontOuter + 1.2f);
            GD.Print($"[botteghe] {watch.Label}: più in alto a +{max.Y:0.000}, si finisce in {end}");
            if (min.Z > lot.FrontInner - 2f)
            {
                failures.Add($"{watch.Label}: saltando sotto la porta non si entra (z più a nord {min.Z:0.00}, si finisce in {end})");
            }
        }

        // Lungo il fronte, rasente le ante aperte stese sul muro e un po' più in là: si passa davanti a tutta la bottega.
        var span = lot.WallEast - lot.WallWest + 0.8f;
        foreach (var off in new[] { 0.45f, 0.75f })
        {
            foreach (var way in new[] { 1f, -1f })
            {
                var from = way > 0f ? lot.WallWest - 0.4f : lot.WallEast + 0.4f;
                watch.Label = $"{lot.Name}, lungo il fronte a {off} m dal muro, verso {(way > 0f ? "est" : "ovest")}";
                await PutPlayer(host, play, corner + new Vector3(from, 0f, lot.FrontOuter + off));
                var (min, max, end) = await Walk(host, play, corner, watch, new Vector2(way, 0f), false, (span / 5f) + 0.1f);
                var passed = way > 0f ? max.X - from : from - min.X;
                GD.Print($"[botteghe] {watch.Label}: si va avanti di {passed:0.00} m su {span:0.00}, z fra {min.Z:0.000} e {max.Z:0.000}, si finisce in {end}");
                if (end.Y < -0.5f || (off > 0.6f && passed < span - 1.5f))
                {
                    failures.Add($"{watch.Label}: ci si ferma dopo {passed:0.00} m, davanti alla bottega (si finisce in {end})");
                }

                var (gone, endOut) = await Route(host, play, corner, watch, false, 6f, new Vector2(end.X, lot.Street), new Vector2(lot.Cx, lot.Street));
                if (!gone)
                {
                    failures.Add($"{watch.Label}: poi non ci si stacca dal fronte (si resta in {endOut})");
                }
            }
        }

        return failures;
    }

    // Il fronte: accanto agli stipiti e a metà fra stipite e muro (le finestre), da fuori e da dentro, camminando, saltando,
    // scattando a terra e in volo.
    private static async Task<List<string>> TheFront(Node host, TestPlay play, Vector3 corner, Watch watch, Lot lot)
    {
        var failures = new List<string>();
        foreach (var x in lot.Fronts)
        {
            foreach (var (move, run, jump, dash) in Moves().Where(move => Array.IndexOf(lot.Fronts, x) >= 2 || move.Move is "camminando" or "saltando e scattando in volo"))
            {
                watch.Label = $"{lot.Name}, da fuori contro il fronte in x {x}, {move}";
                await PutPlayer(host, play, corner + new Vector3(x, 0f, lot.FrontOuter + 2.5f));
                var (min, max, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), run, 1.6f, jump ? at => at.Z < lot.FrontOuter + 1.1f : null, dash ? (jump ? 8 : 1) : -1);
                failures.AddRange(Stopped(watch.Label, min.Z - lot.FrontOuter, end, "dal fronte", jump || dash));
                if (max.Y > 2.5f)
                {
                    failures.Add($"{watch.Label}: si sale a +{max.Y:0.00} contro il fronte (il tetto non si raggiunge)");
                }
            }
        }

        // Da dentro: si parte a 1,4 m dal fronte.
        foreach (var x in lot.Fronts.Skip(2))
        {
            foreach (var (move, run, jump, dash) in Moves().Where(move => move.Move is "camminando" or "saltando e scattando in volo"))
            {
                watch.Label = $"{lot.Name}, da dentro contro il fronte in x {x}, {move}";
                await PutPlayer(host, play, corner + new Vector3(x, 0f, lot.FrontInner - 1.4f));
                var (_, max, end) = await Walk(host, play, corner, watch, new Vector2(0f, 1f), run, 1.4f, jump ? at => at.Z > lot.FrontInner - 1.0f : null, dash ? (jump ? 8 : 1) : -1);
                failures.AddRange(Stopped(watch.Label, lot.FrontInner - max.Z, end, "dal fronte, da dentro", true));
            }
        }

        return failures;
    }

    // Di traverso contro gli stipiti, da fuori e da dentro, correndo; poi si deve poter entrare (o uscire) lo stesso.
    private static async Task<List<string>> TheJambs(Node host, TestPlay play, Vector3 corner, Watch watch, Lot lot)
    {
        var failures = new List<string>();
        var inFront = new Vector2(lot.Cx, lot.CounterFront + 3f);
        foreach (var side in new[] { -1f, 1f })
        {
            var x = lot.Cx + (side * (lot.DoorHalf + 2f));
            watch.Label = $"{lot.Name}, di traverso contro lo stipite {(side < 0 ? "ovest" : "est")} da fuori, correndo";
            await PutPlayer(host, play, corner + new Vector3(x, 0f, lot.FrontOuter + 3f));
            await Walk(host, play, corner, watch, new Vector2(-side, -1f), true, 2f);
            var (inside, end) = await Route(host, play, corner, watch, true, 6f, inFront);
            if (!inside)
            {
                failures.Add($"{watch.Label}: poi non si arriva dentro, davanti al banco (si resta in {end})");
            }

            watch.Label = $"{lot.Name}, di traverso contro lo stipite {(side < 0 ? "ovest" : "est")} da dentro, correndo";
            await PutPlayer(host, play, corner + new Vector3(x, 0f, lot.FrontInner - 2.5f));
            await Walk(host, play, corner, watch, new Vector2(-side, 1f), true, 2f);
            var (outside, endOut) = await Route(host, play, corner, watch, true, 6f, new Vector2(lot.Cx, lot.FrontInner - 2f), new Vector2(lot.Cx, lot.Street));
            if (!outside)
            {
                failures.Add($"{watch.Label}: poi non si esce in strada (si resta in {endOut})");
            }
        }

        return failures;
    }

    // In quattro davanti al banco: tre corpi fermi come il personaggio al posto dei compagni; si entra fino al quarto posto e si esce.
    private static async Task<List<string>> FourAtTheCounter(Node host, TestPlay play, Node3D shown, Vector3 corner, Watch watch, Lot lot, float radius)
    {
        var failures = new List<string>();
        var row = lot.CounterFront + 1.25f;
        var waypoint = new Vector2(lot.Cx, lot.CounterFront + 3.25f);
        var spots = lot.Spots;
        foreach (var mine in new[] { 0, 2 })
        {
            var others = new List<StaticBody3D>();
            for (var spot = 0; spot < spots.Length; spot++)
            {
                if (spot == mine)
                {
                    continue;
                }

                var body = new StaticBody3D { Name = $"Compagno{spot}", CollisionLayer = ThirdPersonCamera.BodiesLayer, CollisionMask = 0, Position = new Vector3(spots[spot], 0.9f, row) };
                body.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = radius, Height = 1.8f } });
                shown.AddChild(body);
                others.Add(body);
            }

            try
            {
                var target = new Vector2(spots[mine], row);
                watch.Label = $"{lot.Name}, in quattro al banco, il personaggio al posto {mine + 1}, entrando";
                await PutPlayer(host, play, corner + new Vector3(lot.Cx, 0f, lot.Street));
                var (there, end) = await Route(host, play, corner, watch, false, 9f, waypoint, target);
                GD.Print($"[botteghe] {watch.Label}: {(there ? "arrivato" : "NON arrivato")}, in {end}");
                if (!there)
                {
                    failures.Add($"{watch.Label}: non si arriva al posto {target} (si resta in {end})");
                }

                watch.Label = $"{lot.Name}, in quattro al banco, il personaggio al posto {mine + 1}, uscendo";
                var (gone, endOut) = await Route(host, play, corner, watch, true, 7f, waypoint, new Vector2(lot.Cx, lot.Street));
                if (!gone)
                {
                    failures.Add($"{watch.Label}: non si esce in strada (si resta in {endOut})");
                }
            }
            finally
            {
                foreach (var body in others)
                {
                    shown.RemoveChild(body);
                    body.Free();
                }
            }
        }

        return failures;
    }

    // Il posto del mercante: è libero (ci si sta fermi), ci si arriva da un lato del banco e se ne esce.
    private static async Task<List<string>> TheMerchant(Node host, TestPlay play, Vector3 corner, Watch watch, Lot lot)
    {
        var failures = new List<string>();
        var merchant = new Vector3(lot.Merchant.X, 0f, lot.Merchant.Y);
        var behind = lot.CounterBack - 1f;
        var before = lot.CounterFront + 2f;
        watch.Label = $"{lot.Name}, fermo al posto del mercante";
        await PutPlayer(host, play, corner + merchant);
        await PhysicsFrames(host, 60);
        var moved = play.Player.GlobalPosition - corner - merchant;
        if (moved.Length() > 0.05f)
        {
            failures.Add($"{watch.Label}: chi sta al posto del mercante è spinto via di {moved}");
        }

        watch.Label = $"{lot.Name}, dal posto del mercante in strada, correndo";
        var (gone, end) = await Route(host, play, corner, watch, true, 10f, new Vector2(lot.SideX, behind), new Vector2(lot.SideX, before), new Vector2(lot.Cx, before + 0.5f), new Vector2(lot.Cx, lot.Street));
        if (!gone)
        {
            failures.Add($"{watch.Label}: non si esce (si resta in {end})");
        }

        watch.Label = $"{lot.Name}, dalla strada al posto del mercante, camminando";
        var (there, endIn) = await Route(host, play, corner, watch, false, 14f, new Vector2(lot.Cx, before + 0.5f), new Vector2(lot.SideX, before), new Vector2(lot.SideX, behind), lot.Merchant);
        if (!there)
        {
            failures.Add($"{watch.Label}: non si arriva dietro il banco (si resta in {endIn})");
        }

        return failures;
    }

    // Il banco: lo scatto non lo attraversa; saltando ci si può salire o passare oltre se è alto al più 1,05 (le regole lo
    // permettono), e da lì si torna e si esce.
    private static async Task<List<string>> OnTheCounter(Node host, TestPlay play, Vector3 corner, Watch watch, Lot lot)
    {
        var failures = new List<string>();
        foreach (var (move, run, jump, dash) in Moves().Where(move => move.Jump || move.Dash))
        {
            watch.Label = $"{lot.Name}, contro il banco, {move}";
            await PutPlayer(host, play, corner + new Vector3(lot.Cx + 1f, 0f, lot.CounterFront + 2.5f));
            var (min, max, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), run, 1.6f, jump ? at => at.Z < lot.CounterFront + 1.0f : null, dash ? (jump ? 8 : 1) : -1);
            var onTop = end.Y > lot.CounterTop - 0.1f;
            var over = end.Z < lot.CounterBack;
            GD.Print($"[botteghe] {watch.Label}: più in alto a +{max.Y:0.000}, z più a nord {min.Z:0.000}, si finisce in {end}{(onTop ? ", SOPRA il banco" : over ? ", OLTRE il banco" : string.Empty)}");
            if (over && (!jump || lot.CounterTop > Climb))
            {
                failures.Add($"{watch.Label}: si passa dall'altra parte del banco, alto {lot.CounterTop} (si finisce in {end})");
            }

            if (max.Y > lot.CounterTop + Climb + 0.6f)
            {
                failures.Add($"{watch.Label}: si sale a +{max.Y:0.00}");
            }

            // Da dove si è finiti si torna in strada: se si è oltre il banco, dal lato.
            var way = over
                ? new[] { new Vector2(end.X, lot.CounterBack - 1f), new Vector2(lot.SideX, lot.CounterBack - 1f), new Vector2(lot.SideX, lot.CounterFront + 2f), new Vector2(lot.Cx, lot.Street) }
                : [new Vector2(lot.Cx + 1f, lot.CounterFront + 3f), new Vector2(lot.Cx, lot.Street)];
            var (gone, endOut) = await Route(host, play, corner, watch, true, 10f, way);
            if (!gone)
            {
                failures.Add($"{watch.Label}: poi non si esce in strada (si resta in {endOut})");
            }
        }

        return failures;
    }

    // L'arco dell'androne (vano largo 5 e alto 4, gambe di 1 × 1): ci si passa sotto, nei due sensi, nel mezzo e rasente le gambe,
    // anche saltando; le gambe fermano; non ci si sale.
    private static async Task<List<string>> TheArch(Node host, TestPlay play, Vector3 corner, Watch watch, Vector2 arch)
    {
        var failures = new List<string>();
        foreach (var (move, run, jump, dash) in Moves())
        {
            foreach (var x in move == "camminando" || move == "correndo" ? new[] { arch.X, arch.X - 2.05f, arch.X + 2.05f } : [arch.X])
            {
                watch.Label = $"arco_androne, a nord sotto il vano da x {x}, {move}";
                await PutPlayer(host, play, corner + new Vector3(x, 0f, arch.Y + 3.5f));
                var (min, max, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), run, 1.8f, jump ? at => at.Z < arch.Y + 1.2f : null, dash ? (jump ? 8 : 1) : -1);
                GD.Print($"[botteghe] {watch.Label}: z più a nord {min.Z:0.000}, più in alto {max.Y:0.000}, si finisce in {end}");
                if (min.Z > arch.Y - 1.5f)
                {
                    failures.Add($"{watch.Label}: sotto l'arco non si passa (z più a nord {min.Z:0.00}, si finisce in {end})");
                }
            }
        }

        foreach (var run in new[] { false, true })
        {
            watch.Label = $"arco_androne, a sud sotto il vano, {Gait(run)}";
            await PutPlayer(host, play, corner + new Vector3(arch.X, 0f, arch.Y - 3f));
            var (_, maxS, endS) = await Walk(host, play, corner, watch, new Vector2(0f, 1f), run, 1.5f);
            if (maxS.Z < arch.Y + 1.5f)
            {
                failures.Add($"{watch.Label}: sotto l'arco non si passa (z più a sud {maxS.Z:0.00}, si finisce in {endS})");
            }

            foreach (var x in new[] { arch.X - 3f, arch.X + 3f })
            {
                watch.Label = $"arco_androne, contro la gamba di x {x}, {Gait(run)} e saltando";
                await PutPlayer(host, play, corner + new Vector3(x, 0f, arch.Y + 3f));
                var (min, max, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), run, 1.5f, at => at.Z < arch.Y + 1.6f);
                failures.AddRange(Stopped(watch.Label, min.Z - (arch.Y + 0.5f), end, "dalla gamba", true));
                if (max.Y > 2.5f)
                {
                    failures.Add($"{watch.Label}: saltando si sale a +{max.Y:0.00}");
                }
            }

            watch.Label = $"arco_androne, di lato contro la gamba ovest, {Gait(run)}";
            await PutPlayer(host, play, corner + new Vector3(arch.X - 6f, 0f, arch.Y));
            var (_, maxW, endW) = await Walk(host, play, corner, watch, new Vector2(1f, 0f), run, 1.5f);
            failures.AddRange(Stopped(watch.Label, arch.X - 3.5f - maxW.X, endW, "dalla gamba ovest"));
        }

        return failures;
    }

    // La tettoia (pali di 0,25 agli spigoli, a ±2,25 in x e ±2,75 in z dal mezzo): ci si passa sotto, saltando non ci si sale, i
    // pali fermano.
    private static async Task<List<string>> TheAwning(Node host, TestPlay play, Vector3 corner, Watch watch, Vector2 roof)
    {
        var failures = new List<string>();
        foreach (var (move, run, jump, dash) in Moves())
        {
            watch.Label = $"tettoia_dehors, sotto, da sud a nord, {move}";
            await PutPlayer(host, play, corner + new Vector3(roof.X, 0f, roof.Y + 4.5f));
            var (min, max, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), run, 2.5f, jump ? at => at.Z < roof.Y : null, dash ? (jump ? 8 : 1) : -1);
            GD.Print($"[botteghe] {watch.Label}: z più a nord {min.Z:0.000}, più in alto {max.Y:0.000}, si finisce in {end}");
            if (min.Z > roof.Y - 2.9f)
            {
                failures.Add($"{watch.Label}: sotto la tettoia non si passa (z più a nord {min.Z:0.00}, si finisce in {end})");
            }

            if (max.Y > 2f)
            {
                failures.Add($"{watch.Label}: si sale a +{max.Y:0.00} sotto la tettoia");
            }
        }

        foreach (var run in new[] { false, true })
        {
            watch.Label = $"tettoia_dehors, contro il palo di sud-ovest, {Gait(run)}";
            await PutPlayer(host, play, corner + new Vector3(roof.X - 2.25f, 0f, roof.Y + 5f));
            var (min, _, end) = await Walk(host, play, corner, watch, new Vector2(0f, -1f), run, 1.5f);
            failures.AddRange(Stopped(watch.Label, min.Z - (roof.Y + 2.875f), end, "dal palo"));
        }

        return failures;
    }

    private static IEnumerable<(string Move, bool Run, bool Jump, bool Dash)> Moves() =>
    [
        ("camminando", false, false, false),
        ("correndo", true, false, false),
        ("correndo e saltando", true, true, false),
        ("con lo scatto", false, false, true),
        ("saltando e scattando in volo", true, true, true),
    ];

    private static string Gait(bool run) => run ? "correndo" : "camminando";

    // Chi va contro una faccia si ferma fra Kept e Near; con un salto o uno scatto conta solo che non ci entri.
    private static IEnumerable<string> Stopped(string label, float gap, Vector3 end, string from, bool onlyKept = false)
    {
        GD.Print($"[botteghe] {label}: il mezzo del corpo arriva a {gap:0.000} m {from}, si finisce in {end}");
        if (gap < Kept)
        {
            yield return $"{label}: non ferma, il mezzo del corpo arriva a {gap:0.00} m {from} (si finisce in {end})";
        }
        else if (!onlyKept && gap > Near)
        {
            yield return $"{label}: ci si ferma a {gap:0.00} m {from}, prima (si finisce in {end})";
        }
    }

    private static bool Overlaps(LevelBox box, float x0, float x1, float y0, float y1, float z0, float z1) =>
        box.X0 < x1 && box.X1 > x0 && box.Y0 < y1 && box.Y1 > y0 && box.Z0 < z1 && box.Z1 > z0;

    // A ogni passo della fisica: il corpo (il cilindro del raggio, dai piedi a 1,8) non entra in una scatola che ferma chi cammina.
    private sealed class Watch(LevelPlan plan, float radius, List<string> failures)
    {
        private readonly List<LevelBox> _solid = [.. plan.Boxes.Where(box => box.Walk)];
        private readonly HashSet<string> _told = [];

        public string Label { get; set; } = string.Empty;

        // Il raggio della capsula (alta 1,8, coi capi tondi) alla quota della scatola più vicina al suo mezzo.
        private float Across(LevelBox box, Vector3 at)
        {
            var low = Math.Max(box.Y0, at.Y) - at.Y;
            var high = Math.Min(box.Y1, at.Y + 1.8f) - at.Y;
            var height = Math.Clamp(0.9f, low, high);
            var fromEnd = Math.Min(height, 1.8f - height);
            if (fromEnd >= radius)
            {
                return radius;
            }

            var down = radius - fromEnd;
            return MathF.Sqrt(Math.Max((radius * radius) - (down * down), 0f));
        }

        public void Check(Vector3 at)
        {
            foreach (var box in _solid)
            {
                if (box.Y1 <= at.Y + 0.05f || box.Y0 >= at.Y + 1.75f)
                {
                    continue;
                }

                var dx = Math.Max(Math.Max(box.X0 - at.X, 0f), at.X - box.X1);
                var dz = Math.Max(Math.Max(box.Z0 - at.Z, 0f), at.Z - box.Z1);
                var inside = Across(box, at) - MathF.Sqrt((dx * dx) + (dz * dz));
                if (inside > MostInside && _told.Add(Label))
                {
                    failures.Add($"{Label}: il corpo entra di {inside:0.00} m nella scatola x {box.X0}-{box.X1}, y {box.Y0}-{box.Y1}, z {box.Z0}-{box.Z1}, in {at}");
                }
            }
        }
    }

    // Cammina nella direzione del mondo (x, z) con la camera girata a nord; dice il punto minimo e massimo toccati, dall'angolo.
    // Il salto quando jumpWhen lo dice; lo scatto al passo dashAt (contato da quando si salta, se si salta), -1 per niente.
    private static async Task<(Vector3 Min, Vector3 Max, Vector3 End)> Walk(Node host, TestPlay play, Vector3 corner, Watch watch, Vector2 way, bool run, float seconds, Func<Vector3, bool>? jumpWhen = null, int dashAt = -1)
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
        var jumpedAt = jumpWhen is null ? 0 : -1;
        for (var frame = 0; frame < frames; frame++)
        {
            play.Camera.SetLook(0f, pitch);
            if (jumpedAt < 0 && jumpWhen!(play.Player.GlobalPosition - corner))
            {
                jumpedAt = frame;
                Tap(host, "jump");
            }

            if (dashAt >= 0 && jumpedAt >= 0 && frame == jumpedAt + dashAt)
            {
                Tap(host, "dash");
            }

            await PhysicsFrames(host, 1);
            var at = play.Player.GlobalPosition - corner;
            min = min.Min(at);
            max = max.Max(at);
            watch.Check(at);
        }

        ReleaseAll();
        for (var frame = 0; frame < 20; frame++)
        {
            await PhysicsFrames(host, 1);
            watch.Check(play.Player.GlobalPosition - corner);
        }

        var end = play.Player.GlobalPosition - corner;
        return (min.Min(end), max.Max(end), end);
    }

    // Va per i punti dati (x, z), uno dopo l'altro, come farebbe chi tiene premute le frecce verso il punto; dice se è arrivato.
    private static async Task<(bool Reached, Vector3 End)> Route(Node host, TestPlay play, Vector3 corner, Watch watch, bool run, float seconds, params Vector2[] points)
    {
        var pitch = play.Camera.LookPitch;
        var frames = (int)(seconds * PhysicsFramesPerSecond);
        var next = 0;
        for (var frame = 0; frame < frames && next < points.Length; frame++)
        {
            play.Camera.SetLook(0f, pitch);
            var at = play.Player.GlobalPosition - corner;
            var velocity = play.Player.Velocity;
            var to = points[next] - new Vector2(at.X, at.Z);
            var last = next == points.Length - 1;
            if (to.Length() < (last ? 0.35f : 0.6f))
            {
                next++;
                continue;
            }

            Press("move_right", to.X > Band(velocity.X, to.X));
            Press("move_left", -to.X > Band(-velocity.X, -to.X));
            Press("move_down", to.Y > Band(velocity.Z, to.Y));
            Press("move_up", -to.Y > Band(-velocity.Z, -to.Y));
            Press("run", run && to.Length() > 3f);
            await PhysicsFrames(host, 1);
            watch.Check(play.Player.GlobalPosition - corner);
        }

        ReleaseAll();
        for (var frame = 0; frame < 20; frame++)
        {
            await PhysicsFrames(host, 1);
            watch.Check(play.Player.GlobalPosition - corner);
        }

        var end = play.Player.GlobalPosition - corner;
        var final = points[^1] - new Vector2(end.X, end.Z);
        return (next >= points.Length || final.Length() < 0.6f, end);
    }

    // Quanto manca prima di lasciare il tasto: lo spazio per fermarsi, se si va già da quella parte.
    private static float Band(float speedToward, float distance) => 0.12f + (speedToward > 0f && distance > 0f ? speedToward * speedToward / 30f : 0f);

    private static void Press(string action, bool down)
    {
        if (down)
        {
            Input.ActionPress(action);
        }
        else
        {
            Input.ActionRelease(action);
        }
    }

    private static void Tap(Node host, string action)
    {
        host.GetViewport().PushInput(new InputEventAction { Action = action, Pressed = true });
        host.GetViewport().PushInput(new InputEventAction { Action = action, Pressed = false });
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
