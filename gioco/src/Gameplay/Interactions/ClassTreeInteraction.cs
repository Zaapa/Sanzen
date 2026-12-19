using System;
using Godot;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// L'albero della classe alla gilda (SNZ-351, D-98): sul marcatore <c>albero_classe &lt;x&gt; &lt;strato&gt; &lt;z&gt;</c> l'invito dice «Albero della
/// classe», e usarlo apre la schermata dell'albero del personaggio di questo PC. Nelle stanze del dungeon il marcatore non offre niente
/// (<see cref="PlaceUse.Offers"/>). Che cosa si sblocca lo decide chi decide, dai dati: qui nessuna regola.
/// </summary>
public sealed class ClassTreeInteraction : IInteraction
{
    /// <summary>Il testo dell'invito.</summary>
    public const string OpenKey = "interaction.class_tree";

    private readonly Action _open;

    /// <param name="open">Apre la schermata dell'albero.</param>
    public ClassTreeInteraction(Action open)
    {
        ArgumentNullException.ThrowIfNull(open);
        _open = open;
    }

    public LevelMarkerKind Marker => LevelMarkerKind.ClassTree;

    public InteractionSpot Create(LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        return InteractionSpot.At(marker, () => TranslationServer.Translate(OpenKey).ToString(), _open);
    }
}
