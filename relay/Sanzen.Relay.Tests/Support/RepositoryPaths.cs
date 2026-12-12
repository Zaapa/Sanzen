namespace Sanzen.Relay.Tests.Support;

/// <summary>Le cartelle del repository, trovate risalendo da dove girano le prove fino a <c>Sanzen.sln</c>.</summary>
internal static class RepositoryPaths
{
    public static string Root { get; } = FindRoot();

    public static string Relay => Path.Combine(Root, "relay");

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Sanzen.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Sanzen.sln non trovata sopra la cartella delle prove.");
    }
}
