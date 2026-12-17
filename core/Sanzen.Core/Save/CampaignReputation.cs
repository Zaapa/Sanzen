using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save;

/// <summary>
/// La reputazione del gruppo con un mercante nel salvataggio (SNZ-31, <c>reputation</c> di <see cref="Campaign"/>): quale, da
/// <c>mercanti.json</c>, e quanti punti, da 0. Il numero di versione dello schema che la porta si sceglie all'unione col ramo principale.
/// </summary>
/// <param name="MerchantId">Il mercante.</param>
/// <param name="Points">La reputazione, da 0.</param>
public sealed record CampaignReputation(MerchantId MerchantId, int Points)
{
    /// <summary>
    /// Gli errori della reputazione letta, in <paramref name="errors"/>: una voce <c>null</c>, un mercante che i dati non hanno o scritto due
    /// volte, dei punti sotto zero. Ognuno nomina il suo campo.
    /// </summary>
    internal static void Check(ContentDb content, IReadOnlyList<CampaignReputation?>? reputation, List<Error> errors)
    {
        var seen = new HashSet<MerchantId>();
        for (var index = 0; index < (reputation?.Count ?? 0); index++)
        {
            var field = $"reputation[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (reputation![index] is not { } entry)
            {
                errors.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}: è null"));
                continue;
            }

            if (entry.MerchantId.Value is null || !content.Contains(entry.MerchantId))
            {
                errors.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.merchantId: {entry.MerchantId.Value} non c'è in mercanti.json"));
            }
            else if (!seen.Add(entry.MerchantId))
            {
                errors.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.merchantId: {entry.MerchantId.Value} è già scritto"));
            }

            if (entry.Points < 0)
            {
                errors.Add(new Error(SaveErrorCodes.SaveUnreadable, $"{field}.points: {entry.Points.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)"));
            }
        }
    }
}
