using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Il corpo di chi è morto (SNZ-42), dove è caduto: il personaggio a terra, vestito com'era, che tutti vedono. Lo fa nascere e lo toglie chi
/// decide, come ogni entità, dal testo che dice di chi è, com'è fatto e che cosa porta (<see cref="CorpseLook"/>): ciò che porta davvero
/// sta nella partita di chi decide, e qui se ne vede una copia, per la lista dei compagni (SNZ-43); quando cambia, il corpo rinasce con un
/// numero nuovo. Finché il suo personaggio è ancora lì a terra, morto, il corpo non si vede: sono la stessa cosa. Nessuna regola.
/// <para>Dalla SNZ-214 è anche il corpo di un nemico, con dentro il suo bottino: l'aspetto dello stadio nella posa di morte (la fine della
/// clip <c>death</c>), che non si vede finché il nemico che muore è ancora lì. Il suo nome è quello della specie, nella lingua di questo PC.
/// Svuotato, chi decide lo fa rinascere vuoto: sparisce sfumando in <c>enemies.fadeSeconds</c>, e poi chi decide lo toglie.</para>
/// </summary>
public partial class Corpse : Node3D
{
    /// <summary>Il tipo di entità replicata.</summary>
    public const string Kind = "corpse";

    private const string Scene = "res://scenes/gameplay/corpse.tscn";

    private static readonly StringName DeathClip = "death";

    private Wardrobe? _wardrobe;
    private Func<Guid, bool>? _isOwnerLying;
    private double _fadeSeconds;

    /// <summary>Di chi è e com'è fatto.</summary>
    public CorpseLook Look { get; private set; } = null!;

    /// <summary>Ciò che porta, come lo dice il suo testo, nell'ordine in cui lo porta, ogni pila col suo grado (SNZ-272).</summary>
    public IReadOnlyList<ItemPile> Items => [.. Look.Items.Where(item => item is { Quantity: > 0 } && !string.IsNullOrEmpty(item.ItemId) && ItemGrades.Parse(item.Grade) is not null)
        .Select(item => new ItemPile(item.ItemInstanceId, new ItemId(item.ItemId), item.Quantity, ItemGrades.Parse(item.Grade)!.Value))];

    /// <summary>Le animazioni del personaggio a terra; <c>null</c> nel corpo di un nemico.</summary>
    public CharacterAnimator? Animator => GetNodeOrNull<CharacterAnimator>(CharacterAnimator.NodeName);

    /// <summary>Se è il corpo di un nemico (SNZ-214).</summary>
    public bool IsEnemy => Look.Species is not null;

    /// <summary>Il nome del morto: quello del personaggio, o quello della specie del nemico nella lingua di questo PC (SNZ-214).</summary>
    public string DeadName => Look.Species is { } species ? TranslationServer.Translate(ContentTextKeys.NameKey("species", species)).ToString() : Look.Name;

    /// <summary>Se sta sparendo, sfumando: il corpo di un nemico svuotato (SNZ-214).</summary>
    public bool IsFading => IsEnemy && Look.Items.Count == 0;

    /// <summary>L'aspetto del nemico a terra, nella posa di morte; <c>null</c> nel corpo di un personaggio.</summary>
    public AnimationPlayer? EnemyAnimation => GetNodeOrNull<AnimationPlayer>("Visual/Model/AnimationPlayer");

    /// <summary>
    /// Il corpo descritto da <paramref name="detail"/>, vestito da <paramref name="wardrobe"/>; <c>null</c> se il testo non si legge, o se
    /// è di un nemico che i dati di <paramref name="content"/> non hanno. <paramref name="isOwnerLying"/> dice se il morto, personaggio o
    /// nemico, è ancora lì a terra.
    /// </summary>
    public static Corpse? Create(string detail, Wardrobe? wardrobe, Func<Guid, bool> isOwnerLying, ContentDb? content)
    {
        if (LookOf(detail) is not { } look)
        {
            return null;
        }

        string? visual = null;
        if (look.Species is { } species)
        {
            if (content is null || !content.Species.TryGet(new SpeciesId(species), out var kind) || kind.StageOf(new StageId(look.Stage ?? string.Empty)) is not { } stage)
            {
                GD.PushError($"[Sanzen] corpo di un nemico che questo PC non conosce: {species}/{look.Stage}");
                return null;
            }

            visual = stage.Visual;
        }

        var corpse = GameScenes.Instantiate<Corpse>(Scene);
        (corpse.Look, corpse._wardrobe, corpse._isOwnerLying) = (look, wardrobe, isOwnerLying);
        if (visual is not null)
        {
            // Al posto del personaggio, l'aspetto del nemico.
            foreach (var part in new[] { "Body", CharacterAnimator.NodeName })
            {
                var node = corpse.GetNode(part);
                corpse.RemoveChild(node);
                node.Free();
            }

            var look3d = GameScenes.Instantiate<Node3D>($"res://scenes/visual/{visual}.tscn");
            look3d.Name = "Visual";
            corpse.AddChild(look3d);
            corpse._fadeSeconds = content!.Parameters.Enemies.FadeSeconds;
        }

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
        if (IsEnemy)
        {
            LieLikeTheEnemy();
        }
        else
        {
            var body = GetNode<ModularRig>("Body");
            _wardrobe?.Dress(body, Look.Appearance);
            _wardrobe?.Outfits.Wear(body, Look.CharacterClass);
            Animator!.LieDown();
        }

        Visible = !IsOwnerLying;
    }

    public override void _Process(double delta)
    {
        Visible = !IsOwnerLying;

        // Il nemico che muore non torna: da quando il corpo si vede, non c'è più niente da guardare.
        if (IsEnemy && Visible)
        {
            SetProcess(false);
        }
    }

    // SNZ-214: la fine della clip della morte, ferma, anche per le luci (Glow, o Lantern del boss, SNZ-40); svuotato, sfuma fino a sparire.
    private void LieLikeTheEnemy()
    {
        foreach (var player in new[] { EnemyAnimation, GetNodeOrNull<AnimationPlayer>("Visual/Glow") ?? GetNodeOrNull<AnimationPlayer>("Visual/Lantern") })
        {
            if (player?.HasAnimation(DeathClip) == true)
            {
                player.Play(DeathClip);
                player.Seek(player.CurrentAnimationLength, true);
                player.Pause();
            }
        }

        if (!IsFading)
        {
            return;
        }

        var pieces = FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>().ToList();
        if (pieces.Count == 0)
        {
            return;
        }

        var fade = CreateTween().SetParallel();
        foreach (var piece in pieces)
        {
            fade.TweenProperty(piece, GeometryInstance3D.PropertyName.Transparency.ToString(), 1f, _fadeSeconds);
        }
    }

    private bool IsOwnerLying => _isOwnerLying?.Invoke(Look.CharacterId) == true;
}
