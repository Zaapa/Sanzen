using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Death;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Foe = Sanzen.Gameplay.Enemies.Enemy;
using Sanzen.Net;
using Sanzen.UI;
using SavedCorpses = Sanzen.Core.Save.Corpses;

namespace Sanzen.Tests.Net;

/// <summary>
/// I nemici in rete (SNZ-21), in una partita a parte: un ospite e Dario, dietro la rete lenta. L'ospite fa nascere un nemico di uno stadio
/// che lascia sempre qualcosa (nessuna specie scritta qui), davanti a Dario: Dario lo vede comparire dove l'ospite l'ha messo, venirgli
/// incontro e preparare i suoi attacchi, con l'avviso se gli sta alle spalle, e perde la vita che l'ospite decide. Se lo sposta o lo fa
/// pensare da sé non cambia niente, né qui né sull'ospite; un colpo a vuoto non gli toglie vita, e quello che lo prende cambia la vita
/// solo quando arriva il <see cref="Sanzen.Core.Net.Protocol.HealthUpdate"/> dell'ospite. Ucciso dall'ospite, Dario lo vede morire e
/// sparire, senza bottino a terra: resta il suo corpo (SNZ-214), che Dario ed Enea vedono uguale, con lo stesso bottino. Prendono insieme la
/// stessa pila: la prende uno solo, e lo decide l'ospite; l'altro prende il resto, e il corpo svuotato sparisce sfumando, per tutti e
/// dalla partita salvata. Sopra il nemico e sopra Dario compaiono i numeri del danno (SNZ-225): quello del colpo di Dario è la vita in
/// meno detta dall'ospite, e la schivata ha il suo segno.
/// </summary>
public partial class CombatProbe
{
    private const string Dario = "Dario";
    private const string Enea = "Enea";
    private const string Taken = "preso";

    // Il nemico guarda verso +Z, verso Dario, a 6 m; l'ospite sta lontano, oltre la sua vista. Niente in mezzo.
    private static readonly Vector3 FoeAt = new(-8f, 0f, -8f);
    private static readonly Vector3 DarioAt = new(-8f, 0f, -2f);
    private static readonly Vector3 HostAside = new(10f, 0f, 10f);
    private static readonly Vector3 EneaAside = new(9f, 0f, 8.5f);

