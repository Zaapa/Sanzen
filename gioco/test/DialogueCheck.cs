using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-308, dalla scena principale coi dati veri e la cartella di prova, da soli (decide questo PC): usare un mercante della
/// città (E sul suo invito) apre la finestra del dialogo, chiusa prima, col nome di chi parla, la battuta tradotta e le scelte che i dati
/// danno al personaggio (un fabbro vede «Anch'io lavoro il ferro» dal fabbro e non dall'erborista), col focus sulla prima. Con la
/// tastiera (freccia giù e Invio) si va al nodo dopo, col controller (A) si torna indietro, col clic su «Fammi vedere che cosa vendi» la
/// finestra si chiude e arriva il segnaposto del negozio. Di notte il fabbro comincia da un'altra battuta, ed Esc chiude. Ogni effetto
/// dei dati ha il suo gestore.
/// </summary>
public static class DialogueCheck
{
    private const string CampaignName = "Prova SNZ-308";
    private const string Town = "citta";
    private const string Smith = "blacksmith";
    private const string Herbalist = "herbalist";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        failures.AddRange(EveryEffectHasItsHandler(content));

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", new RaceId("human"), new ClassId("warrior"), new JobId("blacksmith"), new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        main.ContinueCampaign(campaignId);
        await Frames(host, 2);
        if (main.Dialogue is not { } screen || main.World.GetChild(0) is not TestPlay play || main.Interactions is not { } interactions || main.Levels is not { } levels)
        {
            failures.Add("dialoghi: con «Continua» la scena non ha la finestra del dialogo");
            Stop(host, main);
            return Told(failures);
        }

        var holder = new Node3D { Name = "DialogueSpots" };
        play.AddChild(holder);
        var spots = interactions.Place(levels.PlanOf(Town), holder, kind => kind == LevelMarkerKind.Merchant);
        var calendar = main.Simulation!.State.Calendar;
        try
        {
            if (screen.Visible)
            {
                failures.Add("dialoghi: la finestra è aperta prima di parlare con qualcuno");
            }

            calendar.MoveTo(calendar.Day, 12 * 60);
            failures.AddRange(await TalkByDay(host, play, screen, Spot(spots, Smith)));
            failures.AddRange(await TheHerbalistKnowsNoSmith(host, screen, Spot(spots, Herbalist)));

            calendar.MoveTo(calendar.Day, 22 * 60);
            Spot(spots, Smith)?.Use();
            await Frames(host, 2);
            if (!screen.Visible || screen.View?.Node != "night")
            {
                failures.Add($"dialoghi: alle 22 il fabbro comincia da «{screen.View?.Node}», atteso «night»");
            }

            await Send(host, new InputEventKey { Keycode = Key.Escape, Pressed = true });
            if (screen.Visible)
            {
                failures.Add("dialoghi: Esc non chiude la finestra");
            }
        }
        finally
        {
            play.RemoveChild(holder);
            holder.Free();
            Stop(host, main);
        }

