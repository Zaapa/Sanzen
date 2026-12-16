using Godot;

namespace Sanzen.UI.Directions;

/// <summary>
/// L'avviso in alto quando si cambia direzione dell'interfaccia (SNZ-194): il nome e le due righe d'intento, col tema della
/// direzione, per <see cref="Seconds"/> secondi; poi sparisce in <see cref="FadeSeconds"/>.
/// </summary>
public partial class DirectionToast : CanvasLayer
{
    private Tween? _tween;

    [Export]
    public float Seconds { get; set; }

    [Export]
    public float FadeSeconds { get; set; }

    public Control Box => GetNode<Control>("Box");

    public Label TitleLabel => GetNode<Label>("Box/Lines/Title");

    public Label IntentLabel => GetNode<Label>("Box/Lines/Intent");

    public override void _Ready() => Box.Visible = false;

    /// <summary>Mostra il titolo e l'intento, già tradotti; senza intento la seconda riga non c'è.</summary>
    public void Show(Theme? theme, string title, string? intent)
    {
        _tween?.Kill();
        Box.Theme = theme;
        TitleLabel.Text = title;
        IntentLabel.Text = intent ?? string.Empty;
        IntentLabel.Visible = intent is not null;
        Box.Visible = true;
        Box.Modulate = Colors.White;
        _tween = CreateTween();
        _tween.TweenInterval(Seconds);
        _tween.TweenProperty(Box, "modulate:a", 0f, FadeSeconds);
        _tween.TweenCallback(Callable.From(() => Box.Visible = false));
    }

    /// <summary>Lo toglie subito.</summary>
    public void Clear()
    {
        _tween?.Kill();
        Box.Visible = false;
    }
}
