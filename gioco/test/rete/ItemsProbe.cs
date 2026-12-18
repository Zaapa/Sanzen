using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi degli oggetti in rete (RF-13, T-010, T-015): l'ospite e due client, ognuno una copia
/// del gioco con la scena principale vera, che usano la schermata dell'inventario come la persona (si premono i
/// suoi pulsanti). Un oggetto lasciato a terra lo vedono tutti, anche chi entra dopo; da lontano non si
/// raccoglie; in due che lo raccolgono insieme lo prende uno solo; «Dai a …» passa la pila una volta sola,
/// anche premuto due volte e coi rapporti sul personaggio mandati a ogni fotogramma; ciò che non entra resta a
/// chi dà o a terra; se il compagno cambia l'inventario mentre il dono viaggia, ciò che non gli entra va a
/// terra; chi cade col dono in viaggio lo ritrova rientrando; chi cade mentre dà non lo perde né lo duplica. Nella griglia
/// dell'inventario (SNZ-198) decide l'ospite: chi chiede di mettere un'armatura sopra un'altra o fuori dalla griglia è respinto, uno
/// spostamento su celle libere passa, e l'ospite tiene la stessa griglia del client. Alla Fucina (SNZ-27, SNZ-216) il prodotto va nel deposito
/// della struttura, che decide l'ospite, si salva con la partita e vedono tutti; col deposito pieno la lavorazione non parte; dal deposito
/// una pila va nello zaino, col pulsante o trascinandola. Al Laboratorio (SNZ-28) solo l'Alchimista lavora le erbe in pozioni.
/// I processi si aspettano coi file dei passi nella cartella comune. Tutto sul loopback, con le porte date da
/// strumenti/test-oggetti, l'unico che la lancia.
/// </summary>
public partial class ItemsProbe : Node
{
    private const string Tag = "[test-oggetti]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string CampaignName = "Prova oggetti";
    private const string HostName = "Ospite";
    private const string Aldo = "Aldo";
    private const string Bruna = "Bruna";
    private const string FullMessage = "Lo zaino è pieno";
    private const string DoesNotFitMessage = "Lì non entra";
    private const double StepTimeoutSec = 40;
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly ItemId Sword = new("iron_sword");
    private static readonly ItemId Armor = new("leather_armor");

    // SNZ-27: la Fucina, e una sua ricetta da tre minerali.
    private static readonly StructureId Forge = new("forge");
    private static readonly RecipeId HelmetRecipe = new("iron_helmet");
    private static readonly ItemId Helmet = new("iron_helmet");
    private static readonly StructureId Laboratory = new("laboratory");
    private static readonly RecipeId StrongPotionRecipe = new("greater_healing_potion");
    private static readonly RecipeId VigorRecipe = new("vigor_potion");
    private static readonly ItemId Herb = new("healing_herb");
    private static readonly ItemId StrongPotion = new("greater_healing_potion");
    private static readonly ItemId Vigor = new("vigor_potion");
    private static readonly JobId Alchemist = new("alchemist");

    // Un oggetto da una cella che riempie la griglia: le monete non le conta nessun passo.
    private static readonly ItemId Filler = new("coin");

    private ProbeOptions _options = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;
    private bool _spam;
    private Main _main = null!;

    private TestPlay? Play => _main.World.GetChildCount() > 0 ? _main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    // Gli oggetti a terra, senza il nemico di prova, che è un'entità anche lui (SNZ-92).
    private Dictionary<int, Node3D> Ground => Match.Entities.Where(entity => entity.Value is GroundItem).ToDictionary();

    private InventoryScreen Screen => _main.Inventory ?? throw new InvalidOperationException("la scena non ha l'inventario");

