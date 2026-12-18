using System;
using Godot;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// La bacheca degli incarichi e il bancone delle segretarie della gilda (SNZ-368, docs/BACHECA_QUEST.md §1): sul marcatore <c>bacheca</c> l'invito
/// dice «Leggi la bacheca», sul marcatore <c>bancone</c> «Parla con la segretaria», e usarli apre la schermata della bacheca nel suo modo. Si vede
/// ciò che il luogo ci ha già messo (il pezzo <c>bab_bacheca</c>, il bancone, e la segretaria quando avrà il suo modello, SNZ-369): il posto non
/// aggiunge figure. Prendere e consegnare li decide chi decide (<c>Net/MatchQuests</c>), non questo posto.
/// </summary>
public sealed class GuildInteraction : IInteraction
{
    /// <summary>Il testo dell'invito della bacheca.</summary>
    public const string BoardKey = "interaction.quest_board";

    /// <summary>Il testo dell'invito del bancone.</summary>
    public const string DeskKey = "interaction.quest_desk";

    private readonly string _inviteKey;
    private readonly Action _open;

    /// <param name="marker"><see cref="LevelMarkerKind.QuestBoard"/> o <see cref="LevelMarkerKind.QuestDesk"/>.</param>
    /// <param name="open">Apre la schermata della bacheca, nel modo del marcatore.</param>
    public GuildInteraction(LevelMarkerKind marker, Action open)
    {
        ArgumentNullException.ThrowIfNull(open);
        _inviteKey = marker switch
        {
            LevelMarkerKind.QuestBoard => BoardKey,
            LevelMarkerKind.QuestDesk => DeskKey,
            _ => throw new ArgumentOutOfRangeException(nameof(marker), marker, "Solo la bacheca e il bancone della gilda."),
        };
        Marker = marker;
        _open = open;
    }

    public LevelMarkerKind Marker { get; }

    public InteractionSpot Create(LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        return InteractionSpot.At(marker, () => TranslationServer.Translate(_inviteKey).ToString(), _open);
    }
}
