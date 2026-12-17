using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Trade;

/// <summary>
/// La reputazione del gruppo con ogni mercante (SNZ-31, D-08): una sola per mercante, di tutti i personaggi della partita. Cresce con
/// <see cref="ItemsSold"/> (la sottoscrizione è in <c>SimulationBuilder</c>), del <c>reputationPerItem</c> del mercante per ogni oggetto
/// venduto; passata una soglia di <c>ranks</c> pubblica <see cref="MerchantRankReached"/>. La tiene chi decide (l'ospite), e il
/// salvataggio la porta.
/// </summary>
public sealed class MerchantReputation
{
    private readonly Dictionary<MerchantId, int> _points = [];

    /// <summary>La reputazione del gruppo con <paramref name="merchant"/>: 0 se non gli si è mai venduto niente.</summary>
    public int Of(MerchantId merchant) => _points.GetValueOrDefault(merchant);

    /// <summary>La reputazione con ogni mercante che ne ha, nell'ordine degli ID: per il salvataggio e per chi la manda ai client.</summary>
    public IReadOnlyList<MerchantPoints> All =>
        [.. _points.OrderBy(pair => pair.Key.Value, StringComparer.Ordinal).Select(pair => new MerchantPoints(pair.Key, pair.Value))];

    /// <summary>Al posto di quella di prima, la reputazione che dicono il salvataggio o l'ospite.</summary>
    public void Replace(IEnumerable<MerchantPoints> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        _points.Clear();
        foreach (var entry in points)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(entry.Points);
            _points[entry.Merchant] = entry.Points;
        }
    }

    /// <summary>
    /// Una vendita (<paramref name="sold"/>): la reputazione col mercante cresce del suo <c>reputationPerItem</c> per ogni oggetto, e per ogni
    /// soglia passata adesso si pubblica <see cref="MerchantRankReached"/>, dalla più bassa. Un mercante che i dati non hanno non cambia
    /// niente.
    /// </summary>
    public void OnItemsSold(ItemsSold sold, Registry<MerchantId, MerchantDef> merchants, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(sold);
        ArgumentNullException.ThrowIfNull(merchants);
        ArgumentNullException.ThrowIfNull(publish);
        if (!merchants.TryGet(sold.Merchant, out var merchant) || sold.Quantity < 1)
        {
            return;
        }

        var before = Of(sold.Merchant);
        var after = checked(before + (merchant.ReputationPerItem * sold.Quantity));
        _points[sold.Merchant] = after;
        for (var rank = RankOf(merchant, before); rank < RankOf(merchant, after); rank++)
        {
            publish(new MerchantRankReached(sold.Merchant, rank + 1, after));
        }
    }

    /// <summary>Quante soglie di <paramref name="merchant"/> sono raggiunte con <paramref name="points"/>: 0 nessuna.</summary>
    public static int RankOf(MerchantDef merchant, int points)
    {
        ArgumentNullException.ThrowIfNull(merchant);
        var rank = 0;
        while (rank < merchant.Ranks.Count && merchant.Ranks[rank].Reputation <= points)
        {
            rank++;
        }

        return rank;
    }
}
