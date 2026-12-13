using Godot;

namespace Sanzen.UI;

/// <summary>
/// «Caricamento…» (SNZ-105): copre lo schermo mentre una scena si carica e si disegna la prima volta, che su un PC nuovo
/// può fermare il gioco per un secondo. Sta sopra i menu, e non prende né il focus né il mouse.
/// </summary>
public partial class LoadingScreen : CanvasLayer
{
    // Sempre pronta, ma fuori dallo schermo: un controllo che diventa visibile si disegna solo alla fine del fotogramma,
    // e qui serve subito, prima di fermarsi a caricare.
    private static readonly Vector2 Away = new(0f, 100_000f);

    /// <summary>Se adesso copre lo schermo.</summary>
    public bool Covers => Offset == Vector2.Zero;

    public override void _Ready() => Offset = Away;

    /// <summary>Copre lo schermo, e il fotogramma è già a schermo quando torna; dice anche il nome del luogo, se <paramref name="place"/> è la sua chiave.</summary>
    public void Cover(string? place = null)
    {
        GetNode<Label>("Place").Text = place ?? string.Empty;
        Offset = Vector2.Zero;
        RenderingServer.ForceDraw();
    }

    public void Uncover() => Offset = Away;
}
