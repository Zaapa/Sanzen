using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Lavorare in una struttura (SNZ-27): sul marcatore <c>struttura &lt;x&gt; &lt;strato&gt; &lt;z&gt; &lt;struttura&gt;</c> (l'incudine della
/// Fucina) l'invito dice «Lavora:» e il nome della struttura, da <c>structure.&lt;id&gt;.name</c>, e usarlo apre la schermata della
/// lavorazione su quella struttura. Si vede ciò che il luogo ci ha già messo: il posto non aggiunge figure. Il job e le ricette li
/// guardano la schermata e chi decide, dai dati: nessun ramo sulla struttura. Quando le strutture si costruiranno sui lotti (SNZ-26)
/// sarà la struttura costruita ad aprire la stessa schermata.
/// </summary>
public sealed class StructureInteraction : IInteraction
{
    /// <summary>Il testo dell'invito, con <c>{name}</c>.</summary>
    public const string WorkKey = "interaction.work";

    private readonly ContentDb _content;
    private readonly Action<StructureId> _open;

    /// <param name="content">I dati, con le strutture.</param>
    /// <param name="open">Apre la schermata della lavorazione sulla struttura.</param>
    public StructureInteraction(ContentDb content, Action<StructureId> open)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(open);
        _content = content;
        _open = open;
    }

    public LevelMarkerKind Marker => LevelMarkerKind.Structure;

    public InteractionSpot Create(LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        var id = _content.Structures.Get(new StructureId(marker.Id ?? throw new ArgumentException("La struttura non dice quale è.", nameof(marker)))).Id;
        var nameKey = ContentTextKeys.NameKey("structure", id.Value);
        return InteractionSpot.At(
            marker,
            () => TextTemplate.Fill(TranslationServer.Translate(WorkKey).ToString(), new Dictionary<string, string> { ["name"] = TranslationServer.Translate(nameKey).ToString() }),
            () => _open(id));
    }
}
