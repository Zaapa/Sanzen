using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-368 (docs/BACHECA_QUEST.md §7 Q-5), dalla scena principale coi dati veri e la cartella di prova, da soli (decide questo PC): E
/// sul marcatore <c>bacheca</c> apre la schermata della bacheca, chiusa prima, coi 6 annunci del personaggio e il focus sul primo; con la tastiera
/// (freccia giù) il focus scende, con Invio si va al tasto «Prendi», col controller (A) si prende: l'annuncio è preso. Esc chiude, e il diario
/// piccolo dell'HUD, nascosto a bacheca aperta, lo mostra col conto a zero. Al marcatore <c>bancone</c> la stessa schermata è il bancone della segretaria, con le quest
/// prese: col conto non pieno «Consegna» è spento; col conto pieno il diario dice che è pronta e il clic su «Consegna» porta le monete del
/// premio nello zaino. In inglese i testi sono inglesi, mai chiavi.
/// </summary>
public static class QuestBoardCheck
{
    /// <summary>Il nome della prova per <c>strumenti/test-game -Solo</c>.</summary>
    public const string SoloName = "bacheca";

    private const string CampaignName = "Prova SNZ-368";

    // Una sala di prova coi due marcatori della gilda: le prove non dipendono da come la gilda è costruita.
    private const string Hall = """
        sanzen-livello 1
        nome gilda_prova
        tipo edificio
        dimensioni 6 4 6

        legenda
        P pavimento_pietra_scura

        strato 0
        PPPPPP
        PPPPPP
        PPPPPP
        PPPPPP
        PPPPPP
        PPPPPP

        marcatori
        uscita sud 2 1 5
        bacheca 1 1 0
        bancone 4 1 0
        """;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var characterId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(memberId, "Prova"), "Prova", new RaceId("human"), new ClassId("warrior"), new JobId("blacksmith"), new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        main.ContinueCampaign(campaignId);
        await Frames(host, 3);
        if (main.QuestBoard is not { } screen || main.World.GetChild(0) is not TestPlay play || play.GetNodeOrNull<MatchSync>("Match")?.Quests is not { } quests
            || play.GetNodeOrNull<QuestDiary>("QuestDiary") is not { } diary || main.Interactions is not { } interactions || main.Levels is not { } levels || play.Play?.Carried is not { } carried)
        {
            failures.Add("bacheca: con «Continua» la scena non ha la schermata della bacheca, il diario dell'HUD o la bacheca in partita");
            Stop(host, main);
            return Told(failures);
        }

        var errors = new List<ContentError>();
        var hall = LevelReader.Read("prova/gilda_prova.livello", Hall, errors);
        if (hall is null || errors.Count > 0)
        {
            failures.Add($"bacheca: la sala di prova non si legge ({string.Join("; ", errors)})");
            Stop(host, main);
            return Told(failures);
        }

        var holder = new Node3D { Name = "QuestSpots" };
        play.AddChild(holder);
        var spots = interactions.Place(levels.PlanOf(hall), holder, kind => kind is LevelMarkerKind.QuestBoard or LevelMarkerKind.QuestDesk);
        var board = spots.FirstOrDefault(spot => spot.Marker?.Kind == LevelMarkerKind.QuestBoard);
        var desk = spots.FirstOrDefault(spot => spot.Marker?.Kind == LevelMarkerKind.QuestDesk);
        try
        {
            if (board is null || desk is null)
            {
                failures.Add("bacheca: i marcatori «bacheca» e «bancone» non hanno la loro interazione");
                return Told(failures);
            }

            if (!board.Invitation().Contains("bacheca", StringComparison.OrdinalIgnoreCase) || desk.Invitation().Contains('.', StringComparison.Ordinal))
            {
                failures.Add($"bacheca: gli inviti sono «{board.Invitation()}» e «{desk.Invitation()}»");
            }

            if (screen.Visible || diary.Visible)
            {
                failures.Add("bacheca: la schermata o il diario dell'HUD si vedono prima di prendere qualcosa");
            }

            failures.AddRange(await TakeAtTheBoard(host, screen, board, diary, content));
            failures.AddRange(await TurnInAtTheDesk(host, main, screen, desk, diary, quests, carried, characterId, content));
            failures.AddRange(await InEnglish(host, screen, board));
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
        GD.Print(failures.Count == 0 ? "[test-game] bacheca: riuscita" : $"[test-game] bacheca: {failures.Count} falliti ({failures[0]})");
        return failures;
    }

