using System.Numerics;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-94 (RF-104): dove sta sullo schermo ciò che la camera inquadra, e da che parte è ciò che non inquadra.
public class ScreenViewTests
{
    private const float Degree = MathF.PI / 180f;
    private static readonly Vector2 Screen = new(1920f, 1080f);
    private static readonly Vector3 Camera = new(3f, 2f, -5f);
    private static readonly ScreenBox Area = new(16f, 16f, 1888f, 1048f);

    [Theory]
    [InlineData(0f)]
    [InlineData(90f)]
    [InlineData(180f)]
    [InlineData(-90f)]
    [InlineData(37f)]
    public void APointAhead_IsAtTheCenter_AndOneBehindIsNotInView(float yawDegrees)
    {
        var view = View(yawDegrees);

        Assert.True(view.TryProject(At(yawDegrees, ahead: 10f, right: 0f), out var screen));
        Assert.Equal(960f, screen.X, 0.01f);
        Assert.Equal(540f, screen.Y, 0.01f);
        Assert.True(view.IsInView(At(yawDegrees, 10f, 0f)));
        Assert.False(view.IsInView(At(yawDegrees, -10f, 0f)));
        Assert.False(view.TryProject(At(yawDegrees, -10f, 0f), out _));
    }

    [Fact]
    public void TheProjection_HasTheYDownwards_AndTheVerticalFieldOfView()
    {
        var view = View(0f);
        var top = 10f * MathF.Tan(30f * Degree);

        Assert.True(view.TryProject(Camera + new Vector3(1f, top, -10f), out var screen));
        Assert.Equal(0f, screen.Y, 0.01f);
        Assert.True(screen.X > 960f);
        Assert.True(view.IsInView(Camera + new Vector3(0f, top - 0.01f, -10f)));
        Assert.False(view.IsInView(Camera + new Vector3(0f, top + 0.01f, -10f)));
    }

