using System;
using Godot;

namespace Sanzen.Boot;

/// <summary>L'unica uscita dal programma, del gioco e delle prove (SNZ-71, SNZ-92).</summary>
public static class GameExit
{
    /// <summary>
    /// Chiude col codice <paramref name="code"/>. Prima, col motore ancora intero, libera gli oggetti Godot rimasti senza
    /// riferimenti: se il finalizzatore di .NET ci passa mentre il motore si smonta, il processo cade o lascia risorse in giro.
    /// </summary>
    public static void Quit(SceneTree tree, int code = 0)
    {
        ArgumentNullException.ThrowIfNull(tree);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        tree.Quit(code);
    }
}
