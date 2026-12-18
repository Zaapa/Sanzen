using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La schermata dell'inventario e dell'equipaggiamento (T-016, sopra le regole di T-015), nello stile Forgia con la griglia di SNZ-81.
/// Si apre e si chiude con l'azione <c>inventory_toggle</c> (tasto I, Back del controller), si chiude anche con Indietro (Esc, B) e con
/// Start; non si apre sopra un'altra schermata. Con una pila presa, Indietro (B, Esc) la rimette giù invece di chiudere.
/// È un pannello verticale sul lato destro, che lascia vedere il gioco: in alto le statistiche in una riga (livello ed esperienza di T-014;
/// vita massima, danno e difesa dalle statistiche del combattente di T-018, già sommate), poi l'avatar con gli slot e la cintura
/// (<see cref="InventoryFigure"/>), sotto la griglia (<see cref="InventoryGrid"/>): ogni pila alla sua misura con l'icona e il numero; si
/// prende e si posa col mouse, col controller o con la tastiera, e lo spostamento lo chiede <see cref="Exchange"/> all'ospite; trascinata
/// o posata su uno slot dell'avatar si indossa, come con «Indossa». I dettagli (<see cref="ItemDetails"/>) stanno in un riquadro che
/// compare accanto all'oggetto sotto il cursore, con le azioni quando è preso; ciò che sta a terra qui vicino, quando c'è, in un secondo
/// pannello sul lato sinistro. Si prende una pila e poi un'azione (indossa, lascia a terra, dai a un compagno), si preme l'arma o
/// l'armatura per toglierla e una pila a terra per raccoglierla. Spostare, lasciare, raccogliere e dare passano da <see cref="Exchange"/>: decide
/// l'ospite (da soli, questo PC), e la risposta arriva a schermo quando c'è. A terra si vedono le pile che si
/// raccolgono da dove si sta, anche quelle lasciate dagli altri. Il corpo aperto con <c>interact</c> (SNZ-43), e solo quello (SNZ-240), sta
/// in un pannello al centro (<see cref="ContainerPanel"/>): il nome del morto, ciò che porta in una griglia come quella dello zaino
/// (<see cref="ContainerGrid"/>) e «Prendi tutto»; una pila si prende con A, Invio, il doppio clic o trascinandola sullo zaino. Anche questo
/// decide l'ospite; un corpo cambiato rinasce con un numero nuovo, e il pannello lo segue col numero del corpo che non cambia
/// (<see cref="CorpseInReach.Key"/>). Aperta con I, la schermata non mostra corpi. «Dai» c'è per ogni compagno che <see cref="Companions"/> dice nel luogo e
/// che <see cref="ItemRules.CanGive"/> trova entro <c>inventory.giveDistance</c>; senza, la voce è
/// disattivata. Aperta, la schermata tiene il focus (il personaggio sta fermo, <see cref="PlayerController"/>)
/// ma non ferma il gioco: niente pausa dell'albero di scena. Il nodo non ha regole: chiama
/// <see cref="ItemRules"/> e <see cref="Progression"/> e mostra l'esito, col testo <c>error.&lt;codice&gt;</c>.
/// <para>I comandi comodi (SNZ-251): Maiusc + clic su una pila la indossa subito nel suo posto (come «Indossa», scambiando con ciò che
/// c'era), su uno slot dell'avatar toglie ciò che c'è; col controller lo fa <c>inventory_quick_equip</c> (Y) sulla cella o sullo slot
/// col focus. Dalla SNZ-262, Maiusc + clic (o Y) su una pila di un corpo o di una cassa aperti la chiede subito per lo zaino, su una pila
/// a terra la raccoglie, e con una cassa aperta una pila dello zaino va nella cassa invece di essere indossata; decide l'ospite, e se
/// non entra niente si legge «Lo zaino è pieno». Un clic da solo sceglie e basta. Col mouse il riquadro dei dettagli è un suggerimento: compare quando il puntatore resta
/// fermo su un oggetto per <c>InventoryGrid/tip_delay_ms</c> del tema, e sparisce appena si muove o mentre si trascina; col controller e
/// la tastiera segue il focus subito, come prima.</para>
/// </summary>
public partial class InventoryScreen : Control, IWalkableScreen
{
    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName ToggleAction = "inventory_toggle";
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName MenuAction = "menu_toggle";
    private static readonly StringName JumpAction = "jump";
    private static readonly StringName QuickEquipAction = "inventory_quick_equip";
    private static readonly StringName TipDelayName = "tip_delay_ms";
    private static readonly StringName GridType = "InventoryGrid";
    private static readonly StringName[] NavigateActions = ["ui_left", "ui_right", "ui_up", "ui_down", "ui_accept", "ui_focus_next", "ui_focus_prev"];
    private static readonly StringName[] MoveActions = ["move_left", "move_right", "move_up", "move_down"];

    private ItemRules? _rules;
    private CarriedItems? _carried;
    private ContentDb? _content;
    private Func<CharacterProgress>? _progress;
    private Stats? _stats;
    private ShownStats? _shownStats;
    private List<Companion> _nearby = [];
    private IReadOnlyList<GroundPile> _ground = [];
    private (int Id, Guid Key)? _opened;
    private CorpseInReach? _shownCorpse;
    private string? _chest;
    private IReadOnlyList<PlacedPile>? _shownChest;
    private bool _focusChest;
    private IItemExchange? _exchange;
    private Func<ItemPile?>? _detailSource;
    private int? _selected;
    private string? _messageCode;
    private Control? _tipAnchor;
    private bool _dressed;
    private bool _byPointer;
    private bool _rested;
    private double _restLeft;
    private Vector2 _pointerAt;

