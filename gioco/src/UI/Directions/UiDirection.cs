using Godot;

namespace Sanzen.UI.Directions;

/// <summary>
/// Una direzione dell'interfaccia da provare (SNZ-194): il suo <see cref="Theme"/> e le scene che le danno forma sulle
/// schermate campione (lo sfondo del menu, l'HUD, il mirino), coi tempi dei suoi movimenti. Sta in un <c>.tres</c> della sua
/// cartella in <c>scenes/ui/direzioni/</c>; la applica <see cref="UiDirectionLooks"/>. Niente regole né dati del gioco.
/// </summary>
public partial class UiDirection : Resource
{
    /// <summary>La lettera con cui la si chiama (A, B, C).</summary>
    [Export]
    public string Letter { get; set; } = string.Empty;

    /// <summary>La chiave del nome, in testi.csv.</summary>
    [Export]
    public string NameKey { get; set; } = string.Empty;

    /// <summary>La chiave delle due righe d'intento, in testi.csv.</summary>
    [Export]
    public string IntentKey { get; set; } = string.Empty;

    [Export]
    public Theme? Theme { get; set; }

    /// <summary>Ciò che sta dietro al menu principale: lo sfondo, a tutto schermo.</summary>
    [Export]
    public PackedScene? MenuBackdrop { get; set; }

    /// <summary>
    /// Dove sta il menu principale, in frazioni dello schermo (sinistra, alto, destra, basso): il riquadro in cui si centra.
    /// </summary>
    [Export]
    public Vector4 MenuArea { get; set; } = new(0f, 0f, 1f, 1f);

    /// <summary>L'HUD in partita (<see cref="DirectionHud"/>), al posto di vita e pozione di oggi.</summary>
    [Export]
    public PackedScene? Hud { get; set; }

    /// <summary>Il mirino, al posto del punto di oggi; il suo centro è nell'origine.</summary>
    [Export]
    public PackedScene? Crosshair { get; set; }

    /// <summary>Quanto dura l'entrata di una schermata, in secondi.</summary>
    [Export]
    public float EnterSeconds { get; set; }

    /// <summary>Da dove entra una schermata, in pixel rispetto al suo posto.</summary>
    [Export]
    public Vector2 EnterOffset { get; set; }

    /// <summary>La curva dell'entrata.</summary>
    [Export]
    public Tween.TransitionType EnterTransition { get; set; } = Tween.TransitionType.Linear;

    /// <summary>Quanto si ingrandisce una voce quando prende il focus, e poi torna a 1.</summary>
    [Export]
    public float FocusScale { get; set; } = 1f;

    [Export]
    public float FocusSeconds { get; set; }

    [Export]
    public Tween.TransitionType FocusTransition { get; set; } = Tween.TransitionType.Linear;
}
