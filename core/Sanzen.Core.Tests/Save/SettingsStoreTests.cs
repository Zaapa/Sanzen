using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>T-008: le impostazioni locali, con la loro versione e la scrittura atomica.</summary>
public sealed class SettingsStoreTests
{
    private static readonly Guid Member = Guid.Parse("6f1c2a4e-0b8d-4c3e-9a51-2d7e8f90ab12");

    [Fact]
    public void TheFirstLaunchCreatesTheMemberIdAndKeepsIt()
    {
        using var saves = new TestSaveDirectory();

        var first = new SettingsStore(saves.Storage).LoadOrCreate(() => Member);
        var second = new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid());

        Assert.Equal(new LocalSettings(SettingsSchema.CurrentVersion, Member, null, null, null), first.Value);
        Assert.Equal(first.Value, second.Value);
    }

    [Fact]
    public void ChangesAreSavedAndReloaded()
    {
        using var saves = new TestSaveDirectory();
        var store = new SettingsStore(saves.Storage);
        var settings = store.LoadOrCreate(() => Member).Value with { DisplayName = "Aiko", Language = "it" };

        Assert.True(store.Save(settings).IsSuccess);

        Assert.Equal(settings, new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid()).Value);
    }

    [Fact]
    public void NewerSettingsAreRefusedAndNotOverwritten()
    {
        using var saves = new TestSaveDirectory();
        var text = $$"""{ "schemaVersion": {{SettingsSchema.CurrentVersion + 1}}, "memberId": "{{Member}}", "displayName": null, "language": null, "theme": "dark" }""";
        saves.Write(SettingsStore.SettingsFile, text);

        var read = new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid());

        Assert.Equal(SaveErrorCodes.SettingsNewerVersion, Assert.Single(read.Errors).Code);
        Assert.Equal(text, saves.Read(SettingsStore.SettingsFile));
    }

    [Fact]
    public void DamagedSettingsAreUnreadableAndNotOverwritten()
    {
        using var saves = new TestSaveDirectory();
        saves.Write(SettingsStore.SettingsFile, "{ \"schemaVersion\": 1, ");

        var read = new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid());

        Assert.Equal(SaveErrorCodes.SettingsUnreadable, Assert.Single(read.Errors).Code);
        Assert.Equal("{ \"schemaVersion\": 1, ", saves.Read(SettingsStore.SettingsFile));
    }

    [Fact]
    public void ACrashWhileSavingLeavesThePreviousSettingsIntact()
    {
        using var saves = new TestSaveDirectory();
        var settings = new SettingsStore(saves.Storage).LoadOrCreate(() => Member).Value;
        var previous = saves.Read(SettingsStore.SettingsFile);

        var failed = new SettingsStore(new CrashingStorage(saves.Storage, CrashingStorage.CrashPoint.DuringWrite))
            .Save(settings with { Language = "en" });

        Assert.Equal(SaveErrorCodes.SettingsWriteFailed, Assert.Single(failed.Errors).Code);
        Assert.Equal(previous, saves.Read(SettingsStore.SettingsFile));
    }

    [Fact]
    public void Version1Settings_AreMigratedWithoutAGroupKey_AndKeepTheirValues()
    {
        // R-3: la chiave del gruppo è un campo nuovo, quindi schemaVersion 2 con la sua migrazione.
        var text = $$"""{ "schemaVersion": 1, "memberId": "{{Member}}", "displayName": "Aiko", "language": "it" }""";

        var read = SettingsStore.Read(text);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(new LocalSettings(2, Member, "Aiko", "it", null), read.Value);
    }

    [Fact]
    public void TheGroupKey_IsSavedAndReloaded_ButNeverWrittenInTheTextOfTheSettings()
    {
        using var saves = new TestSaveDirectory();
        var store = new SettingsStore(saves.Storage);
        var settings = store.LoadOrCreate(() => Member).Value with { GroupKey = "00112233445566778899aabbccddeeff" };

        Assert.True(store.Save(settings).IsSuccess);

        var reloaded = new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid()).Value;
        Assert.Equal("00112233445566778899aabbccddeeff", reloaded.GroupKey);
        Assert.DoesNotContain("00112233", reloaded.ToString(), StringComparison.Ordinal);
        Assert.Contains("GroupKey = (impostata)", reloaded.ToString(), StringComparison.Ordinal);
    }
}
