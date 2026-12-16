using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Validation;
using CoreError = Sanzen.Core.Common.Error;

namespace Sanzen.Boot;

/// <summary>
/// La schermata degli errori nei dati di gioco, all'avvio: una riga per errore, con file, ID, campo
/// e motivo (di un <c>.livello</c>: file, riga, parte e motivo). Il gioco si ferma qui e non entra in partita. I testi vengono dalle traduzioni
/// (<c>boot.content_errors.title</c>, <c>error.content.&lt;codice&gt;</c>).
/// </summary>
public partial class ContentErrorsScreen : CanvasLayer
{
    private const string TitleKey = "boot.content_errors.title";
    private const string ContentErrorKeyPrefix = "error.content.";
    private const string ErrorKeyPrefix = "error.";

    /// <summary>Il testo della lista, come si vede a schermo.</summary>
    public string ListText => GetNode<Label>("Margin/Frame/Rows/Scroll/List").Text;

    private IReadOnlyList<CoreError> _errors = [];

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree() => Localization.LanguageChanged -= Refresh;

    public void ShowErrors(IReadOnlyList<CoreError> errors)
    {
        _errors = errors;
        Refresh();
    }

    // Anche cambiando lingua mentre la schermata è aperta, senza riavviare.
    private void Refresh()
    {
        GetNode<Label>("Margin/Frame/Rows/Title").Text = Tr(TitleKey);
        GetNode<Label>("Margin/Frame/Rows/Scroll/List").Text = string.Join("\n", _errors.Select(Line));
    }

    private string Line(CoreError error) => error is ContentError content
        ? $"{content.Place} · {Tr(ContentErrorKeyPrefix + content.Code)} ({content.Detail})"
        : $"{Tr(ErrorKeyPrefix + error.Code)} ({error.Detail})";
}
