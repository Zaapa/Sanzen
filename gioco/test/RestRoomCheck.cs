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
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della stanza di riposo e dell'estrazione (SNZ-171, DG-13), dalla scena principale coi dati veri, da soli (<c>strumenti/test-game -Solo
/// estrazione</c>): nel piano 2 la stanza di riposo c'è, col suo punto d'estrazione; lì il personaggio è al riparo (un colpo non lo ferisce) e la
/// vita torna; il primo uso del punto chiede la conferma e non estrae, il secondo estrae (il fatto <c>FloorExtracted</c> lo prova il livello 1): il personaggio davanti
/// all'altare della città, con tutto ciò che aveva addosso, e la partita salvata lo dice.
/// </summary>
public static class RestRoomCheck
{
    public const string SoloName = "estrazione";

    private const string Tag = "estrazione";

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
            await FromTheRestRoomOneExtracts(host, main, failures);
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    private static async Task FromTheRestRoomOneExtracts(Node host, Main main, List<string> failures)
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
        main.EnterCampaign(created.Value, character.CharacterId);
        await Frames(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.Play is not { Carried: { } carried } local
            || play.GetNodeOrNull<LevelTrial>("LevelTrial") is not { Floors.Floors: { } floors } trial)
        {
            failures.Add($"{Tag}: entrando in partita la scena di prova non ha il personaggio e i piani del dungeon");
            return;
        }

        void Expect(bool ok, string what)
        {
            if (!ok)
            {
                failures.Add($"{Tag}: {what}");
            }
        }

        // Il piano 2, come lo apre la console di prova.
        var second = floors.PlaceOf(2);
        Expect(trial.Go(second) is null, $"il piano {second} si apre");
        var arrived = await Until(host, () => trial.Level?.Plan.Level.Name == second && trial.Shown is not null, 900);
        await Frames(host, 5);
        var point = trial.Level?.Plan.Markers.FirstOrDefault(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == RestPoints.Extraction);
        if (!arrived || point is null || trial.Shown is not { } shown)
        {
            failures.Add($"{Tag}: il piano {second} ha il punto «{RestPoints.Extraction}» della stanza di riposo (arrivato {arrived})");
            return;
        }

        // Al punto d'estrazione: al riparo, nessun colpo lo ferisce, e la vita torna.
        var at = shown.Position + new Vector3(point.X + 0.5f, point.Layer - 1f, point.Z + 0.5f);
        play.Player.PutBack(at + new Vector3(0.6f, 0f, 0f));
        var combatant = play.PlayerCombat.Combatant!;
        var sheltered = await Until(host, () => combatant.IsSheltered, 120);
        Expect(sheltered && simulation.State.Shelters.Contains(second, new System.Numerics.Vector3(at.X, at.Y, at.Z)),
            $"accanto al punto d'estrazione il personaggio è al riparo: {combatant.IsSheltered}, in {combatant.LocationId} {combatant.Position}");
        var foe = new Combatant(Guid.NewGuid(), CombatTeam.Enemies, combatant.Stats);
        foe.MoveTo(second, combatant.Position);
        Expect(Damage.Deal(foe, combatant, 10, _ => { }) == 0 && combatant.Health.Current == combatant.Health.Max, $"al riparo un colpo non ferisce: vita {combatant.Health.Current}/{combatant.Health.Max}");
        combatant.Health.Lose(combatant.Health.Max / 2);
        var hurt = combatant.Health.Current;
        var healed = await Until(host, () => combatant.Health.Current > hurt, 240);
        Expect(healed, $"al riparo la vita torna: {hurt} → {combatant.Health.Current}");

        // Il punto d'estrazione: il primo uso chiede la conferma, il secondo estrae.
        var spot = shown.GetNodeOrNull<InteractionInvite>(nameof(InteractionInvite))?.Spots.FirstOrDefault(each => each.Marker == point);
        var extract = TranslationServer.Translate(LevelTrial.ExtractKey).ToString();
        var confirm = TranslationServer.Translate(LevelTrial.ExtractConfirmKey).ToString();
        if (spot is null)
        {
            failures.Add($"{Tag}: il punto d'estrazione non ha l'invito");
            return;
        }

        Expect(spot.Invitation() == extract, $"il punto invita «{extract}»: «{spot.Invitation()}»");
        // Qualcosa nello zaino, perché il confronto non sia su uno zaino vuoto.
        var slot = Enumerable.Range(0, carried.Inventory.Slots.Count).First(index => carried.Inventory.Slots[index] is null);
        var item = simulation.Content.Items.All.First(one => carried.Inventory.Fits(slot, one.Id)).Id;
        carried.Inventory.Set(slot, new Sanzen.Core.Rules.Inventory.ItemPile(Guid.NewGuid(), item, 1));
        var before = string.Join(';', CarriedItems.ToStacks(carried.Inventory).Select(stack => stack.ToString()));
        Expect(before.Contains(item.Value, StringComparison.Ordinal), $"nello zaino c'è {item.Value}: {before}");
        spot.Use();
        await Frames(host, 5);
        Expect(spot.Invitation() == confirm && trial.Extractions == 0 && trial.Shown is not null,
            $"il primo uso chiede la conferma «{confirm}» e non estrae: «{spot.Invitation()}», estrazioni {trial.Extractions}");
        spot.Use();

        var town = trial.Floors!.Biome!.ExitTo!;
        var places = play.Places!;
        var altar = places.Map.AltarOf(town)!.Value;
        var front = places.Map.PointOf(altar.Place, altar.At);
        var outside = await Until(host, () => places.Current?.Name == town && trial.Shown is null
            && play.Player.GlobalPosition.DistanceTo(new Vector3(front.X, front.Y, front.Z)) < 3f, 900);
        await Frames(host, 5);
        Expect(outside && trial.Extractions == 1, $"il secondo uso estrae, davanti al portale di {town}: in {places.Current?.Name} a {play.Player.GlobalPosition}, estrazioni {trial.Extractions}");
        var after = string.Join(';', CarriedItems.ToStacks(carried.Inventory).Select(stack => stack.ToString()));
        Expect(after == before, $"si esce con tutto ciò che si aveva addosso: prima {before}, dopo {after}");

        var saved = local.Save();
        var standing = saved.IsSuccess ? saved.Value.Characters.Single() : null;
        Expect(standing?.Location.LocationId == town,
            $"la partita salvata ha il personaggio in {town}: {standing?.Location}{(saved.IsSuccess ? string.Empty : $" ({saved.Errors[0]})")}");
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
        return NewGame.Create(store, content, Guid.NewGuid(), "Prova SNZ-171", character, GameVersion.Current, DateTimeOffset.Now);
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
