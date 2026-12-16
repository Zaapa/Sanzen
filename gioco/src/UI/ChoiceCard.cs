using Godot;

namespace Sanzen.UI;

/// <summary>
/// Un riquadro cliccabile della schermata del personaggio (SNZ-195): una razza, una classe o un job, col nome e una riga di
/// descrizione dai registri. È un pulsante a due stati: quello scelto resta premuto. I testi sono chiavi, che si traducono da sole.
/// Il riquadro ha la misura fissa della scena, uguale per tutti: la descrizione va a capo dentro, e quello che non ci sta finisce
/// coi puntini, senza uscire dal riquadro.
/// </summary>
public partial class ChoiceCard : Button
{
    public Label NameLabel => GetNode<Label>("Margin/Texts/Name");

    public Label DescriptionLabel => GetNode<Label>("Margin/Texts/Description");

    /// <summary>Mostra il nome e la descrizione (chiavi di testo); senza descrizione, la sua riga non c'è.</summary>
    public void SetTexts(string nameKey, string? descriptionKey)
    {
        NameLabel.Text = nameKey;
        DescriptionLabel.Text = descriptionKey ?? string.Empty;
        DescriptionLabel.Visible = descriptionKey is not null;
        TooltipText = descriptionKey ?? string.Empty;
    }
}
