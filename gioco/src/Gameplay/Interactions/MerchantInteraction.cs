using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Parlare con un mercante (SNZ-30, T-030): sul marcatore <c>mercante &lt;x&gt; &lt;strato&gt; &lt;z&gt; &lt;mercante&gt;</c> sta il
/// mercante, fermo, e avvicinandosi l'invito dice «Parla con» e il suo nome, da <c>merchant.&lt;id&gt;.name</c>. La figura è il
/// suo modello (SNZ-5), <see cref="ModelScene"/>, che respira da sé con l'animazione <c>idle</c> in autoplay: niente guardaroba e
/// niente animatore. Nasce col giro del suo marcatore, cioè dell'edificio in cui sta (SNZ-395). Non si colpisce e non si sposta,
/// ma ferma chi cammina. Parlarci non cambia la partita: il negozio che si apre è della T-032.
/// <para>Ogni mercante di <c>mercanti.json</c> ha il suo modello: chi non ce l'ha è un errore nei dati, che <see cref="MissingModels"/>
/// dà all'avvio come gli altri; un posto chiesto comunque per lui fallisce con un'eccezione che lo nomina.</para>
/// </summary>
public sealed class MerchantInteraction : IInteraction
{
    /// <summary>La scena del mercante: dove sta il corpo e ciò che ferma.</summary>
    public const string Scene = "res://scenes/gameplay/interactions/merchant.tscn";

    /// <summary>Il nodo di <see cref="Scene"/> in cui si monta il modello.</summary>
    public const string BodyNode = "Body";

    /// <summary>Il testo dell'invito, con <c>{name}</c>.</summary>
    public const string TalkKey = "interaction.talk";

    private const string MerchantsFile = "mercanti.json";

    private readonly ContentDb _content;
    private readonly Func<string, bool>? _talk;

    /// <param name="content">I dati, coi mercanti.</param>
    /// <param name="talk">Apre il dialogo del mercante (SNZ-308) e dice se l'ha aperto; senza, o se non l'apre, parlarci non apre niente.</param>
    public MerchantInteraction(ContentDb content, Func<string, bool>? talk = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        _content = content;
        _talk = talk;
    }

    public LevelMarkerKind Marker => LevelMarkerKind.Merchant;

    /// <summary>Il modello del mercante <paramref name="merchantId"/>, coi suoi pezzi e le sue animazioni.</summary>
    public static string ModelScene(string merchantId) => $"res://scenes/visual/{merchantId}.tscn";

    /// <summary>I mercanti dei dati senza il loro modello, come errori di <c>mercanti.json</c> (file mancante, col percorso).</summary>
    public static IReadOnlyList<ContentError> MissingModels(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return
        [
            .. content.Merchants.All
                .Select(merchant => merchant.Id.Value)
                .Where(id => !ResourceLoader.Exists(ModelScene(id)))
                .Select(id => new ContentError(MerchantsFile, id, string.Empty, ContentErrorCodes.MissingFile, ModelScene(id))),
        ];
    }

    public InteractionSpot Create(LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        var id = _content.Merchants.Get(new MerchantId(marker.Id ?? throw new ArgumentException("Il mercante non dice chi è.", nameof(marker)))).Id.Value;
        var model = ModelScene(id);
        if (!ResourceLoader.Exists(model))
        {
            throw new InvalidOperationException($"Il mercante {id} non ha il modello {model}.");
        }

        var nameKey = ContentTextKeys.NameKey(ContentTextKeys.MerchantType, id);
        var spot = InteractionSpot.At(
            marker,
            () => TextTemplate.Fill(TranslationServer.Translate(TalkKey).ToString(), new Dictionary<string, string> { ["name"] = TranslationServer.Translate(nameKey).ToString() }),
            () => GD.Print(_talk?.Invoke(id) == true ? $"[interazioni] si parla con il mercante {id}: dialogo aperto" : $"[interazioni] si parla con il mercante {id}"));
        var figure = GameScenes.Instantiate<Node3D>(Scene);

        // Guarda dove guarda la porta della sua bottega (SNZ-395): il marcatore porta il giro dell'edificio in cui sta (LevelPlanner),
        // e la figura, che guarda −Z come la porta di un edificio non girato, gira con lui, come i pezzi.
        figure.Rotation = new Vector3(0f, Mathf.Pi / 2f * marker.Quarter, 0f);
        var body = GameScenes.Instantiate<Node3D>(model);
        figure.GetNode<Node3D>(BodyNode).AddChild(body);

        // La sua faccia, che la scena monta da sé (SNZ-150).
        CharacterFace.Of(body)?.WearOwn(_content);
        spot.AddChild(figure);
        return spot;
    }
}
