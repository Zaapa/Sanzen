using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// Il gruppo ha raggiunto una soglia di reputazione con un mercante (SNZ-31): il mercante ora paga di più e/o vende di più, e compare un
/// avviso (<c>trade.rank_reached</c>). Uno per soglia passata, la prima volta che si passa.
/// </summary>
/// <param name="Merchant">Il mercante.</param>
/// <param name="Rank">La soglia raggiunta, da 1 (la prima di <c>ranks</c>).</param>
/// <param name="Reputation">La reputazione del gruppo con quel mercante dopo la vendita.</param>
public sealed record MerchantRankReached(MerchantId Merchant, int Rank, int Reputation) : IDomainEvent;