        return Told(failures);
    }

    // L'esito si scrive subito, così si legge anche se la prova intera si ferma più avanti.
    private static List<string> Told(List<string> failures)
    {
        GD.Print(failures.Count == 0 ? "[test-game] dialoghi: riusciti" : $"[test-game] dialoghi: {failures.Count} falliti ({failures[0]})");
        return failures;
    }

    private static async Task<List<string>> TalkByDay(Node host, TestPlay play, DialogueScreen screen, InteractionSpot? smith)
    {
        var failures = new List<string>();
        if (smith is null)
        {
            failures.Add("dialoghi: in città non c'è il fabbro");
            return failures;
        }

        smith.Use();
        await Frames(host, 2);
        var ids = screen.ChoiceButtons.Select(button => button.Name.ToString()).ToList();
        if (!screen.Visible || screen.View?.Node != "greeting" || !ids.SequenceEqual(["shop", "colleague", "forge", "bye"]))
        {
            failures.Add($"dialoghi: E sul fabbro a mezzogiorno apre «{screen.View?.Node}» con le scelte {string.Join(", ", ids)} (visibile: {screen.Visible})");
            return failures;
        }

        if (screen.SpeakerLabel.Text != "il fabbro" || screen.LineLabel.Text.StartsWith("dialogue.", StringComparison.Ordinal)
            || screen.ChoiceButtons[1].Text != "Anch'io lavoro il ferro.")
        {
            failures.Add($"dialoghi: chi parla «{screen.SpeakerLabel.Text}», battuta «{screen.LineLabel.Text}», seconda scelta «{screen.ChoiceButtons[1].Text}»");
        }

        if (screen.GetViewport().GuiGetFocusOwner() != screen.ChoiceButtons[0] || play.GetNodeOrNull<PointerControl>("PointerControl") is not { IsScreenOpen: true })
        {
            failures.Add("dialoghi: aperta, la finestra non dà il focus alla prima scelta (e il puntatore resta al gioco)");
        }

        // Tastiera: giù e Invio scelgono «Anch'io lavoro il ferro».
        await Send(host, new InputEventKey { Keycode = Key.Down, Pressed = true });
        await Send(host, new InputEventKey { Keycode = Key.Enter, Pressed = true });
        await Frames(host, 1);
        if (screen.View?.Node != "colleague")
        {
            failures.Add($"dialoghi: freccia giù e Invio portano a «{screen.View?.Node}», atteso «colleague»");
        }

        // Controller: A sulla prima scelta, «Parliamo d'altro», torna al saluto.
        screen.ChoiceButtons.FirstOrDefault()?.GrabFocus();
        await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.A, Pressed = true });
        await Frames(host, 1);
        if (screen.View?.Node != "greeting")
        {
            failures.Add($"dialoghi: A su «Parliamo d'altro» porta a «{screen.View?.Node}», atteso «greeting»");
            return failures;
        }

        // Mouse: il clic su «Fammi vedere che cosa vendi» chiude la finestra e apre il negozio, oggi il suo segnaposto.
        var toasts = play.Toasts.Toasts.Count();
        screen.ChoiceButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 2);
        var texts = play.Toasts.Toasts.SelectMany(toast => toast.FindChildren("*", nameof(Label), true, false)).OfType<Label>().Select(label => label.Text).ToList();
        if (screen.Visible || play.Toasts.Toasts.Count() <= toasts || !texts.Contains("Negozio non ancora aperto (il fabbro)"))
        {
            failures.Add($"dialoghi: «vendi» lascia la finestra {(screen.Visible ? "aperta" : "chiusa")}, avvisi {string.Join(" | ", texts)}");
        }

        return failures;
    }

    private static async Task<List<string>> TheHerbalistKnowsNoSmith(Node host, DialogueScreen screen, InteractionSpot? herbalist)
    {
        var failures = new List<string>();
        if (herbalist is null)
        {
            failures.Add("dialoghi: in città non c'è l'erborista");
            return failures;
        }

        herbalist.Use();
        await Frames(host, 2);
        var ids = screen.ChoiceButtons.Select(button => button.Name.ToString()).ToList();
        if (!screen.Visible || !ids.SequenceEqual(["shop", "herbs", "bye"]))
        {
            failures.Add($"dialoghi: un fabbro dall'erborista vede le scelte {string.Join(", ", ids)}, attese shop, herbs, bye");
        }

        screen.Close();
        await Frames(host, 1);
        return failures;
    }

    private static List<string> EveryEffectHasItsHandler(Sanzen.Core.Data.Registries.ContentDb content)
    {
        var (_, effects) = GameComposition.Dialogues(content, _ => { });
        return
        [
            .. typeof(DialogueEffectDef).GetCustomAttributes(typeof(JsonDerivedTypeAttribute), false).Cast<JsonDerivedTypeAttribute>()
                .Select(attribute => (string)attribute.TypeDiscriminator!)
                .Where(type => !effects.Handles(type))
                .Select(type => $"dialoghi: l'effetto {type} non ha un gestore in GameComposition"),
        ];
    }

    private static InteractionSpot? Spot(IReadOnlyList<InteractionSpot> spots, string merchant) => spots.FirstOrDefault(spot => spot.Marker?.Id == merchant);

    private static async Task Send(Node host, InputEvent pressed)
    {
        Input.ParseInputEvent(pressed);
        await Frames(host, 1);
        var released = (InputEvent)pressed.Duplicate();
        switch (released)
        {
            case InputEventKey key:
                key.Pressed = false;
                break;
            case InputEventJoypadButton joy:
                joy.Pressed = false;
                break;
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
