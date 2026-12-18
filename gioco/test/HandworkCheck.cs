using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Building;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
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
/// </summary>
public static class HandworkCheck
{
    private const string CampaignName = "Prova SNZ-276";
    private const string Where = "lavoro a mano";
    private static readonly StructureId Forge = new("forge");
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Helmet = new("iron_helmet");
    private static readonly RecipeId HelmetRecipe = new("iron_helmet");

    // Fra due fotogrammi la camera non va oltre questo, in metri, più la corsa (8 m/s) per il tempo passato: oltre è uno scatto.
    private const float JumpMeters = 0.2f;

    // Né gira più di questo, in radianti, più la svolta più veloce dello sguardo per il tempo passato.
    private const float TurnRadians = 0.35f;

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
            camp.Built.Replace([new BuiltStructure("18_38", Forge)]);
            camp.TellAll();
            await Frames(host, 3);
            var level = play.Places!.Level!;
            if (HandworkStations.StructureAt(level, Forge, play.Player.GlobalPosition) is not { } structure)
            {
                failures.Add($"{Where}: sul lotto 18_38 la Fucina costruita non ha il segno della struttura");
                return failures;
            }

            play.Player.PutBack(structure + new Vector3(0f, 0.1f, 1f));
            await Frames(host, 3);
            screen.Open(Forge);
            await Frames(host, 2);

            // «Lavora a mano» accanto a «Lavora», acceso per l'elmo che coi minerali si fa.
            screen.Select(HelmetRecipe);
            await Frames(host, 1);
            var button = screen.HandworkButton;
            if (!button.Visible || button.Disabled || button.GetParent() != screen.CraftButton.GetParent() || button.Text != "Lavora a mano")
            {
                failures.Add($"{Where}: per l'elmo «{button.Text}» si vede {button.Visible}, spento {button.Disabled}, accanto a «Lavora» {button.GetParent() == screen.CraftButton.GetParent()}");
            }

            screen.Close();
            var basis = new AllocationProbe();
            host.AddChild(basis);
            await basis.Finished;
            var still = basis.Bytes / (double)(basis.Frames + basis.Steps);
            basis.QueueFree();
            screen.Open(Forge);
            await Frames(host, 2);
            screen.Select(HelmetRecipe);
            await Frames(host, 1);
            button.EmitSignal(BaseButton.SignalName.Pressed);
            await Until(host, () => handwork.IsWorking, 60);
            if (!handwork.IsWorking || screen.Visible || !handwork.Visible || handwork.Play is null)
            {
                failures.Add($"{Where}: premuto «Lavora a mano» il lavoro non comincia (al lavoro {handwork.IsWorking}, lavorazione aperta {screen.Visible})");
                return failures;
            }

            failures.AddRange(await PlayThrough(host, play, handwork, still, content.Parameters.Crafting.Handwork.Quench.StrawSeconds, content.Parameters.Crafting.Handwork.Hammer.RingSeconds));

            // L'esito: il grado, e il pezzo di quel grado nel deposito; chiuso, si torna a giocare.
            await Until(host, () => handwork.IsResultShown, 240);
            var forge = screen.Work!.Stores!.Of(Forge)!;
            var made = forge.Slots.FirstOrDefault(pile => pile?.ItemId == Helmet);
            var gradeName = made is null ? "?" : TranslationServer.Translate($"handwork.grade.{ItemGrades.Name(made.Grade)}").ToString();
            if (!handwork.IsResultShown || made is null || !handwork.ResultTitle.Text.Contains(gradeName, StringComparison.Ordinal)
                || !handwork.ResultTitle.Text.StartsWith("Elmo di ferro", StringComparison.Ordinal) || handwork.ResultLines.Count < 3)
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

            // «Smetti» prima della colata: i minerali restano.
            var ore = Count(inventory, Ore);
            screen.Open(Forge);
            await Frames(host, 2);
            screen.Select(HelmetRecipe);
            await Frames(host, 1);
            var again = $"«{screen.HandworkButton.Text}» si vede {screen.HandworkButton.Visible}, spento {screen.HandworkButton.Disabled}";
            screen.HandworkButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Until(host, () => handwork.IsPlaying, 1200);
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
    private static async Task<List<string>> PlayThrough(Node host, TestPlay play, HandworkScreen handwork, double still, double straw, double ringSeconds)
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
            if (handwork.IsPlaying)
            {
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

        return failures;
    }

    private static InputEventAction Act(bool pressed) => Action(ActName, pressed);

    private static InputEventAction Action(StringName name, bool pressed) => new() { Action = name, Pressed = pressed };

    private static async Task Push(Node host, InputEvent @event)
    {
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
