using System.Globalization;

namespace Sanzen.Core.Update;

/// <summary>
/// I percorsi dei file di un aggiornamento (ARCHITETTURA §12.4, M-3, W-5): relativi alla cartella del
/// gioco, separati da «/». Vale anche per il nome dello zip nel manifesto, che è un percorso di una parte.
/// </summary>
public static class UpdatePaths
{
    // I nomi riservati di Windows, che valgono anche con un'estensione («CON.txt») e con gli apici ¹ ² ³.
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "COM¹", "COM²", "COM³",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9", "LPT¹", "LPT²", "LPT³",
    };

    // Le due cartelle dell'aggiornamento stesso (§12.7), che un file del manifesto non può toccare.
    private static readonly HashSet<string> ReservedFolders = new(StringComparer.OrdinalIgnoreCase) { "aggiornamento", "precedente" };

    // Oltre a «\» e «:», i caratteri che Windows non ammette in un nome.
    private const string ForbiddenCharacters = "\\:*?\"<>|";

    private const string ConsoleSuffix = ".console.exe";

    /// <summary>Che cosa non va in un percorso, o <c>null</c> se è ammesso.</summary>
    public static string? Problem(string path)
    {
        if (path.Length == 0)
        {
            return "percorso vuoto";
        }

        foreach (var c in path)
        {
            if (char.IsControl(c))
            {
                return string.Create(CultureInfo.InvariantCulture, $"carattere di controllo U+{(int)c:X4}");
            }

            if (ForbiddenCharacters.Contains(c, StringComparison.Ordinal))
            {
                return $"carattere vietato «{c}»";
            }
        }

        var parts = path.Split('/');
        if (ReservedFolders.Contains(parts[0]))
        {
            return $"«{parts[0]}» è una cartella dell'aggiornamento";
        }

        foreach (var part in parts)
        {
            var problem = PartProblem(part);
            if (problem is not null)
            {
                return problem;
            }
        }

        return parts[^1].EndsWith(ConsoleSuffix, StringComparison.OrdinalIgnoreCase)
            ? "l'eseguibile con la console non entra nell'aggiornamento"
            : null;
    }

    /// <summary>
    /// Controlla tutti i percorsi di un manifesto: ognuno con <see cref="Problem"/>, e insieme che non ce ne
    /// siano due uguali a meno delle maiuscole né un file che sia anche la cartella di un altro. Ogni
    /// problema nomina il suo percorso.
    /// </summary>
    public static IReadOnlyList<string> Check(IReadOnlyList<string> paths)
    {
        var problems = new List<string>();
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            var problem = Problem(path);
            if (problem is not null)
            {
                problems.Add($"{path}: {problem}");
                continue;
            }

            if (!files.Add(path))
            {
                problems.Add($"{path}: uguale a un altro percorso a meno delle maiuscole");
                continue;
            }

            for (var slash = path.IndexOf('/', StringComparison.Ordinal); slash >= 0; slash = path.IndexOf('/', slash + 1))
            {
                folders.Add(path[..slash]);
            }
        }

        problems.AddRange(files.Where(folders.Contains).Select(path => $"{path}: è anche la cartella di un altro percorso"));
        return problems;
    }

    private static string? PartProblem(string part)
    {
        if (part.Length == 0)
        {
            return "una parte vuota (percorso assoluto, «//» o «/» in fondo)";
        }

        if (part is "." or "..")
        {
            return $"la parte «{part}»";
        }

        if (part[^1] is '.' or ' ')
        {
            return $"«{part}» finisce con un punto o uno spazio";
        }

        var dot = part.IndexOf('.', StringComparison.Ordinal);
        var stem = dot < 0 ? part : part[..dot];
        return ReservedNames.Contains(stem) ? $"«{part}» è un nome riservato di Windows" : null;
    }
}
