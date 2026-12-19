using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Save;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei test (ARCHITETTURA §9.5), runner nostro: carica la scena principale del progetto
/// coi dati veri, poi con dati sbagliati, con un parametro cambiato e con uno mancante (T-002), controlla le scene d'aspetto citate dai dati, i modelli e il corpo base (T-060), i moduli e la tinta (T-065), le animazioni (SNZ-88),
/// il mercante senza modello (SNZ-30), il movimento nella scena di prova (T-004), i salvataggi (T-008), i testi (T-003), il menu e le opzioni (T-007), la grafica (SNZ-96), la creazione del personaggio (T-013), il suo aspetto (SNZ-121) coi capelli che cadono (SNZ-145), l'inventario (T-015), la schermata dell'inventario (T-016), il combattimento e le pozioni (T-018), la camera, la mira e il puntatore (T-067), i segni di ciò che è fuori schermo (SNZ-94), la camera nei corridoi (SNZ-107), il rientro nell'ultimo punto (T-011), la scala e il soppalco (SNZ-110), il menu in partita (SNZ-93), Ospita e Unisciti (T-009), la sincronizzazione dell'ospite (T-010), esperienza e livello (T-014), la morte, il corpo e la rinascita (SNZ-42), il tema «Forgia» su tutte le schermate (SNZ-75), e chiude il
/// motore col codice d'uscita dell'esito (0 riuscito, 1 fallito). Si lancia solo con
/// strumenti/test-game, che forza --headless.
/// </summary>
public partial class SmokeTest : Node
{
    private const string DataDirectory = "res://dati";
    private const string TestPlayScene = "res://scenes/world/test_play.tscn";

    public override async void _Ready()
    {
        var mainScenePath = ProjectSettings.GetSetting("application/run/main_scene").AsString();
        var scene = GD.Load<PackedScene>(mainScenePath);
        if (scene is null)
        {
            GD.PrintErr($"[test-game] FALLITO: la scena principale non si carica ({mainScenePath})");
            GameExit.Quit(GetTree(), 1);
            return;
        }

        // SNZ-338: con --solo=<nome> (strumenti/test-game -Solo) solo la prova di quel nome, per riprovarla senza aspettare le altre.
        if (OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith(SoloArgument, StringComparison.Ordinal)) is { } solo)
        {
            var only = await Solo(solo[SoloArgument.Length..], scene);
            foreach (var failure in only)
            {
                GD.PrintErr($"[test-game] FALLITO: {failure}");
            }

            GD.Print(only.Count == 0 ? $"[test-game] RIUSCITO: {solo}" : $"[test-game] {only.Count} controlli falliti");
            GameExit.Quit(GetTree(), only.Count == 0 ? 0 : 1);
            return;
        }

