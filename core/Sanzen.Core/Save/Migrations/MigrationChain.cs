using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Le migrazioni di un tipo di documento, una per passo da 1 a <see cref="CurrentVersion"/> − 1, senza
/// buchi né doppioni (una catena incompleta è un difetto e non si costruisce).
/// </summary>
public sealed class MigrationChain
{
    private readonly Dictionary<int, IMigration> _byFrom;

    public MigrationChain(int currentVersion, IEnumerable<IMigration> migrations)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(currentVersion, 1);
        ArgumentNullException.ThrowIfNull(migrations);

        _byFrom = [];
        foreach (var migration in migrations)
        {
            if (migration.From < 1 || migration.From >= currentVersion)
            {
                throw new ArgumentException($"La migrazione {migration.GetType().Name} parte dalla versione {migration.From}, fuori da 1…{currentVersion - 1}.", nameof(migrations));
            }

            if (!_byFrom.TryAdd(migration.From, migration))
            {
                throw new ArgumentException($"Due migrazioni partono dalla versione {migration.From}.", nameof(migrations));
            }
        }

        for (var version = 1; version < currentVersion; version++)
        {
            if (!_byFrom.ContainsKey(version))
            {
                throw new ArgumentException($"Manca la migrazione dalla versione {version} alla {version + 1}.", nameof(migrations));
            }
        }

        CurrentVersion = currentVersion;
    }

    public int CurrentVersion { get; }

    /// <summary>Applica in ordine i passi da <paramref name="fromVersion"/> alla versione corrente, aggiornando <c>schemaVersion</c>.</summary>
    public void Apply(JsonObject root, int fromVersion)
    {
        ArgumentNullException.ThrowIfNull(root);
        for (var version = fromVersion; version < CurrentVersion; version++)
        {
            _byFrom[version].Apply(root);
            root[VersionedJson.SchemaVersionField] = version + 1;
        }
    }
}
