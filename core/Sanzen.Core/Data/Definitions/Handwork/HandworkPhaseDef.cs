using System.Globalization;
using System.Text.Json.Serialization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Handwork;

/// <summary>
/// Una fase del lavoro a mano (SNZ-274, MINIGIOCO_FABBRO §3; SNZ-281, MINIGIOCO_ALCHIMISTA §3): il campo <c>type</c>, scritto per primo, sceglie il record. I tipi sono
/// pochi e generici, e sono codice; una ricetta ne mette in fila quanti ne vuole, coi suoi parametri. I numeri comuni a ogni fase di un
/// tipo (tempi, finestre, peso) stanno in <c>parametri.json</c>, <c>crafting.handwork</c>.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = Discriminator)]
[JsonDerivedType(typeof(SmeltPhaseDef), SmeltPhaseDef.Name)]
[JsonDerivedType(typeof(HammerPhaseDef), HammerPhaseDef.Name)]
[JsonDerivedType(typeof(QuenchPhaseDef), QuenchPhaseDef.Name)]
[JsonDerivedType(typeof(SequencePhaseDef), SequencePhaseDef.Name)]
[JsonDerivedType(typeof(GrindPhaseDef), GrindPhaseDef.Name)]
[JsonDerivedType(typeof(BrewPhaseDef), BrewPhaseDef.Name)]
[JsonDerivedType(typeof(DistillPhaseDef), DistillPhaseDef.Name)]
public abstract record HandworkPhaseDef
{
    /// <summary>Il campo che dice il tipo della fase.</summary>
    public const string Discriminator = "type";

    /// <summary>Il nome del tipo, quello del campo <c>type</c>.</summary>
    [JsonIgnore]
    public abstract string TypeName { get; }

    /// <summary>Le regole del tipo; <paramref name="field"/> è il percorso della fase (es. <c>handwork.phases[1]</c>).</summary>
    internal virtual void Validate(ValidationScope scope, string field)
    {
    }

    private protected static void RequireWithin(ValidationScope scope, string field, int value, int least, int most)
    {
        if (value < least || value > most)
        {
            scope.Report(field, ContentErrorCodes.OutOfRange,
                $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [{least.ToString(CultureInfo.InvariantCulture)}, {most.ToString(CultureInfo.InvariantCulture)}]");
        }
    }
}

/// <summary>La fusione del minerale alla forgia (<c>smelt</c>, §3.1): il mantice e la colata. È la fase della colata e del risparmio.</summary>
public sealed record SmeltPhaseDef : HandworkPhaseDef
{
    public const string Name = "smelt";

    public override string TypeName => Name;
}

/// <summary>La martellatura sull'incudine (<c>hammer</c>, §3.2): un segno alla volta, un colpo a segno.</summary>
/// <param name="Strikes">I colpi, da <see cref="LeastStrikes"/> a <see cref="MostStrikes"/>.</param>
/// <param name="Stages">Quante forme prende il pezzo, da 1 a <paramref name="Strikes"/>.</param>
public sealed record HammerPhaseDef(int Strikes, int Stages) : HandworkPhaseDef
{
    public const string Name = "hammer";

    /// <summary>I colpi di una martellatura, almeno.</summary>
    public const int LeastStrikes = 3;

    /// <summary>I colpi di una martellatura, al più.</summary>
    public const int MostStrikes = 16;

    public override string TypeName => Name;

    internal override void Validate(ValidationScope scope, string field)
    {
        RequireWithin(scope, $"{field}.strikes", Strikes, LeastStrikes, MostStrikes);
        RequireWithin(scope, $"{field}.stages", Stages, 1, Math.Max(1, Strikes));
    }
}

/// <summary>La tempra in acqua (<c>quench</c>, §3.3): immergere nella finestra del colore e tenere giù finché il vapore si ferma.</summary>
public sealed record QuenchPhaseDef : HandworkPhaseDef
{
    public const string Name = "quench";

