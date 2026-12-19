using System;
using System.Collections.Generic;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Guild;

namespace Sanzen.UI;

/// <summary>
/// Gli incarichi della gilda che chi gioca su questo PC può consegnare parlando con la segretaria (SNZ-368): quelli pronti, la consegna chiesta a
/// chi decide e la sua risposta (il motivo del no, o le monete del premio). Lo usa la finestra dei dialoghi sui nodi con <c>turnInNext</c>.
/// </summary>
public interface IQuestTurnIns
{
    /// <summary>Gli incarichi pronti adesso, nell'ordine in cui si sono presi.</summary>
    IReadOnlyList<QuestNotice> Ready();

    /// <summary>Chiede a chi decide di consegnare <paramref name="quest"/>.</summary>
    void TurnIn(QuestId quest);

    /// <summary>La risposta a una consegna: il codice del no (<c>null</c> se è un sì) e le monete del premio.</summary>
    event Action<QuestId, string?, int>? TurnedIn;

    /// <summary>Gli incarichi pronti possono essere cambiati (il diario o lo zaino).</summary>
    event Action? Changed;
}
