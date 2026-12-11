using Sanzen.Core.Data.Loading;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Una cartella di dati di prova, sotto la cartella di uscita dei test (mai nella cartella utente),
/// cancellata alla fine del test. Nasce con un <c>parametri.json</c> valido (<see cref="TestParameters"/>).
/// </summary>
public sealed class TestDataDirectory : IDisposable
{
    public TestDataDirectory()
    {
        Path = System.IO.Path.Combine(AppContext.BaseDirectory, "prove-dati", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
        Write(TestParameters.FileName, TestParameters.Valid);
    }

    public string Path { get; }

    public IContentSource Source => new DirectoryContentSource(Path);

    /// <summary>Scrive un file così com'è, senza toccare gli a capo.</summary>
    public TestDataDirectory Write(string fileName, string text)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, fileName), text);
        return this;
    }

    /// <summary>Toglie un file, se c'è.</summary>
    public TestDataDirectory Delete(string fileName)
    {
        File.Delete(System.IO.Path.Combine(Path, fileName));
        return this;
    }

    /// <summary>Scrive ogni file di definizioni del catalogo con <c>{ "entries": [] }</c>.</summary>
    public TestDataDirectory WriteEmptyFiles(ContentCatalog catalog)
    {
        foreach (var file in catalog.Files)
        {
            Write(file.FileName, "{ \"entries\": [] }\n");
        }

        return this;
    }

    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
