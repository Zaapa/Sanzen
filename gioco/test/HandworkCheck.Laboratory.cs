using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Building;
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
/// Il lavoro a mano nel Laboratorio (SNZ-284, MINIGIOCO_ALCHIMISTA §3-§5), dalla scena principale coi dati veri, da soli, col Laboratorio
/// costruito su due lotti girati in versi opposti. A ogni postazione (mortaio, calderone, alambicco) chi lavora sta davanti al pezzo, e la
/// strada fra loro non passa dentro ciò che ferma. Nella lavorazione del Laboratorio i pulsanti dicono «Prepara» e «Prepara a mano». Un
/// giocatore finto, coi comandi veri, prepara la pozione grande di cura: al mortaio Lavora a ogni battito (l'anello, e le erbe nel mortaio);
/// al calderone Lavora per il fuoco e la mescolata in cerchio, prima coi tasti W D S A in giro e poi col mouse (che lì non gira lo sguardo),
/// col termometro e il quadrante, e il liquido che cambia colore con lo stadio; all'alambicco Lavora quando le gocce diventano limpide e
/// quando tornano torbide, poi tiene Lavora e lascia alla linea della boccetta. Ogni fase ha il suo avviso, mai l'invito; la camera resta in
/// prima persona senza scatti. L'esito dice le boccette, e la pozione è nel deposito del Laboratorio. Chi guarda un altro che prepara vede il
/// liquido del colore dello stadio.
/// </summary>
public static partial class HandworkCheck
{
    private const string LaboratoryWhere = "lavoro a mano nel Laboratorio";
    private static readonly StructureId Laboratory = new("laboratory");
    private static readonly ItemId Herb = new("healing_herb");
    private static readonly ItemId Potion = new("greater_healing_potion");
    private static readonly RecipeId PotionRecipe = new("greater_healing_potion");
    private static readonly HandworkStation[] LaboratoryStations = [HandworkStation.Mortar, HandworkStation.Cauldron, HandworkStation.Alembic];
    private static readonly HandworkStation[][] LaboratoryRounds = [[HandworkStation.Mortar, HandworkStation.Cauldron, HandworkStation.Alembic]];

    // I tasti della mescolata, nel giro: W D S A.
    private static readonly Key[] StirKeys = [Key.W, Key.D, Key.S, Key.A];

    public static async Task<List<string>> RunLaboratory(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, "Prova SNZ-284", "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(Guid.NewGuid(), new CampaignMember(memberId, "Prova"), "Prova", new RaceId("human"), new ClassId("warrior"), new JobId("alchemist"), new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        ShowEveryTutorial();
        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        main.ContinueCampaign(campaignId);
        await Frames(host, 2);
        if (main.Crafting is not { } screen || main.Inventory?.Carried is not { } carried || main.World.GetChild(0) is not TestPlay play || main.Handwork is not { } handwork)
        {
            failures.Add($"{LaboratoryWhere}: con «Continua» la scena non ha la lavorazione, il personaggio o il lavoro a mano");
            Stop(host, main);
            return failures;
        }

        try
        {
            var rules = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid);
            rules.Add(carried.Inventory, Herb, 6);
            var camp = play.GetNode<MatchSync>("Match").BaseCamp!;
            camp.Built.Replace([new BuiltStructure("18_38", Laboratory), new BuiltStructure("58_38", Laboratory)]);
            camp.TellAll();
            await Frames(host, 3);
            var level = play.Places!.Level!;
            if (HandworkStations.StructureAt(level, Laboratory, play.Player.GlobalPosition) is not { } structure)
            {
                failures.Add($"{LaboratoryWhere}: sul lotto 18_38 il Laboratorio costruito non ha il segno della struttura");
                return failures;
            }

            failures.AddRange(Stations(level, handwork, Laboratory, LaboratoryStations, LaboratoryRounds, 2));
            play.Player.PutBack(structure + new Vector3(0f, 0.1f, 1f));
            await Frames(host, 3);
            var invite = play.Places?.Invite;

            // Nel Laboratorio: «Prepara» e, accanto, «Prepara a mano».
            screen.Open(Laboratory);
            await Frames(host, 2);
            screen.Select(PotionRecipe);
            await Frames(host, 1);
            var button = screen.HandworkButton;
            if (!button.Visible || button.Disabled || button.GetParent() != screen.CraftButton.GetParent() || button.Text != "Prepara a mano" || screen.CraftButton.Text != "Prepara")
            {
                failures.Add($"{LaboratoryWhere}: per la pozione «{screen.CraftButton.Text}» e «{button.Text}», che si vede {button.Visible}, spento {button.Disabled}");
            }

            button.EmitSignal(BaseButton.SignalName.Pressed);
            await Until(host, () => handwork.IsWorking, 60);
            if (!handwork.IsWorking || handwork.Play is null)
            {
                failures.Add($"{LaboratoryWhere}: premuto «Prepara a mano» il lavoro non comincia (lavorazione aperta {screen.Visible}, «{screen.MessageLabel.Text}»)");
                return failures;
            }

            // SNZ-377: la spiegazione del Laboratorio (mortaio, calderone, alambicco), chiusa senza «Non mostrare più».
            failures.AddRange(await Tutorial(host, play, handwork, LaboratoryWhere, Laboratory.Value, TutorialKinds(content, PotionRecipe), false));

            failures.AddRange(await Brew(host, play, handwork, invite, content));

            // L'esito: le boccette, e la pozione nel deposito del Laboratorio.
            await Until(host, () => handwork.IsResultShown, 240);
            var made = screen.Work!.Stores!.Of(Laboratory)?.Slots.FirstOrDefault(pile => pile?.ItemId == Potion);
            var lines = handwork.ResultLines.Select(line => line.Text).ToList();
            if (!handwork.IsResultShown || made is null || !lines.Any(line => line.Contains("boccett", StringComparison.Ordinal))
                || !lines.Any(line => line.Contains("del Laboratorio", StringComparison.Ordinal)))
            {
                failures.Add($"{LaboratoryWhere}: l'esito dice «{handwork.ResultTitle.Text}» ({string.Join(" | ", lines)}), nel deposito {made?.ItemId} {made?.Grade}");
            }

            await Seconds(host, content.Parameters.Crafting.Handwork.ResultSeconds + 0.3);
            await Push(host, Act(true));
            await Push(host, Act(false));
            await Frames(host, 3);
            if (handwork.IsWorking || handwork.Tools is not null)
            {
                failures.Add($"{LaboratoryWhere}: chiuso l'esito, al lavoro {handwork.IsWorking}, attrezzi ancora {handwork.Tools is not null}");
            }

            failures.AddRange(await LaboratoryWatched(host, level, handwork, content));
        }
        finally
        {
            Stop(host, main);
        }

