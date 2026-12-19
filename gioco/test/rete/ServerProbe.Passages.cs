using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Levels;
using Sanzen.Core.Net.Protocol;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;
using Foe = Sanzen.Gameplay.Enemies.Enemy;

namespace Sanzen.Tests.Net;

/// <summary>
/// SNZ-400, il modo <c>passaggi</c> (<c>strumenti/test-server -Solo passaggi</c>): sul server dedicato, che non ha un personaggio, i passaggi del
/// dungeon li usa un client, chiedendoli al server. <c>aldo</c> va al piano 1 con la console (la città è lontana dal campo base), prova la discesa da
/// lontano (il server non la usa), poi esce dall'ingresso all'altare della città, entra dal portale nel piano 1, cammina fino alla discesa e scende al
/// piano 2. <c>bruna</c> non fa niente: il server la porta ogni volta col gruppo. Poi (SNZ-405) bruna non va più dove il server la porta, e il
/// server, che prima scarta l'uscita chiesta da aldo, la usa lo stesso passato il tetto <c>relay.gatherSeconds</c> (<see cref="PastTheCap"/>).
/// <para>SNZ-350: tutti e due nascono con la classe di partenza e senza armi; portati al piano 1 dalla console ricevono l'arma di base della classe.
/// All'altare bruna sceglie di nuovo la sua classe (corpo a corpo) e aldo, col portale, la scelta della classe: un'altra, a distanza, e «Entra». Decide
/// il server; nel piano 1 ognuno ha la sua classe con l'arma di base adatta, e vede l'altro con la sua.</para>
/// <para>SNZ-409: all'altare bruna sceglie prima la classe a distanza, che diventa la sua proposta. Quando aldo usa il portale il server non porta
/// subito il gruppo: apre la chiamata all'altare, aldo vede «in attesa di» bruna e resta in città, e a bruna si apre da sé la scelta, dove dopo un poco
/// sceglie l'altra classe, corpo a corpo. Solo allora il server porta tutti al piano 1, ognuno con la sua classe.</para>
/// </summary>
public partial class ServerProbe
{
    private const double PassageWaitSec = 60;
    private const float WithGroup = 8f;
    private const float Interaction = 3f;

    // Quanto vicino al posto della discesa si ferma chi cammina, in pianta: la discesa è un pozzo, e oltre si cade.
    private const float StopBeforeDescent = 1.6f;

