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
/// <param name="Days">Dopo quanti giorni di gioco ricresce o si ripristina: almeno 1.</param>
/// <param name="Loot">Che cosa dà quando si raccoglie o si rompe; un nodo ne ha almeno una voce.</param>
public sealed record GatheringDef(GatheringId Id, GatheringKind Kind, PieceId Piece, int Days, IReadOnlyList<LootDef> Loot) : IContentDef<GatheringId>
{
    /// <summary>Il pezzo che si vede quando è consumato o rotto; senza, si vede quello intero, più piccolo.</summary>
    public PieceId? SpentPiece { get; init; }

    /// <summary>La vita di un distruttibile, cioè quanto danno serve a romperlo; un nodo non ne ha (0).</summary>
    public int Health { get; init; }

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
}