    private async Task RunEnemyHost()
    {
        var menu = _main.Menu!;
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.Picker.CampaignButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
        await NextFrame();
        await WalkTo(HostAside);
        Step("n-aperta");
        await WaitStep("n-dario-fermo");
        await WaitUntil(() => IdOf(Dario) is { } id && Fighters.TryGet(id, out _), StepTimeoutSec);
        var dario = Fighter(Dario);
        await HearOnTheHost();
        await StatusesOnTheHost();
        await WhirlwindOnTheHost();
        await LeapOnTheHost();
        await ArrowsOnTheHost();

        // Uno stadio che lascia sempre qualcosa: il bottino si vede di sicuro.
        var content = _main.Simulation!.Content;
        var (species, stage) = content.Species.All.SelectMany(each => each.Stages.Select(one => (each, one))).First(pair => pair.one.Loot.Any(loot => loot.Chance >= 1));
        var foe = Play!.Enemies.Spawn!(Foe.DetailOf(species.Id, stage.Id, Guid.NewGuid()), FoeAt, Mathf.Pi);
        if (foe is null)
        {
            Check(false, "il nemico non nasce");
            return;
        }

        foe.Home = FoeAt;
        foe.Tactics = null; // fermo davanti a Dario, senza schivare: le schivate hanno il loro passo (SNZ-223)
        var entity = Match.Entities.First(pair => pair.Value == foe).Key;
        Check(foe.IsDeciding, $"sull'ospite il nemico {species.Id}/{stage.Id} pensa da sé");
        Step("n-nato", $"{entity} {foe.Combatant.Id:D}");

        // Lo vede, lo insegue e lo colpisce: decide l'ospite. Poi Dario non perde più niente, e il nemico continua.
        var before = dario.Health.Current;
        Check(await WaitUntil(() => dario.Health.Current < before, 30), $"il nemico colpisce Dario sull'ospite ({before} -> {dario.Health.Current}, {foe.Memory.Mode})");
        Check(foe.Memory is { Mode: AiMode.Chase } memory && memory.Target == dario.Id, $"e lo insegue ({foe.Memory.Mode})");
        dario.Protect(1000);
        Step("n-dario-colpito", dario.Health.Current.ToString(CultureInfo.InvariantCulture));

        // Dario l'ha spostato e l'ha fatto pensare da sé: qui non è lì.
        var moved = ParsePosition(await WaitStep("n-spostato"));
        Check(foe.GlobalPosition.DistanceTo(moved) > 3f && foe.GlobalPosition.DistanceTo(DarioAt) < 3f,
            $"spostato da Dario in {moved}, sull'ospite il nemico resta in {foe.GlobalPosition}");

        var known = int.Parse(await WaitStep("n-a-vuoto"), CultureInfo.InvariantCulture);
        Check(foe.Combatant.Health.Current == known && known == foe.Combatant.Health.Max, $"il colpo a vuoto non gli toglie vita ({foe.Combatant.Health.Current}, Dario sa {known})");

        // SNZ-223: un colpo di Dario che il nemico vede arrivare, con le tattiche dello stadio: lo schiva, e lo decide l'ospite.
        foe.Tactics = stage.Tactics;
        foe.Roll = () => 0;
        foe.Combatant.Abilities.StartCooldown(stage.Abilities[0], 1000);
        await WaitUntil(() => !foe.IsWindingUp && !foe.IsLunging, 5);
        var lost = Damage.Deal(dario, foe.Combatant, 1, _main.Simulation.Events.Publish);
        Check(lost == 0 && foe.DodgesMade == 1 && foe.IsDodging, $"sull'ospite il nemico schiva il colpo di Dario ({foe.DodgesMade} schivate, {lost} punti persi)");
        await Delay(0.6);
        (foe.Tactics, foe.Roll) = (null, () => 1);
        foe.Combatant.Abilities.CancelCooldown(stage.Abilities[0]);
        Step("n-schivato", foe.DodgesMade.ToString(CultureInfo.InvariantCulture));
        var told = int.Parse(await WaitStep("n-colpito"), CultureInfo.InvariantCulture);
        Check(foe.Combatant.Health.Current == told && told < foe.Combatant.Health.Max && !foe.Combatant.Health.IsDead,
            $"il colpo di Dario: la stessa vita per tutti ({foe.Combatant.Health.Current} qui, {told} da Dario)");

        // L'ospite lo uccide, con ogni voce del bottino (SNZ-214): niente a terra, resta il corpo col bottino, che si vede quando il nemico sparisce.
        await WaitStep("n-enea-fermo");
        Play.Enemies.Roll = () => 0;
        Damage.Deal(Own, foe.Combatant, 1000, _main.Simulation.Events.Publish);
        await Delay(0.3);
        var corpse = EnemyCorpses().FirstOrDefault(each => each.Look.CharacterId == foe.Combatant.Id);
        var loot = corpse is null ? string.Empty : Signature(corpse);
        Check(foe.IsDying && corpse is { IsEnemy: true, Visible: false } && corpse.Items.Count == stage.Loot.Count && !Match.Entities.Values.OfType<GroundItem>().Any(),
            $"ucciso, il nemico cade ({foe.IsDying}) e lascia il corpo, nascosto, con {corpse?.Items.Count} pile su {stage.Loot.Count} ({Match.Entities.Values.OfType<GroundItem>().Count()} a terra)");
        Check(SavedCorpses.Of(_main.Campaign!).SingleOrDefault() is { Enemy: { } kind } saved && kind.Species == species.Id && saved.Items.Count == stage.Loot.Count,
            "il corpo del nemico è nella partita, con la specie e il bottino");
        Step("n-ucciso", loot);
        Check(await WaitUntil(() => !Match.Entities.ContainsKey(entity), 10) && corpse is not null && await WaitUntil(() => corpse.Visible, 2), "dopo un poco il nemico sparisce, e resta il corpo");
        if (corpse is null)
        {
            return;
        }

        // Dario ed Enea prendono insieme la prima pila: uno solo l'ha, e lo decide l'ospite.
        Step("n-corpo", FormatPosition(corpse.GlobalPosition));
        await WaitStep("n-pronto-dario");
        await WaitStep("n-pronto-enea");
        Step("n-via");
        var (byDario, byEnea) = (await WaitStep("n-preso-dario"), await WaitStep("n-preso-enea"));
        var winner = byDario == Taken ? Dario : Enea;
        var first = corpse.Items[0].ItemId;
        Check(new[] { byDario, byEnea }.Count(answer => answer == Taken) == 1 && new[] { byDario, byEnea }.Contains(CorpseErrorCodes.Changed)
            && Character(winner)!.Inventory.Any(placed => placed.Item.ItemId == first) && Character(winner == Dario ? Enea : Dario)!.Inventory.All(placed => placed.Item.ItemId != first)
            && SavedCorpses.Of(_main.Campaign!).SingleOrDefault()?.Items.Count == stage.Loot.Count - 1,
            $"la stessa pila presa insieme: Dario «{byDario}», Enea «{byEnea}»; al corpo {SavedCorpses.Of(_main.Campaign!).SingleOrDefault()?.Items.Count} pile");
        Step("n-conteso", winner);
        await WaitStep("n-vuoto-dario");
        await WaitStep("n-vuoto-enea");
        Check(await WaitUntil(() => EnemyCorpses().Count == 0, 3) && SavedCorpses.Of(_main.Campaign!).Count == 0, "svuotato, il corpo sparisce anche sull'ospite e dalla partita");
        await WaitStep("n-fine");
        await WaitStep("n-fine-enea");
        _main.Session.Leave();
        await Delay(0.5);
    }

