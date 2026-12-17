using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Rules.Time;

namespace Sanzen.World;

/// <summary>
/// La luce dell'ora (SNZ-23, ARCHITETTURA §7.6): nei luoghi all'aperto il sole e la luce d'ambiente del luogo cambiano col calendario,
/// come dice <c>luce.json</c> (<see cref="Daylight"/>); di notte il sole fa da luna. Parte sempre da ciò che il luogo ha di suo e lo
/// modula, quindi a metà giornata il luogo è quello disegnato. Il cielo (SNZ-271) è lo shader <c>materiali/cielo.tres</c>, coi colori,
/// le stelle e il disco dell'ora, e le nuvole a voxel sono <see cref="SkyClouds"/>. Al chiuso, dove il sole non c'è, non fa niente e le
/// nuvole sono spente. Le ombre e le distanze restano di <see cref="LocationGraphics"/>.
/// </summary>
public partial class DayLight : Node
{
    // Oltre, il sole sarebbe sulla verticale e girarlo non avrebbe più senso.
    private static readonly float MaxHeight = Mathf.DegToRad(89f);

    private GameCalendar? _calendar;
    private Daylight? _light;
    private double _wait;
    private IReadOnlyList<(OmniLight3D Light, float Energy)> _openings = [];

    private static readonly StringName TopName = "alto";
    private static readonly StringName HorizonName = "orizzonte";
    private static readonly StringName GroundName = "terra";
    private static readonly StringName CloudLightName = "nuvola_luce";
    private static readonly StringName CloudShadeName = "nuvola_ombra";
    private static readonly StringName StarsName = "stelle";
    private static readonly StringName MoonName = "luna";
    private static readonly StringName GlowName = "bagliore";
    private static readonly StringName CoverName = "copertura";
    private static readonly StringName SoftnessName = "morbidezza";
    private static readonly StringName DriftName = "scorre";

    private DirectionalLight3D? _sun;
    private Environment? _environment;
    private ShaderMaterial? _sky;
    private SkyClouds? _clouds;

    // Ciò che il luogo ha di suo.
    private (float Turn, float Height, Color Color, float Energy) _ownSun;
    private float _ownAmbient;

    [Export]
    public NodePath EnvironmentPath { get; set; } = new();

    [Export]
    public NodePath SunPath { get; set; } = new();

    /// <summary>Le nuvole a voxel (SNZ-271); senza, il cielo ha solo quelle dipinte.</summary>
    [Export]
    public NodePath CloudsPath { get; set; } = new();

    public override void _Ready() => TakePlace();

    /// <summary>Da ora la luce segue questo calendario.</summary>
    public void Follow(GameCalendar calendar, Daylight? light)
    {
        (_calendar, _light) = (calendar, light);
        if (light is not null)
        {
            _clouds?.Shape(light.Clouds);
        }

        Cloud();
        Apply();
    }

    /// <summary>Da ora seguono il sole anche le luci che in <paramref name="place"/> entrano da un'apertura (SNZ-24): di notte sono spente.</summary>
    public void Light(LevelPlace place)
    {
        _openings = place.Openings;

        // Le nuvole stanno sopra il mezzo del luogo.
        if (_clouds is not null)
        {
            _clouds.Position = place.Position + new Vector3(place.Plan.Level.Width / 2f, 0f, place.Plan.Level.Depth / 2f);
        }

        Apply();
    }

    /// <summary>L'ambiente e il sole del luogo sono cambiati: si riparte da questi. La chiama chi li cambia.</summary>
    public void TakePlace()
    {
        (_environment, _sky) = (null, null);
        _sun = GetNode<DirectionalLight3D>(SunPath);
        _clouds = CloudsPath.IsEmpty ? null : GetNode<SkyClouds>(CloudsPath);
        if (_clouds is not null)
        {
            _clouds.Visible = _sun.Visible;
            if (_light is not null)
            {
                _clouds.Shape(_light.Clouds);
            }
        }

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
        _sky = _environment.Sky?.SkyMaterial as ShaderMaterial;
        Cloud();
        Apply();
    }

    public override void _Process(double delta)
    {
        Drift();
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
        var sky = look.Sky;
        if (_sky is not null)
        {
            _sky.SetShaderParameter(TopName, ToColor(sky.Top));
            _sky.SetShaderParameter(HorizonName, ToColor(sky.Horizon));
            _sky.SetShaderParameter(GroundName, ToColor(sky.Ground));
            _sky.SetShaderParameter(CloudLightName, ToColor(sky.CloudLight));
            _sky.SetShaderParameter(CloudShadeName, ToColor(sky.CloudShade));
            _sky.SetShaderParameter(StarsName, sky.Stars);
            _sky.SetShaderParameter(MoonName, look.IsMoon ? 1f : 0f);
            _sky.SetShaderParameter(GlowName, look.SunGlow);
        }

        _clouds?.Paint(ToColor(sky.CloudLight), ToColor(sky.CloudShade));
    }

    // Le nuvole dipinte: quante e quanto vanno non cambiano con l'ora.
    private void Cloud()
    {
        if (_sky is null || _light is null)
        {
            return;
        }

        var clouds = _light.Clouds;
        _sky.SetShaderParameter(CoverName, (float)clouds.PaintedCover);
        _sky.SetShaderParameter(SoftnessName, (float)clouds.PaintedSoftness);
        Drift();
    }

    // A ogni fotogramma, perché le nuvole scorrano lisce: di quanto si sono mosse dipende solo dall'ora di gioco, che è di tutti, quindi
    // alla stessa ora stanno nello stesso punto su ogni PC e non saltano mai (il TIME degli shader ricomincia ogni ora). Non crea memoria.
    private void Drift()
    {
        if (_light is null || _calendar is not { IsRunning: true } || _sun is not { Visible: true })
        {
            return;
        }

        var minutes = _calendar.ElapsedMinutes;
        var painted = _light.Clouds.PaintedShift(minutes);
        _sky?.SetShaderParameter(DriftName, new Vector2(painted.X, painted.Y));
        _clouds?.Carry(_light.Clouds.VoxelShift(minutes));
    }

    private static Color ToColor(System.Numerics.Vector3 color) => new(color.X, color.Y, color.Z);
}
