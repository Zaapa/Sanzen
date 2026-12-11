namespace Sanzen.Core.Save;

/// <summary>
/// La scrittura atomica dei salvataggi (T-008): il testo va prima in un file temporaneo accanto a
/// quello vero, poi lo sostituisce in un solo passo. Una chiusura improvvisa lascia al più un
/// temporaneo a metà, che il salvataggio seguente riscrive; il file vero resta quello di prima.
/// </summary>
public static class AtomicFile
{
    public const string TemporarySuffix = ".tmp";

    public static void Write(ISaveStorage storage, string path, string text)
    {
        ArgumentNullException.ThrowIfNull(storage);
        var temporary = path + TemporarySuffix;
        storage.WriteAllText(temporary, text);
        storage.Replace(temporary, path);
    }
}
