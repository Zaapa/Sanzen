using System.Globalization;
using System.Text.Json.Serialization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Come combatte un boss (SNZ-40, <c>boss</c> in uno stadio di <c>specie.json</c>): le sue mosse, ognuna col suo tipo (il comportamento, che è del
/// codice: <see cref="BossMoveKind"/>), le animazioni del modello e della luce, quanto dura, quando conta e i suoi numeri. Il codice non conosce il
/// Re dei Lumi: conosce i tipi di mossa (E-1).
/// </summary>
/// <param name="EngageMetres">Da quanti metri dal bersaglio comincia una mossa; più di 0, al più 40.</param>
/// <param name="RestSeconds">Quanto aspetta fra la fine di una mossa e la prossima; 0 o più, al più 10.</param>
/// <param name="Moves">Le mosse, da 1 a <see cref="MostMoves"/>: in rete ognuna ha il suo numero, e con l'inciampo e le riaccensioni stanno in 3 bit.</param>
public sealed record BossDef(double EngageMetres, double RestSeconds, IReadOnlyList<BossMoveDef> Moves)
{
    /// <summary>Il più di mosse: col loro numero, l'inciampo e le riaccensioni il gesto sta in 3 bit (<c>Rules/Ai/BossShow</c>).</summary>
    public const int MostMoves = 4;

    /// <summary>Il più di mosse che possono seguire il buio, con la loro riaccensione.</summary>
    public const int MostRelights = 3;

    /// <summary>Quanti secondi al più resta tutto buio, dallo spegnersi del lampione al suo riaccendersi.</summary>
    public const double MostDarkSeconds = 8;

    /// <summary>Quanti secondi almeno resta tutto buio (SNZ-394: «che veramente non fa vedere nulla», almeno 3 s).</summary>
    public const double LeastDarkSeconds = 3;

    private const double MostMetres = 40;
    private const double MostSeconds = 10;

    internal void Validate(ValidationScope scope, string field)
    {
        Require(scope, $"{field}.engageMetres", EngageMetres, EngageMetres is > 0 and <= MostMetres, "(0, 40]");
        Require(scope, $"{field}.restSeconds", RestSeconds, RestSeconds is >= 0 and <= MostSeconds, "[0, 10]");
        if (Moves.Count is 0 or > MostMoves)
        {
            scope.Report($"{field}.moves", ContentErrorCodes.OutOfRange, $"{Moves.Count.ToString(CultureInfo.InvariantCulture)} mosse ∉ [1, {MostMoves}]");
        }

        if (Moves.Count(move => move?.Relight is not null) > MostRelights)
        {
            scope.Report($"{field}.moves", ContentErrorCodes.OutOfRange, $"più di {MostRelights} mosse con la riaccensione");
        }

        for (var index = 0; index < Moves.Count; index++)
        {
            var name = $"{field}.moves[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (Moves[index] is not { } move)
            {
                scope.Report(name, ContentErrorCodes.InvalidValue, "null non è una mossa");
                continue;
            }

            move.Validate(scope, name);
        }
    }

    internal static void Require(ValidationScope scope, string field, double value, bool isValid, string range)
    {
        if (!isValid)
        {
            scope.Report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
        }
    }
}

/// <summary>Che cosa fa una mossa del boss (SNZ-40): il comportamento, del codice. Nei dati in snake_case.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<BossMoveKind>))]
public enum BossMoveKind
{
    /// <summary>La Giravolta: avanza girando (<see cref="BossMoveDef.Advance"/>) coi colpi della sua abilità a colpi; se va a vuoto può inciampare.</summary>
    Sweep,

    /// <summary>Il Salto del lampione: a <see cref="BossMoveDef.AtSeconds"/> parte l'anello di fuoco (<see cref="BossMoveDef.Ring"/>).</summary>
    Vault,

    /// <summary>L'Editto: a <see cref="BossMoveDef.AtSeconds"/> chiama i suoi in aiuto (<see cref="BossMoveDef.Summon"/>).</summary>
    Edict,

    /// <summary>Il buio: a <see cref="BossMoveDef.AtSeconds"/> la sala si spegne; riappare altrove e si riaccende con la mossa dopo (<see cref="BossMoveDef.Dark"/>).</summary>
    Darkness,
}

/// <summary>Una mossa del boss (SNZ-40). Le animazioni sono i nomi delle clip del modello (<c>Model/AnimationPlayer</c>) e della luce (<c>Lantern</c>).</summary>
/// <param name="Kind">Che cosa fa.</param>
/// <param name="Clip">La clip del modello.</param>
/// <param name="Lantern">La clip della luce, che parte insieme e cambia il colore.</param>
/// <param name="Seconds">Quanto dura, in secondi: la clip del modello (la prova di livello 2 lo controlla).</param>
/// <param name="Weight">Il peso con cui si sceglie fra quelle possibili; più di 0.</param>
/// <param name="MinMetres">Da quanti metri dal bersaglio in su si sceglie.</param>
/// <param name="MaxMetres">Fino a quanti metri dal bersaglio si sceglie.</param>
public sealed record BossMoveDef(BossMoveKind Kind, string Clip, string Lantern, double Seconds, double Weight, double MinMetres, double MaxMetres)
{
    /// <summary>L'abilità dei colpi, da <c>abilita.json</c>: per la Giravolta quella a colpi, per il Salto quella dell'anello. Le altre non ne hanno.</summary>
    public AbilityId? Ability { get; init; }

    /// <summary>L'istante, in secondi dall'inizio, in cui conta: il Salto batte, l'Editto chiama, il buio spegne il lampione.</summary>
    public double AtSeconds { get; init; }

    /// <summary>La clip della luce della riaccensione che la precede, se segue il buio (<c>relight_sweep</c>…); <c>null</c> se non segue mai il buio.</summary>
    public string? Relight { get; init; }

    /// <summary>La Giravolta: la strada in avanti, contata dall'inizio della mossa, sempre tutta.</summary>
    public LungeDef? Advance { get; init; }

    /// <summary>La Giravolta: l'inciampo, se va a vuoto.</summary>
    public BossStumbleDef? Stumble { get; init; }

    /// <summary>Il Salto: l'anello di fuoco.</summary>
    public BossRingDef? Ring { get; init; }

    /// <summary>L'Editto: chi chiama.</summary>
    public BossSummonDef? Summon { get; init; }

    /// <summary>Il buio.</summary>
    public BossDarkDef? Dark { get; init; }

    internal void Validate(ValidationScope scope, string field)
    {
        foreach (var (name, value) in new[] { ("clip", Clip), ("lantern", Lantern) })
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                scope.Report($"{field}.{name}", ContentErrorCodes.InvalidValue, "\"\"");
            }
        }

        BossDef.Require(scope, $"{field}.seconds", Seconds, Seconds is > 0 and <= 10, "(0, 10]");
        BossDef.Require(scope, $"{field}.weight", Weight, Weight > 0, "(0, ∞)");
        BossDef.Require(scope, $"{field}.minMetres", MinMetres, MinMetres >= 0 && MinMetres <= MaxMetres, "[0, maxMetres]");
        BossDef.Require(scope, $"{field}.atSeconds", AtSeconds, AtSeconds >= 0 && AtSeconds < Seconds, "[0, seconds)");
        if (Ability is { } ability)
        {
            scope.RequireReference(ability, $"{field}.ability");
        }

        // Ogni tipo vuole i suoi pezzi, e solo quelli.
        Want("ability", Ability is not null, Kind is BossMoveKind.Sweep or BossMoveKind.Vault);
        Want("advance", Advance is not null, Kind == BossMoveKind.Sweep);
        Want("stumble", Stumble is not null, Kind == BossMoveKind.Sweep);
        Want("ring", Ring is not null, Kind == BossMoveKind.Vault);
        Want("summon", Summon is not null, Kind == BossMoveKind.Edict);
        Want("dark", Dark is not null, Kind == BossMoveKind.Darkness);
        if (Kind == BossMoveKind.Darkness && Relight is not null)
        {
            scope.Report($"{field}.relight", ContentErrorCodes.InvalidValue, "il buio non segue il buio");
        }

        Advance?.Validate(scope, $"{field}.advance");
        Stumble?.Validate(scope, $"{field}.stumble", Seconds);
        Ring?.Validate(scope, $"{field}.ring");
        Summon?.Validate(scope, $"{field}.summon");
        if (Dark is { } dark)
        {
            dark.Validate(scope, $"{field}.dark");
            var black = DarkSeconds;
            BossDef.Require(scope, $"{field}.dark.darkSeconds", black, black is >= BossDef.LeastDarkSeconds and <= BossDef.MostDarkSeconds,
                $"buio di {black.ToString(CultureInfo.InvariantCulture)} s: da {BossDef.LeastDarkSeconds} a {BossDef.MostDarkSeconds} s");
            BossDef.Require(scope, $"{field}.dark.flashLeadSeconds", dark.FlashLeadSeconds, dark.FlashSeconds + dark.FlashLeadSeconds <= (Seconds - AtSeconds) + dark.DarkSeconds,
                "il lampo sta nel buio");
        }

        void Want(string name, bool has, bool needs)
        {
            if (has != needs)
            {
                scope.Report($"{field}.{name}", ContentErrorCodes.InvalidValue, needs ? $"{Kind} lo vuole" : $"{Kind} non lo usa");
            }
        }
    }

    /// <summary>
    /// Il buio: per quanti secondi resta tutto spento, dall'istante in cui il lampione si spegne (<see cref="AtSeconds"/>) fino a quando si riaccende
    /// (<see cref="BossDarkDef.LitSeconds"/> nella riaccensione). 0 per le altre mosse.
    /// </summary>
    public double DarkSeconds => Dark is { } dark ? (Seconds - AtSeconds) + dark.DarkSeconds + dark.LitSeconds : 0;
}

