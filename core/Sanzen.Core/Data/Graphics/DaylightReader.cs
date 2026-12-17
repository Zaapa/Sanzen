using System.Globalization;
using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// La lettura di <c>luce.json</c> (SNZ-23), severa come quella di <see cref="GraphicsReader"/>: gli errori nominano il percorso del
/// campo (es. <c>moments[3].sky</c>) e si raccolgono tutti.
/// </summary>
public static class DaylightReader
{
    public const string FileName = "luce.json";

    public static Result<Daylight> Load(IContentSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var errors = new List<ContentError>();
        if (!source.TryReadText(FileName, out var text))
        {
            Report(string.Empty, ContentErrorCodes.MissingFile, FileName);
            return Result<Daylight>.Failure(errors);
        }

        DaylightData? data = null;
        try
        {
            using var document = JsonDocument.Parse(text, StrictJson.DocumentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                Report(string.Empty, ContentErrorCodes.InvalidShape, "{ \"refreshSeconds\": …, \"clouds\": { … }, \"moments\": [ … ] }");
            }
            else
            {
                StrictShape.Check(document.RootElement, typeof(DaylightData), string.Empty, Report);
                data = errors.Count == 0 ? Deserialize(document.RootElement) : null;
            }
        }
        catch (JsonException exception)
        {
            Report(string.Empty, ContentErrorCodes.InvalidJson, exception.Message);
        }

        if (data is not null)
        {
            CheckData(data);
        }

        return errors.Count == 0 ? Result<Daylight>.Success(new Daylight(data!)) : Result<Daylight>.Failure(errors);

        void Report(string field, string code, string detail) => errors.Add(new ContentError(FileName, string.Empty, field, code, detail));

        void Require(bool allowed, string field, double value, string range)
        {
            if (!allowed)
            {
                Report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
            }
        }

        DaylightData? Deserialize(JsonElement root)
        {
            try
            {
                return root.Deserialize<DaylightData>(JsonDefaults.Strict);
            }
            catch (JsonException exception)
            {
                Report(StrictJson.FieldOf(exception.Path), ContentErrorCodes.InvalidValue, exception.Message);
                return null;
            }
        }

        void CheckData(DaylightData read)
        {
            Require(read.RefreshSeconds > 0, "refreshSeconds", read.RefreshSeconds, "(0, ∞)");
            if (read.Clouds is null)
            {
                Report("clouds", ContentErrorCodes.InvalidValue, "null");
            }
            else
            {
                CheckClouds(read.Clouds);
            }

            if (read.Moments.Count == 0)
            {
                Report("moments", ContentErrorCodes.OutOfRange, "[] : serve almeno un momento");
            }

            var previous = -1.0;
            for (var index = 0; index < read.Moments.Count; index++)
            {
                var field = $"moments[{index}]";

                // In un elenco JSON può esserci un null, anche dove il tipo non lo prevede.
                if (read.Moments[index] is not { } moment)
                {
                    Report(field, ContentErrorCodes.InvalidValue, "null");
                    continue;
                }

                Require(moment.Hour is >= 0 and < 24 && moment.Hour > previous, $"{field}.hour", moment.Hour, previous < 0 ? "[0, 24)" : $"({previous.ToString(CultureInfo.InvariantCulture)}, 24): in ordine d'ora");
                previous = Math.Max(previous, moment.Hour);
                Require(moment.SunTurn is >= -180 and <= 180, $"{field}.sunTurn", moment.SunTurn, "[-180, 180]");
                Require(moment.SunHeight > 0, $"{field}.sunHeight", moment.SunHeight, "(0, ∞)");
                Require(moment.SunEnergy >= 0, $"{field}.sunEnergy", moment.SunEnergy, "[0, ∞)");
                Require(moment.PlaceColor is >= 0 and <= 1, $"{field}.placeColor", moment.PlaceColor, "[0, 1]");
                Require(moment.SunGlow is >= 0 and <= 1, $"{field}.sunGlow", moment.SunGlow, "[0, 1]");
                Require(moment.AmbientEnergy >= 0, $"{field}.ambientEnergy", moment.AmbientEnergy, "[0, ∞)");
                Require(moment.Stars is >= 0 and <= 1, $"{field}.stars", moment.Stars, "[0, 1]");
                CheckColor($"{field}.sunColor", moment.SunColor);
                CheckColor($"{field}.skyTop", moment.SkyTop);
                CheckColor($"{field}.skyHorizon", moment.SkyHorizon);
                CheckColor($"{field}.skyGround", moment.SkyGround);
                CheckColor($"{field}.cloudLight", moment.CloudLight);
                CheckColor($"{field}.cloudShade", moment.CloudShade);
            }
        }

        void CheckClouds(CloudSettings clouds)
        {
            Require(clouds.WindDegrees is >= -180 and <= 180, "clouds.windDegrees", clouds.WindDegrees, "[-180, 180]");
            Require(clouds.PaintedSpeed >= 0, "clouds.paintedSpeed", clouds.PaintedSpeed, "[0, ∞)");
            Require(clouds.PaintedCover is >= 0 and <= 1, "clouds.paintedCover", clouds.PaintedCover, "[0, 1]");
            Require(clouds.PaintedSoftness is > 0 and <= 1, "clouds.paintedSoftness", clouds.PaintedSoftness, "(0, 1]");
            Require(clouds.VoxelClouds >= 0, "clouds.voxelClouds", clouds.VoxelClouds, "[0, ∞)");
            Require(clouds.VoxelSize > 0, "clouds.voxelSize", clouds.VoxelSize, "(0, ∞)");
            Require(clouds.VoxelHeightMin >= 0, "clouds.voxelHeightMin", clouds.VoxelHeightMin, "[0, ∞)");
            Require(clouds.VoxelHeightMax >= clouds.VoxelHeightMin, "clouds.voxelHeightMax", clouds.VoxelHeightMax, $"[{clouds.VoxelHeightMin.ToString(CultureInfo.InvariantCulture)}, ∞): non sotto voxelHeightMin");
            Require(clouds.VoxelRadius > 0, "clouds.voxelRadius", clouds.VoxelRadius, "(0, ∞)");
            Require(clouds.VoxelSpeed >= 0, "clouds.voxelSpeed", clouds.VoxelSpeed, "[0, ∞)");
        }

        void CheckColor(string field, string? color)
        {
            if (!Daylight.IsColor(color))
            {
                Report(field, ContentErrorCodes.InvalidValue, $"«{color}»: un colore #rrggbb");
            }
        }
    }
}
