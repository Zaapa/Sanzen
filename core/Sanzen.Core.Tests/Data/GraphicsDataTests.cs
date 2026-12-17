using System.Text.Json.Nodes;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-96, RF-105: i tre livelli della grafica stanno in gioco/dati/grafica.json, fuori dall'impronta dei dati.
public sealed class GraphicsDataTests
{
    /// <summary>La mira arriva a 40 m (ARCHITETTURA §7.6); la camera sta 2,8 m dietro e 0,55 m di lato al personaggio.</summary>
    private const double AimRange = 40;
    private const double CameraBehind = 3;

    private static DirectoryContentSource RealData { get; } = new(RepositoryPaths.GameData);

    [Theory]
    [InlineData(VideoCard.Integrated, GraphicsLevel.Low)]
    [InlineData(VideoCard.Unknown, GraphicsLevel.Low)]
    [InlineData(VideoCard.Dedicated, GraphicsLevel.Medium)]
    public void TheStartLevel_ComesFromTheVideoCard(VideoCard card, GraphicsLevel expected) =>
        Assert.Equal(expected, GraphicsData.StartLevel(card));

    [Fact]
    public void TheRealFile_HasTheThreeLevels_FromTheLightestToTheHeaviest()
    {
        var data = Load(RealData);
        var (low, medium, high) = (data.ValuesOf(GraphicsLevel.Low), data.ValuesOf(GraphicsLevel.Medium), data.ValuesOf(GraphicsLevel.High));

        Assert.True(low.Shadows < medium.Shadows && medium.Shadows < high.Shadows);
        Assert.True(low.Antialiasing <= medium.Antialiasing && medium.Antialiasing < high.Antialiasing);
        Assert.True(low.ViewDistance < medium.ViewDistance && medium.ViewDistance < high.ViewDistance);
        Assert.True(low.RenderScale < medium.RenderScale && medium.RenderScale <= high.RenderScale);

        // Bassa non è sgranata: scelta della persona, SNZ-102.
        Assert.Equal((85, Antialiasing.X2), (low.RenderScale, low.Antialiasing));

        // Alta è la grafica di ARCHITETTURA §7.6.
        Assert.Equal((ShadowQuality.High, Antialiasing.X4, 100), (high.Shadows, high.Antialiasing, high.RenderScale));
        Assert.Equal(new ViewRange(50, 90, 100), data.RangeOf(high.ViewDistance));
        Assert.Equal(60, data.DetailOf(high.Shadows)!.SunDistance);
        Assert.Null(data.DetailOf(ShadowQuality.Off));
        Assert.True(data.DetailOf(ShadowQuality.Low)!.AtlasSize < data.DetailOf(ShadowQuality.High)!.AtlasSize);
    }

    [Fact]
    public void AtTheShortestDistance_AnEnemyInRangeOfTheLongestWeapon_IsBeforeTheFog()
    {
        var data = Load(RealData);
        var longest = ContentLoader.Load(RealData).Value.Abilities.All.Max(ability => ability.Targeting.Range);

        var clear = Enum.GetValues<ViewDistance>().Min(distance => Math.Min(data.RangeOf(distance).FogBegin, data.RangeOf(distance, dungeon: true).FogBegin));

        Assert.True(longest > 0);
        Assert.True(clear >= Math.Max(longest, AimRange) + CameraBehind, $"la nebbia comincia a {clear} m, l'arma più lunga arriva a {longest} m e la mira a {AimRange}");
    }

    // SNZ-266: nel dungeon si è fra muri, e da una stanza si vede solo dentro quelle vicine: la vista è la più corta fra quella scelta e quella
    // del dungeon, e oltre la zona in cui si è si disegnano le zone a non più di linksSeen collegamenti.
    [Fact]
    public void InTheDungeon_TheViewIsTheShorterOfTheChosenOneAndTheDungeons()
    {
        var data = Load(RealData);
        var dungeon = data.Dungeon.View;

        Assert.True(dungeon.CameraFar <= data.RangeOf(ViewDistance.Long).CameraFar);
        Assert.True(data.Dungeon.LinksSeen >= 1);
        foreach (var distance in Enum.GetValues<ViewDistance>())
        {
            var (chosen, inside) = (data.RangeOf(distance), data.RangeOf(distance, dungeon: true));
            Assert.Equal(chosen, data.RangeOf(distance, dungeon: false));
            Assert.Equal(new ViewRange(Math.Min(chosen.FogBegin, dungeon.FogBegin), Math.Min(chosen.FogEnd, dungeon.FogEnd), Math.Min(chosen.CameraFar, dungeon.CameraFar)), inside);
            Assert.True(inside.FogBegin < inside.FogEnd && inside.FogEnd <= inside.CameraFar);
        }
    }

    [Fact]
    public void ChangingTheGraphics_DoesNotChangeTheContentHash()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard).Write("parametri.json", TestParameters.Valid);
        var before = ContentLoader.Load(data.Source).Value.ContentHash;

        data.Write(GraphicsReader.FileName, "{}");

        Assert.Equal(before, ContentLoader.Load(data.Source).Value.ContentHash);
    }

    [Theory]
    [InlineData("levels.low.maxFps", "45")]
    [InlineData("levels.medium.renderScale", "49")]
    [InlineData("levels.medium.renderScale", "101")]
    [InlineData("shadows.low.atlasSize", "0")]
    [InlineData("shadows.high.sunDistance", "0")]
    [InlineData("viewDistances.short.fogBegin", "0")]
    [InlineData("viewDistances.short.fogEnd", "20")]
    [InlineData("viewDistances.long.cameraFar", "89")]
    [InlineData("dungeon.view.cameraFar", "1")]
    [InlineData("dungeon.linksSeen", "-1")]
    public void AValueOutOfRange_IsAnErrorNamingItsPath(string path, string value)
    {
        var error = Assert.Single(Errors(path, value));

        Assert.Equal((GraphicsReader.FileName, path, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    [Theory]
    [InlineData("levels.high", null, "levels.high", ContentErrorCodes.MissingField)]
    [InlineData("levels.high.shadows", "\"ultra\"", "levels.high.shadows", ContentErrorCodes.InvalidValue)]
    [InlineData("levels.high.glow", "true", "levels.high.glow", ContentErrorCodes.UnknownField)]
    public void AWrongShape_IsAnErrorNamingItsPath(string path, string? value, string field, string code)
    {
        var error = Assert.Single(Errors(path, value));

        Assert.Equal((field, code), (error.Field, error.Code));
    }

    [Fact]
    public void AMissingFile_IsAnError()
    {
        using var data = new TestDataDirectory();

        var error = Assert.IsType<ContentError>(Assert.Single(GraphicsReader.Load(data.Source).Errors));

        Assert.Equal((GraphicsReader.FileName, ContentErrorCodes.MissingFile), (error.File, error.Code));
    }

    private static GraphicsData Load(IContentSource source)
    {
        var read = GraphicsReader.Load(source);
        Assert.True(read.IsSuccess, string.Join("\n", read.Errors));
        return read.Value;
    }

    private static List<ContentError> Errors(string path, string? value)
    {
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.GameData, GraphicsReader.FileName)))!.AsObject();
        var names = path.Split('.');
        var parent = names[..^1].Aggregate(root, (node, name) => node[name]!.AsObject());
        if (value is null)
        {
            parent.Remove(names[^1]);
        }
        else
        {
            parent[names[^1]] = JsonNode.Parse(value);
        }

        using var data = new TestDataDirectory().Write(GraphicsReader.FileName, root.ToJsonString());
        return [.. GraphicsReader.Load(data.Source).Errors.Cast<ContentError>()];
    }
}
