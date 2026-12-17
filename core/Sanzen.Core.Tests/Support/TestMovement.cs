using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Support;

/// <summary>I limiti del movimento delle prove: quelli del gioco di oggi, e altre velocità per ciò che verrà.</summary>
internal static class TestMovement
{
    public const float Gravity = 15f;

    /// <summary>La scivolata di <c>parametri_provvisori.json</c>.</summary>
    public static readonly ImpulseShape Slide = new(StartShare: 1.1f, EndShare: 0.3f, Seconds: 0.8f, RestSeconds: 0.5f);

    /// <summary>Il dash di <c>parametri_provvisori.json</c>.</summary>
    public static readonly ImpulseShape Dash = new(StartShare: 3.05f, EndShare: 0.3f, Seconds: 0.3f, RestSeconds: 1f, WalkSeconds: 0.5f, DodgeSeconds: 0.15f, Interrupts: true);

    /// <summary>Il salto di <c>parametri_provvisori.json</c>.</summary>
    public static readonly JumpShape Jump = new(Height: 1.1f, EarlySeconds: 0.12f, LateSeconds: 0.1f, AirAcceleration: 6f);

    /// <summary>Un'andatura sola: si va a <paramref name="maxSpeed"/> da ogni parte.</summary>
    public static MoveLimits At(float maxSpeed) => new(maxSpeed, maxSpeed, RunMaxDegrees: 100f, StrikeSeconds: 0.5f, CrouchSpeed: 2.5f, Slide, Dash, Jump, GaitAcceleration: 15f, MaxClimb: 1f, Gravity, MaxFallSpeed: 20f);

    /// <summary>I parametri di chi cammina a <paramref name="moveSpeed"/> e corre a 8 m/s, o alla stessa velocità se è di più.</summary>
    public static MovementParameters Walking(float moveSpeed) =>
        new(moveSpeed, MathF.Max(8f, moveSpeed), RunMaxDegrees: 100f, GaitAcceleration: 15f, StrikeSeconds: 0.5f, StandHeight: 1.8f, CrouchHeight: 1.45f, CrouchSpeed: 2.5f, Slide, Dash, Jump, Gravity, MaxFallSpeed: 20f, MaxSlopeDegrees: 45f, MapSpeed: MathF.Min(2.5f, moveSpeed));
}
