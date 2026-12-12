using System.Text;
using Sanzen.Core.Models;

namespace Sanzen.VerificaModelli;

/// <summary>
/// Il programma <c>strumenti/verifica_modelli</c> (ARCHITETTURA §7.4, A-31): legge i file, chiama le regole di
/// <c>Sanzen.Core/Models</c> e scrive una riga per problema, <c>file: elemento: motivo</c>. Con
/// <c>--correggi</c> prima riscrive i modelli in forma canonica; un PNG non lo tocca mai.
/// </summary>
public static class VerifierApp
{
    /// <summary>C'è almeno un problema.</summary>
    public const int Problems = 1;

    /// <summary>Un parametro che non esiste, o un file che non si può leggere o scrivere.</summary>
    public const int BadUsage = 2;

    private const string CorrectOption = "--correggi";

    /// <param name="arguments"><c>--correggi</c> e i file; senza file, tutta la cartella dei modelli.</param>
    /// <param name="modelsFolder">La cartella dei modelli del repository: dà anche il modello base e la tavolozza.</param>
    /// <param name="output">Dove vanno le righe.</param>
    public static int Run(IReadOnlyList<string> arguments, string modelsFolder, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);
        if (arguments.FirstOrDefault(argument => argument.StartsWith('-') && argument != CorrectOption) is { } unknown)
        {
            output.WriteLine($"{unknown}: parametro sconosciuto (c'è solo {CorrectOption}, poi i file)");
            return BadUsage;
        }

        try
        {
            var given = arguments.Where(argument => argument != CorrectOption)
                .Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return Run(given, Path.TrimEndingDirectorySeparator(Path.GetFullPath(modelsFolder)), arguments.Contains(CorrectOption), output);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            output.WriteLine($"verifica_modelli: {exception.Message}");
            return BadUsage;
        }
    }

    private static int Run(List<string> given, string modelsFolder, bool correct, TextWriter output)
    {
        var missing = given.Where(path => !File.Exists(path)).ToList();
        foreach (var path in missing)
        {
            output.WriteLine(new ModelError(Path.GetFileName(path), "file", $"non c'è ({path})"));
        }

        var paths = given.Count > 0 ? [.. given.Except(missing)] : AllFiles(modelsFolder);
        if (correct)
        {
            foreach (var path in paths.Where(path => Path.GetExtension(path) == ModelFolderVerifier.ModelExtension))
            {
                Correct(path, output);
            }
        }

        var problems = missing.Count;
        var reference = Load(modelsFolder, AllFiles(modelsFolder));
        foreach (var folder in paths.GroupBy(path => FolderOf(path, modelsFolder), StringComparer.OrdinalIgnoreCase))
        {
            var files = string.Equals(folder.Key, modelsFolder, StringComparison.OrdinalIgnoreCase)
                ? reference
                : Load(folder.Key, Neighbours(folder.Key).Union(folder, StringComparer.OrdinalIgnoreCase));
            var only = given.Count > 0 ? folder.Select(path => NameIn(folder.Key, path)).ToList() : null;
            foreach (var error in ModelFolderVerifier.Verify(files, reference, only))
            {
                output.WriteLine(error);
                problems++;
            }
        }

        output.WriteLine($"verifica_modelli: {paths.Count} file, {(problems == 0 ? "nessun problema" : $"problemi: {problems}")}");
        return problems == 0 ? 0 : Problems;
    }

    private static void Correct(string path, TextWriter output)
    {
        // Un file che non si legge resta com'è: il suo errore lo dà il controllo che segue.
        if (ModelFolderVerifier.Decode(File.ReadAllBytes(path)) is not { } text)
        {
            return;
        }

        var corrected = BbmodelText.Correct(Path.GetFileName(path), text);
        if (corrected.IsSuccess && corrected.Value != text)
        {
            Replace(path, corrected.Value);
            output.WriteLine($"{Path.GetFileName(path)}: corretto");
        }
    }

    // Il messaggio del sistema («Access to the path is denied») non dice quale file: si ferma al primo e lo nomina.
    private static void Replace(string path, string text)
    {
        try
        {
            AtomicFile.Replace(path, Encoding.UTF8.GetBytes(text));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"{Path.GetFileName(path)}: non si riesce a sostituire, forse è aperto in un altro programma: {exception.Message}", exception);
        }
    }

    private static List<string> AllFiles(string folder) => [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)];

    // Fuori dalla cartella dei modelli servono solo i modelli e i PNG accanto al file dato.
    private static IEnumerable<string> Neighbours(string folder) => Directory.EnumerateFiles(folder)
        .Where(path => Path.GetExtension(path) is ModelFolderVerifier.ModelExtension or ModelFolderVerifier.TextureExtension);

    private static Dictionary<string, byte[]> Load(string folder, IEnumerable<string> paths) =>
        paths.ToDictionary(path => NameIn(folder, path), File.ReadAllBytes, StringComparer.Ordinal);

    private static string FolderOf(string path, string modelsFolder) =>
        path.StartsWith(modelsFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            ? modelsFolder
            : Path.GetDirectoryName(path)!;

    private static string NameIn(string folder, string path) => Path.GetRelativePath(folder, path).Replace('\\', '/');
}
