using System;
using System.IO;
using Godot;
using Sanzen.Core.Save;
using Sanzen.Net;

namespace Sanzen.Boot;

/// <summary>
/// Dove stanno i salvataggi (ARCHITETTURA §8.2): la cartella di <c>user://</c>, salvo che la riga di
/// comando ne dia un'altra dopo <c>--</c> con <c>--saves-dir=&lt;cartella&gt;</c>. Le prove la danno
/// sempre, sotto la copia del repository, così non scrivono mai nella cartella utente della persona.
/// Il server dedicato (SNZ-292) tiene tutto nella sua cartella (<c>--cartella=</c>, <see cref="ServerOptions"/>), e lì non vale
/// <c>--saves-dir=</c>.
/// </summary>
public static class SaveLocation
{
    public const string SavesDirArgument = "--saves-dir=";

    /// <summary>La cartella data con <c>--saves-dir=</c>, o <c>null</c> se la riga di comando non ne dà.</summary>
    public static string? FromCommandLine()
    {
        var arguments = OS.GetCmdlineUserArgs();
        if (ServerOptions.IsRequested(arguments))
        {
            return ServerOptions.FolderOf(arguments);
        }

        foreach (var argument in arguments)
        {
            if (argument.StartsWith(SavesDirArgument, StringComparison.Ordinal) && argument.Length > SavesDirArgument.Length)
            {
                return Path.GetFullPath(argument[SavesDirArgument.Length..]);
            }
        }

        return null;
    }

    public static string ResolveRoot() => FromCommandLine() ?? ProjectSettings.GlobalizePath("user://");

    public static DiskSaveStorage OpenStorage() => new(ResolveRoot());
}
