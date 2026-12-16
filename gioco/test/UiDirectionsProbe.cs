using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;

namespace Sanzen.Tests;

/// <summary>
/// La corsa di strumenti/test-interfaccia (SNZ-194): la prova delle direzioni dell'interfaccia (<see cref="UiDirectionsCheck"/>) e,
/// con <c>--catture=&lt;cartella&gt;</c> dopo <c>--</c>, le catture di menu, HUD e inventario a 1920×1080 per ogni direzione e per
/// quella di oggi, in PNG (<see cref="UiPicture"/>). Chiude il motore col codice dell'esito.
/// </summary>
public partial class UiDirectionsProbe : Node
{
    public const string CapturesArgument = "--catture=";

    public override async void _Ready()
    {
        var code = 0;
        try
        {
            var scene = GD.Load<PackedScene>(ProjectSettings.GetSetting("application/run/main_scene").AsString());
            var captures = OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith(CapturesArgument, StringComparison.Ordinal))?[CapturesArgument.Length..];
            var failures = await UiDirectionsCheck.Run(this, scene, captures is null ? null : Path.GetFullPath(captures));
            foreach (var failure in failures)
            {
                GD.PrintErr($"[test-interfaccia] FALLITO: {failure}");
            }

            code = failures.Count == 0 ? 0 : 1;
            GD.Print($"[test-interfaccia] {(code == 0 ? "riuscito" : $"{failures.Count} problemi")}");
        }
        catch (Exception exception)
        {
            GD.PrintErr($"[test-interfaccia] FALLITO: {exception}");
            code = 1;
        }

        await Task.Yield();
        GameExit.Quit(GetTree(), code);
    }
}
