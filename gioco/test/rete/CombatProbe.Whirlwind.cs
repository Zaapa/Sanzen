using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Models;
using Foe = Sanzen.Gameplay.Enemies.Enemy;

namespace Sanzen.Tests.Net;

/// <summary>
/// Il turbine in rete (SNZ-299), nella partita dei nemici, dopo gli stati: l'ospite fa nascere un goblin congelato (così sta dove lo mette e non
/// attacca) a un metro e mezzo da Dario, e Dario usa il turbine col secondo posto (F). Lo decide l'ospite: due colpi da Dario sul goblin, ai loro
/// istanti, e l'ultimo lo spinge via; e l'ospite, che è «gli altri», vede la pedina di Dario girare col gesto del turbine. Dario, che non decide
/// niente, va a metà passo finché gira, e vede la vita del goblin scendere due volte e il goblin spostarsi, come l'ha deciso l'ospite.
/// </summary>
public partial class CombatProbe
{
    private static readonly AbilityId Whirlwind = new("whirlwind");
    private static readonly Vector3 WhirlFoeOffset = new(1.5f, 0f, 0f);

    private async Task WhirlwindOnTheHost()
    {
        var simulation = _main.Simulation!;
        var species = simulation.Content.Species.All[0];
        var stage = species.Stages[0];
        var at = Where(Dario) + WhirlFoeOffset;
        var foe = Play!.Enemies.Spawn!(Foe.DetailOf(species.Id, stage.Id, Guid.NewGuid()), at, 0f);
        if (foe is null)
        {
            Check(false, "il goblin del turbine non nasce");
            return;
        }

        (foe.Home, foe.Patrol, foe.Tactics) = (at, [], null);
        foe.Combatant.Statuses.Freeze(30, simulation.Content.Parameters.Status);
        var entity = Match.Entities.First(pair => pair.Value == foe).Key;
        var darioId = IdOf(Dario)!.Value;
        var hits = new List<int>();
        void OnHit(Sanzen.Core.Events.CombatantDamaged damaged)
        {
            if (damaged.TargetId == foe.Combatant.Id && damaged.SourceId == darioId)
            {
                hits.Add(damaged.Amount);
            }
        }

        var pawn = Pawn(Dario);
        var (shown, gesture) = (0, (string?)null);
        void OnShown(AbilityId ability)
        {
            if (ability == Whirlwind)
            {
                (shown, gesture) = (shown + 1, pawn.Animator.Motion?.Hit);
            }
        }

        _main.GameEvents.CombatantDamaged += OnHit;
        pawn.AbilityUsed += OnShown;
        var health = foe.Combatant.Health.Current;
        var from = (foe.GlobalPosition - Where(Dario)) with { Y = 0f };
        Step("w-nato", $"{entity} {foe.Combatant.Id:D}");
        await WaitStep("w-usato");
        var done = await WaitUntil(() => hits.Count >= 2 && foe.KnockedBack > 0, 4);
        await Delay(0.5);
        _main.GameEvents.CombatantDamaged -= OnHit;
        pawn.AbilityUsed -= OnShown;
        var to = (foe.GlobalPosition - Where(Dario)) with { Y = 0f };
        var expected = pawn.Animator.Motion?.Has(simulation.Content.Abilities.Get(Whirlwind).Gesture!) == true
            ? simulation.Content.Abilities.Get(Whirlwind).Gesture! : CharacterMotion.Attack;
        Log($"turbine sull'ospite: colpi {string.Join(", ", hits)}, spinte {foe.KnockedBack}, da {from.Length():0.00} a {to.Length():0.00} m, gesto {gesture} ({shown})");
        Check(done && hits.Count == 2 && hits.All(each => each > 0) && foe.Combatant.Health.Current == health - hits.Sum(),
            $"sull'ospite il turbine di Dario colpisce il goblin due volte ({string.Join(", ", hits)}; vita {health} -> {foe.Combatant.Health.Current})");
        Check(foe.KnockedBack == 1 && to.Length() >= from.Length() + 0.6f, $"sull'ospite l'ultimo colpo spinge via il goblin ({foe.KnockedBack}, da {from.Length():0.00} a {to.Length():0.00} m)");
        Check(shown == 1 && gesture?.StartsWith(expected, StringComparison.Ordinal) == true, $"l'ospite vede la pedina di Dario girare ({shown} gesti, {gesture}, atteso {expected})");
        Step("w-colpito", $"{foe.Combatant.Health.Current} {foe.GlobalPosition.X.ToString(CultureInfo.InvariantCulture)} {foe.GlobalPosition.Z.ToString(CultureInfo.InvariantCulture)}");
        await WaitStep("w-visto");
        Match.RemoveEntity(foe);
        Step("w-tolto");
    }

