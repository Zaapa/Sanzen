namespace Sanzen.Core.Rules.Trade;

/// <summary>I codici degli esiti attesi della compravendita (SNZ-31): stabili, e a schermo con <c>error.&lt;codice&gt;</c>.</summary>
public static class TradeErrorCodes
{
    /// <summary>Il mercante non c'è in <c>mercanti.json</c>.</summary>
    public const string UnknownMerchant = "trade_unknown_merchant";

    /// <summary>Il mercante non vende quell'oggetto, o non ancora: lo vende con più reputazione.</summary>
    public const string NotInStock = "trade_not_in_stock";

    /// <summary>Chi compra non ha abbastanza monete: «Monete insufficienti».</summary>
    public const string NotEnoughCoins = "trade_not_enough_coins";

    /// <summary>Il mercante non compra quell'oggetto.</summary>
    public const string NotBought = "trade_not_bought";

    /// <summary>Nel posto non c'è più ciò che si voleva vendere, o non tanti.</summary>
    public const string Changed = "trade_changed";
}
