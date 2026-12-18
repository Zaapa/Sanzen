using Godot;
using Sanzen.Core.Save;

namespace Sanzen.Boot;

/// <summary>
/// I minigiochi del lavoro a mano di cui non si mostra più la spiegazione (SNZ-377), in <c>tutorials.json</c> nella cartella dei
/// salvataggi di questo PC (<see cref="HiddenTutorialsStore"/>, fuori da <c>settings.json</c>): si leggono a ogni inizio di lavoro e si
/// scrivono quando si spunta «Non mostrare più». Un file che non si legge non si sovrascrive: allora la spiegazione si vede ancora.
/// </summary>
public static class HandworkTutorialSettings
{
    /// <summary>Vero se la spiegazione della struttura <paramref name="structure"/> non si mostra più.</summary>
    public static bool Hides(string structure)
    {
        var loaded = new HiddenTutorialsStore(SaveLocation.OpenStorage()).Load();
        return loaded.IsSuccess && loaded.Value.Hides(structure);
    }

    /// <summary>Nasconde o mostra di nuovo la spiegazione della struttura <paramref name="structure"/>.</summary>
    public static void Set(string structure, bool hidden)
    {
        var saved = new HiddenTutorialsStore(SaveLocation.OpenStorage()).Set(structure, hidden);
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] spiegazione del lavoro a mano non salvata: {saved.Errors[0]}");
        }
    }
}
