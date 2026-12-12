namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Percorsi del repository visti dai test: la radice è la cartella che contiene <c>Sanzen.sln</c>,
/// cercata risalendo dalla cartella di uscita dei test.
/// </summary>
public static class RepositoryPaths
{
    public static string Root
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Sanzen.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName
                ?? throw new InvalidOperationException("Radice del repository (Sanzen.sln) non trovata.");
        }
    }

    public static string GameData => Path.Combine(Root, "gioco", "dati");

    public static string Models => Path.Combine(Root, "gioco", "asset", "modelli");

    /// <summary>I modelli campione delle prove di livello 2: non sono asset del gioco, ma seguono le stesse regole.</summary>
    public static string ModelSamples => Path.Combine(Root, "gioco", "test", "modelli");

    public static string CoreSources => Path.Combine(Root, "core", "Sanzen.Core");
}
