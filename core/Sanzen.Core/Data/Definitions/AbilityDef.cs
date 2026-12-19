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

    /// <summary>
    /// Un'abilità a colpi (SNZ-299, il turbine): quanto dura, in secondi, da quando parte. 0 se colpisce una volta sola, quando parte; con
    /// <see cref="Pulses"/>, maggiore di 0 e al più <see cref="MostDurationSeconds"/>.
    /// </summary>
    public double DurationSeconds { get; init; }

    /// <summary>
    /// Un'abilità a colpi (SNZ-299): gli istanti dei colpi, in secondi da quando parte, in ordine e dentro <see cref="DurationSeconds"/>. A ogni colpo
    /// la forma si cerca di nuovo e gli effetti si applicano a chi c'è (<see cref="Rules.Combat.AbilityService.Pulse"/>); <c>null</c> se colpisce
    /// quando parte. Non con un proiettile.
    /// </summary>
    public IReadOnlyList<double>? Pulses { get; init; }

    /// <summary>Un'abilità a colpi (SNZ-299): a che parte dell'andatura va chi la usa finché dura, in (0, 1]; 1 se manca.</summary>
    public double PaceShare { get; init; } = 1;

    /// <summary>
    /// Il gesto con cui si vede, il nome di un'animazione dei personaggi (SNZ-299, <c>asset/ELENCO.md</c>): chi non la ha mostra il colpo di
    /// sempre. <c>null</c> se l'abilità non ha un gesto suo.
    /// </summary>
    public string? Gesture { get; init; }

    /// <summary>
    /// Il balzo (SNZ-374, la forma <c>ally</c>): quanti secondi dopo l'inizio il corpo si stacca da terra, l'istante in cui il gesto si stacca
    /// (<c>leap_guard</c> a 0,2 s, <c>asset/ELENCO.md</c>). Fino a lì si resta dove si è; il volo dura <see cref="FlightSeconds"/> e l'arrivo cade alla
    /// fine di <see cref="DurationSeconds"/>, quando il gesto tocca terra. 0 se si stacca subito; minore della durata.
    /// </summary>
    public double LiftSeconds { get; init; }

    /// <summary>Il balzo (SNZ-374): quanto dura il volo, da quando si stacca (<see cref="LiftSeconds"/>) all'arrivo.</summary>
    public double FlightSeconds => DurationSeconds - LiftSeconds;

    /// <summary>
    /// L'effetto a cubetti che parte col gesto, sul corpo di chi la usa (SNZ-374): il nome di un file di <c>asset/effetti</c>, come la scia del turbine
    /// (<c>abilita_turbine</c>); <c>null</c> se non ne ha uno.
    /// </summary>
    public string? GestureEffect { get; init; }

    /// <summary>
    /// Il balzo (SNZ-374): l'effetto a cubetti che parte all'arrivo, nel mondo, dove tocca terra (<c>abilita_onda</c>); <c>null</c> se non ne ha uno.
    /// Solo con la forma <c>ally</c>.
    /// </summary>
    public string? LandingEffect { get; init; }

    /// <summary>
    /// Una freccia da incoccare (SNZ-301, docs/ABILITA_CLASSE.md §6): il comando del suo posto non la usa ma la mette sull'arco
    /// (<see cref="Rules.Combat.ArrowNock"/>), e parte col tiro seguente al posto dell'attacco base, per un tiro solo (la persona, 18/12, D3). La ricarica
    /// e la stamina partono col tiro. Solo con la forma <c>projectile</c>.
    /// </summary>
    public bool Nocks { get; init; }

    /// <summary>Vero se colpisce a istanti suoi (<see cref="Pulses"/>) invece che quando parte.</summary>
    public bool IsPulsed => Pulses is { Count: > 0 };

    /// <summary>
    /// Fin dove arrivano gli effetti attorno al punto in cui si cercano i bersagli (SNZ-300, la forma <c>ally</c>: dall'atterraggio), in metri: il più
    /// lontano fra quelli dei suoi effetti (<see cref="EffectDef.Reach"/>); 0 se nessuno arriva attorno.
    /// </summary>
    public double Reach
    {
        get
        {
            var most = 0.0;
            for (var index = 0; index < Effects.Count; index++)
            {
                most = Math.Max(most, Effects[index]?.Reach ?? 0);
            }

            return most;
        }
    }

    /// <summary>Oltre, non è più un colpo ma uno stato.</summary>
    public const double MostDurationSeconds = 10;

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

        ValidatePulses(scope);
        if (Nocks && Targeting.Shape != TargetShape.Projectile)
        {
            scope.Report("nocks", ContentErrorCodes.InvalidValue, "si incocca solo una freccia: vuole la forma projectile");
        }

        if (Gesture is { } gesture && string.IsNullOrWhiteSpace(gesture))
        {
            scope.Report("gesture", ContentErrorCodes.InvalidValue, "il gesto vuoto: manca il nome dell'animazione");
        }

        ValidateLooks(scope);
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

    private void ValidatePulses(ValidationScope scope)
    {
        if (!(PaceShare is > 0 and <= 1))
        {
            scope.Report("paceShare", ContentErrorCodes.OutOfRange, $"{Format(PaceShare)} ∉ (0, 1]");
        }

        if (Pulses is null)
        {
            if (Targeting.IsLeap)
            {
                scope.Report("pulses", ContentErrorCodes.MissingField, "ally vuole il colpo dell'atterraggio: durationSeconds e pulses");
            }

            if (DurationSeconds != 0 || PaceShare != 1)
            {
                scope.Report("pulses", ContentErrorCodes.MissingField, "durationSeconds e paceShare valgono solo con pulses");
            }

            return;
        }

        if (!(DurationSeconds is > 0 and <= MostDurationSeconds))
        {
            scope.Report("durationSeconds", ContentErrorCodes.OutOfRange, $"{Format(DurationSeconds)} ∉ (0, {Format(MostDurationSeconds)}]");
            return; // senza durata i colpi non hanno dove stare
        }

        if (Pulses.Count == 0)
        {
            scope.Report("pulses", ContentErrorCodes.OutOfRange, "[] : serve almeno un colpo");
        }

        if (Targeting.Shape == TargetShape.Projectile)
        {
            scope.Report("pulses", ContentErrorCodes.InvalidValue, "un proiettile colpisce quando arriva, non a colpi");
        }

        var previous = 0.0;
        for (var index = 0; index < Pulses.Count; index++)
        {
            var pulse = Pulses[index];
            if (!(pulse >= previous && pulse <= DurationSeconds && double.IsFinite(pulse)) || (index > 0 && pulse == previous))
            {
                scope.Report($"pulses[{index.ToString(CultureInfo.InvariantCulture)}]", ContentErrorCodes.OutOfRange,
                    $"{Format(pulse)} ∉ ({Format(previous)}, {Format(DurationSeconds)}]: i colpi vanno in ordine, dentro la durata");
                return;
            }

            previous = pulse;
        }
    }

    // Il distacco del balzo e gli effetti a cubetti (SNZ-374).
    private void ValidateLooks(ValidationScope scope)
    {
        if (LiftSeconds != 0 && !Targeting.IsLeap)
        {
            scope.Report("liftSeconds", ContentErrorCodes.InvalidValue, "si stacca da terra solo il balzo: vuole la forma ally");
        }
        else if (!(LiftSeconds >= 0 && LiftSeconds < DurationSeconds) && Targeting.IsLeap && DurationSeconds > 0)
        {
            scope.Report("liftSeconds", ContentErrorCodes.OutOfRange, $"{Format(LiftSeconds)} ∉ [0, {Format(DurationSeconds)}): si stacca prima di arrivare");
        }

        if (GestureEffect is { } gesture && string.IsNullOrWhiteSpace(gesture))
        {
            scope.Report("gestureEffect", ContentErrorCodes.InvalidValue, "l'effetto vuoto: manca il nome del file");
        }

        if (LandingEffect is { } landing && string.IsNullOrWhiteSpace(landing))
        {
            scope.Report("landingEffect", ContentErrorCodes.InvalidValue, "l'effetto vuoto: manca il nome del file");
        }
        else if (LandingEffect is not null && !Targeting.IsLeap)
        {
            scope.Report("landingEffect", ContentErrorCodes.InvalidValue, "arriva da qualche parte solo il balzo: vuole la forma ally");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
