using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;
using FileAccess = Godot.FileAccess;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-013 e SNZ-195, dalla scena principale coi dati veri e la cartella di prova (<c>--saves-dir</c>):
/// «Nuova partita» apre prima il salvataggio col nome proposto, poi la schermata del personaggio a tutto schermo con le schede
/// (LB e RB, Q ed E); «Indietro» torna di un passo e annullare non scrive niente; razze e job sono riquadri coi nomi e
/// le descrizioni dei registri, tradotti, e la classe non si sceglie (SNZ-352: niente riquadri né titolo, la scheda è «Razza e job», sotto il job
/// «non si cambia più»); «Crea» è disattivato col nome vuoto e si attiva
/// scrivendolo con la tastiera; «Crea» salva la partita col personaggio (razza, la classe di partenza e il job come ID) e
/// porta alla scena di prova, una volta sola; la partita compare in «Continua».
/// Poi una classe di prova, messa per prima in <c>classi.json</c> in una cartella dati di prova, diventa la classe di partenza senza toccare il
/// codice, e la schermata continua a non offrire classi.
/// </summary>
public static class CharacterCreationCheck
{
    private const string DataDirectory = "res://dati";
    private const string CampaignName = "Valle {name}";
    private const string ProposedName = "Partita 1";
    private const string CharacterName = "Aiko";
    private const string TestClass = "test_mage";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"creazione: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        try
        {
            Localization.SetLanguage("it", persist: false);
            failures.AddRange(await TheTwoStepsGoBackAndLeaveNothing(host, mainScene));
            failures.AddRange(await TheFieldKeepsSixteenCleanedCharacters(host, mainScene));
            failures.AddRange(await CreateSavesTheCharacterAndOpensTheTestScene(host, mainScene));
            failures.AddRange(await TheNewCampaignIsInContinue(host, mainScene));
            failures.AddRange(await ATestClassAppearsWithoutTouchingTheCode(host, mainScene));
        }
        finally
        {
            DeleteDirectory(campaigns);
            Localization.SetLanguage("it", persist: false);
        }

