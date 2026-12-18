using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Combat;
using Sanzen.World;
using Foe = Sanzen.Gameplay.Enemies.Enemy;

namespace Sanzen.Tests.Net;

/// <summary>
/// Il balzo del protettore in rete (SNZ-300, docs/ABILITA_CLASSE.md §2), nella partita dei nemici, dopo il turbine: l'ospite va a 7 m davanti a Dario
/// con un goblin congelato accanto (così sta lì e non attacca). Dario vede lo scudo vuoto sull'ospite, il compagno che il balzo sceglierebbe, e preme R:
/// vola fino all'ospite e atterra dalla parte del goblin, e l'ospite non lo riporta indietro. Lo decide l'ospite: il goblin è provocato da Dario, l'ospite
/// è protetto da lui e Dario protegge; il colpo del goblin sull'ospite lo prende Dario, ridotto. Dario, che non decide niente, si vede proteggere con lo
/// scudo alzato da solo e il filo fra sé e l'ospite, e la sua vita scesa come l'ha decisa l'ospite. Poi tutti tornano al loro posto.
/// Rossa sul codice di prima: senza la forma ally il balzo non c'è (R non fa niente), e senza la finestra dell'ospite l'arrivo è corretto.
/// Poi Dario mente (la correzione della review): balza ancora, da solo, e dice di essere arrivato altrove, prima alla stessa distanza ma di lato, poi
/// oltre un muro che la prova alza davanti a lui su tutti e due i PC. L'ospite non ce lo mette mai e lo riporta indietro: l'arrivo lo decide lui.
/// </summary>
public partial class CombatProbe
{
    private static readonly AbilityId GuardianLeapId = new("guardian_leap");

    // L'ospite a 7 m davanti a Dario (che guarda verso −Z), il goblin accanto all'ospite, dalla parte opposta a Dario.
    private static readonly Vector3 LeapHostAt = new(-8f, 0f, -9f);
    private static readonly Vector3 LeapFoeOffset = new(2f, 0f, -1f);

    private async Task LeapOnTheHost()
    {
        var simulation = _main.Simulation!;
        await PlaceAt(LeapHostAt);
        var species = simulation.Content.Species.All[0];
        var stage = species.Stages[0];
        var foe = Play!.Enemies.Spawn!(Foe.DetailOf(species.Id, stage.Id, Guid.NewGuid()), LeapHostAt + LeapFoeOffset, 0f);
        if (foe is null)
        {
            Check(false, "il goblin del balzo non nasce");
            Step("l-pronto", $"0 0 {Guid.Empty:D} 0");
            return;
        }

        (foe.Home, foe.Patrol, foe.Tactics) = (LeapHostAt + LeapFoeOffset, [], null);
        foe.Combatant.Statuses.Freeze(30, simulation.Content.Parameters.Status);
        var dario = Fighter(Dario);
        var pawn = Pawn(Dario);
        var entity = Match.Entities.First(pair => pair.Value == foe).Key;
        var shown = 0;
        void OnShown(AbilityId ability) => shown += ability == GuardianLeapId ? 1 : 0;
        pawn.AbilityUsed += OnShown;
        Step("l-pronto", $"{LeapHostAt.X.ToString(CultureInfo.InvariantCulture)} {LeapHostAt.Z.ToString(CultureInfo.InvariantCulture)} {Own.Id:D} {entity}");

        // Il balzo arriva: Dario accanto all'ospite, dalla parte del goblin, e gli stati come li decide l'ospite.
        var looks = Play!.GetNodeOrNull(AbilityLooks.NodeName);
        var (wave, thread) = (false, false);
        var landed = await WaitUntil(
            () =>
            {
                // L'onda dell'arrivo e il filo dorato, a cubetti (SNZ-374): l'ospite li vede sulla pedina di Dario.
                wave |= AbilityLooksCheck.Near(looks, "Bursts", LeapHostAt, 3f) > 0;
                thread |= AbilityLooksCheck.Shown(looks, "Threads") > 0;
                return ((Where(Dario) - LeapHostAt) with { Y = 0f }).Length() < 2.5f && Own.Statuses.ShelteredBy == dario.Id && wave && thread;
            },
            4);
        var (taunted, warding, sheltered, at) = (foe.Combatant.Statuses.TauntedBy == dario.Id, dario.IsWarding, Own.Statuses.ShelteredBy == dario.Id, Where(Dario));
        var (own, darioHealth) = (Own.Health.Current, dario.Health.Current);
        Damage.Deal(foe.Combatant, Own, 20, simulation.Events.Publish);
        await Delay(0.4); // il colpo su Dario si decide quando lo vede lui
        var taken = darioHealth - dario.Health.Current;
        pawn.AbilityUsed -= OnShown;
        Log($"balzo sull'ospite: Dario in {at} (ospite in {LeapHostAt}), provocato {taunted}, protegge {warding}, protetto {sheltered}, colpo preso {taken}, ospite {own} -> {Own.Health.Current}, gesti {shown}");
        Check(landed, $"sull'ospite Dario arriva col balzo accanto a lui ({at}), e lo protegge");
        Check(((at - (LeapHostAt + LeapFoeOffset)) with { Y = 0f }).Length() < LeapFoeOffset.Length(), $"Dario atterra dalla parte del goblin, più vicino a lui dell'ospite ({at})");
        Check(taunted && warding && sheltered, $"l'ospite decide il balzo: goblin provocato da Dario {taunted}, Dario protegge {warding}, l'ospite protetto {sheltered}");
        Check(Own.Health.Current == own && taken > 0 && taken < 20, $"il colpo del goblin sull'ospite lo prende Dario, ridotto (ospite {own} -> {Own.Health.Current}, Dario perde {taken})");
        Check(shown == 1, $"l'ospite vede il gesto del balzo sulla pedina di Dario ({shown})");
        Check(wave && thread, $"l'ospite vede l'onda dove Dario arriva e il filo dorato fra loro (onda {wave}, filo {thread})");
        Step("l-deciso", dario.Health.Current.ToString(CultureInfo.InvariantCulture));
        await WaitStep("l-visto");
        Match.RemoveEntity(foe);
        Own.Statuses.EndShelter();
        await PlaceAt(HostAside);
        Step("l-fine");

        // Il client che mente: di lato, poi oltre il muro. Ogni volta l'ospite gli toglie la ricarica, perché il balzo si possa usare ancora.
        for (var round = 0; round < 2; round++)
        {
            var lie = round == 0 ? LieAside : LieThroughTheWall;
            var wall = lie.DistanceTo(LieThroughTheWall) < 0.01f ? RaiseWall() : null;
            dario.Abilities.CancelCooldown(GuardianLeapId);
            Step($"l-mente-{round}", FormatPosition(lie));
            var (closest, uses) = (float.MaxValue, dario.Abilities.RemainingCooldown(GuardianLeapId));
            var until = Time.GetTicksMsec() + 3000;
            while (Time.GetTicksMsec() < until)
            {
                closest = Mathf.Min(closest, ((Where(Dario) - lie) with { Y = 0f }).Length());
                await NextFrame();
            }

            var used = dario.Abilities.RemainingCooldown(GuardianLeapId) > uses;
            Log($"Dario mente ({lie}): balzo deciso {used}, al più vicino a {closest:0.00} m dalla bugia, ora in {Where(Dario)}");
            Check(used && closest > 2f, $"l'ospite non mette Dario dove dice di essere arrivato col balzo ({lie}, al più a {closest:0.00} m, balzo deciso {used})");
            Step($"l-smentito-{round}");
            await WaitStep($"l-tornato-{round}");
            wall?.QueueFree();
        }
    }

