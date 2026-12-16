using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Il corpo di chi è morto (SNZ-42), dove è caduto: il personaggio a terra, vestito com'era, che tutti vedono. Lo fa nascere e lo toglie chi
/// decide, come ogni entità, dal testo che dice di chi è, com'è fatto e che cosa porta (<see cref="CorpseLook"/>): ciò che porta davvero
/// sta nella partita di chi decide, e qui se ne vede una copia, per la lista dei compagni (SNZ-43); quando cambia, il corpo rinasce con un
/// numero nuovo. Finché il suo personaggio è ancora lì a terra, morto, il corpo non si vede: sono la stessa cosa. Nessuna regola.
/// </summary>
public partial class Corpse : Node3D
{
    /// <summary>Il tipo di entità replicata.</summary>
    public const string Kind = "corpse";

    private const string Scene = "res://scenes/gameplay/corpse.tscn";

    private Wardrobe? _wardrobe;
    private Func<Guid, bool>? _isOwnerLying;

    /// <summary>Di chi è e com'è fatto.</summary>
    public CorpseLook Look { get; private set; } = null!;

    /// <summary>Ciò che porta, come lo dice il suo testo, nell'ordine in cui lo porta.</summary>
    public IReadOnlyList<ItemPile> Items => [.. Look.Items.Where(item => item is { Quantity: > 0 } && !string.IsNullOrEmpty(item.ItemId))
        .Select(item => new ItemPile(item.ItemInstanceId, new ItemId(item.ItemId), item.Quantity))];

    public CharacterAnimator Animator => GetNode<CharacterAnimator>(CharacterAnimator.NodeName);

    /// <summary>
    /// Il corpo descritto da <paramref name="detail"/>, vestito da <paramref name="wardrobe"/>; <c>null</c> se il testo non si legge.
    /// <paramref name="isOwnerLying"/> dice se il suo personaggio è ancora lì, morto.
    /// </summary>
    public static Corpse? Create(string detail, Wardrobe? wardrobe, Func<Guid, bool> isOwnerLying)
    {
        if (LookOf(detail) is not { } look)
        {
            return null;
        }

        var corpse = GameScenes.Instantiate<Corpse>(Scene);
        (corpse.Look, corpse._wardrobe, corpse._isOwnerLying) = (look, wardrobe, isOwnerLying);
        return corpse;
    }

    /// <summary>Il testo che nasce con l'entità.</summary>
    public static string TextOf(CorpseLook look) => JsonSerializer.Serialize(look, JsonDefaults.Strict);

    /// <summary>Com'è fatto il corpo, dal testo; <c>null</c> se non si legge.</summary>
    public static CorpseLook? LookOf(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<CorpseLook>(text, JsonDefaults.Strict);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public override void _Ready()
    {
        var body = GetNode<ModularRig>("Body");
        _wardrobe?.Dress(body, Look.Appearance);
        _wardrobe?.Outfits.Wear(body, Look.CharacterClass);
        Animator.LieDown();
        Visible = !IsOwnerLying;
    }

    public override void _Process(double delta) => Visible = !IsOwnerLying;

    private bool IsOwnerLying => _isOwnerLying?.Invoke(Look.CharacterId) == true;
}
