using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Support;

/// <summary>I limiti del movimento delle prove: quelli del gioco di oggi, e altre velocità per ciò che verrà.</summary>
internal static class TestMovement
{
    public const float Gravity = 15f;

    public static MoveLimits At(float maxSpeed) => new(maxSpeed, MaxClimb: 1f, Gravity, MaxFallSpeed: 20f);
}