        var failures = new List<string>();
        failures.AddRange(await MainSceneLoads(scene, mainScenePath));
        failures.AddRange(await BrokenDataStopsTheGame(scene));
        failures.AddRange(await MerchantWithoutModelStopsTheGame(scene));
        failures.AddRange(await ChangedParameterReachesTheGame(scene));
        failures.AddRange(await MissingParameterIsNamedAtStartup(scene));
        failures.AddRange(ContentVisualsCheck.Run(DataDirectory));
        failures.AddRange(await ModelCheck.Run(this));
        failures.AddRange(await ModularRigCheck.Run(this));
        failures.AddRange(await BendingFigureCheck.Run(this, GD.Load<PackedScene>(TestPlayScene)));
        failures.AddRange(await AnimationCheck.Run(this, GD.Load<PackedScene>(TestPlayScene)));
        failures.AddRange(await MovementCheck.Run(this, GD.Load<PackedScene>(TestPlayScene)));
        failures.AddRange(SaveCheck.Run(DataDirectory));
        failures.AddRange(await TextsAreTranslated(scene));
        failures.AddRange(await MenuCheck.Run(this, scene));
        failures.AddRange(await LoadingCheck.Run(this, scene));
        failures.AddRange(await HostJoinCheck.Run(this, scene));
        failures.AddRange(await SyncCheck.Run(this, scene));
        failures.AddRange(await RelayCheck.Run(this, scene));
        failures.AddRange(await OptionsCheck.Run(this, scene));
        failures.AddRange(await GraphicsCheck.Run(this, scene));
        failures.AddRange(await CharacterCreationCheck.Run(this, scene));
        failures.AddRange(await CreationLayoutCheck.Run(this, scene));
        failures.AddRange(await AppearanceCheck.Run(this, scene));
        failures.AddRange(await ClassOutfitCheck.Run(this, scene));
        failures.AddRange(await FaceCheck.Run(this, scene));
        failures.AddRange(await ProgressionCheck.Run(this, scene));
        failures.AddRange(await ClassRunCheck.Run(this, scene));
        failures.AddRange(await InventoryCheck.Run(this, scene));
        failures.AddRange(await InventoryScreenCheck.Run(this, scene));
        failures.AddRange(await CraftingScreenCheck.Run(this, scene));
        failures.AddRange(await ClassTreeScreenCheck.Run(this, scene));
        failures.AddRange(await RunClassCheck.Run(this, scene));
        failures.AddRange(await DialogueCheck.Run(this, scene));
        failures.AddRange(await DialogueTesterCheck.Run(this, scene));
        failures.AddRange(await QuestBoardCheck.Run(this, scene));
        failures.AddRange(await HandworkCheck.Run(this, scene));
        failures.AddRange(await HandworkCheck.RunLaboratory(this, scene));
        failures.AddRange(await CombatCheck.Run(this, scene));
        failures.AddRange(await ShotCheck.Run(this, scene));
        failures.AddRange(await StrikeCheck.Run(this, scene));
        failures.AddRange(await HurtboxCheck.Run(this));
        failures.AddRange(await CameraCheck.Run(this, scene));
        failures.AddRange(await CorridorCheck.Run(this, GD.Load<PackedScene>(TestPlayScene)));
        failures.AddRange(await MarksCheck.Run(this, scene));
        failures.AddRange(await ReturnCheck.Run(this, scene));
        failures.AddRange(await DayCheck.Run(this, scene));
        failures.AddRange(await PlacesCheck.Run(this, scene));
        failures.AddRange(await BuildCheck.Run(this, scene));
        failures.AddRange(await GroupChestCheck.Run(this, scene));
        failures.AddRange(await TrainingDummyCheck.Run(this, scene));
        failures.AddRange(await GatheringCheck.Run(this, scene));
        failures.AddRange(await EnemyCheck.Run(this, scene));
        failures.AddRange(await AwarenessCheck.Run(this, scene));
        failures.AddRange(await DeathCheck.Run(this, scene));
        failures.AddRange(await KnockoutCheck.Run(this, scene));
        failures.AddRange(await FallCheck.Run(this, scene));
        failures.AddRange(await ShieldCheck.Run(this, scene));
        failures.AddRange(await HeldAttackCheck.Run(this, scene));
        failures.AddRange(await StrikeTurnCheck.Run(this, scene));
        failures.AddRange(await StaminaCheck.Run(this, scene));
        failures.AddRange(await AbilityKeysCheck.Run(this, scene));
        failures.AddRange(await StatusCheck.Run(this, scene));
        failures.AddRange(await WhirlwindCheck.Run(this, scene));
        failures.AddRange(await LeapCheck.Run(this, scene));
        failures.AddRange(await AbilityLooksCheck.Run(this, scene));
        failures.AddRange(await NockCheck.Run(this, scene));
        failures.AddRange(await LoftCheck.Run(this, scene));
        failures.AddRange(await RunCheck.RunAll(this, scene));
        failures.AddRange(await CrouchCheck.RunAll(this, scene));
        failures.AddRange(await JambCheck.RunAll(this, scene));
        failures.AddRange(await SlideCheck.RunAll(this, scene));
        failures.AddRange(await JumpCheck.RunAll(this, scene));
        failures.AddRange(await DashCheck.RunAll(this, scene));
        failures.AddRange(await WedgeCheck.RunAll(this, scene, WedgeCheck.Short));
        failures.AddRange(await GameMenuCheck.Run(this, scene));
        failures.AddRange(await CombatCheck.NoDummyWithoutDebugCommands(this, GD.Load<PackedScene>(TestPlayScene)));
        failures.AddRange(await LevelPlaceCheck.Run(this, scene, DataDirectory));
        failures.AddRange(await DrawLoadCheck.Run(this, scene));
        failures.AddRange(await StyleSamplesCheck.Run(this, GD.Load<PackedScene>(TestPlayScene)));
        failures.AddRange(await LevelTrialCheck.Run(this, GD.Load<PackedScene>(TestPlayScene), scene));
        failures.AddRange(await DebugConsoleCheck.Run(this, scene, GD.Load<PackedScene>(TestPlayScene)));
        failures.AddRange(await DungeonMapCheck.Run(this, scene));
        failures.AddRange(await InteractionCheck.Run(this, GD.Load<PackedScene>(TestPlayScene)));
        failures.AddRange(await BossPreviewCheck.Run(this, GD.Load<PackedScene>(TestPlayScene)));

