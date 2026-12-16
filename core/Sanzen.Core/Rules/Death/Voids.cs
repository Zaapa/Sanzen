namespace Sanzen.Core.Rules.Death;

/// <summary>
/// Il vuoto sotto un luogo (SNZ-114, ARCHITETTURA §6.1): chi cade sotto il fondo del luogo di più di <c>death.voidDepth</c> metri non
/// ha più un pavimento dove atterrare, e torna in un punto sicuro del campo base. La soglia è dei parametri, non di chi la legge.
/// </summary>
public static class Voids
{
    /// <summary>
    /// Se un punto a quota <paramref name="y"/> (il fondo del luogo è a 0) è caduto nel vuoto: più in basso di <paramref name="depth"/>
    /// metri. Un numero che non è finito non è una caduta: i movimenti così l'ospite li rifiuta prima.
    /// </summary>
    public static bool IsLost(float y, float depth) => float.IsFinite(y) && y < -depth;
}
