using System.Diagnostics.CodeAnalysis;
using Godot;
using Sanzen.Core.Data.Loading;

namespace Sanzen.Boot;

/// <summary>
/// La sorgente dei dati di gioco in Godot (ARCHITETTURA §11.2): legge i file di una cartella di
/// <c>res://</c> con <c>FileAccess</c>, che funziona anche dentro il pacchetto del gioco esportato.
/// </summary>
public sealed class GodotContentSource(string directory) : IContentSource
{
    public bool TryReadText(string fileName, [NotNullWhen(true)] out string? text)
    {
        var path = $"{directory}/{fileName}";
        if (!FileAccess.FileExists(path))
        {
            text = null;
            return false;
        }

        text = FileAccess.GetFileAsString(path);
        return true;
    }
}
