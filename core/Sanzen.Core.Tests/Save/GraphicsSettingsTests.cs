using System.Text.Json.Nodes;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>SNZ-96, RF-105: il livello, le voci cambiate a mano e ciò che resta in <c>settings.json</c>.</summary>
public sealed class GraphicsSettingsTests
{
    private static readonly GraphicsData Data = GraphicsReader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;

    private static readonly GraphicsSettings Everything = new(
        GraphicsLevel.Medium, true, ScreenMode.Fullscreen, false, 120, 75, ShadowQuality.High, Antialiasing.X4, ViewDistance.Short, true);

    [Fact]
    public void WithoutALevel_ItStartsFromTheVideoCard_AndAChosenLevelStays()
    {
        Assert.Equal(GraphicsLevel.Medium, GraphicsSettings.Default.StartingFrom(VideoCard.Dedicated).Level);
        Assert.Equal(GraphicsLevel.High, new GraphicsSettings(GraphicsLevel.High).StartingFrom(VideoCard.Unknown).Level);
    }

    [Fact]
    public void AVoiceChangedByHand_WinsOverItsLevel_AndTheOthersFollowIt()
    {
        var settings = new GraphicsSettings(GraphicsLevel.High) with { MaxFps = 30, Custom = true };

        Assert.Equal(Data.Levels.High with { MaxFps = 30 }, settings.ValuesIn(Data));
    }

    [Fact]
    public void ChoosingALevel_ForgetsTheVoices_ButNotTheScreenNorTheCounter()
    {
        var chosen = Everything.Choose(GraphicsLevel.Low);

        Assert.Equal(new GraphicsSettings(GraphicsLevel.Low, ScreenMode: ScreenMode.Fullscreen, ShowPerformance: true), chosen);
        Assert.Equal(Data.Levels.Low, chosen.ValuesIn(Data));
    }

    [Fact]
    public void EveryChoice_IsSavedAndReloaded()
    {
        using var saves = new TestSaveDirectory();
        var store = new SettingsStore(saves.Storage);

        Assert.True(store.Save(store.LoadOrCreate(Guid.NewGuid).Value with { Graphics = Everything }).IsSuccess);

        Assert.Equal(Everything, store.LoadOrCreate(Guid.NewGuid).Value.Graphics);
        Assert.Equal(Everything, SettingsStore.Read(Sample(4)).Value.Graphics);
    }

    [Fact]
    public void Version3Settings_HaveNoLevelYet_AndKeepTheirValues()
    {
        var read = SettingsStore.Read(Sample(3)).Value;

        Assert.Equal(GraphicsSettings.Default, read.Graphics);
        Assert.Equal((SettingsSchema.CurrentVersion, new CameraSettings(1.5, 0.75, true, CameraShoulder.Left)), (read.SchemaVersion, read.Camera));
    }

    [Theory]
    [InlineData("vSync", "\"yes\"")]
    [InlineData("maxFps", "45")]
    [InlineData("maxFps", "-1")]
    [InlineData("maxFps", "60.5")]
    [InlineData("renderScale", "49")]
    [InlineData("renderScale", "101")]
    [InlineData("renderScale", "1e99")]
    [InlineData("renderScale", "[75]")]
    [InlineData("shadows", "\"ultra\"")]
    [InlineData("shadows", "1")]
    [InlineData("antialiasing", "\"x8\"")]
    [InlineData("viewDistance", "{}")]
    public void AnUnknownOrOutOfRangeVoice_GoesBackToItsLevel(string voice, string written)
    {
        var read = SettingsStore.Read(With(graphics => graphics[voice] = JsonNode.Parse(written)));

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var (values, level, kept) = (read.Value.Graphics.ValuesIn(Data), Data.Levels.Medium, Everything.ValuesIn(Data));
        Assert.Equal(voice switch
        {
            "vSync" => kept with { VSync = level.VSync },
            "maxFps" => kept with { MaxFps = level.MaxFps },
            "renderScale" => kept with { RenderScale = level.RenderScale },
            "shadows" => kept with { Shadows = level.Shadows },
            "antialiasing" => kept with { Antialiasing = level.Antialiasing },
            _ => kept with { ViewDistance = level.ViewDistance },
        }, values);
    }

    [Fact]
    public void AnUnknownLevel_IsChosenAgain_AndAMissingOrExtraVoiceIsNotAnError()
    {
        var read = SettingsStore.Read(With(graphics =>
        {
            graphics["level"] = "ultra";
            graphics["screenMode"] = "cinema";
            graphics["glow"] = true;
            graphics.Remove("shadows");
        }));

        Assert.Equal(Everything with { Level = null, ScreenMode = ScreenMode.Windowed, Shadows = null }, read.Value.Graphics);
    }

    [Fact]
    public void AVoiceWrittenByHand_IsCustom()
    {
        var read = SettingsStore.Read(With(graphics => graphics["custom"] = false));

        Assert.True(read.Value.Graphics.Custom);
    }

    private static string Sample(int version) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"settings.v{version}.json"));

    private static string With(Action<JsonObject> change)
    {
        var root = JsonNode.Parse(Sample(4))!.AsObject();
        change(root["graphics"]!.AsObject());
        return root.ToJsonString();
    }
}
