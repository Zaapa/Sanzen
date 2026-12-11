using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Validation;
using CoreError = Sanzen.Core.Common.Error;

namespace Sanzen.Boot;

/// <summary>
/// La schermata degli errori nei dati di gioco, all'avvio: una riga per errore, con file, ID, campo
/// e motivo. Il gioco si ferma qui e non entra in partita. I testi vengono dalle traduzioni
/// (<c>boot.content_errors.title</c>, <c>error.content.&lt;codice&gt;</c>).
/// </summary>
public partial class ContentErrorsScreen : CanvasLayer
{
    private const string TitleKey = "boot.content_errors.title";
    private const string ContentErrorKeyPrefix = "error.content.";
    private const string ErrorKeyPrefix = "error.";

    /// <summary>Il testo della lista, come si vede a schermo.</summary>
    public string ListText => GetNode<Label>("Margin/Rows/Scroll/List").Text;

    public void ShowErrors(IReadOnlyList<CoreError> errors)
    {
        GetNode<Label>("Margin/Rows/Title").Text = Tr(TitleKey);
        GetNode<Label>("Margin/Rows/Scroll/List").Text = string.Join("\n", errors.Select(Line));
    }

    private string Line(CoreError error) => error is ContentError content
        ? $"{content.File} · {content.EntryId} · {content.Field} · {Tr(ContentErrorKeyPrefix + content.Code)} ({content.Detail})"
        : $"{Tr(ErrorKeyPrefix + error.Code)} ({error.Detail})";
}