    private CharacterInventory Mine => Play!.Play!.Carried!.Inventory;

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 180) * 1000);
            _role = _options.Require("name");
            _steps = _options.Require("steps-dir");
            Localization.SetLanguage("it", persist: false);
            if (_role == "ospite")
            {
                CreateCampaign();
            }

            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
            _main.StartsInTestScene = true;
            AddChild(_main);
            await NextFrame();
            _main.Session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            _main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
            switch (_role)
            {
                case "ospite":
                    await RunHost();
                    break;
                case "aldo":
                    await RunAldo();
                    break;
                case "bruna":
                    await RunBruna();
                    break;
                case "bruna-2":
                    await RunBrunaAgain();
                    break;
                default:
                    throw new ArgumentException("--name sconosciuto");
            }

            Finish(_failures == 0 ? 0 : 1);
        }
        catch (Exception e)
        {
            Log($"ERRORE: {e.Message}");
            GD.PrintErr(e.ToString());
            Finish(2);
        }
    }

    public override void _Process(double delta)
    {
        if (!_finished && Time.GetTicksMsec() > _deadlineMsec)
        {
            Log("tempo scaduto");
            Finish(2);
        }

        if (_spam && !_finished && _main.Campaign is not null)
        {
            // L'ospite che salva nel mezzo, e i rapporti del client partiti prima di sapere del trasferimento.
            _main.SaveCampaign();
        }
    }

    // ---------------------------------------------------------------- ospite

    private async Task RunHost()
    {
        var session = _main.Session;
        var menu = _main.Menu!;
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.Picker.CampaignButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        var campaignId = session.CampaignId!.Value;
        menu.HostScreen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
        await NextFrame();
        Step("aperta");

        // 0. SNZ-27, SNZ-216: l'ospite, Fabbro, lavora alla Fucina coi suoi minerali: decide lui, il minerale si consuma, l'elmo va nel
        // deposito della Fucina (non nello zaino, non a terra) e si salva con la partita; dal deposito lo mette nello zaino.
        var before = Mine.Slots.ToList();
        Carry((Ore, 5));
        var crafted = await CraftAtForge(HelmetRecipe);
        var saved = Load(campaignId);
        Check(Count(Ore) == 2 && Count(Helmet) == 0 && InStore(Helmet) == 1 && Ground.Count == 0 && OnDisk(saved, HostName, Ore) == 2 && StoredOnDisk(saved, Helmet) == 1
              && crafted == "Pronto: Elmo di ferro è nel deposito",
            $"alla Fucina: addosso {Count(Ore)} minerali e {Count(Helmet)} elmi, nel deposito {InStore(Helmet)}, a terra {Ground.Count}; su disco {OnDisk(saved, HostName, Ore)} minerali e {StoredOnDisk(saved, Helmet)} elmi nel deposito («{crafted}»)");

        // SNZ-273: il lavoro riuscito ha dato 10 di esperienza del job a chi l'ha fatto, e sta nella partita su disco; il lavoro che non parte no.
        var hostJob = Play!.Play!.Simulation.State.Progression.ProgressOf(Play.Play.CharacterId).JobExperience;
        var hostJobOnDisk = saved?.Characters.FirstOrDefault(character => character.Name == HostName)?.JobExperience;
        Check(hostJob == 10 && hostJobOnDisk == 10, $"esperienza del job dell'ospite dopo una Fucina: {hostJob}, su disco {hostJobOnDisk} (si aspetta 10)");
        var taken = await TakeFromForge(Helmet);
        saved = Load(campaignId);
        Check(Count(Helmet) == 1 && InStore(Helmet) == 0 && OnDisk(saved, HostName, Helmet) == 1 && StoredOnDisk(saved, Helmet) == 0 && taken == "Nello zaino",
            $"dal deposito allo zaino: addosso {Count(Helmet)} elmi, nel deposito {InStore(Helmet)}, su disco {OnDisk(saved, HostName, Helmet)} e {StoredOnDisk(saved, Helmet)} («{taken}»)");

        // Il deposito pieno: la lavorazione non parte, i minerali restano, e si legge «Il deposito è pieno».
        var store = Match.Items!.Stores!.Of(Forge)!;
        for (var cell = 0; cell < store.Slots.Count; cell++)
        {
            store.Set(cell, new ItemPile(Guid.NewGuid(), Filler, 1));
        }

        Carry((Ore, 5));
        var full = await CraftAtForge(HelmetRecipe);
        Check(Count(Ore) == 5 && InStore(Helmet) == 0 && Ground.Count == 0 && full == "Il deposito è pieno",
            $"col deposito pieno: addosso {Count(Ore)} minerali, nel deposito {InStore(Helmet)} elmi, a terra {Ground.Count} («{full}»)");
        for (var cell = 0; cell < store.Slots.Count; cell++)
        {
            store.Set(cell, null);
        }

        // Una risposta senza codice (un rifiuto senza parole) non è una riuscita: la schermata non dice «Pronto».
        var forge = _main.Crafting!;
        var real = forge.Work;
        forge.Work = new FakeRecipeWork { Stores = Match.Items.Stores };
        var silent = await CraftAtForge(HelmetRecipe, waitForMessage: false);
        forge.Work = new FakeRecipeWork { Code = "items_dead", Stores = Match.Items.Stores };
        var dead = await CraftAtForge(HelmetRecipe);
        forge.Work = real;
        Check(!silent.StartsWith("Pronto", StringComparison.Ordinal) && dead == "Da morto non puoi toccare gli oggetti",
            $"alla Fucina una risposta senza codice o un rifiuto non dicono «Pronto»: «{silent}», «{dead}»");
        for (var slot = 0; slot < before.Count; slot++)
        {
            Mine.Set(slot, before[slot]);
        }

        _main.SaveCampaign();
        Screen.Toggle();
        Step("ospite-fucina");

        // 0b. SNZ-216: l'elmo che lavora Aldo, da client, è nel deposito dell'ospite, e si salva con la partita.
        await WaitStep("aldo-in-deposito");
        await WaitUntil(() => InStore(Helmet) == 1, 5);
        Check(InStore(Helmet) == 1 && StoredOnDisk(Load(campaignId), Helmet) == 1,
            $"l'elmo di Aldo è nel deposito dell'ospite ({InStore(Helmet)}) e su disco ({StoredOnDisk(Load(campaignId), Helmet)})");

        // 1. Aldo lascia a terra: il segnaposto compare anche qui, dove stava lui.
        var at = ParsePosition(await WaitStep("aldo-lasciato"));
        await WaitUntil(() => Ground.Count == 1, 5);
        CheckPlaceholder("quello lasciato da Aldo", at);
        Check(Truth(Aldo, Ore) == 0, $"l'ospite sa che Aldo non ha più il minerale ({Truth(Aldo, Ore)})");
        Step("ospite-visto");

        // SNZ-209: il rapporto di Aldo con l'elmo nel busto non si tiene; quello con l'elmo in testa sì, e l'ospite lo dice a tutti.
        await WaitStep("aldo-rapporto-storto");
        await Delay(1);
        var refused = _main.Campaign?.Characters.FirstOrDefault(character => character.Name == Aldo);
        Check(refused is { Equipment.Chest: null, Equipment.Head: null } && Truth(Aldo, Helmet) == 1,
            $"l'ospite respinge l'elmo nel busto: busto {refused?.Equipment.Chest?.ItemId.Value ?? "-"}, testa {refused?.Equipment.Head?.ItemId.Value ?? "-"}, nello zaino {Truth(Aldo, Helmet)}");
        Step("ospite-respinto");
        await WaitStep("aldo-elmo-in-testa");
        var seen = await WaitUntil(
            () => _main.Campaign?.Characters.FirstOrDefault(character => character.Name == Aldo)?.Equipment.Head?.ItemId == Helmet
                  && Match.Present.Any(present => present.Name == Aldo && present.Worn?.Contains(Helmet.Value) == true),
            5);
        Check(seen && Truth(Aldo, Helmet) == 0, $"l'ospite tiene l'elmo in testa ad Aldo e lo dice a tutti: {string.Join(", ", Match.Present.Select(present => $"{present.Name} [{string.Join(" ", present.Worn ?? [])}]"))}");
        Step("ospite-elmo-visto");

        // 4. La contesa: i due premono insieme, lo prende uno solo.
        await WaitStep("aldo-pronto-contesa");
        await WaitStep("bruna-pronta-contesa");
        Step("via-contesa");
        await WaitStep("aldo-contesa");
        await WaitStep("bruna-contesa");
        await WaitUntil(() => Truth(Aldo, Ore) + Truth(Bruna, Ore) == 7, 5);
        Check(new[] { Truth(Aldo, Ore), Truth(Bruna, Ore) }.Order().SequenceEqual([0, 7]) && Ground.Count == 0,
            $"contesa: lo prende uno solo (Aldo {Truth(Aldo, Ore)}, Bruna {Truth(Bruna, Ore)}) e a terra non resta niente ({Ground.Count})");
        Step("contesa-vista");

        // 5. Il dono, coi salvataggi dell'ospite e i rapporti dei due client a ogni fotogramma.
        await WaitStep("bruna-vuota");
        _spam = true;
        await WaitStep("aldo-dato");
        await WaitStep("bruna-ricevuto");
        _spam = false;
        await Delay(0.3);
        var disk = Load(campaignId);
        Check(Truth(Aldo, Ore) == 0 && Truth(Bruna, Ore) == 5 && OnDisk(disk, Aldo, Ore) == 0 && OnDisk(disk, Bruna, Ore) == 5,
            $"dono coi rapporti in ritardo: l'ospite ha Aldo {Truth(Aldo, Ore)} e Bruna {Truth(Bruna, Ore)}; su disco {OnDisk(disk, Aldo, Ore)} e {OnDisk(disk, Bruna, Ore)} (attesi 0 e 5)");
        Step("dono-visto");

        // 6. Bruna cambia l'inventario (18 minerali, un posto per due): Aldo dà solo quando l'ospite lo sa.
        await WaitStep("bruna-18");
        Log($"passo «bruna-18» visto; Bruna per l'ospite ha {Truth(Bruna, Ore)} minerali");
        await WaitUntil(() => Truth(Bruna, Ore) == 18, 10);
        Log($"l'ospite conosce l'inventario di Bruna: {Truth(Bruna, Ore)} minerali");
        Step("ospite-sa-18");

        // 7. Raccolta con l'inventario quasi pieno: il resto resta a terra per tutti.
        await WaitStep("bruna-raccolto-in-parte");
        await WaitUntil(() => Ground.Count == 1, 5);
        Check(Ground.Count == 1 && Truth(Bruna, Ore) == 20, $"raccolto in parte: a terra {Ground.Count} mucchio, Bruna {Truth(Bruna, Ore)}");
        Step("parte-vista");

        // 8. Bruna cambia l'inventario mentre il dono viaggia: ciò che non le entra è a terra, non perso.
        await WaitStep("bruna-traboccata");
        await WaitUntil(() => Ground.Count == 1, 5);
        Check(Ground.Count == 1 && Truth(Bruna, Ore) == 0 && Truth(Aldo, Ore) == 0 && Truth(Bruna, Armor) == 1,
            $"dono che non entra più: a terra {Ground.Count} mucchio, Bruna {Truth(Bruna, Ore)} minerali e {Truth(Bruna, Armor)} armatura, Aldo {Truth(Aldo, Ore)}");
        Step("trabocco-visto");

        // 9. Bruna cade col dono in viaggio: l'ospite lo ha già salvato addosso a lei.
        await WaitStep("aldo-dato-a-chi-cade");
        await WaitUntil(() => session.JoinedPlayers.Count == 1, 30);
        await Delay(0.3);
        disk = Load(campaignId);
        Check(OnDisk(disk, Bruna, Ore) == 4 && OnDisk(disk, Aldo, Ore) == 0 && Ground.Count == 0,
            $"il compagno cade col dono in viaggio: su disco Bruna {OnDisk(disk, Bruna, Ore)}, Aldo {OnDisk(disk, Aldo, Ore)}");
        Step("bruna-caduta");

        // 10. Aldo cade mentre dà: o il dono è passato o è rimasto a lui.
        await WaitStep("aldo-caduto");
        await WaitUntil(() => session.JoinedPlayers.Count == 1, 30);
        await Delay(0.5);
        disk = Load(campaignId);
        var left = OnDisk(disk, Aldo, Potion);
        var passed = OnDisk(disk, Bruna, Potion);
        Check(left + passed == 3 && (left == 0 || passed == 0), $"chi dà cade nello stesso istante: Aldo {left}, Bruna {passed} (3 in tutto)");
        Step("aldo-caduto-visto");

        // 11. L'ospite dà a Bruna e riceve da lei, con lo stesso percorso.
        await WaitStep("bruna-2-pronta");
        Carry((Armor, 1));
        await GiveTo(Bruna, Armor);
        Check(Count(Armor) == 0 && Screen.MessageLabel.Text.Length == 0, $"l'ospite ha dato l'armatura («{Screen.MessageLabel.Text}»)");
        Step("ospite-dato");
        var layout = await WaitStep("bruna-2-dato");
        Check(Layout(_main.Campaign, Bruna) == layout, $"l'ospite tiene la griglia di Bruna com'è da lei: {Layout(_main.Campaign, Bruna)}, lei {layout}");
        await WaitUntil(() => Count(Ore) == 4, 5);
        Check(Count(Ore) == 4 && Truth(Bruna, Ore) == 0, $"l'ospite ha ricevuto da Bruna {Count(Ore)} minerali (a lei {Truth(Bruna, Ore)})");

        session.Leave();
        disk = Load(campaignId);
        Check(OnDisk(disk, HostName, Ore) == 4 && OnDisk(disk, Bruna, Ore) == 0 && OnDisk(disk, Aldo, Ore) == 0
              && OnDisk(disk, Bruna, Armor) == 2 && OnDisk(disk, HostName, Armor) == 0,
            $"alla chiusura su disco: minerali Ospite {OnDisk(disk, HostName, Ore)}, Aldo {OnDisk(disk, Aldo, Ore)}, Bruna {OnDisk(disk, Bruna, Ore)}; armature Bruna {OnDisk(disk, Bruna, Armor)}");
        await Delay(0.5);
    }

    // ---------------------------------------------------------------- Aldo

    private async Task RunAldo()
    {
        await Enter(Aldo);
        Carry((Ore, 7));

        // 0. SNZ-27, SNZ-216: Aldo, Fabbro, lavora alla Fucina da client: chiede, l'ospite consuma e mette l'elmo nel deposito della Fucina,
        // che Aldo vede com'è per l'ospite. Lo vede anche Bruna, che entra dopo; poi Aldo lo trascina nello zaino (al passo 4).
        await WaitStep("ospite-fucina");
        var crafted = await CraftAtForge(HelmetRecipe);
        await WaitUntil(() => InStore(Helmet) == 1, 5);
        Check(Count(Ore) == 4 && Count(Helmet) == 0 && InStore(Helmet) == 1 && !Play!.Play!.Carried!.Settling && crafted == "Pronto: Elmo di ferro è nel deposito",
            $"alla Fucina da client: addosso {Count(Ore)} minerali e {Count(Helmet)} elmi, nel deposito {InStore(Helmet)} («{crafted}»)");

        // SNZ-273: l'ospite decide e dice l'esperienza del job a chi ha lavorato: 10 per una Fucina.
        var aldoJob = await WaitUntil(() => Play!.Play!.Simulation.State.Progression.ProgressOf(Play.Play.CharacterId).JobExperience == 10, 5);
        Check(aldoJob, $"esperienza del job di Aldo, da client, dopo una Fucina: {Play!.Play!.Simulation.State.Progression.ProgressOf(Play.Play.CharacterId).JobExperience} (si aspetta 10)");
        Step("aldo-in-deposito");
        Carry((Ore, 7));

        // 0b. SNZ-28: al Laboratorio Aldo, Fabbro, vede «Serve il job Alchimista» e le ricette spente.
        var laboratory = _main.Crafting!;
        laboratory.Open(Laboratory);
        await NextFrame();
        laboratory.Select(StrongPotionRecipe);
        var dimmed = laboratory.RecipeButtons.Count >= 2 && laboratory.RecipeButtons.All(CraftingScreen.IsDimmed);
        Check(laboratory.TitleLabel.Text == "Laboratorio" && laboratory.JobLabel.Text == "Serve il job Alchimista" && dimmed && laboratory.CraftButton.Disabled,
            $"al Laboratorio senza il job: «{laboratory.TitleLabel.Text}», «{laboratory.JobLabel.Text}», {laboratory.RecipeButtons.Count} ricette spente {dimmed}, «Lavora» spento {laboratory.CraftButton.Disabled}");
        laboratory.Close();
        await NextFrame();

        // 1. Lascia a terra, dopo aver fatto due passi.
        await Walk("move_right", 0.3);
        await PressItem(Ore, () => Screen.DropButton);
        await WaitUntil(() => Ground.Count == 1, 5);
        var here = Play!.Player.GlobalPosition;
        Check(Count(Ore) == 0 && Screen.GroundButtons.Count == 1 && Screen.GroundButtons[0].Text.Contains("×7", StringComparison.Ordinal),
            $"lasciato a terra: addosso {Count(Ore)}, a terra «{GroundText()}»");
        CheckPlaceholder("il proprio", here);
        Step("aldo-lasciato", FormatPosition(here));

        // 0c. SNZ-216: Bruna, entrata dopo, ha visto l'elmo nel deposito: Aldo lo trascina nello zaino.
        await WaitStep("bruna-vede-deposito");
        var taken = await TakeFromForge(Helmet, drag: true);
        await WaitUntil(() => InStore(Helmet) == 0, 5);
        Check(Count(Helmet) == 1 && InStore(Helmet) == 0 && taken == "Nello zaino",
            $"da client, trascinato dal deposito allo zaino: addosso {Count(Helmet)} elmi, nel deposito {InStore(Helmet)} («{taken}»)");

        // 0d. SNZ-209: decide l'ospite. Un rapporto con l'elmo indossato nel posto del busto non si tiene; con «Indossa» l'elmo va in testa,
        // e l'ospite lo tiene e lo dice a tutti.
        var mine = Play!.Play!.Carried!.WriteTo(_main.Campaign!.Characters.First(character => character.CharacterId == Play.Play.CharacterId));
        var helmet = mine.Inventory.First(placed => placed.Item.ItemId == Helmet).Item;
        var forged = mine with { Inventory = [.. mine.Inventory.Where(placed => placed.Item.ItemId != Helmet)], Equipment = mine.Equipment.With(EquipmentSlot.Chest, helmet) };
        _main.Session.ReportCharacter(CharacterWire.ToNet(forged), Match.Items!.Applied, Match.Items.Spilled);
        Step("aldo-rapporto-storto");
        await WaitStep("ospite-respinto");
        await PressItem(Helmet, () => Screen.EquipButton);
        var worn = Play.Play.Carried.Equipment;
        Check(worn[EquipmentSlot.Head]?.ItemId == Helmet && worn[EquipmentSlot.Chest] is null && Count(Helmet) == 0 && Screen.Figure.SlotButton(EquipmentSlot.Head).Icon is not null,
            $"«Indossa» mette l'elmo in testa: testa {worn[EquipmentSlot.Head]?.ItemId.Value ?? "-"}, busto {worn[EquipmentSlot.Chest]?.ItemId.Value ?? "-"}, nello zaino {Count(Helmet)}");
        Step("aldo-elmo-in-testa");
        await WaitStep("ospite-elmo-visto");
        Carry();

        // 4. La contesa.
        await WaitStep("bruna-lontana");
        Step("aldo-pronto-contesa");
        await Contest("aldo-contesa");

        // 5. Il dono: due pressioni nello stesso fotogramma, rapporti a ogni fotogramma.
        await WaitStep("contesa-vista");
        Carry((Ore, 5));
        Step("aldo-5");
        await WaitStep("bruna-vuota");
        await WaitUntil(() => GiveButton(Bruna) is not null && GiveButton(HostName) is not null, 5);
        Check(GiveButton(Bruna) is { Disabled: false } && GiveButton(HostName) is { Disabled: false },
            $"«Dai» si accende coi nomi dei compagni vicini: {string.Join(", ", Screen.GiveTargetButtons.Select(button => button.Text))}");
        _spam = true;
        var button = GiveButton(Bruna);
        Select(Ore);
        button?.EmitSignal(BaseButton.SignalName.Pressed);
        button?.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Count(Ore) == 0, 5);
        await Delay(0.5);
        _spam = false;
        Check(Count(Ore) == 0, $"dato a Bruna: ad Aldo restano {Count(Ore)} minerali");
        Step("aldo-dato");
        await WaitStep("dono-visto");

        // 6. Il compagno ha posto solo per due, poi per niente.
        await WaitStep("ospite-sa-18");
        Carry((Ore, 5));
        await GiveTo(Bruna, Ore);
        Check(Count(Ore) == 3 && Screen.MessageLabel.Text.Contains("pieno", StringComparison.Ordinal),
            $"il compagno ha posto per due: ad Aldo restano {Count(Ore)}, «{Screen.MessageLabel.Text}»");
        Screen.ShowMessage(null);
        await GiveTo(Bruna, Ore);
        Check(Count(Ore) == 3 && Screen.MessageLabel.Text.Contains("pieno", StringComparison.Ordinal),
            $"il compagno è pieno: ad Aldo restano {Count(Ore)}, «{Screen.MessageLabel.Text}»");

        // 7. Lascia i tre a terra: Bruna, piena, non li prende; poi ne prende uno, e Aldo il resto.
        await PressItem(Ore, () => Screen.DropButton);
        Step("aldo-lasciati-3");
        await WaitStep("parte-vista");
        await WaitUntil(() => GroundText().Contains("×2", StringComparison.Ordinal), 5);
        Check(GroundText().Contains("×2", StringComparison.Ordinal), $"ciò che a Bruna non è entrato è ancora a terra: «{GroundText()}»");
        Screen.GroundButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Count(Ore) == 2, 5);
        Check(Count(Ore) == 2 && await WaitUntil(() => Ground.Count == 0, 5), $"Aldo raccoglie il resto ({Count(Ore)}), a terra non resta niente");

        // 8. Il dono mentre Bruna è ferma e poi si toglie l'armatura.
        Step("aldo-raccolto");
        await WaitStep("bruna-si-ferma");
        await GiveTo(Bruna, Ore);
        Check(Count(Ore) == 0, $"dato mentre Bruna è ferma: ad Aldo restano {Count(Ore)}");
        Step("aldo-dato-a-ferma");
        await WaitStep("trabocco-visto");
        await WaitUntil(() => GroundText().Contains("×2", StringComparison.Ordinal), 5);
        Screen.GroundButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Count(Ore) == 2, 5);
        Check(Count(Ore) == 2, $"Aldo riprende da terra ciò che a Bruna non è entrato ({Count(Ore)})");

        // 9. Il dono a chi cade.
        Carry((Ore, 4));
        Step("aldo-pronto-caduta");
        await WaitStep("bruna-cade");
        await GiveTo(Bruna, Ore);
        Check(Count(Ore) == 0, $"dato a chi sta cadendo: ad Aldo restano {Count(Ore)}");
        Step("aldo-dato-a-chi-cade");
        await WaitStep("bruna-caduta");
        var gone = await WaitUntil(() => GiveButton(Bruna) is null, 5);
        Check(gone, "uscita Bruna, «Dai a Bruna» non c'è più");

        // 10. Cade mentre dà.
        Carry((Potion, 3));
        await WaitStep("bruna-2-rientrata");
        await WaitUntil(() => GiveButton(Bruna) is not null, 5);
        await Delay(0.5);
        Select(Potion);
        GiveButton(Bruna)?.EmitSignal(BaseButton.SignalName.Pressed);

        // Esce dal menu in partita (SNZ-93) con la richiesta ancora in viaggio: l'ultimo rapporto ha ancora l'oggetto,
        // e arriva dopo che l'ospite l'ha dato; niente è confermato.
        _main.OpenGameMenu();
        _main.GameMenu!.ReturnButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => _main.Menu is not null, 5);
        Check(_main.Session.State == SessionState.Idle && _main.World.GetChildCount() == 0, "Aldo è uscito dal menu in partita");
        Step("aldo-caduto");
        await Delay(0.3);
    }

    // ---------------------------------------------------------------- Bruna

    private async Task RunBruna()
    {
        await Enter(Bruna, job: Alchemist);

        // 0. SNZ-27: Bruna, Alchimista, vede «Serve il job Fabbro» e la ricetta spenta; chiedendolo lo stesso all'ospite, lui rifiuta e niente cambia.
        var before = Mine.Slots.ToList();
        Carry((Ore, 5));
        var forge = _main.Crafting ?? throw new InvalidOperationException("la scena non ha la schermata della lavorazione");
        forge.Open(Forge);
        await NextFrame();
        forge.Select(HelmetRecipe);
        var spent = forge.RecipeButtonOf(HelmetRecipe) is { } tile && CraftingScreen.IsDimmed(tile);
        Check(forge.JobLabel.Text == "Serve il job Fabbro" && spent && forge.CraftButton.Disabled,
            $"alla Fucina senza il job: «{forge.JobLabel.Text}», ricetta spenta {spent}, «Lavora» spento {forge.CraftButton.Disabled}");
        // La schermata non la chiede: la risposta la scrive l'inventario, che ascolta le stesse risposte.
        Screen.ShowMessage(null);
        Match.Items!.Craft(HelmetRecipe);
        await WaitUntil(() => Screen.MessageLabel.Text.Length > 0, 5);
        Check(Count(Ore) == 5 && Count(Helmet) == 0 && !Play!.Play!.Carried!.Settling && Screen.MessageLabel.Text == "Questa ricetta è di un altro job",
            $"l'ospite rifiuta la ricetta a chi non ha il job: addosso {Count(Ore)} minerali e {Count(Helmet)} elmi («{Screen.MessageLabel.Text}»)");
        forge.Close();

        // 0b. SNZ-28: al Laboratorio Bruna, Alchimista, fa le due pozioni dalle erbe: i materiali vanno via, le pozioni nel suo deposito.
        Carry((Herb, 5), (Ore, 1));
        var strong = await CraftAt(Laboratory, StrongPotionRecipe);
        var vigor = await CraftAt(Laboratory, VigorRecipe);
        await WaitUntil(() => InStore(Vigor, Laboratory) == 1, 5);
        Check(Count(Herb) == 0 && Count(Ore) == 0 && InStore(StrongPotion, Laboratory) == 1 && InStore(Vigor, Laboratory) == 1
            && strong == "Pronto: Pozione di cura forte è nel deposito" && vigor == "Pronto: Pozione del vigore è nel deposito",
            $"al Laboratorio: addosso {Count(Herb)} erbe e {Count(Ore)} minerali, nel deposito {InStore(StrongPotion, Laboratory)} e {InStore(Vigor, Laboratory)} pozioni («{strong}», «{vigor}»)");

        // SNZ-273: anche il Laboratorio dà l'esperienza, e a un client la dice l'ospite: due lavori, 20; il lavoro che l'ospite ha rifiutato non conta.
        var bunaJob = await WaitUntil(() => Play!.Play!.Simulation.State.Progression.ProgressOf(Play.Play.CharacterId).JobExperience == 20, 5);
        Check(bunaJob, $"esperienza del job di Bruna dopo due lavori al Laboratorio: {Play!.Play!.Simulation.State.Progression.ProgressOf(Play.Play.CharacterId).JobExperience} (si aspetta 20)");
        for (var slot = 0; slot < before.Count; slot++)
        {
            Mine.Set(slot, before[slot]);
        }

        _main.SaveCampaign();

        // SNZ-216: il deposito della Fucina lo vedono tutti, anche chi entra dopo: l'elmo lavorato da Aldo c'è anche qui.
        await WaitStep("aldo-in-deposito");
        await WaitUntil(() => InStore(Helmet) == 1, 5);
        Check(InStore(Helmet) == 1, $"Bruna vede l'elmo di Aldo nel deposito della Fucina ({InStore(Helmet)})");
        Step("bruna-vede-deposito");

        // 2. Chi entra dopo vede ciò che è già a terra.
        var seen = await WaitUntil(() => Ground.Count == 1, 5);
        Check(seen, $"chi entra dopo vede l'oggetto a terra ({Ground.Count})");
        if (seen)
        {
            CheckPlaceholder("quello lasciato prima che entrasse", ParsePosition(await WaitStep("aldo-lasciato")));
        }

        // 3. Da lontano non si raccoglie, nemmeno chiedendolo all'ospite senza passare dalla schermata.
        var id = Ground.Keys.FirstOrDefault();
        var start = Play!.Player.GlobalPosition;
        await Walk("move_down", 1.2);
        Screen.ShowMessage(null);
        var offered = Screen.GroundButtons.Count;
        Match.RequestPickup(id);
        await Delay(0.6);
        Check(start.DistanceTo(Play.Player.GlobalPosition) > 4f && offered == 0 && Match.Entities.ContainsKey(id) && Count(Ore) == 0
              && Screen.MessageLabel.Text.Contains("lontano", StringComparison.Ordinal),
            $"da {start.DistanceTo(Play.Player.GlobalPosition):0.0} m non si raccoglie: voci a terra {offered}, resta a terra {Match.Entities.ContainsKey(id)}, «{Screen.MessageLabel.Text}»");
        await Walk("move_up", 1.2);
        await WaitUntil(() => Screen.GroundButtons.Count == 1, 5);
        Check(Screen.GroundButtons.Count == 1, $"tornata vicino, la voce a terra c'è di nuovo: «{GroundText()}»");

        // 4. La contesa.
        Step("bruna-lontana");
        Step("bruna-pronta-contesa");
        await Contest("bruna-contesa");

        // 5. Riceve il dono, mandando rapporti a ogni fotogramma.
        await WaitStep("contesa-vista");
        Carry();
        await WaitStep("aldo-5");
        Step("bruna-vuota");
        _spam = true;
        await WaitUntil(() => Count(Ore) == 5, 10);
        await Delay(0.5);
        _spam = false;
        Check(Count(Ore) == 5 && Mine.Slots.Count(pile => pile is not null) == 1, $"Bruna ha ricevuto il dono una volta sola ({Count(Ore)})");
        Step("bruna-ricevuto");
        await WaitStep("dono-visto");

        // 6. Posto solo per due.
        // Il rapporto all'ospite può arrivare in ritardo (--report-delay-ms, per riprodurre un PC carico): il passo
        // di Aldo aspetta che sia l'ospite a dire di conoscere l'inventario nuovo, non questo processo.
        var delay = _options.GetInt("report-delay-ms", 0);
        Fill([.. Enumerable.Repeat((Filler, 1), Mine.Slots.Count - 1), (Ore, 18)]);
        Log("inventario cambiato in locale: 18 minerali");
        Step("bruna-18");
        if (delay > 0)
        {
            await Delay(delay / 1000.0);
        }

        _main.SaveCampaign();
        Screen.ShowMessage(null);
        Log("rapporto all'ospite partito");

        // 7. Piena, non raccoglie; con posto per uno, ne prende uno.
        await WaitStep("aldo-lasciati-3");
        await WaitUntil(() => Screen.GroundButtons.Count == 1, 5);
        Check(Count(Ore) == 20, $"Bruna ha riempito la sua pila col dono ({Count(Ore)})");
        Screen.GroundButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        await Delay(0.5);
        Check(Count(Ore) == 20 && Ground.Count == 1 && Screen.MessageLabel.Text == FullMessage,
            $"con l'inventario pieno non raccoglie: {Count(Ore)}, a terra {Ground.Count}, «{Screen.MessageLabel.Text}»");
        Carry([.. Enumerable.Repeat((Filler, 1), Mine.Slots.Count - 1), (Ore, 19)]);
        Screen.GroundButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Count(Ore) == 20, 5);
        await WaitUntil(() => GroundText().Contains("×2", StringComparison.Ordinal), 5);
        Check(Count(Ore) == 20 && GroundText().Contains("×2", StringComparison.Ordinal) && Screen.MessageLabel.Text == FullMessage,
            $"con posto per uno ne prende uno: {Count(Ore)}, a terra «{GroundText()}», «{Screen.MessageLabel.Text}»");
        Step("bruna-raccolto-in-parte");

        // 8. Libere solo le celle dell'armatura, che ha addosso; ferma mentre arriva il dono, poi (prima di leggerlo) la toglie.
        await WaitStep("aldo-raccolto");
        Carry([(Armor, 1), .. Enumerable.Repeat((Filler, 1), Mine.Slots.Count - 4)]);
        await PressItem(Armor, () => Screen.EquipButton);
        Check(FreeCells() == 4, $"Bruna ha l'armatura addosso e libere solo le sue celle ({FreeCells()})");
        await Delay(0.5);
        Step("bruna-si-ferma");
        FreezeUntil("aldo-dato-a-ferma");
        Screen.ChestButton.EmitSignal(BaseButton.SignalName.Pressed);
        Check(FreeCells() == 0, "Bruna si è tolta l'armatura prima di sapere del dono: inventario pieno");
        await WaitUntil(() => Screen.GroundButtons.Count == 1, 5);
        Check(Count(Ore) == 0 && Count(Armor) == 1 && GroundText().Contains("×2", StringComparison.Ordinal),
            $"il dono che non entra più è a terra accanto a lei: «{GroundText()}», addosso {Count(Ore)} minerali");
        Step("bruna-traboccata");

        // 9. Cade (senza più leggere la rete) mentre Aldo le dà.
        await WaitStep("aldo-pronto-caduta");
        Carry((Armor, 1));
        await Delay(0.5);
        Step("bruna-cade");
        FreezeUntil("aldo-dato-a-chi-cade");
        Check(Count(Ore) == 0, "Bruna cade senza aver saputo del dono");

        // L'ultimo rapporto parte senza il dono, quando l'ospite gliel'ha già messo addosso.
        // Un fotogramma, perché parta davvero; poi esce senza confermare niente.
        _main.SaveCampaign();
        await NextFrame();
        _main.Session.Leave();
        await Delay(0.3);
    }

    private async Task RunBrunaAgain()
    {
        await Enter(Bruna, create: false);
        Check(Count(Ore) == 4 && Count(Armor) == 1, $"rientrando, Bruna ritrova il dono che non aveva visto arrivare: {Count(Ore)} minerali, {Count(Armor)} armatura");
        Step("bruna-2-rientrata");
        await WaitStep("aldo-caduto-visto");
        Step("bruna-2-pronta");
        await WaitStep("ospite-dato");
        await WaitUntil(() => Count(Armor) == 2, 5);
        Check(Count(Armor) == 2, $"Bruna ha ricevuto l'armatura dall'ospite ({Count(Armor)})");
        await GiveTo(HostName, Ore);
        Check(Count(Ore) == 0, $"Bruna ha dato all'ospite ({Count(Ore)} restano)");

        // 12. La griglia (SNZ-198): un'armatura sopra l'altra, o fuori dalla griglia, l'ospite la respinge; su celle libere passa.
        var armors = Enumerable.Range(0, Mine.Slots.Count).Where(cell => Mine.Slots[cell]?.ItemId == Armor).ToList();
        var before = Layout(Mine);
        await Arrange(armors[0], armors[1]);
        Check(Layout(Mine) == before && Screen.MessageLabel.Text == DoesNotFitMessage,
            $"un'armatura sopra l'altra è respinta: «{Screen.MessageLabel.Text}», griglia {Layout(Mine)}");
        await Arrange(armors[0], Mine.SlotAt(Mine.Width - 1, 0));
        Check(Layout(Mine) == before && Screen.MessageLabel.Text == DoesNotFitMessage,
            $"un'armatura fuori dalla griglia è respinta: «{Screen.MessageLabel.Text}», griglia {Layout(Mine)}");
        var free = Enumerable.Range(0, Mine.Slots.Count).Last(cell => cell != armors[0] && Mine.Fits(cell, Armor, armors[0]));
        await ArrangeOnScreen(armors[0], free);
        Check(Mine.Slots[free]?.ItemId == Armor && Mine.Slots[armors[0]] is null && Screen.MessageLabel.Text.Length == 0,
            $"un'armatura su celle libere passa: nella cella {free} c'è {Mine.Slots[free]?.ItemId.Value}, «{Screen.MessageLabel.Text}»");
        Step("bruna-2-dato", Layout(Mine));
        await WaitUntil(() => _main.Session.State == SessionState.Idle, 20);
    }

    // ---------------------------------------------------------------- gesti

    /// <summary>Entra da «Unisciti», crea il personaggio se serve, aspetta l'ospite e apre l'inventario.</summary>
    private async Task Enter(string name, bool create = true, JobId? job = null)
    {
        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = $"127.0.0.1:{_options.RequireInt("port")}";
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (create)
        {
            await WaitUntil(() => _main.JoinCreation is not null, StepTimeoutSec);
            var screen = _main.JoinCreation ?? throw new InvalidOperationException("l'ospite non chiede di creare il personaggio");
            screen.CharacterNameEdit.Text = name;
            screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, name);
            if (job is { } chosen)
            {
                var index = screen.Choices.Jobs.ToList().FindIndex(choice => choice.Id == chosen.Value);
                screen.JobButtons[index].ButtonPressed = true;
            }
            screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        await WaitUntil(() => Play?.Play is not null && Match.HostInWorld, StepTimeoutSec);
        Check(Play?.Play is not null && (job is null || Play.Play.Carried!.Job == job), $"{name} è in partita");
        Screen.Toggle();
        await NextFrame();
    }

    /// <summary>Apre la Fucina, sceglie e lavora la ricetta <paramref name="recipe"/> e aspetta la risposta; poi la chiude e dice il messaggio a schermo.</summary>
    private Task<string> CraftAtForge(RecipeId recipe, bool waitForMessage = true) => CraftAt(Forge, recipe, waitForMessage);

    private async Task<string> CraftAt(StructureId structure, RecipeId recipe, bool waitForMessage = true)
    {
        var forge = _main.Crafting ?? throw new InvalidOperationException("la scena non ha la schermata della lavorazione");
        forge.Open(structure);
        await NextFrame();
        var tile = forge.RecipeButtonOf(recipe) ?? throw new InvalidOperationException($"{structure.Value} non ha la ricetta {recipe.Value}");
        tile.EmitSignal(BaseButton.SignalName.Pressed);
        await NextFrame();
        Check(forge.Selected == recipe && !forge.CraftButton.Disabled, $"a {forge.TitleLabel.Text} «{tile.Text}» si sceglie e «{forge.CraftButton.Text}» si preme ({forge.JobLabel.Text})");
        forge.CraftButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (waitForMessage)
        {
            await WaitUntil(() => forge.MessageLabel.Text.Length > 0, 5);
        }
        else
        {
            await NextFrame();
        }

        var message = forge.MessageLabel.Text;
        forge.Close();
        await NextFrame();
        return message;
    }

    /// <summary>
    /// Apre la Fucina e mette nello zaino la pila di <paramref name="item"/> del deposito: sceglie la pila e preme «Nello zaino», o la
    /// trascina col mouse sullo zaino (<paramref name="drag"/>). Aspetta la risposta e dice il messaggio a schermo.
    /// </summary>
    private async Task<string> TakeFromForge(ItemId item, bool drag = false)
    {
        var forge = _main.Crafting ?? throw new InvalidOperationException("la scena non ha la schermata della lavorazione");
        forge.Open(Forge);
        await NextFrame();
        var store = Match.Items!.Stores!.Of(Forge)!;
        var slot = store.Slots.ToList().FindIndex(pile => pile?.ItemId == item);
        Check(slot >= 0 && forge.StoreGrid.Tiles.ContainsKey(slot), $"nel deposito a schermo c'è {item.Value} (posto {slot})");
        forge.StoreGrid.Choose(slot);
        if (drag)
        {
            Check(forge.StoreGrid.DroppedOutside(slot, forge.BagGrid.GetGlobalRect().GetCenter()), "la pila lasciata sullo zaino si prende");
        }
        else
        {
            forge.TakeButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        await WaitUntil(() => forge.MessageLabel.Text.Length > 0, 5);
        var message = forge.MessageLabel.Text;
        forge.Close();
        await NextFrame();
        return message;
    }

    /// <summary>Quanti <paramref name="item"/> ci sono nel deposito della Fucina, come lo vede questo PC.</summary>
    private int InStore(ItemId item, StructureId? structure = null) =>
        Match.Items?.Stores?.Of(structure ?? Forge)?.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity) ?? -1;

    /// <summary>Addosso solo queste pile (il comando della prova), e il rapporto all'ospite.</summary>
    private void Carry(params (ItemId Item, int Quantity)[] piles)
    {
        Fill(piles);
        _main.SaveCampaign();
        Screen.ShowMessage(null);
    }

    // Le pile nel loro ordine, ognuna nella prima cella dove entra (SNZ-198).
    private void Fill(params (ItemId Item, int Quantity)[] piles)
    {
        for (var slot = 0; slot < Mine.Slots.Count; slot++)
        {
            Mine.Set(slot, null);
        }

        foreach (var (item, quantity) in piles)
        {
            var cell = Enumerable.Range(0, Mine.Slots.Count).First(cell => Mine.Fits(cell, item));
            Mine.Set(cell, new ItemPile(Guid.NewGuid(), item, quantity));
        }
    }

    private int FreeCells() => Enumerable.Range(0, Mine.Slots.Count).Count(cell => Mine.CoveredBy(cell) is null);

    /// <summary>Chiede all'ospite di spostare la pila della cella <paramref name="slot"/> nella cella <paramref name="to"/>, e aspetta la risposta.</summary>
    private async Task Arrange(int slot, int to)
    {
        Screen.ShowMessage(null);
        Match.Items!.Arrange(slot, to);
        await WaitUntil(() => !Play!.Play!.Carried!.Settling, 5);
        await Delay(0.3);
    }

    /// <summary>Come il giocatore (SNZ-81): A sulla pila nella griglia, A sulla cella d'arrivo; la richiesta va all'ospite.</summary>
    private async Task ArrangeOnScreen(int slot, int to)
    {
        Screen.ShowMessage(null);
        Screen.Grid.Choose(slot);
        Screen.Grid.Choose(to);
        await WaitUntil(() => !Play!.Play!.Carried!.Settling, 5);
        await Delay(0.3);
    }

    private static string Layout(CharacterInventory inventory) =>
        string.Join(",", inventory.Placed.Select(placed => $"{placed.X}/{placed.Y}:{placed.Pile.ItemId.Value}×{placed.Pile.Quantity}"));

    private static string Layout(Campaign? campaign, string name) =>
        string.Join(",", campaign?.Characters.FirstOrDefault(character => character.Name == name)?.Inventory
            .OrderBy(placed => (placed.Y, placed.X))
            .Select(placed => $"{placed.X}/{placed.Y}:{placed.Item.ItemId.Value}×{placed.Item.Quantity}") ?? []);

    private int Count(ItemId item) => Mine.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity);

    private void Select(ItemId item)
    {
        var slot = Mine.Slots.ToList().FindIndex(pile => pile?.ItemId == item);
        if (slot < 0)
        {
            Check(false, $"{item.Value} non è nell'inventario");
            return;
        }

        Screen.SlotButtons[slot].EmitSignal(BaseButton.SignalName.Pressed);
    }

    /// <summary>Sceglie la pila di <paramref name="item"/> e preme il pulsante; poi il tempo che l'ospite risponda.</summary>
    private async Task PressItem(ItemId item, Func<Button?> button)
    {
        Select(item);
        button()?.EmitSignal(BaseButton.SignalName.Pressed);
        await Delay(0.4);
    }

    private async Task GiveTo(string name, ItemId item)
    {
        await WaitUntil(() => GiveButton(name) is not null, 5);
        Check(GiveButton(name) is not null, $"c'è «Dai a {name}»");
        await PressItem(item, () => GiveButton(name));
    }

    private Button? GiveButton(string name) =>
        Screen.GiveTargetButtons.FirstOrDefault(button => button.Text.EndsWith(" " + name, StringComparison.Ordinal));

    private async Task Contest(string step)
    {
        Carry();
        await WaitStep("via-contesa");
        Screen.GroundButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Ground.Count == 0, 5);
        await Delay(0.3);
        Check(Ground.Count == 0 && Count(Ore) is 0 or 7, $"contesa: sparito anche qui, addosso {Count(Ore)}");
        Step(step);
    }

    private async Task Walk(string action, double seconds)
    {
        // Con la schermata aperta il personaggio sta fermo: si chiude, si cammina e si riapre.
        var open = Screen.Visible;
        if (open)
        {
            Screen.Toggle();
        }

        Input.ActionPress(action);
        await Delay(seconds);
        Input.ActionRelease(action);
        await Delay(0.4);
        if (open)
        {
            Screen.Toggle();
        }

        await NextFrame();
    }

    /// <summary>Il processo si ferma (non legge la rete) finché l'altro non ha fatto il passo, e un attimo in più.</summary>
    private void FreezeUntil(string step)
    {
        for (var i = 0; i < 80 && !File.Exists(StepPath(step)); i++)
        {
            Thread.Sleep(50);
        }

        Thread.Sleep(200);
    }

    private string GroundText() => string.Join(" · ", Screen.GroundButtons.Select(button => button.Text));

    private void CheckPlaceholder(string which, Vector3 at)
    {
        var entity = Ground.Values.FirstOrDefault();
        var visible = entity is not null && entity.IsVisibleInTree() && entity.FindChildren("*", nameof(MeshInstance3D), true, false).Count > 0;
        Check(visible && entity!.GlobalPosition.DistanceTo(at) < 0.3f,
            $"il segnaposto nel mondo ({which}) si vede a {entity?.GlobalPosition.ToString() ?? "-"}, lasciato in {at}");
    }

    // ---------------------------------------------------------------- lo stato dell'ospite

    /// <summary>Quanti <paramref name="item"/> ha il personaggio nella partita dell'ospite, adesso.</summary>
    private int Truth(string name, ItemId item) => OnDisk(_main.Campaign, name, item);

    private static int OnDisk(Campaign? campaign, string name, ItemId item) =>
        campaign?.Characters.FirstOrDefault(character => character.Name == name)?.Inventory
            .Where(stack => stack.Item.ItemId == item).Sum(stack => stack.Item.Quantity) ?? -1;

    private static int StoredOnDisk(Campaign? campaign, ItemId item) =>
        campaign?.StructureStores?.Where(store => store.StructureId == Forge).SelectMany(store => store.Items)
            .Where(placed => placed.Item.ItemId == item).Sum(placed => placed.Item.Quantity) ?? -1;

    private Campaign? Load(Guid campaignId)
    {
        var loaded = new CampaignStore(SaveLocation.OpenStorage(), _main.Simulation!.Content).Load(campaignId);
        return loaded.IsSuccess ? loaded.Value : null;
    }

    private static void CreateCampaign()
    {
        var content = GameComposition.Compose(new GodotContentSource("res://dati")).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var settings = new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value;
        var member = new CampaignMember(settings.MemberId, HostName);
        var request = new NewGameRequest(CampaignName, HostName, new("human"), new("warrior"), new("blacksmith"));
        var created = NewGame.Create(new CampaignStore(storage, content), content, Guid.NewGuid(), CampaignName, request.ToCharacter(Guid.NewGuid(), member, Main.BaseCampStart), "test", DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException($"partita di prova non creata: {string.Join("; ", created.Errors)}");
        }
    }

    // ---------------------------------------------------------------- passi e comuni

    private string StepPath(string name) => Path.Combine(_steps, name + ".txt");

    private void Step(string name, string content = "ok")
    {
        Directory.CreateDirectory(_steps);
        StepFiles.WriteAtomically(StepPath(name), content);
    }

    private async Task<string> WaitStep(string name)
    {
        if (!await WaitUntil(() => File.Exists(StepPath(name)), StepTimeoutSec))
        {
            throw new TimeoutException($"il passo «{name}» non è arrivato");
        }

        return StepFiles.ReadAllText(StepPath(name));
    }

    private static string FormatPosition(Vector3 at) => string.Create(CultureInfo.InvariantCulture, $"{at.X} {at.Y} {at.Z}");

    private static Vector3 ParsePosition(string text)
    {
        var parts = text.Split(' ').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return new Vector3(parts[0], parts[1], parts[2]);
    }

    private void Finish(int code)
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        Callable.From(() =>
        {
            _main?.Session.Leave();
            Log($"uscita col codice {code}");
            GameExit.Quit(GetTree(), code);
        }).CallDeferred();
    }

    private void Check(bool ok, string message)
    {
        Log((ok ? "OK " : "FALLITO ") + message);
        if (!ok)
        {
            _failures++;
        }
    }

    private void Log(string message) => GD.Print($"{Tag} {DateTime.Now:HH:mm:ss.fff} {_role}: {message}");

    private async Task<bool> WaitUntil(Func<bool> condition, double timeoutSec)
    {
        var deadline = Time.GetTicksMsec() + (ulong)(timeoutSec * 1000);
        while (!condition())
        {
            if (_finished || Time.GetTicksMsec() > deadline)
            {
                return false;
            }

            await NextFrame();
        }

        return true;
    }

    private async Task NextFrame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private async Task Delay(double seconds) =>
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
