using System.Security.Cryptography;
using System.Text;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// L'impronta dei dati di gioco (ARCHITETTURA §11.5): SHA-256 dei file in ordine di nome, con gli a
/// capo normalizzati a LF. Ogni file entra col suo nome e la sua lunghezza, così spostare un testo da
/// un file all'altro cambia l'impronta.
/// </summary>
public static class ContentHash
{
    public static string Compute(IEnumerable<(string Name, string Text)> files)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var (name, text) in files.OrderBy(file => file.Name, StringComparer.Ordinal))
        {
            var content = Encoding.UTF8.GetBytes(Normalize(text));
            hash.AppendData(Encoding.UTF8.GetBytes($"{name}\n{content.Length}\n"));
            hash.AppendData(content);
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private static string Normalize(string text) =>
        text.TrimStart('﻿').Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
}
