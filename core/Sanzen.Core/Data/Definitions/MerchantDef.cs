using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un mercante, da <c>gioco/dati/mercanti.json</c> (ARCHITETTURA §8.1, SNZ-30, SNZ-31): le monete con cui commercia, che
/// cosa vende (<c>stock</c>), che cosa compra (<c>buys</c>), quanto paga e quanta reputazione dà ogni oggetto venduto, e le soglie di
/// reputazione coi loro premi (<c>ranks</c>). I prezzi sono quelli degli oggetti (<c>price</c> in <c>oggetti.json</c>, E-3). Le regole
/// sono in <c>Rules/Trade</c>: nessun codice decide in base a quale mercante sia (E-1). Un mercante col solo <c>id</c> non commercia.
/// </summary>
public sealed record MerchantDef(MerchantId Id) : IContentDef<MerchantId>
{
    /// <summary>L'oggetto che fa da moneta (<c>coin</c>): si paga e si riceve in pile di questo oggetto. Obbligatorio per chi commercia.</summary>
    public ItemId? Currency { get; init; }

    /// <summary>Che cosa vende, nell'ordine in cui si mostra: oggetti con un prezzo, ognuno una volta sola.</summary>
    public IReadOnlyList<ItemId> Stock { get; init; } = [];

    /// <summary>Che cosa compra: i tipi e gli oggetti. Ciò che non compra non compare nella sua lista di vendita.</summary>
    public MerchantBuysDef Buys { get; init; } = new();

    /// <summary>Quanta parte del prezzo paga per un oggetto che compra, in centesimi: da 1 a 100 per chi compra qualcosa.</summary>
    public int PayPercent { get; init; }

    /// <summary>Quanta reputazione del gruppo dà ogni oggetto che gli si vende (≥ 0).</summary>
    public int ReputationPerItem { get; init; }

    /// <summary>Le soglie di reputazione coi loro premi, dalla più bassa: ognuna più alta di quella prima.</summary>
    public IReadOnlyList<MerchantRankDef> Ranks { get; init; } = [];

    /// <summary>Vero per un mercante che vende, compra o ha delle soglie.</summary>
    public bool Trades => Stock.Count > 0 || Buys.Kinds.Count > 0 || Buys.Items.Count > 0 || Ranks.Count > 0;

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Currency is { } currency)
        {
            scope.RequireReference(currency, "currency");
        }
        else if (Trades)
        {
            scope.Report("currency", ContentErrorCodes.MissingField, "chi commercia dice con quale oggetto si paga");
        }

        var sold = new List<ItemId>();
        CheckStock(scope, Stock, "stock", sold);
        Buys.Validate(scope, "buys", Currency is { } coin ? scope.ItemOf(coin) : null);
        var buysSomething = Buys.Kinds.Count > 0 || Buys.Items.Count > 0;
        if (buysSomething && PayPercent is < 1 or > 100)
        {
            scope.Report("payPercent", ContentErrorCodes.OutOfRange, $"{PayPercent.ToString(CultureInfo.InvariantCulture)} ∉ [1, 100]");
        }
        else if (PayPercent is < 0 or > 100)
        {
            scope.Report("payPercent", ContentErrorCodes.OutOfRange, $"{PayPercent.ToString(CultureInfo.InvariantCulture)} ∉ [0, 100]");
        }

        if (ReputationPerItem < 0)
        {
            scope.Report("reputationPerItem", ContentErrorCodes.OutOfRange, $"{ReputationPerItem.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
        }

        // Con tutte le soglie il mercante non paga più di quanto vende: comprare e rivendere non fa monete.
        var paid = PayPercent;
        for (var index = 0; index < Ranks.Count; index++)
        {
            var field = $"ranks[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (Ranks[index] is not { } rank)
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, "null non è una soglia");
                continue;
            }

            if (rank.Reputation < 1)
            {
                scope.Report($"{field}.reputation", ContentErrorCodes.OutOfRange, $"{rank.Reputation.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
            }
            else if (index > 0 && Ranks[index - 1] is { } before && rank.Reputation <= before.Reputation)
            {
                scope.Report($"{field}.reputation", ContentErrorCodes.InvalidValue, $"{rank.Reputation.ToString(CultureInfo.InvariantCulture)} non è più alta della soglia prima ({before.Reputation.ToString(CultureInfo.InvariantCulture)})");
            }

            if (rank.PayPercent < 0)
            {
                scope.Report($"{field}.payPercent", ContentErrorCodes.OutOfRange, $"{rank.PayPercent.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
            }
            else if (paid + rank.PayPercent > 100)
            {
                scope.Report($"{field}.payPercent", ContentErrorCodes.OutOfRange, $"con le soglie fin qui paga il {(paid + rank.PayPercent).ToString(CultureInfo.InvariantCulture)}%, più di 100");
            }
            else
            {
                paid += rank.PayPercent;
            }

            if (rank.PayPercent == 0 && rank.Stock.Count == 0)
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, "una soglia paga di più (payPercent) o vende di più (stock)");
            }

            CheckStock(scope, rank.Stock, $"{field}.stock", sold);
        }
    }

    // Gli oggetti in vendita: ci sono, hanno un prezzo, non sono le monete e ognuno è in vendita una volta sola (anche fra le soglie).
    private void CheckStock(ValidationScope scope, IReadOnlyList<ItemId> stock, string field, List<ItemId> sold)
    {
        for (var index = 0; index < stock.Count; index++)
        {
            var at = $"{field}[{index.ToString(CultureInfo.InvariantCulture)}]";
            var item = stock[index];
            scope.RequireReference(item, at);
            if (item == Currency)
            {
                scope.Report(at, ContentErrorCodes.InvalidValue, $"{item.Value} è la moneta del mercante");
            }
            else if (sold.Contains(item))
            {
                scope.Report(at, ContentErrorCodes.InvalidValue, $"{item.Value} è già in vendita");
            }
            else if (scope.ItemOf(item) is { Price: < 1 })
            {
                scope.Report(at, ContentErrorCodes.InvalidValue, $"{item.Value} non ha un prezzo (price in oggetti.json)");
            }

            sold.Add(item);
        }
    }
}