    private static async Task<List<string>> TakeAtTheBoard(Node host, QuestBoardScreen screen, InteractionSpot board, QuestDiary diary, Sanzen.Core.Data.Registries.ContentDb content)
    {
        var failures = new List<string>();
        board.Use();
        await Frames(host, 2);
        var wanted = content.Parameters.Guild.BoardNotices + content.Parameters.Guild.BoardBounties + content.Parameters.Guild.BoardContracts;
        if (!screen.Visible || screen.Mode != QuestScreenMode.Board || screen.NoticeButtons.Count != wanted)
        {
            failures.Add($"bacheca: E sulla bacheca apre {(screen.Visible ? screen.Mode.ToString() : "niente")} con {screen.NoticeButtons.Count} annunci, attesi {wanted}");
            return failures;
        }

        if (screen.TitleLabel.Text is "" or "quest.board.title" || screen.NoticeButtons.Any(button => button.Text.StartsWith("quest.", StringComparison.Ordinal)))
        {
            failures.Add($"bacheca: il titolo o un annuncio non è tradotto («{screen.TitleLabel.Text}»)");
        }

        if (screen.GetViewport().GuiGetFocusOwner() != screen.NoticeButtons[0])
        {
            failures.Add("bacheca: aperta, il focus non è sul primo annuncio");
        }

        // La prima che non è una raccolta: il suo conto pieno lo dice il diario, non lo zaino.
        var index = screen.Shown.ToList().FindIndex(notice => notice.Quest.Kind != QuestKind.Deliver);
        for (var step = 0; step < index; step++)
        {
            await Send(host, new InputEventKey { Keycode = Key.Down, Pressed = true });
        }

        if (screen.GetViewport().GuiGetFocusOwner() != screen.NoticeButtons[index] || screen.Selected?.Quest.Id != screen.Shown[index].Quest.Id)
        {
            failures.Add($"bacheca: con la freccia giù il focus non arriva all'annuncio {index + 1}, o il dettaglio non lo segue");
        }

        await Send(host, new InputEventKey { Keycode = Key.Enter, Pressed = true });
        if (screen.GetViewport().GuiGetFocusOwner() != screen.ActionButton || screen.ActionButton.Disabled)
        {
            failures.Add("bacheca: Invio su un annuncio libero non porta al tasto «Prendi», acceso");
        }

        await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.A, Pressed = true });
        await Frames(host, 2);
        var taken = screen.Shown[index];
        if (taken.Standing != QuestStanding.Taken)
        {
            failures.Add($"bacheca: A su «Prendi» lascia l'annuncio {taken.Quest.Id.Value} {taken.Standing}");
        }

        if (diary.Visible)
        {
            failures.Add("bacheca: con la bacheca aperta si vede anche il diario dell'HUD, che la copre");
        }

        await Send(host, new InputEventKey { Keycode = Key.Escape, Pressed = true });
        if (screen.Visible)
        {
            failures.Add("bacheca: Esc non chiude la bacheca");
        }

        if (!diary.Visible || diary.Lines.Count != 1 || !diary.Lines[0].Text.Contains($"0/{taken.Goal}", StringComparison.Ordinal))
        {
            failures.Add($"bacheca: presa la quest e chiusa la bacheca, il diario dell'HUD dice «{string.Join(" | ", diary.Lines.Select(line => line.Text))}», atteso il conto 0/{taken.Goal}");
        }

        return failures;
    }

    private static async Task<List<string>> TurnInAtTheDesk(Node host, Main main, QuestBoardScreen screen, InteractionSpot desk, QuestDiary diary, MatchQuests quests, Sanzen.Gameplay.CarriedItems carried,
        Guid characterId, Sanzen.Core.Data.Registries.ContentDb content)
    {
        var failures = new List<string>();
        desk.Use();
        await Frames(host, 2);
        if (!screen.Visible || screen.Mode != QuestScreenMode.Desk || screen.NoticeButtons.Count != 1)
        {
            failures.Add($"bacheca: E sul bancone apre {(screen.Visible ? screen.Mode.ToString() : "niente")} con {screen.NoticeButtons.Count} quest, attesa 1");
            return failures;
        }

        if (!screen.ActionButton.Disabled)
        {
            failures.Add("bacheca: al bancone «Consegna» è acceso col conto non pieno");
        }

        // Il conto pieno, come dopo le uccisioni: le regole lo segnano sul diario e chi decide lo dice.
        var journals = main.Simulation!.State.Quests;
        var journal = journals.JournalOf(characterId)!;
        var active = journal.Active[0];
        var goal = QuestJournals.GoalOf(content.Quests.Get(active.Quest));
        journals.Load(characterId, journal with { Active = [active with { Count = goal }] });
        quests.OnCounted([characterId]);
        await Frames(host, 2);
        if (diary.Lines.Count != 1 || !diary.Lines[0].Text.Contains($"{goal}/{goal}", StringComparison.Ordinal) || !diary.IsReady(0))
        {
            failures.Add($"bacheca: col conto pieno il diario dice «{string.Join(" | ", diary.Lines.Select(line => line.Text))}», non che è pronta");
        }

        if (screen.ActionButton.Disabled)
        {
            failures.Add("bacheca: al bancone «Consegna» resta spento col conto pieno");
            return failures;
        }

        var coin = new ItemId(content.Parameters.Guild.CoinItem);
        var before = Coins(carried, coin);
        screen.ActionButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 3);
        var reward = QuestJournals.CoinsOf(content.Quests.Get(active.Quest).Reward, content.Parameters.Guild, 1);
        if (Coins(carried, coin) - before != reward)
        {
            failures.Add($"bacheca: consegnata la quest lo zaino ha {Coins(carried, coin) - before} monete in più, attese {reward}");
        }

        if (screen.NoticeButtons.Count != 0 || diary.Visible || string.IsNullOrEmpty(screen.MessageLabel.Text))
        {
            failures.Add("bacheca: dopo la consegna il bancone ha ancora la quest, il diario si vede o il premio non è detto");
        }

        screen.Close();
        return failures;
    }

    private static async Task<List<string>> InEnglish(Node host, QuestBoardScreen screen, InteractionSpot board)
    {
        var failures = new List<string>();
        board.Use();
        await Frames(host, 2);
        var italian = screen.TitleLabel.Text;
        Localization.SetLanguage("en", persist: false);
        await Frames(host, 2);
        if (screen.TitleLabel.Text == italian || screen.TitleLabel.Text.StartsWith("quest.", StringComparison.Ordinal) || screen.ActionButton.Text.StartsWith("quest.", StringComparison.Ordinal))
        {
            failures.Add($"bacheca: in inglese il titolo è «{screen.TitleLabel.Text}» e il tasto «{screen.ActionButton.Text}»");
        }

        Localization.SetLanguage("it", persist: false);
        screen.Close();
        return failures;
    }

    private static int Coins(Sanzen.Gameplay.CarriedItems carried, ItemId coin) => carried.Inventory.Slots.Where(pile => pile?.ItemId == coin).Sum(pile => pile!.Quantity);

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
