using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Il recupero nella stanza di riposo (SNZ-171, DG-13): a un personaggio al riparo (<see cref="Combatant.IsSheltered"/>), vivo e non KO, torna ogni
/// secondo la parte <see cref="DungeonRestParameters.HealthSharePerSecond"/> della vita massima, e le ricariche delle sue abilità scorrono
/// <see cref="DungeonRestParameters.CooldownRate"/> volte più in fretta. La vita è a punti interi: la parte che non fa ancora un punto si tiene
/// per il passo dopo, e si perde uscendo dal riparo.
/// </summary>
public sealed class RestRecovery(DungeonRestParameters parameters)
{
    private readonly DungeonRestParameters _parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));
    private readonly Dictionary<Guid, double> _owed = [];

    /// <summary>Passano <paramref name="deltaSeconds"/> secondi per <paramref name="combatant"/>, oltre al suo passo di sempre.</summary>
    public void Tick(Combatant combatant, double deltaSeconds)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        ArgumentOutOfRangeException.ThrowIfNegative(deltaSeconds);
        if (!combatant.IsSheltered || combatant.Team != CombatTeam.Players || combatant.Health.IsDead || combatant.Health.IsDown)
        {
            _owed.Remove(combatant.Id);
            return;
        }

        var health = combatant.Health;
        var owed = _owed.GetValueOrDefault(combatant.Id) + (health.Max * _parameters.HealthSharePerSecond * deltaSeconds);
        var whole = (int)Math.Floor(owed);
        if (whole > 0)
        {
            health.Restore(whole);
            owed -= whole;
        }

        _owed[combatant.Id] = health.Current >= health.Max ? 0 : owed;

        // Le ricariche: il passo di sempre le ha già fatte scorrere una volta.
        combatant.Abilities.Tick(deltaSeconds * (_parameters.CooldownRate - 1));
    }

    /// <summary>Dimentica chi non combatte più.</summary>
    public void Forget(Guid id) => _owed.Remove(id);
}
