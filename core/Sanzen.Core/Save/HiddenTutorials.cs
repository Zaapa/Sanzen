using Sanzen.Core.Common;
using Sanzen.Core.Save.Migrations;

namespace Sanzen.Core.Save;

/// <summary>
/// I minigiochi del lavoro a mano di cui non si mostra più la spiegazione (SNZ-377): <c>tutorials.json</c> nella radice dei salvataggi,
/// accanto a <c>settings.json</c> ma fuori da lui, così una build che lo conosce non cambia la versione delle impostazioni che leggono le
/// altre. <paramref name="Hidden"/> sono gli identificatori delle strutture, in ordine.
/// </summary>
public sealed record HiddenTutorials(int SchemaVersion, IReadOnlyList<string> Hidden)
{
    /// <summary>La versione corrente del file.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Nessuna spiegazione nascosta.</summary>
    public static HiddenTutorials None { get; } = new(CurrentVersion, []);

    /// <summary>Vero se la spiegazione della struttura <paramref name="structure"/> non si mostra più.</summary>
    public bool Hides(string structure) => Hidden.Contains(structure, StringComparer.Ordinal);

    /// <summary>Lo stesso elenco con la spiegazione della struttura <paramref name="structure"/> nascosta o di nuovo mostrata.</summary>
    public HiddenTutorials With(string structure, bool hidden)
    {
        ArgumentException.ThrowIfNullOrEmpty(structure);
        var others = Hidden.Where(one => !string.Equals(one, structure, StringComparison.Ordinal));
        return this with { Hidden = [.. (hidden ? others.Append(structure) : others).Order(StringComparer.Ordinal)] };
    }
}

/// <summary>
/// Legge e scrive <see cref="HiddenTutorials"/> (<c>tutorials.json</c>) con la scrittura atomica e le regole di versione delle impostazioni:
/// un file che manca è «nessuna nascosta»; uno che non si legge o è più recente non si sovrascrive, e allora le spiegazioni si vedono.
/// </summary>
public sealed class HiddenTutorialsStore(ISaveStorage storage)
{
    public const string TutorialsFile = "tutorials.json";

    private static readonly MigrationChain Chain = new(HiddenTutorials.CurrentVersion, []);

    /// <summary>Le spiegazioni nascoste su questo PC.</summary>
    public Result<HiddenTutorials> Load()
    {
        if (!storage.FileExists(TutorialsFile))
        {
            return Result<HiddenTutorials>.Success(HiddenTutorials.None);
        }

        try
        {
            var read = VersionedJson.Read<HiddenTutorials>(storage.ReadAllText(TutorialsFile), Chain, SaveErrorCodes.SettingsUnreadable, SaveErrorCodes.SettingsNewerVersion);
            return read.IsSuccess && read.Value.Hidden is null ? Result<HiddenTutorials>.Success(read.Value with { Hidden = [] }) : read;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result<HiddenTutorials>.Failure([new Error(SaveErrorCodes.SettingsUnreadable, $"{TutorialsFile}: {exception.Message}")]);
        }
    }

    /// <summary>Nasconde o mostra di nuovo la spiegazione della struttura <paramref name="structure"/>.</summary>
    public Result<HiddenTutorials> Set(string structure, bool hidden)
    {
        var loaded = Load();
        if (!loaded.IsSuccess)
        {
            return loaded;
        }

        var saved = loaded.Value.With(structure, hidden) with { SchemaVersion = HiddenTutorials.CurrentVersion };
        try
        {
            AtomicFile.Write(storage, TutorialsFile, VersionedJson.Write(saved));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result<HiddenTutorials>.Failure([new Error(SaveErrorCodes.SettingsWriteFailed, $"{TutorialsFile}: {exception.Message}")]);
        }

        return Result<HiddenTutorials>.Success(saved);
    }
}
