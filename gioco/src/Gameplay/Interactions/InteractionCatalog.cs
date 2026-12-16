using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Le interazioni del gioco, una per tipo di marcatore (ARCHITETTURA §11.3), registrate in <c>Boot/GameComposition</c>. Per
/// un luogo fa nascere i posti di tutti i suoi marcatori, edifici compresi, se il luogo li offre: in città né il baule né ciò che
/// costruisce o distrugge (<see cref="PlaceUse"/>, SNZ-30). Un marcatore senza interazione registrata non fa niente.
/// </summary>
public sealed class InteractionCatalog
{
    private readonly Dictionary<LevelMarkerKind, IInteraction> _interactions = [];

    /// <param name="reach">La portata dell'invito, in metri: <c>interaction.reach</c> di <c>parametri.json</c>.</param>
    public InteractionCatalog(float reach) => Reach = reach;

    /// <summary>La portata dell'invito, in metri.</summary>
    public float Reach { get; }

    /// <summary>Aggiunge un tipo di interazione: uno solo per marcatore.</summary>
    public InteractionCatalog Register(IInteraction interaction)
    {
        ArgumentNullException.ThrowIfNull(interaction);
        if (!_interactions.TryAdd(interaction.Marker, interaction))
        {
            throw new InvalidOperationException($"Il marcatore {interaction.Marker} ha già la sua interazione.");
        }

        return this;
    }

    /// <summary>
    /// I posti delle interazioni del luogo <paramref name="plan"/>, figli di <paramref name="place"/>, che ha l'angolo del luogo
    /// nella sua origine; nell'ordine dei marcatori. Con <paramref name="only"/>, solo quelli dei marcatori che sceglie.
    /// </summary>
    public IReadOnlyList<InteractionSpot> Place(LevelPlan plan, Node3D place, Func<LevelMarkerKind, bool>? only = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(place);
        var spots = new List<InteractionSpot>();
        foreach (var marker in plan.Markers)
        {
            if (_interactions.TryGetValue(marker.Kind, out var interaction) && PlaceUse.Offers(plan.Level.Kind, marker.Kind) && (only is null || only(marker.Kind)))
            {
                var spot = interaction.Create(marker);
                place.AddChild(spot, true);
                spots.Add(spot);
            }
        }

        return spots;
    }
}
