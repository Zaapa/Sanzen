using Sanzen.Core.Save;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// I file su disco, con una chiusura improvvisa simulata: durante la scrittura (scrive metà del testo e
/// si ferma) o subito prima della sostituzione.
/// </summary>
public sealed class CrashingStorage(ISaveStorage inner, CrashingStorage.CrashPoint crashAt) : ISaveStorage
{
    public enum CrashPoint
    {
        DuringWrite,
        BeforeReplace,
    }

    public bool FileExists(string path) => inner.FileExists(path);

    public string ReadAllText(string path) => inner.ReadAllText(path);

    public void WriteAllText(string path, string text)
    {
        if (crashAt == CrashPoint.DuringWrite)
        {
            inner.WriteAllText(path, text[..(text.Length / 2)]);
            throw new IOException("chiusura improvvisa simulata durante la scrittura");
        }

        inner.WriteAllText(path, text);
    }

    public void Replace(string source, string destination)
    {
        if (crashAt == CrashPoint.BeforeReplace)
        {
            throw new IOException("chiusura improvvisa simulata prima della sostituzione");
        }

        inner.Replace(source, destination);
    }

    public IReadOnlyList<string> ListDirectories(string path) => inner.ListDirectories(path);
}
