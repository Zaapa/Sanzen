using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-014, dalla scena principale coi dati veri e la cartella di prova (<c>--saves-dir</c>):
/// entrando in una partita nuova la scena di prova ha il personaggio di questo PC; il comando di prova
/// «nemico ucciso qui» gli dà l'esperienza di base di <c>parametri.json</c>; alla prima soglia compare
/// l'avviso «Livello 2» (tradotto: «Level 2» in inglese), e la partita salvata, ricaricata con un archivio
/// nuovo, ha livello ed esperienza; rientrando dalla partita ricaricata si riparte da lì.
/// </summary>
public static class ProgressionCheck
{
    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"livello: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        try
        {
            Localization.SetLanguage("it", persist: false);
            var campaignId = await KillsRaiseTheLevelShowTheNoticeAndAreSaved(host, mainScene, failures);
            if (campaignId is { } id)
            {
                await TheReloadedCampaignStartsFromTheSavedLevel(host, mainScene, id, failures);
            }
        }
        finally
        {
            DeleteDirectory(campaigns);
            Localization.SetLanguage("it", persist: false);
        }

        return failures;
    }

    private static async Task<Guid?> KillsRaiseTheLevelShowTheNoticeAndAreSaved(Node host, PackedScene mainScene, List<string> failures)
    {
        var main = await Start(host, mainScene);
        try
        {
            if (main.Simulation is not { } simulation)
            {
                failures.Add("livello: la simulazione non si compone coi dati del gioco");
                return null;
            }

            var created = CreateCampaign(main, simulation.Content);
            if (!created.IsSuccess)
            {
                failures.Add($"livello: la partita di prova non si crea ({created.Errors[0]})");
                return null;
            }

            var character = created.Value.Characters.Single();
            main.EnterCampaign(created.Value, character.CharacterId);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay testPlay || testPlay.Play is null)
            {
                failures.Add("livello: entrando in partita la scena di prova non ha il personaggio di questo PC");
                return null;
            }

            if (testPlay.LevelNotice.Label.Visible)
            {
                failures.Add("livello: l'avviso «Livello N» è a schermo prima di salire di livello");
            }

            var progression = simulation.Content.Parameters.Progression;
            var killsToLevel2 = (progression.LevelThresholds[0] + progression.ExperiencePerKill - 1) / progression.ExperiencePerKill;
            for (var kill = 1; kill <= killsToLevel2; kill++)
            {
                if (!testPlay.SimulateKillNearby())
                {
                    failures.Add($"livello: dopo il nemico ucciso numero {kill} la partita non si salva");
                }

                if (kill < killsToLevel2 && testPlay.LevelNotice.Label.Visible)
                {
                    failures.Add($"livello: l'avviso compare dopo {kill} nemici, prima della soglia {progression.LevelThresholds[0]}");
                }
            }

            var progress = simulation.State.Progression.ProgressOf(character.CharacterId);
            var experience = killsToLevel2 * progression.ExperiencePerKill;
            if (progress.Level != 2 || progress.Experience != experience)
            {
                failures.Add($"livello: dopo {killsToLevel2} nemici il personaggio ha livello {progress.Level} ed esperienza {progress.Experience}, non 2 e {experience}");
            }

            var notice = testPlay.LevelNotice.Label;
            if (!notice.Visible || notice.Text != "Livello 2")
            {
                failures.Add($"livello: alla soglia l'avviso non mostra «Livello 2» (visibile {notice.Visible}, testo «{notice.Text}»)");
            }

            Localization.SetLanguage("en", persist: false);
            testPlay.LevelNotice.ShowLevel(3);
            if (notice.Text != "Level 3")
            {
                failures.Add($"livello: in inglese l'avviso mostra «{notice.Text}», non «Level 3»");
            }

            Localization.SetLanguage("it", persist: false);

            var reloaded = new CampaignStore(SaveLocation.OpenStorage(), simulation.Content).Load(created.Value.CampaignId);
            if (!reloaded.IsSuccess)
            {
                failures.Add($"livello: la partita salvata non si ricarica ({reloaded.Errors[0]})");
                return null;
            }

            var saved = reloaded.Value.Characters.Single();
            if (saved.Level != 2 || saved.Experience != experience)
            {
                failures.Add($"livello: ricaricato, il personaggio ha livello {saved.Level} ed esperienza {saved.Experience}, non 2 e {experience}");
            }

            return created.Value.CampaignId;
        }
        finally
        {
            Stop(host, main);
        }
    }

    private static async Task TheReloadedCampaignStartsFromTheSavedLevel(Node host, PackedScene mainScene, Guid campaignId, List<string> failures)
    {
        var main = await Start(host, mainScene);
        try
        {
            var simulation = main.Simulation!;
            var loaded = new CampaignStore(SaveLocation.OpenStorage(), simulation.Content).Load(campaignId);
            if (!loaded.IsSuccess)
            {
                failures.Add($"livello: la partita salvata non si ricarica in una scena principale nuova ({loaded.Errors[0]})");
                return;
            }

            var character = loaded.Value.Characters.Single();
            main.EnterCampaign(loaded.Value, character.CharacterId);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            var testPlay = (TestPlay)main.World.GetChild(0);
            testPlay.SimulateKillNearby();

            var progress = simulation.State.Progression.ProgressOf(character.CharacterId);
            var expected = character.Experience + simulation.Content.Parameters.Progression.ExperiencePerKill;
            if (progress.Level < 2 || progress.Experience != expected)
            {
                failures.Add($"livello: rientrati nella partita, un nemico porta il personaggio a livello {progress.Level} ed esperienza {progress.Experience}, non da livello 2 a {expected}");
            }
        }
        finally
        {
            Stop(host, main);
        }
    }

    private static Result<Campaign> CreateCampaign(Main main, Sanzen.Core.Data.Registries.ContentDb content)
    {
        var choices = CharacterChoices.From(content);
        var member = new CampaignMember(main.Session.MemberId, "Prova");
        var character = new NewCharacter(
            Guid.NewGuid(),
            member,
            "Prova",
            new RaceId(choices.Races[0].Id),
            new ClassId(choices.Classes[0].Id),
            new JobId(choices.Jobs[0].Id),
            new CharacterLocation("test_play", 0f, 0f, 0f));
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        return NewGame.Create(store, content, Guid.NewGuid(), "Prova T-014", character, GameVersion.Current, DateTimeOffset.Now);
    }

    private static async Task<Main> Start(Node host, PackedScene mainScene)
    {
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        return main;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
