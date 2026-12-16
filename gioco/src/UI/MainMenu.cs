using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;

namespace Sanzen.UI;

/// <summary>
/// Il menu principale (T-007, RF-01): Nuova partita, Continua, Ospita, Unisciti, Opzioni, Esci. Nodo
/// sottile: le righe di «Continua» le decide <see cref="ContinueList"/> di Sanzen.Core, «Nuova partita»
/// apre prima il salvataggio (<see cref="NewGameScreen"/>, SNZ-195, col nome proposto da <see cref="NewGame.ProposedName"/>)
/// e poi la schermata del personaggio (T-013) con le voci di <see cref="Choices"/>, da cui «Indietro» torna al salvataggio; le scelte
/// della persona escono come intenzioni (<see cref="NewGameRequested"/>, <see cref="CampaignChosen"/>,
/// <see cref="QuitRequested"/>) che esegue chi lo ospita. Si usa col mouse e col controller o la
/// tastiera: all'apertura il focus è sulla prima voce, e ogni schermata interna lo riprende.
/// Se le impostazioni locali non si sono lette, lo dice con un avviso tradotto. «Ospita» e «Unisciti»
/// (T-009) usano la <see cref="Session"/> di chi lo ospita; «Entra in partita» esce come
/// <see cref="PlayRequested"/>. Un avviso tradotto (<see cref="ShowNotice"/>) dice perché si è tornati al menu,
/// come «L'ospite ha lasciato la partita» (T-011, RF-06), finché non si apre un'altra schermata.
/// </summary>
public partial class MainMenu : CanvasLayer
{
    private const string ErrorKeyPrefix = "error.";
    private const string SettingsWarningKey = "menu.main.settings_warning";
    private const string ProposedNameKey = "menu.new_game.proposed_name";

    private IReadOnlyList<string> _campaignNames = [];

    /// <summary>Le partite di questo PC; senza, «Continua» resta disattivato.</summary>
    public CampaignStore? Campaigns { get; set; }

    /// <summary>Razze, classi e job dei registri, per la creazione del personaggio; senza, «Crea» resta disattivato.</summary>
    public CharacterChoices? Choices { get; set; }

    /// <summary>Chi veste il personaggio della creazione (SNZ-121).</summary>
    public Wardrobe? Wardrobe { get; set; }

    /// <summary>«Crea» nella creazione del personaggio: la partita nuova col suo primo personaggio.</summary>
    public event Action<NewGameRequest>? NewGameRequested;

    public event Action<Guid>? CampaignChosen;

    public event Action? QuitRequested;

    /// <summary>L'ospite vuole entrare nella partita che ha aperto con «Ospita».</summary>
    public event Action? PlayRequested;

    /// <summary>La sessione di rete per «Ospita» e «Unisciti»; senza, le due schermate non aprono niente.</summary>
    public Session? Session { get; set; }

    public Control Home => GetNode<Control>("Center/Home");

    public Button NewGameButton => GetNode<Button>("Center/Home/NewGame");

    public Button ContinueButton => GetNode<Button>("Center/Home/Continue");

    public Button HostButton => GetNode<Button>("Center/Home/Host");

    public Button JoinButton => GetNode<Button>("Center/Home/Join");

    public Button OptionsButton => GetNode<Button>("Center/Home/Options");

    public Button QuitButton => GetNode<Button>("Center/Home/Quit");

    public Label SettingsWarning => GetNode<Label>("Center/Home/SettingsWarning");

    /// <summary>L'avviso del ritorno al menu (T-011); nascosto se non c'è.</summary>
    public Label Notice => GetNode<Label>("Center/Home/Notice");

    public ContinueScreen ContinueScreen => GetNode<ContinueScreen>("Center/ContinueScreen");

    public HostScreen HostScreen => GetNode<HostScreen>("Center/HostScreen");

    public JoinScreen JoinScreen => GetNode<JoinScreen>("Center/JoinScreen");

    public OptionsScreen OptionsScreen => GetNode<OptionsScreen>("Center/OptionsScreen");

    /// <summary>Il primo passo di «Nuova partita»: il nome della partita (SNZ-195).</summary>
    public NewGameScreen NewGameScreen => GetNode<NewGameScreen>("Center/NewGameScreen");

    /// <summary>Il secondo passo, a tutto schermo: il personaggio (SNZ-195).</summary>
    public CharacterCreationScreen CharacterCreation => GetNode<CharacterCreationScreen>("CharacterCreation");

