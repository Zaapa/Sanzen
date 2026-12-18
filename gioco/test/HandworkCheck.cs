using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Models;
using Sanzen.Core.Rules.Building;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Il lavoro a mano alla Fucina (SNZ-276), dalla scena principale coi dati veri, da soli (decide questo PC), con la Fucina costruita sul lotto
/// 18_38 del campo base. Nella lavorazione «Lavora a mano» sta accanto a «Lavora», solo per le ricette che lo hanno; premuto, la lavorazione
/// si chiude e si resta in prima persona per tutto il lavoro. Un giocatore finto, con gli eventi dei comandi veri (Lavora e i quattro segni),
/// attraversa le quattro fasi dell'elmo di ferro: fusione e colata al mantice, martellatura all'incudine, tempra alla vasca, ribattini al
/// banco. Fra una postazione e l'altra la camera si sposta senza scatti; in ogni fase si vede il suo indicatore, col simbolo del tasto (e,
/// usato il controller, quello del controller); mentre si gioca non si alloca a ogni fotogramma. Alla fine l'esito dice il prodotto col
/// grado, e il pezzo di quel grado è nel deposito; chiuso l'esito, il corpo e la camera tornano del giocatore. Poi «Smetti» prima della
/// colata (Esc, «Smetti» nella conferma) lascia i minerali nello zaino.
/// Dalla SNZ-334: la Fucina costruita su due lotti girati in versi opposti (18_38 a 270°, 58_38 a 90°), e a ogni postazione di tutte e due
/// chi lavora sta davanti al pezzo, dal lato da cui si lavora: non dentro qualcosa che ferma, niente fra lui e il pezzo, a una distanza da
/// braccia, rivolto al pezzo. Il giro si fa con la spada (fusione, martellatura, tempra, mola): durante la martellatura il martello
/// appoggiato sull'incudine non si vede, la mola gira mentre si affila, il mantice si schiaccia e il fuoco cresce nella fusione, l'acqua
/// ondeggia nella tempra; finito il lavoro il martello torna sull'incudine. Nell'incordatura dell'arco la corda va dal ricciolo alla mano.
/// E (SNZ-334, dopo la prova della persona): fra due postazioni il corpo gira attorno a ciò che ferma (la forgia, l'incudine, i muri), mai
/// attraverso, su tutte e due le Fucine; col mouse ci si guarda intorno entro i limiti, e alla fase dopo la vista torna sul pezzo; chi guarda
/// un altro che lavora vede gli stessi attrezzi muoversi, e a lavoro chiuso tutto torna.
/// E (SNZ-338, dopo la prova della persona): mentre si lavora non si vede nessun invito («Lavora: Fucina»), che torna alla fine; fra il
/// mantice e la colata c'è l'avviso, la vista va sul crogiolo, e un clic per la fiamma tenuto giù oltre la fine del mantice non versa:
/// la colata parte solo con una pressione nuova. All'inizio di ogni fase c'è l'avviso, e Lavora e i segni premuti subito non contano.
/// </summary>
public static partial class HandworkCheck
{
    private const string CampaignName = "Prova SNZ-276";
    private const string Where = "lavoro a mano";
    private static readonly StructureId Forge = new("forge");
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Helmet = new("iron_helmet");
    private static readonly RecipeId HelmetRecipe = new("iron_helmet");
    private static readonly ItemId Sword = new("forged_sword");
    private static readonly RecipeId SwordRecipe = new("forged_sword");
    private static readonly ItemId Bow = new("reinforced_bow");
    private const string Anvil = "incudine";

    // Fra due fotogrammi la camera non va oltre questo, in metri, più la corsa (8 m/s) per il tempo passato: oltre è uno scatto.
    private const float JumpMeters = 0.2f;

    // Né gira più di questo, in radianti, più la svolta più veloce dello sguardo per il tempo passato.
    private const float TurnRadians = 0.35f;

    // Alla fine dell'avviso della colata il crogiolo sta al più a tanti gradi da dove guarda la camera (SNZ-338: la vista sul crogiolo).
    private const float CrucibleDegreesMost = 20f;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", new RaceId("human"), new ClassId("warrior"), new JobId("blacksmith"), new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        ShowEveryTutorial();
        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        main.ContinueCampaign(campaignId);
        await Frames(host, 2);
        if (main.Crafting is not { } screen || main.Inventory?.Carried is not { } carried || main.World.GetChild(0) is not TestPlay play)
        {
            failures.Add($"{Where}: con «Continua» la scena non ha la schermata della lavorazione o il personaggio");
            Stop(host, main);
            return failures;
        }

        try
        {
            if (main.Handwork is not { } handwork)
            {
                failures.Add($"{Where}: la scena non ha il lavoro a mano (HandworkScreen)");
                return failures;
            }

            var rules = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid);
            var inventory = carried.Inventory;
            rules.Add(inventory, Ore, 6);
            // La Fucina sul lotto, con dentro le sue postazioni; il personaggio davanti alla forgia, dov'è la struttura.
            var camp = play.GetNode<MatchSync>("Match").BaseCamp!;
            camp.Built.Replace([new BuiltStructure("18_38", Forge), new BuiltStructure("58_38", Forge)]);
            camp.TellAll();
            await Frames(host, 3);
            var level = play.Places!.Level!;
            if (HandworkStations.StructureAt(level, Forge, play.Player.GlobalPosition) is not { } structure)
            {
                failures.Add($"{Where}: sul lotto 18_38 la Fucina costruita non ha il segno della struttura");
                return failures;
            }

            failures.AddRange(Stations(level, handwork, Forge, ForgeStations, ForgeRounds, 2));
            play.Player.PutBack(structure + new Vector3(0f, 0.1f, 1f));
            await Frames(host, 3);
            screen.Open(Forge);
            await Frames(host, 2);

