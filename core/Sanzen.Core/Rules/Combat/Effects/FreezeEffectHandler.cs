using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>
/// L'effetto <c>freeze</c> (SNZ-301): chi è colpito davvero (<see cref="Damage.Afflicts"/>) prende il ghiaccio (<see cref="CombatStatuses.Freeze"/>, coi
/// parametri degli stati): congelato, o solo rallentato se è temprato, e il boss una carica del gelo (D5).
/// </summary>
/// <param name="status">I parametri degli stati.</param>
public sealed class FreezeEffectHandler(StatusParameters status) : EffectHandler<FreezeEffectDef>
{
    private readonly StatusParameters _status = status ?? throw new ArgumentNullException(nameof(status));

    protected override void Apply(FreezeEffectDef effect, EffectContext context)
    {
        if (Damage.Afflicts(context.Caster, context.Target))
        {
            context.Target.Statuses.Freeze(effect.Seconds, _status);
        }
    }
}