    private async Task RunEnea()
    {
        await Enter(Enea);
        await WalkTo(EneaAside);
        await ArrowsOfEnea();
        Step("n-enea-fermo");
        var loot = await WaitStep("n-ucciso");
        Check(await WaitUntil(() => EnemyCorpses() is [var corpse] && Signature(corpse) == loot, 3), $"Enea vede il corpo col bottino ({string.Join("; ", EnemyCorpses().Select(Signature))}, atteso {loot})");
        await LootEnemyCorpse(Enea, loot);
        Step("n-fine-enea");
        await WaitUntil(() => _main.Session.State != SessionState.Joined, 30);
    }

    // SNZ-214, su Dario ed Enea: accanto al corpo, l'invito di E e lo stesso bottino; al via la prima pila, insieme; chi non l'ha avuta prende
    // il resto, e il corpo svuotato sparisce sfumando.
    private async Task LootEnemyCorpse(string name, string loot)
    {
        var at = ParsePosition(await WaitStep("n-corpo"));
        var items = Match.Items!;
        await WalkTo(at + (name == Dario ? new Vector3(0.9f, 0f, 0f) : new Vector3(-0.9f, 0f, 0f)));
        var invite = Play!.GetNodeOrNull<InteractionInvite>(Sanzen.Boot.Main.ItemsInviteName);
        Check(await WaitUntil(() => items.CorpsesInReach() is [var near] && near.Items.Count == loot.Split(',').Length, 3) && EnemyCorpses() is [{ Visible: true } corpse] && Signature(corpse) == loot,
            $"{name}, accanto, vede il corpo con lo stesso bottino ({string.Join("; ", EnemyCorpses().Select(Signature))}, atteso {loot})");
        invite?.Refresh();
        Check(invite?.Chosen is not null && invite.Label.Text.Length > 0 && !invite.Label.Text.Contains('.', StringComparison.Ordinal), $"{name}: accanto al corpo l'invito di E c'è («{invite?.Label.Text}»)");
        Step($"n-pronto-{name.ToLowerInvariant()}");
        await WaitStep("n-via");

        var answers = new List<string?>();
        items.Answered += answers.Add;
        var first = items.CorpsesInReach()[0];
        items.TakeFromCorpse(first.Id, 0);
        await WaitUntil(() => answers.Count > 0, 5);
        var got = Mine.Slots.Any(pile => pile?.ItemId == first.Items[0].ItemId);
        Step($"n-preso-{name.ToLowerInvariant()}", got && answers is [null] ? Taken : answers.FirstOrDefault() ?? "-");
        var winner = await WaitStep("n-conteso");
        if (winner != name)
        {
            Check(await WaitUntil(() => items.CorpsesInReach() is [var left] && left.Id != first.Id && left.Items.Count == first.Items.Count - 1, 5),
                $"{name} vede il corpo rinato senza la pila presa da {winner}");
            answers.Clear();
            items.TakeFromCorpse(items.CorpsesInReach()[0].Id, null);
            Check(await WaitUntil(() => answers.Count > 0, 5) && answers is [null], $"{name} prende il resto ({string.Join(", ", answers)})");
        }

        items.Answered -= answers.Add;
        var faded = false;
        var gone = await WaitUntil(
            () =>
            {
                faded |= EnemyCorpses().Any(corpse => corpse.IsFading);
                return EnemyCorpses().Count == 0;
            },
            _main.Simulation!.Content.Parameters.Enemies.FadeSeconds + 3);
        Check(gone && (faded || winner == name), $"{name}: svuotato, il corpo sparisce (sfuma: {faded})");
        Step($"n-vuoto-{name.ToLowerInvariant()}");
    }

