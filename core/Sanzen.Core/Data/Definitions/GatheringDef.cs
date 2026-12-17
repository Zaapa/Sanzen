using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Un nodo di risorse o un oggetto distruttibile (SNZ-34, <c>raccolta.json</c>, ARCHITETTURA §8.1): che cosa sta sul marcatore
/// del suo tipo (<see cref="Kind"/>), come si vede intero (<see cref="Piece"/>) e consumato o rotto (<see cref="SpentPiece"/>),
/// che cosa dà (<see cref="Loot"/>: per un nodo la risorsa nella sua quantità, con probabilità 1; per un distruttibile il
/// piccolo bottino) e dopo quanti giorni di gioco torna com'era (<see cref="Days"/>). Se un tipo ha più voci, ogni marcatore
/// ne prende una sola, sempre la stessa (<see cref="Rules.World.GatheringSpots.DefinitionOf"/>).
/// </summary>
/// <param name="Id">L'identificatore.</param>
/// <param name="Kind">Il marcatore su cui sta.</param>
/// <param name="Piece">Il pezzo di <c>pezzi.json</c> che si vede quando è intero.</param>
/// <param name="Days">Dopo quanti giorni di gioco ricresce o si ripristina: almeno 1 (un baule non torna: per lui non conta).</param>
/// <param name="Loot">Che cosa dà quando si raccoglie o si rompe; un nodo ne ha almeno una voce.</param>
public sealed record GatheringDef(GatheringId Id, GatheringKind Kind, PieceId Piece, int Days, IReadOnlyList<LootDef> Loot) : IContentDef<GatheringId>
{
    /// <summary>Il pezzo che si vede quando è consumato o rotto; senza, si vede quello intero, più piccolo.</summary>
    public PieceId? SpentPiece { get; init; }

    /// <summary>La vita di un distruttibile, cioè quanto danno serve a romperlo; un nodo e una cassa non ne hanno (0).</summary>
    public int Health { get; init; }

    /// <summary>
    /// La griglia di una cassa (SNZ-241): un baule o una grande cassa si aprono, e tengono ciò che c'è dentro (<c>Rules/World/Chests</c>).
    /// <c>null</c> per i nodi e per ciò che si rompe, cassa di legno compresa (SNZ-261).
    /// </summary>
    public StoreSize? Store { get; init; }

    /// <summary>
    /// Quante voci tira una cassa nuova dalla tabella del bottino del suo luogo, <c>[da, a]</c> estremi compresi, o <c>[n]</c>
    /// (<c>Rules/World/ChestLoot</c>); senza, nessuna: la cassa nasce vuota.
    /// </summary>
    public IReadOnlyList<int>? Draws { get; init; }

    /// <summary>
    /// Quanto è più grande del suo pezzo (SNZ-254: la grande cassa, finché non ha il modello suo): la figura e le scatole che fermano chi
    /// cammina, da 1 (com'è).
    /// </summary>
    public double Scale { get; init; } = 1;

    /// <summary>
    /// Che cosa raccoglie da sola una cassa dallo zaino di chi arriva nel suo luogo (SNZ-254, la grande cassa del gruppo); <c>null</c>
    /// per le altre.
    /// </summary>
    public ChestDepositDef? Deposit { get; init; }

    /// <summary>
    /// Che cosa schizza quando si rompe (SNZ-244): i pezzi coi colori del modello e la polvere. Solo un distruttibile che si rompe; senza,
    /// si rompe senza effetto.
    /// </summary>
    public ShatterDef? Shatter { get; init; }

    /// <summary>Se è una cassa che si apre (<see cref="Store"/>).</summary>
    public bool IsChest => Store is not null;

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        scope.RequireReference(Piece, "piece");
        if (SpentPiece is { } spent)
        {
            scope.RequireReference(spent, "spentPiece");
        }

        if (Days < 1)
        {
            scope.Report("days", ContentErrorCodes.OutOfRange, $"{Days.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }

        for (var index = 0; index < Loot.Count; index++)
        {
            Loot[index].Validate(scope, $"loot[{index}]");
        }

        if (!(Scale > 0) || double.IsInfinity(Scale))
        {
            scope.Report("scale", ContentErrorCodes.OutOfRange, $"{Scale.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }

        if (Kind is GatheringKind.GroupChest or GatheringKind.Chest && !IsChest)
        {
            scope.Report("store", ContentErrorCodes.MissingField, "un baule e la grande cassa (chest, group_chest) hanno la loro griglia");
        }

        if (Deposit is not null && !IsChest)
        {
            scope.Report("deposit", ContentErrorCodes.InvalidValue, "solo una cassa (store) raccoglie dallo zaino");
        }

        if (Shatter is { } shatter)
        {
            if (Kind != GatheringKind.Breakable || IsChest)
            {
                scope.Report("shatter", ContentErrorCodes.InvalidValue, "schizza solo un distruttibile che si rompe");
            }

            shatter.Validate(scope, "shatter");
        }

        if (IsChest)
        {
            ValidateChest(scope);
            return;
        }

        if (Draws is not null)
        {
            scope.Report("draws", ContentErrorCodes.InvalidValue, "solo una cassa (store) tira dal bottino del luogo");
        }

        if (Kind == GatheringKind.Breakable)
        {
            if (Health < 1)
            {
                scope.Report("health", ContentErrorCodes.OutOfRange, $"{Health.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
            }
        }
        else
        {
            if (Loot.Count == 0)
            {
                scope.Report("loot", ContentErrorCodes.OutOfRange, "un nodo dà almeno una risorsa");
            }

            if (Health != 0)
            {
                scope.Report("health", ContentErrorCodes.InvalidValue, "un nodo non si colpisce: niente health");
            }
        }
    }

    // SNZ-241: una cassa non si rompe e non dà niente da sé: ciò che ha dentro viene dal luogo. Dalla SNZ-261 sta su un baule o su una grande cassa
    // (SNZ-254), mai su un distruttibile: le casse di legno si rompono come i barili.
    private void ValidateChest(ValidationScope scope)
    {
        Store!.Validate(scope, "store");
        Deposit?.Validate(scope, "deposit");
        if (Kind is not (GatheringKind.Chest or GatheringKind.GroupChest))
        {
            scope.Report("store", ContentErrorCodes.InvalidValue, "una cassa che si apre sta su un baule (chest) o su una grande cassa (group_chest)");
        }

        if (Health != 0)
        {
            scope.Report("health", ContentErrorCodes.InvalidValue, "una cassa non si rompe: niente health");
        }

        if (Loot.Count > 0)
        {
            scope.Report("loot", ContentErrorCodes.InvalidValue, "il contenuto di una cassa viene dal bottino del luogo: niente loot");
        }

        if (Draws is { } draws && (draws.Count is not (1 or 2) || draws[0] < 0 || draws[^1] < draws[0]))
        {
            scope.Report("draws", ContentErrorCodes.OutOfRange, "[da, a] con 0 ≤ da ≤ a");
        }
    }
}
