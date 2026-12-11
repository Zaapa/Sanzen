using System.Text.RegularExpressions;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// T-008, §11.5: ogni versione dello schema ha il suo file campione in <c>Save/Campioni</c>, e ogni
/// campione arriva alla versione corrente e si legge senza errori.
/// </summary>
public sealed partial class SampleFileTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    public static TheoryData<int> CampaignVersions() => [.. Enumerable.Range(1, CampaignSchema.CurrentVersion)];

    public static TheoryData<int> SettingsVersions() => [.. Enumerable.Range(1, SettingsSchema.CurrentVersion)];

    [Theory]
    [MemberData(nameof(CampaignVersions))]
    public void EveryCampaignSampleReachesTheCurrentVersion(int version)
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, $"campaign.v{version}.json"));
        Assert.Contains($"\"schemaVersion\": {version}", text, StringComparison.Ordinal);

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(CampaignSchema.CurrentVersion, read.Value.SchemaVersion);
        Assert.NotEmpty(read.Value.Characters);
    }

    [Theory]
    [MemberData(nameof(SettingsVersions))]
    public void EverySettingsSampleReachesTheCurrentVersion(int version)
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, $"settings.v{version}.json"));
        Assert.Contains($"\"schemaVersion\": {version}", text, StringComparison.Ordinal);

        var read = SettingsStore.Read(text);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(SettingsSchema.CurrentVersion, read.Value.SchemaVersion);
    }

    [Fact]
    public void NoSampleIsBeyondTheCurrentVersion()
    {
        foreach (var file in Directory.GetFiles(SamplesDirectory, "*.json"))
        {
            var match = SampleName().Match(Path.GetFileName(file));
            Assert.True(match.Success, $"{Path.GetFileName(file)}: il nome non è campaign.v<N>.json né settings.v<N>.json");
            var current = match.Groups["kind"].Value == "campaign" ? CampaignSchema.CurrentVersion : SettingsSchema.CurrentVersion;
            Assert.InRange(int.Parse(match.Groups["version"].Value, System.Globalization.CultureInfo.InvariantCulture), 1, current);
        }
    }

    [GeneratedRegex(@"^(?<kind>campaign|settings)\.v(?<version>[1-9][0-9]*)\.json$")]
    private static partial Regex SampleName();
}
