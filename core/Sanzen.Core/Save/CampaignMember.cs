namespace Sanzen.Core.Save;

/// <summary>Un membro della partita: il suo <c>memberId</c> (dalle impostazioni locali, §6.5) e il nome mostrato.</summary>
public sealed record CampaignMember(Guid MemberId, string DisplayName);
