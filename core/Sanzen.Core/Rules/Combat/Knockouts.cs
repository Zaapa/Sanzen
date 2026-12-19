using System.Numerics;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Il KO prima della morte, e i compagni che rianimano (SNZ-203). A vita zero un personaggio con un compagno in piedi nella partita va KO
/// (<see cref="Combatant.CanGoDown"/>, che <see cref="Allow"/> tiene aggiornato, e <see cref="Damage"/>): resta a terra per
/// <c>knockout.seconds</c>. Un compagno vicino (<c>knockout.rescueReach</c>) che tiene premuto per <c>knockout.rescueSeconds</c> lo rialza con
/// <c>knockout.rescueHealthShare</c> della vita (<see cref="PlayerRescued"/>); staccarsi, allontanarsi o venire colpiti interrompe. Se il tempo
/// finisce, o se non resta nessuno in piedi, muore come sempre (<see cref="PlayerKilled"/>, SNZ-42), ucciso da chi l'aveva messo KO. Un colpo
/// mentre è KO lo uccide subito (<see cref="Damage"/>). Lo stato è solo di chi decide; non si salva.
/// </summary>
public sealed class Knockouts
{
    private readonly Dictionary<Guid, Downed> _down = [];
    private readonly Dictionary<Guid, Holding> _holds = [];
    private readonly List<Guid> _due = [];
    private readonly List<Guid> _dropped = [];

    /// <summary>
    /// Se nel luogo <paramref name="locationId"/> almeno un giocatore di <paramref name="players"/> è in piedi, né KO né morto (SNZ-399: se no lo
    /// scontro col boss di quel luogo è perso). Chi sta in un altro luogo non conta.
    /// </summary>
    public static bool AnyoneStanding(IEnumerable<Combatant> players, string locationId)
    {
        ArgumentNullException.ThrowIfNull(players);
        return players.Any(player => player.LocationId == locationId && IsStanding(player));
    }

    /// <summary>Quanti sono KO.</summary>
    public int Count => _down.Count;

    /// <summary>Se il personaggio è KO.</summary>
    public bool IsDown(Guid characterId) => _down.ContainsKey(characterId);

    /// <summary>Quanti secondi di KO restano al personaggio prima di morire, o <c>null</c> se non è KO.</summary>
    public double? SecondsLeft(Guid characterId) => _down.TryGetValue(characterId, out var downed) ? downed.SecondsLeft : null;

    /// <summary>Il compagno che <paramref name="rescuerId"/> sta rianimando, o <c>null</c>.</summary>
    public Guid? Rescuing(Guid rescuerId) => _holds.TryGetValue(rescuerId, out var hold) ? hold.TargetId : null;

    /// <summary>Chi sta rianimando <paramref name="targetId"/>; <c>null</c> se nessuno.</summary>
    public Guid? RescuerOf(Guid targetId)
    {
        foreach (var (rescuer, holding) in _holds)
        {
            if (holding.TargetId == targetId)
            {
                return rescuer;
            }
        }

        return null;
    }

    /// <summary>Da quanti secondi <paramref name="rescuerId"/> tiene premuto per rianimare, o <c>null</c> se non sta rianimando.</summary>
    public double? HeldSeconds(Guid rescuerId) => _holds.TryGetValue(rescuerId, out var hold) ? hold.Seconds : null;

    /// <summary>Il personaggio è andato KO per un colpo di <paramref name="killerId"/>: muore fra <paramref name="seconds"/> secondi. Chi è già KO non ricomincia.</summary>
    public void Down(Guid characterId, Guid killerId, double seconds) => _down.TryAdd(characterId, new Downed(Math.Max(0, seconds), killerId));

