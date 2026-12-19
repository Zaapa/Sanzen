using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-350 (ND-08, ND-10), dalla scena principale coi dati veri, da soli (decide questo PC): il personaggio nasce con la classe di
/// partenza e senza armi. La scelta della classe della run è chiusa; il portale la apre (<see cref="GamePlaces.ChooseRunClass"/>): una riga per ogni
/// classe sbloccata, nell'ordine dei dati, col nome, la descrizione della classe e le sue abilità; la classe dell'ultima run è scelta, ha il focus e il
/// segno «Ultima run». «Annulla» chiude senza entrare. Riaperta, col controller (giù e A) si sceglie un'altra classe, e «Entra» entra: il personaggio
/// gioca con quella (il combattente ha i suoi tag), ha addosso l'arma e l'armatura di base della classe, e la partita salvata lo ricorda. Nel dungeon la
/// classe non cambia: «Entra» dice il motivo, e la schermata resta. Tutto dai dati: nessun ID di classi o oggetti.
/// </summary>
public static class RunClassCheck
{
    public const string SoloName = "classe-run";

    private const string Tag = "classe della run";
    private const string CampaignName = "Prova SNZ-350";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var choices = CharacterChoices.From(content);
        var start = content.Classes.Get(new Sanzen.Core.Data.Ids.ClassId(choices.StartingClass!));
        var other = content.Classes.All.First(each => each.Parent is null && each.Id != start.Id && !each.Tags.SequenceEqual(start.Tags));
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", content.Races.All[0].Id, start.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene);
        try
        {
            Localization.SetLanguage("it", persist: false);
            main.ContinueCampaign(campaignId);
            await Frames(host, 2);
            if (main.RunClass is not { } screen || main.World.GetChild(0) is not TestPlay { Play: { Carried: { } carried } play } testPlay || testPlay.Places?.ChooseRunClass is not { } choose)
            {
                failures.Add($"{Tag}: con «Continua» la scena non ha la scelta della classe, il personaggio o il portale che la apre");
                return failures;
            }

            if (screen.Visible || carried.Equipment.Weapon is not null)
            {
                failures.Add($"{Tag}: prima del portale la scelta è {(screen.Visible ? "aperta" : "chiusa")} e il personaggio ha {carried.Equipment.Weapon?.ItemId.Value ?? "nessuna arma"}");
            }

            var entered = 0;
            if (!choose(() => entered++) || !screen.Visible)
            {
                failures.Add($"{Tag}: il portale non apre la scelta");
                return failures;
            }

            await Frames(host, 1);
            failures.AddRange(TheRows(screen, content, start, play.Simulation.State.Progression.ProgressOf(play.CharacterId).Book));

            screen.CancelButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(host, 1);
            if (screen.Visible || entered != 0 || carried.CharacterClass.Id != start.Id)
            {
                failures.Add($"{Tag}: «Annulla» lascia la scelta {(screen.Visible ? "aperta" : "chiusa")}, {entered} entrate, classe {carried.CharacterClass.Id.Value}");
            }

            choose(() => entered++);
            await Frames(host, 1);
            failures.AddRange(await PickWithTheController(host, screen, other));
            screen.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(host, 2);
            failures.AddRange(TheRunClassIsTaken(testPlay, carried, content, other, entered, screen.Visible, store.Load(campaignId)));

            // Nel dungeon la classe non cambia: il no, e la schermata resta aperta.
            choose(() => entered++);
            await Frames(host, 1);
            screen.PickButtonOf(start.Id)!.ButtonPressed = true;
            var floor = content.Biomes.All.Select(biome => new DungeonFloors(biome).PlaceOf(1)).First(place => place is not null)!;
            play.Simulation.State.Progression.MoveTo(play.CharacterId, new CharacterPlace(floor, System.Numerics.Vector3.Zero));
            screen.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
            var refusal = Tr("error." + RunClassErrorCodes.InRun);
            if (!screen.Visible || screen.MessageLabel.Text != refusal || entered != 1 || carried.CharacterClass.Id != other.Id)
            {
                failures.Add($"{Tag}: nel piano {floor} «Entra» dice «{screen.MessageLabel.Text}» (atteso «{refusal}»), la scelta {(screen.Visible ? "resta" : "si chiude")}, classe {carried.CharacterClass.Id.Value}");
            }

            screen.Close();
        }
        finally
        {
            Stop(host, main);
        }

