using Godot;

namespace Sanzen.UI;

/// <summary>
/// Un riquadro cliccabile della schermata del personaggio (SNZ-195): una razza, una classe o un job, col nome e una riga di
/// descrizione dai registri. È un pulsante a due stati: quello scelto resta premuto. I testi sono chiavi, che si traducono da sole.
/// </summary>
public partial class ChoiceCard : Button
{
    public Label NameLabel => GetNode<Label>("Margin/Texts/Name");

    public Label DescriptionLabel => GetNode<Label>("Margin/Texts/Description");

    private MarginContainer Margin => GetNode<MarginContainer>("Margin");

    public override void _Ready() => Margin.MinimumSizeChanged += UpdateMinimumSize;

    /// <summary>Mostra il nome e la descrizione (chiavi di testo); senza descrizione, la sua riga non c'è.</summary>
    public void SetTexts(string nameKey, string? descriptionKey)
    {
        NameLabel.Text = nameKey;
        DescriptionLabel.Text = descriptionKey ?? string.Empty;
        DescriptionLabel.Visible = descriptionKey is not null;
    }

    // Il pulsante non è un contenitore: la sua misura tiene conto dei testi che porta dentro.
    public override Vector2 _GetMinimumSize() => IsNodeReady() ? Margin.GetCombinedMinimumSize() : Vector2.Zero;
}
