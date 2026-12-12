namespace Sanzen.Relay.Tests.Support;

/// <summary>I file temporanei delle prove: sotto la cartella d'uscita delle prove (bin/), mai nella cartella temporanea del sistema.</summary>
internal static class TestFiles
{
    public static string NewPath(string name)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "prove-tmp");
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, $"{Guid.NewGuid():N}-{name}");
    }
}