/// <summary>L'inciampo della Giravolta andata a vuoto (SNZ-40): con la probabilità, all'istante, la clip; per la sua durata prende più danno e non reagisce.</summary>
/// <param name="Chance">La probabilità, da 0 a 1.</param>
/// <param name="FromSeconds">L'istante della Giravolta in cui la si ferma e parte l'inciampo.</param>
/// <param name="Clip">La clip del modello.</param>
/// <param name="Lantern">La clip della luce.</param>
/// <param name="Seconds">Quanto dura: tanto resta scoperto.</param>
/// <param name="DamageTakenScale">Quante volte il danno prende, scoperto; almeno 1.</param>
public sealed record BossStumbleDef(double Chance, double FromSeconds, string Clip, string Lantern, double Seconds, double DamageTakenScale)
{
    internal void Validate(ValidationScope scope, string field, double moveSeconds)
    {
        BossDef.Require(scope, $"{field}.chance", Chance, Chance is >= 0 and <= 1, "[0, 1]");
        BossDef.Require(scope, $"{field}.fromSeconds", FromSeconds, FromSeconds > 0 && FromSeconds < moveSeconds, "(0, seconds della mossa)");
        BossDef.Require(scope, $"{field}.seconds", Seconds, Seconds is > 0 and <= 10, "(0, 10]");
        BossDef.Require(scope, $"{field}.damageTakenScale", DamageTakenScale, DamageTakenScale is >= 1 and <= 10, "[1, 10]");
        if (string.IsNullOrWhiteSpace(Clip) || string.IsNullOrWhiteSpace(Lantern))
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, "clip e lantern");
        }
    }
}