    private async Task Passages()
    {
        var first = _role == "aldo";
        var other = _options.Require("other");
        await Enter(_options.Require("character"), true);
        if (Play?.Play is null)
        {
            return;
        }

        Step($"{_role}-dentro-passaggi");
        await WaitStep($"{other}-dentro-passaggi");
        var trial = Play.GetNode<LevelTrial>("LevelTrial");
        var floors = trial.Floors?.Floors;
        var city = trial.Floors?.Biome?.ExitTo;
        Check(floors is not null && city is not null && Play.Places?.Map.AltarOf(city) is not null, $"il dungeon c'è, con l'uscita verso l'altare di {city}");
        if (floors is null || city is null)
        {
            return;
        }

        var (one, two) = (floors.PlaceOf(1), floors.PlaceOf(2));
        if (!first)
        {
            await Follows("aldo-piano-1-console", () => trial.Level?.Plan.Level.Name == one, $"nel piano {one}, dalla console");
            await CheckArmed("portata al piano 1 dalla console");
            await Follows("aldo-altare", () => Play.Places?.Current?.Name == city && trial.Shown is null, $"all'altare di {city}");
            await ChooseRunClass(Ranged());
            Step("bruna-classe");
            await ChooseAtTheCall(trial, one, Ranged(), Melee());
            await Follows("aldo-piano-1", () => trial.Level?.Plan.Level.Name == one, $"nel piano {one}, dal portale");
            await RunClassesInFloor(Melee(), Ranged());
            await Follows("aldo-piano-2", () => trial.Level?.Plan.Level.Name == two, $"nel piano {two}, dalla discesa");

            // SNZ-405: da qui bruna non va più dove l'ospite porta il gruppo, e non glielo dice mai, come un client il cui Follow fallisce.
            Match.GatherHandler = (place, _) => Log($"l'ospite porta il gruppo in {place}, e bruna non ci va");
            Step($"{_role}-fatto-passaggi");
            await WaitStep("aldo-fatto-tetto");
            return;
        }

        // Al piano 1 con la console: il modo più corto di arrivare a un passaggio, perché il portale della città è lontano dal campo base.
        var asked = await Command("piano 1");
        var onOne = await WaitUntil(() => OnFloor(trial, one), PassageWaitSec);
        Check(asked is { Done: true } && onOne, $"la console porta al piano {one}: in {trial.Level?.Plan.Level.Name} a {At(Play.Player.GlobalPosition)}");
        Step("aldo-piano-1-console");
        await WaitStep("bruna-piano-1-console");
        await CheckArmed("al piano 1 dalla console");

        // La discesa si vede anche qui, ma da lontano il server non la usa.
        var descent = SpotOf(trial, LevelMarkerKind.Portal);
        Check(descent is not null && descent.Offered?.Invoke() != false, $"nel piano {one} un client ha la discesa da usare ({descent?.Invitation()})");
        if (descent is null)
        {
            return;
        }

        var far = Body().DistanceTo(descent.Center);
        descent.Use();
        await Delay(3);
        Check(far > Interaction && trial.Level?.Plan.Level.Name == one, string.Create(CultureInfo.InvariantCulture, $"da {far:0.0} m dalla discesa il server non porta nessuno al piano dopo: in {trial.Level?.Plan.Level.Name}"));

        // L'uscita dell'ingresso: è dove si arriva, accanto. Porta tutti all'altare della città.
        var exit = SpotOf(trial, LevelMarkerKind.Start);
        Check(exit is not null && exit.Offered?.Invoke() != false && Body().DistanceTo(exit.Center) <= Interaction,
            string.Create(CultureInfo.InvariantCulture, $"accanto all'ingresso un client ha l'uscita «{exit?.Invitation()}», a {(exit is null ? float.NaN : Body().DistanceTo(exit.Center)):0.0} m"));
        if (exit is null)
        {
            return;
        }

        exit.Use();
        var altar = Play.Places!.Map.AltarOf(city)!.Value;
        var front = Play.Places.Map.PointOf(altar.Place, altar.At);
        var portalAt = new Vector3(front.X, front.Y, front.Z);
        var atAltar = await WaitUntil(() => Play.Places.Current?.Name == city && Play.Places.Level is { Visible: true } && trial.Shown is null
            && Play.Player.GlobalPosition.DistanceTo(portalAt) < Interaction && !Play.Player.IsAirborne, PassageWaitSec);
        Check(atAltar, $"dall'uscita il server porta all'altare di {city}: in {Play.Places.Current?.Name} a {At(Play.Player.GlobalPosition)}, il portale in {At(portalAt)}");
        Step("aldo-altare");
        await WaitStep("bruna-altare");
        await WaitStep("bruna-classe");

        // Il portale della città: lo usa il client, e il server porta tutti al piano 1.
        await Delay(0.5);
        var portal = Play.Places.Invite?.Spots.FirstOrDefault(spot => spot.Marker?.Kind == LevelMarkerKind.Portal);
        var enter = TranslationServer.Translate(LevelTrial.EnterDungeonKey).ToString();
        Check(portal is not null && portal.Offered?.Invoke() != false && portal.Invitation() == enter && Body().DistanceTo(portal.Center) <= Interaction,
            string.Create(CultureInfo.InvariantCulture, $"davanti al portale un client ha l'invito «{portal?.Invitation()}» ({enter}), a {(portal is null ? float.NaN : Body().DistanceTo(portal.Center)):0.0} m"));
        if (portal is null)
        {
            return;
        }

        // SNZ-350: il portale apre la scelta della classe; aldo sceglie l'altra classe, a distanza, ed entra. Con la scelta accettata la schermata
        // chiede il portale; subito dopo un'altra richiesta, come un doppio E: il server usa il portale una volta sola e scarta l'altra (lo conta
        // test-server nel suo registro).
        portal.Use();
        var screen = _main.RunClass;
        var opened = await WaitUntil(() => screen is { Visible: true }, PassageWaitSec);
        Check(opened && screen!.Proposed == Melee().Id && screen.Classes.Contains(Ranged().Id),
            $"il portale apre la scelta della classe: {(screen is null ? "nessuna" : string.Join(", ", screen.Classes.Select(each => each.Value)))}, proposta {screen?.Proposed?.Value}");
        if (!opened || screen!.PickButtonOf(Ranged().Id) is not { } pick)
        {
            return;
        }

        pick.ButtonPressed = true;
        screen.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        var accepted = await WaitUntil(() => !screen.Visible, PassageWaitSec);
        Match.RequestPassage(Passage.Portal);
        Check(accepted && Play.Play.Carried!.CharacterClass.Id == Ranged().Id, $"il server accetta la classe {Ranged().Id.Value}: la scelta si chiude e aldo gioca da {Play.Play.Carried!.CharacterClass.Id.Value}");

        // SNZ-409: il server aspetta che bruna scelga; intanto aldo resta in città e vede chi si aspetta.
        var awaited = _options.Require("other-character");
        var waiting = await WaitUntil(() => _main.AltarWait is { Visible: true } label && label.Text.Contains(awaited, StringComparison.Ordinal), PassageWaitSec);
        Check(waiting && Play.Places.Current?.Name == city,
            $"il server aspetta la classe di {awaited}: aldo in {Play.Places.Current?.Name}, a schermo «{_main.AltarWait?.Text}»");
        onOne = await WaitUntil(() => OnFloor(trial, one) && Play.Places.Current is null, PassageWaitSec);
        Check(onOne, $"dal portale il server porta al piano {one}: in {trial.Level?.Plan.Level.Name} a {At(Play.Player.GlobalPosition)}");
        Step("aldo-piano-1");
        await RunClassesInFloor(Ranged(), Melee());
        await WaitStep("bruna-piano-1");

        // Fino alla discesa a piedi, e giù al piano 2.
        descent = SpotOf(trial, LevelMarkerKind.Portal);
        if (descent is null)
        {
            Check(false, "nel piano 1 aperto dal portale c'è la discesa");
            return;
        }

        var reached = await WalkNear(trial, descent.GlobalPosition, StopBeforeDescent);
        var near = Body().DistanceTo(descent.Center);
        Check(reached && near <= Interaction, string.Create(CultureInfo.InvariantCulture, $"cammina fino alla discesa: a {near:0.0} m, in {At(Play.Player.GlobalPosition)}"));
        descent.Use();
        var onTwo = await WaitUntil(() => OnFloor(trial, two), PassageWaitSec);
        Check(onTwo, $"dalla discesa il server porta al piano {two}: in {trial.Level?.Plan.Level.Name} a {At(Play.Player.GlobalPosition)}");
        Step("aldo-piano-2");
        await WaitStep("bruna-fatto-passaggi");
        await Delay(0.5);
        await PastTheCap(trial, one, city);
        Step("aldo-fatto-tetto");
    }

