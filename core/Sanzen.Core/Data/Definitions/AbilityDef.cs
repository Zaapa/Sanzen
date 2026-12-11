using System.Globalization;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un'abilità, da <c>gioco/dati/abilita.json</c> (ARCHITETTURA §8.1, §11.6, T-018): il
/// bersaglio, il tempo di ricarica e gli effetti, nell'ordine in cui si applicano. Un'abilità nuova con
/// forme ed effetti che esistono è solo una voce del file: nessun codice.
/// </summary>
/// <param name="Targeting">Il bersaglio: la forma e la sua misura.</param>
/// <param name="CooldownSeconds">Il tempo di ricarica, in secondi; 0 o più.</param>
/// <param name="Effects">Gli effetti, almeno uno.</param>
public sealed record AbilityDef(AbilityId Id, TargetingDef Targeting, double CooldownSeconds, IReadOnlyList<EffectDef> Effects) : IContentDef<AbilityId>
{
    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        Targeting.Validate(scope, "targeting");
        if (!(double.IsFinite(CooldownSeconds) && CooldownSeconds >= 0))
        {
            scope.Report("cooldownSeconds", ContentErrorCodes.OutOfRange, $"{CooldownSeconds.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
        }

        if (Effects.Count == 0)
        {
            scope.Report("effects", ContentErrorCodes.OutOfRange, "[] : serve almeno un effetto");
        }

        for (var index = 0; index < Effects.Count; index++)
        {
            var field = $"effects[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (Effects[index] is { } effect)
            {
                effect.Validate(scope, field);
            }
            else
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, "null non è un effetto");
            }
        }
    }
}
