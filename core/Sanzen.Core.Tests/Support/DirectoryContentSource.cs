using System.Diagnostics.CodeAnalysis;
using Sanzen.Core.Data.Loading;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Sorgente dei dati su disco, per i test: Core non legge file (ARCHITETTURA §11.2), il gioco usa
/// la sorgente di Godot in <c>Boot/</c>.
/// </summary>
public sealed class DirectoryContentSource(string directory) : IContentSource
{
    public bool TryReadText(string fileName, [NotNullWhen(true)] out string? text)
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            text = null;
            return false;
        }

        text = File.ReadAllText(path);
        return true;
    }
}