    // SNZ-405: bruna non arriva più al suo posto. La console porta tutti al piano 1; l'uscita accanto all'ingresso, chiesta subito, il server la scarta
    // (il gruppo non è arrivato), ma passato il tetto di relay.gatherSeconds la usa lo stesso: un portato che non arriva non chiude i passaggi.
    private async Task PastTheCap(LevelTrial trial, string one, string city)
    {
        var asked = await Command("piano 1");
        var onOne = await WaitUntil(() => OnFloor(trial, one), PassageWaitSec);
        Check(asked is { Done: true } && onOne, $"con bruna che non arriva, la console porta al piano {one}: in {trial.Level?.Plan.Level.Name}");
        var exit = SpotOf(trial, LevelMarkerKind.Start);
        if (!onOne || exit is null)
        {
            Check(exit is not null, $"nel piano {one} c'è l'uscita dell'ingresso");
            return;
        }

        var began = Time.GetTicksMsec();
        exit.Use();
        await Delay(2);
        Check(trial.Level?.Plan.Level.Name == one && Play!.Places?.Current?.Name != city, "subito dopo, il server non usa l'uscita: il gruppo non è ancora arrivato");
        var left = false;
        while (!left && (Time.GetTicksMsec() - began) / 1000.0 < PassageWaitSec)
        {
            exit.Use();
            left = await WaitUntil(() => Play!.Places?.Current?.Name == city, 2);
        }

        var seconds = (Time.GetTicksMsec() - began) / 1000.0;
        Check(left, string.Create(CultureInfo.InvariantCulture, $"bruna non è mai arrivata, e dopo {seconds:0.0} s il server usa lo stesso l'uscita: in {Play!.Places?.Current?.Name}"));
    }

