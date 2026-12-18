using Godot;

namespace Sanzen.UI;

/// <summary>
/// Un avviso breve in alto (T-014; dal SNZ-130 chi decide in gruppo): compare con <see cref="ShowText"/> e sparisce allo scadere del
/// timer della scena. Il livello del personaggio non c'è più (SNZ-348): l'avviso dice i punti di classe a fine run (SNZ-347) e altro. Solo presentazione.
/// </summary>
public partial class LevelNotice : CanvasLayer
{
    /// <summary>L'etichetta dell'avviso: visibile solo mentre l'avviso è a schermo.</summary>
    public Label Label => GetNode<Label>("Label");

    private Timer HideTimer => GetNode<Timer>("HideTimer");

    public override void _Ready()
    {
        Label.Visible = false;
        HideTimer.Timeout += OnHideTimeout;
    }

    /// <summary>Mostra un avviso già tradotto e fa ripartire il timer che lo toglie.</summary>
    public void ShowText(string text)
    {
        Label.Text = text;
        Label.Visible = true;
        HideTimer.Start();
    }

    private void OnHideTimeout() => Label.Visible = false;
}
