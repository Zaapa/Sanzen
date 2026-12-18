using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Il posto di un annuncio sulla bacheca (SNZ-364, docs/BACHECA_QUEST.md §1): nel file è <c>"notice"</c> (un annuncio normale), <c>"bounty"</c>
/// (la taglia della settimana) o <c>"contract"</c> (il contratto della settimana). Quanti ne ha ogni bacheca lo dicono
/// <c>guild.boardNotices</c>, <c>guild.boardBounties</c> e <c>guild.boardContracts</c>.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<QuestBand>))]
public enum QuestBand
{
    Notice,
    Bounty,
    Contract,
}
