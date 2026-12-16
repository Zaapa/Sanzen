using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Il danno (ARCHITETTURA §11.7: una funzione sola sulle statistiche) e ciò che succede a chi lo subisce
/// (T-018): un colpo vale il danno di chi colpisce per il moltiplicatore dell'effetto, arrotondato, meno la
/// riduzione di chi lo subisce, mai sotto zero. I colpi non feriscono chi è della stessa parte (D-37). Chi
/// arriva a vita zero muore, e l'evento lo dice a chi reagisce (esperienza, morte, evoluzione, bottino):
/// il combattimento non li chiama.
/// </summary>
public static class Damage
{
    /// <summary>Se un colpo di <paramref name="attacker"/> può ferire <paramref name="target"/>: solo una parte diversa (niente fuoco amico), e un oggetto solo un giocatore.</summary>
    public static bool CanHurt(Combatant attacker, Combatant target)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        return target.Team == CombatTeam.Objects ? attacker.Team == CombatTeam.Players : attacker.Team != target.Team;
    }

    /// <summary>I punti di un colpo di <paramref name="attacker"/> su <paramref name="target"/>, col moltiplicatore <paramref name="scale"/>.</summary>
    public static int Amount(Combatant attacker, Combatant target, double scale)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        var dealt = (int)Math.Round(attacker.Stats.Value(StatId.Damage) * scale, MidpointRounding.AwayFromZero);
        return Math.Max(0, dealt - target.Stats.Rounded(StatId.DamageReduction));
    }

    /// <summary>
    /// <paramref name="target"/> subisce <paramref name="amount"/> punti da <paramref name="attacker"/>: si
    /// pubblica <see cref="CombatantDamaged"/> e, se muore con questo colpo, <see cref="EnemyKilled"/> o
    /// <see cref="PlayerKilled"/>. Chi è già morto non subisce più
    /// niente, e nemmeno chi è protetto (<see cref="Combatant.ProtectedSeconds"/>, D-42). Chi sta schivando (SNZ-113,
    /// <see cref="Combatant.DodgeSecondsLeft"/>) non perde niente, e si pubblica <see cref="CombatantDodged"/>. Lo scudo alzato di chi è colpito
    /// (SNZ-190, <see cref="ShieldGuard"/>) para i colpi da davanti: ne toglie una parte, o con la parata perfetta tutto, e allora chi ha colpito
    /// barcolla e il prossimo colpo di chi ha parato è un contrattacco (<see cref="Combatant.Riposte"/>); <see cref="CombatantDamaged.Guard"/> lo dice. Il colpo su un giocatore
    /// lontano si decide quando lo vede lui (<see cref="Combatant.BlowDelaySeconds"/>). L'esito dice i punti persi adesso.
    /// </summary>
    public static int Deal(Combatant attacker, Combatant target, int amount, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(publish);
        if (target.Health.IsDead || target.ProtectedSeconds > 0)
        {
            return 0;
        }

        if (target.BlowDelaySeconds > 0)
        {
            target.Await(new PendingBlow(attacker, amount, publish, target.BlowDelaySeconds));
            return 0;
        }

        return Settle(attacker, target, amount, publish);
    }

    /// <summary>Il colpo arriva davvero, adesso.</summary>
    internal static int Settle(Combatant attacker, Combatant target, int amount, Action<IDomainEvent> publish)
    {
        if (target.Health.IsDead)
        {
            return 0;
        }

        if (target.DodgeSecondsLeft > 0)
        {
            publish(new CombatantDodged(target.Id, attacker.Id));
            return 0;
        }

        var guard = target.Guard?.Meet(target.Position, target.Yaw, attacker.Position) ?? GuardOutcome.None;
        if (guard == GuardOutcome.Parried)
        {
            var parry = target.Guard!.Definition;
            attacker.Stagger(parry.StaggerSeconds);
            target.Riposte(parry.RiposteSeconds, parry.RiposteScale);
            publish(new CombatantDamaged(target.Id, attacker.Id, 0, target.Health.Current) { Guard = guard });
            return 0;
        }

        amount = guard == GuardOutcome.Blocked ? target.Guard!.Reduce(amount) : amount;
        var lost = target.IsUnbreakable ? 0 : target.Health.Lose(amount);
        publish(new CombatantDamaged(target.Id, attacker.Id, lost, target.Health.Current) { Guard = guard });
        if (target.Health.IsDead)
        {
            publish(DeathOf(target, attacker));
        }

        return lost;
    }

    // Chi uccide un personaggio se lo ricorda (SNZ-21).
    private static IDomainEvent DeathOf(Combatant dead, Combatant killer)
    {
        if (dead.Team != CombatTeam.Players)
        {
            return new EnemyKilled(dead.LocationId, dead.Position, dead.ExperienceReward) { EnemyId = dead.Id, KillerId = killer.Id };
        }

        killer.Remember(dead.Id);
        return new PlayerKilled(dead.Id, killer.Id, dead.LocationId, dead.Position) { KillerSpecies = killer.Species, KillerStage = killer.Stage, VictimTags = dead.Tags };
    }
}
