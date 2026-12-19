using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Core.Models;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Targeting;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi del combattimento deciso dall'ospite (SNZ-92): l'ospite e due client, ognuno una copia del
/// gioco con la scena principale vera, e i client dietro una rete lenta (<see cref="DelayedLoopback"/>). Il nemico di
/// prova è uno solo, con la stessa vita per tutti; il client vede subito il gesto e la ricarica, e la vita cambia quando
/// lo dice l'ospite; da fermo, girato di lato e camminando colpisce ciò che colpirebbe da solo; la sua mischia arriva
/// più lontano solo della tolleranza; l'ultimo colpo dato in due uccide una volta; nessuno ferisce un compagno; la
/// pozione non si raddoppia né si perde, nemmeno cadendo con la risposta in viaggio; chi rientra in un dungeon è
/// protetto. Un terzo client entra tardi, trova le vite com'erano, e manda richieste e rapporti che non devono passare.
/// In una partita a parte, un ospite e Dario provano i nemici in rete (SNZ-21, <c>CombatProbe.Enemies.cs</c>); in un'altra, un ospite, Elio e
/// Fulvia provano la morte, il corpo e la rinascita (SNZ-42, <c>CombatProbe.Deaths.cs</c>).
/// I processi si aspettano coi file dei passi nella cartella comune. Tutto sul loopback, con le porte date da
/// strumenti/test-combattimento, l'unico che la lancia.
/// </summary>
public partial class CombatProbe : Node
{
    private const string Tag = "[test-combattimento]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string CampaignName = "Prova combattimento";
    private const string HostName = "Ospite";
    private const string Aldo = "Aldo";
    private const string Bruna = "Bruna";
    private const string Carla = "Carla";
    private const double StepTimeoutSec = 60;
    private const int LastHitRounds = 5;

    // Entro quanto l'ospite ha deciso un colpo su chi è collegato (SNZ-113).
    private const double BlowSeconds = (NetTiming.MaxBlowDelayMsec / 1000.0) + 0.1;

    // Quando Aldo scatta, in millisecondi da quando vede arrivare il colpo, e se lo schiva.
    // Lo scatto schiva se arriva all'ospite fino a dashDodgeSeconds (150 ms) prima che il colpo si decida. Ogni ritardo della macchina carica sposta lo
    // scatto verso il colpo, mai prima: i due scatti che schivano stanno a 100 ms, verso il lato dove lo scatto arriva presto (SNZ-402).
    private static readonly (int Offset, bool IsDodged)[] DashOffsets = [(-100, true), (-260, false), (-100, true), (70, false)];

    private const int EdgeStrikes = 10;
    private const int EdgeStrikeFrames = 41;
    private const float Degree = Mathf.Pi / 180f;
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly AbilityId Strike = new("basic_strike");
    private static readonly Vector3 DummyAt = new(-3f, 0f, 0f);

    // SNZ-101: fuori dalla stanza di prova, col muro sud (30 cm) in mezzo; e accanto allo stipite della sua porta, dove
    // del nemico si vede una spalla e non il centro.
    private static readonly Vector3 OutsideTheWall = new(7f, 0f, -4.95f);
    private static readonly Vector3 BehindTheWall = new(7f, 0f, -6.2f);
    private static readonly Vector3 AtTheDoor = new(8.4f, 0f, -4.95f);
    private static readonly Vector3 BehindTheJamb = new(7.8f, 0f, -6.2f);

    private ProbeOptions _options = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;
    private bool _dungeon;
    private bool _immortal;

    // Le prove di mira, portata e scatto colpiscono appena la ricarica finisce, più di quanto la stamina dei dati consenta (SNZ-246): qui la stamina
    // dei personaggi torna piena a ogni fotogramma, tranne mentre si prova lo scudo, che la spende, e mentre Aldo la finisce con la rete lenta
    // (StaminaUnderTheNet, StaminaOfAldo). Gli stessi attacchi da soli li provano StaminaTests e StaminaCheck.
    private bool _tireless = true;
    private int _hits;
    private Main _main = null!;
    private DelayedLoopback? _slow;

    private TestPlay? Play => _main.World.GetChildCount() > 0 ? _main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    private CombatState Fighters => _main.Simulation!.State.Combat;

    private Combatant Own => Play!.PlayerCombat.Combatant!;

    private Combatant? Enemy => Play?.Dummy?.Combatant;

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
            if (_role is "ospite" or "ospite-nemici" or "ospite-morte")
            {
                CreateCampaign();
            }

            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
            _main.ContentSource = ContentWithTestAbilities(leaps: _role is "ospite-nemici" or "dario" or "enea"); // SNZ-297: le stesse per ogni processo della partita
            _main.StartsInTestScene = true;
            _main.Places = _main.Places with { IsDungeon = _ => _dungeon };
            AddChild(_main);
            await NextFrame();
            _main.Session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            _main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
            _main.GameEvents.CombatantDamaged += damaged => _hits += damaged.SourceId == Play?.Play?.CharacterId && damaged.Amount > 0 ? 1 : 0;
            await (_role switch
            {
                "ospite" => RunHost(),
                "aldo" => RunAldo(),
                "bruna" => RunBruna(),
                "bruna-2" => RunBrunaAgain(),
                "carla" => RunCarla(),
                "ospite-nemici" => RunEnemyHost(),
                "dario" => RunDario(),
                "enea" => RunEnea(),
                "ospite-morte" => RunDeathHost(),
                "elio" => RunElio(),
                "fulvia" => RunFulvia(),
                _ => throw new ArgumentException("--name sconosciuto"),
            });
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

        if (_immortal && !_finished && Enemy is { } enemy)
        {
            enemy.Health.Restore(1000);
        }

