using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei punti di classe a fine run (SNZ-347), dalla scena principale coi dati veri, da soli: il personaggio entra nel piano 1 del dungeon
/// e la sua run comincia con la sua classe; i nemici abbattuti nel piano (il comando di prova, sul suo punto) contano nella run; uscendo
/// dall'ingresso del piano 1 la run finisce, i punti vanno alla sua classe e a nessun'altra, e il banner in alto dice «‹Classe›: +N punti». La
/// partita salvata ha i punti e nessuna run aperta.
/// </summary>
public static class ClassRunCheck
{
    private const string Tag = "punti di classe";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"{Tag}: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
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
            Localization.SetLanguage("it", persist: false);
            await ExitingTheFirstFloorPaysTheClass(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
            Localization.SetLanguage("it", persist: false);
        }

        return failures;
    }

    private static async Task ExitingTheFirstFloorPaysTheClass(Node host, Main main, List<string> failures)
    {
        if (main.Simulation is not { } simulation)
        {
            failures.Add($"{Tag}: la simulazione non si compone coi dati del gioco");
            return;
        }

        var created = CreateCampaign(main, simulation.Content);
        if (!created.IsSuccess)
        {
            failures.Add($"{Tag}: la partita di prova non si crea ({created.Errors[0]})");
            return;
        }

        var character = created.Value.Characters.Single();
        var runClass = character.CharacterClass;
        var other = simulation.Content.Classes.All.First(each => each.Id != runClass).Id;
        main.EnterCampaign(created.Value, character.CharacterId);
        await Frames(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.Play is null
            || play.GetNodeOrNull<LevelTrial>("LevelTrial") is not { Floors.Floors: { } floors } trial)
        {
            failures.Add($"{Tag}: entrando in partita la scena di prova non ha il personaggio e i piani del dungeon");
            return;
        }

        var runs = simulation.State.Runs;
        void Expect(bool ok, string what)
        {
            if (!ok)
            {
                failures.Add($"{Tag}: {what}");
            }
        }

        await Frames(host, 2);
        Expect(runs.Of(character.CharacterId) is null, $"fuori dal dungeon non c'è una run ({runs.Of(character.CharacterId)})");

        // ND-01: si entra nel dungeon dal portale dell'altare della città, che invita «Entra nel dungeon» e porta al piano 1.
        var first = floors.PlaceOf(1);
        var town = trial.Floors!.Biome!.ExitTo!;
        var map = play.Places!.Map;
        var altarAt = map.AltarOf(town)!.Value;
        var altarPoint = map.PointOf(altarAt.Place, altarAt.At);
        play.Player.PutBack(new Vector3(altarPoint.X, altarPoint.Y, altarPoint.Z));
        var inTown = await Until(host, () => play.Places.Current?.Name == town && play.Places.Level is { Visible: true }, 900);
        var portal = play.Places.Invite?.Spots.FirstOrDefault(spot => spot.Marker?.Kind == LevelMarkerKind.Portal);
        Expect(inTown && portal is not null && portal.Offered?.Invoke() != false && portal.Invitation() == TranslationServer.Translate(LevelTrial.EnterDungeonKey).ToString(),
            $"davanti al portale di {town} c'è l'invito «{TranslationServer.Translate(LevelTrial.EnterDungeonKey)}»: in {play.Places.Current?.Name}, invito «{portal?.Invitation()}»");
        if (portal is null)
        {
            return;
        }

        portal.Use();
        await RunClassCheck.EnterWithTheProposedClass(host, main); // SNZ-350: la scelta della classe della run, con quella proposta
        var arrived = await Until(host, () => trial.Level?.Plan.Level.Name == first && trial.Arrival is { } at && play.Player.GlobalPosition.DistanceTo(at) < 3f, 900);
        await Frames(host, 5);
        var place = simulation.State.Progression.PlaceOf(character.CharacterId);
        Expect(arrived && place?.LocationId == first, $"il personaggio è nel piano {first}: il gioco dice che è in {place?.LocationId ?? "nessun posto"}");
        Expect(runs.Of(character.CharacterId) == ClassRun.Begin(runClass), $"nel piano la run comincia con la classe {runClass.Value}: {runs.Of(character.CharacterId)}");

        var killsPerPoint = simulation.Content.Parameters.ClassPoints.KillsPerPoint;
        for (var kill = 0; kill < killsPerPoint; kill++)
        {
            play.SimulateKillNearby();
        }

        Expect(runs.Of(character.CharacterId) is { Kills: var kills } && kills == killsPerPoint, $"i {killsPerPoint} nemici abbattuti nel piano contano nella run: {runs.Of(character.CharacterId)}");

        var exit = trial.Shown?.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite))?.Spots
            .FirstOrDefault(spot => spot.Marker?.Kind == LevelMarkerKind.Start && spot.Invitation() == TranslationServer.Translate(LevelTrial.BossExitKey).ToString());
        if (exit is null)
        {
            failures.Add($"{Tag}: il piano 1 non ha l'uscita dall'ingresso");
            return;
        }

        exit.Use();
        // ND-01: dall'ingresso del piano 1 si torna nella città vera, davanti al portale del suo altare.
        var city = trial.Floors!.Biome!.ExitTo!;
        var places = play.Places!;
        var altar = places.Map.AltarOf(city)!.Value;
        var front = places.Map.PointOf(altar.Place, altar.At);
        var outside = await Until(host, () => places.Current?.Name == city && trial.Shown is null && play.Player.GlobalPosition.DistanceTo(new Vector3(front.X, front.Y, front.Z)) < 3f
            && runs.Of(character.CharacterId) is null, 900);
        await Frames(host, 2);
        var parameters = simulation.Content.Parameters.ClassPoints;
        var expected = 1 + parameters.ExitBonus;
        var book = simulation.State.Progression.ProgressOf(character.CharacterId).Book;
        Expect(outside, $"dall'ingresso si esce in {city}, davanti al portale ({front}), e la run finisce: in {places.Current?.Name} a {play.Player.GlobalPosition}, run {runs.Of(character.CharacterId)}");
        Expect(book.Of(runClass).Points == expected && book.Of(other).Points == 0,
            $"la run dà {expected} punti a {runClass.Value} e niente a {other.Value}: {book.Of(runClass).Points} e {book.Of(other).Points}");

        var className = TranslationServer.Translate(Sanzen.Core.Data.Localization.ContentTextKeys.NameKey("class", runClass.Value)).ToString();
        var banner = play.LevelNotice.Label;
        Expect(banner.Visible && banner.Text == $"{className}: +{expected} punti", $"il banner dice «{className}: +{expected} punti»: «{banner.Text}», visibile {banner.Visible}");

        var reloaded = new CampaignStore(SaveLocation.OpenStorage(), simulation.Content).Load(created.Value.CampaignId);
        var saved = reloaded.IsSuccess ? reloaded.Value.Characters.Single() : null;
        var standing = saved?.Classes?.FirstOrDefault(entry => entry.Class == runClass);
        Expect(saved is { Run: null } && standing?.Points == expected,
            $"la partita salvata ha {standing?.Points} punti di {runClass.Value} e nessuna run aperta ({saved?.Run}){(reloaded.IsSuccess ? string.Empty : $": {reloaded.Errors[0]}")}");
    }

    private static Result<Campaign> CreateCampaign(Main main, ContentDb content)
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
        return NewGame.Create(store, content, Guid.NewGuid(), "Prova SNZ-347", character, GameVersion.Current, DateTimeOffset.Now);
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
