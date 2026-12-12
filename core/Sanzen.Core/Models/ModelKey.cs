using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Un fotogramma chiave: lo scarto dal riposo, in gradi o in unità. Da qui al seguente si va diritti, o con
/// <paramref name="IsStep"/> si resta fermi.
/// </summary>
public sealed record ModelKey(float Time, Vector3 Value, bool IsStep);
