using System.Globalization;
using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// La lettura di <c>grafica.json</c>, severa come quella degli altri dati (<see cref="StrictShape"/>): gli errori
/// nominano il percorso del campo (es. <c>levels.low.renderScale</c>) e si raccolgono tutti.
/// </summary>
public static class GraphicsReader
{
    public const string FileName = "grafica.json";

    private const int MinAtlasSize = 256;
    private const int MaxAtlasSize = 16384;

    public static Result<GraphicsData> Load(IContentSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var errors = new List<ContentError>();
        if (!source.TryReadText(FileName, out var text))
        {
            Report(string.Empty, ContentErrorCodes.MissingFile, FileName);
            return Result<GraphicsData>.Failure(errors);
        }

        GraphicsData? data = null;
        try
        {
            using var document = JsonDocument.Parse(text, StrictJson.DocumentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                Report(string.Empty, ContentErrorCodes.InvalidShape, "{ \"levels\": { … }, \"shadows\": { … }, \"viewDistances\": { … }, \"dungeon\": { … } }");
            }
            else
            {
                StrictShape.Check(document.RootElement, typeof(GraphicsData), string.Empty, Report);
                data = errors.Count == 0 ? Deserialize(document.RootElement) : null;
            }
        }
        catch (JsonException exception)
        {
            Report(string.Empty, ContentErrorCodes.InvalidJson, exception.Message);
        }

        if (data is not null)
        {
            CheckLevel("levels.low", data.Levels.Low);
            CheckLevel("levels.medium", data.Levels.Medium);
            CheckLevel("levels.high", data.Levels.High);
            CheckShadows("shadows.low", data.Shadows.Low);
            CheckShadows("shadows.high", data.Shadows.High);
            CheckRange("viewDistances.short", data.ViewDistances.Short);
            CheckRange("viewDistances.medium", data.ViewDistances.Medium);
            CheckRange("viewDistances.long", data.ViewDistances.Long);
            CheckRange("dungeon.view", data.Dungeon.View);
            Require(data.Dungeon.LinksSeen >= 0, "dungeon.linksSeen", data.Dungeon.LinksSeen, "[0, ∞)");
        }

        return errors.Count == 0 ? Result<GraphicsData>.Success(data!) : Result<GraphicsData>.Failure(errors);

        void Report(string field, string code, string detail) => errors.Add(new ContentError(FileName, string.Empty, field, code, detail));

        void Require(bool allowed, string field, double value, string range)
        {
            if (!allowed)
            {
                Report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
            }
        }

        GraphicsData? Deserialize(JsonElement root)
        {
            try
            {
                return root.Deserialize<GraphicsData>(JsonDefaults.Strict);
            }
            catch (JsonException exception)
            {
                Report(StrictJson.FieldOf(exception.Path), ContentErrorCodes.InvalidValue, exception.Message);
                return null;
            }
        }

        void CheckLevel(string field, GraphicsValues level)
        {
            Require(GraphicsValues.IsFrameLimit(level.MaxFps), $"{field}.maxFps", level.MaxFps, $"{{ {string.Join(", ", GraphicsValues.FrameLimits)} }}");
            Require(GraphicsValues.IsRenderScale(level.RenderScale), $"{field}.renderScale", level.RenderScale, $"[{GraphicsValues.MinRenderScale}, {GraphicsValues.MaxRenderScale}]");
        }

        void CheckShadows(string field, ShadowDetail shadows)
        {
            Require(shadows.AtlasSize is >= MinAtlasSize and <= MaxAtlasSize, $"{field}.atlasSize", shadows.AtlasSize, $"[{MinAtlasSize}, {MaxAtlasSize}]");
            Require(shadows.SunDistance > 0, $"{field}.sunDistance", shadows.SunDistance, "(0, ∞)");
        }

        // La nebbia copre il taglio: finisce prima del piano lontano.
        void CheckRange(string field, ViewRange range)
        {
            Require(range.FogBegin > 0, $"{field}.fogBegin", range.FogBegin, "(0, ∞)");
            Require(range.FogEnd > range.FogBegin, $"{field}.fogEnd", range.FogEnd, "(fogBegin, ∞)");
            Require(range.CameraFar >= range.FogEnd, $"{field}.cameraFar", range.CameraFar, "[fogEnd, ∞)");
        }
    }
}
