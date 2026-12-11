using System.Text.Json.Nodes;

namespace Sanzen.Core.Save.Migrations;

/// <summary>
/// Un passo di migrazione (ARCHITETTURA §11.5): porta il documento dalla versione <see cref="From"/>
/// alla seguente, lavorando sul JSON grezzo. Il numero di versione lo aggiorna chi la applica.
/// Le migrazioni non si cancellano.
/// </summary>
public interface IMigration
{
    int From { get; }

    void Apply(JsonObject root);
}
