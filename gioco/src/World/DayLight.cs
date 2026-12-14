using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Rules.Time;

namespace Sanzen.World;

/// <summary>
/// La luce dell'ora (SNZ-23, ARCHITETTURA §7.6): nei luoghi all'aperto il sole, il cielo e la luce d'ambiente del luogo cambiano
/// col calendario, come dice <c>luce.json</c> (<see cref="Daylight"/>); di notte il sole fa da luna. Parte sempre da ciò che il
/// luogo ha di suo e lo modula, quindi a metà giornata il luogo è quello disegnato. Al chiuso, dove il sole non c'è, non fa niente.
/// Le ombre e le distanze restano di <see cref="LocationGraphics"/>.
/// </summary>
public partial class DayLight : Node
{
    // Oltre, il sole sarebbe sulla verticale e girarlo non avrebbe più senso.
    private static readonly float MaxHeight = Mathf.DegToRad(89f);

    private GameCalendar? _calendar;
    private Daylight? _light;
    private double _wait;
    private IReadOnlyList<(OmniLight3D Light, float Energy)> _openings = [];

    private DirectionalLight3D? _sun;
    private Environment? _environment;
    private ProceduralSkyMaterial? _sky;

    // Ciò che il luogo ha di suo.
    private (float Turn, float Height, Color Color, float Energy) _ownSun;
    private (Color Top, Color Horizon, Color GroundBottom, Color GroundHorizon, float SunAngle) _ownSky;
    private float _ownAmbient;

    [Export]
    public NodePath EnvironmentPath { get; set; } = new();

    [Export]
    public NodePath SunPath { get; set; } = new();

    public override void _Ready() => TakePlace();

    /// <summary>Da ora la luce segue questo calendario.</summary>
    public void Follow(GameCalendar calendar, Daylight? light)
    {
        (_calendar, _light) = (calendar, light);
        Apply();
    }

    /// <summary>Da ora seguono il sole anche le luci che in <paramref name="place"/> entrano da un'apertura (SNZ-24): di notte sono spente.</summary>
    public void Light(LevelPlace place)
    {
        _openings = place.Openings;
        Apply();
    }

    /// <summary>L'ambiente e il sole del luogo sono cambiati: si riparte da questi. La chiama chi li cambia.</summary>
    public void TakePlace()
    {
        (_environment, _sky) = (null, null);
        _sun = GetNode<DirectionalLight3D>(SunPath);
        if (!_sun.Visible)
        {
            return;
        }

        // Una copia: l'originale sta nella scena, che il gioco tiene e riapre.
        var world = GetNode<WorldEnvironment>(EnvironmentPath);
        _environment = (Environment)world.Environment.Duplicate(true);
        world.Environment = _environment;
        _ownAmbient = _environment.AmbientLightEnergy;
        var towards = _sun.Basis.Z.Normalized();
        _ownSun = (Mathf.Atan2(towards.X, towards.Z), Mathf.Asin(towards.Y), _sun.LightColor, _sun.LightEnergy);
        _sky = _environment.Sky?.SkyMaterial as ProceduralSkyMaterial;
        if (_sky is not null)
        {
            _ownSky = (_sky.SkyTopColor, _sky.SkyHorizonColor, _sky.GroundBottomColor, _sky.GroundHorizonColor, _sky.SunAngleMax);
        }

        Apply();
    }

    public override void _Process(double delta)
    {
        _wait -= delta;
        if (_wait <= 0)
        {
            Apply();
        }
    }

    // Più volte al secondo: qui non si crea memoria (ARCHITETTURA §9.2).
    private void Apply()
    {
        if (_light is null || _calendar is not { IsRunning: true })
        {
            return;
        }

        _wait = _light.RefreshSeconds;
        var look = _light.At(_calendar.HourOfDay);
        for (var index = 0; index < _openings.Count; index++)
        {
            var (opening, energy) = _openings[index];
            opening.LightEnergy = energy * look.DayEnergy;
            opening.Visible = look.DayEnergy > 0f;
        }

        if (_environment is null || _sun is null)
        {
            return;
        }

        _sun.Basis = Basis.FromEuler(new Vector3(-Mathf.Min(MaxHeight, _ownSun.Height * look.SunHeight), _ownSun.Turn + Mathf.DegToRad(look.SunTurn), 0f));
        _sun.LightColor = Colors.White.Lerp(_ownSun.Color, look.PlaceColor) * ToColor(look.SunColor);
        _sun.LightEnergy = _ownSun.Energy * look.SunEnergy;
        _environment.AmbientLightEnergy = _ownAmbient * look.AmbientEnergy;
        if (_sky is not null)
        {
            var tint = ToColor(look.Sky);
            _sky.SkyTopColor = _ownSky.Top * tint;
            _sky.SkyHorizonColor = _ownSky.Horizon * tint;
            _sky.GroundBottomColor = _ownSky.GroundBottom * tint;
            _sky.GroundHorizonColor = _ownSky.GroundHorizon * tint;
            _sky.SunAngleMax = _ownSky.SunAngle * look.SunGlow;
        }
    }

    private static Color ToColor(System.Numerics.Vector3 color) => new(color.X, color.Y, color.Z);
}