    // SNZ-350: le classi base del gioco, una corpo a corpo e una a distanza, dai dati.
    private Sanzen.Core.Data.Definitions.ClassDef Melee() =>
        _main.Simulation!.Content.Classes.All.First(each => each.Parent is null && CombatCheck.IsMelee(_main.Simulation.Content, each));

    private Sanzen.Core.Data.Definitions.ClassDef Ranged() =>
        _main.Simulation!.Content.Classes.All.First(each => each.Parent is null && !each.Tags.Intersect(Melee().Tags).Any());

    // Il personaggio di questo client ha addosso un'arma adatta alla sua classe: la riceve entrando nel dungeon, al passo dopo l'arrivo.
    private async Task CheckArmed(string when)
    {
        var carried = Play!.Play!.Carried!;
        bool Fits() => carried.Equipment.Weapon?.ItemId is { } id && _main.Simulation!.Content.Items.Get(id).ClassTags.Intersect(carried.CharacterClass.Tags).Any();
        var fits = await WaitUntil(Fits, PassageWaitSec);
        Check(fits, $"{_role} {when} ha un'arma adatta alla sua classe {carried.CharacterClass.Id.Value}: {carried.Equipment.Weapon?.ItemId.Value ?? "nessuna"}");
    }

    // All'altare questo client sceglie la classe della run, e il server risponde di sì.
    private async Task ChooseRunClass(Sanzen.Core.Data.Definitions.ClassDef wanted)
    {
        RunClassAnswer? answer = null;
        void OnAnswer(RunClassAnswer received) => answer = received;
        Match.Classes!.RunClassAnswered += OnAnswer;
        Match.Classes.RequestRunClass(wanted.Id);
        var answered = await WaitUntil(() => answer is not null, PassageWaitSec);
        Match.Classes.RunClassAnswered -= OnAnswer;
        Check(answered && answer!.Code is null && Play!.Play!.Carried!.CharacterClass.Id == wanted.Id,
            $"{_role} sceglie la classe {wanted.Id.Value} e il server dice {(answer is null ? "niente" : answer.Code ?? "sì")}");
    }

    // SNZ-409: aldo ha usato il portale. A bruna si apre da sé la scelta, con la sua ultima classe proposta; finché non sceglie il gruppo resta in
    // città. Poi sceglie l'altra classe, e il server porta tutti.
    private async Task ChooseAtTheCall(LevelTrial trial, string one, Sanzen.Core.Data.Definitions.ClassDef last, Sanzen.Core.Data.Definitions.ClassDef wanted)
    {
        var screen = _main.RunClass;
        var opened = await WaitUntil(() => screen is { Visible: true }, PassageWaitSec);
        Check(opened && screen!.Proposed == last.Id && _main.AltarWait is { Visible: true },
            $"aldo usa il portale e a {_role} si apre la scelta della classe: proposta {screen?.Proposed?.Value} (attesa {last.Id.Value}), a schermo «{_main.AltarWait?.Text}»");
        if (!opened || screen!.PickButtonOf(wanted.Id) is not { } pick)
        {
            return;
        }

        await Delay(2);
        Check(trial.Level?.Plan.Level.Name != one, $"finché {_role} non sceglie il server non porta il gruppo: in {trial.Level?.Plan.Level.Name ?? Play!.Places?.Current?.Name}");
        pick.ButtonPressed = true;
        screen.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        var accepted = await WaitUntil(() => !screen.Visible, PassageWaitSec);
        Check(accepted && Play!.Play!.Carried!.CharacterClass.Id == wanted.Id, $"{_role} sceglie {wanted.Id.Value} alla chiamata: gioca da {Play!.Play!.Carried!.CharacterClass.Id.Value}");
    }

