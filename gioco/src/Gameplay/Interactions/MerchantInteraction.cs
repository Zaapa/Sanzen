using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Parlare con un mercante (SNZ-30, T-030): sul marcatore <c>mercante &lt;x&gt; &lt;strato&gt; &lt;z&gt; &lt;mercante&gt;</c> sta il
/// mercante, fermo, e avvicinandosi l'invito dice «Parla con» e il suo nome, da <c>merchant.&lt;id&gt;.name</c>. Finché non ci sono
/// i modelli dei mercanti (SNZ-5) è il corpo base coi vestiti di partenza: non si colpisce e non si sposta, ma ferma chi cammina.
/// Parlarci non cambia la partita: il negozio che si apre è della T-032.
/// </summary>
public sealed class MerchantInteraction : IInteraction
{
    /// <summary>La scena del mercante: il corpo, chi lo anima e ciò che ferma.</summary>
    public const string Scene = "res://scenes/gameplay/interactions/merchant.tscn";

    /// <summary>Il testo dell'invito, con <c>{name}</c>.</summary>
    public const string TalkKey = "interaction.talk";

    private readonly ContentDb _content;
    private readonly Wardrobe? _wardrobe;

    /// <param name="content">I dati, coi mercanti.</param>
    /// <param name="wardrobe">Chi lo veste; senza, resta nudo.</param>
    public MerchantInteraction(ContentDb content, Wardrobe? wardrobe)
    {
        ArgumentNullException.ThrowIfNull(content);
        (_content, _wardrobe) = (content, wardrobe);
    }

    public LevelMarkerKind Marker => LevelMarkerKind.Merchant;

    public InteractionSpot Create(LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        var id = _content.Merchants.Get(new MerchantId(marker.Id ?? throw new ArgumentException("Il mercante non dice chi è.", nameof(marker)))).Id.Value;
        var nameKey = ContentTextKeys.NameKey(ContentTextKeys.MerchantType, id);
        var spot = InteractionSpot.At(
            marker,
            () => TextTemplate.Fill(TranslationServer.Translate(TalkKey).ToString(), new Dictionary<string, string> { ["name"] = TranslationServer.Translate(nameKey).ToString() }),
            () => GD.Print($"[interazioni] si parla con il mercante {id}"));
        var figure = GameScenes.Instantiate<Node3D>(Scene);
        spot.AddChild(figure);
        _wardrobe?.Dress(figure.GetNode<ModularRig>("Body"), null);
        return spot;
    }
}
