using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Sanzen.Tests.Net;

namespace Sanzen.Tests;

/// <summary>
/// I file dei passi delle prove di rete (SNZ-98): letti o sostituiti mentre un altro processo li tiene aperti per un
/// momento, non fanno cadere la prova. Il file lo tiene aperto un thread, come farebbe l'altro processo.
/// </summary>
public static class StepFilesCheck
{
    public static List<string> Run()
    {
        var failures = new List<string>();
        var directory = Path.Combine(Path.GetTempPath(), "sanzen-stepfiles-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "passo.txt");
            File.WriteAllText(path, "uno");

            // Senza riprovare, la lettura di un file occupato cade: è il difetto.
            using (Hold(path))
            {
                try
                {
                    StepFiles.ReadAllText(path, attempts: 1);
                    failures.Add("passi: un file occupato si legge, il caso non tiene il file");
                }
                catch (IOException)
                {
                }
            }

            using (Hold(path, 300))
            {
                var read = StepFiles.ReadAllText(path);
                if (read != "uno")
                {
                    failures.Add($"passi: letto «{read}» da un file occupato per un momento (atteso «uno»)");
                }
            }

            using (Hold(path, 300))
            {
                try
                {
                    StepFiles.WriteAtomically(path, "due");
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    failures.Add($"passi: sostituire un file occupato per un momento cade: {e.Message}");
                }
            }

            if (File.ReadAllText(path) != "due")
            {
                failures.Add("passi: il file non è stato sostituito");
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }

        return failures;
    }

    /// <summary>Tiene il file aperto, senza condividerlo, finché non si chiude (o per <paramref name="msec"/>, poi lo lascia).</summary>
    private static IDisposable Hold(string path, int msec = 0)
    {
        var opened = new ManualResetEventSlim();
        var release = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            opened.Set();
            if (msec > 0)
            {
                Thread.Sleep(msec);
            }
            else
            {
                release.Wait();
            }
        })
        { IsBackground = true };
        thread.Start();
        opened.Wait();
        return new Releaser(release, thread);
    }

    private sealed class Releaser(ManualResetEventSlim release, Thread thread) : IDisposable
    {
        public void Dispose()
        {
            release.Set();
            thread.Join();
        }
    }
}
