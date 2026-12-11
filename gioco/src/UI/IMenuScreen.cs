using System;

namespace Sanzen.UI;

/// <summary>Una schermata interna del menu: prende il focus quando si apre e avvisa quando si chiude.</summary>
public interface IMenuScreen
{
    /// <summary>Scatta con «Indietro» o col tasto di annullamento (Esc, B del controller).</summary>
    event Action? Closed;

    void FocusFirst();
}
