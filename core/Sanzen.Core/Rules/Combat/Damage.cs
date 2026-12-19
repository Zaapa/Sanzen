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
    /// <summary>
    /// Se un colpo di <paramref name="attacker"/> può ferire <paramref name="target"/>: solo una parte diversa (niente fuoco amico), e un oggetto solo un
    /// giocatore; e nessuno dei due al riparo nella stanza di riposo (SNZ-171, <see cref="Combatant.IsSheltered"/>).
    /// </summary>
    public static bool CanHurt(Combatant attacker, Combatant target)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        if (attacker.IsSheltered || target.IsSheltered)
        {
            return false;
        }

        return target.Team == CombatTeam.Objects ? attacker.Team == CombatTeam.Players : attacker.Team != target.Team;
    }

    /// <summary>
    /// Se il colpo di <paramref name="attacker"/> che ha appena raggiunto <paramref name="target"/> gli lascia uno stato (SNZ-301, la bruciatura e il
    /// ghiaccio delle frecce): solo chi può ferire e non è un oggetto, vivo, non protetto (D-42) e che non lo schiva, nemmeno vedendolo arrivare adesso.
    /// </summary>
    public static bool Afflicts(Combatant attacker, Combatant target)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        return target.Team != CombatTeam.Objects && CanHurt(attacker, target) && !target.Health.IsDead && target.ProtectedSeconds <= 0 && target.DodgeSecondsLeft <= 0;
    }

    /// <summary>
    /// I punti di un colpo di <paramref name="attacker"/> su <paramref name="target"/>, col moltiplicatore <paramref name="scale"/> e, se il bersaglio è
    /// scoperto (SNZ-40, <see cref="Combatant.TakenScale"/>), col suo.
    /// </summary>
    public static int Amount(Combatant attacker, Combatant target, double scale)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        var dealt = (int)Math.Round(attacker.Stats.Value(StatId.Damage) * scale * target.TakenScale, MidpointRounding.AwayFromZero);
        return Math.Max(0, dealt - target.Stats.Rounded(StatId.DamageReduction));
    }

    /// <summary>
    /// <paramref name="target"/> subisce <paramref name="amount"/> punti da <paramref name="attacker"/>: si
    /// pubblica <see cref="CombatantDamaged"/> e, se muore con questo colpo, <see cref="EnemyKilled"/> o
    /// <see cref="PlayerKilled"/>. Chi è già morto non subisce più
    /// niente, e nemmeno chi è protetto (<see cref="Combatant.ProtectedSeconds"/>, D-42). Chi sta schivando (SNZ-113,
    /// <see cref="Combatant.DodgeSecondsLeft"/>) non perde niente, e si pubblica <see cref="CombatantDodged"/>; un nemico che vede arrivare il colpo
    /// può cominciare a schivarlo adesso (SNZ-223, <see cref="Combatant.Evade"/>). Lo scudo alzato di chi è colpito
    /// (SNZ-190, <see cref="ShieldGuard"/>) para i colpi da davanti: ne toglie una parte, o con la parata perfetta tutto, e allora chi ha colpito
    /// barcolla e il prossimo colpo di chi ha parato è un contrattacco (<see cref="Combatant.Riposte"/>); <see cref="CombatantDamaged.Guard"/> lo dice. Il colpo su un giocatore
    /// lontano si decide quando lo vede lui (<see cref="Combatant.BlowDelaySeconds"/>). Un personaggio che può andare KO (SNZ-203, <see cref="Combatant.CanGoDown"/>)
    /// a vita zero non muore: va KO, e si pubblica <see cref="PlayerDowned"/>; se è già KO, il colpo lo uccide. Il colpo su chi un compagno protegge
    /// (SNZ-300, il balzo del protettore) lo prende chi protegge, parato da qualunque lato e senza spendere stamina (<see cref="Shield"/>). L'esito dice i
    /// punti persi adesso.
    /// </summary>
    public static int Deal(Combatant attacker, Combatant target, int amount, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(publish);
        if (target.Health.IsDead || target.ProtectedSeconds > 0 || target.IsSheltered)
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
        // Un colpo partito prima che entrasse nella stanza di riposo (SNZ-171) non lo raggiunge più.
        if (target.Health.IsDead || target.IsSheltered)
        {
            return 0;
        }

        // Protetto (SNZ-300): anche a terra da KO, ma non mentre schiva, che non lo prenderebbe.
        if (target.DodgeSecondsLeft <= 0 && target.Statuses.CoverOf(target, attacker) is { } guardian)
        {
            Covered(attacker, target, publish);
            Shield(attacker, guardian, amount, publish);
            return 0;
        }

        // Chi è KO e viene colpito ancora muore (SNZ-203), salvo i colpi dei nemici se li lasciano stare: non schiva e non para.
        if (target.Health.IsDown)
        {
            if (target.SparedWhenDown && attacker.Team == CombatTeam.Enemies)
            {
                return 0; // knockout.enemies = ignore (SNZ-210): i nemici lasciano stare chi è KO, anche col colpo già partito
            }

            target.Health.Finish();
            publish(new CombatantDamaged(target.Id, attacker.Id, 0, 0));
            publish(DeathOf(target, attacker));
            return 0;
        }

        // Un nemico può vedere arrivare il colpo e schivarlo (SNZ-223): da lì vale come il dash.
        if (target.DodgeSecondsLeft <= 0 && target.Evade is { } evade && evade(attacker) is var evading && evading > 0)
        {
            target.Dodge(evading);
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
        return Wound(attacker, target, amount, guard, burn: false, publish);
    }

    /// <summary>
    /// Un colpo della bruciatura (SNZ-298, <see cref="CombatStatuses"/>): <paramref name="target"/> perde <paramref name="amount"/> punti, messi in conto
    /// a <paramref name="attacker"/>. È danno e basta: non si schiva, non si para, non aspetta chi è lontano; chi è morto o protetto (D-42) non perde
    /// niente. Si pubblica <see cref="CombatantDamaged"/> con <see cref="CombatantDamaged.Burn"/>, e la morte o il KO come per ogni colpo.
    /// </summary>
    public static int Scorch(Combatant attacker, Combatant target, int amount, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(publish);
        if (target.Health.IsDead || target.ProtectedSeconds > 0 || target.IsSheltered || (target.Health.IsDown && target.SparedWhenDown && attacker.Team == CombatTeam.Enemies))
        {
            return 0;
        }

        if (target.Health.IsDown)
        {
            target.Health.Finish();
            publish(new CombatantDamaged(target.Id, attacker.Id, 0, 0) { Burn = true });
            publish(DeathOf(target, attacker));
            return 0;
        }

        return Wound(attacker, target, amount, GuardOutcome.None, burn: true, publish);
    }

    /// <summary>
    /// Il colpo di <paramref name="attacker"/> su <paramref name="sheltered"/> l'ha preso al suo posto chi lo proteggeva (SNZ-298, lo stato «protetto»):
    /// a lui non toglie niente, e si pubblica <see cref="CombatantDamaged"/> senza punti, con <see cref="GuardOutcome.Covered"/>, che mostra la parola
    /// «Protetto». Il colpo su chi protegge lo decide chi lo chiama.
    /// </summary>
    public static void Covered(Combatant attacker, Combatant sheltered, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(sheltered);
        ArgumentNullException.ThrowIfNull(publish);
        if (!sheltered.Health.IsDead)
        {
            publish(new CombatantDamaged(sheltered.Id, attacker.Id, 0, sheltered.Health.Current) { Guard = GuardOutcome.Covered });
        }
    }

    /// <summary>
    /// Il colpo di <paramref name="attacker"/> diretto a un compagno lo prende <paramref name="guardian"/>, che lo protegge (SNZ-300, docs/ABILITA_CLASSE.md
    /// §2.3): come un colpo parato dallo scudo (<see cref="GuardDef.Reduction"/>), ma da qualunque lato e senza costo di stamina (l'ha pagata il balzo);
    /// senza scudo lo prende intero. Chi è protetto (D-42) non perde niente. L'esito dice i punti persi.
    /// </summary>
    public static int Shield(Combatant attacker, Combatant guardian, int amount, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(guardian);
        ArgumentNullException.ThrowIfNull(publish);
        if (guardian.Health.IsDead || guardian.ProtectedSeconds > 0 || guardian.IsSheltered)
        {
            return 0;
        }

        return Wound(attacker, guardian, guardian.Guard?.Reduce(amount) ?? amount, GuardOutcome.None, burn: false, publish);
    }

    // Il colpo arriva: la vita, il KO o la morte, e il fatto. Chi non si rompe (il manichino, SNZ-252) non perde vita, ma il colpo dice il danno vero.
    private static int Wound(Combatant attacker, Combatant target, int amount, GuardOutcome guard, bool burn, Action<IDomainEvent> publish)
    {
        var lost = target.IsUnbreakable ? 0 : target.Health.Lose(amount);
        var goesDown = target.Health.Current <= 0 && target.Team == CombatTeam.Players && target.CanGoDown;
        if (goesDown)
        {
            target.Health.Down(); // prima del colpo: chi lo sente sa già che è KO, non morto
        }

        publish(new CombatantDamaged(target.Id, attacker.Id, target.IsUnbreakable ? amount : lost, target.Health.Current) { Guard = guard, Burn = burn });
        if (goesDown)
        {
            publish(new PlayerDowned(target.Id, attacker.Id, target.LocationId, target.Position));
        }
        else if (target.Health.IsDead)
        {
            publish(DeathOf(target, attacker));
        }

        return lost;
    }

    // Chi uccide un personaggio se lo ricorda (SNZ-21). Il nemico morto dice la sua specie, il suo stadio e se è un boss (SNZ-365).
    internal static IDomainEvent DeathOf(Combatant dead, Combatant killer)
    {
        if (dead.Team != CombatTeam.Players)
        {
            return new EnemyKilled(dead.LocationId, dead.Position, dead.ExperienceReward)
            {
                EnemyId = dead.Id,
                KillerId = killer.Id,
                Species = dead.Species,
                Stage = dead.Stage,
                IsBoss = dead.Rank == StageRank.Boss,
            };
        }

        killer.Remember(dead.Id);
        return new PlayerKilled(dead.Id, killer.Id, dead.LocationId, dead.Position) { KillerSpecies = killer.Species, KillerStage = killer.Stage, VictimTags = dead.Tags };
    }
}