/// <summary>
/// L'anello di fuoco del Salto (SNZ-40): parte dal piede del lampione, <see cref="Right"/> metri a destra e <see cref="Ahead"/> davanti ai piedi del
/// boss, e si allarga sul pavimento a velocità costante fino a <see cref="MostMetres"/>. Brucia una volta chi ha i piedi a terra quando il fronte,
/// largo <see cref="WidthMetres"/>, gli passa sotto; chi è in aria più di <see cref="ClearMetres"/> lo salta.
/// </summary>
public sealed record BossRingDef(double SpeedMetres, double WidthMetres, double MostMetres, double ClearMetres, double Right, double Ahead)
{
    internal void Validate(ValidationScope scope, string field)
    {
        BossDef.Require(scope, $"{field}.speedMetres", SpeedMetres, SpeedMetres is > 0 and <= 40, "(0, 40]");
        BossDef.Require(scope, $"{field}.widthMetres", WidthMetres, WidthMetres is > 0 and <= 5, "(0, 5]");
        BossDef.Require(scope, $"{field}.mostMetres", MostMetres, MostMetres is > 0 and <= 40, "(0, 40]");
        BossDef.Require(scope, $"{field}.clearMetres", ClearMetres, ClearMetres is > 0 and <= 3, "(0, 3]");
        BossDef.Require(scope, $"{field}.right", Right, Math.Abs(Right) <= 5, "[-5, 5]");
        BossDef.Require(scope, $"{field}.ahead", Ahead, Math.Abs(Ahead) <= 5, "[-5, 5]");
    }
}

/// <summary>
/// Chi chiama l'Editto (SNZ-40): quanti, di quale specie (il primo stadio), e non se nella sala ci sono già <see cref="MostAllies"/> dei suoi vivi.
/// Con più giocatori ne chiama di più (SNZ-394): <see cref="PerPlayer"/> per ogni giocatore oltre il primo, sempre fino a <see cref="MostAllies"/>.
/// </summary>
public sealed record BossSummonDef(SpeciesId SpeciesId, int Count, int MostAllies)
{
    /// <summary>Quanti in più per ogni giocatore oltre il primo; da 0 a 4.</summary>
    public int PerPlayer { get; init; }

