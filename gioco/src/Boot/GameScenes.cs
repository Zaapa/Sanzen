using System.Collections.Generic;
using Godot;

namespace Sanzen.Boot;

/// <summary>
/// Le scene che il gioco apre più volte (SNZ-92, ARCHITETTURA §7.3 «Uscire»). Restano tenute dal C#: una scena
/// caricata e abbandonata resta nella memoria del motore finché il suo involucro C# non è finalizzato, e se la si ricarica
/// proprio fra la raccolta e il finalizzatore il motore perde la sua maniglia («Handle is not initialized»), subito e di
/// nuovo alla chiusura. Si chiama dal filo principale.
/// </summary>
public static class GameScenes
{
    private static readonly Dictionary<string, PackedScene> Kept = [];

    /// <summary>Una copia nuova della scena <paramref name="path"/>.</summary>
    public static T Instantiate<T>(string path)
        where T : Node => Load(path).Instantiate<T>();

    /// <summary>
    /// La scena <paramref name="path"/>, tenuta: per chi la conserva in un oggetto che poi se ne va con la partita (i pezzi delle classi,
    /// le pose delle facce), e la ricarica con la partita dopo (SNZ-195).
    /// </summary>
    public static PackedScene Load(string path)
    {
        if (!Kept.TryGetValue(path, out var scene))
        {
            Kept[path] = scene = GD.Load<PackedScene>(path);
        }

        return scene;
    }
}
