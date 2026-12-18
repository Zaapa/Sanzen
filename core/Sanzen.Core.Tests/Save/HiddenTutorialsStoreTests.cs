using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

// SNZ-377: le spiegazioni dei minigiochi nascoste stanno in tutorials.json, fuori dalle impostazioni, che restano alla loro versione.
public sealed class HiddenTutorialsStoreTests
{
    [Fact]
    public void WithoutTheFile_EveryTutorialIsShown_AndNothingIsWritten()
    {
        using var saves = new TestSaveDirectory();
        var loaded = new HiddenTutorialsStore(saves.Storage).Load();
        Assert.True(loaded.IsSuccess);
        Assert.False(loaded.Value.Hides("forge"));
        Assert.False(saves.Storage.FileExists(HiddenTutorialsStore.TutorialsFile));
    }

    [Fact]
    public void AHiddenTutorial_IsSavedAndReloaded_AndCanBeShownAgain_WithoutTouchingTheSettings()
    {
        using var saves = new TestSaveDirectory();
        var settings = new SettingsStore(saves.Storage).LoadOrCreate(Guid.NewGuid);
        var before = saves.Storage.ReadAllText(SettingsStore.SettingsFile);

        Assert.True(new HiddenTutorialsStore(saves.Storage).Set("laboratory", true).IsSuccess);
        Assert.True(new HiddenTutorialsStore(saves.Storage).Set("forge", true).IsSuccess);
        var reloaded = new HiddenTutorialsStore(saves.Storage).Load().Value;
        Assert.Equal(["forge", "laboratory"], reloaded.Hidden);
        Assert.Equal(HiddenTutorials.CurrentVersion, reloaded.SchemaVersion);

        new HiddenTutorialsStore(saves.Storage).Set("forge", false);
        Assert.Equal(["laboratory"], new HiddenTutorialsStore(saves.Storage).Load().Value.Hidden);
        Assert.Equal(before, saves.Storage.ReadAllText(SettingsStore.SettingsFile));
        Assert.Equal(SettingsSchema.CurrentVersion, settings.Value.SchemaVersion);
    }

    [Fact]
    public void ANewerOrBrokenFile_IsNotOverwritten_AndTheTutorialsAreShown()
    {
        using var saves = new TestSaveDirectory();
        foreach (var text in new[] { "{\"schemaVersion\": 2, \"hidden\": [\"forge\"]}\n", "non è json" })
        {
            saves.Storage.WriteAllText(HiddenTutorialsStore.TutorialsFile, text);
            var store = new HiddenTutorialsStore(saves.Storage);
            Assert.False(store.Load().IsSuccess);
            Assert.False(store.Set("forge", true).IsSuccess);
            Assert.Equal(text, saves.Storage.ReadAllText(HiddenTutorialsStore.TutorialsFile));
        }
    }
}
