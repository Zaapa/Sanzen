namespace Sanzen.Relay.Tests.Support;

/// <summary>Due datagrammi mandati sono uguali se partono dalla stessa porta, verso lo stesso capo, con gli stessi byte.</summary>
internal sealed class SentComparer : IEqualityComparer<SentDatagram>
{
    public static readonly SentComparer Instance = new();

    public bool Equals(SentDatagram? x, SentDatagram? y) =>
        x is not null && y is not null && x.FromPort == y.FromPort && x.To.Equals(y.To) && x.Data.AsSpan().SequenceEqual(y.Data);

    public int GetHashCode(SentDatagram obj) => HashCode.Combine(obj.FromPort, obj.To);
}
