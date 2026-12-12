using Sanzen.Core.Common;
using Sanzen.Core.Save.Migrations;

namespace Sanzen.Core.Save;

/// <summary>
/// Le impostazioni locali, <c>settings.json</c> nella radice dei salvataggi, con la stessa scrittura
/// atomica e le stesse regole di versione del salvataggio della partita (ARCHITETTURA §11.5).
/// </summary>
public sealed class SettingsStore(ISaveStorage storage)
{
    public const string SettingsFile = "settings.json";

    private readonly ISaveStorage _storage = storage;

    /// <summary>
    /// Le impostazioni di questo PC; al primo avvio le crea, con un <c>memberId</c> nuovo, e le scrive.
    /// Un file non leggibile o più recente non si sovrascrive.
    /// </summary>
    public Result<LocalSettings> LoadOrCreate(Func<Guid> newMemberId)
    {
        ArgumentNullException.ThrowIfNull(newMemberId);
        if (!_storage.FileExists(SettingsFile))
        {
            return Save(new LocalSettings(SettingsSchema.CurrentVersion, newMemberId(), null, null, null, CameraSettings.Default, GraphicsSettings.Default));
        }

        string text;
        try
        {
            text = _storage.ReadAllText(SettingsFile);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result<LocalSettings>.Failure([new Error(SaveErrorCodes.SettingsUnreadable, $"{SettingsFile}: {exception.Message}")]);
        }

        var read = Read(text);
        return read.IsSuccess
            ? read
            : Result<LocalSettings>.Failure(read.Errors.Select(error => error with { Detail = $"{SettingsFile}: {error.Detail}" }));
    }

    /// <summary>Il testo delle impostazioni, con versioni e migrazioni.</summary>
    public static Result<LocalSettings> Read(string text) =>
        VersionedJson.Read<LocalSettings>(text, SettingsMigrations.Chain, SaveErrorCodes.SettingsUnreadable, SaveErrorCodes.SettingsNewerVersion);

    public Result<LocalSettings> Save(LocalSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var saved = settings with { SchemaVersion = SettingsSchema.CurrentVersion };
        try
        {
            AtomicFile.Write(_storage, SettingsFile, VersionedJson.Write(saved));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result<LocalSettings>.Failure([new Error(SaveErrorCodes.SettingsWriteFailed, $"{SettingsFile}: {exception.Message}")]);
        }

        return Result<LocalSettings>.Success(saved);
    }
}
