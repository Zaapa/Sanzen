namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite ai client (SNZ-26): le strutture costruite sui lotti del campo base, tutte, nell'ordine in cui sono nate. Lo dice a chi
/// entra e a tutti quando se ne costruisce una: il client le mette sui suoi lotti come le ha l'ospite.
/// </summary>
public sealed record BaseCampUpdate(IReadOnlyList<NetPlot> Plots)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 25;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Le strutture lette dai byte, o <c>null</c> se non si leggono o una non dice lotto e struttura (il client tiene quelle di prima).</summary>
    public static BaseCampUpdate? FromBytes(byte[]? data) =>
        NetMessage.Read<BaseCampUpdate>(TypeId, data) is { Plots: { } plots } update
        && plots.All(plot => plot is { PlotId.Length: > 0, StructureId.Length: > 0 })
            ? update
            : null;
}
