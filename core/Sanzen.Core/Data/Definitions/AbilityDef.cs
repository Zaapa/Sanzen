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
    private const double MostWindupSeconds = 10;

    /// <summary>
    /// Per l'attacco di un nemico (SNZ-175): quanti secondi dopo l'inizio del gesto arriva il colpo, l'istante dell'animazione
    /// <c>attack</c> del suo aspetto (<c>asset/ELENCO.md</c>); <c>null</c> vale <c>enemies.windupSeconds</c>. Maggiore di 0.
    /// </summary>
    public double? WindupSeconds { get; init; }

    /// <summary>Per l'attacco di un nemico (SNZ-175): lo spostamento in avanti mentre attacca; <c>null</c> se resta dov'è. Vuole <see cref="WindupSeconds"/>.</summary>
    public LungeDef? Lunge { get; init; }

    /// <summary>
    /// Quanta stamina costa usarla (SNZ-246), a chi ne ha (<see cref="StaminaDef"/>): l'attacco di un'arma o un'abilità. 0 se non costa; al più
    /// <see cref="StaminaDef.Most"/>. Chi non ha stamina, come i nemici, la usa senza spendere niente.
    /// </summary>
    public double StaminaCost { get; init; }

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        Targeting.Validate(scope, "targeting");
        if (WindupSeconds is { } windup && !(windup is > 0 and <= MostWindupSeconds))
        {
            scope.Report("windupSeconds", ContentErrorCodes.OutOfRange, $"{windup.ToString(CultureInfo.InvariantCulture)} ∉ (0, {MostWindupSeconds.ToString(CultureInfo.InvariantCulture)}]");
        }

        if (Lunge is { } lunge)
        {
            lunge.Validate(scope, "lunge");
            if (WindupSeconds is null)
            {
                scope.Report("windupSeconds", ContentErrorCodes.MissingField, "lunge vuole l'istante del colpo");
            }
        }
        if (!(StaminaCost is >= 0 and <= StaminaDef.Most))
        {
            scope.Report("staminaCost", ContentErrorCodes.OutOfRange, $"{StaminaCost.ToString(CultureInfo.InvariantCulture)} ∉ [0, 10000]");
        }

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