    private List<Corpse> EnemyCorpses() => [.. Match.Entities.Values.OfType<Corpse>().Where(corpse => corpse.IsEnemy)];

    // Il bottino di un corpo come testo, uguale per tutti: oggetto e quantità, nell'ordine.
    private static string Signature(Corpse corpse) => string.Join(",", corpse.Items.Select(pile => string.Create(CultureInfo.InvariantCulture, $"{pile.ItemId.Value}x{pile.Quantity}")));

    // Gira la camera finché il nemico non si vede: alle spalle, accanto al personaggio, sta fra lui e la camera.
    private async Task<bool> LookAwayFrom(Node3D body)
    {
        foreach (var yaw in new[] { -Mathf.Pi / 2f, Mathf.Pi / 2f, Mathf.Pi * 0.75f, -Mathf.Pi * 0.75f })
        {
            Play!.Camera.SetLook(Towards(Play.Player.GlobalPosition, body.GlobalPosition).Yaw + yaw, 0f);
            await NextFrame();
            await NextFrame();
            if (!IsSeen(body))
            {
                return true;
            }
        }

        return false;
    }

    // SNZ-225: se sopra target c'è un numero del danno di tipo kind, e col valore value se non è null.
    private bool IsNumberShown(Guid target, DamageNumberKind kind, int? value)
    {
        var board = Play!.DamageNumbers.Board;
        for (var slot = 0; slot < board.Capacity; slot++)
        {
            if (board[slot] is { IsLive: true } shown && shown.Target == target && shown.Number.Kind == kind && (value is null || shown.Number.Value == value))
            {
                return true;
            }
        }

        return false;
    }

    // Se la camera inquadra il corpo: i piedi, il petto o la testa.
    private bool IsSeen(Node3D body)
    {
        var camera = GetViewport().GetCamera3D();
        var screen = GetViewport().GetVisibleRect();
        return new[] { 0.1f, 1f, 1.7f }.Select(height => body.GlobalPosition + (Vector3.Up * height))
            .Any(point => !camera.IsPositionBehind(point) && screen.HasPoint(camera.UnprojectPosition(point)));
    }

