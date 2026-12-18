using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Gameplay;
using Foe = Sanzen.Gameplay.Enemies.Enemy;

namespace Sanzen.Tests.Net;

/// <summary>
/// Le frecce speciali in rete (SNZ-301, docs/ABILITA_CLASSE.md §4-§6), nella partita dei nemici, dopo il balzo. Enea è l'arciere: l'ospite fa nascere un
/// goblin a 8 m davanti a lui, girato dall'altra parte (così non lo vede arrivare). Enea incocca la freccia di ghiaccio (F) e tira; poi quella di fuoco
/// (R) e tira. Lo decide l'ospite, con la richiesta di sempre e nessun messaggio nuovo (protocollo 38): il ghiaccio congela il goblin, il fuoco lo
/// scongela e lo brucia, coi colpi della bruciatura messi in conto a Enea; e l'ospite, che è «gli altri», vede la pedina di Enea tirare le due frecce.
/// Enea, che non decide niente, vede gli stati arrivare dall'ospite e la vita del goblin scendere coi colpi della bruciatura; dopo ogni tiro l'arco è
/// di nuovo normale (D3). Rossa sul codice di prima: R e F non incoccano niente (i posti dell'arciere sono vuoti) e nessuna freccia brucia o congela.
/// </summary>
public partial class CombatProbe
{
    // Il goblin a 8 m davanti a Enea, verso −Z, girato dall'altra parte.
    private static readonly Vector3 ArrowFoeOffset = new(0f, 0f, -8f);

    private async Task ArrowsOnTheHost()
    {
        var simulation = _main.Simulation!;
        await WaitStep("f-pronto");
        var enea = Fighter(Enea);
        enea.Protect(1000);
        var species = simulation.Content.Species.All[0];
        var stage = species.Stages[0];
        var at = Where(Enea) + ArrowFoeOffset;
        var foe = Play!.Enemies.Spawn!(Foe.DetailOf(species.Id, stage.Id, Guid.NewGuid()), at, 0f);
        if (foe is null)
        {
            Check(false, "il goblin delle frecce non nasce");
            Step("f-nato", $"0 {Guid.Empty:D}");
            return;
        }

        (foe.Home, foe.Patrol, foe.Tactics) = (at, [], null);
        var entity = Match.Entities.First(pair => pair.Value == foe).Key;
        var burns = new List<int>();
        void OnHit(CombatantDamaged damaged)
        {
            if (damaged is { Burn: true } && damaged.TargetId == foe.Combatant.Id && damaged.SourceId == enea.Id)
            {
                burns.Add(damaged.Amount);
            }
        }

        var shown = new List<string>();
        void OnShown(AbilityId ability) => shown.Add(ability.Value);
        var pawn = Pawn(Enea);
        _main.GameEvents.CombatantDamaged += OnHit;
        pawn.AbilityUsed += OnShown;
        Step("f-nato", $"{entity} {foe.Combatant.Id:D}");

        // Il ghiaccio: congelato da Enea, sull'ospite.
        var frozen = await WaitUntil(() => foe.Combatant.Statuses.IsFrozen, 15);
        Step("f-congelato", frozen ? "sì" : "no");

        // Il fuoco: scongelato e in fiamme, e i colpi della bruciatura sono di Enea.
        var burning = await WaitUntil(() => foe.Combatant.Statuses is { IsBurning: true, IsFrozen: false }, 15);
        await WaitUntil(() => burns.Count >= 2, 4);
        _main.GameEvents.CombatantDamaged -= OnHit;
        pawn.AbilityUsed -= OnShown;
        Log($"frecce sull'ospite: congelato {frozen}, in fiamme {burning}, bruciature di Enea {string.Join(", ", burns)}, gesti {string.Join(", ", shown)}");
        Check(frozen, "sull'ospite la freccia di ghiaccio di Enea congela il goblin");
        Check(burning && burns.Count >= 2 && burns.All(each => each > 0), $"sull'ospite la freccia di fuoco di Enea scongela il goblin e lo brucia (bruciature {string.Join(", ", burns)})");
        Check(shown.SequenceEqual(["frost_arrow", "fire_arrow"]), $"l'ospite vede la pedina di Enea tirare le due frecce ({string.Join(", ", shown)})");
        Step("f-bruciato", foe.Combatant.Health.Current.ToString(CultureInfo.InvariantCulture));
        await WaitStep("f-visto");
        Match.RemoveEntity(foe);
        Step("f-tolto");
    }