    public override string TypeName => Name;
}

/// <summary>La sequenza a tempo (<c>sequence</c>, §3.4): un segno alla volta, dei quattro; lo strumento dice dove e che cosa si vede.</summary>
/// <param name="Tool">Lo strumento: la mola (affilatura, armi con la lama), i ribattini (rivettatura, armature) o la corda (incordatura, archi).</param>
/// <param name="Prompts">I segni, da <see cref="LeastPrompts"/> a <see cref="MostPrompts"/>.</param>
public sealed record SequencePhaseDef(SequenceTool Tool, int Prompts) : HandworkPhaseDef
{
    public const string Name = "sequence";

    /// <summary>I segni di una sequenza, almeno.</summary>
    public const int LeastPrompts = 3;

    /// <summary>I segni di una sequenza, al più.</summary>
    public const int MostPrompts = 10;

    public override string TypeName => Name;

    internal override void Validate(ValidationScope scope, string field) => RequireWithin(scope, $"{field}.prompts", Prompts, LeastPrompts, MostPrompts);
}

/// <summary>
/// Pestare le erbe nel mortaio (<c>grind</c>, SNZ-281, MINIGIOCO_ALCHIMISTA §3.1): il pestello batte a cadenza fissa e si preme Lavora
/// sul battito. È la fase del versamento nel calderone, quella in cui gli ingredienti si consumano, e dà il risparmio: se c'è, è la prima e
/// una sola.
/// </summary>
/// <param name="Beats">I battiti, da <see cref="LeastBeats"/> a <see cref="MostBeats"/>.</param>
public sealed record GrindPhaseDef(int Beats) : HandworkPhaseDef
{
    public const string Name = "grind";

    /// <summary>I battiti di un mortaio, almeno.</summary>
    public const int LeastBeats = 6;

    /// <summary>I battiti di un mortaio, al più.</summary>
    public const int MostBeats = 20;

    public override string TypeName => Name;

    internal override void Validate(ValidationScope scope, string field) => RequireWithin(scope, $"{field}.beats", Beats, LeastBeats, MostBeats);
}

/// <summary>
/// Scaldare e mescolare al calderone (<c>brew</c>, SNZ-281, MINIGIOCO_ALCHIMISTA §3.2): uno stadio dopo l'altro, ognuno con la sua fascia
/// di calore, tenendo insieme il termometro e la mescolata.
/// </summary>
/// <param name="Heat">Le fasce degli stadi, in ordine, da <see cref="LeastStages"/> a <see cref="MostStages"/>.</param>
public sealed record BrewPhaseDef(IReadOnlyList<BrewHeat> Heat) : HandworkPhaseDef
{
    public const string Name = "brew";

    /// <summary>Gli stadi di un calderone, almeno.</summary>
    public const int LeastStages = 1;

    /// <summary>Gli stadi di un calderone, al più.</summary>
    public const int MostStages = 3;

    public override string TypeName => Name;

    internal override void Validate(ValidationScope scope, string field)
    {
        RequireWithin(scope, $"{field}.heat", Heat.Count, LeastStages, MostStages);
        for (var index = 0; index < Heat.Count; index++)
        {
            if (!Enum.IsDefined(Heat[index]))
            {
                scope.Report($"{field}.heat[{index.ToString(CultureInfo.InvariantCulture)}]", ContentErrorCodes.InvalidValue, "low, medium o high");
            }
        }
    }
}

/// <summary>
/// Distillare e imbottigliare all'alambicco (<c>distill</c>, SNZ-281, MINIGIOCO_ALCHIMISTA §3.3): il taglio d'inizio quando le gocce si fanno
/// limpide, quello di fine quando tornano torbide, poi la boccetta riempita fino alla linea. È la fase che imbottiglia: solo un lavoro che
/// ce l'ha dà le boccette in più dei gradi alti (§5.1).
/// </summary>
public sealed record DistillPhaseDef : HandworkPhaseDef
{
    public const string Name = "distill";

    public override string TypeName => Name;
}
