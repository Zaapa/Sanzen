using Godot;

namespace Sanzen.UI;

/// <summary>
/// Un campione della tavolozza nella schermata del personaggio (SNZ-195): un quadrato del colore di una tinta dei dati, che si
/// sceglie col clic o con la conferma. Quello scelto resta premuto, col bordo chiaro; il focus ha il suo bordo. Le misure e i
/// bordi sono negli stili della scena: qui si mette solo il colore della tinta.
/// </summary>
public partial class ColorSwatch : Button
{
    private static readonly StringName[] Styles = ["normal", "hover", "pressed", "hover_pressed", "disabled"];

    /// <summary>L'ID della tinta.</summary>
    public string DyeId { get; private set; } = string.Empty;

    /// <summary>Il colore che si vede.</summary>
    public Color Tone { get; private set; }

    /// <summary>Prende il colore della tinta: ogni stile della scena, con il colore al posto del suo.</summary>
    public void Paint(string dyeId, Color tone)
    {
        DyeId = dyeId;
        Tone = tone;
        foreach (var name in Styles)
        {
            if (GetThemeStylebox(name) is StyleBoxFlat style)
            {
                var painted = (StyleBoxFlat)style.Duplicate();
                painted.BgColor = new Color(tone, style.BgColor.A);
                AddThemeStyleboxOverride(name, painted);
            }
        }
    }
}
