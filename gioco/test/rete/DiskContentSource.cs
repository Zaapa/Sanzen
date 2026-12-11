using System.Diagnostics.CodeAnalysis;
using System.IO;
using Sanzen.Core.Data.Loading;

namespace Sanzen.Tests.Net;

/// <summary>
/// I dati di gioco letti da una cartella su disco: è la «copia del gioco» con i suoi dati che la prova
/// a più processi (strumenti/test-sessione) prepara per ogni processo, uguale o con un valore cambiato.
/// Solo nelle prove: il gioco legge i suoi dati da <c>res://dati</c> (D-52).
/// </summary>
public sealed class DiskContentSource(string directory) : IContentSource
{
    public bool TryReadText(string fileName, [NotNullWhen(true)] out string? text)
    {
        var path = Path.Combine(directory, fileName);
        text = File.Exists(path) ? File.ReadAllText(path) : null;
        return text is not null;
    }
}