        return failures;
    }

    // SNZ-195: «Nuova partita» è in due passi, il salvataggio e poi il personaggio; «Indietro» torna di un passo, e annullare non
    // scrive niente. Col solo controller, con la tastiera e il mouse; LB e RB (Q ed E fuori dal campo del nome) cambiano scheda.
    private static async Task<List<string>> TheTwoStepsGoBackAndLeaveNothing(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene);
        if (main.Menu is not { } menu)
        {
            failures.Add("creazione: la scena principale non mostra il menu");
            Stop(host, main);
            return failures;
        }

        var save = menu.NewGameScreen;
        var screen = menu.CharacterCreation;
        menu.NewGameButton.GrabFocus();
        Press(menu, "ui_accept");
        if (!save.Visible || screen.Visible || menu.Home.Visible || Focus(menu) != save.NameEdit)
        {
            failures.Add($"creazione: «Nuova partita» non apre prima il salvataggio col focus sul nome della partita (focus: {Focus(menu)?.Name}, personaggio aperto: {screen.Visible})");
        }

        if (save.NameEdit.Text != ProposedName || save.NameEdit.GetSelectedText() != ProposedName || save.NextButton.Disabled)
        {
            failures.Add($"creazione: il nome proposto è «{save.NameEdit.Text}» (selezionato «{save.NameEdit.GetSelectedText()}»), atteso «{ProposedName}» tutto selezionato e «Avanti» attivo");
        }

        // Dal pulsante «Indietro» del salvataggio, col tasto di annullamento (Esc, B del controller).
        save.BackButton.GrabFocus();
        Press(menu, "ui_cancel");
        if (save.Visible || !menu.Home.Visible || Focus(menu) != menu.NewGameButton)
        {
            failures.Add("creazione: «annulla» nel salvataggio non torna al menu col focus su «Nuova partita»");
        }

        // «Avanti»: la schermata del personaggio, a tutto schermo, col focus sul nome del personaggio e la prima scheda aperta.
        menu.NewGameButton.GrabFocus();
        Press(menu, "ui_accept");
        save.NameEdit.Text = string.Empty;
        save.NameEdit.EmitSignal(LineEdit.SignalName.TextChanged, string.Empty);
        if (!save.NextButton.Disabled)
        {
            failures.Add("creazione: col nome della partita vuoto «Avanti» è attivo");
        }

        save.NameEdit.GrabFocus();
        await Type(host, save.NameEdit, "Valle");
        save.NextButton.GrabFocus();
        Press(menu, "ui_accept");
        if (!screen.Visible || save.Visible || Focus(menu) != screen.CharacterNameEdit || screen.CurrentTab != CreationTab.Lineage || screen.CampaignName != "Valle")
        {
            failures.Add($"creazione: «Avanti» non apre il personaggio col focus sul suo nome nella prima scheda (focus: {Focus(menu)?.Name}, scheda {screen.CurrentTab}, partita «{screen.CampaignName}»)");
        }

        if (screen.GetParent() != menu || screen.AnchorRight != 1f || screen.AnchorBottom != 1f)
        {
            failures.Add($"creazione: la schermata del personaggio non è a tutto schermo (sta in {screen.GetParent()?.Name})");
        }

        Press(menu, "ui_down");
        if (Focus(menu) != screen.RaceButtons.FirstOrDefault())
        {
            failures.Add($"creazione: giù dal nome del personaggio il focus è su {Focus(menu)?.Name}, attesa la razza");
        }

        // Le schede col controller: RB avanti, LB indietro, e prima della prima l'ultima; il focus va nella scheda aperta.
        foreach (var (button, expected) in new[] { (JoyButton.RightShoulder, CreationTab.BodyAndFace), (JoyButton.RightShoulder, CreationTab.Hair), (JoyButton.LeftShoulder, CreationTab.BodyAndFace), (JoyButton.LeftShoulder, CreationTab.Lineage), (JoyButton.LeftShoulder, CreationTab.Clothes) })
        {
            await JoypadButton(host, button);
            if (screen.CurrentTab != expected || Focus(menu) is not { } owner || !screen.TabList(expected).IsAncestorOf(owner))
            {
                failures.Add($"creazione: {button} porta alla scheda {screen.CurrentTab} col focus su {Focus(menu)?.Name}, attesa {expected} col focus dentro");
            }
        }

        // Con la tastiera, fuori dal campo del nome: E avanti, Q indietro. Nel campo Q ed E si scrivono.
        await PressKey(host, Key.E);
        if (screen.CurrentTab != CreationTab.Lineage)
        {
            failures.Add($"creazione: E dopo l'ultima scheda porta a {screen.CurrentTab}, attesa la prima");
        }

        await PressKey(host, Key.Q);
        if (screen.CurrentTab != CreationTab.Clothes)
        {
            failures.Add($"creazione: Q dalla prima scheda porta a {screen.CurrentTab}, attesa l'ultima");
        }

        screen.ShowTab(CreationTab.Lineage);
        screen.CharacterNameEdit.GrabFocus();
        await Type(host, screen.CharacterNameEdit, "Qe");
        if (screen.CurrentTab != CreationTab.Lineage || screen.CharacterNameEdit.Text != "Qe")
        {
            failures.Add($"creazione: scrivendo «Qe» nel nome la scheda è {screen.CurrentTab} e il nome «{screen.CharacterNameEdit.Text}»");
        }

        // Col mouse si cambia scheda sulla sua linguetta: il focus che stava nella scheda chiusa passa alla nuova.
        screen.RaceButtons[0].GrabFocus();
        screen.Tabs.CurrentTab = (int)CreationTab.Hair;
        if (Focus(menu) is not { } inHair || !screen.TabList(CreationTab.Hair).IsAncestorOf(inHair))
        {
            failures.Add($"creazione: cambiando scheda col mouse il focus resta su {Focus(menu)?.Name}, fuori dalla scheda aperta");
        }

        // «Indietro» dal personaggio torna al salvataggio, col nome scritto; il personaggio resta com'era.
        screen.BackButton.GrabFocus();
        Press(menu, "ui_cancel");
        if (screen.Visible || !save.Visible || menu.Home.Visible || Focus(menu) != save.NameEdit || save.NameEdit.Text != "Valle")
        {
            failures.Add($"creazione: «annulla» nel personaggio non torna al salvataggio col nome scritto (focus: {Focus(menu)?.Name}, nome «{save.NameEdit.Text}»)");
        }

        save.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (screen.CharacterNameEdit.Text != "Qe")
        {
            failures.Add($"creazione: tornando avanti il nome del personaggio è «{screen.CharacterNameEdit.Text}», atteso quello di prima");
        }

        // Esc vero della tastiera dentro il campo del nome: un colpo solo torna indietro di un passo, e ancora uno al menu.
        screen.CharacterNameEdit.GrabFocus();
        await PressKey(host, Key.Escape);
        if (screen.Visible || !save.Visible || Focus(menu) != save.NameEdit)
        {
            failures.Add("creazione: dal campo del nome del personaggio un Esc della tastiera non torna al salvataggio");
        }

        await PressKey(host, Key.Escape);
        if (save.Visible || !menu.Home.Visible || Focus(menu) != menu.NewGameButton)
        {
            failures.Add("creazione: dal campo del nome della partita un Esc della tastiera non torna al menu col focus su «Nuova partita»");
        }

        // Col controller vero: A su «Nuova partita» e su «Avanti», croce giù dal nome, B nel campo indietro al primo colpo.
        menu.NewGameButton.GrabFocus();
        await JoypadButton(host, JoyButton.A);
        if (Focus(menu) != save.NameEdit || save.NameEdit.Text != ProposedName)
        {
            failures.Add($"creazione: A su «Nuova partita» non porta al nome proposto della partita (focus: {Focus(menu)?.Name}, «{save.NameEdit.Text}»)");
        }

        save.NextButton.GrabFocus();
        await JoypadButton(host, JoyButton.A);
        if (Focus(menu) != screen.CharacterNameEdit || screen.CharacterNameEdit.Text.Length != 0)
        {
            failures.Add($"creazione: A su «Avanti» non porta al nome del personaggio, vuoto per una partita nuova (focus: {Focus(menu)?.Name}, «{screen.CharacterNameEdit.Text}»)");
        }

        await JoypadButton(host, JoyButton.DpadDown);
        if (Focus(menu) != screen.RaceButtons.FirstOrDefault())
        {
            failures.Add($"creazione: la croce giù dal nome del personaggio porta a {Focus(menu)?.Name}, attesa la razza");
        }

        screen.CharacterNameEdit.GrabFocus();
        await JoypadButton(host, JoyButton.B);
        if (screen.Visible || !save.Visible)
        {
            failures.Add("creazione: dal campo del nome B del controller non torna al salvataggio al primo colpo");
        }

        await JoypadButton(host, JoyButton.B);
        if (save.Visible || !menu.Home.Visible || Focus(menu) != menu.NewGameButton)
        {
            failures.Add("creazione: dal campo del nome della partita B del controller non torna al menu al primo colpo");
        }

        // Annullare non lascia partite a metà.
        var left = new CampaignStore(SaveLocation.OpenStorage(), main.Simulation!.Content).List();
        if (left.Count != 0 || !menu.ContinueButton.Disabled)
        {
            failures.Add($"creazione: dopo aver annullato le partite su disco sono {left.Count}, attesa nessuna");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> CreateSavesTheCharacterAndOpensTheTestScene(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene);
        if (main.Menu is not { } menu)
        {
            failures.Add("creazione: la scena principale non mostra il menu");
            Stop(host, main);
            return failures;
        }

        var screen = menu.CharacterCreation;
        var save = menu.NewGameScreen;
        menu.NewGameButton.GrabFocus();
        Press(menu, "ui_accept");

        // Il nome della partita si scrive con la tastiera vera, al posto di quello proposto.
        await Type(host, save.NameEdit, CampaignName);
        if (save.NameEdit.Text != CampaignName)
        {
            failures.Add($"creazione: scrivendo con la tastiera il nome della partita è «{save.NameEdit.Text}»");
            save.NameEdit.Text = CampaignName;
            save.NameEdit.EmitSignal(LineEdit.SignalName.TextChanged, CampaignName);
        }

        save.NextButton.GrabFocus();
        Press(menu, "ui_accept");

        // Gli elenchi sono quelli dei registri, nell'ordine dei file, tradotti, con le descrizioni.
        var choices = screen.Choices;
        var content = main.Simulation!.Content;
        if (!choices.Races.Select(choice => choice.Id).SequenceEqual(content.Races.All.Select(race => race.Id.Value))
            || !choices.Jobs.Select(choice => choice.Id).SequenceEqual(content.Jobs.All.Select(job => job.Id.Value)))
        {
            failures.Add("creazione: le voci della schermata non sono quelle dei registri, nell'ordine dei file");
        }

        if (screen.RaceButtons.Count != 1 || !screen.RaceButtons[0].ButtonPressed || screen.RaceButtons.Concat(screen.JobButtons).Any(button => button is not ChoiceCard))
        {
            failures.Add($"creazione: la razza della MVP non è una sola e già scelta ({screen.RaceButtons.Count})");
        }

        if (screen.JobButtons.Count != 2)
        {
            failures.Add($"creazione: attesi 2 job, sono {screen.JobButtons.Count}");
        }

        // SNZ-352 (la persona, 19/12/2026): la classe non si sceglie più alla creazione, né coi riquadri né coi titoli; sotto il job resta che non si cambia.
        failures.AddRange(NoClassIsOffered(screen));
        var jobTitle = screen.GetNode<Label>("Margin/Rows/Columns/Form/Tabs/Lineage/List/JobTitle");
        if (jobTitle.Atr(jobTitle.Text) != "Job (non si cambia più)")
        {
            failures.Add($"creazione: sopra i job c'è «{jobTitle.Atr(jobTitle.Text)}»");
        }

        if (screen.Tabs.GetTabTitle((int)CreationTab.Lineage) is var lineage && screen.Tabs.Atr(lineage) != "Razza e job")
        {
            failures.Add($"creazione: la prima scheda si chiama «{screen.Tabs.Atr(lineage)}»");
        }

        failures.AddRange(ShownTexts(screen, "it", "Fabbro", "Alchimista"));
        Localization.SetLanguage("en", persist: false);
        failures.AddRange(ShownTexts(screen, "en", "Blacksmith", "Alchemist"));
        Localization.SetLanguage("it", persist: false);
        if (screen.CharacterNameTitle.Text != $"Nome del personaggio (da 1 a {Sanzen.Core.Save.CharacterName.MaxLength} caratteri)")
        {
            failures.Add($"creazione: il titolo del nome è «{screen.CharacterNameTitle.Text}»");
        }

        // Col nome del personaggio vuoto «Crea» è disattivato; si scrive con la tastiera vera.
        if (!screen.CreateButton.Disabled)
        {
            failures.Add("creazione: col nome del personaggio vuoto «Crea» è attivo");
        }

        screen.CharacterNameEdit.GrabFocus();
        await Type(host, screen.CharacterNameEdit, "  " + CharacterName);
        if (screen.CharacterNameEdit.Text.Trim() != CharacterName)
        {
            failures.Add($"creazione: scrivendo con la tastiera il nome del personaggio è «{screen.CharacterNameEdit.Text}»");
            screen.CharacterNameEdit.Text = CharacterName;
            screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, CharacterName);
        }

        if (screen.CreateButton.Disabled)
        {
            failures.Add("creazione: col nome della partita e quello del personaggio scritti «Crea» è disattivato");
        }

        // Un a capo e un carattere invisibili messi col cursore (o incollati) non restano nel nome.
        screen.CharacterNameEdit.InsertTextAtCaret("\u200B\n");
        if (screen.CreateButton.Disabled)
        {
            failures.Add("creazione: con caratteri invisibili in coda al nome «Crea» si disattiva");
        }

        // Il secondo job, col controller (conferma sul pulsante). La classe è quella di partenza: la prima classe base del file (SNZ-352).
        var startingClass = screen.Choices.StartingClass ?? string.Empty;
        var chosenJob = screen.Choices.Jobs[^1].Id;
        screen.JobButtons[^1].GrabFocus();
        Press(menu, "ui_accept");
        if (screen.JobButtons[0].ButtonPressed || !screen.JobButtons[^1].ButtonPressed)
        {
            failures.Add("creazione: la conferma non sceglie il job, uno solo");
        }

        // «Crea», due volte nello stesso fotogramma: una partita sola e una sola scena di prova.
        screen.CreateButton.GrabFocus();
        Press(menu, "ui_accept");
        screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (main.Menu is not null || main.World.GetChildCount() != 1 || main.World.GetChild(0).GetNodeOrNull<PlayerController>("Player") is null)
        {
            failures.Add($"creazione: «Crea» non porta a una sola scena di prova col personaggio (scene sotto World: {main.World.GetChildCount()})");
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var entries = store.List();
        if (entries.Count != 1 || entries[0].Campaign is not { } campaign)
        {
            failures.Add($"creazione: dopo «Crea» le partite salvate sono {entries.Count}, attesa una");
        }
        else
        {
            var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid).Value;
            if (campaign.Name != CampaignName || campaign.Characters.Count != 1)
            {
                failures.Add($"creazione: la partita salvata è «{campaign.Name}» con {campaign.Characters.Count} personaggi");
            }
            else
            {
                var character = campaign.Characters[0];
                if (character.Name != CharacterName
                    || character.Race != content.Races.All[0].Id
                    || character.CharacterClass != new ClassId(startingClass)
                    || character.Job != new JobId(chosenJob)
                    || character.MemberId != settings.MemberId
                    || campaign.Members.All(member => member.MemberId != settings.MemberId))
                {
                    failures.Add($"creazione: il personaggio salvato è {character}");
                }
            }

            // Nel file razza, classe e job sono ID; la classe è quella di partenza, senza punti (SNZ-352).
            var json = JsonNode.Parse(File.ReadAllText(Path.Combine(SaveLocation.ResolveRoot(), CampaignStore.PathOf(campaign.CampaignId))))!;
            var saved = json["characters"]![0]!;
            if (saved["race"]?.GetValue<string>() != content.Races.All[0].Id.Value
                || saved["characterClass"]?.GetValue<string>() != startingClass
                || saved["classes"] is JsonArray { Count: > 0 }
                || saved["job"]?.GetValue<string>() != chosenJob)
            {
                failures.Add($"creazione: nel file il personaggio non ha razza, classe e job come ID: {saved.ToJsonString()}");
            }
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> TheNewCampaignIsInContinue(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene);
        if (main.Menu is not { } menu)
        {
            failures.Add("creazione: al riavvio la scena principale non mostra il menu");
            Stop(host, main);
            return failures;
        }

        if (menu.ContinueButton.Disabled)
        {
            failures.Add("creazione: dopo la creazione «Continua» è disattivato");
        }

        // Il nome proposto è il primo libero: la partita creata ha un altro nome, quindi è ancora il primo.
        menu.NewGameButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (menu.NewGameScreen.NameEdit.Text != ProposedName)
        {
            failures.Add($"creazione: con la partita «{CampaignName}» il nome proposto è «{menu.NewGameScreen.NameEdit.Text}», atteso «{ProposedName}»");
        }

        menu.NewGameScreen.BackButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.ContinueButton.GrabFocus();
        Press(menu, "ui_accept");
        var rows = menu.ContinueScreen.RowTexts;
        if (rows.Count != 1 || rows[0] != $"{CampaignName} · giorno 1")
        {
            failures.Add($"creazione: «Continua» non mostra la partita creata: {string.Join(" | ", rows)}");
        }

        Stop(host, main);
        return failures;
    }

    // RNF-06 e SNZ-352: una classe di prova messa per prima in classi.json (in una cartella dati di prova) diventa la classe di partenza, senza
    // toccare il codice né i dati veri del gioco; la schermata continua a non offrire classi.
    private static async Task<List<string>> ATestClassAppearsWithoutTouchingTheCode(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var classes = JsonNode.Parse(FileAccess.GetFileAsString($"{DataDirectory}/classi.json"))!.AsObject();
        classes["entries"]!.AsArray().Insert(0, new JsonObject { ["id"] = TestClass });
        var main = mainScene.Instantiate<Main>();
        main.ContentSource = MemoryContentSource.FromDirectory(DataDirectory, new Dictionary<string, string> { ["classi.json"] = classes.ToJsonString() });
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            if (main.Menu is not { } menu)
            {
                failures.Add("creazione: con la classe di prova la scena principale non mostra il menu (dati non validi?)");
                return failures;
            }

            menu.NewGameButton.GrabFocus();
            Press(menu, "ui_accept");
            menu.NewGameScreen.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
            var screen = menu.CharacterCreation;
            if (screen.Choices.StartingClass != TestClass || screen.StartingClass != TestClass)
            {
                failures.Add($"creazione: con la classe di prova per prima la classe di partenza è {screen.Choices.StartingClass} (la schermata crea con {screen.StartingClass})");
            }

            failures.AddRange(NoClassIsOffered(screen));
        }
        finally
        {
            Stop(host, main);
        }

        return failures;
    }

    // SNZ-352: nella scheda della razza e del job nessun riquadro e nessun titolo della classe.
    private static List<string> NoClassIsOffered(CharacterCreationScreen screen)
    {
        var lineage = screen.TabList(CreationTab.Lineage);
        var cards = lineage.FindChildren("*", string.Empty, true, false).OfType<ChoiceCard>().Count();
        var expected = screen.RaceButtons.Count + screen.JobButtons.Count;
        var titles = lineage.FindChildren("*", nameof(Label), true, false).Cast<Label>().Where(label => label.Text == "menu.create.class").Count();
        return cards == expected && lineage.FindChild("Classes", true, false) is null && titles == 0
            ? []
            : [$"creazione: la scelta della classe c'è ancora ({cards} riquadri, attesi {expected} di razze e job; titoli della classe: {titles})"];
    }

    // Ogni razza e job mostra nel suo riquadro un nome e una descrizione tradotti (non le chiavi), una riga nei testi.
    private static List<string> ShownTexts(CharacterCreationScreen screen, string language, string firstJob, string secondJob)
    {
        var failures = new List<string>();
        var jobNames = screen.JobButtons.OfType<ChoiceCard>().Select(card => card.NameLabel.Atr(card.NameLabel.Text)).ToList();
        if (!jobNames.SequenceEqual([firstJob, secondJob]))
        {
            failures.Add($"creazione: in {language} i job sono {string.Join(", ", jobNames)}");
        }

        foreach (var card in screen.JobButtons.Concat(screen.RaceButtons).OfType<ChoiceCard>())
        {
            var (name, description) = (card.NameLabel, card.DescriptionLabel);
            var nameText = name.Atr(name.Text);
            if (nameText.Length == 0 || nameText == name.Text)
            {
                failures.Add($"creazione: in {language} la voce {name.Text} non ha il nome tradotto");
            }

            var text = description.Atr(description.Text);
            if (!description.Visible || text.Length == 0 || text == description.Text || text.Contains('\n', StringComparison.Ordinal))
            {
                failures.Add($"creazione: in {language} la voce {name.Text} non ha una descrizione tradotta ({description.Text})");
            }
        }

        return failures;
    }

    private static async Task<List<string>> TheFieldKeepsSixteenCleanedCharacters(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene);
        if (main.Menu is not { } menu)
        {
            failures.Add("creazione: la scena principale non mostra il menu");
            Stop(host, main);
            return failures;
        }

        var screen = menu.CharacterCreation;
        menu.NewGameButton.GrabFocus();
        Press(menu, "ui_accept");
        menu.NewGameScreen.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        screen.CharacterNameEdit.GrabFocus();
        await Type(host, screen.CharacterNameEdit, "  abcdefghij abcdefghij");
        if (screen.CharacterNameEdit.Text != "abcdefghij abcde")
        {
            failures.Add($"creazione: scrivendo «  abcdefghij abcdefghij» il campo tiene «{screen.CharacterNameEdit.Text}», atteso «abcdefghij abcde»");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task PressKey(Node host, Key key)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static async Task JoypadButton(Node host, JoyButton button)
    {
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = true });
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = false });
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static async Task Type(Node host, LineEdit edit, string text)
    {
        var viewport = edit.GetViewport();
        foreach (var character in text)
        {
            viewport.PushInput(new InputEventKey { Pressed = true, Unicode = character, Keycode = Key.None });
            viewport.PushInput(new InputEventKey { Pressed = false, Unicode = character, Keycode = Key.None });
        }

        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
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

    private static Control? Focus(MainMenu menu) => menu.GetViewport().GuiGetFocusOwner();

    private static void Press(MainMenu menu, string action)
    {
        var viewport = menu.GetViewport();
        viewport.PushInput(new InputEventAction { Action = action, Pressed = true });
        viewport.PushInput(new InputEventAction { Action = action, Pressed = false });
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
