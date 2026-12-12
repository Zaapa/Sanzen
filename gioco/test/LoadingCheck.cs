using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-105: se aprire un luogo dà un errore, caricando la scena o mettendoci il personaggio, «Caricamento…»
/// sparisce e si torna al menu con l'avviso; la partita su disco non cambia, e la volta dopo si entra.
/// </summary>
public static class LoadingCheck
{
    private const string PlayScene = "res://scenes/world/test_play.tscn";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["caricamento: la prova non ha la cartella di prova dopo --"];
        }

        var failures = new List<string>();
        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        Localization.SetLanguage("it", persist: false);
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        var kept = (Dictionary<string, PackedScene>)typeof(GameScenes).GetField("Kept", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        kept.TryGetValue(PlayScene, out var real);
        try
        {
            await Frames(host, 2);
            var content = main.Simulation!.Content;
            var store = new CampaignStore(SaveLocation.OpenStorage(), content);
            var campaign = CharacterCreation.Add(
                store.Create(Guid.NewGuid(), "Prova SNZ-105", "test", DateTimeOffset.Now).Value,
                content,
                new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id, Main.BaseCampStart)).Value;
            store.Save(campaign, DateTimeOffset.Now);
            var file = Directory.GetFiles(campaigns, "*.json", SearchOption.AllDirectories).Single();
            var saved = File.ReadAllText(file);

            // La scena del luogo non è quella che deve essere.
            var wrong = new PackedScene();
            using (var node = new Node3D())
            {
                wrong.Pack(node);
            }

            var orphans = Node.GetOrphanNodeIds().ToHashSet();
            kept[PlayScene] = wrong;
            await Fails("caricando la scena");
            kept.Remove(PlayScene);
            foreach (var orphan in Node.GetOrphanNodeIds().Where(id => !orphans.Contains(id)))
            {
                GodotObject.InstanceFromId((ulong)orphan)?.Free();
            }

            // La scena c'è già, e il personaggio non ci entra.
            var places = main.Places;
            main.Places = new WorldPlaces(Main.BaseCampStart, _ => throw new InvalidOperationException("luogo di prova rotto"), _ => false);
            await Fails("mettendoci il personaggio");
            main.Places = places;

            main.ContinueCampaign(campaign.CampaignId);
            await Frames(host, 8);
            if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay { Play: not null } || main.Loading.Covers)
            {
                failures.Add("caricamento: dopo un errore non si entra più in partita");
            }

            async Task Fails(string when)
            {
                try
                {
                    main.ContinueCampaign(campaign.CampaignId);
                }
                catch (Exception problem)
                {
                    failures.Add($"caricamento: l'errore {when} esce dal gioco ({problem.GetType().Name})");
                }

                await Frames(host, 8);
                if (main.Loading.Covers || main.Menu is not { } menu || !menu.IsInsideTree() || main.World.GetChildCount() != 0 || main.Campaign is not null)
                {
                    failures.Add($"caricamento: dopo un errore {when} non si torna al menu (schermata di caricamento {main.Loading.Covers}, menu {main.Menu is not null}, scene {main.World.GetChildCount()})");
                }
                else if (!menu.Notice.IsVisibleInTree() || menu.Tr(menu.Notice.Text) != "La partita non si è aperta")
                {
                    failures.Add($"caricamento: dopo un errore {when} il menu non dice che la partita non si è aperta");
                }

                if (File.ReadAllText(file) != saved)
                {
                    failures.Add($"caricamento: un errore {when} cambia la partita salvata");
                }
            }
        }
        finally
        {
            if (real is not null)
            {
                kept[PlayScene] = real;
            }

            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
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