    private async Task LeapOfDario()
    {
        var host = (await WaitStep("l-pronto")).Split(' ');
        var hostAt = new Vector3(float.Parse(host[0], CultureInfo.InvariantCulture), 0f, float.Parse(host[1], CultureInfo.InvariantCulture));
        var hostId = Guid.Parse(host[2]);
        var foeEntity = int.Parse(host[3], CultureInfo.InvariantCulture);
        await WaitUntil(() => Match.Entities.GetValueOrDefault(foeEntity) is Foe, 5); // l'arrivo va dalla parte del goblin: Dario deve vederlo
        await WaitUntil(() => Match.Avatars.Values.Any(body => body is Node3D pawn && ((pawn.GlobalPosition - hostAt) with { Y = 0f }).Length() < 0.5f), 5);
        Play!.Camera.SetLook(0f, 0f);
        var marks = Play.Shelters;
        var chosen = await WaitUntil(() => marks?.Chosen is { } id && id == hostId && marks.Preview is not null, 3);
        var mine = Play.PlayerCombat.Combatant!;
        var why = $"posto 0 {mine.Abilities.InSlot(0)}, pronto {mine.Abilities.IsReady(GuardianLeapId)}, stamina {mine.Stamina?.Current:0.#}, colpi {mine.Pulses.IsOn}, piano {Play.PlayerCombat.Caster.PlanLeap(GuardianLeapId, new Sanzen.Core.Rules.Characters.AimDirection(Play.Camera.LookYaw, 0f))}";
        var corrections = 0;
        void OnCorrected() => corrections++;
        Match.OwnStateCorrected += OnCorrected;
        var (from, uses) = (Play.Player.GlobalPosition, Play.PlayerCombat.AbilityUses);
        foreach (var pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.R, Keycode = Key.R, Pressed = pressed });
            Input.FlushBufferedEvents();
        }

        var leaping = Play.Player.IsLeaping;
        var landed = await WaitUntil(() => !Play.Player.IsLeaping, 3);
        var at = Play.Player.GlobalPosition;
        var (warding, guarding, threads, cubes) = (false, false, 0, 0);
        var looks = Play!.GetNodeOrNull(AbilityLooks.NodeName);
        await WaitUntil(
            () =>
            {
                warding |= Play.PlayerCombat.Combatant?.IsWarding == true;
                guarding |= warding && Play.PlayerCombat.IsGuarding && !Input.IsActionPressed("shield");
                threads = Math.Max(threads, marks?.Threads.Count ?? 0);
                cubes = Math.Max(cubes, AbilityLooksCheck.Shown(looks, "Threads")); // il filo a cubetti (SNZ-374)
                return warding && guarding && threads > 0 && cubes > 0;
            },
            3);
        var health = int.Parse(await WaitStep("l-deciso"), CultureInfo.InvariantCulture);
        var seen = await WaitUntil(() => Play.PlayerCombat.Combatant?.Health.Current == health, 3);
        await Delay(0.5);
        Match.OwnStateCorrected -= OnCorrected;
        Log($"balzo di Dario: scelto {chosen}, in volo {leaping}, da {from} a {at} (ospite in {hostAt}), correzioni {corrections}, protegge {warding}, scudo {guarding}, fili {threads}, vita {Play.PlayerCombat.Combatant?.Health.Current} (l'ospite {health})");
        Check(chosen, $"Dario vede lo scudo vuoto sull'ospite, il compagno che il balzo sceglierebbe (ospite {hostId}, {why})");
        Check(Play.PlayerCombat.AbilityUses == uses + 1 && leaping && landed, $"R usa il balzo e Dario vola ({Play.PlayerCombat.AbilityUses - uses} usi, in volo {leaping}, atterrato {landed})");
        Check(((at - hostAt) with { Y = 0f }).Length() < 2f && ((at - from) with { Y = 0f }).Length() > 5f, $"Dario atterra accanto all'ospite ({from} -> {at}, ospite in {hostAt})");
        Check(corrections == 0, $"l'ospite accetta l'arrivo del balzo ({corrections} correzioni)");
        Check(warding && guarding && threads > 0 && cubes > 0, $"Dario si vede proteggere l'ospite: protegge {warding}, scudo alzato da solo {guarding}, fili {threads}, a cubetti {cubes}");
        Check(seen, $"Dario vede la sua vita come l'ha decisa l'ospite ({Play.PlayerCombat.Combatant?.Health.Current}, l'ospite {health})");
        Step("l-visto");
        await WaitStep("l-fine");
        await WalkTo(DarioAt); // a piedi: dopo l'arrivo l'ospite controlla il movimento come sempre
        for (var round = 0; round < 2; round++)
        {
            var lie = ParsePosition(await WaitStep($"l-mente-{round}"));
            var wall = lie.DistanceTo(LieThroughTheWall) < 0.01f ? RaiseWall() : null;
            Play.PlayerCombat.Combatant!.Abilities.CancelCooldown(GuardianLeapId);
            Play.Camera.SetLook(0f, 0f);
            await Delay(0.3);
            var lies = 0;
            void OnLie() => lies++;
            Match.OwnStateCorrected += OnLie;
            foreach (var pressed in new[] { true, false })
            {
                Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.R, Keycode = Key.R, Pressed = pressed });
                Input.FlushBufferedEvents();
            }

            var flew = Play.Player.IsLeaping;
            await NextFrame();
            Play.Player.PutBack(lie); // il client modificato: niente volo, e la posizione che manda è la bugia
            await WaitUntil(() => lies > 0, 3);
            await WaitStep($"l-smentito-{round}");
            Match.OwnStateCorrected -= OnLie;
            var back = Play.Player.GlobalPosition;
            Log($"Dario mente ({lie}): in volo {flew}, correzioni {lies}, ora in {back}");
            Check(flew && lies > 0 && ((back - lie) with { Y = 0f }).Length() > 2f, $"l'ospite riporta indietro Dario che mente sull'arrivo del balzo ({lie}: {lies} correzioni, ora in {back})");
            wall?.QueueFree();
            await WalkTo(DarioAt); // a piedi, al passo: un altro salto l'ospite lo correggerebbe
            Step($"l-tornato-{round}");
        }
    }

    // Le bugie di Dario, che da DarioAt balza da solo verso −Z (6 m): la stessa distanza di lato, e l'arrivo senza il muro, che il muro ferma prima.
    private static readonly Vector3 LieAside = DarioAt + new Vector3(6f, 0f, 0f);
    private static readonly Vector3 LieThroughTheWall = DarioAt + new Vector3(0f, 0f, -6f);

    // Il muro della prova, a 3 m davanti a Dario: ferma i corpi e il raggio del balzo (lo strato della camera), uguale sui due PC.
    private StaticBody3D RaiseWall()
    {
        var wall = new StaticBody3D { CollisionLayer = 1 | ThirdPersonCamera.CameraLayer, CollisionMask = 0 };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 4f, 0.4f) } });
        Play!.AddChild(wall);
        wall.GlobalPosition = DarioAt + new Vector3(0f, 2f, -3f);
        return wall;
    }

    // Come WalkTo, ma in un colpo e con un tetto: il personaggio va lì anche se qualcosa sulla strada lo ferma.
    private async Task PlaceAt(Vector3 target)
    {
        Play!.Player.PutBack(target);
        await WaitUntil(() => Play.Player.GlobalPosition.DistanceTo(target) < 0.3f, 2);
        Log($"in {Play.Player.GlobalPosition} (voluto {target})");
        await Delay(0.3);
    }
}