    private async Task RunDario()
    {
        await Enter(Dario);
        await WalkTo(DarioAt);
        Step("n-dario-fermo");
        await SeeHeardOnDario();
        await SeeStatusesOnDario();
        await WhirlwindOfDario();
        await LeapOfDario();
        var born = (await WaitStep("n-nato")).Split(' ');
        var entity = int.Parse(born[0], CultureInfo.InvariantCulture);
        var id = Guid.Parse(born[1]);
        await WaitUntil(() => Match.Entities.GetValueOrDefault(entity) is Foe, 5);
        if (Match.Entities.GetValueOrDefault(entity) is not Foe foe)
        {
            Check(false, "il nemico dell'ospite non compare");
            return;
        }

        // SNZ-225: i numeri del danno sopra Dario, da quando c'è il nemico; il primo colpo può arrivare mentre si guarda altro.
        var allyNumbers = 0;
        var own = Own.Id;
        Play!.DamageNumbers.NumberShown += (target, number) => allyNumbers += target == own && number.Kind == DamageNumberKind.AllyDamage ? 1 : 0;

        // Compare dove l'ospite l'ha messo, con lo stesso combattente; qui non pensa.
        var start = foe.GlobalPosition;
        Check(!foe.IsDeciding && foe.Combatant.Id == id && Fighters.TryGet(id, out _) && start.DistanceTo(FoeAt) < 0.5f,
            $"il nemico compare in {start}, col combattente dell'ospite ({foe.Combatant.Id:D}), e qui non pensa ({foe.IsDeciding})");

        // Lo vede venirgli incontro e preparare l'attacco; poi, girato in modo da non vederlo, con l'avviso.
        Play!.Camera.SetLook(0f, 0f);
        Check(await WaitUntil(() => foe.GlobalPosition.DistanceTo(start) > 1.5f, 15), $"il nemico si muove: da {start} a {foe.GlobalPosition}");
        Check(await WaitUntil(() => foe.AttacksShown > 0, 15), $"lo vede preparare l'attacco ({foe.AttacksShown}, {foe.Clip})");
        Check(await WaitUntil(() => foe.Awareness == new Awareness(AwarenessSign.Alarmed, 1), 2), $"e sopra di lui l'icona piena dell'allarme, come sull'ospite ({foe.Awareness})");
        var away = await LookAwayFrom(foe);
        var (shown, warned) = (foe.AttacksShown, false);
        await WaitUntil(
            () =>
            {
                warned |= Play.Marks.Shown.Any(mark => mark.Kind == MarkKind.Threat);
                return warned && foe.AttacksShown > shown;
            },
            10);
        Check(away && warned && foe.AttacksShown > shown, $"fuori dall'inquadratura ({away}) il prossimo attacco ({foe.AttacksShown}) ha l'avviso ({warned})");
        var full = Own.Health.Max;
        Check(await WaitUntil(() => Own.Health.Current < full, 10), $"e perde la vita che dice l'ospite ({Own.Health.Current}/{full})");
        Check(await WaitUntil(() => allyNumbers > 0, 2), $"e sopra di lui compare il numero del danno, col colore degli alleati ({allyNumbers}, SNZ-225)");
        var foeAt = new Vector3(foe.Combatant.Position.X, foe.Combatant.Position.Y, foe.Combatant.Position.Z);
        Check(foeAt.DistanceTo(foe.GlobalPosition) < 0.5f, $"il combattente del nemico sta dove si vede ({foeAt}, {foe.GlobalPosition}): da lì viene il segno del colpo");
        await WaitStep("n-dario-colpito");

        // Spostarlo o farlo pensare da qui non serve: torna dove dice l'ospite.
        var fake = foe.GlobalPosition + new Vector3(6f, 0f, 0f);
        foe.GlobalPosition = fake;
        var thought = foe.Think(new AiPerception([], [], 0.1), 0.1);
        await NextFrame();
        await NextFrame();
        Check(thought is null && foe.GlobalPosition.DistanceTo(fake) > 3f, $"spostato qui in {fake}, il nemico torna in {foe.GlobalPosition}, e non pensa ({thought is null})");
        Step("n-spostato", FormatPosition(fake));

        // Un colpo a vuoto, girato dall'altra parte: nessuna vita in meno.
        var (hits, early) = (0, false);
        var since = 0UL;
        var waited = 0UL;
        void OnDamaged(CombatantDamaged damaged)
        {
            if (damaged.TargetId == id)
            {
                hits++;
                waited = Time.GetTicksMsec() - since;
            }
        }

        _main.GameEvents.CombatantDamaged += OnDamaged;
        var health = foe.Combatant.Health.Current;
        await WaitUntil(() => Own.Abilities.IsReady(Strike), 3);
        Play.Camera.SetLook(Towards(Play.Player.GlobalPosition, foe.GlobalPosition).Yaw + Mathf.Pi, 0f);
        await NextFrame();
        var missed = Play.PlayerCombat.Attack();
        await Delay(0.6);
        Check(missed is { IsSuccess: true } && hits == 0 && foe.Combatant.Health.Current == health, $"un colpo a vuoto: {hits} colpi, vita {health} -> {foe.Combatant.Health.Current}");
        Step("n-a-vuoto", foe.Combatant.Health.Current.ToString(CultureInfo.InvariantCulture));

        // SNZ-223: l'ospite fa schivare al nemico un colpo di Dario: qui si vede il velo della schivata, la vita resta e il nemico si sposta.
        var veils = foe.HitFlash.Dodges;
        var veiled = await WaitUntil(() => foe.HitFlash.Dodges > veils, 10);
        var (dodgeAt, farthest, dodgeShown) = (foe.GlobalPosition, 0f, false);
        await WaitUntil(
            () =>
            {
                farthest = Mathf.Max(farthest, ((foe.GlobalPosition - dodgeAt) with { Y = 0f }).Length());
                dodgeShown |= IsNumberShown(id, DamageNumberKind.Dodge, null);
                return false;
            },
            1);
        Check(dodgeShown, "sopra il nemico che schiva compare il segno della schivata (SNZ-225)");
        Check(veiled && farthest > 1f && foe.Combatant.Health.Current == health && hits == 0,
            $"la schivata decisa dall'ospite si vede qui: velo {veiled}, spostato di {farthest:0.00} m, vita {health} -> {foe.Combatant.Health.Current}, {hits} colpi");
        await WaitStep("n-schivato");

        // Il colpo che lo prende: il gesto subito, la vita quando la dice l'ospite.
        for (var attempt = 0; attempt < 6 && hits == 0; attempt++)
        {
            await WaitUntil(() => Own.Abilities.IsReady(Strike), 3);
            await AimAt(foe.GlobalPosition);
            since = Time.GetTicksMsec();
            var begun = Play.PlayerCombat.Attack();
            early |= begun is { IsSuccess: true } && foe.Combatant.Health.Current != health;
            await WaitUntil(
                () =>
                {
                    early |= hits == 0 && foe.Combatant.Health.Current != health;
                    return hits > 0;
                },
                1.5);
        }

        _main.GameEvents.CombatantDamaged -= OnDamaged;
        Check(hits == 1 && !early && foe.Combatant.Health.Current < health && waited >= 140,
            $"la vita del nemico scende solo con la risposta dell'ospite, dopo {waited} ms ({health} -> {foe.Combatant.Health.Current}, prima {early})");
        Check(!foe.IsDying && !foe.Combatant.Health.IsDead, "e da qui non muore");

        // SNZ-225: sopra il nemico il numero del colpo è quello che ha deciso l'ospite, la vita che ha detto in meno.
        var lostHere = health - foe.Combatant.Health.Current;
        Check(await WaitUntil(() => IsNumberShown(id, DamageNumberKind.EnemyDamage, lostHere), 2), $"sopra il nemico compare il numero del colpo deciso dall'ospite ({lostHere})");
        Step("n-colpito", foe.Combatant.Health.Current.ToString(CultureInfo.InvariantCulture));

        // Lo uccide l'ospite: Dario lo vede morire e sparire, e al suo posto il corpo col bottino, che finché muore non si vede (SNZ-214).
        var loot = await WaitStep("n-ucciso");
        Check(await WaitUntil(() => foe.IsDying, 3) && foe.Combatant.Health.IsDead, $"lo vede morire ({foe.Combatant.Health.Current}, {foe.Clip})");
        Check(await WaitUntil(() => EnemyCorpses() is [{ Visible: false } hidden] && Signature(hidden) == loot, 3) && !Match.Entities.Values.OfType<GroundItem>().Any(),
            $"vede il corpo col bottino ({string.Join("; ", EnemyCorpses().Select(Signature))}, atteso {loot}), nascosto, e niente a terra");
        Check(await WaitUntil(() => !Match.Entities.ContainsKey(entity) && (!IsInstanceValid(foe) || !foe.IsInsideTree()), 10) && !Fighters.TryGet(id, out _), "e lo vede sparire");
        await LootEnemyCorpse(Dario, loot);
        Step("n-fine");
        await WaitUntil(() => _main.Session.State != SessionState.Joined, 30);
    }
}
