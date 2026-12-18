using System.Globalization;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Data.Validation;

/// <summary>
/// Quanti annunci ha ogni posto della bacheca (SNZ-366, nota 2734 di SNZ-371): la bacheca di ogni giocatore mostra <c>guild.boardNotices</c>
/// annunci normali, <c>guild.boardBounties</c> taglie e <c>guild.boardContracts</c> contratti, scelti fra quelli di <c>quest.json</c>; con meno
/// annunci di un posto nel file la bacheca resterebbe con un buco. È un errore di <c>quest.json</c>, senza annuncio (il file intero), sul campo
/// <c>band</c>. Senza parametri, senza <c>quest.json</c> nel catalogo o senza nessun annuncio (nessuna bacheca) non c'è niente da contare.
/// </summary>
internal static class QuestBandCheck
{
    public static void Check(ContentDb content, List<ContentError> errors)
    {
        if (!content.HasParameters || !content.HasRegistry<QuestDef>() || content.Quests.All.Count == 0)
        {
            return;
        }

        var guild = content.Parameters.Guild;
        foreach (var (band, name, parameter, wanted) in new[]
        {
            (QuestBand.Notice, "notice", "guild.boardNotices", guild.BoardNotices),
            (QuestBand.Bounty, "bounty", "guild.boardBounties", guild.BoardBounties),
            (QuestBand.Contract, "contract", "guild.boardContracts", guild.BoardContracts),
        })
        {
            var written = content.Quests.All.Count(quest => quest.Band == band);
            if (written < wanted)
            {
                errors.Add(new ContentError(content.Quests.FileName, string.Empty, "band", ContentErrorCodes.OutOfRange,
                    string.Create(CultureInfo.InvariantCulture, $"{name}: {written} annunci, la bacheca ne mostra {wanted} ({parameter})")));
            }
        }
    }
}
