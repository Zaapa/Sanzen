namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>PROBE</c>, al canale di controllo, da chiunque: quale versione del protocollo parla il relay. Serve
/// a «Unisciti» e «Ospita» per dire «Relay da aggiornare» (ARCHITETTURA §6.2). L'intestazione porta la
/// versione di chi chiede; il relay risponde anche a una versione diversa dalla sua.
/// Forma (64 byte): [intestazione 4][zeri].
/// </summary>
public static class RelayProbe
{
    public static byte[] Encode() => RelayWire.NewRequest(RelayMessageKind.Probe);

    /// <summary>Vero se è un <c>PROBE</c> di qualunque versione (64 byte, riempimento a zero).</summary>
    public static bool IsProbe(ReadOnlySpan<byte> data) =>
        RelayWire.TryReadRequestHeader(data, out var kind, out _)
        && kind == RelayMessageKind.Probe
        && !data[RelayWire.HeaderLength..].ContainsAnyExcept((byte)0);
}
