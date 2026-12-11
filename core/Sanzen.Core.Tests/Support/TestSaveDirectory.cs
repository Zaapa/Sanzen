using Sanzen.Core.Save;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Una cartella dei salvataggi di prova, sotto la cartella di uscita dei test (mai nella cartella
/// utente di Godot), cancellata alla fine del test.
/// </summary>
public sealed class TestSaveDirectory : IDisposable
{
    public TestSaveDirectory()
    {
        Path = System.IO.Path.Combine(AppContext.BaseDirectory, "prove-salvataggi", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public DiskSaveStorage Storage => new(Path);

    public string FullPath(string relativePath) => System.IO.Path.Combine(Path, relativePath);

    public void Write(string relativePath, string text)
    {
        var full = FullPath(relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    public string Read(string relativePath) => File.ReadAllText(FullPath(relativePath));

    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