    // Nel piano 1: questo client gioca con la sua classe e ha l'arma di base adatta; l'altro, come lo dice il server, con la sua.
    private async Task RunClassesInFloor(Sanzen.Core.Data.Definitions.ClassDef mine, Sanzen.Core.Data.Definitions.ClassDef theirs)
    {
        var carried = Play!.Play!.Carried!;
        Check(carried.CharacterClass.Id == mine.Id && carried.Equipment.Weapon?.ItemId == mine.BaseWeapon,
            $"{_role} nel piano 1 gioca da {carried.CharacterClass.Id.Value} con {carried.Equipment.Weapon?.ItemId.Value ?? "nessuna arma"} (attesi {mine.Id.Value} e {mine.BaseWeapon?.Value})");
        var other = _options.Require("other-character");
        var seen = await WaitUntil(() => Match.Present.Any(present => present.Name == other && present.CharacterClass == theirs.Id.Value), PassageWaitSec);
        Check(seen, $"{_role} vede {other} da {Match.Present.FirstOrDefault(present => present.Name == other)?.CharacterClass} (attesa {theirs.Id.Value})");
    }

    // bruna: quando aldo ha usato un passaggio, il server ha portato anche lei, accanto a lui.
    private async Task Follows(string step, Func<bool> there, string where)
    {
        await WaitStep(step);
        var aldo = Match.Present.FirstOrDefault(present => present.Name == _options.Require("other-character"))?.Peer ?? 0;
        var ok = await WaitUntil(() => there() && !Play!.Player.IsAirborne && Match.Avatars.TryGetValue(aldo, out var pawn) && pawn.GlobalPosition.DistanceTo(Play.Player.GlobalPosition) < WithGroup, PassageWaitSec);
        var distance = Match.Avatars.TryGetValue(aldo, out var seen) ? seen.GlobalPosition.DistanceTo(Play!.Player.GlobalPosition) : float.NaN;
        Check(ok, string.Create(CultureInfo.InvariantCulture, $"il server l'ha portata col gruppo {where}: in {At(Play!.Player.GlobalPosition)}, a {distance:0.0} m da aldo"));
        Step(step.Replace("aldo-", $"{_role}-", StringComparison.Ordinal));
    }

    private bool OnFloor(LevelTrial trial, string floor) =>
        trial.Level?.Plan.Level.Name == floor && trial.Shown is { Visible: true } && !Play!.Player.IsAirborne && trial.Arrival is { } at && Play.Player.GlobalPosition.DistanceTo(at) < WithGroup;

    private static InteractionSpot? SpotOf(LevelTrial trial, LevelMarkerKind kind) =>
        trial.Level?.GetChildren().OfType<InteractionSpot>().FirstOrDefault(spot => spot.Marker?.Kind == kind);

    private Vector3 Body() => Play!.Player.GlobalPosition + (Vector3.Up * InteractionSpot.CenterHeight);