    private async Task ArrowsOfEnea()
    {
        Step("f-pronto");
        var born = (await WaitStep("f-nato")).Split(' ');
        var (entity, id) = (int.Parse(born[0], CultureInfo.InvariantCulture), Guid.Parse(born[1]));
        await WaitUntil(() => Match.Entities.GetValueOrDefault(entity) is Foe, 5);
        var combat = Match.Combat!;
        if (Match.Entities.GetValueOrDefault(entity) is not Foe foe)
        {
            Check(false, "il goblin delle frecce non compare");
            Step("f-visto");
            return;
        }

        var abilities = Own.Abilities;
        Check(abilities.InSlot(0) is { Value: "fire_arrow" } && abilities.InSlot(1) is { Value: "frost_arrow" }, $"Enea è l'arciere, con le frecce nei posti ({abilities.InSlot(0)}, {abilities.InSlot(1)})");

        // F incocca il ghiaccio, e il tiro lo porta: il congelamento lo decide l'ospite.
        await WaitUntil(() => combat.ToldHealth(id) is not null, 2);
        var frost = await NockAndShoot(foe, Key.F);
        var frozen = await WaitUntil(() => combat.StatusesOf(id) is { IsFrozen: true }, 6);
        var looks = Play!.GetNodeOrNull(Sanzen.World.AbilityLooks.NodeName);
        var iced = await WaitUntil(() => AbilityLooksCheck.Near(looks, "Ice", foe.GlobalPosition, 0.6f) == 1, 2); // il ghiaccio a cubetti (SNZ-374)
        await WaitStep("f-congelato");

        // R incocca il fuoco: scongela e brucia, e la vita scende coi colpi della bruciatura.
        var health = combat.ToldHealth(id) ?? 0;
        var fire = await NockAndShoot(foe, Key.R);
        var lives = new List<int>();
        var (burning, flames, shattered) = (false, false, false);
        await WaitUntil(
            () =>
            {
                flames |= AbilityLooksCheck.Near(looks, "Flames", foe.GlobalPosition, 0.6f) == 1;
                shattered |= looks?.GetNodeOrNull<Sanzen.World.ShardSwarm>("Shards")?.Count > 0;
                if (combat.ToldHealth(id) is { } life && (lives.Count == 0 ? life != health : lives[^1] != life))
                {
                    lives.Add(life);
                }

                burning |= combat.StatusesOf(id) is { IsBurning: true, IsFrozen: false };
                return burning && lives.Count >= 3 && flames && shattered;
            },
            8);
        var told = int.Parse(await WaitStep("f-bruciato"), CultureInfo.InvariantCulture);
        Log($"frecce di Enea: ghiaccio {frost}, fuoco {fire}, congelato {frozen}, in fiamme {burning}, vite viste {string.Join(", ", lives)} (da {health}; l'ospite {told})");
        Check(frost.Nocked == "frost_arrow" && frost.Shot == "frost_arrow" && frost.After is null, $"F incocca la freccia di ghiaccio, il tiro la porta e l'arco torna normale ({frost})");
        Check(fire.Nocked == "fire_arrow" && fire.Shot == "fire_arrow" && fire.After is null, $"R incocca la freccia di fuoco, il tiro la porta e l'arco torna normale ({fire})");
        Check(frozen, "Enea vede il goblin congelato, come l'ha deciso l'ospite");
        Check(iced && shattered && flames, $"Enea vede il ghiaccio sul goblin congelato, i suoi pezzi quando il fuoco lo scongela e le fiammelle (ghiaccio {iced}, pezzi {shattered}, fiammelle {flames})");
        Check(burning && lives.Count >= 3, $"Enea vede il goblin scongelato e in fiamme, con la vita che scende coi colpi della bruciatura ({string.Join(", ", lives)}, da {health})");
        Step("f-visto");
        await WaitStep("f-tolto");
        Check(await WaitUntil(() => !Match.Entities.ContainsKey(entity), 5), "tolto dall'ospite, il goblin delle frecce sparisce");
    }

    // Incocca col tasto, mira al goblin, tende per un secondo e rilascia: la freccia incoccata, quella partita e quella che resta sull'arco dopo.
    private async Task<(string? Nocked, string? Shot, string? After)> NockAndShoot(Foe foe, Key key)
    {
        var player = Play!.PlayerCombat;
        foreach (var pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
            Input.FlushBufferedEvents();
        }

        await NextFrame();
        var nocked = player.Nocked?.Value;
        var camera = Play.Camera;
        for (var pass = 0; pass < 3; pass++)
        {
            var center = foe.GetNode<Hurtbox>("Hurtbox").Center;
            var offset = center - camera.GlobalPosition;
            camera.SetLook(Mathf.Atan2(-offset.X, -offset.Z), Mathf.Atan2(offset.Y, new Vector2(offset.X, offset.Z).Length()));
            await Delay(0.1);
        }

        Input.ActionPress("attack");
        await Delay(1.0);
        Input.ActionRelease("attack");
        await Delay(0.2);
        return (nocked, player.LastShot is { IsSuccess: true } shot ? shot.Value.AbilityId.Value : null, player.Nocked?.Value);
    }
}
