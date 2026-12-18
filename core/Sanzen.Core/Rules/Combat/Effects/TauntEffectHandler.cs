using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>
/// L'effetto <c>taunt</c> (SNZ-300): chi è della parte dei nemici di chi l'ha usato, vivo, entro il raggio dal punto (<see cref="EffectContext.From"/>,
/// o chi l'ha usato) è provocato da lui (<see cref="CombatStatuses.Taunt"/>, coi parametri degli stati per il boss). Non i compagni, non gli oggetti.
/// </summary>
/// <param name="status">I parametri degli stati.</param>
public sealed class TauntEffectHandler(StatusParameters status) : EffectHandler<TauntEffectDef>
{
    private readonly StatusParameters _status = status ?? throw new ArgumentNullException(nameof(status));

    protected override void Apply(TauntEffectDef effect, EffectContext context)
    {
        var (caster, target) = (context.Caster, context.Target);
        var from = context.From ?? caster.Position;
        var (x, z) = (target.Position.X - from.X, target.Position.Z - from.Z);
        if (target.Team == CombatTeam.Objects || !Damage.CanHurt(caster, target) || target.Health.IsDead || Math.Sqrt((x * x) + (z * z)) > effect.Radius)
        {
            return;
        }

        target.Statuses.Taunt(caster, effect.Seconds, _status);
    }
}
