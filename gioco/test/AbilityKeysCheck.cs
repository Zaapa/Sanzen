using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei comandi delle abilità della classe (SNZ-297), dalla scena principale. Le abilità vere arrivano con le loro card: qui due abilità di
/// prova, scritte solo nei dati di questa prova (<see cref="MemoryContentSource"/>), nei due posti della prima classe. Da soli decide questo PC.
/// Il dorsale sinistro toccato cambia spalla al rilascio; X da solo non è un'abilità; col dorsale tenuto X usa la prima e Y la seconda, e la spalla
/// resta e le armi non escono; R durante la ricarica non fa niente e non mostra segni; F senza la stamina che costa non parte, non spende, e un
/// avviso lo dice (la persona, 18/12, D4).
/// </summary>
public static class AbilityKeysCheck
{
    private const string DataDirectory = "res://dati";
    private const string First = "test_ability_first";
    private const string Second = "test_ability_second";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add("abilità: la prova non ha la cartella di prova");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        var main = mainScene.Instantiate<Main>();
        main.ContentSource = MemoryContentSource.FromDirectory(DataDirectory, TestAbilities());
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            if (await Enter(host, main, failures) is { } play)
            {
                await Keys(host, play, failures);
            }
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
            DeleteDirectory(campaigns);
        }

        return failures;
    }

    // Le due abilità di prova, nei due posti della prima classe dei dati: la prima costa 60 e si ricarica in 30 s, la seconda costa 30 e si ricarica
    // in un attimo. Su di sé, con un modificatore: non colpiscono nessuno.
    private static Dictionary<string, string> TestAbilities()
    {
        var abilities = JsonNode.Parse(Godot.FileAccess.GetFileAsString($"{DataDirectory}/abilita.json"))!.AsObject();
        foreach (var (id, cost, cooldown) in new[] { (First, 60, 30.0), (Second, 30, 0.2) })
        {
            abilities["entries"]!.AsArray().Add(JsonNode.Parse($$"""
                { "id": "{{id}}", "targeting": { "shape": "self" }, "cooldownSeconds": {{cooldown.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "staminaCost": {{cost}},
                  "effects": [ { "type": "modifier", "stat": "damage", "kind": "add", "value": 1, "durationSeconds": 1 } ] }
                """));
        }

        var classes = JsonNode.Parse(Godot.FileAccess.GetFileAsString($"{DataDirectory}/classi.json"))!.AsObject();
        classes["entries"]![0]!["abilities"] = new JsonArray(First, Second);
        return new Dictionary<string, string> { ["abilita.json"] = abilities.ToJsonString(), ["classi.json"] = classes.ToJsonString() };
    }

    private static async Task<TestPlay?> Enter(Node host, Main main, List<string> failures)
    {
        if (main.Simulation?.Content is not { } content)
        {
            failures.Add("abilità: coi dati di prova la simulazione non si compone");
            return null;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaign = UnlockedAbilities.Of(CharacterCreation.Add(
            store.Create(Guid.NewGuid(), "Prova SNZ-297", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova", content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id,
                new CharacterLocation("test_play", 0f, 0f, 0f))).Value, content);
        store.Save(campaign, DateTimeOffset.Now);
        main.ContinueCampaign(campaign.CampaignId);
        await Physics(host, 2);
        if (main.World.GetChildCount() != 1 || main.World.GetChild(0) is not TestPlay play || play.PlayerCombat.Combatant is null || play.Dummy is not { } dummy)
        {
            failures.Add("abilità: con «Continua» la scena di prova non ha il personaggio che combatte");
            return null;
        }

        play.Player.PutBack(dummy.GlobalPosition + new Vector3(0f, 0f, 10f));
        play.Camera.SetLook(Mathf.Pi, 0f);
        await Physics(host, 6);
        return play;
    }

    private static async Task Keys(Node host, TestPlay play, List<string> failures)
    {
        var combat = play.PlayerCombat;
        var combatant = combat.Combatant!;
        var pool = combatant.Stamina;
        void Expect(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add($"abilità: {failure}");
            }
        }

        Expect(combatant.Abilities.InSlot(0) == new AbilityId(First) && combatant.Abilities.InSlot(1) == new AbilityId(Second) && pool is not null,
            $"i posti della classe hanno {combatant.Abilities.InSlot(0)} e {combatant.Abilities.InSlot(1)}, stamina {pool?.Current}");
        if (pool is null)
        {
            return;
        }

        var shoulder = play.Camera.Shoulder;
        var drawn = combat.IsWeaponDrawn;

        // Il dorsale toccato da solo: la spalla cambia al rilascio, e nessuna abilità.
        Button(JoyButton.LeftShoulder, true);
        Expect(play.Camera.Shoulder == shoulder, "premendo il dorsale la spalla cambia subito: deve aspettare il rilascio");
        Button(JoyButton.LeftShoulder, false);
        Expect(play.Camera.Shoulder == -shoulder && combat.AbilityUses == 0, $"toccando il dorsale la spalla è {play.Camera.Shoulder} (era {shoulder}), abilità {combat.AbilityUses}");
        shoulder = play.Camera.Shoulder;

        // X da solo resta a interagire.
        Button(JoyButton.X, true);
        Button(JoyButton.X, false);
        Expect(combat.AbilityUses == 0 && pool.Current == pool.Definition.Max, $"X senza il dorsale usa un'abilità ({combat.AbilityUses}, stamina {pool.Current})");

        // Dorsale tenuto + X: la prima abilità; al rilascio la spalla resta.
        Button(JoyButton.LeftShoulder, true);
        Button(JoyButton.X, true);
        Button(JoyButton.X, false);
        Button(JoyButton.LeftShoulder, false);
        await Physics(host, 1);
        Expect(combat.AbilityUses == 1 && !combatant.Abilities.IsReady(new AbilityId(First)) && pool.Current <= pool.Definition.Max - 59,
            $"dorsale + X: abilità {combat.AbilityUses}, prima pronta {combatant.Abilities.IsReady(new AbilityId(First))}, stamina {pool.Current}");
        Expect(play.Camera.Shoulder == shoulder, "dorsale + X: al rilascio del dorsale la spalla cambia");

        // R durante la ricarica: niente, e nessun avviso.
        Tap(Godot.Key.R);
        Expect(combat.AbilityUses == 1 && play.StaminaRefusals == 0, $"R in ricarica: abilità {combat.AbilityUses}, avvisi {play.StaminaRefusals}");

        // Dorsale tenuto + Y: la seconda abilità, e le armi non escono.
        Button(JoyButton.LeftShoulder, true);
        Button(JoyButton.Y, true);
        Button(JoyButton.Y, false);
        Button(JoyButton.LeftShoulder, false);
        await Physics(host, 1);
        var left = pool.Current;
        Expect(combat.AbilityUses == 2 && left < 30 && combat.IsWeaponDrawn == drawn,
            $"dorsale + Y: abilità {combat.AbilityUses}, stamina {left}, armi in mano {combat.IsWeaponDrawn} (prima {drawn})");

        // F senza la stamina che costa: non parte, non spende, e lo dice un avviso.
        await Physics(host, 15);
        var before = (pool.Current, Toasts: play.Toasts.Toasts.Count());
        Tap(Godot.Key.F);
        Expect(combat.AbilityUses == 2 && pool.Current >= before.Current && play.StaminaRefusals == 1 && play.Toasts.Toasts.Count() > before.Toasts,
            $"F con {before.Current:0.#} di stamina: abilità {combat.AbilityUses}, stamina {pool.Current:0.#}, avvisi {play.StaminaRefusals}, a schermo {play.Toasts.Toasts.Count()} (prima {before.Toasts})");
        GD.Print($"[test-game] abilità: {combat.AbilityUses} usate col controller, {play.StaminaRefusals} avvisi della stamina, spalla {play.Camera.Shoulder}");
    }

    private static void Button(JoyButton button, bool pressed) => Push(new InputEventJoypadButton { ButtonIndex = button, Pressed = pressed });

    private static void Tap(Key key)
    {
        Push(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        Push(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private static void Push(InputEvent inputEvent)
    {
        Input.ParseInputEvent(inputEvent);
        Input.FlushBufferedEvents();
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
