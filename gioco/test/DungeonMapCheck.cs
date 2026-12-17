using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della mappa del dungeon che si scrive esplorando (SNZ-243), dalla scena principale coi dati e coi piani veri. Al piano 1 la zona
/// dell'ingresso si scrive appena si arriva, e il resto no. M estrae la pergamena: la camera va agli occhi, la pergamena col disegno sta davanti
/// al petto, si cammina al passo della mappa e né lo scatto né il salto partono; M di nuovo la ripone e la camera torna dietro. Una zona
/// segreta non si disegna finché la sua parte nascosta non è scritta. Salvata la partita, la mappa c'è; un piano che non è un piano non ne ha.
/// Scrive i disegni in <c>build/da-guardare/mappa/</c>, per la persona.
/// </summary>
public static class DungeonMapCheck
{
    private const string Tag = "mappa";
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName RunAction = "run";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"{Tag}: {failure}");
            }
        }

        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"{Tag}: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        host.AddChild(main);
        await Frames(host, 1);
        try
        {
            await Explore(host, main, Expect);
        }
        finally
        {
            Input.ActionRelease(MoveUp);
            Input.ActionRelease(RunAction);
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Explore(Node host, Main main, Action<bool, string> expect)
    {
        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-243", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 4);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.CommandConsole is not { } console
            || play.GetNodeOrNull<MatchSync>("Match")?.DungeonMap is not { } map)
        {
            expect(false, "con «Continua» la scena di prova non ha il personaggio, la console o la mappa del gruppo");
            return;
        }

        var trial = play.GetNode<LevelTrial>("LevelTrial");
        var show = trial.GetNode<DungeonMapShow>(nameof(DungeonMapShow));
        var player = play.Player;

        // Fuori dai piani la mappa non c'è: M non fa niente.
        await Physics(host, 2);
        PressMap(host);
        await Physics(host, 2);
        expect(!player.ReadsMap, "fuori dai piani M estrae la mappa");

        console.Enter("piano 1");
        var floors = trial.Floors!;
        var first = floors.Floors!.PlaceOf(1);
        var arrived = await Until(host, () => trial.Level?.Plan.Level.Name == first && trial.Arrival is { } at && player.GlobalPosition.DistanceTo(at) < 3f, 300);
        console.Close();
        expect(arrived, $"«piano 1» non porta il personaggio in {first}");
        if (!arrived || show.Here is not { } here)
        {
            expect(false, "al piano 1 la mappa non c'è");
            return;
        }

        // Arrivati, la zona dell'ingresso è scritta, e niente altro.
        var written = await Until(host, () => map.Charts.Known(here.Dungeon, DungeonFloorPlaces.Week, 1).Contains(0), 60);
        var known = map.Charts.Known(here.Dungeon, DungeonFloorPlaces.Week, 1);
        expect(written && known.Count == 1, $"al piano 1 sono scritte le zone {string.Join(' ', known)}, non solo l'ingresso (0)");
        Save(show, "01_arrivo.png");

        var pitchBefore = play.Camera.LookPitch;

        // M: la pergamena esce e si apre in mano (quando compare e quanto è aperta lo provano MapScrollOpeningTests), la camera va agli occhi e
        // guarda la mappa disegnata sulla faccia della pergamena.
        PressMap(host);
        await Physics(host, 2);
        expect(player.ReadsMap, "al piano 1 M non estrae la mappa");
        var scroll = Find<MapScroll>(player);
        var opened = await Until(host, () => scroll is { Visible: true, Openness: >= 1f }, 600);
        expect(opened, $"con la mappa in mano la pergamena non si apre: aperta per {scroll?.Openness:0.00}");
        var eyes = await Until(host, () => play.Camera.IsFirstPerson, 90);
        expect(eyes, "con la mappa in mano la camera non passa agli occhi");
        await Frames(host, 10);
        expect(MapScroll.Picture is not null && show.Painted is { } painted && Inked(painted, show.Look) > 100, "non c'è il disegno della mappa");
        expect(scroll is { ShowsPicture: true }, "il disegno della mappa non è sulla faccia della pergamena");
        if (scroll is not null)
        {
            var (center, eye) = (scroll.MapCenter, play.Camera.GlobalPosition);
            var toMap = center.Origin - eye;
            var off = Mathf.RadToDeg((-play.Camera.GlobalBasis.Z).AngleTo(toMap));
            var facing = Mathf.RadToDeg(center.Basis.Z.AngleTo(-toMap));
            GD.Print($"[test-game] la mappa dagli occhi: a {off:0} gradi dallo sguardo, a {toMap.Length():0.00} m, girata di {facing:0} gradi");
            expect(off < 15f && facing < 30f && toMap.Length() is > 0.2f and < 0.8f, $"dagli occhi la mappa non si legge: sta a {off:0} gradi dallo sguardo e a {toMap.Length():0.00} m, girata di {facing:0} gradi");
        }

        // Con la mappa si cammina alla velocità di sempre, anche col comando della corsa (la persona, 17/12/2026), e lo scatto e il salto non partono.
        var walkSpeed = player.Parameters!.MoveSpeed;
        Input.ActionPress(MoveUp);
        Input.ActionPress(RunAction);
        var fastest = 0f;
        for (var step = 0; step < 40; step++)
        {
            await Physics(host, 1);
            fastest = Mathf.Max(fastest, new Vector2(player.Velocity.X, player.Velocity.Z).Length());
        }

        Push(host, new InputEventKey { PhysicalKeycode = Key.Q, Keycode = Key.Q, Pressed = true });
        Push(host, new InputEventKey { PhysicalKeycode = Key.Space, Keycode = Key.Space, Pressed = true });
        var dashed = false;
        for (var step = 0; step < 15; step++)
        {
            await Physics(host, 1);
            dashed |= player.IsDashing || player.IsAirborne;
        }

        Input.ActionRelease(RunAction);
        Input.ActionRelease(MoveUp);
        expect(fastest >= walkSpeed * 0.95f && fastest <= walkSpeed * 1.05f, $"con la mappa in mano si va a {fastest:0.00} m/s, il passo è {walkSpeed} m/s");
        expect(!dashed, "con la mappa in mano si scatta o si salta");

        // Girando il mouse con la mappa in mano (la persona, 17/12/2026, SNZ-264) il modello non sfarfalla: a ogni fotogramma pergamena e mani
        // sono visibili e, viste dalla camera, restano dove stavano (a fermo e camminando, girando a destra, a sinistra, su e giù).
        if (scroll is not null)
        {
            await Frames(host, 3);
            foreach (var walking in new[] { false, true })
            {
                if (walking)
                {
                    Input.ActionPress(MoveUp);
                }

                var (yaw, pitch) = (play.Camera.LookYaw, play.Camera.LookPitch);
                // Si guarda a fine fotogramma, dopo la camera e il modello, come li vede lo schermo.
                var probe = new MapFrameProbe { ProcessPriority = int.MaxValue, Camera = play.Camera, Scroll = scroll };
                host.AddChild(probe);
                for (var frame = 0; frame < 120; frame++)
                {
                    play.Camera.SetLook(yaw + Mathf.DegToRad(60f * Mathf.Sin(frame * 0.15f)), pitch + Mathf.DegToRad(10f * Mathf.Sin(frame * 0.11f)));
                    await Frames(host, 1);
                }

                host.RemoveChild(probe);
                probe.Free();
                var (hidden, worst) = (probe.Hidden, probe.Worst);
                Input.ActionRelease(MoveUp);
                GD.Print($"[test-game] mappa, mouse {(walking ? "camminando" : "a fermo")}: nascosta in {hidden} fotogrammi, salto massimo {worst:0.000} m");
                expect(hidden == 0, $"girando il mouse {(walking ? "camminando" : "a fermo")} con la mappa in mano la pergamena sparisce in {hidden} fotogrammi su 120");
                expect(worst < 0.05f, $"girando il mouse {(walking ? "camminando" : "a fermo")} con la mappa in mano la pergamena salta di {worst:0.000} m da un fotogramma all'altro");
                await Frames(host, 10);
            }
        }

        // Una zona segreta non si disegna finché non è scritta la sua parte nascosta (la scrive qui la prova, come se qualcuno ci entrasse).
        var secret = here.Chart.Areas.FirstOrDefault(area => area.Kind == ChartAreaKind.Secret);
        var others = here.Chart.Areas.Where(area => area.Kind != ChartAreaKind.Secret).Select(Center).ToList();
        map.Observe(here.Dungeon, DungeonFloorPlaces.Week, 1, here.Chart, others);
        show.Repaint();
        Save(show, "02_esplorata.png");
        if (secret is not null)
        {
            var before = show.Painted is { } hidden ? Count(hidden, show.Look.Secret) : -1;
            map.Observe(here.Dungeon, DungeonFloorPlaces.Week, 1, here.Chart, [Center(secret)]);
            show.Repaint();
            var after = show.Painted is { } found ? Count(found, show.Look.Secret) : -1;
            expect(before == 0 && after > 0, $"la zona segreta si disegna con {before} pixel prima di essere scritta e {after} dopo");
            Save(show, "03_segreta.png");
        }

        // M di nuovo: la pergamena si chiude e si ripone, la camera torna dietro e guarda all'altezza di prima.
        PressMap(host);
        await Physics(host, 2);
        expect(!player.ReadsMap, "M di nuovo non ripone la mappa");
        var stowed = await Until(host, () => scroll is not { Visible: true }, 90);
        expect(stowed, "riposta la mappa la pergamena resta in mano");
        var back = await Until(host, () => !play.Camera.IsFirstPerson, 90);
        expect(back, "riposta la mappa la camera resta agli occhi");
        expect(Mathf.Abs(play.Camera.LookPitch - pitchBefore) < 0.01f, $"riposta la mappa lo sguardo è a {Mathf.RadToDeg(play.Camera.LookPitch):0} gradi, prima era a {Mathf.RadToDeg(pitchBefore):0}");

        // Salvata la partita, la mappa c'è.
        main.SaveCampaign();
        var saved = store.Load(campaign.CampaignId);
        var floor = saved.IsSuccess ? saved.Value.DungeonMaps?.FirstOrDefault(one => one.Dungeon == here.Dungeon)?.Floors.FirstOrDefault(one => one.Floor == 1) : null;
        expect(floor is not null && floor.Areas.Count == map.Charts.Known(here.Dungeon, DungeonFloorPlaces.Week, 1).Count, $"nella partita salvata la mappa del piano 1 ha {floor?.Areas.Count} zone");
    }

    // Un punto nel mezzo della zona, in metri dall'angolo del piano.
    private static Vector3 Center(ChartArea area)
    {
        var (x, z) = area.Cells[area.Cells.Count / 2];
        return new Vector3(x + 0.5f, 0f, z + 0.5f);
    }

    private static void PressMap(Node host) => Push(host, new InputEventKey { PhysicalKeycode = Key.M, Keycode = Key.M, Pressed = true });

    // I pixel che non sono carta: il disegno.
    private static int Inked(Image image, MapLook look)
    {
        var count = 0;
        for (var y = look.Margin; y < image.GetHeight() - look.Margin; y++)
        {
            for (var x = look.Margin; x < image.GetWidth() - look.Margin; x++)
            {
                count += image.GetPixel(x, y).ToRgba32() == look.Parchment.ToRgba32() ? 0 : 1;
            }
        }

        return count;
    }

    private static int Count(Image image, Color color)
    {
        // L'immagine è a 8 bit per canale: il colore si confronta come lì.
        var wanted = color.ToRgba32();
        var count = 0;
        for (var y = 0; y < image.GetHeight(); y++)
        {
            for (var x = 0; x < image.GetWidth(); x++)
            {
                count += image.GetPixel(x, y).ToRgba32() == wanted ? 1 : 0;
            }
        }

        return count;
    }

    // Per la persona: il disegno in build/da-guardare/mappa/.
    private static void Save(DungeonMapShow show, string name)
    {
        if (show.Painted is not { } image)
        {
            return;
        }

        var folder = ProjectSettings.GlobalizePath("res://").TrimEnd('/', '\\');
        var target = Path.Combine(Path.GetDirectoryName(folder)!, "build", "da-guardare", "mappa");
        Directory.CreateDirectory(target);
        image.SavePng(Path.Combine(target, name));
    }

    private static T? Find<T>(Node node)
        where T : class
    {
        foreach (var child in node.GetChildren())
        {
            var found = child as T ?? Find<T>(child);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static void Push(Node host, InputEventKey key)
    {
        host.GetViewport().PushInput(key);
        host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key.PhysicalKeycode, Keycode = key.Keycode, Pressed = false });
    }

    private static async Task<bool> Until(Node host, Func<bool> condition, int frames)
    {
        for (var frame = 0; frame < frames && !condition(); frame++)
        {
            await Frames(host, 1);
        }

        return condition();
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task Physics(Node host, int count)
    {
        for (var step = 0; step < count; step++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
