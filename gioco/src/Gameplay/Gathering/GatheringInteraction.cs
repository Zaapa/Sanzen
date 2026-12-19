using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.World;
using Sanzen.Gameplay.Interactions;

namespace Sanzen.Gameplay.Gathering;

/// <summary>
/// I nodi di risorse e gli oggetti distruttibili dei luoghi (SNZ-34, ARCHITETTURA §11.3): una per marcatore, <c>nodo_minerale</c>,
/// <c>nodo_erba</c> e <c>distruttibile</c>, in ogni luogo che li offre (non in città, <see cref="PlaceUse"/>) e con gli stessi marcatori
/// anche nei piani del dungeon (RF-132). Sul marcatore sta il suo aspetto (<see cref="GatheringLook"/>). Un nodo intero invita a raccogliere la sua
/// risorsa, «Raccogli» e il suo nome, e usarlo è chiederlo a chi decide (<see cref="GatheringBoard.Use"/>); consumato non invita. Un
/// distruttibile non invita mai: si colpisce (<see cref="GatheringMark"/>); una cassa (SNZ-241) invita sempre, «Apri la cassa», e non si
/// rompe (<see cref="GatheringBoard.Open"/>).
/// </summary>
/// <param name="marker">Il marcatore: un nodo o un distruttibile.</param>
/// <param name="content">I dati, con <c>raccolta.json</c> e i pezzi.</param>
/// <param name="board">I posti e i segni di questo PC.</param>
public sealed class GatheringInteraction(LevelMarkerKind marker, ContentDb content, GatheringBoard board) : IInteraction
{
    /// <summary>Il testo dell'invito, con <c>{name}</c>, il nome della risorsa.</summary>
    public const string GatherKey = "interaction.gather";

    /// <summary>Il testo dell'invito della grande cassa (SNZ-241, SNZ-254).</summary>
    public const string OpenChestKey = "interaction.open_chest";

    /// <summary>Il testo dell'invito di un baule (SNZ-261).</summary>
    public const string OpenTrunkKey = "interaction.open_trunk";

    private readonly GatheringKind _kind = GatheringMarkers.KindOf(marker) ?? throw new ArgumentException($"{marker} non è un nodo né un distruttibile.", nameof(marker));
    private readonly GatheringSpots _choice = new(content.Gatherings.All, null);

    public LevelMarkerKind Marker => marker;

    /// <summary>Le interazioni della raccolta, una per marcatore: dalla SNZ-254 anche la grande cassa del gruppo, dalla SNZ-261 anche il baule, che si aprono.</summary>
    public static IEnumerable<IInteraction> All(ContentDb content, GatheringBoard board) =>
        [new GatheringInteraction(LevelMarkerKind.OreNode, content, board), new GatheringInteraction(LevelMarkerKind.HerbNode, content, board), new GatheringInteraction(LevelMarkerKind.Breakable, content, board),
            new GatheringInteraction(LevelMarkerKind.GroupChest, content, board), new GatheringInteraction(LevelMarkerKind.Chest, content, board)];

    public InteractionSpot Create(LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        var look = GatheringLook.Create(marker, _kind, board, _choice, content);
        var spot = InteractionSpot.At(marker, () => Invitation(look), () => Act(look));
        spot.Offered = () => look.Definition is { IsChest: true } || (_kind != GatheringKind.Breakable && look.Definition is not null && look.IsWhole);
        spot.AddChild(look);
        return spot;
    }

    // Una cassa si apre (SNZ-241), un nodo si raccoglie.
    private void Act(GatheringLook look)
    {
        if (look.Definition is { IsChest: true })
        {
            board.Open(look.Key);
        }
        else
        {
            board.Use(look.Key);
        }
    }

    private static string Invitation(GatheringLook look)
    {
        if (look.Definition is { IsChest: true })
        {
            return TranslationServer.Translate(look.Kind == GatheringKind.Chest ? OpenTrunkKey : OpenChestKey).ToString();
        }

        var item = look.Definition is { Loot.Count: > 0 } definition ? definition.Loot[0].ItemId.Value : string.Empty;
        var name = TranslationServer.Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item)).ToString();
        return TextTemplate.Fill(TranslationServer.Translate(GatherKey).ToString(), new Dictionary<string, string> { ["name"] = name });
    }
}