    /// <summary>
    /// <paramref name="rescuer"/> comincia a rianimare <paramref name="target"/>, o continua se lo stava già facendo; <c>null</c> se sì, se no il
    /// perché (<see cref="KnockoutErrorCodes"/>), e chi rianimava un altro smette.
    /// </summary>
    public string? Hold(Combatant rescuer, Combatant target, KnockoutParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(rescuer);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(parameters);
        if (WhyNot(rescuer, target, parameters) is { } why)
        {
            _holds.Remove(rescuer.Id);
            return why;
        }

        if (!_holds.TryGetValue(rescuer.Id, out var hold) || hold.TargetId != target.Id)
        {
            _holds[rescuer.Id] = new Holding(target.Id);
        }

        return null;
    }

    /// <summary>
    /// Se <paramref name="rescuer"/> può rianimare <paramref name="target"/> adesso: <c>null</c> se sì, se no il perché. Nessuno rianima se stesso,
    /// chi è KO o morto non rianima, e si rianima solo chi è KO, nello stesso luogo e entro <c>knockout.rescueReach</c>.
    /// </summary>
    public string? WhyNot(Combatant rescuer, Combatant target, KnockoutParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(rescuer);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(parameters);
        return rescuer.Id == target.Id ? KnockoutErrorCodes.Self
            : rescuer.Team != CombatTeam.Players || rescuer.Health.IsDead || rescuer.Health.IsDown ? KnockoutErrorCodes.RescuerHelpless
            : target.Team != CombatTeam.Players || !target.Health.IsDown || !IsDown(target.Id) ? KnockoutErrorCodes.NotDown
            : rescuer.LocationId != target.LocationId || Vector3.Distance(rescuer.Position, target.Position) > parameters.RescueReach ? KnockoutErrorCodes.TooFar
            : null;
    }

    /// <summary><paramref name="rescuerId"/> si stacca: la rianimazione si perde, e chi ricomincia riparte da zero.</summary>
    public void Release(Guid rescuerId) => _holds.Remove(rescuerId);

    /// <summary><paramref name="combatantId"/> è stato colpito: se stava rianimando, smette.</summary>
    public void Interrupt(Guid combatantId) => _holds.Remove(combatantId);

    /// <summary>Il personaggio non c'è più (è uscito) o è morto: non è più KO, non rianima e non è rianimato.</summary>
    public void Forget(Guid characterId)
    {
        _down.Remove(characterId);
        _holds.Remove(characterId);
        DropHoldsOn(characterId);
    }

    /// <summary>
    /// Chi può andare KO (<see cref="Combatant.CanGoDown"/>): ogni personaggio che ha nella partita un compagno in piedi, né KO né morto. Da soli
    /// nessuno.
    /// </summary>
    public static void Allow(CombatState combat, KnockoutParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(combat);
        ArgumentNullException.ThrowIfNull(parameters);
        var all = combat.All;
        var standing = 0;
        for (var index = 0; index < all.Count; index++)
        {
            standing += IsStanding(all[index]) ? 1 : 0;
        }

        for (var index = 0; index < all.Count; index++)
        {
            var combatant = all[index];
            if (combatant.Team == CombatTeam.Players)
            {
                combatant.CanGoDown = standing - (IsStanding(combatant) ? 1 : 0) > 0;
                combatant.SparedWhenDown = parameters.Enemies == KnockoutParameters.EnemiesIgnore;
            }
        }
    }

    /// <summary>
    /// Se un nemico va ancora dietro a un personaggio (<c>knockout.enemies</c>): chi non è KO sempre; chi è KO con <c>always</c>, o con
    /// <c>engaged</c> se quel nemico lo stava già colpendo (<paramref name="isEngaged"/>), e con <c>ignore</c> mai.
    /// </summary>
    public static bool Hunts(string enemies, bool isDown, bool isEngaged) =>
        !isDown || enemies == KnockoutParameters.EnemiesAlways || (enemies == KnockoutParameters.EnemiesEngaged && isEngaged);

