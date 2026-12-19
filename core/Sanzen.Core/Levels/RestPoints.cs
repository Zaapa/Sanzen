namespace Sanzen.Core.Levels;

/// <summary>
/// I punti con nome della stanza di riposo (SNZ-171, DG-13; li mette SNZ-172 col marcatore generico <c>punto &lt;x&gt; &lt;strato&gt; &lt;z&gt;
/// &lt;nome&gt;</c>): il gioco li cerca per nome.
/// </summary>
public static class RestPoints
{
    /// <summary>Il punto d'estrazione, accanto al fuoco: da qui, con la conferma, si torna in città.</summary>
    public const string Extraction = "estrazione";

    /// <summary>La soglia, una per uscita, sulla prima cella della stanza: i nemici si fermano lì.</summary>
    public const string Threshold = "soglia_riposo";
}