    /// <summary>Dopo ogni cambio riuscito: chi ha aperto la schermata salva.</summary>
    public event Action? Changed;

    /// <summary>Chi porta le richieste di lasciare, raccogliere e dare; lo mette <c>Main</c> con la partita.</summary>
    public IItemExchange? Exchange
    {
        get => _exchange;
        set
        {
            if (_exchange is not null)
            {
                _exchange.Answered -= ShowMessage;
                _exchange.InventoryChanged -= Refresh;
            }

            _exchange = value;
            if (value is not null)
            {
                value.Answered += ShowMessage;
                value.InventoryChanged += Refresh;
            }
        }
    }

    /// <summary>Chi c'è intorno, per «Dai»; lo mette <c>Main</c> con la partita.</summary>
    public ICompanionLocator Companions { get; set; } = NoCompanions.Instance;

    /// <summary>Le casse che si aprono (SNZ-241); senza, una cassa non si apre.</summary>
    public IChestExchange? ChestExchange { get; set; }

    /// <summary>La cassa aperta nel pannello, o <c>null</c>.</summary>
    public string? OpenedChest => _chest;

    /// <summary>La griglia dell'inventario (SNZ-81).</summary>
    public InventoryGrid Grid => GetNode<InventoryGrid>("Panel/Box/Grid");

    /// <summary>Le celle della griglia, in ordine di lettura: una per posto.</summary>
    public IReadOnlyList<Button> SlotButtons => Grid.Cells;

    /// <summary>L'avatar con gli slot dell'equipaggiamento e la cintura (SNZ-81).</summary>
    public InventoryFigure Figure => GetNode<InventoryFigure>("Panel/Box/Figure");

    /// <summary>Il pannello verticale dell'inventario, su un lato dello schermo.</summary>
    public PanelContainer Panel => GetNode<PanelContainer>("Panel");

    /// <summary>Il riquadro dei dettagli, che compare accanto all'oggetto sotto il cursore o preso, con le azioni quando è preso.</summary>
    public PanelContainer Tip => GetNode<PanelContainer>("Tip");

    public Control TipActions => GetNode<Control>("Tip/Box/Actions");

    public Button WeaponButton => Figure.SlotButton(EquipmentSlot.Weapon);

    public Button ChestButton => Figure.SlotButton(EquipmentSlot.Chest);

    public Button EquipButton => GetNode<Button>("Tip/Box/Actions/Equip");

    public Button DropButton => GetNode<Button>("Tip/Box/Actions/Drop");

    /// <summary>«Metti nella cassa»: c'è solo con una cassa aperta (SNZ-241).</summary>
    public Button PutInChestButton => GetNode<Button>("Tip/Box/Actions/PutInChest");

    /// <summary>La voce «Dai a un compagno vicino», disattivata, quando non c'è nessuno a cui dare.</summary>
    public Button GiveButton => GetNode<Button>("Tip/Box/Actions/Give");

    public HBoxContainer GiveTargets => GetNode<HBoxContainer>("Tip/Box/Actions/GiveTargets");

    /// <summary>Un «Dai a …» per ogni compagno vicino, nell'ordine di <see cref="Companions"/>.</summary>
    public IReadOnlyList<Button> GiveTargetButtons => [.. GiveTargets.GetChildren().OfType<Button>()];

    public Button FillButton => GetNode<Button>("Panel/Box/Stats/Fill");

    /// <summary>La sezione di ciò che sta a terra qui vicino: si vede solo quando c'è qualcosa.</summary>
    public PanelContainer NearbySection => GetNode<PanelContainer>("Nearby");

    public Label GroundTitle => GetNode<Label>("Nearby/Box/GroundTitle");

    public VBoxContainer GroundList => GetNode<VBoxContainer>("Nearby/Box/Ground");

    public IReadOnlyList<Button> GroundButtons => [.. GroundList.GetChildren().OfType<Button>()];

    /// <summary>Il pannello del corpo aperto con <c>interact</c> (SNZ-240), al centro: la sua griglia e «Prendi tutto».</summary>
    public ContainerPanel Loot => GetNode<ContainerPanel>("Loot");

    /// <summary>I titoli dei corpi a schermo: uno solo, quello aperto, o nessuno.</summary>
    public IReadOnlyList<string> CorpseTitles => Loot.Visible ? [Loot.Title.Text] : [];

    public Label LevelLabel => GetNode<Label>("Panel/Box/Stats/Level");

    public Label ExperienceLabel => GetNode<Label>("Panel/Box/Stats/Experience");

    /// <summary>L'esperienza del job del personaggio (SNZ-273): il nome del job e il totale, senza livelli per ora.</summary>
    public Label JobExperienceLabel => GetNode<Label>("Panel/Box/Stats/JobExperience");

    public Label MaxHealthLabel => GetNode<Label>("Panel/Box/Stats/MaxHealth");

    public Label DamageLabel => GetNode<Label>("Panel/Box/Stats/Damage");

    public Label DefenseLabel => GetNode<Label>("Panel/Box/Stats/Defense");

    public ItemDetails Details => GetNode<ItemDetails>("Tip/Box/Details");

    public Label MessageLabel => GetNode<Label>("Panel/Box/Message");

    /// <summary>Ciò che il personaggio ha addosso, come lo vedono le regole.</summary>
    public CarriedItems? Carried => _carried;

    /// <summary>Il rombo delle scorciatoie del personaggio (SNZ-220); lo mette <c>Main</c> col combattente.</summary>
    public QuickBarKeeper? Quick { get; set; }

