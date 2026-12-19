using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// La bacheca degli incarichi e il bancone delle segretarie della gilda (SNZ-368, docs/BACHECA_QUEST.md §1). Sul marcatore <c>bacheca</c> l'invito
/// dice «Leggi la bacheca» e usarlo apre la schermata della bacheca. Sul marcatore <c>bancone &lt;x&gt; &lt;strato&gt; &lt;z&gt; &lt;dialogo&gt;</c>
/// l'invito dice «Parla con» e il nome di chi parla (<c>merchant.&lt;dialogo&gt;.name</c>), e usarlo apre quel dialogo (SNZ-308): la consegna
/// degli incarichi è una conversazione con la segretaria (la persona, 19/12/2026). Si vede ciò che il luogo ci ha già messo (il pezzo
/// <c>bab_bacheca</c>, il bancone; la segretaria quando avrà il suo modello, SNZ-369): il posto non aggiunge figure. Prendere e consegnare li
/// decide chi decide (<c>Net/MatchQuests</c>).
/// </summary>
public sealed class GuildInteraction : IInteraction
{
    /// <summary>Il testo dell'invito della bacheca.</summary>
    public const string BoardKey = "interaction.quest_board";

    private readonly Action? _openBoard;
    private readonly Func<string, bool>? _talk;

    private GuildInteraction(LevelMarkerKind marker, Action? openBoard, Func<string, bool>? talk)
    {
        Marker = marker;
        _openBoard = openBoard;
        _talk = talk;
    }

    public LevelMarkerKind Marker { get; }

    /// <summary>La bacheca: <paramref name="open"/> apre la sua schermata.</summary>
    public static GuildInteraction Board(Action open) => new(LevelMarkerKind.QuestBoard, open ?? throw new ArgumentNullException(nameof(open)), null);

    /// <summary>Il bancone: <paramref name="talk"/> apre il dialogo che il marcatore nomina e dice se l'ha aperto.</summary>
    public static GuildInteraction Desk(Func<string, bool> talk) => new(LevelMarkerKind.QuestDesk, null, talk ?? throw new ArgumentNullException(nameof(talk)));

    public InteractionSpot Create(LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        if (_openBoard is { } open)
        {
            return InteractionSpot.At(marker, () => TranslationServer.Translate(BoardKey).ToString(), open);
        }

        var npc = marker.Id ?? throw new ArgumentException("Il bancone non dice il dialogo.", nameof(marker));
        var nameKey = ContentTextKeys.NameKey(ContentTextKeys.MerchantType, npc);
        return InteractionSpot.At(
            marker,
            () => TextTemplate.Fill(TranslationServer.Translate(MerchantInteraction.TalkKey).ToString(), new Dictionary<string, string> { ["name"] = TranslationServer.Translate(nameKey).ToString() }),
            () => GD.Print(_talk?.Invoke(npc) == true ? $"[interazioni] al bancone si parla con {npc}: dialogo aperto" : $"[interazioni] al bancone si parla con {npc}"));
    }
}