            // «Lavora a mano» accanto a «Forgia», acceso per l'elmo che coi minerali si fa.
            screen.Select(HelmetRecipe);
            await Frames(host, 1);
            var button = screen.HandworkButton;
            // SNZ-284 (MINIGIOCO_FABBRO §2): il clic alla Fucina dice «Forgia».
            if (!button.Visible || button.Disabled || button.GetParent() != screen.CraftButton.GetParent() || button.Text != "Lavora a mano" || screen.CraftButton.Text != "Forgia")
            {
                failures.Add($"{Where}: per l'elmo «{screen.CraftButton.Text}» e «{button.Text}», che si vede {button.Visible}, spento {button.Disabled}, accanto {button.GetParent() == screen.CraftButton.GetParent()}");
            }

            screen.Close();

            // SNZ-338: a lavorazione chiusa, davanti alla Fucina, l'invito c'è («Lavora: Fucina»): la prova lo vede, e poi lo cerca nel lavoro.
            await Frames(host, 3);
            var invite = play.Places?.Invite;
            var invited = invite is { ShownRows: > 0 } ? invite.Label.Text : string.Empty;
            if (invited.Length == 0)
            {
                failures.Add($"{Where}: davanti alla Fucina, a lavorazione chiusa, non c'è l'invito (la prova non può guardare che sparisca nel lavoro)");
            }

            var basis = new AllocationProbe();
            host.AddChild(basis);
            await basis.Finished;
            var still = basis.Bytes / (double)(basis.Frames + basis.Steps);
            basis.QueueFree();
            screen.Open(Forge);
            await Frames(host, 2);
            screen.Select(SwordRecipe);
            await Frames(host, 1);
            button.EmitSignal(BaseButton.SignalName.Pressed);
            await Until(host, () => handwork.IsWorking, 60);
            if (!handwork.IsWorking || screen.Visible || !handwork.Visible || handwork.Play is null)
            {
                failures.Add($"{Where}: premuto «Lavora a mano» il lavoro non comincia (al lavoro {handwork.IsWorking}, lavorazione aperta {screen.Visible})");
                return failures;
            }

            // SNZ-377: la spiegazione della Fucina, con «Non mostrare più».
            failures.AddRange(await Tutorial(host, play, handwork, Where, Forge.Value, TutorialKinds(content, SwordRecipe), true));

            failures.AddRange(await PlayThrough(host, play, handwork, invite, still, content.Parameters.Crafting.Handwork.Quench.StrawSeconds, content.Parameters.Crafting.Handwork.Hammer.RingSeconds));
            var tools = handwork.Tools;

            // L'esito: il grado, e il pezzo di quel grado nel deposito; chiuso, si torna a giocare.
            await Until(host, () => handwork.IsResultShown, 240);
            var forge = screen.Work!.Stores!.Of(Forge)!;
            var made = forge.Slots.FirstOrDefault(pile => pile?.ItemId == Sword);
            var gradeName = made is null ? "?" : TranslationServer.Translate($"handwork.grade.{ItemGrades.Name(made.Grade)}").ToString();
            if (!handwork.IsResultShown || made is null || !handwork.ResultTitle.Text.Contains(gradeName, StringComparison.Ordinal)
                || !handwork.ResultTitle.Text.StartsWith("Spada forgiata", StringComparison.Ordinal) || handwork.ResultLines.Count < 3)
            {
                failures.Add($"{Where}: l'esito dice «{handwork.ResultTitle.Text}» ({string.Join(" | ", handwork.ResultLines.Select(line => line.Text))}), nel deposito {made?.ItemId} {made?.Grade}");
            }

            await Seconds(host, content.Parameters.Crafting.Handwork.ResultSeconds + 0.3);
            await Push(host, Act(true));
            await Push(host, Act(false));
            await Frames(host, 3);
            if (handwork.IsWorking || handwork.Visible || play.Player.WorkPose is not null || play.Camera.IsAtWork)
            {
                failures.Add($"{Where}: chiuso l'esito, al lavoro {handwork.IsWorking}, si vede {handwork.Visible}, corpo fermo {play.Player.WorkPose is not null}, camera al lavoro {play.Camera.IsAtWork}");
            }

            // Finito il lavoro l'invito torna, di nuovo davanti alla Fucina.
            play.Player.PutBack(structure + new Vector3(0f, 0.1f, 1f));
            await Frames(host, 3);
            if (invited.Length > 0 && invite is not { ShownRows: > 0 })
            {
                failures.Add($"{Where}: finito il lavoro l'invito «{invited}» non torna");
            }

            // Finito il lavoro le copie del luogo tornano: il martello è di nuovo sull'incudine.
            await Frames(host, 2);
            var hidden = level.Blocks().Where(block => block.Piece.Id.Value == Anvil)
                .Sum(block => Enumerable.Range(0, block.Multimesh.InstanceCount).Count(index => block.Multimesh.GetInstanceTransform(index).Basis.Determinant() == 0f));
            if (handwork.Tools is not null || hidden > 0 || (tools is not null && GodotObject.IsInstanceValid(tools) && tools.Copies.Any()))
            {
                failures.Add($"{Where}: finito il lavoro {hidden} incudini restano nascoste, gli attrezzi del lavoro ci sono ancora {handwork.Tools is not null}");
            }

            failures.AddRange(await BowString(host, play));
            failures.AddRange(await Watched(host, level, handwork, content));

            // «Smetti» prima della colata: i minerali restano.
            var ore = Count(inventory, Ore);
            screen.Open(Forge);
            await Frames(host, 2);
            screen.Select(HelmetRecipe);
            await Frames(host, 1);
            var again = $"«{screen.HandworkButton.Text}» si vede {screen.HandworkButton.Visible}, spento {screen.HandworkButton.Disabled}";
            screen.HandworkButton.EmitSignal(BaseButton.SignalName.Pressed);
            var tutorialAgain = false;
            await Until(host, () => (tutorialAgain |= handwork.IsTutorialShown) || handwork.IsPlaying, 1200);
            if (tutorialAgain)
            {
                failures.Add($"{Where}: con «Non mostrare più» spuntato la spiegazione della Fucina si vede ancora");
                await Push(host, Act(true));
                await Push(host, Act(false));
                await Until(host, () => handwork.IsPlaying, 1200);
            }