    internal void Validate(ValidationScope scope, string field)
    {
        scope.RequireReference(SpeciesId, $"{field}.speciesId");
        BossDef.Require(scope, $"{field}.count", Count, Count is >= 1 and <= 8, "[1, 8]");
        BossDef.Require(scope, $"{field}.mostAllies", MostAllies, MostAllies is >= 1 and <= 16, "[1, 16]");
        BossDef.Require(scope, $"{field}.perPlayer", PerPlayer, PerPlayer is >= 0 and <= 4, "[0, 4]");
    }
}

/// <summary>
/// Il buio (SNZ-40): spento il lampione, resta al buio <see cref="DarkSeconds"/> dopo la fine della clip, riappare in un punto libero ad almeno
/// <see cref="AwayMetres"/> da ogni giocatore, e si riaccende con la clip <see cref="Clip"/> (<see cref="Seconds"/>), la luce torna a
/// <see cref="LitSeconds"/>; poi parte subito la mossa dopo. Si spengono le luci a meno di <see cref="ReachMetres"/> da lui. Dalla SNZ-394 il buio è
/// nero per davvero su ogni schermo (restano solo i suoi occhi), con un lampo breve, <see cref="FlashSeconds"/>, che finisce
/// <see cref="FlashLeadSeconds"/> prima della riaccensione (<c>Rules/Ai/BossDarkness</c>).
/// </summary>
public sealed record BossDarkDef(double DarkSeconds, string Clip, string Lantern, double Seconds, double LitSeconds, double AwayMetres, double ReachMetres)
{
    /// <summary>Quanto dura il lampo prima dell'attacco; 0 senza lampo, al più 1.</summary>
    public double FlashSeconds { get; init; }

    /// <summary>Quanti secondi prima della riaccensione finisce il lampo; 0 o più.</summary>
    public double FlashLeadSeconds { get; init; }

    /// <summary>Gli occhi che restano al buio: quanto distano, quanto sono grandi e quanto stanno davanti al centro del corpo, all'altezza degli occhi.</summary>
    public BossEyesDef? Eyes { get; init; }

    internal void Validate(ValidationScope scope, string field)
    {
        BossDef.Require(scope, $"{field}.darkSeconds", DarkSeconds, DarkSeconds is >= 0 and <= 6, "[0, 6]");
        BossDef.Require(scope, $"{field}.flashSeconds", FlashSeconds, FlashSeconds is >= 0 and <= 1, "[0, 1]");
        BossDef.Require(scope, $"{field}.flashLeadSeconds", FlashLeadSeconds, FlashLeadSeconds is >= 0 and <= 6, "[0, 6]");
        Eyes?.Validate(scope, $"{field}.eyes");
        BossDef.Require(scope, $"{field}.seconds", Seconds, Seconds is > 0 and <= 5, "(0, 5]");
        BossDef.Require(scope, $"{field}.litSeconds", LitSeconds, LitSeconds >= 0 && LitSeconds <= Seconds, "[0, seconds]");
        BossDef.Require(scope, $"{field}.awayMetres", AwayMetres, AwayMetres is > 0 and <= 30, "(0, 30]");
        BossDef.Require(scope, $"{field}.reachMetres", ReachMetres, ReachMetres is > 0 and <= 80, "(0, 80]");
        if (string.IsNullOrWhiteSpace(Clip) || string.IsNullOrWhiteSpace(Lantern))
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, "clip e lantern");
        }
    }
}

/// <summary>Gli occhi del boss che restano al buio (SNZ-394), in metri: la distanza fra i due, la grandezza, e quanto stanno davanti al centro del corpo.</summary>
public sealed record BossEyesDef(double ApartMetres, double SizeMetres, double AheadMetres)
{
    internal void Validate(ValidationScope scope, string field)
    {
        BossDef.Require(scope, $"{field}.apartMetres", ApartMetres, ApartMetres is >= 0 and <= 2, "[0, 2]");
        BossDef.Require(scope, $"{field}.sizeMetres", SizeMetres, SizeMetres is > 0 and <= 1, "(0, 1]");
        BossDef.Require(scope, $"{field}.aheadMetres", AheadMetres, Math.Abs(AheadMetres) <= 2, "[-2, 2]");
    }
}