        failures.AddRange(await FromTheTownAltar(host, mainScene, content, memberId, start));
        return failures;
    }

    /// <summary>
    /// SNZ-416: una partita nuova da soli, come la crea la persona (dal campo base, dove nasce il personaggio): in città, davanti al portale
    /// dell'altare, l'invito «Entra nel dungeon» è quello scelto; col tasto dell'interazione si apre la scelta della classe, e confermata si entra nel
    /// piano 1.
    /// </summary>
    private static async Task<List<string>> FromTheTownAltar(Node host, PackedScene mainScene, Sanzen.Core.Data.Registries.ContentDb content, Guid memberId, ClassDef start)
    {
        const string tag = "classe della run, dal portale della città";
        var failures = new List<string>();
        // Come la build della persona: coi comandi di prova.
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        host.AddChild(main);
        await Frames(host, 1);
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", content.Races.All[0].Id, start.Id, content.Jobs.All[0].Id, main.Places.BaseCamp)).Value;
        store.Save(campaign, DateTimeOffset.Now);
        try
        {
            Localization.SetLanguage("it", persist: false);
            main.ContinueCampaign(campaignId);
            await Frames(host, 2);
            if (main.World.GetChild(0) is not TestPlay { Places: { } places } play || play.GetNodeOrNull<LevelTrial>("LevelTrial") is not { } trial
                || DungeonFloorPlaces.DungeonBiome(content)?.ExitTo is not { } town || places.Map.AltarOf(town) is not { } altar)
            {
                failures.Add($"{tag}: la partita nuova non ha la scena, i luoghi o il portale della città");
                return failures;
            }

            // Come la persona (SNZ-416): dal campo base, coi comandi di prova, «vai citta». La città è quella vera, e davanti all'arco l'invito c'è.
            await Frames(host, 120);
            play.Commands.Submit($"vai {town}");
            var enter = Tr(LevelTrial.EnterDungeonKey);
            var atArch = false;
            for (var frame = 0; frame < 900 && !atArch; frame++)
            {
                await Frames(host, 1);
                atArch = places.Current?.Name == town && places.Invite is { Chosen: { } chosen, ShownRows: > 0 } && chosen.Marker?.Kind == LevelMarkerKind.Portal && chosen.Invitation() == enter;
            }

            GD.Print($"[test-game] SNZ-416 dopo «vai {town}»: a {play.Player.GlobalPosition}, luogo vero {places.Current?.Name ?? "nessuno"}, scelto «{places.Invite?.Chosen?.Invitation()}»");
            if (!atArch)
            {
                failures.Add($"{tag}: dopo «vai {town}» davanti all'arco del portale non c'è l'invito «{enter}»: a {play.Player.GlobalPosition}, luogo vero {places.Current?.Name ?? "nessuno"}, luogo da provare {trial.Level?.Plan.Level.Name ?? "nessuno"}");
                return failures;
            }

            // Poi all'altare coi cuscini e i candelabri: anche lì l'invito c'è.
            var table = main.Levels!.PlanOf(town).Pieces.First(each => each.Piece.Id.Value == "bab_altare");
            var point = places.Map.PointOf(town, new System.Numerics.Vector3(table.X, table.Y, table.Z + 2.5f));
            play.Player.PutBack(new Vector3(point.X, point.Y, point.Z));
            var invited = false;
            for (var frame = 0; frame < 900 && !invited; frame++)
            {
                await Frames(host, 1);
                invited = places.Current?.Name == town && places.Invite is { Chosen: { } chosen, ShownRows: > 0 } && chosen.Marker?.Kind == LevelMarkerKind.Portal && chosen.Invitation() == enter;
            }

            if (!invited)
            {
                var spot = places.Invite?.Spots.FirstOrDefault(each => each.Marker?.Kind == LevelMarkerKind.Portal);
                failures.Add($"{tag}: davanti al portale di {town} l'invito non è «{enter}»: in {places.Current?.Name}, scelto «{places.Invite?.Chosen?.Invitation()}», righe {places.Invite?.ShownRows}, "
                    + $"portale {(spot is null ? "assente" : $"offerto {spot.Offered?.Invoke()}, a {play.Player.GlobalPosition.DistanceTo(spot.GlobalPosition):0.0} m")}, piani {trial.Floors?.Floors is not null}");
                return failures;
            }

            // Fermo davanti al portale, coi piedi a terra: l'invito resta.
            await Frames(host, 60);
            var stays = places.Invite is { Chosen: { } still, ShownRows: > 0 } && still.Marker?.Kind == LevelMarkerKind.Portal && !play.Player.IsAirborne;
            GD.Print($"[test-game] SNZ-416 al portale: {play.Player.GlobalPosition}, a terra {!play.Player.IsAirborne}, scelto «{places.Invite?.Chosen?.Invitation()}», fuoco {play.GetViewport().GuiGetFocusOwner()?.GetPath()}");
            if (!stays)
            {
                failures.Add($"{tag}: fermo davanti al portale l'invito non resta: a {play.Player.GlobalPosition}, {(play.Player.IsAirborne ? "in aria" : "a terra")}, scelto «{places.Invite?.Chosen?.Invitation()}»");
                return failures;
            }

            await Send(host, new InputEventAction { Action = InteractionInvite.Action, Pressed = true });
            if (!await RunClassCheck.EnterWithTheProposedClass(host, main))
            {
                failures.Add($"{tag}: col tasto dell'interazione il portale non apre la scelta della classe");
                return failures;
            }

            var first = trial.Floors?.Floors?.PlaceOf(1);
            var arrived = false;
            for (var frame = 0; frame < 900 && !arrived; frame++)
            {
                await Frames(host, 1);
                arrived = first is not null && trial.Level?.Plan.Level.Name == first;
            }

            if (!arrived)
            {
                failures.Add($"{tag}: confermata la classe non si entra nel piano {first}: in {trial.Level?.Plan.Level.Name ?? places.Current?.Name}");
            }
        }
        finally
        {
            Stop(host, main);
        }

        return failures;
    }

    private static List<string> TheRows(RunClassScreen screen, Sanzen.Core.Data.Registries.ContentDb content, ClassDef start, ClassBook book)
    {
        var failures = new List<string>();
        var unlocked = content.Classes.All.Where(each => each.Parent is null).Select(each => each.Id).ToList();
        if (!screen.Classes.SequenceEqual(unlocked) || screen.Proposed != start.Id || screen.Selected != start.Id)
        {
            failures.Add($"{Tag}: le righe sono {string.Join(", ", screen.Classes.Select(each => each.Value))}, proposta {screen.Proposed?.Value}, scelta {screen.Selected?.Value}; attese le classi base con {start.Id.Value}");
        }

        if (screen.PickButtonOf(start.Id) is not { } pick || !pick.HasFocus() || !screen.IsMarkedLast(start.Id) || unlocked.Count(screen.IsMarkedLast) != 1)
        {
            failures.Add($"{Tag}: la classe dell'ultima run non ha il focus o il segno «{Tr("run_class.last")}», o non è la sola");
        }

        foreach (var id in unlocked)
        {
            var (description, abilities) = screen.TextsOf(id);
            var names = ClassLoadouts.Available(book, content.Classes.Get(id)).Select(ability => Tr(ContentTextKeys.NameKey(ContentTextKeys.AbilityType, ability.Value))).ToList();
            if (screen.PickButtonOf(id)?.Text != Tr(ContentTextKeys.NameKey(ContentTextKeys.ClassType, id.Value))
                || description != Tr(ContentTextKeys.DescriptionKey(ContentTextKeys.ClassType, id.Value))
                || names.Count == 0 || names.Any(name => !abilities.Contains(name, StringComparison.Ordinal)))
            {
                failures.Add($"{Tag}: la riga di {id.Value} dice «{screen.PickButtonOf(id)?.Text}», «{description}», «{abilities}»");
            }
        }

        return failures;
    }

    // Col controller, come la persona: giù fino alla riga, A per sceglierla.
    private static async Task<List<string>> PickWithTheController(Node host, RunClassScreen screen, ClassDef wanted)
    {
        var steps = screen.Classes.ToList().IndexOf(wanted.Id) - screen.Classes.ToList().IndexOf(screen.Selected!.Value);
        for (var step = 0; step < steps; step++)
        {
            await Send(host, new InputEventAction { Action = "ui_down", Pressed = true });
        }

        await Send(host, new InputEventAction { Action = "ui_accept", Pressed = true });
        return screen.Selected == wanted.Id && !screen.ConfirmButton.Disabled
            ? []
            : [$"{Tag}: col controller la scelta è {screen.Selected?.Value}, non {wanted.Id.Value}; «Entra» {(screen.ConfirmButton.Disabled ? "spento" : "acceso")}"];
    }

    private static List<string> TheRunClassIsTaken(TestPlay testPlay, Gameplay.CarriedItems carried, Sanzen.Core.Data.Registries.ContentDb content, ClassDef chosen, int entered, bool open, Sanzen.Core.Common.Result<Campaign> saved)
    {
        var failures = new List<string>();
        var weapon = carried.Equipment.Weapon?.ItemId;
        var armor = chosen.BaseArmor is { } baseArmor && content.Items.Get(baseArmor).Slot is { } slot ? carried.Equipment[slot]?.ItemId : null;
        if (open || entered != 1 || carried.CharacterClass.Id != chosen.Id || weapon != chosen.BaseWeapon || armor != chosen.BaseArmor)
        {
            failures.Add($"{Tag}: dopo «Entra» la scelta è {(open ? "aperta" : "chiusa")}, {entered} entrate, classe {carried.CharacterClass.Id.Value}, arma {weapon?.Value}, armatura {armor?.Value}; attesi {chosen.Id.Value}, {chosen.BaseWeapon?.Value}, {chosen.BaseArmor?.Value}");
        }

        if (testPlay.PlayerCombat.Combatant is not { } combatant || !combatant.Tags.SequenceEqual(chosen.Tags))
        {
            failures.Add($"{Tag}: il combattente ha i tag [{string.Join(", ", testPlay.PlayerCombat.Combatant?.Tags ?? [])}], non quelli di {chosen.Id.Value}");
        }

        var character = saved.IsSuccess ? saved.Value.Characters.FirstOrDefault() : null;
        if (character is null || character.CharacterClass != chosen.Id || character.Equipment.Weapon?.ItemId != chosen.BaseWeapon)
        {
            failures.Add($"{Tag}: la partita salvata ha la classe {character?.CharacterClass.Value} e l'arma {character?.Equipment.Weapon?.ItemId.Value}");
        }

        return failures;
    }

    /// <summary>
    /// Il portale apre la scelta della classe della run (SNZ-350): le prove che entrano dal portale la confermano con la classe proposta, quella
    /// dell'ultima run. Il portale si usa al fotogramma dopo l'invito: si aspetta che la scelta si apra. Vero se si è aperta.
    /// </summary>
    public static async Task<bool> EnterWithTheProposedClass(Node host, Main main)
    {
        for (var frame = 0; frame < 10 && main.RunClass is not { Visible: true }; frame++)
        {
            await Frames(host, 1);
        }

        if (main.RunClass is not { Visible: true } screen)
        {
            return false;
        }

        screen.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    private static string Tr(string key) => TranslationServer.Translate(key).ToString();

    private static async Task Send(Node host, InputEvent pressed)
    {
        Input.ParseInputEvent(pressed);
        await Frames(host, 1);
        var released = (InputEvent)pressed.Duplicate();
        if (released is InputEventAction action)
        {
            action.Pressed = false;
        }

        Input.ParseInputEvent(released);
        await Frames(host, 1);
    }

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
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
}
