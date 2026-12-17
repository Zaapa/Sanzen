using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay.Enemies;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dell'icona sopra i nemici che stanno per notarci (SNZ-222), dalla scena principale coi dati veri e i comandi di prova: un nemico
/// girato dall'altra parte, col personaggio nascosto dietro la roccia di <c>test_area</c>, non ha icona; sente un rumore davanti a sé e l'icona
/// compare sopra di lui e cresce, col segno «sta per notarci», senza arrivare piena; oltre <c>showDistance</c> non si vede; mostrarla non alloca;
/// non trova niente, cerca (l'icona della ricerca) e torna al suo posto, e l'icona sparisce; poi vede il personaggio davanti a sé e l'icona è piena,
/// col segno e il colore dell'allarme.
/// </summary>
public static class AwarenessCheck
{
    private const int MostFrames = 1500;

    // Il personaggio dietro la roccia A di test_area (x da −6 a −4, z da −5 a −3, alta 1,5 m), il nemico oltre, girato verso il muro nord.
    private static readonly Vector3 Hidden = new(-5f, 0f, -1.5f);
    private static readonly Vector3 Post = new(-5f, 0f, -9f);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("icona dei nemici: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            await Watch(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Watch(Node host, Main main, List<string> failures)
    {
        bool Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"icona dei nemici: {failure}");
            }

            return condition;
        }

        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-222", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", Hidden.X, Hidden.Y, Hidden.Z))).Value;
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is not { } hero
            || play.Awareness is not { } marks || marks.Parameters is not { } parameters)
        {
            Expect(false, "con «Continua» la scena di prova non ha il personaggio che combatte, o le icone dei nemici");
            return;
        }

        hero.Protect(1000);
        play.Player.PutBack(Hidden);
        play.Camera.SetLook(0f, 0f); // verso −Z, dove sta il nemico
        var species = content.Species.All[0].Id;
        if (!Expect(play.Enemies.SpawnAt(species, Post, 0f) is not null, $"il nemico di {species} non nasce"))
        {
            return;
        }

        await Physics(host, 2);
        var enemy = play.Enemies.Enemies.Single();
        enemy.Patrol = [];
        await Physics(host, 30);
        Expect(enemy.Memory.Mode == AiMode.Idle && marks.Shown.Count == 0, $"calmo, il nemico ha l'icona ({enemy.Memory.Mode}, {marks.Shown.Count} icone)");

        // Il rumore davanti a lui: si mette in allerta, e l'icona compare e cresce.
        play.Enemies.Hear(Post + new Vector3(0f, 0f, -2f), 10);
        var fills = new List<double>();
        for (var frame = 0; frame < 240 && enemy.Memory.Mode is not (AiMode.Search or AiMode.Chase); frame++)
        {
            await Physics(host, 1);
            if (marks.Shown.Count == 1 && marks.Shown[0].Awareness.Sign == AwarenessSign.Noticing)
            {
                fills.Add(marks.Shown[0].Awareness.Fill);
            }
        }

        if (!Expect(fills.Count > 10 && fills[^1] > fills[0] && fills.Zip(fills.Skip(1)).All(pair => pair.Second >= pair.First) && fills[^1] < 1,
            $"sentito il rumore, l'icona non compare o non cresce senza riempirsi ({fills.Count} fotogrammi, da {fills.FirstOrDefault():0.00} a {fills.LastOrDefault():0.00}; {enemy.Memory.Mode}, {enemy.Awareness})"))
        {
            return;
        }

        // Sopra la testa, sullo schermo.
        var head = play.Camera.UnprojectPosition(enemy.Eyes);
        Expect(marks.Shown.Count == 0 || (marks.Shown[0].At.Y < head.Y && Math.Abs(marks.Shown[0].At.X - head.X) < 4f), $"l'icona non sta sopra la testa ({marks.Shown.FirstOrDefault().At}, occhi {head})");

        // Oltre showDistance non si vede; mostrarla non alloca.
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var call = 0; call < 200; call++)
        {
            marks.Refresh();
        }

        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Expect(bytes == 0, $"mostrare l'icona alloca {bytes} byte in 200 volte");
        marks.Parameters = parameters with { ShowDistance = 1 };
        marks.Refresh();
        Expect(marks.Shown.Count == 0, $"a {enemy.GlobalPosition.DistanceTo(play.Player.GlobalPosition):0.0} m, oltre showDistance, l'icona si vede");
        marks.Parameters = parameters;

        // Non trova niente: cerca, con l'icona della ricerca, e torna al suo posto senza icona.
        var searched = false;
        for (var frame = 0; frame < MostFrames && enemy.Memory.Mode is not (AiMode.Return or AiMode.Idle or AiMode.Chase); frame++)
        {
            await Physics(host, 1);
            searched |= marks.Shown.Count == 1 && marks.Shown[0].Awareness.Sign == AwarenessSign.Searching;
        }

        await Physics(host, 2);
        Expect(searched && enemy.Memory.Mode is AiMode.Return or AiMode.Idle && marks.Shown.Count == 0,
            $"finita l'indagine l'icona non mostra la ricerca o non sparisce (ricerca {searched}, {enemy.Memory.Mode}, {marks.Shown.Count} icone)");

        // Davanti a lui: lo vede, e l'icona è piena, con l'allarme.
        var front = enemy.GlobalPosition + (new Vector3(-Mathf.Sin(enemy.GlobalRotation.Y), 0f, -Mathf.Cos(enemy.GlobalRotation.Y)) * 2.5f);
        play.Player.PutBack(front);
        var way = enemy.GlobalPosition - front;
        play.Camera.SetLook(Mathf.Atan2(-way.X, -way.Z), 0f);
        for (var frame = 0; frame < 120 && enemy.Memory.Mode != AiMode.Chase; frame++)
        {
            await Physics(host, 1);
        }

        await Physics(host, 2);
        Expect(marks.Shown.Count == 1 && marks.Shown[0].Awareness == new Awareness(AwarenessSign.Alarmed, 1)
            && marks.Painter.ColorOf(AwarenessSign.Alarmed) != marks.Painter.ColorOf(AwarenessSign.Noticing),
            $"visto il personaggio l'icona non è piena con l'allarme ({enemy.Memory.Mode}, {string.Join(", ", marks.Shown.Select(mark => mark.Awareness))})");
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
