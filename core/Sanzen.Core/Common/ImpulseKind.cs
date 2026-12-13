namespace Sanzen.Core.Common;

/// <summary>
/// Quale slancio sta facendo un corpo (SNZ-119): un movimento che, partito, va da sé fino alla fine. Il numero viaggia in rete
/// con lo stato del corpo: una voce nuova si aggiunge in fondo, con la sua <see cref="ImpulseShape"/>, e alza il protocollo.
/// </summary>
public enum ImpulseKind : byte
{
    /// <summary>Nessuno: ci si muove coi comandi.</summary>
    None,

    /// <summary>La scivolata di chi corre: il corpo è basso.</summary>
    Slide,

    /// <summary>Il dash (SNZ-113): breve e in piedi, verso dove ci si muove; all'inizio si schivano i colpi.</summary>
    Dash,
}