        return failures;
    }

    // Il giocatore finto, a ogni fotogramma, finché c'è l'esito.
    private static async Task<List<string>> Brew(Node host, TestPlay play, HandworkScreen handwork, InteractionInvite? invite, ContentDb content)
    {
        var failures = new List<string>();
        var numbers = content.Parameters.Crafting.Handwork;
        var camera = play.Camera;
        var level = play.Places!.Level!;
        var gauges = new HashSet<HandworkGaugeKind>();
        var phases = new HashSet<int>();
        var noticed = new HashSet<string>();
        var invites = new List<string>();
        var crossed = new List<string>();
        var jumps = new List<string>();
        var notFirst = new List<string>();
        var liquids = new HashSet<string>();
        var seen = new HashSet<string>();
        var hints = new HashSet<string>();
        var (lastAt, lastYaw, lastPitch, lastBody) = (camera.GlobalPosition, camera.LookYaw, camera.LookPitch, play.Player.GlobalPosition);
        var settled = false;
        var holding = false;
        var actTried = false;
        var stirLeast = double.MaxValue;
        var clock = 0.0;
        var lastDelta = 0.0;
        var keyed = 0;
        var keyRate = 0.0;
        var stirAngle = 0f;
        ulong? stirStart = null;
        var lookedInBrew = 0f;
        var mouseRate = 0.0;
        var walking = new WalkWatch(play, handwork, play.Player.Parameters!.MoveSpeed, LaboratoryWhere);
        var steps = new StepsWatch(handwork, LaboratoryWhere);
        var toolStill = new StillToolWatch(play.Player.Animator, LaboratoryWhere);
        var frames = 0;
        while (handwork.IsWorking && !handwork.IsResultShown && frames++ < 60 * 150)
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

            // Lo spostamento misurato può essere del fotogramma prima (a PC carico, uno lungo seguito da uno corto): vale il più lungo dei due.
            var span = Math.Max(delta, lastDelta);
            if (settled)
            {
                if (!camera.IsFirstPerson)
                {
                    notFirst.Add($"{work.Phase?.TypeName} {work.Moment}");
                }

                var moved = camera.GlobalPosition.DistanceTo(lastAt);
                var turned = Mathf.Max(Mathf.Abs(Mathf.AngleDifference(lastYaw, camera.LookYaw)), Mathf.Abs(lastPitch - camera.LookPitch));
                if (moved > JumpMeters + (8f * span) || turned > TurnRadians)
                {
                    jumps.Add($"{work.Phase?.TypeName} {(handwork.IsMoving ? "passaggio" : work.Moment.ToString())}: {moved:0.00} m, {turned:0.00} rad in {delta:0.000} s (prima {lastDelta:0.000}), corpo {play.Player.GlobalPosition.DistanceTo(lastBody):0.00} m");
                }
            }

            (lastAt, lastYaw, lastPitch, lastBody, lastDelta) = (camera.GlobalPosition, camera.LookYaw, camera.LookPitch, play.Player.GlobalPosition, delta);
            if (invite is { ShownRows: > 0 })
            {
                invites.Add($"«{invite.Label.Text}» in {work.Phase?.TypeName}");
            }

            if (handwork.IsMoving && Inside(level, play.Player.GlobalPosition) is { } box)
            {
                crossed.Add($"{work.Phase?.TypeName}: ({play.Player.GlobalPosition.X:0.00}; {play.Player.GlobalPosition.Z:0.00}) dentro {box}");
            }

            if (NoticeShown(handwork) is { } notice)
            {
                noticed.Add($"{work.Phase?.TypeName} {work.Coming}: {notice}");
            }

            if (!handwork.IsPlaying)
            {
                await Frames(host, 1);
                continue;
            }

            settled = settled || camera.IsFirstPerson;
            phases.Add(work.PhaseIndex);
            if (handwork.Gauge.IsVisibleInTree())
            {
                gauges.Add(handwork.Gauge.Kind);
            }

            if (handwork.HintLabel.Text.Length > 0)
            {
                hints.Add(handwork.HintLabel.Text);
            }

            if (handwork.Tools is { } tools)
            {
                if (tools.LiquidColor is { } liquid && work.Moment == HandworkMoment.Brew)
                {
                    liquids.Add(liquid.ToHtml(false));
                }

                foreach (var (role, node) in tools.PropNodes.Where(one => one.Node.IsVisibleInTree()))
                {
                    seen.Add($"{role}");
                }
            }

            switch (work.Moment)
            {
                case HandworkMoment.Beat when work.BeatLeft <= delta / 2 / numbers.Grind.BeatSeconds:
                    await Push(host, Act(true));
                    await Push(host, Act(false));
                    continue;
                case HandworkMoment.Brew:
                    // SNZ-377, un gesto solo: Lavora al calderone non fa niente, il fuoco si tiene da sé.
                    if (!actTried)
                    {
                        actTried = true;
                        var before = work.Heat;
                        await Push(host, Act(true));
                        await Push(host, Act(false));
                        if (work.Heat != before || work.HeatState != BellowsHeat.Right)
                        {
                            failures.Add($"{LaboratoryWhere}: al calderone Lavora cambia il fuoco ({before:0.00} → {work.Heat:0.00}, {work.HeatState})");
                        }
                    }

                    stirLeast = Math.Min(stirLeast, work.StirBand[0]);

                    // Prima coi tasti in giro (un tasto ogni due fotogrammi), poi col mouse in cerchio alla velocità giusta.
                    if (keyed < 8)
                    {
                        var key = StirKeys[keyed++ % 4];
                        await Push(host, new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
                        await Push(host, new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
                        keyRate = Math.Max(keyRate, work.StirRate);
                    }
                    else
                    {
                        // Il giro va col tempo vero del gioco (ogni comando spinto è un fotogramma): l'angolo dal tempo passato.
                        var speed = (work.StirBand[0] + work.StirBand[1]) / 2;
                        stirStart ??= Time.GetTicksUsec();
                        stirAngle = (float)(speed * Mathf.Tau * (Time.GetTicksUsec() - stirStart.Value) / 1e6);
                        var step = new Vector2(Mathf.Cos(stirAngle), Mathf.Sin(stirAngle)) * 20f;
                        await Push(host, new InputEventMouseMotion { Relative = step, ScreenRelative = step });
                        mouseRate = Math.Max(mouseRate, work.StirRate);
                    }

                    lookedInBrew = Mathf.Max(lookedInBrew, Mathf.Abs(handwork.Around.Yaw) + Mathf.Abs(handwork.Around.Pitch));
                    continue;
                case HandworkMoment.Drip when !work.IsBottled && work.Drops == DistillDrops.Heart:
                case HandworkMoment.Drip when work.IsBottled && work.Drops == DistillDrops.Tail:
                    await Push(host, Act(true));
                    await Push(host, Act(false));
                    continue;
                case HandworkMoment.Fill when !holding:
                    holding = true;
                    await Push(host, Act(true));
                    continue;
                case HandworkMoment.Fill when work.FillLevel >= (numbers.Distill.FillPerfect[0] + numbers.Distill.FillPerfect[1]) / 2:
                    holding = false;
                    await Push(host, Act(false));
                    continue;
            }

            await Frames(host, 1);
        }

        if (phases.Count != 3 || !gauges.SetEquals([HandworkGaugeKind.Ring, HandworkGaugeKind.Brew, HandworkGaugeKind.Distill]))
        {
            failures.Add($"{LaboratoryWhere}: giocate le fasi {string.Join(", ", phases.Order())} con gli indicatori {string.Join(", ", gauges)}; finito {handwork.IsResultShown}");
        }

        if (keyRate <= 0 || mouseRate < stirLeast * 0.8 || lookedInBrew > 0.001f)
        {
            failures.Add($"{LaboratoryWhere}: al calderone la mescolata coi tasti va a {keyRate:0.00} giri al secondo, col mouse a {mouseRate:0.00} (la fascia da {stirLeast:0.00}); lo sguardo si sposta di {Mathf.RadToDeg(lookedInBrew):0}°");
        }

        if (liquids.Count < 2)
        {
            failures.Add($"{LaboratoryWhere}: al calderone il liquido ha {liquids.Count} colori ({string.Join(", ", liquids)}), non uno per stadio");
        }

        string[] wanted = [nameof(HandworkPropRole.Leaves), nameof(HandworkPropRole.Liquid), nameof(HandworkPropRole.Steam), nameof(HandworkPropRole.Spout), nameof(HandworkPropRole.ClearDrops)];
        if (wanted.Except(seen).ToList() is { Count: > 0 } missing)
        {
            failures.Add($"{LaboratoryWhere}: dei modelli del lavoro non si vedono {string.Join(", ", missing)} (visti {string.Join(", ", seen)})");
        }

        if (!hints.Any(text => text.Contains("mouse in cerchio", StringComparison.Ordinal)))
        {
            failures.Add($"{LaboratoryWhere}: le indicazioni non dicono come mescolare: {string.Join(" | ", hints.Take(8))}");
        }

        var noticedMoments = noticed.Select(text => text.Split(':')[0]).ToHashSet();
        if (noticedMoments.Count < 4)
        {
            failures.Add($"{LaboratoryWhere}: gli avvisi sono {noticedMoments.Count} (mortaio, calderone, alambicco, boccetta): {string.Join(" | ", noticed.Take(6))}");
        }

        if (notFirst.Count > 0)
        {
            failures.Add($"{LaboratoryWhere}: non in prima persona in {notFirst.Count} fotogrammi ({string.Join(", ", notFirst.Distinct().Take(4))})");
        }

        if (jumps.Count > 0)
        {
            failures.Add($"{LaboratoryWhere}: la camera scatta in {jumps.Count} fotogrammi ({string.Join("; ", jumps.Take(4))})");
        }

        failures.AddRange(walking.Failures());
        failures.AddRange(steps.Failures());
        failures.AddRange(toolStill.Failures());
        if (crossed.Count > 0)
        {
            failures.Add($"{LaboratoryWhere}: fra due postazioni il corpo passa dentro ciò che ferma ({string.Join("; ", crossed.Distinct().Take(3))})");
        }

        if (invites.Count > 0)
        {
            failures.Add($"{LaboratoryWhere}: mentre si lavora si vede l'invito ({string.Join("; ", invites.Distinct().Take(3))})");
        }

        return failures;
    }

    // Chi guarda un altro che prepara (il peer 78): al calderone il liquido prende il colore dello stadio che arriva, e a lavoro chiuso sparisce.
    private static async Task<List<string>> LaboratoryWatched(Node host, LevelPlace level, HandworkScreen handwork, ContentDb content)
    {
        var failures = new List<string>();
        var work = new FakeWork { At = Laboratory };
        var watch = new HandworkWatch(work, content, _ => null, handwork.TakeTools);
        try
        {
            work.Turn = new HandworkTurn(78, PotionRecipe, false);
            work.Change(Laboratory);
            work.Stage(78, 1, "#2f8f5a");
            await Frames(host, 3);
            var tools = level.GetNodeOrNull<HandworkTools>($"{HandworkTools.NodeName}_78");
            var liquid = tools?.LiquidColor?.ToHtml(false);
            var steam = tools?.PropNodes.Any(one => one.Role == HandworkPropRole.Steam && one.Node.IsVisibleInTree()) == true;
            work.Turn = null;
            work.Change(Laboratory);
            await Frames(host, 3);
            var left = level.GetNodeOrNull<HandworkTools>($"{HandworkTools.NodeName}_78");
            if (tools is null || liquid != "2f8f5a" || !steam || (left is not null && !left.IsQueuedForDeletion()))
            {
                failures.Add($"{LaboratoryWhere}: chi guarda: attrezzi {tools is not null}, liquido {liquid ?? "nessuno"}, vapore {steam}, a lavoro chiuso attrezzi ancora {left is not null}");
            }
        }
        finally
        {
            watch.Stop();
        }

        return failures;
    }
}