            await Push(host, Action(StopName, true));
            await Frames(host, 2);
            var asked = handwork.IsConfirming ? handwork.ConfirmLabel.Text : string.Empty;
            handwork.StopButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Until(host, () => handwork.IsResultShown, 60);
            if (asked.Length == 0 || !handwork.IsResultShown || Count(inventory, Ore) != ore || handwork.ResultTitle.Text != TranslationServer.Translate("handwork.stopped.before").ToString())
            {
                failures.Add($"{Where}: ({again}, «{screen.MessageLabel.Text}») «Smetti» prima della colata chiede «{asked}», dice «{handwork.ResultTitle.Text}», minerali {Count(inventory, Ore)} di {ore}");
            }
        }
        finally
        {
            Stop(host, main);
        }

        return failures;
    }

    private static readonly StringName ActName = "craft_act";
    private static readonly StringName StopName = "menu_toggle";
    private static readonly StringName[] SignNames = ["craft_up", "craft_right", "craft_down", "craft_left"];

    // Il giocatore finto, a ogni fotogramma, finché c'è l'esito: legge il lavoro e preme come farebbe chi gioca bene, coi comandi veri.
    private static async Task<List<string>> PlayThrough(Node host, TestPlay play, HandworkScreen handwork, InteractionInvite? invite, double still, double straw, double ringSeconds)
    {
        var failures = new List<string>();
        var camera = play.Camera;
        var phases = new HashSet<int>();
        var gauges = new HashSet<HandworkGaugeKind>();
        var notFirst = new List<string>();
        var jumps = new List<string>();
        var glyphs = new HashSet<string>();
        var (lastAt, lastYaw, lastPitch, lastBody) = (camera.GlobalPosition, camera.LookYaw, camera.LookPitch, play.Player.GlobalPosition);
        var settled = false;
        var holding = false;
        var lastBellows = -1.0;
        var usedPad = false;
        var watch = new ToolWatch();
        var crossed = new List<string>();
        var looked = (Done: false, Yaw: 0f, Pitch: 0f, Turned: 0f, Back: true);
        var lookPhase = -1;
        var level = play.Places!.Level!;
        var walking = new WalkWatch(play, handwork, play.Player.Parameters!.MoveSpeed, Where);
        var steps = new StepsWatch(handwork, Where);
        var (pourChecked, pourWhere) = (false, new List<string>());
        var toolStill = new StillToolWatch(play.Player.Animator, Where);
        // SNZ-338: gli inviti visti mentre si lavora; le fasi e la colata con l'avviso; i comandi premuti nel passaggio che hanno contato;
        // il clic del mantice tenuto oltre la sua fine, e quanto la vista è lontana dal crogiolo alla fine dell'avviso della colata.
        var invites = new List<string>();
        var noticed = new HashSet<string>();
        var counted = new List<string>();
        var (lastMoment, lastPhase) = (HandworkMoment.None, -1);
        var staleHold = false;
        float? crucibleDegrees = null;
        long? allocated = null;
        var frames = 0;
        var clock = 0.0;
        while (handwork.IsWorking && !handwork.IsResultShown && frames++ < 60 * 120)
        {
            var delta = host.GetProcessDeltaTime();
            clock += delta;
            if (handwork.Play is not { } work)
            {
                break;
            }

            walking.See();
            toolStill.See(work);
            if (handwork.IsPlaying)
            {
                steps.See(work);
            }

            // Dopo il primo arrivo (entrare in prima persona sfuma il corpo): la camera agli occhi, senza scatti fra un fotogramma e l'altro.
            if (settled)
            {
                if (!camera.IsFirstPerson)
                {
                    notFirst.Add($"{work.Phase?.TypeName} {work.Moment}");
                }

                var moved = camera.GlobalPosition.DistanceTo(lastAt);
                var turned = Mathf.Max(Mathf.Abs(Mathf.AngleDifference(lastYaw, camera.LookYaw)), Mathf.Abs(lastPitch - camera.LookPitch));
                if (moved > JumpMeters + (8f * delta) || turned > TurnRadians)
                {
                    jumps.Add($"{work.Phase?.TypeName} {(handwork.IsMoving ? "passaggio" : work.Moment.ToString())}: {moved:0.00} m, {turned:0.00} rad in {delta:0.000} s, corpo {play.Player.GlobalPosition.DistanceTo(lastBody):0.00} m");
                }
            }

            (lastAt, lastYaw, lastPitch, lastBody) = (camera.GlobalPosition, camera.LookYaw, camera.LookPitch, play.Player.GlobalPosition);

            if (invite is { ShownRows: > 0 })
            {
                invites.Add($"«{invite.Label.Text}» in {work.Phase?.TypeName} {(handwork.IsMoving ? "passaggio" : work.Moment.ToString())}");
            }

            // Fra due postazioni: mai dentro ciò che ferma.
            if (handwork.IsMoving && Inside(level, play.Player.GlobalPosition) is { } box)
            {
                crossed.Add($"{work.Phase?.TypeName}: ({play.Player.GlobalPosition.X:0.00}; {play.Player.GlobalPosition.Z:0.00}) dentro {box}");
            }

            // Alla fase dopo quella in cui ci si è guardati intorno, la vista è tornata sul pezzo.
            if (looked.Done && lookPhase >= 0 && work.PhaseIndex > lookPhase && handwork.IsPlaying)
            {
                looked.Back = handwork.Around.Yaw == 0f && handwork.Around.Pitch == 0f;
                lookPhase = -2;
            }

            if (handwork.IsPlaying)
            {
                // Una volta, nella martellatura: il mouse che si muove molto, a destra e in su, gira lo sguardo fino ai limiti.
                if (!looked.Done && work.Phase is HammerPhaseDef && settled)
                {
                    var before = camera.LookYaw;
                    await Push(host, new InputEventMouseMotion { Relative = new Vector2(4000f, -4000f), ScreenRelative = new Vector2(4000f, -4000f) });
                    await Frames(host, 1);
                    looked = (true, Mathf.RadToDeg(handwork.Around.Yaw), Mathf.RadToDeg(handwork.Around.Pitch), Mathf.RadToDeg(Mathf.AngleDifference(camera.LookYaw, before)), false);
                    lookPhase = work.PhaseIndex;
                    (lastAt, lastYaw, lastPitch, lastBody) = (camera.GlobalPosition, camera.LookYaw, camera.LookPitch, play.Player.GlobalPosition);
                    continue;
                }

                // SNZ-338, la fase che comincia: c'è l'avviso, e Lavora e un segno premuti subito non contano.
                if (work.PhaseIndex != lastPhase)
                {
                    lastPhase = work.PhaseIndex;
                    if (NoticeShown(handwork) is { } phaseNotice)
                    {
                        noticed.Add($"{work.Phase?.TypeName}: {phaseNotice}");
                    }

                    if (work.PhaseIndex > 0)
                    {
                        await Push(host, Act(true));
                        await Push(host, Act(false));
                        await Push(host, Action(SignNames[0], true));
                        await Push(host, Action(SignNames[0], false));
                        if (work.Done > 0 || work.LastHit is not null || work.IsHolding)
                        {
                            counted.Add($"{work.Phase?.TypeName}: {work.Done} gesti, l'ultimo {work.LastHit}");
                        }

                        (lastAt, lastYaw, lastPitch, lastBody) = (camera.GlobalPosition, camera.LookYaw, camera.LookPitch, play.Player.GlobalPosition);
                        lastMoment = work.Moment;
                        continue;
                    }
                }

                // SNZ-338, dal mantice alla colata: il clic per la fiamma arriva appena il mantice è finito, ed è tenuto giù.
                if (lastMoment == HandworkMoment.Bellows && work.Moment != HandworkMoment.Bellows && !staleHold)
                {
                    staleHold = true;
                    holding = false;
                    await Push(host, Act(true));
                    lastMoment = work.Moment;
                    continue;
                }

                if (staleHold)
                {
                    if (work.Moment == HandworkMoment.Pour)
                    {
                        if (work.IsHolding || work.PourLevel > 0)
                        {
                            counted.Add($"colata: il clic del mantice tenuto giù versa (stampo a {work.PourLevel:0.00})");
                        }

                        staleHold = false;
                        await Push(host, Act(false));
                        lastMoment = work.Moment;
                        continue;
                    }

                    if (NoticeShown(handwork) is { } pourNotice)
                    {
                        noticed.Add($"colata: {pourNotice}");
                        crucibleDegrees = CrucibleDegrees(play, camera);
                    }

                    lastMoment = work.Moment;
                    await Frames(host, 1);
                    continue;
                }

                lastMoment = work.Moment;
                watch.See(handwork, work, level);

                // SNZ-377, la persona: «non si capisce dove devo versare»: alla colata lo stampo acceso sta dove arriva il getto, e si vede.
                if (work.Moment == HandworkMoment.Pour)
                {
                    var body = HandworkBody.Attach(play.Player.GetNode<Node3D>("Body"));
                    var eye = host.GetViewport().GetCamera3D();
                    var mould = body.PourMould;
                    pourChecked = true;

                    // A colata ferma (il crogiolo inclinato, la clip finita) il getto cade dentro lo stampo.
                    var steady = work.IsHolding && play.Player.Animator.IsForgeDone;
                    var gap = new Vector2(mould.GlobalPosition.X - body.StreamEnd.X, mould.GlobalPosition.Z - body.StreamEnd.Z).Length();
                    if (!mould.IsVisibleInTree() || (steady && gap > 0.06f) || eye is null || !eye.IsPositionInFrustum(mould.GlobalPosition))
                    {
                        pourWhere.Add($"stampo visibile {mould.IsVisibleInTree()}, a {gap:0.00} m dal getto a colata ferma {steady}, inquadrato {eye?.IsPositionInFrustum(mould.GlobalPosition)}");
                    }
                }
                settled = settled || camera.IsFirstPerson;
                phases.Add(work.PhaseIndex);
                if (handwork.Gauge.IsVisibleInTree())
                {
                    gauges.Add(handwork.Gauge.Kind);
                }

                if (handwork.HintLabel.Text.Length > 0)
                {
                    glyphs.Add(handwork.HintLabel.Text);
                }

                // Il controller, una volta: da lì i simboli sono quelli del controller.
                if (!usedPad && work.Phase is HammerPhaseDef)
                {
                    usedPad = true;
                    await Push(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.LeftStick, Pressed = false });
                }

                // Mentre il pezzo si raffredda (nessun gesto, l'indicatore che cambia a ogni fotogramma): 120 fotogrammi senza allocare.
                if (allocated is null && work.Moment == HandworkMoment.Cool && work.CooledSeconds < 0.3)
                {
                    var probe = new AllocationProbe();
                    host.AddChild(probe);
                    await probe.Finished;
                    allocated = probe.Bytes / Math.Max(1, probe.Frames + probe.Steps);
                    probe.QueueFree();
                    (lastAt, lastYaw, lastPitch, lastBody) = (camera.GlobalPosition, camera.LookYaw, camera.LookPitch, play.Player.GlobalPosition);
                    // La scena principale ferma, senza lavoro, alloca già qualcosa a ogni fotogramma (misurato prima): il lavoro non ne aggiunge.
                    if (probe.Bytes > Math.Max(still, CameraCheck.MaxFrameBytes) * (probe.Frames + probe.Steps))
                    {
                        failures.Add($"{Where}: mentre il pezzo si raffredda si allocano {probe.Bytes} byte in {probe.Frames} fotogrammi e {probe.Steps} passi, più dei {still:0} a fotogramma della scena ferma");
                    }

                    continue;
                }

                switch (work.Moment)
                {
                    case HandworkMoment.Bellows when work.Heat < 0.58 && clock - lastBellows > 0.1:
                        lastBellows = clock;
                        await Push(host, Act(true));
                        await Push(host, Act(false));
                        continue;
                    case HandworkMoment.Pour when !holding:
                        holding = true;
                        await Push(host, Act(true));
                        continue;
                    case HandworkMoment.Pour when work.PourLevel >= 0.95:
                        holding = false;
                        await Push(host, Act(false));
                        continue;
                    case HandworkMoment.Ring when work.RingLeft <= delta / 2 / ringSeconds:
                        await Push(host, Act(true));
                        await Push(host, Act(false));
                        continue;
                    case HandworkMoment.Cool when !holding && work.CooledSeconds >= straw - (delta / 2):
                        holding = true;
                        await Push(host, Act(true));
                        continue;
                    case HandworkMoment.Prompt when work.Sign is { } sign:
                        await Push(host, Action(SignNames[(int)sign], true));
                        await Push(host, Action(SignNames[(int)sign], false));
                        continue;
                    case HandworkMoment.Rest or HandworkMoment.None when holding:
                        holding = false;
                        await Push(host, Act(false));
                        continue;
                }
            }

            await Frames(host, 1);
        }

        if (phases.Count != 4 || !gauges.SetEquals([HandworkGaugeKind.Heat, HandworkGaugeKind.Ring, HandworkGaugeKind.Quench, HandworkGaugeKind.Sign]))
        {
            failures.Add($"{Where}: giocate le fasi {string.Join(", ", phases.Order())} con gli indicatori {string.Join(", ", gauges)}; finito {handwork.IsResultShown}");
        }

        if (notFirst.Count > 0)
        {
            failures.Add($"{Where}: non in prima persona in {notFirst.Count} fotogrammi ({string.Join(", ", notFirst.Distinct().Take(4))})");
        }

        if (jumps.Count > 0)
        {
            failures.Add($"{Where}: la camera scatta in {jumps.Count} fotogrammi ({string.Join("; ", jumps.Take(4))})");
        }

        if (!glyphs.Any(text => text.Contains("Clic sinistro", StringComparison.Ordinal)) || !glyphs.Any(text => text.Contains("RT", StringComparison.Ordinal)))
        {
            failures.Add($"{Where}: le indicazioni non hanno il simbolo della tastiera e poi del controller: {string.Join(" | ", glyphs.Take(8))}");
        }

        if (allocated is null)
        {
            failures.Add($"{Where}: la tempra non è arrivata, e non si è misurato quanto si alloca");
        }

        failures.AddRange(watch.Failures());
        failures.AddRange(walking.Failures());
        failures.AddRange(steps.Failures());
        if (!pourChecked || pourWhere.Count > 0)
        {
            failures.Add($"{Where}: alla colata non si vede dove versare ({(pourChecked ? string.Join("; ", pourWhere.Distinct().Take(3)) : "colata non vista")})");
        }
        failures.AddRange(toolStill.Failures());
        if (crossed.Count > 0)
        {
            failures.Add($"{Where}: fra due postazioni il corpo passa dentro ciò che ferma in {crossed.Count} fotogrammi ({string.Join("; ", crossed.Distinct().Take(3))})");
        }

        if (invites.Count > 0)
        {
            failures.Add($"{Where}: mentre si lavora si vede l'invito in {invites.Count} fotogrammi ({string.Join("; ", invites.Distinct().Take(3))})");
        }

        var noticedPhases = noticed.Count(text => !text.StartsWith("colata:", StringComparison.Ordinal));
        if (noticedPhases < 4 || !noticed.Any(text => text.StartsWith("colata:", StringComparison.Ordinal)))
        {
            failures.Add($"{Where}: l'avviso si vede all'inizio di {noticedPhases} fasi su 4 e prima della colata {noticed.Any(text => text.StartsWith("colata:", StringComparison.Ordinal))} ({string.Join(" | ", noticed.Take(5))})");
        }

        if (counted.Count > 0)
        {
            failures.Add($"{Where}: nel passaggio fra due momenti un comando conta: {string.Join("; ", counted)}");
        }

        if (crucibleDegrees is not { } degrees || degrees > CrucibleDegreesMost)
        {
            failures.Add($"{Where}: alla fine dell'avviso della colata la vista è a {(crucibleDegrees is { } shown ? $"{shown:0}°" : "?")} dal crogiolo (al più {CrucibleDegreesMost}°)");
        }

        var limits = handwork.LookAroundDegrees;
        if (!looked.Done || Mathf.Abs(looked.Yaw - limits[0]) > 0.5f || Mathf.Abs(looked.Pitch - limits[1]) > 0.5f || looked.Turned < limits[0] - 25f || !looked.Back)
        {
            failures.Add($"{Where}: guardandosi intorno col mouse lo scarto è {looked.Yaw:0}° e {looked.Pitch:0}° (limiti {(limits.Length > 1 ? $"{limits[0]}° e {limits[1]}°" : "nessuno")}), la camera gira di {looked.Turned:0}°, alla fase dopo torna sul pezzo {looked.Back}");
        }

        return failures;
    }

    // L'avviso della schermata, se si vede: il suo testo.
    private static string? NoticeShown(HandworkScreen handwork) =>
        handwork.GetNodeOrNull<Control>("Notice") is { } notice && notice.IsVisibleInTree() && notice.GetNodeOrNull<Label>("Text") is { Text.Length: > 0 } text ? text.Text : null;

    // Quanti gradi ci sono fra dove guarda la camera e il crogiolo in mano.
    private static float? CrucibleDegrees(TestPlay play, ThirdPersonCamera camera)
    {
        if (play.Player.GetNodeOrNull<Node3D>("Body")?.FindChild("Crucible", true, false) is not Node3D crucible || !crucible.IsVisibleInTree())
        {
            return null;
        }

        var eye = camera.GetViewport().GetCamera3D();
        return eye is null ? null : Mathf.RadToDeg((-eye.GlobalBasis.Z).AngleTo(crucible.GlobalPosition - eye.GlobalPosition));
    }

    // La scatola che ferma in cui sta il corpo (all'altezza della vita), o null.
    private static string? Inside(LevelPlace level, Vector3 at)
    {
        var local = level.ToLocal(at);
        foreach (var box in level.Plan.Boxes)
        {
            if (box.Walk && box.Contains(local.X, local.Y + 0.5f, local.Z))
            {
                return $"({box.X0:0.00}…{box.X1:0.00}; {box.Z0:0.00}…{box.Z1:0.00})";
            }
        }

        return null;
    }

    // Chi guarda un altro che lavora (il peer 77, con un lavoro a mano finto della spada): gli attrezzi della Fucina si muovono, e a lavoro chiuso tornano.
    private static async Task<List<string>> Watched(Node host, LevelPlace level, HandworkScreen handwork, ContentDb content)
    {
        var failures = new List<string>();
        var work = new FakeWork();
        var watch = new HandworkWatch(work, content, _ => null, handwork.TakeTools);
        try
        {
            work.Turn = new HandworkTurn(77, SwordRecipe, false);
            work.Change(Forge);
            work.Gesture(77, HandworkGesture.Bellows);
            await Frames(host, 3);
            var tools = level.GetNodeOrNull<HandworkTools>($"{HandworkTools.NodeName}_77");
            var hidden = tools is not null && HammerHidden(tools, level).Length == 0;
            var fire = tools?.Fires.Max(one => one.Node.Transform.Basis.X.Length() / one.Still.Basis.X.Length()) ?? 1f;
            var wheel = tools?.Copies.FirstOrDefault(copy => copy.Part.Motion == HandworkPartMotion.Spin).Moving;
            var start = wheel?.Basis.GetRotationQuaternion() ?? Quaternion.Identity;
            work.Gesture(77, HandworkGesture.Sign);
            await Seconds(host, 0.5);
            var spun = wheel is null ? 0f : Mathf.RadToDeg(start.AngleTo(wheel.Basis.GetRotationQuaternion()));
            work.Turn = null;
            work.Change(Forge);
            await Frames(host, 3);
            var left = level.GetNodeOrNull<HandworkTools>($"{HandworkTools.NodeName}_77");
            var still = level.Blocks().Where(block => block.Piece.Id.Value == Anvil)
                .Sum(block => Enumerable.Range(0, block.Multimesh.InstanceCount).Count(index => block.Multimesh.GetInstanceTransform(index).Basis.Determinant() == 0f));
            if (tools is null || !hidden || fire < 1.02f || spun < 20f || (left is not null && !left.IsQueuedForDeletion()) || still > 0)
            {
                failures.Add($"{Where}: chi guarda: attrezzi {tools is not null}, martello nascosto {hidden}, fuoco {fire:0.00} volte, mola {spun:0}°, a lavoro chiuso attrezzi ancora {left is not null}, incudini nascoste {still}");
            }
        }
        finally
        {
            watch.Stop();
        }

        return failures;
    }

    // Il lavoro a mano di un altro, come lo vede questo PC.
    private sealed class FakeWork : IHandwork
    {
        public HandworkTurn? Turn { get; set; }

        public event Action<HandworkReply>? HandworkAnswered;

        public event Action<int, HandworkGesture, HandworkHit>? GestureSeen;

        public event Action<StructureId>? WorkChanged;

        public event Action<int, int, string>? StageSeen;

        // La struttura del lavoro: la Fucina, o (SNZ-284) il Laboratorio.
        public StructureId At { get; set; } = Forge;

        public void Change(StructureId structure) => WorkChanged?.Invoke(structure);

        public void Stage(int peer, int stage, string color) => StageSeen?.Invoke(peer, stage, color);

        public void Gesture(int peer, HandworkGesture gesture) => GestureSeen?.Invoke(peer, gesture, HandworkHit.Perfect);

        public void StartHandwork(RecipeId recipe) => HandworkAnswered?.Invoke(null!);

        public void Pour(HandworkPhaseReport first)
        {
        }

        public void FinishHandwork(IReadOnlyList<HandworkPhaseReport> rest)
        {
        }

        public void AbortHandwork()
        {
        }

        public void ShowGesture(HandworkGesture gesture, HandworkHit hit)
        {
        }

        public void ShowStage(int stage)
        {
        }

        public HandworkTurn? WorkAt(StructureId structure) => structure == At ? Turn : null;
    }

    // Le postazioni della Fucina e i giri fra loro (dal segno della struttura al mantice, poi incudine, vasca, mola; e incudine, banco).
    private static readonly HandworkStation[] ForgeStations = [HandworkStation.Forge, HandworkStation.Anvil, HandworkStation.Tub, HandworkStation.Grindstone, HandworkStation.Bench];
    private static readonly HandworkStation[][] ForgeRounds = [[HandworkStation.Forge, HandworkStation.Anvil, HandworkStation.Tub, HandworkStation.Grindstone], [HandworkStation.Anvil, HandworkStation.Bench]];

    // Le postazioni di ogni struttura del luogo (la Fucina, dalla SNZ-284 anche il Laboratorio): davanti al pezzo, dal lato da cui si lavora,
    // qualunque sia il giro dell'edificio; e le strade fra loro, nell'ordine dei giri (il primo dal segno della struttura), fuori da ciò che ferma.
    private static List<string> Stations(LevelPlace level, HandworkScreen handwork, StructureId kind, HandworkStation[] stations, HandworkStation[][] rounds, int least)
    {
        var failures = new List<string>();
        var markers = level.Plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Structure && marker.Id == kind.Value).ToList();
        if (markers.Count < least)
        {
            failures.Add($"{Where}: costruita su {least} lotti, nel luogo ci sono {markers.Count} strutture {kind}");
        }

        foreach (var marker in markers)
        {
            var structure = level.ToGlobal(new Vector3(marker.X + 0.5f, marker.Layer - 1f, marker.Z + 0.5f));
            foreach (var station in stations)
            {
                var where = $"{Where}, {kind} in ({marker.X}; {marker.Z}), postazione {station}";
                if (handwork.StationAt(level, structure, station) is not { } found)
                {
                    failures.Add($"{where}: non c'è");
                    continue;
                }

                var piece = found.Piece;
                var placed = LevelPlace.TransformOf(piece);
                var name = piece.Piece.Id.Value;
                // Un pezzo tondo (SNZ-284) si lavora dal lato dell'edificio: il punto non gira col pezzo.
                var round = handwork.FrontlessPieces.Split(',').Contains(name);
                var target = (round ? new Transform3D(HandworkStations.RoundBasis(piece), placed.Origin) : placed)
                    * (handwork.PieceTargets.TryGetValue(name, out var aim) ? aim : Vector3.Zero);
                var stand = level.ToLocal(found.At);
                // Un pezzo fatto da un modello (SNZ-284: il calderone) non ha la mesh: è suo ciò che ferma attorno alla sua origine.
                var own = PieceLook.Of(piece.Piece)?.Mesh is { } mesh
                    ? (placed * mesh.GetAabb()).Grow(0.05f)
                    : new Aabb(placed.Origin - new Vector3(0.05f, 0f, 0.05f), new Vector3(0.1f, 2f, 0.1f));

                // Non dentro qualcosa che ferma (un muro, un altro pezzo, il pezzo stesso), dalla caviglia alla testa.
                foreach (var box in level.Plan.Boxes.Where(box => box.Walk))
                {
                    var (x, z) = (Mathf.Clamp(stand.X, box.X0, box.X1), Mathf.Clamp(stand.Z, box.Z0, box.Z1));
                    if (box.Y1 > stand.Y + 0.2f && box.Y0 < stand.Y + 1.6f && new Vector2(stand.X - x, stand.Z - z).Length() < 0.05f)
                    {
                        failures.Add($"{where}: chi lavora sta in ({stand.X:0.00}; {stand.Z:0.00}), dentro una scatola che ferma ({box.X0:0.00}…{box.X1:0.00}; {box.Z0:0.00}…{box.Z1:0.00}), pezzo {name} in ({piece.X:0.00}; {piece.Z:0.00}) a {piece.Degrees}°");
                        break;
                    }
                }

                // Niente fra lui e il punto che lavora, se non il pezzo: né un muro né un altro arredo.
                for (var step = 0; step <= 20; step++)
                {
                    var at = new Vector3(stand.X, target.Y, stand.Z).Lerp(target, step / 20f * 0.9f);
                    if (level.Plan.Boxes.FirstOrDefault(box => box.Walk && box.Contains(at.X, at.Y, at.Z) && !own.Intersects(new Aabb(box.X0, box.Y0, box.Z0, box.X1 - box.X0, box.Y1 - box.Y0, box.Z1 - box.Z0))) is { Walk: true } between)
                    {
                        failures.Add($"{where}: fra chi lavora ({stand.X:0.00}; {stand.Z:0.00}) e il pezzo {name} c'è qualcosa che ferma ({between.X0:0.00}…{between.X1:0.00}; {between.Z0:0.00}…{between.Z1:0.00})");
                        break;
                    }
                }

                // A una distanza da braccia, rivolto al pezzo.
                var flat = new Vector2(target.X - stand.X, target.Z - stand.Z);
                var facing = new Vector2(-Mathf.Sin(found.Yaw), -Mathf.Cos(found.Yaw));
                var turned = level.GlobalTransform.Basis.Inverse() * new Vector3(facing.X, 0f, facing.Y);
                if (flat.Length() is < 0.3f or > 1.4f || Mathf.RadToDeg(new Vector2(turned.X, turned.Z).AngleTo(flat)) is > 10f or < -10f)
                {
                    failures.Add($"{where}: chi lavora sta a {flat.Length():0.00} m dal punto del pezzo {name}, girato di {Mathf.RadToDeg(new Vector2(turned.X, turned.Z).AngleTo(flat)):0}° dal pezzo");
                }
            }
        }

        // Le strade fra le postazioni, nell'ordine dei giri.
        foreach (var marker in markers)
        {
            var structure = level.ToGlobal(new Vector3(marker.X + 0.5f, marker.Layer - 1f, marker.Z + 0.5f));
            foreach (var round in rounds)
            {
                // SNZ-377: in fila nell'ordine del lavoro, a pochi passi.
                failures.AddRange(Legs(level, handwork, structure, round, $"{Where}, {kind} in ({marker.X}; {marker.Z})"));
                var first = round == rounds[0];
                var at = first ? structure + new Vector3(0f, 0f, 1f) : handwork.StationAt(level, structure, round[0])!.Value.At;
                for (var leg = first ? 0 : 1; leg < round.Length; leg++)
                {
                    var to = handwork.StationAt(level, structure, round[leg])!.Value.At;
                    var path = handwork.PathBetween(level, at, to);
                    for (var point = 1; point < path.Length; point++)
                    {
                        for (var step = 0; step <= 40; step++)
                        {
                            if (Inside(level, path[point - 1].Lerp(path[point], step / 40f)) is { } box)
                            {
                                failures.Add($"{Where}, {kind} in ({marker.X}; {marker.Z}): la strada verso {round[leg]} passa dentro ciò che ferma {box}");
                                step = 41;
                                point = path.Length;
                            }
                        }
                    }

                    at = to;
                }
            }
        }

        return failures;
    }

    // Il martello appoggiato sull'incudine della postazione non si vede: la copia del luogo è nascosta e al suo posto c'è l'incudine senza.
    private static string HammerHidden(HandworkTools tools, LevelPlace level)
    {
        var anvil = tools.Copies.Where(copy => copy.Placed.Piece.Id.Value == Anvil).Select(copy => (copy.Placed, copy.Still)).FirstOrDefault();
        if (anvil.Still is null)
        {
            return "all'incudine della postazione non c'è la copia senza il martello appoggiato";
        }

        var origin = LevelPlace.TransformOf(anvil.Placed).Origin;
        var shown = level.Blocks().Where(block => block.Piece.Id.Value == Anvil)
            .Any(block => Enumerable.Range(0, block.Multimesh.InstanceCount).Select(block.Multimesh.GetInstanceTransform).Any(at => at.Origin.IsEqualApprox(origin) && at.Basis.Determinant() != 0f));
        var top = Top(anvil.Still.Mesh);
        return shown || top > 0.95f || !anvil.Still.IsVisibleInTree()
            ? $"mentre si martella l'incudine del luogo si vede ancora {shown}, la copia arriva a {top:0.000} m (la tavola a 0,94), si vede {anvil.Still.IsVisibleInTree()}"
            : string.Empty;
    }

    // La quota più alta dei triangoli di una mesh.
    private static float Top(Mesh mesh)
    {
        var top = float.MinValue;
        for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
        {
            var arrays = mesh.SurfaceGetArrays(surface);
            var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            foreach (var index in arrays[(int)Mesh.ArrayType.Index].AsInt32Array())
            {
                top = Mathf.Max(top, vertices[index].Y);
            }
        }

        return top;
    }

    // La corda dell'arco nell'incordatura: si vede, va dal ricciolo alla mano destra e si tende con la mano.
    private static async Task<List<string>> BowString(Node host, TestPlay play)
    {
        var failures = new List<string>();
        var body = HandworkBody.Attach(play.Player.GetNode<Node3D>("Body"));
        body.Prepare(Bow);
        body.Show(HandworkPose.String, HandworkPiece.Straw, false);
        play.Player.Animator.PlayForge(CharacterMotion.ForgeString);
        var model = body.BowString.GetNodeOrNull<MeshInstance3D>("Mesh")?.GetAabb().Size.Z ?? 0f;
        var lengths = new List<float>();
        for (var frame = 0; frame < 40; frame++)
        {
            await Frames(host, 1);
            if (body.BowString.IsVisibleInTree())
            {
                lengths.Add(body.BowString.GlobalTransform.Basis.Z.Length() * model);
            }
        }

        body.Clear();
        play.Player.Animator.StopForge();
        if (lengths.Count == 0 || lengths.Max() is < 0.05f or > 1.5f || lengths.Max() - lengths.Min() < 0.005f)
        {
            failures.Add($"{Where}: nell'incordatura la corda si vede in {lengths.Count} fotogrammi su 40, lunga da {(lengths.Count > 0 ? lengths.Min() : 0f):0.000} a {(lengths.Count > 0 ? lengths.Max() : 0f):0.000} m");
        }

        return failures;
    }

    // Che cosa fanno gli attrezzi della Fucina mentre si gioca.
    private sealed class ToolWatch
    {
        private Basis? _wheel;
        private string? _hammer;
        private float _spun;
        private float _squash = 1f;
        private float _fire = 1f;
        private float _wave;

        public void See(HandworkScreen handwork, HandworkPlay work, LevelPlace level)
        {
            if (handwork.Tools is not { } tools)
            {
                return;
            }

            if (work.Phase is HammerPhaseDef)
            {
                _hammer ??= HammerHidden(tools, level);
            }

            foreach (var (_, part, _, moving) in tools.Copies)
            {
                if (moving is null)
                {
                    continue;
                }

                switch (part.Motion)
                {
                    case HandworkPartMotion.Spin when work.Pose == HandworkPose.Grind:
                        _spun += _wheel is { } before ? before.GetRotationQuaternion().AngleTo(moving.Basis.GetRotationQuaternion()) : 0f;
                        _wheel = moving.Basis;
                        break;
                    case HandworkPartMotion.Pump when work.Pose == HandworkPose.Bellows:
                        _squash = Mathf.Min(_squash, moving.Basis.Y.Length());
                        break;
                    case HandworkPartMotion.Ripple when work.Pose == HandworkPose.Quench:
                        _wave = Mathf.Max(_wave, moving.Position.DistanceTo(part.Pivot));
                        break;
                }
            }

            if (work.Pose == HandworkPose.Bellows)
            {
                foreach (var (node, still) in tools.Fires)
                {
                    _fire = Mathf.Max(_fire, node.Transform.Basis.X.Length() / still.Basis.X.Length());
                }
            }
        }

        public IEnumerable<string> Failures()
        {
            if (_hammer is null or { Length: > 0 })
            {
                yield return $"{Where}: {_hammer ?? "la martellatura non è arrivata con gli attrezzi della Fucina"}";
            }

            if (_spun < 1f)
            {
                yield return $"{Where}: mentre si affila la mola gira di {Mathf.RadToDeg(_spun):0}°";
            }

            if (_squash > 0.95f || _fire < 1.05f)
            {
                yield return $"{Where}: nella fusione il mantice si schiaccia fino a {_squash:0.00} e il fuoco cresce fino a {_fire:0.00} volte";
            }

            if (_wave < 0.002f)
            {
                yield return $"{Where}: nella tempra l'acqua si muove di {_wave:0.000} m";
            }
        }
    }

    private static InputEventAction Act(bool pressed) => Action(ActName, pressed);

    private static InputEventAction Action(StringName name, bool pressed) => new() { Action = name, Pressed = pressed };

    private static async Task Push(Node host, InputEvent @event)
    {
        _pushed++;
        host.GetViewport().PushInput(@event);
        await Frames(host, 1);
    }

    private static int Count(CharacterInventory container, ItemId item) => container.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity);

    private static async Task Until(Node host, Func<bool> done, int frames)
    {
        for (var i = 0; i < frames && !done(); i++)
        {
            await Frames(host, 1);
        }
    }

    private static async Task Seconds(Node host, double seconds)
    {
        for (var passed = 0.0; passed < seconds; passed += host.GetProcessDeltaTime())
        {
            await Frames(host, 1);
        }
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
