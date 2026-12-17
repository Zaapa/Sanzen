using System;
using Godot;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Costruire su un lotto libero (SNZ-26): sul marcatore <c>lotto</c> l'invito dice «Lotto libero: costruisci», e usarlo apre la schermata
/// della costruzione su quel lotto, col suo nome (<see cref="Plots.IdOf"/>). Il lotto è grande (18 × 16 m): il posto non sta fermo nel mezzo
/// ma segue, sul lotto, il punto più vicino al personaggio di questo PC (<see cref="PlotSpotFollower"/>, che il luogo collega all'invito), così invita da dove si legge
/// «Lotto libero», sul lotto e fino alla portata dal suo bordo. Un lotto costruito non ha più il marcatore, e non invita. Che cosa si può
/// costruire, quanto costa e se si costruisce lo dicono la schermata e chi decide, dai dati.
/// </summary>
public sealed class PlotInteraction : IInteraction
{
    /// <summary>Il testo dell'invito.</summary>
    public const string BuildKey = "interaction.build";

    private readonly Action<string> _open;

    /// <param name="open">Apre la schermata della costruzione sul lotto col nome dato.</param>
    public PlotInteraction(Action<string> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        _open = open;
    }

    public LevelMarkerKind Marker => LevelMarkerKind.Plot;

    public InteractionSpot Create(LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        var id = Plots.IdOf(marker);
        var spot = InteractionSpot.At(marker, () => TranslationServer.Translate(BuildKey).ToString(), () => _open(id));
        spot.AddChild(new PlotSpotFollower { Name = nameof(PlotSpotFollower), Plot = marker });
        return spot;
    }
}