    [Fact]
    public void TheInclination_MovesThePointTheOtherWay()
    {
        var view = new ScreenView(Camera, new AimDirection(0f, -30f * Degree), 60f * Degree, Screen);

        // La camera guarda in giù di 30°: ciò che sta alla sua altezza è sul bordo in alto.
        Assert.True(view.TryProject(Camera + new Vector3(0f, 0f, -10f), out var screen));
        Assert.Equal(0f, screen.Y, 0.01f);
        Assert.True(view.TryProject(Camera + new Vector3(0f, -10f * MathF.Tan(30f * Degree), -10f), out screen));
        Assert.Equal(540f, screen.Y, 0.01f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(90f)]
    [InlineData(180f)]
    [InlineData(-90f)]
    public void WhatIsOut_IsOnItsSide_AndBehindIsAtTheBottom(float yawDegrees)
    {
        var view = View(yawDegrees);

        Assert.Equal(ScreenSide.Right, SideOf(view, At(yawDegrees, 2f, 10f)));
        Assert.Equal(ScreenSide.Left, SideOf(view, At(yawDegrees, 2f, -10f)));
        Assert.Equal(ScreenSide.Bottom, SideOf(view, At(yawDegrees, -10f, 0f)));
        Assert.Equal(ScreenSide.Bottom, SideOf(view, At(yawDegrees, -10f, 3f)));
        Assert.Equal(ScreenSide.Top, SideOf(view, At(yawDegrees, 5f, 0f, up: 10f)));

        var (right, left) = (view.DirectionTo(At(yawDegrees, -10f, 3f)), view.DirectionTo(At(yawDegrees, -10f, -3f)));
        Assert.True(right.X > 0f && left.X < 0f, "alle spalle si distingue la destra dalla sinistra");
        Assert.Equal(1f, right.Length(), 1e-4f);
    }

    // Guardando in giù, ciò che è dietro alla stessa quota sta «sopra» la camera: il segno va lo stesso in basso.
    [Theory]
    [InlineData(-65f)]
    [InlineData(-12f)]
    [InlineData(45f)]
    public void Behind_IsAtTheBottom_WithAnyInclination(float pitchDegrees)
    {
        var view = new ScreenView(Camera, new AimDirection(0f, pitchDegrees * Degree), 60f * Degree, Screen);

        Assert.Equal(ScreenSide.Bottom, SideOf(view, Camera + new Vector3(0f, -1f, 10f)));
        Assert.Equal(ScreenSide.Bottom, SideOf(view, Camera + new Vector3(0f, 1f, 10f)));
    }

    [Fact]
    public void TurningAround_TheMarkDoesNotJump()
    {
        var before = View(30f).DirectionTo(At(0f, 10f, 0f, up: -1f));
        for (var yaw = 31f; yaw <= 330f; yaw += 1f)
        {
            var now = View(yaw).DirectionTo(At(0f, 10f, 0f, up: -1f));
            Assert.True(Vector2.Distance(before, now) < 0.1f, $"a {yaw}° il segno salta da {before} a {now}");
            before = now;
        }
    }

    [Fact]
    public void AtTheEdge_TheBoxStaysInsideAndTouchesItsSide()
    {
        var size = new Vector2(200f, 40f);
        for (var angle = 0; angle < 360; angle += 5)
        {
            var (sin, cos) = MathF.SinCos(angle * Degree);
            var (box, side) = ScreenView.AtEdge(Area, new Vector2(cos, sin), size);
            var gap = side switch
            {
                ScreenSide.Left => box.Left - Area.Left,
                ScreenSide.Right => Area.Right - box.Right,
                ScreenSide.Top => box.Top - Area.Top,
                _ => Area.Bottom - box.Bottom,
            };
            Assert.Equal(0f, gap, 0.01f);
            Assert.True(box.IsInside(Area));
        }
    }

    // Il bordo si calcola con gli arrotondamenti: senza niente addosso il segno non si sposta, se no salta verso il centro.
    [Theory]
    [InlineData(1152f, 648f)]
    [InlineData(1024f, 768f)]
    [InlineData(1920f, 1080f)]
    [InlineData(3840f, 2160f)]
    public void AtTheEdge_WithNothingOnIt_TheMarkStaysThere(float width, float height)
    {
        var area = new ScreenBox(16f, 16f, width - 32f, height - 32f);
        ScreenBox[] crosshair = [ScreenBox.Around(new Vector2(width, height) / 2f, new Vector2(height / 9f))];
        for (var size = 44f; size < 260f; size += 3.7f)
        {
            for (var angle = 0f; angle < 360f; angle += 0.5f)
            {
                var (sin, cos) = MathF.SinCos(angle * Degree);
                var (box, _) = ScreenView.AtEdge(area, new Vector2(cos, sin), new Vector2(size, 52f));
                var settled = box.ClearOf(crosshair, area);
                Assert.True(box == settled, $"largo {size}, a {angle}° il segno va da {box} a {settled}");
            }
        }
    }

    [Theory]
    [InlineData(0f, 5f, 0f, 0f, false)]
    [InlineData(0f, 0f, 5f, 90f, false)]
    [InlineData(0f, 0f, -5f, -90f, false)]
    [InlineData(0f, -5f, 1f, 168.69f, true)]
    [InlineData(90f, 5f, 0f, 0f, false)]
    [InlineData(170f, 0f, 5f, 90f, false)]
    [InlineData(-170f, -5f, -1f, -168.69f, true)]
    public void ABlow_ComesFromItsSide_WhateverTheCameraLooksAt(float yawDegrees, float ahead, float right, float expected, bool behind)
    {
        var target = new Vector3(1f, 0f, 1f);
        var bearing = View(yawDegrees).BearingOf(target, At(yawDegrees, ahead, right) - Camera + target);

        Assert.Equal(expected, bearing / Degree, 0.1f);
        Assert.Equal(behind, ScreenView.IsBehind(bearing));
    }

    [Fact]
    public void TheSameBlow_TurnsWithTheCamera()
    {
        var (target, source) = (Vector3.Zero, new Vector3(0f, 0f, -4f));

        Assert.Equal(0f, View(0f).BearingOf(target, source) / Degree, 0.01f);
        Assert.Equal(90f, View(90f).BearingOf(target, source) / Degree, 0.01f);
        Assert.Equal(-90f, View(-90f).BearingOf(target, source) / Degree, 0.01f);
        Assert.True(ScreenView.IsBehind(View(180f).BearingOf(target, source)));
        Assert.Equal(0f, View(40f).BearingOf(target, target), 0.001f);
    }

    private static ScreenSide SideOf(ScreenView view, Vector3 point)
    {
        Assert.False(view.IsInView(point));
        return ScreenView.AtEdge(Area, view.DirectionTo(point), new Vector2(150f, 40f)).Side;
    }

    private static ScreenView View(float yawDegrees) => new(Camera, new AimDirection(yawDegrees * Degree, 0f), 60f * Degree, Screen);

    private static Vector3 At(float yawDegrees, float ahead, float right, float up = 0f) =>
        Camera + Vector3.Transform(new Vector3(right, up, -ahead), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yawDegrees * Degree));
}