    /// <summary>
    /// Il personaggio che cammina con l'inventario aperto (<see cref="IWalkableScreen"/>): riceve i tasti che qui sceglierebbero (Spazio
    /// salta); lo mette <c>Main</c> col personaggio. Vero se l'ha usato.
    /// </summary>
    public Func<InputEvent, bool>? WalkInput { get; set; }

    /// <summary>Veste l'avatar come il personaggio (aspetto e classe); lo mette <c>Main</c> col guardaroba.</summary>
    public Action<ModularRig>? DressAvatar { get; set; }

    /// <summary>Mette sull'avatar i pezzi di ciò che indossa (SNZ-209); lo si richiama a ogni cambio, e non rifà niente se sono gli stessi.</summary>
    public Action<ModularRig, CharacterEquipment>? ShowPieces { get; set; }

    private Button? FirstSlot => Grid.Cells.Count > 0 ? Grid.Cells[0] : null;

    /// <summary>
    /// Le regole, ciò che il personaggio ha addosso, i registri (per i testi, i parametri e il comando di
    /// prova), come leggere il livello e l'esperienza del personaggio nello stato della simulazione e le
    /// statistiche del suo combattente (T-018), che la scena tiene aggiornate.
    /// </summary>
    public void Setup(ItemRules rules, CarriedItems carried, ContentDb content, Func<CharacterProgress> progress, Stats stats)
    {
        _rules = rules;
        _carried = carried;
        _content = content;
        _progress = progress;
        _stats = stats;
        if (IsNodeReady())
        {
            BuildSlots();
            Refresh();
        }
    }

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= Refresh;
        Exchange = null;
    }

    public override void _Ready()
    {
        Visible = false;
        Grid.Selected += slot => _selected = slot;
        Grid.Refused += ShowMessage;
        // Con una pila presa i dettagli restano i suoi; se no seguono il cursore.
        Grid.Pointed += cell => ShowDetails(() => Grid.Held is { } held ? _carried?.Inventory.Slots[held] : PileCovering(cell), Grid.Cells[cell]);
        Grid.MouseExited += () =>
        {
            // Uscendo col mouse dalla griglia senza niente in mano, il riquadro torna alla cella col focus, o se ne va.
            if (Grid.Held is null)
            {
                var focus = GetViewport().GuiGetFocusOwner();
                var cell = focus is Button button ? Grid.Cells.ToList().IndexOf(button) : -1;
                ShowDetails(() => cell >= 0 ? PileCovering(cell) : null, cell >= 0 ? Grid.Cells[cell] : null);
            }
        };
        Grid.HeldChanged += RefreshTip;
        Grid.DroppedOutside = DroppedOutside;
        Grid.PlaceRequested += (slot, to) =>
        {
            ShowMessage(null);
            _exchange?.Arrange(slot, to);
        };
        Grid.HeldBecause = () => _carried?.HeldBecause;
        Loot.Grid.Pointed += cell => ShowDetails(() => Loot.PileCovering(cell), Loot.Grid.Cells[cell]);
        Loot.Grid.DroppedOutside = DroppedFromLoot;
        Loot.TakeRequested += index => TakeFromCorpse(index);
        Loot.TakeAllRequested += () => TakeFromCorpse(null);
        EquipButton.Pressed += () => OnSelected((slot, rules, carried) => Apply(rules.Equip(carried.Inventory, slot, carried.Equipment, carried.CharacterClass)));
        DropButton.Pressed += () => OnSelected((slot, _, _) => _exchange?.Drop(slot));
        PutInChestButton.Pressed += () => OnSelected((slot, _, _) => PutInChest(slot));
        Figure.SlotPressed += OnEquipmentSlot;
        Figure.SlotQuickPressed += Unequip;
        Grid.QuickEquipRequested += QuickEquip;
        Figure.SlotPointed += (slot, button) => ShowDetails(() => _carried?.Equipment[slot], button);
        Figure.QuickPressed += OnQuickSlot;
        GiveButton.Disabled = true;
        FillButton.Visible = Sanzen.World.TestPlay.HasDebugCommands;
        FillButton.Pressed += FillForTest;
        BuildSlots();
        Refresh();
    }

    public override void _Process(double delta)
    {
        if (!Visible || _rules is null)
        {
            return;
        }

        // Il gioco non si ferma: intanto i compagni si muovono, il livello può salire e le statistiche
        // seguono l'equipaggiamento al passo di fisica dopo il cambio.
        RefreshCompanions();
        RefreshGround();
        RefreshCorpse();
        if (ReadStats() != _shownStats)
        {
            RefreshStats();
        }

        KeepFocus();
        if (_byPointer && !_rested)
        {
            _restLeft -= delta;
            if (_restLeft <= 0)
            {
                _rested = true;
                PointAt(_pointerAt);
            }
        }
    }

    /// <summary>
    /// Aperta, la levetta sinistra muove il personaggio e non il cursore (la croce resta al cursore), e Spazio salta invece di premere la
    /// cella: prima che l'interfaccia li usi.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (!Visible)
        {
            return;
        }

        if (@event is InputEventMouseMotion motion)
        {
            // Il suggerimento aspetta il puntatore fermo: muovendosi sparisce.
            _byPointer = true;
            _rested = false;
            _restLeft = Grid.GetThemeConstant(TipDelayName, GridType) / 1000.0;
            _pointerAt = motion.Position;
            RefreshTip();
        }
        else if (@event is InputEventMouseButton)
        {
            _byPointer = true;
        }
        else if ((@event is InputEventKey or InputEventJoypadButton) && IsNavigation(@event))
        {
            // Col controller e la tastiera i dettagli seguono il focus subito.
            _byPointer = false;
        }

        if (@event.IsActionPressed(QuickEquipAction))
        {
            // Prima del personaggio: Y qui non estrae l'arma.
            GetViewport().SetInputAsHandled();
            QuickEquipFocused();
        }
        else if (@event is InputEventJoypadMotion && IsMove(@event))
        {
            // Lo stato dell'asse il motore lo tiene già: PlayerController lo legge da lì.
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey && @event.IsAction(JumpAction) && WalkInput is { } walk)
        {
            walk(@event);
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(ToggleAction) && (Visible || GetViewport().GuiGetFocusOwner()?.IsVisibleInTree() != true))
        {
            GetViewport().SetInputAsHandled();
            Toggle();
        }
        else if (Visible && @event.IsActionPressed(CancelAction) && Grid.Release())
        {
            // Con una pila presa, Indietro la rimette dov'era: la schermata resta aperta.
            GetViewport().SetInputAsHandled();
            ShowMessage(null);
        }
        else if (Visible && (@event.IsActionPressed(CancelAction) || @event.IsActionPressed(MenuAction)))
        {
            GetViewport().SetInputAsHandled();
            Toggle();
        }
    }

    private static bool IsNavigation(InputEvent @event)
    {
        if (@event.IsAction(QuickEquipAction))
        {
            return true;
        }

        foreach (var action in NavigateActions)
        {
            if (@event.IsAction(action))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMove(InputEvent @event)
    {
        foreach (var action in MoveActions)
        {
            if (@event.IsAction(action))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Apre o chiude la schermata; aperta, il focus va sul primo posto, chiusa lo lascia.</summary>
    public void Toggle()
    {
        var open = !Visible && _carried is not null;
        if (!open && GetViewport().GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Grid.Release();
        Visible = open;
        _opened = null;
        _chest = null;
        RefreshCorpse();
        ShowMessage(null);
        if (Visible)
        {
            RefreshCompanions();
            Refresh();
            FirstSlot?.GrabFocus();
        }

        RefreshTip();
    }

    /// <summary>
    /// Apre la schermata col pannello del corpo <paramref name="id"/> (SNZ-43: <c>interact</c> accanto al corpo), e solo di quello
    /// (SNZ-240): il focus va sulla sua prima pila. Già aperta, mostra questo corpo al posto di un altro.
    /// </summary>
    public void OpenCorpse(int id)
    {
        if (!Visible)
        {
            Toggle();
        }

        if (!Visible || (_exchange?.CorpsesInReach() ?? []).FirstOrDefault(corpse => corpse.Id == id) is not { } corpse)
        {
            return;
        }

        _chest = null;
        _opened = (corpse.Id, corpse.Key);
        _shownCorpse = null;
        RefreshCorpse();
        if (Loot.Visible && Loot.Shown?.SlotOf(0) is { } first)
        {
            Loot.Grid.Cells[first].GrabFocus();
        }
    }

    /// <summary>
    /// Apre la schermata col pannello della cassa <paramref name="key"/> (SNZ-241: <c>interact</c> accanto alla cassa), al posto del corpo:
    /// la griglia della cassa, da cui si prende come da un corpo e in cui si mette una pila dello zaino (trascinandola sul pannello o con
    /// «Metti nella cassa»). Ciò che c'è dentro lo dice l'ospite; fino ad allora il pannello aspetta.
    /// </summary>
    public void OpenChest(string key)
    {
        if (!Visible)
        {
            Toggle();
        }

        if (!Visible || ChestExchange is not { } chests || !chests.CanReachChest(key))
        {
            return;
        }

        _opened = null;
        _shownCorpse = null;
        CloseLoot();
        _chest = key;
        _shownChest = null;
        _focusChest = true;
        chests.OpenChest(key);
        RefreshCorpse();
    }

    /// <summary>Il testo a schermo di un esito: la chiave <c>error.&lt;codice&gt;</c>, o niente.</summary>
    public void ShowMessage(string? errorCode)
    {
        _messageCode = errorCode;
        RefreshMessage();
    }

    private void BuildSlots()
    {
        if (_carried is not null && _rules is not null)
        {
            Grid.Setup(_rules, _carried.Inventory);
        }
    }

    /// <summary>La pila che copre la cella <paramref name="cell"/>, anche se comincia in un'altra.</summary>
    private ItemPile? PileCovering(int cell) =>
        _carried?.Inventory.CoveredBy(cell) is { } anchor ? _carried.Inventory.Slots[anchor] : null;

    /// <summary>Un'azione sulla pila scelta (presa) nella griglia: la pila si posa, e l'azione decide dove va.</summary>
    private void OnSelected(Action<int, ItemRules, CarriedItems> action)
    {
        Grid.Release();
        if (_rules is null || _carried is null || _selected is not { } slot || IsHeld(_carried))
        {
            return;
        }

        if (_carried.Inventory.Slots[slot] is null)
        {
            ShowMessage(InventoryErrorCodes.SlotEmpty);
            return;
        }

        action(slot, _rules, _carried);
    }

    /// <summary>Mentre l'ospite decide una richiesta, o da morti, l'inventario non si tocca, e lo si dice.</summary>
    private bool IsHeld(CarriedItems carried)
    {
        if (carried.HeldBecause is not { } why)
        {
            return false;
        }

        ShowMessage(why);
        return true;
    }

    private void Unequip(EquipmentSlot slot)
    {
        Grid.Release();
        if (_rules is null || _carried is null || IsHeld(_carried))
        {
            return;
        }

        Apply(_rules.Unequip(_carried.Equipment, slot, _carried.Inventory));
    }

    private void FillForTest()
    {
        Grid.Release();
        if (_rules is null || _carried is null || _content is null || IsHeld(_carried))
        {
            return;
        }

        InventoryTestFill.Fill(_rules, _content, _carried.Inventory);
        Show(null, changed: true);
    }

    /// <summary>L'esito di una regola: riuscita, cambia e si salva; non riuscita, niente cambia e se ne mostra il motivo.</summary>
    private void Apply<T>(Result<T> result) =>
        Show(result.IsSuccess ? null : result.Errors[0].Code, changed: result.IsSuccess);

    private void Show(string? errorCode, bool changed)
    {
        Refresh();
        ShowMessage(errorCode);
        if (changed)
        {
            Changed?.Invoke();
        }
    }

    private void Refresh()
    {
        if (_carried is null || _content is null || _rules is null || !IsNodeReady())
        {
            return;
        }

        Grid.Refresh();
        Figure.ShowWorn(_carried.Equipment);
        if (Quick is { } quick)
        {
            Figure.ShowQuick(quick);
        }
        if (!_dressed && DressAvatar is { } dress)
        {
            dress(Figure.Body);
            _dressed = true;
        }

        ShowPieces?.Invoke(Figure.Body, _carried.Equipment);

        RebuildGround(_exchange?.GroundInReach() ?? []);
        _shownCorpse = null;
        _shownChest = null;
        RefreshCorpse();
        RebuildGiveTargets();
        RefreshStats();
        RefreshDetails();
        RefreshMessage();
    }

    /// <summary>
    /// Uno slot dell'avatar premuto: con una pila presa la indossa lì, come «Indossa» ma solo se quello è il suo posto (SNZ-209: se no
    /// «Non va in questo posto», e niente cambia); senza, toglie ciò che c'è.
    /// </summary>
    private void OnEquipmentSlot(EquipmentSlot slot)
    {
        if (Grid.Held is not { } held)
        {
            Unequip(slot);
            return;
        }

        _selected = held;
        OnSelected((from, rules, carried) => Apply(rules.Equip(carried.Inventory, from, carried.Equipment, carried.CharacterClass, into: slot)));
    }

    /// <summary>
    /// Un posto del rombo premuto (SNZ-220): con una pila presa ci va il suo oggetto, se è un consumabile (se era in un altro posto, i due
    /// si scambiano); senza, il posto si svuota. Il rombo è di questo PC: non cambia l'inventario e non passa per la rete.
    /// </summary>
    private void OnQuickSlot(QuickSlot slot)
    {
        if (Quick is not { } quick)
        {
            return;
        }

        string? refused = null;
        if (Grid.Held is not { } held)
        {
            quick.Clear(slot);
        }
        else if (_carried?.Inventory.Slots[held] is { } pile && quick.Assign(slot, pile.ItemId) is { IsSuccess: false } assigned)
        {
            refused = assigned.Errors[0].Code;
        }

        Grid.Release();
        Show(refused, changed: false);
    }

    /// <summary>
    /// Una pila trascinata col mouse e lasciata fuori dalla griglia: su un posto del rombo ci va, su uno slot dell'avatar si indossa, sulle
    /// pile a terra o fuori dal pannello si lascia a terra; altrove (sul pannello, sui dettagli) torna dov'era.
    /// </summary>
    private bool DroppedOutside(int held, Vector2 global)
    {
        if (Figure.QuickAt(global) is { } quick)
        {
            OnQuickSlot(quick);
            return true;
        }

        if (Figure.SlotAt(global) is { } slot)
        {
            OnEquipmentSlot(slot);
            return true;
        }

        // SNZ-209: lasciata sull'omino, si indossa nel suo posto, come «Indossa».
        if (Figure.Avatar.GetGlobalRect().HasPoint(global))
        {
            _selected = held;
            EquipButton.EmitSignal(BaseButton.SignalName.Pressed);
            return true;
        }

        if (Tip.Visible && Tip.GetGlobalRect().HasPoint(global))
        {
            return false;
        }

        // Sul corpo aperto non si posa niente: la pila torna dov'era, e non finisce a terra. Nella cassa aperta (SNZ-241) entra.
        if (Loot.Visible && Loot.GetGlobalRect().HasPoint(global))
        {
            if (_chest is null)
            {
                return false;
            }

            _selected = held;
            PutInChestButton.EmitSignal(BaseButton.SignalName.Pressed);
            return true;
        }

        if (Panel.GetGlobalRect().HasPoint(global))
        {
            return false;
        }

        _selected = held;
        DropButton.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    /// <summary>
    /// Maiusc + clic sulla pila del posto <paramref name="slot"/>: con una cassa aperta va subito nella cassa, come con «Metti nella
    /// cassa» (SNZ-262; in un corpo non si mette niente); se no si indossa subito nel suo posto, come con «Indossa».
    /// </summary>
    private void QuickEquip(int slot)
    {
        _selected = slot;
        if (_chest is not null && Loot.Visible)
        {
            OnSelected((from, _, _) => PutInChest(from));
            return;
        }

        OnSelected((from, rules, carried) => Apply(rules.Equip(carried.Inventory, from, carried.Equipment, carried.CharacterClass)));
    }

    /// <summary>
    /// <c>inventory_quick_equip</c> (Y): sulla cella col focus fa ciò che fa Maiusc + clic, sullo slot col focus toglie ciò che c'è; sulla
    /// cella di un corpo o di una cassa aperti ne chiede la pila, sulla pila a terra la raccoglie (SNZ-262).
    /// </summary>
    private void QuickEquipFocused()
    {
        var focus = GetViewport().GuiGetFocusOwner();
        if (Figure.SlotOf(focus) is { } worn)
        {
            Unequip(worn);
            return;
        }

        if (Loot.Visible && focus is Button looted && Loot.Grid.Cells.ToList().IndexOf(looted) is var lootCell and >= 0)
        {
            if (Loot.Shown?.Grid.CoveredBy(lootCell) is { } lootAnchor && Loot.Shown.SourceOf(lootAnchor) is { } index)
            {
                TakeFromCorpse(index);
            }

            return;
        }

        if (focus is Button ground && GroundButtons.ToList().IndexOf(ground) >= 0)
        {
            ground.EmitSignal(BaseButton.SignalName.Pressed);
            return;
        }

        for (var cell = 0; cell < Grid.Cells.Count; cell++)
        {
            if (Grid.Cells[cell] == focus)
            {
                if (_carried?.Inventory.CoveredBy(cell) is { } anchor)
                {
                    QuickEquip(anchor);
                }

                return;
            }
        }
    }

    /// <summary>
    /// Il puntatore è fermo in <paramref name="global"/> da abbastanza: i dettagli sono di ciò che c'è sotto (una pila dello zaino o del
    /// corpo aperto, uno slot dell'avatar, una pila a terra), o di niente.
    /// </summary>
    private void PointAt(Vector2 global)
    {
        if (Loot.Visible && Loot.Grid.CellUnder(global) is { } looted)
        {
            ShowDetails(() => Loot.PileCovering(looted), Loot.Grid.Cells[looted]);
        }
        else if (Grid.CellUnder(global) is { } cell)
        {
            ShowDetails(() => PileCovering(cell), Grid.Cells[cell]);
        }
        else if (Figure.SlotAt(global) is { } slot)
        {
            ShowDetails(() => _carried?.Equipment[slot], Figure.SlotButton(slot));
        }
        else if (GroundAt(global) is var (pile, button))
        {
            ShowDetails(() => pile, button);
        }
        else
        {
            ShowDetails(() => null, null);
        }
    }

    // La pila a terra sotto il punto, col suo bottone, o null.
    private (ItemPile Pile, Button Button)? GroundAt(Vector2 global)
    {
        if (!NearbySection.Visible)
        {
            return null;
        }

        var buttons = GroundButtons;
        for (var i = 0; i < buttons.Count && i < _ground.Count; i++)
        {
            if (buttons[i].GetGlobalRect().HasPoint(global))
            {
                return (_ground[i].Pile, buttons[i]);
            }
        }

        return null;
    }

    /// <summary>Le pile a terra a portata adesso: se non sono più quelle a schermo, le voci cambiano.</summary>
    private void RefreshGround()
    {
        var ground = _exchange?.GroundInReach() ?? [];
        if (!ground.SequenceEqual(_ground))
        {
            RebuildGround(ground);
        }
    }

    private void RebuildGround(IReadOnlyList<GroundPile> ground)
    {
        _ground = ground;
        var controls = new List<Control>();
        foreach (var (id, pile) in ground)
        {
            var button = NearbyButton(pile);
            button.Pressed += () =>
            {
                Grid.Release();
                _exchange?.PickUp(id);
            };
            button.FocusEntered += () => ShowDetails(() => pile, button);
            controls.Add(button);
        }

        GroundTitle.Visible = controls.Count > 0;
        ShowNearby(GroundList, controls);
    }

    // Il bottone di una pila a terra qui vicino.
    private Button NearbyButton(ItemPile pile) => new()
    {
        Text = ItemText.Of(pile),
        Icon = ItemIcon.Of(pile.ItemId),
        ThemeTypeVariation = "GroundItem",
        ExpandIcon = true,
        TextureFilter = TextureFilterEnum.Nearest,
        AutoTranslateMode = AutoTranslateModeEnum.Disabled,
        ClipText = true,
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        CustomMinimumSize = new Vector2(286, Grid.GetThemeConstant("cell_size", "InventoryGrid")),
    };

    // La sezione si vede solo quando c'è qualcosa a terra; si nasconde dopo, perché il focus di una voce tolta passi prima
    // al primo posto.
    private void ShowNearby(Container list, List<Control> controls)
    {
        if (controls.Count > 0)
        {
            NearbySection.Visible = true;
        }

        Replace(list, controls);
        NearbySection.Visible = GroundList.GetChildCount() > 0;
    }

    /// <summary>
    /// Il corpo aperto com'è adesso (SNZ-240): lo stesso numero o, se è rinato dopo una presa, lo stesso corpo. Se non c'è più (svuotato,
    /// lontano) il pannello si chiude; se è cambiato, la griglia si rifà.
    /// </summary>
    private void RefreshCorpse()
    {
        if (!IsNodeReady())
        {
            return;
        }

        if (_chest is not null)
        {
            RefreshChest();
            return;
        }

        var current = _opened is { } opened
            ? (_exchange?.CorpsesInReach() ?? []).FirstOrDefault(corpse => corpse.Id == opened.Id)
                ?? (opened.Key == Guid.Empty ? null : (_exchange?.CorpsesInReach() ?? []).FirstOrDefault(corpse => corpse.Key == opened.Key))
            : null;
        if (current is null)
        {
            _opened = null;
            _shownCorpse = null;
            CloseLoot();
            return;
        }

        _opened = (current.Id, current.Key);
        if (_shownCorpse is { } shown && shown.Id == current.Id && shown.Items.SequenceEqual(current.Items) || _carried is null || _rules is null || _content is null)
        {
            return;
        }

        // Il focus resta alla stessa cella della griglia nuova, se l'aveva una cella del corpo.
        var focus = GetViewport().GuiGetFocusOwner() is Button button ? Loot.Grid.Cells.ToList().IndexOf(button) : -1;
        _shownCorpse = current;
        var items = _content.Items;
        var grid = ContainerGrid.Lay(current.Items, id => items.Get(id).Size, _carried.Inventory.Width, Loot.MinRows);
        Loot.Open(Fill(current.IsEnemy ? "inventory.enemy_corpse" : "inventory.corpse", ("name", current.Name)), grid, _rules);
        if (focus >= 0 && Visible)
        {
            Loot.Grid.Cells[Math.Min(focus, Loot.Grid.Cells.Count - 1)].GrabFocus();
        }
    }

    /// <summary>Il pannello del corpo o della cassa si chiude; se aveva il focus, va al primo posto dello zaino.</summary>
    private void CloseLoot()
    {
        if (!Loot.Visible)
        {
            return;
        }

        var focused = GetViewport().GuiGetFocusOwner() is { } owner && Loot.IsAncestorOf(owner);
        Loot.Close();
        if (focused && Visible)
        {
            FirstSlot?.GrabFocus();
        }
    }

    /// <summary>
    /// La cassa aperta com'è adesso (SNZ-241): se non si arriva più a usarla (lontana, da KO, da morti) il pannello si chiude; se è cambiata, la
    /// griglia si rifà, con le pile ai loro posti. Finché l'ospite non l'ha detta, il pannello aspetta.
    /// </summary>
    private void RefreshChest()
    {
        if (_chest is not { } key || ChestExchange is not { } chests || !chests.CanReachChest(key))
        {
            _chest = null;
            _shownChest = null;
            CloseLoot();
            return;
        }

        if (chests.ChestOf(key) is not { } items || _rules is null)
        {
            return;
        }

        var placed = items.Placed;
        if (_shownChest is { } shown && shown.SequenceEqual(placed) && Loot.Visible)
        {
            return;
        }

        var focus = GetViewport().GuiGetFocusOwner() is Button button ? Loot.Grid.Cells.ToList().IndexOf(button) : -1;
        _shownChest = placed;
        var grid = ContainerGrid.Of(items);
        Loot.Open(Tr("inventory.chest"), grid, _rules);
        if (!Visible)
        {
            return;
        }

        if (focus >= 0)
        {
            Loot.Grid.Cells[Math.Min(focus, Loot.Grid.Cells.Count - 1)].GrabFocus();
        }
        else if (_focusChest && Loot.Grid.Cells.Count > 0)
        {
            _focusChest = false;
            Loot.Grid.Cells[placed.Count > 0 ? items.SlotAt(placed[0].X, placed[0].Y) : 0].GrabFocus();
        }

        RefreshTip();
    }

    /// <summary>Mette nella cassa aperta la pila del posto <paramref name="slot"/> dello zaino (SNZ-241).</summary>
    private void PutInChest(int slot)
    {
        if (_chest is { } key)
        {
            ShowMessage(null);
            ChestExchange?.PutInChest(key, slot);
        }
    }

    /// <summary>Chiede al corpo aperto la pila numero <paramref name="index"/> della sua lista, o tutto con <c>null</c>; alla cassa aperta la pila di quel posto (SNZ-241).</summary>
    private void TakeFromCorpse(int? index)
    {
        Grid.Release();
        Loot.Grid.Release();
        if (_chest is { } chest)
        {
            ShowMessage(null);
            ChestExchange?.TakeFromChest(chest, index);
            return;
        }

        if (_opened is { } opened)
        {
            ShowMessage(null);
            _exchange?.TakeFromCorpse(opened.Id, index);
        }
    }

    /// <summary>Una pila del corpo trascinata fuori dalla sua griglia: sullo zaino si prende; altrove torna dov'era.</summary>
    private bool DroppedFromLoot(int held, Vector2 global)
    {
        if (!Panel.GetGlobalRect().HasPoint(global) || Loot.Shown?.SourceOf(held) is not { } index)
        {
            return false;
        }

        TakeFromCorpse(index);
        return true;
    }

    /// <summary>I compagni vicini adesso: se non sono più quelli a schermo, le voci «Dai» cambiano.</summary>
    private void RefreshCompanions()
    {
        if (_rules is null)
        {
            return;
        }

        var around = Companions.Around();
        var nearby = around.Companions.Where(companion => _rules.CanGive(around.Giver, companion.Position)).ToList();
        if (!nearby.Select(companion => companion.CharacterId).SequenceEqual(_nearby.Select(companion => companion.CharacterId)))
        {
            _nearby = nearby;
            RebuildGiveTargets();
        }
    }

    private void RebuildGiveTargets()
    {
        if (!IsNodeReady())
        {
            return;
        }

        var buttons = new List<Control>();
        foreach (var companion in _nearby)
        {
            var characterId = companion.CharacterId;
            var button = new Button { Text = Fill("inventory.give_to", ("name", companion.Name)), AutoTranslateMode = AutoTranslateModeEnum.Disabled };
            button.Pressed += () => OnSelected((slot, _, _) => _exchange?.Give(slot, characterId));
            buttons.Add(button);
        }

        // Senza nessuno a cui dare resta la voce, disattivata.
        GiveButton.Visible = buttons.Count == 0;
        Replace(GiveTargets, buttons);
    }

    /// <summary>
    /// Sostituisce i controlli di <paramref name="list"/>. Se uno di loro aveva il focus, il focus va al nuovo
    /// pulsante nella stessa posizione (o all'ultimo), e se non ne resta nessuno al primo posto: col
    /// controller la schermata si deve poter navigare sempre, anche dopo un cambio di lingua.
    /// </summary>
    private void Replace(Container list, List<Control> controls)
    {
        var old = list.GetChildren().OfType<Control>().ToList();
        var focused = old.FindIndex(control => control.HasFocus());
        foreach (var control in old)
        {
            list.RemoveChild(control);
            control.QueueFree();
        }

        foreach (var control in controls)
        {
            list.AddChild(control);
        }

        if (focused >= 0 && IsVisibleInTree())
        {
            var buttons = controls.OfType<Button>().ToList();
            Control? target = buttons.Count > 0 ? buttons[Math.Min(focused, buttons.Count - 1)] : FirstSlot;
            target?.GrabFocus();
        }
    }

    /// <summary>Aperta, la schermata non perde mai il focus: se nessuno dei suoi controlli lo ha, va al primo posto.</summary>
    private void KeepFocus()
    {
        var owner = GetViewport().GuiGetFocusOwner();
        if (owner is null || !IsAncestorOf(owner) || !owner.IsVisibleInTree())
        {
            FirstSlot?.GrabFocus();
        }
    }

    /// <summary>Livello ed esperienza, e le statistiche finali del combattente: qui non si somma niente.</summary>
    private ShownStats? ReadStats() => _progress is null || _stats is null
        ? null
        : new ShownStats(_progress(), _stats.Rounded(StatId.MaxHealth), _stats.Rounded(StatId.Damage), _stats.Rounded(StatId.DamageReduction));

    private void RefreshStats()
    {
        if (_content is null || !IsNodeReady() || ReadStats() is not { } stats)
        {
            return;
        }

        _shownStats = stats;
        var progress = stats.Progress;
        LevelLabel.Text = Fill("inventory.level", ("level", Number(progress.Level)));
        ExperienceLabel.Text = Progression.ExperienceForNextLevel(progress.Level, _content.Parameters.Progression) is { } next
            ? Fill("inventory.experience", ("experience", Number(progress.Experience)), ("next", Number(next)))
            : Fill("inventory.experience_max", ("experience", Number(progress.Experience)));
        JobExperienceLabel.Text = _carried is { } carried
            ? Fill("inventory.job_experience", ("job", Tr($"job.{carried.Job.Value}.name")), ("experience", Number(progress.JobExperience)))
            : string.Empty;
        MaxHealthLabel.Text = Fill("inventory.max_health", ("value", Number(stats.MaxHealth)));
        DamageLabel.Text = Fill("inventory.damage", ("value", Number(stats.Damage)));
        DefenseLabel.Text = Fill("inventory.defense", ("value", Number(stats.DamageReduction)));
    }

    /// <summary>Il riquadro dei dettagli segue <paramref name="source"/>, accanto a <paramref name="anchor"/>.</summary>
    private void ShowDetails(Func<ItemPile?> source, Control? anchor)
    {
        _detailSource = source;
        _tipAnchor = anchor;
        RefreshDetails();
    }

    private void RefreshDetails()
    {
        if (_content is null || !IsNodeReady())
        {
            return;
        }

        var pile = _detailSource?.Invoke();
        Details.ShowItem(pile is null ? null : _content.Items.Get(pile.ItemId), pile?.Quantity ?? 0, pile?.Grade ?? ItemGrade.Common, _content.Parameters.Inventory.Grades);
        RefreshTip();
    }

    /// <summary>
    /// Il riquadro compare solo con un oggetto: accanto al pannello, all'altezza di ciò che il cursore indica, dentro lo schermo; con
    /// una pila presa porta anche le azioni (indossa, lascia a terra, dai). Se si chiude col focus dentro, il focus torna alla griglia.
    /// </summary>
    private void RefreshTip()
    {
        if (!IsNodeReady())
        {
            return;
        }

        var held = Grid.Held is not null;
        // Col mouse, solo fermo; trascinando, mai (SNZ-251).
        var show = Visible && (held || Details.Item is not null) && !Grid.Dragging && (!_byPointer || _rested);
        if (!show && Tip.Visible && GetViewport().GuiGetFocusOwner() is { } owner && Tip.IsAncestorOf(owner))
        {
            Grid.Cells[Math.Clamp(_selected ?? 0, 0, Grid.Cells.Count - 1)].GrabFocus();
        }

        TipActions.Visible = held;
        PutInChestButton.Visible = _chest is not null && Loot.Visible;
        Tip.Visible = show;
        if (!show)
        {
            return;
        }

        Tip.ResetSize();
        // Accanto al pannello di ciò che indica: lo zaino, o il corpo aperto.
        var panel = (_tipAnchor is { } anchored && IsInstanceValid(anchored) && Loot.IsAncestorOf(anchored) ? (Control)Loot : Panel).GetGlobalRect();
        var top = (_tipAnchor is { } at && IsInstanceValid(at) ? at : Grid).GetGlobalRect().Position.Y;
        var size = Tip.GetCombinedMinimumSize();
        var screen = GetViewportRect().Size;
        Tip.Position = new Vector2(panel.Position.X - size.X - 16f, Math.Clamp(top, 16f, Math.Max(16f, screen.Y - size.Y - 16f)));
    }

    private void RefreshMessage()
    {
        if (!IsNodeReady())
        {
            return;
        }

        MessageLabel.Text = _messageCode is null ? string.Empty : Tr(ErrorKeyPrefix + _messageCode);
    }


    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));

    /// <summary>I valori della colonna delle statistiche, per riscriverli solo quando cambiano.</summary>
    private sealed record ShownStats(CharacterProgress Progress, int MaxHealth, int Damage, int DamageReduction);
}
