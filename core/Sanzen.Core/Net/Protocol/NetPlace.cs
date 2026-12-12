namespace Sanzen.Core.Net.Protocol;

/// <summary>Un punto del mondo come viaggia (T-011): il luogo, come testo, e le coordinate nel luogo, in metri.</summary>
public sealed record NetPlace(string LocationId, float X, float Y, float Z);
