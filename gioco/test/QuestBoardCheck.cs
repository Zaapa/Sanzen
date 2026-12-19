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
/// Livello 2 di SNZ-368 (docs/BACHECA_QUEST.md §7 Q-5), dalla scena principale coi dati veri e la cartella di prova, da soli (decide questo PC). E
/// sul marcatore <c>bacheca</c> apre la bacheca, chiusa prima: i 6 fogli del personaggio appesi, il focus sul primo, i tasti disegnati in basso.
/// Il puntatore su un foglio lo alza; la croce e le frecce vanno da un foglio all'altro come sono appesi; Invio stacca il foglio e lo porta in
/// primo piano con «Prendi», A lo prende: il foglio ha il timbro «Preso» e il conto dice 1. Esc lo rimette sulla bacheca, Esc di nuovo chiude, e
/// il diario piccolo dell'HUD, nascosto a bacheca aperta, lo mostra col conto a zero. Al marcatore <c>bancone</c> l'invito è «Parla con la
/// segretaria» ed E apre il suo dialogo (SNZ-308): senza incarichi pronti dice che la bacheca è alle sue spalle, senza righe da consegnare; col
/// conto pieno il diario dice che è pronta e la segretaria ha la riga «Ho finito: …», che porta le monete del premio nello zaino e il suo grazie.
/// In inglese i testi sono inglesi, mai chiavi.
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
        bancone 4 1 0 guild_clerk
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

            if (!board.Invitation().Contains("bacheca", StringComparison.OrdinalIgnoreCase) || !desk.Invitation().Contains("segretaria", StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"bacheca: gli inviti sono «{board.Invitation()}» e «{desk.Invitation()}»");
            }

            if (screen.Visible || diary.Visible)
            {
                failures.Add("bacheca: la schermata o il diario dell'HUD si vedono prima di prendere qualcosa");
            }

            failures.AddRange(await TakeAtTheBoard(host, screen, board, diary, content));
            failures.AddRange(await TurnInAtTheDesk(host, main, desk, diary, quests, carried, characterId, content));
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
        if (!screen.Visible || screen.Notes.Count != wanted || screen.Detail.Visible)
        {
            failures.Add($"bacheca: E sulla bacheca apre {(screen.Visible ? "la bacheca" : "niente")} con {screen.Notes.Count} fogli, attesi {wanted}, e il foglio grande {(screen.Detail.Visible ? "aperto" : "chiuso")}");
            return failures;
        }

        if (screen.TitleLabel.Text is "" or "quest.board.title" || screen.Notes.Any(note => note.Title.Text is "" || note.Title.Text.StartsWith("quest.", StringComparison.Ordinal)))
        {
            failures.Add($"bacheca: il titolo o un foglio non è tradotto («{screen.TitleLabel.Text}»)");
        }

        if (screen.Notes.Any(note => note.Seals.Count < 1 || note.Stamp.Visible) || screen.Notes.Select(note => note.Tilt).Distinct().Count() < 2)
        {
            failures.Add("bacheca: i fogli liberi non hanno i sigilli, hanno un timbro o sono tutti dritti uguali");
        }

        // I tasti disegnati come nel resto del gioco: il simbolo del tasto in un riquadro, e una parola; nessuna chiave.
        var keys = screen.KeyHints.GetChildren().OfType<Label>().ToList();
        if (keys.Count(label => label.ThemeTypeVariation == "InviteKey" && label.Text.Length > 0) != 2 || keys.Any(label => label.Text.StartsWith("quest.", StringComparison.Ordinal)))
        {
            failures.Add($"bacheca: in basso i tasti sono «{string.Join(" ", keys.Select(label => label.Text))}», attesi due tasti disegnati con la loro parola");
        }

        if (screen.GetViewport().GuiGetFocusOwner() != screen.Notes[0] || !screen.Notes[0].Lifted)
        {
            failures.Add("bacheca: aperta, il focus non è sul primo foglio, alzato");
        }

        // Il puntatore su un foglio lo alza; uscito, torna giù.
        var hovered = screen.Notes[1];
        var home = hovered.Position;
        hovered.EmitSignal(Control.SignalName.MouseEntered);
        var lifted = hovered.Lifted && hovered.Position.Y < home.Y;
        hovered.EmitSignal(Control.SignalName.MouseExited);
        screen.Notes[0].GrabFocus();
        await Frames(host, 1);
        if (!lifted || hovered.Lifted)
        {
            failures.Add("bacheca: il puntatore su un foglio non lo alza, o uscito non lo rimette giù");
        }

        // La prima che non è una raccolta: il suo conto pieno lo dice il diario, non lo zaino. La croce va come i fogli sono appesi, tre per riga.
        var index = screen.Shown.ToList().FindIndex(notice => notice.Quest.Kind != QuestKind.Deliver);
        for (var step = 0; step < index / 3; step++)
        {
            await Send(host, new InputEventKey { Keycode = Key.Down, Pressed = true });
        }

        for (var step = 0; step < index % 3; step++)
        {
            await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.DpadRight, Pressed = true });
        }

        if (screen.GetViewport().GuiGetFocusOwner() != screen.Notes[index] || !screen.Notes[index].Lifted)
        {
            failures.Add($"bacheca: con la freccia e la croce il focus non arriva al foglio {index + 1} ({screen.GetViewport().GuiGetFocusOwner()?.Name})");
        }

        await Send(host, new InputEventKey { Keycode = Key.Enter, Pressed = true });
        if (screen.Opened?.Quest.Id != screen.Shown[index].Quest.Id || !screen.Detail.Visible || screen.GetViewport().GuiGetFocusOwner() != screen.ActionButton || screen.ActionButton.Disabled)
        {
            failures.Add("bacheca: Invio su un foglio libero non lo porta in primo piano col tasto «Prendi» acceso");
        }

        if (screen.NameLabel.Text.StartsWith("quest.", StringComparison.Ordinal) || screen.GoalLabel.Text.Length == 0 || screen.RewardRow.GetChildCount() == 0)
        {
            failures.Add("bacheca: il foglio in primo piano non dice il nome, l'obiettivo o il premio");
        }

        await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.A, Pressed = true });
        await Frames(host, 2);
        var taken = screen.Shown[index];
        if (taken.Standing != QuestStanding.Taken || !screen.SheetStamp.Visible || !screen.Notes[index].Stamp.Visible || screen.Notes[index].Stamp.Standing != QuestStanding.Taken
            || !screen.TakenLabel.Text.Contains("1/", StringComparison.Ordinal))
        {
            failures.Add($"bacheca: A su «Prendi» lascia il foglio {taken.Quest.Id.Value} {taken.Standing}, senza il timbro «Preso» o col conto «{screen.TakenLabel.Text}»");
        }

        if (diary.Visible)
        {
            failures.Add("bacheca: con la bacheca aperta si vede anche il diario dell'HUD, che la copre");
        }

        await Send(host, new InputEventKey { Keycode = Key.Escape, Pressed = true });
        if (!screen.Visible || screen.Detail.Visible || screen.GetViewport().GuiGetFocusOwner() != screen.Notes[index])
        {
            failures.Add("bacheca: Esc sul foglio in primo piano non lo rimette sulla bacheca col focus su di lui");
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

    private static async Task<List<string>> TurnInAtTheDesk(Node host, Main main, InteractionSpot desk, QuestDiary diary, MatchQuests quests, Sanzen.Gameplay.CarriedItems carried,
        Guid characterId, Sanzen.Core.Data.Registries.ContentDb content)
    {
        var failures = new List<string>();
        if (main.Dialogue is not { } talk)
        {
            failures.Add("bacheca: la scena non ha la finestra dei dialoghi");
            return failures;
        }

        // Senza incarichi pronti la segretaria dice che la bacheca è alle sue spalle, e non c'è niente da consegnare.
        desk.Use();
        await Frames(host, 2);
        if (!talk.Visible || talk.View?.TurnInNext is not null || talk.ChoiceButtons.Any(button => button.Name.ToString().StartsWith(DialogueScreen.TurnInPrefix, StringComparison.Ordinal))
            || talk.LineLabel.Text.StartsWith("dialogue.", StringComparison.Ordinal) || talk.SpeakerLabel.Text.StartsWith("merchant.", StringComparison.Ordinal))
        {
            failures.Add($"bacheca: E sul bancone senza incarichi pronti apre {(talk.Visible ? talk.View?.Node : "niente")}, con «{talk.SpeakerLabel.Text}: {talk.LineLabel.Text}»");
        }

        talk.Close();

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

        desk.Use();
        await Frames(host, 2);
        var row = talk.ChoiceButtons.FirstOrDefault(button => button.Name == DialogueScreen.TurnInPrefix + active.Quest.Value);
        var name = TranslationServer.Translate($"quest.{active.Quest.Value}.name").ToString();
        if (!talk.Visible || row is null || !row.Text.Contains(name, StringComparison.Ordinal) || row.Disabled || talk.GetViewport().GuiGetFocusOwner() != row)
        {
            failures.Add($"bacheca: col conto pieno la segretaria non ha la riga «Ho finito: {name}», accesa e col focus ({string.Join(" | ", talk.ChoiceButtons.Select(button => button.Text))})");
            talk.Close();
            return failures;
        }

        var coin = new ItemId(content.Parameters.Guild.CoinItem);
        var before = Coins(carried, coin);
        await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.A, Pressed = true });
        await Frames(host, 3);
        var reward = QuestJournals.CoinsOf(content.Quests.Get(active.Quest).Reward, content.Parameters.Guild, 1);
        if (Coins(carried, coin) - before != reward)
        {
            failures.Add($"bacheca: consegnato l'incarico dal dialogo lo zaino ha {Coins(carried, coin) - before} monete in più, attese {reward}");
        }

        if (talk.View?.Node != "thanks" || string.IsNullOrEmpty(talk.MessageLabel.Text) || diary.Visible
            || talk.ChoiceButtons.Any(button => button.Name.ToString().StartsWith(DialogueScreen.TurnInPrefix, StringComparison.Ordinal)))
        {
            failures.Add($"bacheca: dopo la consegna la segretaria è al nodo {talk.View?.Node}, il premio {(string.IsNullOrEmpty(talk.MessageLabel.Text) ? "non è detto" : "è detto")}, o l'incarico resta");
        }

        talk.Close();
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
        var keys = string.Join(" ", screen.KeyHints.GetChildren().OfType<Label>().Select(label => label.Text));
        if (screen.TitleLabel.Text == italian || screen.TitleLabel.Text.StartsWith("quest.", StringComparison.Ordinal) || keys.Contains("quest.", StringComparison.Ordinal)
            || screen.Notes.Any(note => note.Title.Text.StartsWith("quest.", StringComparison.Ordinal)))
        {
            failures.Add($"bacheca: in inglese il titolo è «{screen.TitleLabel.Text}» e i tasti «{keys}»");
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
