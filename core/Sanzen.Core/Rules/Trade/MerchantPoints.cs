using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Trade;

/// <summary>La reputazione del gruppo con un mercante (SNZ-31): quale, e quanti punti, da 0.</summary>
public sealed record MerchantPoints(MerchantId Merchant, int Points);