    // Cammina coi tasti, come la persona, lungo la strada che gira attorno alle scatole del piano (WalkPath), fino a <paramref name="stop"/> metri in
    // pianta dal punto. Ogni tanto si fa rimettere la vita: i nemici del piano lo inseguono.
    private async Task<bool> WalkNear(LevelTrial trial, Vector3 target, float stop)
    {
        var player = Play!.Player;
        var corner = trial.Level!.GlobalPosition;
        var from = player.GlobalPosition - corner;
        // I distruttibili (vasi, casse) fermano chi cammina ma non sono fra le scatole del piano: ognuno occupa la sua cella.
        var breakables = trial.Level.FindChildren("Breakable_*", owned: false).OfType<Node3D>()
            .Select(node => node.Name.ToString().Split('_')).Where(parts => parts.Length == 4)
            .Select(parts => (X: float.Parse(parts[1], CultureInfo.InvariantCulture), Layer: float.Parse(parts[2], CultureInfo.InvariantCulture), Z: float.Parse(parts[3], CultureInfo.InvariantCulture)))
            .Select(cell => new LevelBox(cell.X, cell.Layer - 1f, cell.Z, cell.X + 1f, cell.Layer + 1f, cell.Z + 1f, true, false, true, false)).ToList();
        var path = WalkPath.Find([.. trial.Level.Plan.Boxes, .. breakables], from.Y, new System.Numerics.Vector2(from.X, from.Z), new System.Numerics.Vector2(target.X - corner.X, target.Z - corner.Z),
            new WalkPathSize(0.5f, 0.45f, 1.7f, 24f));
        Log($"strada verso la discesa, attorno a {breakables.Count} distruttibili: {string.Join(" → ", path.Select(point => string.Create(CultureInfo.InvariantCulture, $"({point.X:0.0}, {point.Y:0.0})")))}");
        var heal = Time.GetTicksMsec();
        try
        {
            for (var index = 1; index < path.Count; index++)
            {
                var last = index == path.Count - 1;
                var goal = corner + new Vector3(path[index].X, 0f, path[index].Y);
                var (best, since) = (float.PositiveInfinity, Time.GetTicksMsec());
                while (true)
                {
                    var flat = new Vector2(player.GlobalPosition.X - goal.X, player.GlobalPosition.Z - goal.Z).Length();
                    if (flat <= (last ? stop : 0.6f))
                    {
                        break;
                    }

                    if (flat < best - 0.1f)
                    {
                        (best, since) = (flat, Time.GetTicksMsec());
                    }
                    else if (Time.GetTicksMsec() - since > 4000 || _finished)
                    {
                        var here = player.GlobalPosition - corner;
                        var foes = Match.Entities.Values.OfType<Foe>().Where(foe => foe.GlobalPosition.DistanceTo(player.GlobalPosition) < 4f)
                            .Select(foe => $"{foe.Species.Id.Value} a {foe.GlobalPosition.DistanceTo(player.GlobalPosition):0.0} m");
                        var boxes = trial.Level.Plan.Boxes.Where(box => box.X0 < here.X + 1.5f && box.X1 > here.X - 1.5f && box.Z0 < here.Z + 1.5f && box.Z1 > here.Z - 1.5f && box.Y1 > here.Y + 0.1f && box.Y0 < here.Y + 1.7f)
                            .Select(box => string.Create(CultureInfo.InvariantCulture, $"[{box.X0:0.0}..{box.X1:0.0}, {box.Y0:0.0}..{box.Y1:0.0}, {box.Z0:0.0}..{box.Z1:0.0} {(box.Walk ? "ferma" : "passa")}{(box.Breakable ? " rompibile" : string.Empty)}]"));
                        var ahead = (goal - player.GlobalPosition) with { Y = 0f };
                        var hits = new List<string>();
                        foreach (var height in new[] { 0.2f, 0.6f, 1.2f })
                        {
                            var eye = player.GlobalPosition + (Vector3.Up * height);
                            var query = PhysicsRayQueryParameters3D.Create(eye, eye + (ahead.Normalized() * 1.5f));
                            query.Exclude = [player.GetRid()];
                            var hit = player.GetWorld3D().DirectSpaceState.IntersectRay(query);
                            hits.Add(hit.Count == 0 ? $"{height}: niente" : $"{height}: {(hit["collider"].AsGodotObject() as Node)?.GetPath()} in {At(hit["position"].AsVector3())}");
                        }

                        Log($"fermo in {At(player.GlobalPosition)} ({At(here)} dall'angolo) verso {At(goal)}; vicino: {string.Join(", ", foes)}; scatole: {string.Join(" ", boxes)}; davanti: {string.Join("; ", hits)}; schermo aperto {Play.GetNodeOrNull<Sanzen.UI.PointerControl>("PointerControl")?.IsScreenOpen}");
                        return false;
                    }

                    if (Time.GetTicksMsec() - heal > 5000)
                    {
                        heal = Time.GetTicksMsec();
                        Play.CommandConsole?.Enter("vita piena");
                    }

                    Play.Camera.SetLook(Towards(player.GlobalPosition, goal), Mathf.DegToRad(-8f));
                    Input.ActionPress("move_up");
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                }
            }
        }
        finally
        {
            Input.ActionRelease("move_up");
        }

        await Delay(0.6);
        return true;
    }
}