    /// <summary>
    /// Passano <paramref name="seconds"/> secondi: chi rianima da abbastanza rialza (<see cref="PlayerRescued"/>), chi si è allontanato o non
    /// può più smette; a chi finisce il tempo, e a tutti quelli KO se nessuno è più in piedi, <see cref="PlayerKilled"/>. Poi <see cref="Allow"/>.
    /// </summary>
    public void Step(double seconds, CombatState combat, KnockoutParameters parameters, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(combat);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(publish);
        if (_down.Count > 0)
        {
            StepRescues(seconds, combat, parameters, publish);
            StepClocks(seconds, combat, publish);
        }

        Allow(combat, parameters);
    }

    private void StepRescues(double seconds, CombatState combat, KnockoutParameters parameters, Action<IDomainEvent> publish)
    {
        _dropped.Clear();
        _due.Clear();
        foreach (var (rescuerId, hold) in _holds)
        {
            if (!combat.TryGet(rescuerId, out var rescuer) || !combat.TryGet(hold.TargetId, out var target) || WhyNot(rescuer, target, parameters) is not null)
            {
                _dropped.Add(rescuerId);
            }
            else if (hold.Seconds + seconds >= parameters.RescueSeconds)
            {
                _due.Add(rescuerId);
            }
        }

        foreach (var rescuerId in _dropped)
        {
            _holds.Remove(rescuerId);
        }

        foreach (var hold in _holds.Values)
        {
            hold.Seconds += seconds;
        }

        foreach (var rescuerId in _due)
        {
            if (_holds.Remove(rescuerId, out var hold) && _down.Remove(hold.TargetId) && combat.TryGet(hold.TargetId, out var target))
            {
                DropHoldsOn(hold.TargetId);
                target.Health.Rescue((int)Math.Round(target.Health.Max * parameters.RescueHealthShare, MidpointRounding.AwayFromZero));
                publish(new PlayerRescued(target.Id, rescuerId, target.Health.Current));
            }
        }
    }

    private void StepClocks(double seconds, CombatState combat, Action<IDomainEvent> publish)
    {
        _due.Clear();
        var anyoneStanding = false;
        var all = combat.All;
        for (var index = 0; index < all.Count; index++)
        {
            anyoneStanding |= IsStanding(all[index]);
        }

        foreach (var (characterId, downed) in _down)
        {
            if (!anyoneStanding || downed.SecondsLeft - seconds <= 0 || !combat.TryGet(characterId, out _))
            {
                _due.Add(characterId);
            }
        }

        foreach (var downed in _down.Values)
        {
            downed.SecondsLeft -= seconds;
        }

        foreach (var characterId in _due)
        {
            var killerId = _down[characterId].KillerId;
            Forget(characterId);
            if (!combat.TryGet(characterId, out var dead) || !dead.Health.IsDown)
            {
                continue; // è uscito, o la sua vita non è più quella di un KO
            }

            dead.Health.Finish();
            publish(combat.TryGet(killerId, out var killer) ? Damage.DeathOf(dead, killer) : new PlayerKilled(dead.Id, killerId, dead.LocationId, dead.Position) { VictimTags = dead.Tags });
        }
    }

    private void DropHoldsOn(Guid targetId)
    {
        _dropped.Clear();
        foreach (var (rescuerId, hold) in _holds)
        {
            if (hold.TargetId == targetId)
            {
                _dropped.Add(rescuerId);
            }
        }

        foreach (var rescuerId in _dropped)
        {
            _holds.Remove(rescuerId);
        }
    }

    private static bool IsStanding(Combatant combatant) => combatant.Team == CombatTeam.Players && !combatant.Health.IsDead && !combatant.Health.IsDown;

    private sealed class Downed(double secondsLeft, Guid killerId)
    {
        public double SecondsLeft { get; set; } = secondsLeft;

        public Guid KillerId { get; } = killerId;
    }

    private sealed class Holding(Guid targetId)
    {
        public Guid TargetId { get; } = targetId;

        public double Seconds { get; set; }
    }
}
