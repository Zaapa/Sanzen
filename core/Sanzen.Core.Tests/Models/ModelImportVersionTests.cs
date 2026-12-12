using System.Text.RegularExpressions;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

/// <summary>
/// I <c>.import</c> dei modelli consegnati hanno la versione dell'importatore (T-062): uno rimasto indietro
/// lascia la scena vecchia, senza errori, nelle cartelle che avevano già importato.
/// </summary>
public sealed class ModelImportVersionTests
{
    [Fact]
    public void EveryModelImport_HasTheVersionOfTheImporter()
    {
        var importer = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "addons", "sanzen_modelli", "BbmodelImporter.cs"));
        var version = Number(importer, @"_GetFormatVersion\(\)\s*=>\s*(\d+);");
        var models = new[] { RepositoryPaths.Models, RepositoryPaths.ModelSamples }
            .SelectMany(folder => Directory.GetFiles(folder, "*.bbmodel")).ToList();

        Assert.True(models.Count > 1, "mancano i modelli del gioco o i campioni delle prove");
        Assert.All(models, model =>
        {
            var import = model + ".import";
            Assert.True(File.Exists(import), $"{Path.GetFileName(import)} non c'è: lancia strumenti/import e consegnalo");
            var found = Number(File.ReadAllText(import), @"(?m)^importer_version=(\d+)\r?$");
            Assert.True(version == found, $"{Path.GetFileName(import)} ha importer_version={found}, l'importatore è alla {version}: lancia strumenti/import e consegnalo");
        });
    }

    private static int Number(string text, string pattern)
    {
        var match = Regex.Match(text, pattern);
        Assert.True(match.Success, $"non trovo {pattern}");
        return int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