        if (_tireless && !_finished && _main.Simulation is { } simulation)
        {
            foreach (var fighter in simulation.State.Combat.All)
            {
                fighter.Stamina?.Refill();
            }
        }
    }

    public override void _ExitTree() => _slow?.Dispose();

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
        await WalkTo(new Vector3(-6f, 0f, 3f));
        Step("aperta");
        await WaitUntil(() => IdOf(Aldo) is { } a && IdOf(Bruna) is { } b && Fighters.TryGet(a, out _) && Fighters.TryGet(b, out _), StepTimeoutSec);
        var (aldo, bruna) = (Fighter(Aldo), Fighter(Bruna));
        var aldoGestures = Gestures(Aldo);
        Step("pronti", $"{Enemy!.Id:D}");
        await WaitStep("bruna-guarda");
        var aldoActs = FacesOf(Face(Aldo));
        Step("primo");

        // 1. Un colpo di Aldo: lo stesso nemico, la stessa vita per tutti.
        await WaitStep("aldo-primo");
        await Delay(0.3);
        Check(Enemy!.Health.Current == Enemy.Health.Max - Damage.Amount(aldo, Enemy, 1), $"un colpo di Aldo: il nemico ha {Enemy.Health.Current}/{Enemy.Health.Max}");
        Check(aldoGestures.Count == 1 && IsBareHit(aldoGestures[0], CharacterMotion.JabRight), $"la pedina di Aldo dà un pugno sull'ospite ({string.Join(", ", aldoGestures)})");
        Check(aldoActs.SequenceEqual(["neutral", "angry"]), $"colpendo, la pedina di Aldo fa {string.Join(", ", aldoActs)} sull'ospite (SNZ-152)");
        Step("vite-1", Lives());
        await WaitStep("aldo-vite-1");
        await WaitStep("bruna-vite-1");

        // SNZ-147: la faccia chiesta da Aldo la vedono tutti, quella dell'ospite pure; un nemico senza faccia non dà errori.
        Check(Match.Faces!.ShowEntity(Match.Entities.First(entity => entity.Value is TestDummy).Key, new FaceRequest("happy", 1, FaceLook.Ahead, 1))
              && !Match.Faces.ShowPlayer(MatchSync.HostPeer, new FaceRequest("nowhere", 1, FaceLook.Ahead, 0)), "l'ospite mostra la faccia di un'entità, e non un'espressione che non c'è");
        Match.Faces.Request(new("angry"), look: FaceLook.Left);
        Step("facce");
        await WaitStep("aldo-faccia");
        Check(Face(Aldo).Expression == "happy", $"la faccia di Aldo sull'ospite è {Face(Aldo).Expression}");
        await WaitStep("bruna-facce");
        var aldoFaces = FacesOf(Face(Aldo));

        // 2. Aldo prova la mira: il nemico si cura a ogni fotogramma, e si contano i colpi. Per i muri lo si sposta.
        _immortal = true;
        Step("mira");
        await StaminaOfAldo(aldo);
        await AbilitiesOfAldo(aldo);
        foreach (var (asked, moved, place) in new[] { ("aldo-muro", "dietro-il-muro", BehindTheWall), ("aldo-stipite", "dietro-lo-stipite", BehindTheJamb), ("aldo-muri-fatti", "al-suo-posto", DummyAt) })
        {
            await WaitStep(asked);
            Play!.Dummy!.GlobalPosition = place;
            await Delay(0.3);
            Step(moved);
        }

        await WaitStep("aldo-mira");

        // 3. Chi ospita non ha la tolleranza: la mischia è quella di chi gioca da solo.
        await Stand(2.6f);
        _hits = 0;
        await StrikeWhenReady(DummyAt);
        Check(_hits == 0, $"da 2,6 m l'ospite non arriva ({_hits} colpi)");
        await Stand(2.2f);
        await StrikeWhenReady(DummyAt);
        Check(_hits == 1, $"da 2,2 m l'ospite arriva ({_hits} colpi)");
        _immortal = false;

        // 4. L'ultimo colpo in due, più volte.
        var kills = new List<Guid?>();
        _main.GameEvents.EnemyKilled += kill => kills.Add(kill.EnemyId);
        await Stand(5f);
        await WaitStep("bruna-vicina");
        await WaitStep("aldo-vicino");
        var together = 0;
        for (var round = 1; round <= LastHitRounds; round++)
        {
            var enemy = Enemy!;
            var before = new[] { HostName, Aldo, Bruna }.Select(Progress).ToList();
            enemy.Health.Lose(enemy.Health.Current - 1);
            kills.Clear();
            var damaged = 0;
            void Count(CombatantDamaged hit) => damaged += hit.TargetId == enemy.Id ? 1 : 0;
            _main.GameEvents.CombatantDamaged += Count;
            await Delay(0.4);
            Step($"via-{round}", (UnixMsec() + 500).ToString(CultureInfo.InvariantCulture));
            await WaitUntil(() => enemy.Health.IsDead, 5);
            var both = await WaitUntil(() => !aldo.Abilities.IsReady(Strike) && !bruna.Abilities.IsReady(Strike), 0.3);
            together += both ? 1 : 0;
            await WaitUntil(() => Enemy is null, 5);
            _main.GameEvents.CombatantDamaged -= Count;
            // SNZ-348: il nemico ucciso non cambia la crescita di nessuno.
            var same = new[] { HostName, Aldo, Bruna }.Select(Progress).SequenceEqual(before);
            Check(kills.Count == 1 && kills[0] == enemy.Id && damaged == 1 && same,
                $"ultimo colpo in due, giro {round}: {(both ? "insieme" : "non insieme")}, morti {kills.Count}, colpi arrivati {damaged}, crescita {(same ? "invariata" : "cambiata")}");
            await WaitStep($"aldo-morto-{round}");
            await WaitStep($"bruna-morto-{round}");
            Match.SpawnEntity(TestDummy.Kind, DummyAt, 0f, false, Guid.NewGuid().ToString("D"));
            Step($"nuovo-{round}", $"{Enemy!.Id:D}");
        }

        Check(together == LastHitRounds, $"i due colpi erano tutti e due accettati e in ricarica in {together} giri su {LastHitRounds}");
        Step("livelli", Progress(Aldo).JobExperience.ToString(CultureInfo.InvariantCulture));

        // 5. Nessun colpo toglie vita a un compagno (D-37).
        await WaitStep("addosso");
        var lives = Lives();
        var inReach = TargetFinder.Find(Match.Avatars[PeerOf(Aldo)], Towards(Where(Aldo), Where(Bruna)), _main.Simulation!.Content.Abilities.Get(Strike).Targeting);
        Check(inReach.Contains(bruna), "Bruna sta nell'arco del colpo di Aldo");
        Step("colpisci-bruna");
        await WaitStep("bruna-colpita");
        await WalkTo(Where(Bruna) + new Vector3(0f, 0f, 1.2f));
        var struck = await StrikeWhenReady(Where(Bruna));
        Check(struck.Contains(bruna.Id), "anche il colpo dell'ospite prende Bruna");
        await Delay(0.3);
        Check(Lives() == lives, "i colpi fra compagni non hanno tolto vita a nessuno");

        // 6. Il nemico colpisce tutti: la vita cambia per tutti, e la pozione.
        await WaitStep("bruna-pozioni");
        var brunaFaces = FacesOf(Face(Bruna));

        // SNZ-383: chi guarda vede Bruna bere, la fialetta alla bocca, finché l'ospite dice che beve.
        var drinkSeen = WaitUntil(() => Match.Combat!.PawnOf(bruna.Id)?.Animator is { IsDrinking: true, Motion.ForgeGesture: CharacterMotion.PotionDrink }, 15);
        Check(Play!.DummyHitsPlayer() && Play.DummyHitsPlayer(), "il nemico di prova colpisce tutti, due volte");
        await CheckMarks(HostName, Aldo, Bruna);
        await Delay(BlowSeconds);
        Step("vite-2", Lives());
        await WaitStep("bruna-vite-2");
        await WaitStep("aldo-vite-2");
        await WaitUntil(() => aldoFaces.Contains("hurt") && Face(Aldo).Motion!.Shown.Id.Value == "happy", 3);
        await NextFrame();
        Check(aldoFaces.SequenceEqual(["happy", "hurt", "happy"]), $"colpito, la pedina di Aldo fa {string.Join(", ", aldoFaces)} sull'ospite");
        await WaitStep("bruna-bevuto");
        Check(await drinkSeen, "sull'ospite la pedina di Bruna beve, con la clip della pozione");
        await Delay(0.3);
        Check(bruna.Health.Current == bruna.Health.Max && Potions(_main.Campaign, Bruna) == 2 && Potions(Load(campaignId), Bruna) == 2,
            $"Bruna ha bevuto una volta sola (premuto due volte): vita {bruna.Health.Current}/{bruna.Health.Max}, pozioni {Potions(_main.Campaign, Bruna)}, su disco {Potions(Load(campaignId), Bruna)}");

        // SNZ-152: la sua faccia la ricavano tutti dalla vita che sale e dall'oggetto preso, senza messaggi sulle facce.
        await WaitUntil(() => brunaFaces.LastOrDefault() == "neutral", 5);
        Check(brunaFaces.Except(["neutral", "angry"]).SequenceEqual(["hurt", "disgusted", "happy"]) && brunaFaces.Count(face => face == "disgusted") == 1,
            $"colpita e poi bevendo, la pedina di Bruna fa {string.Join(", ", brunaFaces)} sull'ospite");
        brunaFaces.Clear();
        Step("a-terra", Match.SpawnEntity(GroundItem.Kind, Where(Bruna), 0f, true, CharacterWire.PileToText(new ItemPile(Guid.NewGuid(), new ItemId("iron_ore"), 1))).ToString(CultureInfo.InvariantCulture));
        await WaitStep("bruna-raccolto");
        await WaitUntil(() => brunaFaces.Contains("happy"), 3);
        Check(brunaFaces.SequenceEqual(["neutral", "happy"]), $"raccogliendo, la pedina di Bruna fa {string.Join(", ", brunaFaces)} sull'ospite");

        // 6b. La schivata di chi è lontano (SNZ-113).
        var aldoDashes = false;
        void SeeDash() => aldoDashes |= IsInstanceValid(this) && Face(Aldo).Motion!.Acting == FaceActionDef.Dash;
        GetTree().ProcessFrame += SeeDash;
        await BlowsOnTheDasher(aldo);
        GetTree().ProcessFrame -= SeeDash;
        Check(aldoDashes && Face(Aldo).Expression == "happy", "la pedina di Aldo scatta anche con la faccia, sotto a quella che ha chiesto");

        // 6c. Lo scudo di chi è lontano (SNZ-190).
        await BlowsOnTheShield(aldo);

        // 7. Carla entra tardi, trova le vite com'erano, e manda ciò che non deve passare.
        Enemy!.Health.Lose(7);
        Step("vite-3", Lives());
        await WaitStep("carla-dentro");
        var carla = Fighter(Carla);
        lives = Lives();
        var (level, most) = (Progress(Carla), carla.Health.Max);
        await WaitStep("carla-richieste");
        Check(Lives() == lives && Progress(Carla) == level && carla.Health.Max == most,
            $"le richieste e il rapporto di Carla non hanno cambiato niente: esperienza del job {Progress(Carla).JobExperience}, vita massima {carla.Health.Max}");
        var kept = Load(campaignId)?.Characters.FirstOrDefault(character => character.Name == Carla);
        Check(kept is { JobExperience: 0 } && kept.Inventory.Count == 1,
            $"nel salvataggio Carla ha esperienza del job {kept?.JobExperience} e {kept?.Inventory.Count} pila: il rapporto vale per l'inventario, non per la crescita");
        await WalkTo(Where(Carla) + new Vector3(-1.2f, 0f, 0f));
        var fallen = Match.SpawnEntity(GroundItem.Kind, Where(Carla), 0f, true, CharacterWire.PileToText(new ItemPile(Guid.NewGuid(), Potion, 2)));
        var (where, turned, own) = (Where(Carla), Pawn(Carla).Rotation.Y, Potions(_main.Campaign, HostName));
        carla.Health.Show(carla.Health.Max / 5);
        Check(await WaitUntil(() => Face(Carla).Motion!.Shown.Id.Value == "tired", 3), $"con poca vita la pedina di Carla fa {Face(Carla).Motion!.Shown.Id}");
        Step("carla-stanca");
        await WaitStep("carla-vista-stanca");
        Damage.Deal(Enemy, carla, 1000, _main.Simulation.Events.Publish);
        // Coi compagni in partita il colpo la mette KO, e i nemici la lasciano stare (SNZ-210): muore quando il tempo del KO finisce (SNZ-203).
        var knockout = _main.Simulation.Content.Parameters.Knockout;
        Check(await WaitUntil(() => carla.Health.IsDown, BlowSeconds + 3), "il colpo mortale mette Carla KO, coi compagni in partita");
        _main.Simulation.State.Knockouts.Step(knockout.Seconds + 1, Fighters, knockout, _main.Simulation.Events.Publish);
        await Delay(BlowSeconds);
        Step("carla-morta", fallen.ToString(CultureInfo.InvariantCulture));
        await WaitStep("carla-da-morta");
        Check(Where(Carla) == where && Math.Abs(Mathf.AngleDifference(Pawn(Carla).Rotation.Y, turned)) < 0.001f && Pawn(Carla).Position.DistanceTo(where) < 0.01f,
            $"da morta Carla non si sposta e non si gira: in {Where(Carla)}, era in {where}");
        Check(Match.Entities.ContainsKey(fallen) && Match.Entities.Values.OfType<GroundItem>().Count() == 1 && Potions(_main.Campaign, HostName) == own,
            "da morta Carla non raccoglie, non lascia a terra e non dà");
        Match.RemoveEntity(fallen);
        await WaitStep("aldo-vista-carla");
        Check(Lies(Carla) && !Lies(Aldo), "la pedina di Carla è a terra sull'ospite, quella di Aldo no");
        CheckStowed(Carla);
        Check(carla.Health.IsDead && Enemy.Health.Current == Enemy.Health.Max - 7 && Potions(_main.Campaign, Carla) == 0
            && Sanzen.Core.Save.Corpses.Of(_main.Campaign!).Any(corpse => corpse.CharacterId == carla.Id && corpse.Items.Any(stack => stack.ItemId == Potion)),
            "da morta Carla non colpisce e non beve, e la sua pozione è passata al corpo (SNZ-42)");

        // Rinasce dopo il tempo del parametro (SNZ-42).
        Check(await WaitUntil(() => !carla.Health.IsDead, _main.Simulation.Content.Parameters.Death.RespawnSeconds + 5), "dopo il tempo del parametro Carla rinasce");
        Step("carla-viva");
        await WaitStep("aldo-carla-viva");
        Check(!Lies(Carla), "tornata la vita, la pedina di Carla si rialza sull'ospite");
        Step("carla-vista");
        await WaitUntil(() => IdOf(Carla) is { } id && !Fighters.TryGet(id, out _), StepTimeoutSec);
        var earned = Progress(Carla);
        _main.Simulation.Events.Publish(new EnemyKilled(Main.BaseCampStart.LocationId, new(carla.Position.X, carla.Position.Y, carla.Position.Z)));
        Check(Progress(Carla) == earned, "uscita, Carla non prende l'esperienza di chi muore dove stava");

        // 8. Bruna beve e cade con la risposta in viaggio: la pozione è tolta e la vita è resa, una volta.
        Damage.Deal(Enemy, bruna, 20, _main.Simulation.Events.Publish);
        await Delay(BlowSeconds);
        Step("bruna-ferita");
        await WaitUntil(() => session.JoinedPlayers.Count == 1, StepTimeoutSec);
        await Delay(0.3);
        // La cura arriva in qualche secondo (SNZ-383) e chi esce lascia il combattimento: quanto ne è arrivata dipende da quando l'ospite si accorge
        // dell'uscita (SNZ-402). Si guarda la cura in arrivo, non il tempo: passato il tempo della cura la vita è piena, e la pozione è solo quella.
        var pending = bruna.Mending.Pending;
        var timing = _main.Simulation.Content.Parameters.Combat;
        bruna.Mending.Tick(timing.DrinkSeconds + timing.PotionHealSeconds + 1, bruna);
        Check(Potions(Load(campaignId), Bruna) == 1 && bruna.Health.Current == bruna.Health.Max && !bruna.Mending.IsMending,
            $"Bruna cade con la risposta in viaggio: su disco pozioni {Potions(Load(campaignId), Bruna)}, vita {bruna.Health.Current}/{bruna.Health.Max} (in arrivo {pending})");

        // 9. Rientra in un dungeon (D-42): protetta per qualche secondo, poi no. Intanto Aldo è morto.
        await WaitStep("aldo-menu");
        Damage.Deal(Enemy, aldo, 20, _main.Simulation.Events.Publish);
        await WaitStep("aldo-colpito");
        Damage.Deal(Enemy, aldo, 1000, _main.Simulation.Events.Publish);
        knockout = _main.Simulation.Content.Parameters.Knockout; // il colpo lo mette KO, e muore finito il tempo del KO (SNZ-203, SNZ-210)
        Check(await WaitUntil(() => aldo.Health.IsDown, BlowSeconds + 3), "il colpo mortale mette Aldo KO, coi compagni in partita");
        _main.Simulation.State.Knockouts.Step(knockout.Seconds + 1, Fighters, knockout, _main.Simulation.Events.Publish);
        await WaitStep("aldo-morto");
        _dungeon = true;
        Step("bruna-caduta");
        await WaitUntil(() => IdOf(Bruna) is { } id && Fighters.TryGet(id, out _), StepTimeoutSec);
        bruna = Fighter(Bruna);
        var ownBefore = Own.Health.Current;
        Play.DummyHitsPlayer();
        await Delay(BlowSeconds);
        Check(bruna.ProtectedSeconds > 0 && bruna.Health.Current == bruna.Health.Max && Own.Health.Current < ownBefore,
            $"appena rientrata in un dungeon Bruna non perde vita ({bruna.Health.Current}/{bruna.Health.Max}, protetta per {bruna.ProtectedSeconds:0.0} s); l'ospite sì");
        await WaitStep("bruna-2-protetta");
        await WaitUntil(() => bruna.ProtectedSeconds <= 0, 10);
        Play.DummyHitsPlayer();
        await Delay(BlowSeconds);
        Check(bruna.Health.Current < bruna.Health.Max, $"finita la protezione la perde ({bruna.Health.Current}/{bruna.Health.Max})");
        Step("vite-4", Lives());
        await WaitStep("bruna-2-vite-4");

        var levels = new[] { HostName, Aldo, Bruna }.ToDictionary(name => name, Progress);
        session.Leave();
        var disk = Load(campaignId);
        Check(levels.All(pair => disk?.Characters.FirstOrDefault(character => character.Name == pair.Key) is { } saved && saved.JobExperience == pair.Value.JobExperience
            && ClassBooks.Of(saved.Classes).Equals(pair.Value.Book)),
            $"alla chiusura su disco la crescita dell'ospite: {string.Join(", ", levels.Select(pair => $"{pair.Key} {pair.Value.JobExperience}"))}");
        await Delay(0.5);
    }

    /// <summary>
    /// SNZ-113: un colpo parte sull'ospite e Aldo, dietro la sua rete lenta, lo vede dopo. Se scatta un attimo prima di vederlo arrivare schiva,
    /// come chi ospita; se è scattato troppo presto, o dopo, no. Gli istanti sono dello stesso orologio: è lo stesso PC.
    /// </summary>
    private async Task BlowsOnTheDasher(Combatant aldo)
    {
        for (var round = 0; round < DashOffsets.Length; round++)
        {
            await WaitStep($"aldo-scatta-{round}");
            var (health, dodges, at) = (aldo.Health.Current, 0, UnixMsec() + 500);
            void Count(CombatantDodged dodged) => dodges += dodged.TargetId == aldo.Id ? 1 : 0;
            _main.GameEvents.CombatantDodged += Count;
            Step($"colpo-{round}", at.ToString(CultureInfo.InvariantCulture));
            await WaitUntil(() => UnixMsec() >= at, 2);
            Damage.Deal(Enemy!, aldo, 5, _main.Simulation!.Events.Publish);
            var isUndecided = aldo.Health.Current == health;
            await Delay(0.8);
            _main.GameEvents.CombatantDodged -= Count;
            var (offset, isDodged) = DashOffsets[round];
            Check(isUndecided && dodges == (isDodged ? 1 : 0) && aldo.Health.Current == health - (isDodged ? 0 : 5),
                $"Aldo scatta {offset} ms da quando vede il colpo, che si decide {aldo.BlowDelaySeconds * 1000:0} ms dopo: {(isDodged ? "schiva" : "lo prende")} (schivate {dodges}, vita {health} -> {aldo.Health.Current})");
            Step($"colpo-deciso-{round}", aldo.Health.Current.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// SNZ-190: Aldo, dietro la sua rete lenta, alza lo scudo verso il nemico di prova. Decide l'ospite: alzato un attimo prima di vedere il colpo
    /// è una parata perfetta, Aldo non perde niente e chi ha colpito barcolla; tenuto alzato da prima, il colpo perde la riduzione e la resistenza
    /// scende. Qui la pedina di Aldo ha lo scudo alzato, e fa il gesto della parata e quello del colpo parato.
    /// </summary>
    private async Task BlowsOnTheShield(Combatant aldo)
    {
        const int blow = 20;
        Check(aldo.Guard is not null, "sull'ospite il combattente di Aldo ha lo scudo della sua classe");
        _tireless = false;
        foreach (var (round, isPerfect) in new[] { (0, true), (1, false) })
        {
            await WaitStep($"aldo-scudo-{round}");
            var (health, at, shown) = (aldo.Health.Current, UnixMsec() + 500, new HashSet<string>());
            void See() => shown.Add(IsInstanceValid(this) ? Pawn(Aldo).Animator.Motion?.Shield ?? "giù" : "giù");
            GetTree().ProcessFrame += See;
            Step($"scudo-colpo-{round}", at.ToString(CultureInfo.InvariantCulture));
            await WaitUntil(() => UnixMsec() >= at, 2);
            Damage.Deal(Enemy!, aldo, blow, _main.Simulation!.Events.Publish);
            var isUndecided = aldo.Health.Current == health;
            await Delay(0.8);
            GetTree().ProcessFrame -= See;
            var lost = health - aldo.Health.Current;
            var stamina = aldo.Guard?.Stamina;
            Check(isUndecided && (isPerfect ? lost == 0 && Enemy!.IsStaggered && shown.Contains("shield_parry") : lost == aldo.Guard?.Reduce(blow) && shown.Contains("shield_block") && stamina < aldo.Guard!.Pool.Definition.Max)
                && shown.Contains("shield_hold"),
                $"Aldo {(isPerfect ? "alza lo scudo un attimo prima di vedere il colpo: parata perfetta" : "tiene lo scudo alzato: il colpo perde la riduzione")}, decisa {aldo.BlowDelaySeconds * 1000:0} ms dopo (persi {lost} di {blow}, barcolla {Enemy!.IsStaggered}, resistenza {stamina}, la pedina qui fa {string.Join(", ", shown)})");
            Step($"scudo-deciso-{round}", aldo.Health.Current.ToString(CultureInfo.InvariantCulture));
        }

        _tireless = true;
    }

    /// <summary>
    /// SNZ-246: Aldo, dietro la sua rete lenta, finisce la stamina e va avanti a colpire. Qui la stamina dei personaggi non torna da sé: alla fine
    /// quella del suo combattente sull'ospite è quella che Aldo vede, entro <see cref="StaminaTolerance"/>, con lo scudo alzato che la tiene ferma.
    /// </summary>
    private async Task StaminaOfAldo(Combatant aldo)
    {
        await WaitStep("aldo-stamina");
        _tireless = false;
        aldo.Stamina?.Refill();
        Step("stamina-via");
        // SNZ-246: a stamina finita, sull'ospite lo scudo di Aldo passa dall'alzarsi prima di essere su.
        var (rising, raisedSpent) = (false, false);
        void Watch()
        {
            rising |= aldo.Guard?.IsRaising == true;
            raisedSpent |= aldo.Guard is { IsRaised: true, IsSpent: true };
        }

        GetTree().ProcessFrame += Watch;
        var told = double.Parse(await WaitStep("aldo-stamina-ferma"), CultureInfo.InvariantCulture);
        GetTree().ProcessFrame -= Watch;
        Check(rising && raisedSpent, $"sull'ospite, a stamina finita, lo scudo di Aldo si alza più piano (si alza {rising}, poi su da finita {raisedSpent})");
        var here = aldo.Stamina?.Current ?? -1;
        Check(Math.Abs(here - told) <= StaminaTolerance && aldo.Guard?.IsRaised == true,
            $"la stamina di Aldo sull'ospite è {here:0.##}, Aldo la vede {told:0.##} (scarto al più {StaminaTolerance}, scudo alzato {aldo.Guard?.IsRaised})");
        Step("stamina-vista");
        await WaitStep("aldo-stamina-fatta");
        _tireless = true;
    }

    // ---------------------------------------------------------------- Aldo

    // SNZ-246: di quanto possono differire la stamina di Aldo e quella del suo combattente sull'ospite, a scudo alzato: lo scudo la ferma su Aldo
    // subito e sull'ospite quando arriva lo stato, un passo dopo l'altro (20 al secondo per 1/30 di secondo, più il passo del motore).
    private const double StaminaTolerance = 4;

    /// <summary>
    /// SNZ-246, con la rete lenta. Tenendo premuto l'attacco Aldo finisce la stamina e va avanti, più piano (combat.spentSlowdown): nessun rifiuto,
    /// né qui né dall'ospite. Aspetta la barra piena e colpisce: l'ospite accetta. Poi un colpo che l'ospite rifiuta (chiesto prima della ricarica):
    /// la stamina che aveva speso torna. Con lo scudo alzato, che la ferma, la stamina di qui e quella dell'ospite coincidono.
    /// </summary>
    private async Task StaminaUnderTheNet(List<string> refused)
    {
        const string shield = "shield";
        var pool = Own.Stamina!;
        var parameters = _main.Simulation!.Content.Parameters.Combat;
        var slowRhythm = parameters.HeldAttackSeconds * parameters.SpentSlowdown;
        _tireless = false;
        Step("aldo-stamina");
        await WaitStep("stamina-via");
        pool.Refill();
        await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
        await AimAt(DummyAt);
        var before = refused.Count;
        var failed = new List<string>();
        var since = Play!.PlayerCombat.Strikes;
        HoldStaminaAttack(true); // il primo colpo parte premendo, poi la sequenza
        var until = Time.GetTicksMsec() + 15000;
        while (!pool.IsSpent && Time.GetTicksMsec() < until)
        {
            await AimAt(DummyAt);
        }

        var (spent, atSpent) = (pool.IsSpent, Play.PlayerCombat.Strikes);
        Log($"stamina finita dopo {atSpent - since} colpi");
        until = Time.GetTicksMsec() + (ulong)(((slowRhythm * 3) + 0.1) * 1000);
        while (Time.GetTicksMsec() < until)
        {
            await AimAt(DummyAt);
        }

        var (slow, holding) = (Play.PlayerCombat.Strikes - atSpent, Play.PlayerCombat.IsHoldingAttack);
        HoldStaminaAttack(false);
        Check(spent && holding && slow is >= 2 and <= 3,
            $"stamina finita con la rete lenta: tenendo premuto per {(slowRhythm * 3) + 0.1:0.#} s ancora {slow} colpi (2 o 3, uno ogni {slowRhythm:0.#} s), sequenza accesa {holding}");

        // Ancora finita, lo scudo si alza più piano (la persona, 17/12: «si alza più piano»): in guard.raiseSeconds × combat.spentSlowdown.
        var slowRaise = Own.Guard!.Definition.RaiseSeconds * parameters.SpentSlowdown;
        var pressedAt = Time.GetTicksMsec();
        Input.ActionPress(shield);
        var risen = await WaitUntil(() => Own.Guard.IsRaised, 3);
        var took = (Time.GetTicksMsec() - pressedAt) / 1000.0;
        var spentWhenUp = pool.IsSpent;
        await Delay(0.4); // l'ospite lo vede alzato
        Input.ActionRelease(shield);
        Check(risen && spentWhenUp && took >= slowRaise - 0.05 && took <= slowRaise + 0.3,
            $"a stamina finita lo scudo si alza in {took:0.##} s (atteso {slowRaise:0.##}), finita ancora {spentWhenUp}");

        // Piena, si colpisce al passo di sempre, e l'ospite accetta.
        var full = await WaitUntil(() => !pool.IsSpent && pool.Current >= pool.Definition.Max, 8);
        await Delay(1.0); // l'ospite la vede piena un ritardo dopo, e a macchina carica un suo passo lento può costargli qualche decimo
        await AimAt(DummyAt);
        var again = Play.PlayerCombat.Attack();
        if (again is not { IsSuccess: true })
        {
            failed.Add(again?.Errors[0].Code ?? "nessun attacco");
        }

        await Delay(0.6);
        Check(full && failed.Count == 0 && refused.Count == before,
            $"dopo la barra piena il colpo parte ({string.Join(", ", failed)}), e l'ospite non ha rifiutato niente ({string.Join(", ", refused.Skip(before))})");

        // Un colpo chiesto prima della ricarica: qui parte e spende, l'ospite lo rifiuta, e la stamina torna com'era.
        await AimAt(DummyAt);
        var (kept, cooldown) = (pool.Current, Own.Abilities.RemainingCooldown(Strike));
        Play.PlayerCombat.Attack();
        Own.Abilities.CancelCooldown(Strike);
        var early = Play.PlayerCombat.Attack();
        var told = await WaitUntil(() => refused.Count > before, 2);
        Check(early is { IsSuccess: true } && told && refused.Skip(before).All(each => each.EndsWith(CombatErrorCodes.AbilityNotReady, StringComparison.Ordinal)),
            $"un colpo chiesto prima della ricarica: parte qui ({early?.IsSuccess}, stamina {kept:0.#} poi {pool.Current:0.#}, ricarica {cooldown:0.##}), l'ospite lo rifiuta ({string.Join(", ", refused.Skip(before))})");
        refused.RemoveRange(before, refused.Count - before);

        // Lo scudo alzato la ferma qui e sull'ospite: la si confronta.
        Input.ActionPress(shield);
        var raised = await WaitUntil(() => Play.PlayerCombat.IsGuarding, 0.5);
        await Delay(1.0);
        Step("aldo-stamina-ferma", pool.Current.ToString("R", CultureInfo.InvariantCulture));
        await WaitStep("stamina-vista");
        Input.ActionRelease(shield);
        Check(raised, "lo scudo si alza, per fermare la stamina");
        _tireless = true;
        Step("aldo-stamina-fatta");

        static void HoldStaminaAttack(bool pressed)
        {
            Input.ParseInputEvent(new InputEventAction { Action = "attack", Pressed = pressed, Strength = pressed ? 1f : 0f });
            Input.FlushBufferedEvents();
        }
    }

    // SNZ-190: verso il nemico di prova, lo scudo alzato un attimo prima di vedere il colpo, e poi tenuto da prima. Qui si vede ciò che ha deciso l'ospite.
    // Quanto prima di vedere il colpo Aldo alza lo scudo (SNZ-193). Sull'ospite lo scudo conta da quando lo stato arriva, ma la pedina lo mostra
    // alzato solo InterpolationDelayMsec dopo, e il gesto della parata lo fa se è già alzata quando il colpo si decide: serve almeno una cosa come
    // InterpolationDelayMsec più un margine (con 120 ms il margine era di una ventina, e a macchina carica il gesto mancava ogni tanto), e meno
    // della parata perfetta (250 ms) meno un margine. Con 170 ms il gesto mancava ancora ogni tanto (SNZ-402: la pedina alzata solo qualche
    // millisecondo dopo la decisione, a macchina carica): 190 ms lascia circa 60 ms dalla parte del gesto e dalla parte della parata perfetta.
    private const int RaiseBeforeSeenMsec = 190;

    private async Task ShieldUnderTheBlows()
    {
        const string shield = "shield";
        var flash = Play!.PlayerHitFlash;
        _tireless = false;
        foreach (var (round, isPerfect) in new[] { (0, true), (1, false) })
        {
            await AimAt(DummyAt);
            await Delay(1.0); // lo scudo giù abbastanza, perché la parata perfetta si riapra
            var (parries, hits) = (flash.Parries, flash.Hits);
            var staminaBefore = Own.Guard?.Stamina; // i colpi di prima la spendono (SNZ-246): la parata perfetta non ne toglie
            if (!isPerfect)
            {
                Input.ActionPress(shield);
            }

            Step($"aldo-scudo-{round}");
            var at = long.Parse(await WaitStep($"scudo-colpo-{round}"), CultureInfo.InvariantCulture);
            if (isPerfect)
            {
                var seen = at + _options.GetInt("delay-msec", 0) + NetTiming.InterpolationDelayMsec;
                await WaitUntil(() => UnixMsec() >= seen - RaiseBeforeSeenMsec, 3);
                Input.ActionPress(shield);
            }

            var raised = await WaitUntil(() => Play.PlayerCombat.IsGuarding, 0.3);
            var told = int.Parse(await WaitStep($"scudo-deciso-{round}"), CultureInfo.InvariantCulture);
            await WaitUntil(() => Own.Health.Current == told && flash.Parries + flash.Hits > parries + hits, 1);
            var gesture = Play.Player.Animator.Motion?.Shield;
            Input.ActionRelease(shield);
            Check(raised && Own.Health.Current == told && flash.Parries - parries == (isPerfect ? 1 : 0) && flash.Hits - hits == (isPerfect ? 0 : 1)
                && (!isPerfect || Own.Guard?.Stamina >= staminaBefore),
                $"{(isPerfect ? "alzando lo scudo un attimo prima di vedere il colpo" : "con lo scudo alzato da prima")}: alzato {raised}, parate {flash.Parries - parries}, lampi {flash.Hits - hits}, vita {Own.Health.Current} (detta {told}), stamina {Own.Guard?.Stamina} (prima {staminaBefore}), gesto {gesture}");
        }

        _tireless = true;
    }

    private async Task DashUnderTheBlows()
    {
        var flash = Play!.PlayerHitFlash;
        for (var round = 0; round < DashOffsets.Length; round++)
        {
            var (offset, isDodged) = DashOffsets[round];
            ((ThirdPersonCamera)GetViewport().GetCamera3D()).SetLook(round % 2 == 0 ? 0f : Mathf.Pi, 0f);
            await Delay(1.5); // anche l'attesa fra un dash e l'altro
            var (dodges, hits) = (flash.Dodges, flash.Hits);
            Step($"aldo-scatta-{round}");
            var at = long.Parse(await WaitStep($"colpo-{round}"), CultureInfo.InvariantCulture);
            var seen = at + _options.GetInt("delay-msec", 0) + NetTiming.InterpolationDelayMsec;
            await WaitUntil(() => UnixMsec() >= seen + offset, 3);
            GetViewport().PushInput(new InputEventAction { Action = "dash", Pressed = true });
            GetViewport().PushInput(new InputEventAction { Action = "dash", Pressed = false });
            var dashed = await WaitUntil(() => Play.Player.IsDashing, 0.3);
            var told = int.Parse(await WaitStep($"colpo-deciso-{round}"), CultureInfo.InvariantCulture);
            await WaitUntil(() => Own.Health.Current == told && flash.Dodges + flash.Hits > dodges + hits, 1);
            Check(dashed && Own.Health.Current == told && flash.Dodges - dodges == (isDodged ? 1 : 0) && flash.Hits - hits == (isDodged ? 0 : 1),
                $"scattando {offset} ms da quando vedo il colpo: scatto {dashed}, velo {flash.Dodges - dodges}, lampo {flash.Hits - hits}, vita {Own.Health.Current}");
        }
    }

    private async Task RunAldo()
    {
        await Enter(Aldo);
        var id = Guid.Parse(await WaitStep("pronti"));
        await WaitUntil(() => Enemy is not null, 5);
        Check(Enemy?.Id == id, "il nemico di prova è quello dell'ospite");
        var refused = new List<string>();
        Match.Combat!.Refused += (number, code) => refused.Add($"{number} {code}");

        // 1. Il gesto e la ricarica subito, la vita quando lo dice l'ospite.
        await Stand(1.6f);
        await WaitStep("primo");
        await WaitUntil(() => Match.Present.Count == 3, 5);
        var hostGestures = Gestures(HostName);
        await AimAt(DummyAt);
        var full = Enemy!.Health.Current;
        var begun = Play!.PlayerCombat.Attack();
        var since = Time.GetTicksMsec();
        Check(begun is { IsSuccess: true } && !Own.Abilities.IsReady(Strike) && Enemy.Health.Current == full,
            "il gesto e la ricarica partono subito, e la vita del nemico è quella di prima");
        await WaitUntil(() => Enemy.Health.Current < full, 3);
        var waited = Time.GetTicksMsec() - since;
        Check(Enemy.Health.Current < full && waited >= 140, $"la vita scende quando lo dice l'ospite, dopo {waited} ms ({full} -> {Enemy.Health.Current})");
        Step("aldo-primo");
        await CheckLives("vite-1", "aldo-vite-1");

        // SNZ-147: la sua faccia la chiede all'ospite; una sbagliata, lunga un'ora, illeggibile o di troppo non passa.
        await WaitStep("facce");
        Match.Faces!.Request(new("happy"));
        Match.Faces.Request(new("sad"));
        foreach (var wrong in new[] { new FaceRequest("nowhere", 0, FaceLook.Ahead, 0), new FaceRequest("sad", 3600, FaceLook.Ahead, 0), new FaceRequest("sad", 0, (FaceLook)9, 0) })
        {
            await Delay(0.3);
            Match.RpcId(1, "AskFace", wrong.ToBytes());
        }

        Match.RpcId(1, "AskFace", new byte[] { 200 });
        await Delay(0.5);
        var ownFace = CharacterFace.Of(Play.Player)!;
        Check(ownFace.Expression == "happy" && Face(HostName) is { Expression: "angry", Look: FaceLook.Left }, $"facce: la mia è {ownFace.Expression}, quella dell'ospite {Face(HostName).Expression}");
        Step("aldo-faccia");
        var hostFaces = FacesOf(Face(HostName));
        var brunaFaces = FacesOf(Face(Bruna));

        // 2a. Con un'arma indossata il gesto è l'altro, qui subito e sulla pedina degli altri (lo guarda Bruna).
        await WaitStep("mira");
        var content = _main.Simulation!.Content;
        var rules = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid);
        var worn = Play.Play!.Carried!;
        var weapon = content.Items.All.First(item => item.Kind == ItemKind.Weapon && item.ClassTags.Intersect(worn.CharacterClass.Tags).Any());
        rules.Add(worn.Inventory, weapon.Id, 1);
        var slot = worn.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == weapon.Id);
        await Wear(() => rules.Equip(worn.Inventory, slot, worn.Equipment, worn.CharacterClass));
        var animator = Play.Player.Animator;
        await StrikeWhenReady(DummyAt);
        var first = animator.Motion?.Hit;
        await Delay(0.3);
        Check((BareHanded.ShowsWeapon ? first?.StartsWith(CharacterMotion.Attack, StringComparison.Ordinal) == true : first == CharacterMotion.Attack) && refused.Count == 0, $"con {weapon.Id} il gesto qui è {first}");
        await Wear(() => rules.Unequip(worn.Equipment, EquipmentSlot.Weapon, worn.Inventory));

        // 2b. Con V premuto: la camera guarda in viso, il corpo non si gira, e il colpo va davanti e lo decide l'ospite.
        var camera = Play.GetNode<ThirdPersonCamera>("ThirdPersonCamera");
        await AimAt(DummyAt);
        await FrontView(true);
        var facing = Play.Player.Rotation.Y;
        await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
        _hits = 0;
        var blind = Play.PlayerCombat.Attack();
        Check(blind is { IsSuccess: true } && !camera.HasCrosshair && camera.GlobalBasis.Z.Dot(Vector3.Back) < 0f && Play.Player.Rotation.Y == facing && _hits == 0,
            "con V premuto il gesto parte, senza mirino e senza girare il corpo");
        await WaitUntil(() => _hits > 0, 2);
        Check(_hits == 1 && refused.Count == 0, $"e l'ospite lo conta sul nemico davanti ({_hits} a segno, {refused.Count} rifiutati)");
        await FrontView(false);

        // 2. Fermo a portata, un colpo appena la ricarica finisce: tutti a segno.
        await Stand(2.2f);
        (_hits, var struck) = (0, 0);
        var until = Time.GetTicksMsec() + 12000;
        while (Time.GetTicksMsec() < until)
        {
            await AimAt(DummyAt);
            struck += Play.PlayerCombat.Attack() is { IsSuccess: true } ? 1 : 0;
            await NextFrame();
        }

        await Delay(0.6);
        Check(struck >= 20 && _hits == struck && refused.Count == 0,
            $"con la rete lenta, fermo a 2,2 m, appena la ricarica finisce: {_hits} a segno su {struck}, rifiutati {refused.Count} {string.Join(", ", refused.Take(3))}");

        // 2c. Tenendo premuto l'attacco (SNZ-221): i colpi proseguono da soli, ognuno con la richiesta all'ospite di sempre, e tutti a segno;
        // rilasciando non ne parte più nessuno.
        await HeldStrikes(refused);

        // 2d. La stamina con la rete lenta (SNZ-246): la finisce, va avanti più piano, aspetta la barra piena e riattacca; e un rifiuto la restituisce.
        await StaminaUnderTheNet(refused);

        // 2e. Le abilità dei posti della classe (SNZ-297): le chiede Aldo, le decide l'ospite.
        await ClassAbilitiesUnderTheNet(refused);

        // 3. Vicinissimo, con la vista girata di lato: gli stessi bersagli di chi gioca da solo.
        await NearStrikes();

        // 4. Camminando di lato attorno al nemico.
        (_hits, struck) = (0, 0);
        var expected = 0;
        for (var angle = 0f; angle < 4f * Mathf.Pi; angle += 5f / 1.2f / 60f)
        {
            Play.Player.GlobalPosition = DummyAt + new Vector3(Mathf.Sin(angle) * 1.2f, 0f, Mathf.Cos(angle) * 1.2f);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (Own.Abilities.IsReady(Strike))
            {
                Look(DummyAt);
                struck++;
                expected += WouldHit() ? 1 : 0;
                Play.PlayerCombat.Attack();
            }
        }

        await Delay(0.6);
        Check(struck >= 5 && expected == struck && _hits == struck, $"camminando attorno al nemico: {_hits} a segno su {struck} (da solo {expected})");

        // 4b. Di corsa, addosso, mirando sul bordo dell'arco: la pedina che si vede sull'ospite è mezzo metro indietro, e
        // da lì il nemico sarebbe fuori. Si colpisce solo se l'ospite parte dall'ultima posizione buona.
        foreach (var side in new[] { 44f, -44f })
        {
            await Stand(0.9f);
            (_hits, struck, expected) = (0, 0, 0);
            for (var frame = 0; frame < EdgeStrikes * EdgeStrikeFrames; frame++)
            {
                var angle = frame * 5f / 0.9f / 60f;
                Play.Player.GlobalPosition = DummyAt + new Vector3(Mathf.Sin(angle) * 0.9f, 0f, Mathf.Cos(angle) * 0.9f);
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                if (frame % EdgeStrikeFrames == EdgeStrikeFrames - 1)
                {
                    var aim = new AimDirection(Towards(Play.Player.GlobalPosition, DummyAt).Yaw + (side * Degree), 0f);
                    expected += TargetFinder.Find(Play.Player, aim, _main.Simulation!.Content.Abilities.Get(Strike).Targeting).Contains(Enemy!) ? 1 : 0;
                    struck += Match.Combat!.Use(Play.PlayerCombat.Caster, Strike, aim) is { IsSuccess: true } ? 1 : 0;
                }
            }

            await Delay(0.6);
            Check(struck == EdgeStrikes && expected == struck && _hits == struck,
                $"di corsa a 0,9 m, mirando a {side}° dal nemico: {_hits} a segno su {struck} (da solo {expected})");
        }

        // 5. La tolleranza: mezzo metro in più, non di più.
        await Stand(2.6f);
        _hits = 0;
        Look(DummyAt);
        Check(!WouldHit(), "a 2,6 m da solo non si arriva");
        await StrikeWhenReady(DummyAt);
        await Delay(0.6);
        Check(_hits == 1, $"a 2,6 m il client arriva, con la tolleranza ({_hits})");
        await Stand(3.1f);
        await StrikeWhenReady(DummyAt);
        await Delay(0.6);
        Check(_hits == 1 && refused.Count == 0, $"a 3,1 m no ({_hits}); è un colpo a vuoto, non un rifiuto ({refused.Count})");

        // 5b. Un muro in mezzo ferma il colpo; accanto a uno stipite, chi si vede a metà si colpisce sempre (SNZ-101).
        await StrikesAtTheWalls(refused);
        Step("aldo-mira");

        // 6. L'ultimo colpo con Bruna.
        var before = hostGestures.Count;
        await Stand(1.6f);
        await WaitUntil(() => hostGestures.Count == before + 2, 10);
        Check(hostGestures.Count == before + 2, $"la pedina dell'ospite fa il gesto per i suoi due colpi ({hostGestures.Count - before})");
        Step("aldo-vicino");
        await LastHits("aldo", id);
        // SNZ-348: niente livello né esperienza; la crescita che arriva è quella dell'ospite.
        var known = int.Parse(await WaitStep("livelli"), CultureInfo.InvariantCulture);
        await WaitUntil(() => _main.Simulation!.State.Progression.ProgressOf(Play.Play!.CharacterId).JobExperience == known, 3);
        Check(_main.Simulation!.State.Progression.ProgressOf(Play.Play!.CharacterId).JobExperience == known,
            $"la crescita è quella dell'ospite: esperienza del job {known}");

        // 7. Colpisce Bruna, che gli sta accanto.
        var beside = ParsePosition(await WaitStep("bruna-accanto"));
        await WalkTo(beside + new Vector3(1.2f, 0f, 0f));
        Step("addosso");
        await WaitStep("colpisci-bruna");
        await StrikeWhenReady(beside);
        await Delay(0.6);
        Step("bruna-colpita");

        // SNZ-383: anche un altro client vede Bruna bere, con la clip della pozione, dagli stati detti dall'ospite.
        var drinkSeen = WaitUntil(() => (Match.Avatars.GetValueOrDefault(PeerOf(Bruna)) as PlayerAvatar)?.Animator is { IsDrinking: true, Motion.ForgeGesture: CharacterMotion.PotionDrink }, 20);
        await CheckLives("vite-2", "aldo-vite-2");
        await WaitUntil(() => hostFaces.Contains("hurt") && Face(HostName).Motion!.Shown.Id.Value == "angry", 3);
        await NextFrame();
        Check(hostFaces.SequenceEqual(["angry", "hurt", "angry"]), $"colpito, l'ospite qui fa {string.Join(", ", hostFaces)}");
        await DashUnderTheBlows();
        await ShieldUnderTheBlows();
        Check(await drinkSeen, "qui la pedina di Bruna beve, con la clip della pozione");
        Check(brunaFaces.IndexOf("disgusted") is > 0 and var drunk && brunaFaces.Skip(drunk).SequenceEqual(["disgusted", "happy", "neutral", "happy", "neutral"]),
            $"bevendo e raccogliendo, la pedina di Bruna qui fa {string.Join(", ", brunaFaces)}");
        await WaitUntil(() => File.Exists(StepPath("carla-morta")), StepTimeoutSec);
        await WaitUntil(() => Lies(Carla), 3);
        Check(Lies(Carla) && Face(Carla).Motion!.Eyes == FaceMotion.ClosedEyes && !Lies(HostName) && !Lies(Bruna), "la pedina di Carla cade anche qui a occhi chiusi, le altre no");
        await Delay(0.8);
        CheckStowed(Carla);
        Step("aldo-vista-carla");
        await WaitStep("carla-viva");
        await WaitUntil(() => !Lies(Carla), 3);
        Check(!Lies(Carla), "tornata la vita, la pedina di Carla si rialza anche qui");
        Step("aldo-carla-viva");

        // Col menu in partita aperto (SNZ-93) niente si ferma: non si colpisce, ma si può essere colpiti e morire.
        await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
        _main.OpenGameMenu();
        var menu = _main.GameMenu!;
        // Col grilletto: un clic, nella finestra minuscola delle prove, cadrebbe su «Riprendi».
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = 0.9f });
        await Delay(0.1);
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = 0f });
        await Delay(0.1);
        var ready = Own.Abilities.IsReady(Strike);
        var direct = Play.PlayerCombat.Attack();
        Check(menu.Visible && !GetTree().Paused && ready && direct is null,
            $"col menu aperto la partita va avanti e il colpo non parte (menu {menu.Visible}, pausa {GetTree().Paused}, pronto {ready}, chiesto {direct is not null}, focus {GetViewport().GuiGetFocusOwner()?.Name})");
        var healthy = Own.Health.Current;
        Step("aldo-menu");
        await WaitUntil(() => Own.Health.Current < healthy, StepTimeoutSec);
        Check(menu.Visible && Own.Health.Current == healthy - 20, $"col menu aperto si può essere colpiti: {healthy} -> {Own.Health.Current}");
        Step("aldo-colpito");
        await WaitUntil(() => Play.Player.IsDead && Play.Player.Animator.IsDead, StepTimeoutSec);
        Check(menu.Visible && Play.Player.IsDead && Play.Player.Animator.IsDead, "e morire");
        menu.Close();
        Check(Play.PlayerCombat.Attack() is null && !GetTree().Paused, "chiuso il menu, da morto non si colpisce");
        Step("aldo-morto");
        await WaitUntil(() => _main.Session.State != SessionState.Joined, 120);
    }

    /// <summary>
    /// Vicinissimo al nemico, guardando da davanti a 90° di lato: dove il colpo, da solo, lo prende, lo prende anche
    /// deciso dall'ospite, che ha solo la direzione e la posizione buona del client.
    /// </summary>
    private async Task HeldStrikes(List<string> refused)
    {
        var rhythm = _main.Simulation!.Content.Parameters.Combat.HeldAttackSeconds;
        await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
        await AimAt(DummyAt);
        (_hits, var before) = (0, Play!.PlayerCombat.Strikes);
        HoldAttack(true);
        var until = Time.GetTicksMsec() + (ulong)(((rhythm * 3) + 0.1) * 1000);
        while (Time.GetTicksMsec() < until)
        {
            await AimAt(DummyAt);
        }

        HoldAttack(false);
        var held = Play.PlayerCombat.Strikes - before;
        await Delay(rhythm * 3);
        var after = Play.PlayerCombat.Strikes - before;
        Check(held >= 3 && after == held && _hits == held && refused.Count == 0,
            $"tenendo premuto l'attacco con la rete lenta: {held} colpi (almeno 3), {after - held} dopo il rilascio (0), {_hits} a segno sull'ospite, rifiutati {refused.Count}");

        static void HoldAttack(bool pressed)
        {
            Input.ParseInputEvent(new InputEventAction { Action = "attack", Pressed = pressed, Strength = pressed ? 1f : 0f });
            Input.FlushBufferedEvents();
        }
    }

    private async Task NearStrikes()
    {
        var camera = Play!.GetNode<ThirdPersonCamera>("ThirdPersonCamera");
        var (struck, aside) = (0, 0);
        var missed = new List<string>();
        foreach (var distance in new[] { 0.86f, 1f, 1.2f })
        {
            await Stand(distance);
            foreach (var shoulder in new[] { CameraShoulder.Left, CameraShoulder.Right })
            {
                CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
                foreach (var turn in new[] { -90, -75, -60, 0, 60, 75, 90 })
                {
                    await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
                    for (var pitch = -60; pitch <= 30; pitch += 10)
                    {
                        camera.SetLook(turn * Degree, pitch * Degree);
                        camera._Process(1);
                        camera._Process(5);
                        if (!CrosshairOnEnemy(camera) || !WouldHit())
                        {
                            continue;
                        }

                        var before = _hits;
                        Play.PlayerCombat.Attack();
                        struck++;
                        aside += Math.Abs(turn) >= 60 ? 1 : 0;
                        if (!await WaitUntil(() => _hits > before, 1))
                        {
                            missed.Add($"a {distance} m, spalla {shoulder}, vista a {turn}° e {pitch}°");
                        }

                        break;
                    }
                }
            }
        }

        CameraOptions.Use(CameraSettings.Default);
        Check(aside >= 6 && missed.Count == 0,
            $"vicinissimo al nemico: {struck - missed.Count} a segno su {struck} che da solo prenderebbe, {aside} con la vista girata di 60° o più; mancati: {string.Join("; ", missed)}");
    }

    private async Task StrikesAtTheWalls(List<string> refused)
    {
        await WalkTo(new Vector3(-1f, 0f, -4.5f));
        await WalkTo(OutsideTheWall);
        Step("aldo-muro");
        await WaitStep("dietro-il-muro");
        await WaitUntil(() => Play!.Dummy!.GlobalPosition.DistanceTo(BehindTheWall) < 0.01f, 3);
        var straight = Towards(OutsideTheWall, BehindTheWall);
        var struck = 0;
        _hits = 0;
        foreach (var shoulder in new[] { CameraShoulder.Left, CameraShoulder.Right })
        {
            CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
            foreach (var front in new[] { false, true })
            {
                // Col mirino dove sta il nemico oltre il muro; e dritto verso di lui, come lo manderebbe una mira perfetta.
                await AimAt(BehindTheWall);
                await FrontView(front);
                await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
                struck += Play!.PlayerCombat.Attack() is { IsSuccess: true } ? 1 : 0;
                await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
                struck += Match.Combat!.Use(Play.PlayerCombat.Caster, Strike, straight) is { IsSuccess: true } ? 1 : 0;
                await FrontView(false);
            }
        }

        await Delay(0.6);
        Check(struck == 8 && _hits == 0 && refused.Count == 0, $"col muro della stanza in mezzo, dalle due spalle e con V: {_hits} a segno su {struck}, rifiutati {refused.Count}");

        CameraOptions.Use(CameraSettings.Default);
        await WalkTo(AtTheDoor);
        Step("aldo-stipite");
        await WaitStep("dietro-lo-stipite");
        await WaitUntil(() => Play!.Dummy!.GlobalPosition.DistanceTo(BehindTheJamb) < 0.01f, 3);
        (struck, _hits) = (0, 0);
        for (var strike = 0; strike < EdgeStrikes; strike++)
        {
            await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
            struck += Match.Combat!.Use(Play!.PlayerCombat.Caster, Strike, Towards(AtTheDoor, BehindTheJamb)) is { IsSuccess: true } ? 1 : 0;
        }

        await Delay(0.6);
        Check(struck == EdgeStrikes && _hits == struck && refused.Count == 0, $"accanto allo stipite, col nemico che si vede a metà: {_hits} a segno su {struck}, rifiutati {refused.Count}");
        Step("aldo-muri-fatti");
        await WaitStep("al-suo-posto");
        await WalkTo(new Vector3(-1f, 0f, -4.5f));
    }

    // ---------------------------------------------------------------- Bruna

    private async Task RunBruna()
    {
        await Enter(Bruna);
        var id = Guid.Parse(await WaitStep("pronti"));
        await WalkTo(DummyAt + new Vector3(-1.6f, 0f, 3f));
        await WaitUntil(() => Match.Present.Count == 3, 5);
        var aldoGestures = Gestures(Aldo);
        var aldoActs = FacesOf(Face(Aldo));
        Step("bruna-guarda");
        await CheckLives("vite-1", "bruna-vite-1");
        Check(aldoActs.Take(2).SequenceEqual(["neutral", "angry"]), $"colpendo, la pedina di Aldo fa {string.Join(", ", aldoActs)} anche qui");
        Check(aldoGestures.Count == 1 && IsBareHit(aldoGestures[0], CharacterMotion.JabRight), $"la pedina di Aldo dà un pugno anche qui, una volta ({string.Join(", ", aldoGestures)})");
        aldoGestures.Clear();
        await WaitStep("aldo-faccia");
        await Delay(0.3);
        CheckFaces();
        Step("bruna-facce");
        var ownFaces = FacesOf(CharacterFace.Of(Play!.Player)!);
        Check(Enemy?.Id == id, "il nemico di prova è quello dell'ospite");
        await WaitStep("aldo-stamina-fatta"); // a un terzo, e a metà: tutta la mira di Aldo dura più dell'attesa di un passo
        await WaitStep("aldo-muro");
        await WaitStep("aldo-mira");
        Check(aldoGestures.Count > 40 && aldoGestures[0]?.StartsWith(CharacterMotion.Attack, StringComparison.Ordinal) == true
              && (BareHanded.ShowsWeapon
                  ? aldoGestures.All(hit => IsBareHit(hit, CharacterMotion.JabRight))
                  : aldoGestures[0] == CharacterMotion.Attack && aldoGestures.Count(hit => hit == CharacterMotion.Attack) == 1 && aldoGestures.Contains(CharacterMotion.JabLeft) && aldoGestures.Contains(CharacterMotion.JabRight)),
            $"la pedina di Aldo: prima il colpo con l'arma, poi, tolta, pugni a turno ({string.Join(", ", aldoGestures.Take(5))}; {aldoGestures.Count} colpi)");
        await WalkTo(DummyAt + new Vector3(-1.6f, 0f, 0f));
        Step("bruna-vicina");
        await LastHits("bruna", id);

        await WalkTo(DummyAt + new Vector3(-3f, 0f, 0f));
        Step("bruna-accanto", FormatPosition(Play!.Player.GlobalPosition));
        await WaitStep("bruna-colpita");

        // La pozione: due pressioni nello stesso fotogramma, una bevuta.
        Carry((Potion, 3));
        await Delay(0.5);
        Step("bruna-pozioni");
        await CheckMarks(Bruna, HostName, Aldo);
        await CheckLives("vite-2", "bruna-vite-2");
        var hurt = Own.Health.Current;
        Play.PlayerCombat.DrinkPotion();
        Play.PlayerCombat.DrinkPotion();
        Check(Own.Health.Current == hurt && PotionCount == 3, "premuto il tasto della pozione niente cambia finché l'ospite non risponde");
        // SNZ-383: l'ospite toglie la pozione e fa bere; la vita non cambia subito, poi sale un po' per volta fino alla cura della pozione.
        await WaitUntil(() => PotionCount == 2, 3);
        Check(Own.Health.Current == hurt && Own.Statuses.IsDrinking, $"tolta la pozione la vita resta {hurt} ({Own.Health.Current}) e si beve ({Own.Statuses.IsDrinking})");
        await WaitUntil(() => Own.Health.Current > hurt, 4);
        var partway = Own.Health.Current;
        var timing = _main.Simulation!.Content.Parameters.Combat;
        var ticks = PotionMending.TicksOf(timing.PotionHealSeconds, timing.PotionHealTickSeconds);
        var piece = PotionMending.Share(_main.Simulation.Content.Items.Get(Potion).Heal, ticks, 1);
        Check(partway > hurt && partway - hurt <= piece, $"finito di bere la vita sale un po' per volta: {hurt} -> {partway}/{Own.Health.Max} (un pezzo è al più {piece})");
        await WaitUntil(() => Own.Health.Current == Own.Health.Max, 6);
        Check(PotionCount == 2 && Own.Health.Current == Own.Health.Max, $"bevuta: vita {hurt} -> {Own.Health.Current}/{Own.Health.Max}, pozioni {PotionCount}");

        // Il dolore (HurtSeconds, da quando il colpo è arrivato) copre la faccia di chi beve: la pozione si vede quando finisce.
        // Con la macchina carica il colpo e la bevuta arrivano vicini, e la faccia della pozione tarda: si aspetta, non si conta il tempo.
        await WaitUntil(() => ownFaces.Contains("disgusted"), 3);
        Check(ownFaces.Contains("hurt") && ownFaces.Contains("disgusted"), $"colpita e bevendo, Bruna fa {string.Join(", ", ownFaces)}");
        Step("bruna-bevuto");
        var ore = int.Parse(await WaitStep("a-terra"), CultureInfo.InvariantCulture);
        await WaitUntil(() => ownFaces.LastOrDefault() == "neutral", 3);
        ownFaces.Clear();
        await NextFrame();
        Match.Items!.PickUp(ore);
        await WaitUntil(() => ownFaces.Contains("happy"), 3);
        Check(ownFaces.SequenceEqual(["neutral", "happy"]), $"raccogliendo, Bruna fa {string.Join(", ", ownFaces)}");
        Step("bruna-raccolto");

        // Cade con la risposta in viaggio: la richiesta arriva, la risposta no (un ritardo e mezzo).
        await WaitStep("bruna-ferita");
        await WaitUntil(() => Own.Health.Current < Own.Health.Max, 3);
        Play.PlayerCombat.DrinkPotion();
        await Delay(_options.GetInt("delay-msec", 0) * 1.5 / 1000);
        Check(PotionCount == 2, "cade senza aver saputo della pozione");
    }

    private async Task RunBrunaAgain()
    {
        var heights = HeadsOfTheDead(Aldo);
        await Enter(Bruna, create: false);
        Check(PotionCount == 1, $"rientrando Bruna ha {PotionCount} pozioni (attesa 1)");
        await Delay(0.4);
        Check(Own.Health.Current == Own.Health.Max, $"protetta: vita {Own.Health.Current}/{Own.Health.Max}");
        await WaitUntil(() => Match.Present.Count == 3 && Lies(Aldo), 5);
        Check(Lies(Aldo) && Face(Aldo).Motion!.Eyes == FaceMotion.ClosedEyes && !Lies(HostName), "chi entra dopo vede a terra chi è già morto, e gli altri in piedi");
        await Delay(0.2);
        await WaitUntil(() => heights.Count > 5, 5); // i fotogrammi in 0,2 s dipendono dal carico della macchina (SNZ-402): si aspetta di averne abbastanza
        Check(heights.Count > 5 && heights.Max() < 0.5f, $"e non lo vede cadere: la testa, in {heights.Count} fotogrammi, è al più a {heights.DefaultIfEmpty().Max():0.00} m");
        Step("bruna-2-protetta");
        await CheckLives("vite-4", "bruna-2-vite-4");
        await WaitUntil(() => _main.Session.State != SessionState.Joined, 60);
    }

    // ---------------------------------------------------------------- Carla: ciò che non deve passare

    private async Task RunCarla()
    {
        await WaitStep("vite-3");
        await Enter(Carla);
        Carry((Potion, 1));
        await CheckLives("vite-3", "carla-vite-3");
        await WaitUntil(() => Match.Present.Count == 4, 5);
        await Delay(0.3);
        CheckFaces();
        await Stand(1.6f, new Vector3(0f, 0f, -1f));
        await Delay(0.3);
        Step("carla-dentro");
        var refused = new List<string>();
        Match.Combat!.Refused += (number, code) => refused.Add($"{number} {code}");
        var yaw = Towards(Play!.Player.GlobalPosition, DummyAt).Yaw;

        Send(new AbilityRequest(1, "rage", yaw, 0f, 1f).ToBytes());
        Send(new AbilityRequest(2, "nowhere", yaw, 0f, 1f).ToBytes());
        SendText("{\"number\":3,\"abilityId\":\"basic_strike\",\"yaw\":1e99,\"pitch\":0,\"draw\":1}");
        SendText("{\"number\":4,\"abilityId\":\"basic_strike\",\"yaw\":0,\"pitch\":-1e99,\"draw\":1}");
        Send(new AbilityRequest(4, Strike.Value, yaw, 0f, 1f).ToBytes());
        SendText("{\"number\":5,\"abilityId\":");
        Send([200]);

        // Due di fila: la prima colpirebbe, ma verso il vuoto; la seconda è in ricarica.
        Send(new AbilityRequest(6, Strike.Value, yaw + Mathf.Pi, 0f, 1f).ToBytes());
        Send(new AbilityRequest(7, Strike.Value, yaw, 0f, 1f).ToBytes());
        await WaitUntil(() => refused.Count >= 8, 3);
        await Delay(0.2);
        var expected = new[]
        {
            $"1 {CombatErrorCodes.AbilityUnknown}", $"2 {CombatErrorCodes.AbilityUnknown}", $"3 {CombatErrorCodes.InvalidAim}", $"4 {CombatErrorCodes.InvalidAim}",
            $"4 {CombatErrorCodes.InvalidRequest}", $"0 {CombatErrorCodes.InvalidRequest}", $"0 {CombatErrorCodes.InvalidRequest}", $"7 {CombatErrorCodes.AbilityNotReady}",
        };
        Check(refused.SequenceEqual(expected), $"ogni richiesta sbagliata ha il suo no: {string.Join(", ", refused)}");

        // Un rapporto che si alza la crescita.
        _main.Simulation!.State.Progression.Track(Play.Play!.CharacterId, new CharacterProgress(5000));
        _main.SaveCampaign();
        await Delay(0.5);
        Step("carla-richieste");

        await WaitStep("carla-stanca");
        Check(await WaitUntil(() => CharacterFace.Of(Play.Player)!.Motion!.Shown.Id.Value == "tired", 3), "con poca vita Carla è affaticata");
        if (Play.PlayerCombat.IsWeaponDrawn)
        {
            Play.PlayerCombat._UnhandledInput(new InputEventAction { Action = "draw_weapon", Pressed = true });
        }

        await Delay(0.8);
        Step("carla-vista-stanca");
        var fallen = int.Parse(await WaitStep("carla-morta"), CultureInfo.InvariantCulture);
        await WaitUntil(() => Own.Health.IsDead, 3);
        Check(Own.Health.IsDead && Play.PlayerCombat.Attack() is null, "da morta il colpo non parte nemmeno");
        refused.Clear();
        Send(new AbilityRequest(8, Strike.Value, yaw, 0f, 1f).ToBytes());
        Match.RequestPotion(Potion);
        await WaitUntil(() => refused.Count > 0, 3);
        await Delay(0.2);
        Check(refused.SequenceEqual([$"8 {CombatErrorCodes.CasterDead}"]) && PotionCount == 0, $"e l'ospite dice di no ({string.Join(", ", refused)}); la pozione è già del corpo");

        // Un client che non si ferma da sé: cammina, si gira, raccoglie, lascia e dà. L'ospite dice di no a tutto.
        var (answers, corrections, at) = (0, 0, Play.Player.GlobalPosition);
        Match.Items!.Answered += _ => answers++;
        Match.OwnStateCorrected += () => corrections++;
        Match.RequestPickup(fallen);
        Match.RequestOffer(new ItemOffer(0, Potion.Value, 1, null));
        Match.RequestOffer(new ItemOffer(0, Potion.Value, 1, Match.Present.First(present => present.Name == HostName).CharacterId));
        for (var frame = 0; frame < 60; frame++)
        {
            Play.Player.GlobalPosition += new Vector3(0f, 0f, -4f / 60f);
            Play.Player.Rotation = new Vector3(0f, frame * 0.1f, 0f);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        await Delay(0.4);
        Check(answers == 3 && PotionCount == 0, $"da morta: ogni richiesta sugli oggetti ha la sua risposta ({answers}) e niente cambia; la pozione è già del corpo ({PotionCount})");
        Check(corrections > 0 && Play.Player.GlobalPosition.DistanceTo(at) < 0.01f, $"da morta: l'ospite la riporta dov'è caduta ({corrections} volte)");
        Step("carla-da-morta");
        await WaitStep("carla-vista");
        // La vita piena è quella dell'ospite: la massima di qui è del livello 9 che Carla si è data da sé.
        Check(await WaitUntil(() => !Play.Player.IsDead && Own.Health.Current > 50, 5), $"rinata, Carla può di nuovo giocare (morta {Play.Player.IsDead}, vita {Own.Health.Current})");
    }

    private void Send(byte[] request) => Match.RpcId(1, "UseAbility", request);

    private void SendText(string json) => Send([AbilityRequest.TypeId, .. Encoding.UTF8.GetBytes(json)]);

    // ---------------------------------------------------------------- giri comuni ai client

    private async Task LastHits(string who, Guid id)
    {
        for (var round = 1; round <= LastHitRounds; round++)
        {
            var at = long.Parse(await WaitStep($"via-{round}"), CultureInfo.InvariantCulture);
            await WaitUntil(() => Enemy?.Id == id && Enemy.Health.Current == 1 && Own.Abilities.IsReady(Strike), 3);
            await AimAt(DummyAt);
            await WaitUntil(() => UnixMsec() >= at, 5);
            Play!.PlayerCombat.Attack();
            var dead = await WaitUntil(() => Enemy is null || Enemy.Health.IsDead, 3);
            var gone = await WaitUntil(() => Enemy is null && !Match.Entities.Values.OfType<TestDummy>().Any(), 5);
            Check(dead && gone, $"giro {round}: il nemico muore e sparisce anche qui");
            Step($"{who}-morto-{round}");
            id = Guid.Parse(await WaitStep($"nuovo-{round}"));
            await WaitUntil(() => Enemy?.Id == id, 5);
        }
    }

    /// <summary>
    /// SNZ-94: colpiti dal nemico di prova, qui c'è l'arco dalla sua parte, e sopra o dalla parte di ogni compagno il suo
    /// segno, con la vita che gli resta.
    /// </summary>
    private async Task CheckMarks(string who, params string[] companions)
    {
        var marks = Play!.Marks;
        var seen = await WaitUntil(() => marks.Shown.Any(mark => mark.Kind == MarkKind.Blow) && companions.All(IsMarked), StepTimeoutSec);
        var blow = marks.Shown.FirstOrDefault(mark => mark.Kind == MarkKind.Blow);
        var towards = Towards(Play.Player.GlobalPosition, DummyAt).Yaw;
        var expected = Mathf.AngleDifference(towards, Play.GetNode<ThirdPersonCamera>("ThirdPersonCamera").GlobalRotation.Y);
        Check(seen && Math.Abs(Mathf.AngleDifference(blow.Bearing, expected)) < 2f * Degree,
            $"{who}: colpito da {blow.Bearing / Degree:0}° (atteso {expected / Degree:0}°), segni dei compagni {string.Join(", ", marks.Shown.Where(mark => mark.Text is not null).Select(mark => $"{mark.Kind} «{mark.Text}» {mark.Health:0.00}"))}");

        bool IsMarked(string name)
        {
            var (health, most) = IdOfPresent(name) is { } id ? Match.Combat!.ToldLife(id) ?? default : default;
            return most > 0 && marks.Shown.Any(mark => mark.Who == IdOfPresent(name)
                && (mark.Kind == MarkKind.CompanionAway ? mark.Text!.StartsWith($"{name} · ", StringComparison.Ordinal) : mark.Text == name && mark.Health == (float)health / most && health < most));
        }

        Guid? IdOfPresent(string name) => Match.Present.FirstOrDefault(present => present.Name == name)?.CharacterId;
    }

    /// <summary>Le vite dette dall'ospite nel passo sono quelle che si vedono qui.</summary>
    private async Task CheckLives(string step, string done)
    {
        var told = await WaitStep(step);
        var same = await WaitUntil(() => told.Split(' ').All(Shown), 3);
        var here = string.Join(' ', told.Split(' ').Select(entry => $"{entry[..4]}…:{Match.Combat!.ToldLife(Guid.Parse(entry.Split(':')[0]))}"));
        Check(same, $"{step}: le stesse vite dell'ospite ({here})");
        Step(done);

        bool Shown(string entry)
        {
            var (id, health, most) = (Guid.Parse(entry.Split(':')[0]), int.Parse(entry.Split(':')[1], CultureInfo.InvariantCulture), int.Parse(entry.Split(':')[2], CultureInfo.InvariantCulture));
            return Match.Combat!.ToldLife(id) == (health, most) && (!Fighters.TryGet(id, out var fighter) || fighter.Health.Current == health);
        }
    }

    private async Task Enter(string name, bool create = true)
    {
        var delay = _options.GetInt("delay-msec", 0);
        var target = _options.RequireInt("port");
        if (delay > 0)
        {
            var proxy = _options.RequireInt("delay-port");
            _slow = new DelayedLoopback(proxy, proxy + 1, target, delay);
            _slow.Start();
            target = proxy;
        }

        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = $"127.0.0.1:{target}";
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (create)
        {
            await WaitUntil(() => _main.JoinCreation is not null, StepTimeoutSec);
            var screen = _main.JoinCreation ?? throw new InvalidOperationException("l'ospite non chiede di creare il personaggio");
            screen.CharacterNameEdit.Text = name;
            screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, name);

            // Una classe che colpisce in mischia (SNZ-20: il tiro lo provano ShotCheck e test-membri); senza l'arma in mano (SNZ-5) se c'è, così
            // si vedono i pugni. Carla invece ce l'ha: un colpo la estrae.
            // SNZ-352: la classe non si sceglie più a schermo; finché non c'è l'altare (SNZ-350) la prova la dà alla schermata.
            screen.StartingClass = (name == Carla ? WithWeapon : name == Enea ? Shooter : BareHanded).Id.Value;
            screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        await WaitUntil(() => Play?.Play is not null && Match.HostInWorld, StepTimeoutSec);
        Check(Play?.Play is not null, $"{name} è in partita{(delay > 0 ? $", con {2 * delay} ms di ritardo andata e ritorno" : string.Empty)}");
    }

    // ---------------------------------------------------------------- le pedine degli altri

    // La classe di Aldo e Bruna: di mischia, senza l'arma in mano se c'è; e quella di Carla, con l'arma in mano.
    private ClassDef BareHanded => Melee.OrderBy(definition => definition.ShowsWeapon).First();

    private ClassDef WithWeapon => Melee.OrderByDescending(definition => definition.ShowsWeapon).First();

    // La classe di Enea (SNZ-301): quella che tira, con le frecce da incoccare.
    private ClassDef Shooter => _main.Simulation!.Content.Classes.All.First(definition => !CombatCheck.IsMelee(_main.Simulation.Content, definition));

    private IEnumerable<ClassDef> Melee => _main.Simulation!.Content.Classes.All.Where(definition => CombatCheck.IsMelee(_main.Simulation.Content, definition));

    // Il gesto di un colpo di Aldo senza arma indossata: un pugno, o il colpo con l'arma della classe se ne porta una (SNZ-5).
    private bool IsBareHit(string? hit, string jab) => BareHanded.ShowsWeapon ? hit?.StartsWith(CharacterMotion.Attack, StringComparison.Ordinal) == true : hit == jab;

    /// <summary>Da ora segna i colpi che la pedina di <paramref name="name"/> mostra qui, col nome dell'animazione.</summary>
    private List<string> Gestures(string name)
    {
        var (seen, pawn) = (new List<string>(), Pawn(name));
        pawn.AbilityUsed += _ => seen.Add(pawn.Animator.Motion?.Hit ?? "-");
        return seen;
    }

    /// <summary>Da ora segna a ogni fotogramma a che altezza è la testa della pedina di <paramref name="name"/>, da quando si sa che è morto.</summary>
    private List<float> HeadsOfTheDead(string name)
    {
        var (heights, wasDead) = (new List<float>(), false);
        GetTree().ProcessFrame += () =>
        {
            // Il segnale arriva prima che il corpo si muova: si guarda dal fotogramma dopo.
            var isDead = Play?.Play is not null && Match.Present.Any(present => present.Name == name && Match.Avatars.ContainsKey(present.Peer)) && Pawn(name).IsDead;
            if (isDead && wasDead)
            {
                var skeleton = Pawn(name).GetNode<Skeleton3D>("Body/Model/Skeleton3D");
                heights.Add((skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(skeleton.FindBone("head"))).Origin.Y);
            }

            wasDead = isDead;
        };
        return heights;
    }

    // Morta per un colpo preso ad arma riposta: riposta su di lei, e riposta nello stato che riceve chi entra dopo.
    private void CheckStowed(string name)
    {
        var (outfit, state) = (Pawn(name).GetNode<ModularRig>("Body").Outfit, MatchSync.BodyOf(Pawn(name)).History.Latest);
        Check(outfit is { IsDrawn: false, Draw.StrikesWithWeapon: true } && state is { IsDrawn: false }, $"{name} è morta ad arma riposta: in mano {outfit?.IsDrawn}, nello stato {state?.IsDrawn}");
    }

    private bool Lies(string name) => Pawn(name).IsDead && Pawn(name).Animator.Motion is { IsDead: true };

    private async Task Wear(Action change)
    {
        change();
        _main.SaveCampaign();
        await Delay(0.4);
    }

    /// <summary>Tiene premuta o lascia la vista frontale, come la persona, e aspetta che la camera si fermi.</summary>
    private async Task FrontView(bool pressed)
    {
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.V, Keycode = Key.V, Pressed = pressed });
        await Delay(0.6);
    }

    /// <summary>SNZ-147: le facce chieste prima, viste da un altro client, anche se entra dopo.</summary>
    private void CheckFaces() =>
        Check(Face(Aldo).Expression == "happy" && Face(HostName) is { Expression: "angry", Look: FaceLook.Left }, $"le facce degli altri: Aldo {Face(Aldo).Expression}, l'ospite {Face(HostName).Expression}");

    private CharacterFace Face(string name) => CharacterFace.Of(Pawn(name))!;

    /// <summary>Da ora segna ogni espressione che <paramref name="face"/> mostra.</summary>
    private List<string> FacesOf(CharacterFace face)
    {
        var seen = new List<string>();
        GetTree().ProcessFrame += () =>
        {
            if (IsInstanceValid(face) && face.Motion!.Shown.Id.Value is var shown && seen.LastOrDefault() != shown)
            {
                seen.Add(shown);
            }
        };
        return seen;
    }

    private PlayerAvatar Pawn(string name) => (PlayerAvatar)Match.Avatars[PeerOf(name)];

    // ---------------------------------------------------------------- mira e passi

    /// <summary>A <paramref name="distance"/> metri dal nemico, da una parte (senza, verso +Z).</summary>
    private Task Stand(float distance, Vector3? side = null) => WalkTo(DummyAt + ((side ?? Vector3.Back) * distance));

    /// <summary>Cammina fin lì a 4 m/s, meno di quanto l'ospite ammette, e dà il tempo che l'ospite lo sappia.</summary>
    private async Task WalkTo(Vector3 target)
    {
        var player = Play!.Player;
        while (player.GlobalPosition.DistanceTo(target) > 0.001f)
        {
            player.GlobalPosition = player.GlobalPosition.MoveToward(target, 4f / 60f);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        await Delay(0.3);
    }

    private void Look(Vector3 target)
    {
        var camera = Play!.GetNode<ThirdPersonCamera>("ThirdPersonCamera");
        for (var step = 0; step < 12; step++)
        {
            var from = camera.GlobalPosition - (camera.GlobalBasis.Z * camera.Distance);
            var to = target + (Vector3.Up * 0.85f) - from;
            camera.SetLook(Mathf.Atan2(-to.X, -to.Z), Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
            camera._Process(1);
        }
    }

    private async Task AimAt(Vector3 target)
    {
        Look(target);
        await NextFrame();
    }

    /// <summary>Se il colpo di adesso, deciso da questo PC come da soli, prende il nemico.</summary>
    private bool WouldHit() => Play!.Player.FaceAim() is { } aim && Enemy is { } enemy
        && TargetFinder.Find(Play.Player, aim, _main.Simulation!.Content.Abilities.Get(Strike).Targeting).Contains(enemy);

    private bool CrosshairOnEnemy(ThirdPersonCamera camera)
    {
        var collision = Play!.Dummy!.GetNode<CollisionShape3D>("Hurtbox/Collision");
        var capsule = (CapsuleShape3D)collision.Shape;
        var axis = Vector3.Up * ((capsule.Height / 2f) - capsule.Radius);
        var forward = -camera.GlobalBasis.Z;
        var from = camera.GlobalPosition + (forward * camera.Distance);
        var nearest = Geometry3D.GetClosestPointsBetweenSegments(from, from + (forward * camera.AimRange), collision.GlobalPosition - axis, collision.GlobalPosition + axis);
        return nearest[0].DistanceTo(nearest[1]) <= capsule.Radius - 0.02f;
    }

    private async Task<IReadOnlyList<Guid>> StrikeWhenReady(Vector3 target)
    {
        await WaitUntil(() => Own.Abilities.IsReady(Strike), 2);
        await AimAt(target);
        return Play!.PlayerCombat.Attack() is { IsSuccess: true } use ? [.. use.Value.Targets] : [];
    }

    private static AimDirection Towards(Vector3 from, Vector3 to) => new(Mathf.Atan2(from.X - to.X, from.Z - to.Z), 0f);

    // ---------------------------------------------------------------- lo stato

    private string Lives() => string.Join(' ', Fighters.All.Select(fighter => $"{fighter.Id:D}:{fighter.Health.Current}:{fighter.Health.Max}"));

    private CampaignCharacter? Character(string name) => _main.Campaign?.Characters.FirstOrDefault(character => character.Name == name);

    private Guid? IdOf(string name) => Character(name)?.CharacterId;

    private Combatant Fighter(string name) => Fighters.TryGet(IdOf(name) ?? Guid.Empty, out var fighter) ? fighter : throw new InvalidOperationException($"{name} non combatte");

    private CharacterProgress Progress(string name) => _main.Simulation!.State.Progression.ProgressOf(IdOf(name)!.Value);

    private int PeerOf(string name) => Match.Present.First(present => present.Name == name).Peer;

    private Vector3 Where(string name) => Match.PositionOf(PeerOf(name))!.Value;

    private int PotionCount => Mine.Slots.Where(pile => pile?.ItemId == Potion).Sum(pile => pile!.Quantity);

    private static int Potions(Campaign? campaign, string name) =>
        campaign?.Characters.FirstOrDefault(character => character.Name == name)?.Inventory.Where(stack => stack.Item.ItemId == Potion).Sum(stack => stack.Item.Quantity) ?? -1;

    private void Carry(params (ItemId Item, int Quantity)[] piles)
    {
        for (var slot = 0; slot < Mine.Slots.Count; slot++)
        {
            Mine.Set(slot, slot < piles.Length ? new ItemPile(Guid.NewGuid(), piles[slot].Item, piles[slot].Quantity) : null);
        }

        _main.SaveCampaign();
    }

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

    private static long UnixMsec() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private string StepPath(string name) => Path.Combine(_steps, name + ".txt");

    private void Step(string name, string content = "ok")
    {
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

    private void Log(string message) => GD.Print($"{Tag} {_role}: {message}");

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

    private async Task Delay(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