    public override void _EnterTree() => Localization.LanguageChanged += RefreshSettingsWarning;

    public override void _ExitTree() => Localization.LanguageChanged -= RefreshSettingsWarning;

    public override void _Ready()
    {
        NewGameButton.Pressed += StartNewGame;
        ContinueButton.Pressed += () => Open(ContinueScreen);
        HostButton.Pressed += () => Open(HostScreen);
        JoinButton.Pressed += () => Open(JoinScreen);
        OptionsButton.Pressed += () => Open(OptionsScreen);
        QuitButton.Pressed += () => QuitRequested?.Invoke();

        HostScreen.Attach(Session);
        JoinScreen.Attach(Session);
        HostScreen.PlayRequested += () => PlayRequested?.Invoke();
        ContinueScreen.CampaignChosen += id => CampaignChosen?.Invoke(id);
        CharacterCreation.CreateRequested += request => NewGameRequested?.Invoke(request);
        NewGameScreen.NextRequested += OpenCharacter;
        NewGameScreen.Closed += () => ShowHome(NewGameButton);
        CharacterCreation.Closed += BackToNewGame;
        ContinueScreen.Closed += () => ShowHome(ContinueButton);
        HostScreen.Closed += () => ShowHome(HostButton);
        JoinScreen.Closed += () => ShowHome(JoinButton);
        OptionsScreen.Closed += () => ShowHome(OptionsButton);

        CharacterCreation.ShowChoices(Choices ?? new CharacterChoices([], [], []), Wardrobe);
        RefreshCampaigns();
        RefreshSettingsWarning();
        ShowHome(NewGameButton);
    }

    /// <summary>Rilegge le partite salvate: le righe di «Continua» e se la voce è attiva.</summary>
    public void RefreshCampaigns()
    {
        var entries = Campaigns?.List() ?? [];
        _campaignNames = [.. entries.Select(entry => entry.Campaign?.Name).OfType<string>()];
        var available = ContinueList.IsAvailable(entries);
        ContinueButton.Disabled = !available;
        ContinueButton.FocusMode = available ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
        ContinueScreen.ShowEntries(ContinueList.From(entries));
        HostScreen.ShowEntries(ContinueList.From(entries));
    }

    /// <summary>Mostra l'avviso con la chiave di testo <paramref name="key"/> (si traduce da solo), o lo toglie.</summary>
    public void ShowNotice(string? key)
    {
        Notice.Visible = key is not null;
        Notice.Text = key ?? string.Empty;
    }

    private void Open<TScreen>(TScreen screen)
        where TScreen : Control, IMenuScreen
    {
        ShowNotice(null);
        Home.Visible = false;
        screen.Visible = true;
        screen.FocusFirst();
    }

    // «Nuova partita» riparte da capo: il nome proposto, e il personaggio di partenza.
    private void StartNewGame()
    {
        NewGameScreen.Start(NewGame.ProposedName(Tr(ProposedNameKey), _campaignNames));
        CharacterCreation.Restart();
        Open(NewGameScreen);
    }

    // «Avanti»: il personaggio, per la partita con questo nome; non si scrive ancora niente.
    private void OpenCharacter(string campaignName)
    {
        CharacterCreation.CampaignName = campaignName;
        NewGameScreen.Visible = false;
        CharacterCreation.Visible = true;
        CharacterCreation.FocusFirst();
    }

    // «Indietro» dal personaggio: si torna al salvataggio, e il personaggio resta com'era.
    private void BackToNewGame()
    {
        CharacterCreation.Visible = false;
        NewGameScreen.Visible = true;
        NewGameScreen.FocusFirst();
    }

    private void ShowHome(Button focus)
    {
        ContinueScreen.Visible = false;
        HostScreen.Visible = false;
        JoinScreen.Visible = false;
        OptionsScreen.Visible = false;
        NewGameScreen.Visible = false;
        CharacterCreation.Visible = false;
        Home.Visible = true;
        (focus.Disabled ? NewGameButton : focus).GrabFocus();
    }

    private void RefreshSettingsWarning()
    {
        var error = Localization.SettingsError;
        SettingsWarning.Visible = error is not null;
        SettingsWarning.Text = error is null
            ? string.Empty
            : TextTemplate.Fill(Tr(SettingsWarningKey), new Dictionary<string, string> { ["reason"] = Tr(ErrorKeyPrefix + error.Code) });
    }
}
