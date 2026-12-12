using System;
using System.IO;
using System.Threading;

namespace Sanzen.Tests.Net;

/// <summary>
/// I file dei passi con cui i processi delle prove di rete si aspettano (SNZ-98). Su Windows un file appena scritto
/// o sostituito può restare aperto per un momento a un altro processo (antivirus, indicizzazione, l'altra prova che lo
/// sta leggendo): letto o sostituito proprio allora, fallisce con «file in uso». Qui sta l'unico punto che riprova,
/// usato da tutte le prove a più processi.
/// </summary>
public static class StepFiles
{
    private const int Attempts = 60;
    private const int WaitMsec = 50;

    /// <summary>Legge il file; se è occupato riprova per qualche secondo.</summary>
    public static string ReadAllText(string path, int attempts = Attempts) => Retry(() => File.ReadAllText(path), attempts);

    /// <summary>Scrive il file per intero e lo mette al posto con un solo gesto (scrive di fianco e sostituisce).</summary>
    public static void WriteAtomically(string path, string content, int attempts = Attempts)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporary = path + ".tmp";
        Retry(() =>
        {
            File.WriteAllText(temporary, content);
            File.Move(temporary, path, true);
            return 0;
        }, attempts);
    }

    private static T Retry<T>(Func<T> action, int attempts)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return action();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < attempts)
            {
                Thread.Sleep(WaitMsec);
            }
        }
    }
}
