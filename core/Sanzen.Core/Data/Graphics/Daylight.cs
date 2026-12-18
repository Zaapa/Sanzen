using System.Globalization;
using System.Numerics;

namespace Sanzen.Core.Data.Graphics;

/// <summary>La luce e il cielo a ogni ora del giorno, dai momenti di <c>luce.json</c> (SNZ-23, SNZ-271). Chiederli non crea memoria (ARCHITETTURA §9.2).</summary>
public sealed class Daylight
{
    private const double HoursPerDay = 24;

    private readonly double[] _hours;
    private readonly DaylightLook[] _looks;

    public Daylight(DaylightData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        RefreshSeconds = data.RefreshSeconds;
        Clouds = data.Clouds;
        _hours = [.. data.Moments.Select(moment => moment.Hour)];
        _looks = [.. data.Moments.Select(LookOf)];
    }

    public double RefreshSeconds { get; }

    /// <summary>Le nuvole dipinte, che non cambiano con l'ora: con l'ora cambiano i loro colori, e il tempo di gioco le fa scorrere.</summary>
    public CloudSettings Clouds { get; }

    /// <summary>La luce all'ora <paramref name="hour"/>, da 0 a 24 (6:30 è 6,5).</summary>
    public DaylightLook At(double hour)
    {
        var after = 0;
        while (after < _hours.Length && _hours[after] <= hour)
        {
            after++;
        }

        // Prima del primo momento e dopo l'ultimo si è a cavallo di mezzanotte: si va dall'ultimo al primo.
        var before = (after == 0 ? _hours.Length : after) - 1;
        after = after == _hours.Length ? 0 : after;
        var span = _hours[after] - _hours[before];
        var passed = hour - _hours[before];
        if (span <= 0)
        {
            span += HoursPerDay;
            passed += passed < 0 ? HoursPerDay : 0;
        }

        var (from, to, part) = (_looks[before], _looks[after], (float)(passed / span));
        return new DaylightLook(
            float.Lerp(from.SunTurn, to.SunTurn, part),
            float.Lerp(from.SunHeight, to.SunHeight, part),
            float.Lerp(from.SunEnergy, to.SunEnergy, part),
            Vector3.Lerp(from.SunColor, to.SunColor, part),
            float.Lerp(from.PlaceColor, to.PlaceColor, part),
            float.Lerp(from.SunGlow, to.SunGlow, part),
            float.Lerp(from.AmbientEnergy, to.AmbientEnergy, part),
            new SkyLook(
                Vector3.Lerp(from.Sky.Top, to.Sky.Top, part),
                Vector3.Lerp(from.Sky.Horizon, to.Sky.Horizon, part),
                Vector3.Lerp(from.Sky.Ground, to.Sky.Ground, part),
                Vector3.Lerp(from.Sky.CloudLight, to.Sky.CloudLight, part),
                Vector3.Lerp(from.Sky.CloudShade, to.Sky.CloudShade, part),
                float.Lerp(from.Sky.Stars, to.Sky.Stars, part)));
    }

    /// <summary>Se un testo è un colore <c>#rrggbb</c>.</summary>
    public static bool IsColor(string? text) => TryReadColor(text, out _);

    private static DaylightLook LookOf(DaylightMoment moment) => new(
        (float)moment.SunTurn,
        (float)moment.SunHeight,
        (float)moment.SunEnergy,
        ColorOf(moment.SunColor),
        (float)moment.PlaceColor,
        (float)moment.SunGlow,
        (float)moment.AmbientEnergy,
        new SkyLook(ColorOf(moment.SkyTop), ColorOf(moment.SkyHorizon), ColorOf(moment.SkyGround), ColorOf(moment.CloudLight), ColorOf(moment.CloudShade), (float)moment.Stars));

    private static Vector3 ColorOf(string text) => TryReadColor(text, out var color) ? color : throw new ArgumentException($"«{text}» non è un colore #rrggbb.", nameof(text));

    private static bool TryReadColor(string? text, out Vector3 color)
    {
        color = default;
        if (text is not { Length: 7 } || text[0] != '#' || !int.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        color = new Vector3((value >> 16) & 255, (value >> 8) & 255, value & 255) / 255f;
        return true;
    }
}
