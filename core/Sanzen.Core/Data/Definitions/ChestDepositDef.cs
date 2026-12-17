using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Che cosa una cassa raccoglie da sola dallo zaino di chi arriva nel suo luogo (SNZ-254, <c>deposit</c> di una voce di
/// <c>raccolta.json</c>): gli oggetti dei tipi <paramref name="Kinds"/>, se l'oggetto non dice altro col suo <c>deposit</c> in
/// <c>oggetti.json</c>; di un tipo in <paramref name="Keep"/> restano nello zaino, per ogni oggetto, i primi che dice (le pozioni della
/// cintura). Le regole sono in <c>Rules/World/ChestDeposits</c>.
/// </summary>
/// <param name="Kinds">I tipi di oggetto che vanno nella cassa.</param>
/// <param name="Keep">Quanti oggetti di un tipo restano nello zaino, per ogni oggetto; senza, nessuno.</param>
public sealed record ChestDepositDef(IReadOnlyList<ItemKind> Kinds, IReadOnlyList<DepositKeepDef> Keep)
{
    /// <summary>Quanti oggetti di tipo <paramref name="kind"/> restano nello zaino, per ogni oggetto.</summary>
    public int KeptOf(ItemKind kind) => Keep.FirstOrDefault(keep => keep.Kind == kind)?.Count ?? 0;

    internal void Validate(ValidationScope scope, string field)
    {
        if (Kinds.Count == 0)
        {
            scope.Report($"{field}.kinds", ContentErrorCodes.OutOfRange, "almeno un tipo");
        }

        if (Kinds.Distinct().Count() != Kinds.Count)
        {
            scope.Report($"{field}.kinds", ContentErrorCodes.InvalidValue, "un tipo è scritto due volte");
        }

        for (var index = 0; index < Keep.Count; index++)
        {
            var keep = Keep[index];
            if (keep.Count < 0)
            {
                scope.Report($"{field}.keep[{index.ToString(CultureInfo.InvariantCulture)}].count", ContentErrorCodes.OutOfRange, $"{keep.Count.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
            }

            if (Keep.Take(index).Any(before => before.Kind == keep.Kind))
            {
                scope.Report($"{field}.keep[{index.ToString(CultureInfo.InvariantCulture)}].kind", ContentErrorCodes.InvalidValue, "un tipo è scritto due volte");
            }
        }
    }
}
