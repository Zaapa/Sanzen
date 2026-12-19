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
/// Livello 2 di SNZ-348 (ND-05; era T-014), dalla scena principale coi dati veri e la cartella di prova (<c>--saves-dir</c>): entrando in una
/// partita nuova la scena di prova ha il personaggio di questo PC; il comando di prova «nemico ucciso qui» non cambia la sua crescita e non mostra
/// nessun avviso «Livello N»; la partita salvata, ricaricata con un archivio nuovo, non ha né livello né esperienza.
/// </summary>
public static class ProgressionCheck
{
    private const int Kills = 3;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"crescita: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        try
        {
            Localization.SetLanguage("it", persist: false);
            await KillsGiveNoExperience_NorANotice(host, mainScene, failures);
        }
        finally
        {
            DeleteDirectory(campaigns);
            Localization.SetLanguage("it", persist: false);
        }

        return failures;
    }

    private static async Task KillsGiveNoExperience_NorANotice(Node host, PackedScene mainScene, List<string> failures)
    {
        var main = await Start(host, mainScene);
        try
        {
            if (main.Simulation is not { } simulation)
            {
                failures.Add("crescita: la simulazione non si compone coi dati del gioco");
                return;
            }

            var created = CreateCampaign(main, simulation.Content);
            if (!created.IsSuccess)
            {
                failures.Add($"crescita: la partita di prova non si crea ({created.Errors[0]})");
                return;
            }

            var character = created.Value.Characters.Single();
            main.EnterCampaign(created.Value, character.CharacterId);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay testPlay || testPlay.Play is null)
            {
                failures.Add("crescita: entrando in partita la scena di prova non ha il personaggio di questo PC");
                return;
            }

            var before = simulation.State.Progression.ProgressOf(character.CharacterId);
            for (var kill = 1; kill <= Kills; kill++)
            {
                if (!testPlay.SimulateKillNearby())
                {
                    failures.Add($"crescita: dopo il nemico ucciso numero {kill} la partita non si salva");
                }

                if (testPlay.LevelNotice.Label.Visible)
                {
                    failures.Add($"crescita: dopo {kill} nemici a schermo c'è l'avviso «{testPlay.LevelNotice.Label.Text}»");
                }
            }

            if (simulation.State.Progression.ProgressOf(character.CharacterId) != before)
            {
                failures.Add($"crescita: dopo {Kills} nemici la crescita del personaggio è cambiata");
            }

            var reloaded = new CampaignStore(SaveLocation.OpenStorage(), simulation.Content).Load(created.Value.CampaignId);
            if (!reloaded.IsSuccess)
            {
                failures.Add($"crescita: la partita salvata non si ricarica ({reloaded.Errors[0]})");
                return;
            }

            var written = CampaignCodec.Write(reloaded.Value);
            if (written.Contains("\"level\"", StringComparison.Ordinal) || written.Contains("\"experience\"", StringComparison.Ordinal))
            {
                failures.Add("crescita: la partita salvata ha ancora livello o esperienza del personaggio");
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
        return NewGame.Create(store, content, Guid.NewGuid(), "Prova SNZ-348", character, GameVersion.Current, DateTimeOffset.Now);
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