        failures.AddRange(await ForgeThemeCheck.Run(this, scene, null));
        failures.AddRange(StepFilesCheck.Run());
        failures.AddRange(ReopenedScenesAreKept());

        foreach (var failure in failures)
        {
            GD.PrintErr($"[test-game] FALLITO: {failure}");
        }

        GD.Print(failures.Count == 0
            ? "[test-game] RIUSCITO: la scena principale si carica, i dati sbagliati la fermano, i parametri arrivano al gioco, le scene d'aspetto ci sono, il corpo base sta al posto della capsula, i moduli si montano e si tingono, i testi si traducono, il personaggio si muove e si anima, il menu, le opzioni, la grafica, la creazione del personaggio, il suo aspetto, l'inventario e la sua schermata, la schermata della fucina col suo deposito, il combattimento e le pozioni, lo scudo, la camera, la mira, il puntatore, i segni di ciò che è fuori schermo e il menu in partita funzionano, il livello sale e si salva, la scala si sale e dal soppalco si cade, si corre, i luoghi si costruiscono dai .livello, Ospita e Unisciti funzionano sul loopback, l'ospite sincronizza pedine, entità e raccolte"
            : $"[test-game] {failures.Count} controlli falliti");
        GameExit.Quit(GetTree(), failures.Count == 0 ? 0 : 1);
    }

    private const string SoloArgument = "--solo=";

    // Le prove che si lanciano da sole, per nome.
    private async Task<List<string>> Solo(string name, PackedScene scene) => name switch
    {
        "lavoro-a-mano" => await HandworkCheck.Run(this, scene),
        "laboratorio-a-mano" => await HandworkCheck.RunLaboratory(this, scene),
        "inventario" => await InventoryScreenCheck.Run(this, scene),
        "tiro" => await ShotCheck.Run(this, scene),
        "colpo-voltato" => await StrikeTurnCheck.Run(this, scene),
        "punti-di-classe" => await ClassRunCheck.Run(this, scene),
        AbilityLooksCheck.SoloName => await AbilityLooksCheck.Run(this, scene),
        "balzo" => await LeapCheck.Run(this, scene),
        QuestBoardCheck.SoloName => await QuestBoardCheck.Run(this, scene),
        ClassTreeScreenCheck.SoloName => await ClassTreeScreenCheck.Run(this, scene),
        ClassOutfitCheck.HeldSoloName => await ClassOutfitCheck.RunHeld(this, scene),
        RestRoomCheck.SoloName => await RestRoomCheck.Run(this, scene),
        "combattimento" => await CombatCheck.Run(this, scene), // SNZ-383: la pozione bevuta in un tempo
        "grande-cassa" => await GroupChestCheck.Run(this, scene),
        "manichino" => await TrainingDummyCheck.Run(this, scene),
        "creazione" => await CharacterCreationCheck.Run(this, scene), // SNZ-408: le prove rimaste rosse su pre-dev-lavoro
        "fucina" => await CraftingScreenCheck.Run(this, scene),
        "camera" => await CameraCheck.Run(this, scene),
        "segni" => await MarksCheck.Run(this, scene),
        "campioni" => await StyleSamplesCheck.Run(this, GD.Load<PackedScene>(TestPlayScene)),
        ClassOutfitCheck.SoloName => await ClassOutfitCheck.Run(this, scene), // SNZ-352: le classi addosso, e senza armi fuori dal dungeon
        "colpi" => await StrikeCheck.Run(this, scene), // SNZ-352: la spada dove la classe vale
        RunClassCheck.SoloName => await RunClassCheck.Run(this, scene), // SNZ-350: la classe della run all'altare
        _ => [$"--solo: nessuna prova si chiama «{name}» (ci sono: lavoro-a-mano, laboratorio-a-mano, inventario, tiro, colpo-voltato, punti-di-classe, {AbilityLooksCheck.SoloName}, balzo, {QuestBoardCheck.SoloName}, {ClassTreeScreenCheck.SoloName}, {ClassOutfitCheck.HeldSoloName}, {RestRoomCheck.SoloName}, combattimento, grande-cassa, manichino, creazione, fucina, camera, segni, campioni, {ClassOutfitCheck.SoloName}, colpi, {RunClassCheck.SoloName})"],
    };

    /// <summary>
    /// Le scene che il gioco riapre (SNZ-92) non sono mai abbandonate al GC: ricaricarne una abbandonata fra la raccolta e
    /// il finalizzatore fa perdere al motore la sua maniglia. Le prove di prima le hanno aperte tutte.
    /// </summary>
    private static List<string> ReopenedScenesAreKept()
    {
        string[] paths =
        [
            "res://scenes/ui/main_menu.tscn", "res://scenes/ui/game_menu.tscn", "res://scenes/ui/options_screen.tscn",
            "res://scenes/ui/inventory_screen.tscn", "res://scenes/ui/character_creation.tscn", TestPlayScene,
            "res://scenes/world/test_dummy.tscn", "res://scenes/gameplay/enemy.tscn", "res://scenes/gameplay/ground_item.tscn", "res://scenes/gameplay/player_avatar.tscn",
            "res://scenes/gameplay/corpse.tscn",
        ];
        var known = paths.Select(Watched).ToList();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        return [.. known.Where(scene => !scene.Wrapper.IsAlive).Select(scene => $"chiusura: {scene.Path} si riapre, ma il C# l'abbandona (Boot/GameScenes)")];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (string Path, WeakReference Wrapper) Watched(string path) => (path, new WeakReference(GD.Load<PackedScene>(path)));

    private async Task<List<string>> MainSceneLoads(PackedScene scene, string mainScenePath)
    {
        var failures = new List<string>();
        var instance = scene.Instantiate();
        AddChild(instance);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        if (instance is not Main main)
        {
            failures.Add($"la radice di {mainScenePath} non e' il nodo Main");
        }
        else if (main.Simulation is null)
        {
            failures.Add("coi dati del gioco la simulazione non si compone");
        }

        else if (main.Menu is null || !main.Menu.Home.Visible)
        {
            failures.Add($"{mainScenePath} non si apre col menu principale (T-007)");
        }

        RemoveChild(instance);
        instance.Free();
        return failures;
    }

    private async Task<List<string>> BrokenDataStopsTheGame(PackedScene scene)
    {
        var failures = new List<string>();
        var main = scene.Instantiate<Main>();
        main.ContentSource = MemoryContentSource.WithEmptyFiles(DataDirectory, new Dictionary<string, string>
        {
            ["oggetti.json"] = """{ "entries": [ { "id": "sword", "sharpness": 3 } ] }""",
        });
        AddChild(main);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        if (main.Simulation is not null)
        {
            failures.Add("con un file di dati sbagliato il gioco compone la simulazione");
        }

        var screen = main.GetChildren().OfType<ContentErrorsScreen>().FirstOrDefault();
        if (screen is null)
        {
            failures.Add("con un file di dati sbagliato non compare la schermata degli errori");
        }
        else if (!(screen.ListText.Contains("oggetti.json", StringComparison.Ordinal)
            && screen.ListText.Contains("sword", StringComparison.Ordinal)
            && screen.ListText.Contains("sharpness", StringComparison.Ordinal)))
        {
            failures.Add($"la schermata degli errori non nomina file, ID e campo: «{screen.ListText}»");
        }

        RemoveChild(main);
        main.Free();
        return failures;
    }

    // SNZ-30: un mercante dei dati senza il suo modello ferma l'avvio, e la schermata degli errori nomina
    // mercanti.json, il mercante e il modello che manca.
    private async Task<List<string>> MerchantWithoutModelStopsTheGame(PackedScene scene)
    {
        const string merchantId = "peddler";
        var failures = new List<string>();
        var model = Sanzen.Gameplay.Interactions.MerchantInteraction.ModelScene(merchantId);
        if (ResourceLoader.Exists(model))
        {
            failures.Add($"mercante senza modello: {model} esiste, la prova non prova niente");
            return failures;
        }

        var merchants = JsonNode.Parse(FileAccess.GetFileAsString($"{DataDirectory}/mercanti.json"))!.AsObject();
        merchants["entries"]!.AsArray().Add(new JsonObject { ["id"] = merchantId });
        var main = scene.Instantiate<Main>();
        main.ContentSource = MemoryContentSource.FromDirectory(DataDirectory, new Dictionary<string, string>
        {
            ["mercanti.json"] = merchants.ToJsonString(),
        });
        AddChild(main);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        if (main.Simulation is not null || main.Levels is not null)
        {
            failures.Add("con un mercante senza modello il gioco parte (simulazione o livelli composti)");
        }

        var screen = main.GetChildren().OfType<ContentErrorsScreen>().FirstOrDefault();
        if (screen is null)
        {
            failures.Add("con un mercante senza modello non compare la schermata degli errori");
        }
        else if (!(screen.ListText.Contains("mercanti.json", StringComparison.Ordinal)
            && screen.ListText.Contains(merchantId, StringComparison.Ordinal)
            && screen.ListText.Contains(model, StringComparison.Ordinal)))
        {
            failures.Add($"la schermata degli errori non nomina mercanti.json, {merchantId} e {model}: «{screen.ListText}»");
        }

        RemoveChild(main);
        main.Free();
        return failures;
    }

    // T-002: un valore cambiato in parametri.json arriva al gioco al riavvio, senza ricompilare.
    private async Task<List<string>> ChangedParameterReachesTheGame(PackedScene scene)
    {
        const int changedHealth = 137;
        var failures = new List<string>();
        var parameters = ReadParameters();
        parameters["player"]!["maxHealth"] = changedHealth;
        var main = await StartMain(scene, parameters.ToJsonString());

        if (main.Simulation is null)
        {
            failures.Add("con un parametro cambiato (e valido) la simulazione non si compone");
        }
        else if (main.Simulation.Content.Parameters.Player.MaxHealth != changedHealth)
        {
            failures.Add($"player.maxHealth cambiato a {changedHealth} nel file, ma il gioco ha {main.Simulation.Content.Parameters.Player.MaxHealth}");
        }

        RemoveChild(main);
        main.Free();
        return failures;
    }

    // T-002: un parametro mancante ferma l'avvio con un messaggio che lo nomina.
    private async Task<List<string>> MissingParameterIsNamedAtStartup(PackedScene scene)
    {
        var failures = new List<string>();
        var parameters = ReadParameters();
        parameters["player"]!.AsObject().Remove("maxHealth");
        var main = await StartMain(scene, parameters.ToJsonString());

        if (main.Simulation is not null)
        {
            failures.Add("senza player.maxHealth il gioco compone la simulazione");
        }

        var screen = main.GetChildren().OfType<ContentErrorsScreen>().FirstOrDefault();
        if (screen is null)
        {
            failures.Add("senza player.maxHealth non compare la schermata degli errori");
        }
        else if (!(screen.ListText.Contains(ContentLoader.ParametersFile, StringComparison.Ordinal)
            && screen.ListText.Contains("player.maxHealth", StringComparison.Ordinal)))
        {
            failures.Add($"la schermata degli errori non nomina parametri.json e player.maxHealth: «{screen.ListText}»");
        }

        RemoveChild(main);
        main.Free();
        return failures;
    }

    private async Task<Main> StartMain(PackedScene scene, string parameters)
    {
        var main = scene.Instantiate<Main>();
        main.ContentSource = MemoryContentSource.WithEmptyFiles(DataDirectory, new Dictionary<string, string>
        {
            [ContentLoader.ParametersFile] = parameters,
        });
        AddChild(main);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        return main;
    }

    private static JsonObject ReadParameters() =>
        JsonNode.Parse(FileAccess.GetFileAsString($"{DataDirectory}/{ContentLoader.ParametersFile}"))!.AsObject();

    // T-003: la schermata degli errori dei dati mostra testi tradotti, non chiavi; cambiando lingua
    // cambiano subito, e la scelta si salva (solo se lo user:// e' quello isolato dallo script).
    private async Task<List<string>> TextsAreTranslated(PackedScene scene)
    {
        var failures = new List<string>();
        var main = scene.Instantiate<Main>();
        main.ContentSource = MemoryContentSource.WithEmptyFiles(DataDirectory, new Dictionary<string, string>
        {
            ["oggetti.json"] = """{ "entries": [ { "id": "sword", "sharpness": 3 } ] }""",
        });
        AddChild(main);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        var screen = main.GetChildren().OfType<ContentErrorsScreen>().FirstOrDefault();
        if (screen is null)
        {
            failures.Add("testi: la schermata degli errori non compare");
        }
        else
        {
            foreach (var (language, title, reason) in new[]
            {
                ("it", "Errori nei dati di gioco", "Campo sconosciuto"),
                ("en", "Errors in the game data", "Unknown field"),
            })
            {
                Localization.SetLanguage(language, persist: false);
                var shownTitle = screen.GetNode<Label>("Margin/Frame/Rows/Title").Text;
                if (!shownTitle.Contains(title, StringComparison.Ordinal) || !screen.ListText.Contains(reason, StringComparison.Ordinal))
                {
                    failures.Add($"testi: in {language} la schermata mostra «{shownTitle}» / «{screen.ListText}»");
                }

                if (shownTitle.Contains("boot.content_errors", StringComparison.Ordinal) || screen.ListText.Contains("error.content.", StringComparison.Ordinal))
                {
                    failures.Add($"testi: in {language} la schermata mostra chiavi grezze");
                }
            }
        }

        RemoveChild(main);
        main.Free();

        if (Tr("chiave.che.non.esiste") != "chiave.che.non.esiste")
        {
            failures.Add("testi: un testo senza traduzione non mostra la sua chiave");
        }

        // Le impostazioni locali le scrive solo SettingsStore, nella cartella di SaveLocation: nelle
        // prove quella data con --saves-dir, mai la cartella utente della persona.
        if (SaveLocation.FromCommandLine() is not null)
        {
            var store = new SettingsStore(SaveLocation.OpenStorage());
            var before = store.LoadOrCreate(Guid.NewGuid);
            Localization.SetLanguage("en");
            Localization.SetLanguage("it");
            var after = store.LoadOrCreate(Guid.NewGuid);
            if (!before.IsSuccess || !after.IsSuccess || after.Value.Language != "it")
            {
                failures.Add("testi: la lingua scelta non si salva nelle impostazioni locali");
            }
            else if (after.Value.MemberId != before.Value.MemberId)
            {
                failures.Add("testi: salvando la lingua cambia il memberId delle impostazioni locali");
            }
        }
        else
        {
            GD.Print("[test-game] testi: nessuna cartella di prova (--saves-dir), salto la prova del salvataggio della lingua");
        }

        return failures;
    }
}
