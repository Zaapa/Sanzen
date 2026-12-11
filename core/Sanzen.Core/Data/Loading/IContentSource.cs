using System.Diagnostics.CodeAnalysis;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// Da dove vengono i testi dei dati di gioco (ARCHITETTURA §11.2). Core non legge file: in Godot la
/// sorgente è in <c>Boot/</c> e usa <c>FileAccess</c> su <c>res://dati/</c>; i test ne usano una su disco.
/// </summary>
public interface IContentSource
{
    /// <summary>Il testo di <paramref name="fileName"/> (solo il nome, es. <c>specie.json</c>), se il file esiste.</summary>
    bool TryReadText(string fileName, [NotNullWhen(true)] out string? text);
}
