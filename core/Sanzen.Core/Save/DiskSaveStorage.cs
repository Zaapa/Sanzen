using System.Text;

namespace Sanzen.Core.Save;

/// <summary>
/// I file dei salvataggi su disco, sotto <see cref="Root"/>: in gioco la cartella di <c>user://</c>
/// (che è sempre una cartella vera, a differenza di <c>res://</c>, che in un gioco esportato sta nel
/// pacchetto), nelle prove una cartella di prova. Un percorso che esce dalla radice è un difetto.
/// </summary>
public sealed class DiskSaveStorage(string root) : ISaveStorage
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public string Root { get; } = Path.GetFullPath(root);

    public bool FileExists(string path) => File.Exists(FullPath(path));

    public string ReadAllText(string path) => File.ReadAllText(FullPath(path), Utf8);

    public void WriteAllText(string path, string text)
    {
        var full = FullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var stream = new FileStream(full, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough);
        var bytes = Utf8.GetBytes(text);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    public void Replace(string source, string destination) =>
        File.Move(FullPath(source), FullPath(destination), overwrite: true);

    public IReadOnlyList<string> ListDirectories(string path)
    {
        var full = FullPath(path);
        return Directory.Exists(full)
            ? [.. Directory.GetDirectories(full).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)]
            : [];
    }

    private string FullPath(string path)
    {
        var full = Path.GetFullPath(Path.Combine(Root, path));
        var rootWithSeparator = Path.EndsInDirectorySeparator(Root) ? Root : Root + Path.DirectorySeparatorChar;
        if (!full.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Il percorso {path} esce dalla cartella dei salvataggi.", nameof(path));
        }

        return full;
    }
}
