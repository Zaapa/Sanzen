using System.Collections.Generic;
using Godot;
using Sanzen.Core.Levels;

namespace Sanzen.Boot;

/// <summary>
/// I <c>.livello</c> del gioco (ARCHITETTURA §7.5, SNZ-108), da <c>res://livelli</c> e dalle sue cartelle: si leggono così
/// anche dal pacchetto del gioco esportato, dove li porta il filtro di <c>export_presets.cfg</c>.
/// </summary>
public static class LevelFiles
{
    public const string Directory = "res://livelli";

    /// <summary>Ogni file, col percorso da <see cref="Directory"/> e il testo.</summary>
    public static List<(string File, string Text)> ReadAll()
    {
        var files = new List<(string File, string Text)>();
        Read(string.Empty, files);
        return files;
    }

    private static void Read(string folder, List<(string File, string Text)> files)
    {
        foreach (var name in DirAccess.GetFilesAt($"{Directory}/{folder}"))
        {
            if (name.EndsWith(LevelLibrary.Extension, System.StringComparison.Ordinal))
            {
                files.Add((folder + name, FileAccess.GetFileAsString($"{Directory}/{folder}{name}")));
            }
        }

        foreach (var name in DirAccess.GetDirectoriesAt($"{Directory}/{folder}"))
        {
            Read($"{folder}{name}/", files);
        }
    }
}
