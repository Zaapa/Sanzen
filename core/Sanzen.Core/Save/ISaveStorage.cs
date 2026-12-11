namespace Sanzen.Core.Save;

/// <summary>
/// I file dei salvataggi sotto una cartella radice (in gioco <c>user://</c>, nelle prove una cartella di
/// prova). I percorsi sono relativi alla radice, con <c>/</c>.
/// </summary>
public interface ISaveStorage
{
    bool FileExists(string path);

    string ReadAllText(string path);

    /// <summary>Scrive il file intero, creando le cartelle che mancano, e lo porta sul disco.</summary>
    void WriteAllText(string path, string text);

    /// <summary>Mette <paramref name="source"/> al posto di <paramref name="destination"/> in un solo passo.</summary>
    void Replace(string source, string destination);

    /// <summary>I nomi delle cartelle dentro <paramref name="path"/>; nessuno se la cartella non c'è.</summary>
    IReadOnlyList<string> ListDirectories(string path);
}