    private async Task WhirlwindOfDario()
    {
        var born = (await WaitStep("w-nato")).Split(' ');
        var (entity, id) = (int.Parse(born[0], CultureInfo.InvariantCulture), Guid.Parse(born[1]));
        await WaitUntil(() => Match.Entities.GetValueOrDefault(entity) is Foe, 5);
        var combat = Match.Combat!;
        if (Match.Entities.GetValueOrDefault(entity) is not Foe foe)
        {
            Check(false, "il goblin del turbine non compare");
            Step("w-usato");
            return;
        }

        await WaitUntil(() => combat.ToldHealth(id) is not null, 2);
        var (health, start) = (combat.ToldHealth(id) ?? 0, foe.GlobalPosition);
        var uses = Play!.PlayerCombat.AbilityUses;
        foreach (var pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F, Keycode = Key.F, Pressed = pressed });
            Input.FlushBufferedEvents();
        }

        var spinning = (Uses: Play.PlayerCombat.AbilityUses - uses, Pulsing: Play.PlayerCombat.IsPulsing, Pace: Play.PlayerCombat.PaceShare,
            Struck: Play.PlayerCombat.Attack() is { IsSuccess: true });
        Step("w-usato");
        var lives = new List<int>();
        await WaitUntil(
            () =>
            {
                if (combat.ToldHealth(id) is { } life && life != (lives.Count == 0 ? health : lives[^1]))
                {
                    lives.Add(life);
                }

                return lives.Count >= 2;
            },
            4);
        var told = (await WaitStep("w-colpito")).Split(' ');
        var (hostHealth, hostAt) = (int.Parse(told[0], CultureInfo.InvariantCulture), new Vector3(float.Parse(told[1], CultureInfo.InvariantCulture), 0f, float.Parse(told[2], CultureInfo.InvariantCulture)));
        var moved = await WaitUntil(() => ((foe.GlobalPosition - hostAt) with { Y = 0f }).Length() < 0.3f, 3);
        Log($"turbine di Dario: usato {spinning}, vite viste {string.Join(", ", lives)} (da {health}), il goblin da {start} a {foe.GlobalPosition}");
        Check(spinning.Uses == 1 && spinning.Pulsing && spinning.Pace < 0.99f, $"F usa il turbine e Dario gira a metà passo ({spinning})");
        Check(!spinning.Struck, "girando, l'attacco normale di Dario parte e va all'ospite");
        Check(lives.Count == 2 && lives[^1] == hostHealth && lives[0] < health, $"Dario vede la vita del goblin scendere due volte come l'ha decisa l'ospite (viste {string.Join(", ", lives)}, da {health}; l'ospite {hostHealth})");
        Check(moved && ((foe.GlobalPosition - start) with { Y = 0f }).Length() >= 0.6f, $"Dario vede il goblin spinto via ({start} -> {foe.GlobalPosition}; sull'ospite {hostAt})");
        Step("w-visto");
        await WaitStep("w-tolto");
        Check(await WaitUntil(() => !Match.Entities.ContainsKey(entity), 5), "tolto dall'ospite, il goblin del turbine sparisce");
    }
}
