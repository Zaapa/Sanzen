namespace Sanzen.Core.Common;

/// <summary>
/// Dove guarda una faccia (SNZ-147), dalla parte del personaggio. Il numero viaggia in rete: una voce nuova si aggiunge in fondo
/// e alza il protocollo.
/// </summary>
public enum FaceLook : byte
{
    Ahead,
    Left,
    Right,
}
