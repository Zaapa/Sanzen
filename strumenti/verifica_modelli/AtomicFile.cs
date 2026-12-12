namespace Sanzen.VerificaModelli;

/// <summary>La sostituzione di un file che non può lasciarlo a metà: il modello della persona non si perde.</summary>
public static class AtomicFile
{
    /// <summary>
    /// Scrive un file temporaneo accanto e poi lo mette al posto di <paramref name="path"/>. Se qualcosa fallisce
    /// l'originale resta com'era, il temporaneo si toglie e l'errore arriva a chi chiama.
    /// </summary>
    /// <param name="path">Il file da sostituire.</param>
    /// <param name="content">Il contenuto nuovo.</param>
    /// <param name="write">Come si scrive il temporaneo; le prove ne danno uno che si ferma a metà.</param>
    public static void Replace(string path, byte[] content, Action<string, byte[]>? write = null)
    {
        var temporary = $"{path}.{Path.GetRandomFileName()}.tmp";
        try
        {
            (write ?? WriteToDisk)(temporary, content);
            File.Move(temporary, path, overwrite: true);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }

    private static void WriteToDisk(string path, byte[] content)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(content);
        stream.Flush(flushToDisk: true);
    }
}
