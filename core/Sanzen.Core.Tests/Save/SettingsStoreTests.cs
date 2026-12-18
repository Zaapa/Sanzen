using Sanzen.Core.Data.Ids;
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

        Assert.Equal(new LocalSettings(SettingsSchema.CurrentVersion, Member, null, null, null, CameraSettings.Default, GraphicsSettings.Default), first.Value);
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
        Assert.Equal(new LocalSettings(SettingsSchema.CurrentVersion, Member, "Aiko", "it", null, CameraSettings.Default, GraphicsSettings.Default), read.Value);
    }

    [Fact]
    public void Version2Settings_AreMigratedWithTheDefaultCamera_AndKeepTheirValues()
    {
        // T-067: le scelte della camera sono un campo nuovo, quindi schemaVersion 3 con la sua migrazione.
        var text = $$"""{ "schemaVersion": 2, "memberId": "{{Member}}", "displayName": "Aiko", "language": "it", "groupKey": "00112233445566778899aabbccddeeff" }""";

        var read = SettingsStore.Read(text);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(new LocalSettings(SettingsSchema.CurrentVersion, Member, "Aiko", "it", "00112233445566778899aabbccddeeff", new CameraSettings(1, 1, false, CameraShoulder.Right), GraphicsSettings.Default), read.Value);
    }

    [Fact]
    public void TheCameraChoices_AreSavedAndReloaded_WithTheNamesOfTheDocument()
    {
        using var saves = new TestSaveDirectory();
        var store = new SettingsStore(saves.Storage);
        var camera = new CameraSettings(0.25, 3, true, CameraShoulder.Left);

        Assert.True(store.Save(store.LoadOrCreate(() => Member).Value with { Camera = camera }).IsSuccess);

        Assert.Equal(camera, new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid()).Value.Camera);
        var written = saves.Read(SettingsStore.SettingsFile);
        foreach (var field in new[] { "\"mouseSensitivity\": 0.25", "\"stickSensitivity\": 3", "\"invertY\": true", "\"shoulder\": \"left\"" })
        {
            Assert.Contains(field, written, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(1.5, 1.5)]
    [InlineData(0, 0.25)]
    [InlineData(-2, 0.25)]
    [InlineData(40, 3)]
    public void ASensitivityWrittenByHandOutsideTheLimits_IsBroughtBackInside(double written, double used)
    {
        var camera = (CameraSettings.Default with { MouseSensitivity = written, StickSensitivity = written, InvertY = true }).WithinLimits();

        Assert.Equal(new CameraSettings(used, used, true, CameraShoulder.Right), camera);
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

    // SNZ-220: il rombo delle scorciatoie sistemato da ogni personaggio di questo PC sta nelle impostazioni locali (versione 5):
    // è di chi gioca qui, e non passa per la rete né per il salvataggio della partita.
    [Fact]
    public void TheQuickBarsOfEachCharacter_AreSavedAndReloaded()
    {
        using var saves = new TestSaveDirectory();
        var store = new SettingsStore(saves.Storage);
        var aiko = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var bars = new[] { new SavedQuickBar(aiko, [new ItemId("healing_potion"), null, null, new ItemId("bomb")]) };

        Assert.True(store.Save(store.LoadOrCreate(() => Member).Value with { QuickBars = bars }).IsSuccess);

        var reloaded = new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid()).Value;
        var bar = Assert.Single(reloaded.QuickBars!);
        Assert.Equal(aiko, bar.CharacterId);
        Assert.Equal([new ItemId("healing_potion"), null, null, new ItemId("bomb")], bar.Items);
        Assert.Contains("\"quickBars\"", saves.Read(SettingsStore.SettingsFile), StringComparison.Ordinal);
    }

    [Fact]
    public void Version4Settings_AreMigratedWithoutQuickBars()
    {
        var text = $$"""
            { "schemaVersion": 4, "memberId": "{{Member}}", "displayName": "Aiko", "language": "it", "groupKey": null,
              "camera": { "mouseSensitivity": 1, "stickSensitivity": 1, "invertY": false, "shoulder": "right" },
              "graphics": { "level": null, "custom": false, "screenMode": "windowed", "vSync": null, "maxFps": null, "renderScale": null,
                "shadows": null, "antialiasing": null, "viewDistance": null, "showPerformance": false } }
            """;

        var read = SettingsStore.Read(text);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Null(read.Value.QuickBars);
    }

    // SNZ-225: i numeri del danno si possono spegnere nelle Opzioni (versione 6); chi viene dalla 5 li ha accesi, come chi gioca la prima volta.
    [Fact]
    public void Version5Settings_AreMigratedWithTheDamageNumbersOn()
    {
        var text = $$"""
            { "schemaVersion": 5, "memberId": "{{Member}}", "displayName": "Aiko", "language": "it", "groupKey": null,
              "camera": { "mouseSensitivity": 1, "stickSensitivity": 1, "invertY": false, "shoulder": "right" },
              "graphics": { "level": null, "custom": false, "screenMode": "windowed", "vSync": null, "maxFps": null, "renderScale": null,
                "shadows": null, "antialiasing": null, "viewDistance": null, "showPerformance": false } }
            """;

        var read = SettingsStore.Read(text);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.True(SettingsSchema.CurrentVersion >= 6);
        Assert.True(read.Value.DamageNumbers);
    }

    [Fact]
    public void TheDamageNumbersTurnedOff_AreSavedAndReloaded()
    {
        using var saves = new TestSaveDirectory();
        var store = new SettingsStore(saves.Storage);
        Assert.True(store.LoadOrCreate(() => Member).Value.DamageNumbers);

        Assert.True(store.Save(store.LoadOrCreate(() => Member).Value with { DamageNumbers = false }).IsSuccess);

        Assert.False(new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid()).Value.DamageNumbers);
        Assert.Contains("\"damageNumbers\": false", saves.Read(SettingsStore.SettingsFile), StringComparison.Ordinal);
    }

    // SNZ-377: i minigiochi di cui non si mostra più la spiegazione (versione 7, facoltativo); chi viene dalla 6 le vede tutte.
    [Fact]
    public void Version6Settings_AreMigratedWithEveryTutorialShown()
    {
        var text = $$"""
            { "schemaVersion": 6, "memberId": "{{Member}}", "displayName": "Aiko", "language": "it", "groupKey": null,
              "camera": { "mouseSensitivity": 1, "stickSensitivity": 1, "invertY": false, "shoulder": "right" },
              "graphics": { "level": null, "custom": false, "screenMode": "windowed", "vSync": null, "maxFps": null, "renderScale": null,
                "shadows": null, "antialiasing": null, "viewDistance": null, "showPerformance": false }, "damageNumbers": true }
            """;

        var read = SettingsStore.Read(text);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(7, read.Value.SchemaVersion);
        Assert.Null(read.Value.HiddenTutorials);
        Assert.False(read.Value.HidesTutorial("forge"));
    }

    [Fact]
    public void AHiddenTutorial_IsSavedAndReloaded_AndCanBeShownAgain()
    {
        using var saves = new TestSaveDirectory();
        var store = new SettingsStore(saves.Storage);
        var settings = store.LoadOrCreate(() => Member).Value;
        Assert.False(settings.HidesTutorial("forge"));

        Assert.True(store.Save(settings.WithTutorialHidden("laboratory", true).WithTutorialHidden("forge", true).WithTutorialHidden("forge", true)).IsSuccess);

        var again = new SettingsStore(saves.Storage).LoadOrCreate(() => Guid.NewGuid()).Value;
        Assert.Equal(["forge", "laboratory"], again.HiddenTutorials);
        Assert.True(again.HidesTutorial("forge"));
        Assert.Equal(["laboratory"], again.WithTutorialHidden("forge", false).HiddenTutorials);
        Assert.Null(again.WithTutorialHidden("forge", false).WithTutorialHidden("laboratory", false).HiddenTutorials);
    }
}
