using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un pezzo d'ambiente, da <c>gioco/dati/pezzi.json</c> (ARCHITETTURA §7.5, §8.1, SNZ-108): come si disegna
/// e che cosa ferma. Le misure sono in metri dal centro della cella, alla base. Entra in <c>contentHash</c>, quindi le
/// collisioni sono le stesse per tutto il gruppo.
/// </summary>
public sealed record PieceDef(PieceId Id) : IContentDef<PieceId>
{
    /// <summary>Quanto può stare lontana dal centro della cella ogni misura di un pezzo, in metri.</summary>
    public const double MaxSize = 32;

    private const double MaxVisibleTo = 1000;

    private const string BoxForm = "[x0, y0, z0, x1, y1, z1], x0 < x1, y0 < y1, z0 < z1, |n| ≤ 32";

    private static readonly IReadOnlyList<IReadOnlyList<double>> WholeCell = [[-0.5, 0, -0.5, 0.5, 1, 0.5]];

    /// <summary>Il modello, <c>asset/modelli/&lt;model&gt;.bbmodel</c>. Senza modello né aspetto il pezzo non si vede: un limite.</summary>
    public string? Model { get; init; }

    /// <summary>La scena d'aspetto, al posto del modello, se il pezzo ha un materiale suo o si muove.</summary>
    public string? Visual { get; init; }

    /// <summary>Le scatole che fermano, <c>[x0, y0, z0, x1, y1, z1]</c>; senza, la cella intera.</summary>
    public IReadOnlyList<IReadOnlyList<double>>? Boxes { get; init; }

    /// <summary>
    /// La collisione a rampa di una scala, <c>[x0, y0, z0, x1, y1, z1]</c>: sale da <c>y0</c>, in <c>z1</c>, a <c>y1</c>, in
    /// <c>z0</c> (verso nord, da girare col pezzo), ed è piena fino alla base. Prende il posto della cella intera.
    /// </summary>
    public IReadOnlyList<double>? Ramp { get; init; }

    /// <summary>Se ferma chi cammina (§7.3, strato <c>corpi</c>). Un pavimento no: si cammina a quota fissa.</summary>
    public bool BlocksWalk { get; init; } = true;

    /// <summary>Se ferma la camera e i colpi (§7.3, strato <c>camera</c>).</summary>
    public bool BlocksCamera { get; init; } = true;

    /// <summary>
    /// Se ci si vede attraverso, come una vetrata. Non cambia ciò che ferma: al controllo dei luoghi dice che non nasconde
    /// il vuoto oltre un bordo o un muro.
    /// </summary>
    public bool SeeThrough { get; init; }

    /// <summary>Se si rompe: il controllo dei luoghi non lo conta fra gli ostacoli.</summary>
    public bool Breakable { get; init; }

    /// <summary>Se una cella senza un giro scritto si gira di 90° a caso, col seme del luogo: la trama non si ripete.</summary>
    public bool Turns { get; init; }

    public bool CastsShadow { get; init; } = true;

    /// <summary>
    /// Se è la discesa a un piano più in basso (SNZ-38): un pozzo senza pavimento, con la sua <see cref="Ramp"/> che scende. Il
    /// controllo dei luoghi non lo conta come un buco: le celle sotto le sue scatole contano come pavimento a quota 0.
    /// </summary>
    public bool Descent { get; init; }

    /// <summary>La parte delle copie che resta con la distanza Corta, da 0 a 1; senza, non si dirada.</summary>
    public double? LowShare { get; init; }

    /// <summary>Oltre quanti metri non si disegna: per le cose piccole degli interni. Senza, fin dove vede la camera.</summary>
    public double? VisibleTo { get; init; }

    /// <summary>Quanto nasconde attorno a sé, in metri, fino a 4 m d'altezza: la chioma di un albero, che non ha collisione.</summary>
    public double Hides { get; init; }

    public PieceLightDef? Light { get; init; }

    /// <summary>
    /// Di una grata aperta (SNZ-399), il pezzo della stessa grata chiusa: posata nel vano della chiusura della sala del boss, allo scontro il gioco
    /// la nasconde e ci mette questa, con le sue scatole; a scontro finito torna l'aperta. Senza, il pezzo non cambia.
    /// </summary>
    public PieceId? Closed { get; init; }

    /// <summary>Le scatole di chi ferma qualcosa; nessuna per ciò che è solo da vedere.</summary>
    internal IReadOnlyList<IReadOnlyList<double>> SolidBoxes => BlocksWalk || BlocksCamera ? Boxes ?? (Ramp is null ? WholeCell : []) : [];

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Model is not null && Visual is not null)
        {
            scope.Report("visual", ContentErrorCodes.InvalidValue, "model ∧ visual");
        }

        if (Boxes is not null && !BlocksWalk && !BlocksCamera)
        {
            scope.Report("boxes", ContentErrorCodes.InvalidValue, "blocksWalk = false ∧ blocksCamera = false");
        }

        for (var index = 0; index < (Boxes?.Count ?? 0); index++)
        {
            var box = Boxes![index];
            if (!IsABox(box))
            {
                scope.Report($"boxes[{index}]", ContentErrorCodes.InvalidValue, BoxForm);
            }
        }

        if (Ramp is not null && (!IsABox(Ramp) || (!BlocksWalk && !BlocksCamera)))
        {
            scope.Report("ramp", ContentErrorCodes.InvalidValue, $"{BoxForm}, blocksWalk ∨ blocksCamera");
        }

        if (Descent && !(Ramp is { Count: 6 } && Ramp[1] < 0))
        {
            scope.Report("descent", ContentErrorCodes.InvalidValue, "ramp che scende sotto y = 0");
        }

        if (LowShare is { } share)
        {
            scope.RequireProbability(share, "lowShare");
        }

        // Da JSON 1e999 arriva come infinito.
        if (VisibleTo is { } end && !(end > 0 && end <= MaxVisibleTo))
        {
            scope.Report("visibleTo", ContentErrorCodes.OutOfRange, $"{end} ∉ (0, {MaxVisibleTo}]");
        }

        if (!(Hides >= 0 && Hides <= MaxSize))
        {
            scope.Report("hides", ContentErrorCodes.OutOfRange, $"{Hides} ∉ [0, {MaxSize}]");
        }

        if (Closed is { } closed)
        {
            scope.RequireReference(closed, "closed");
        }

        Light?.Validate(scope);
    }

    /// <summary>Se un numero del file è una misura che un pezzo può avere.</summary>
    internal static bool IsASize(double value) => Math.Abs(value) <= MaxSize;

    // In un elenco JSON può esserci un null, anche dove il tipo non lo prevede.
    private static bool IsABox(IReadOnlyList<double>? box) => box is { Count: 6 } && box.All(IsASize) && box[0] < box[3] && box[1] < box[4] && box[2] < box[5];
}
