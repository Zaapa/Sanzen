using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Models;

namespace Sanzen.Gameplay;

/// <summary>
/// Veste i personaggi (SNZ-121, ARCHITETTURA §7.4): dà al corpo base la tinta della pelle e gli mette addosso i modelli di
/// <c>vestiti.json</c>, tinti. Un vestito è una mesh in più sullo scheletro del corpo, legata alle ossa per nome: segue ogni
/// animazione, e sfuma col corpo. Uno solo per tutto il gioco, perché i personaggi dividano le texture tinte;
/// <see cref="Prepare"/> le fa tutte all'avvio, e mentre si gioca non si crea niente. Un aspetto che non si può portare
/// diventa quello di partenza.
/// </summary>
public sealed class Wardrobe
{
    /// <summary>Il nome del nodo di ogni vestito sotto <c>Model/Skeleton3D</c>, seguito dalla sua parte.</summary>
    public const string NodePrefix = "Wearable";

    private const string BodyScene = "res://scenes/visual/base_body.tscn";
    private const string ModelFolder = "res://asset/modelli/";

    // Mentre il corpo sfuma il motore ordina i pezzi per distanza, che qui è la stessa: prima la pelle, poi da dentro a fuori.
    private const float SortingStep = 0.01f;
    private static readonly WearablePart[] InnerToOuter = [WearablePart.Hair, WearablePart.Shoes, WearablePart.Bottom, WearablePart.Top];

    private readonly Dictionary<string, Garment> _garments = [];
    private readonly Dictionary<DyeId, ModelTint> _tints = [];

    public Wardrobe(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Content = content;
        foreach (var dye in content.Dyes.All)
        {
            _tints.Add(dye.Id, ModelTint.Read(dye.Id.Value, dye.Colors).Value);
        }

        foreach (var model in content.Wearables.All.Select(wearable => wearable.Model).OfType<string>().Distinct())
        {
            if (Load(model) is { } garment)
            {
                _garments.Add(model, garment);
            }
            else
            {
                GD.PushError($"[vestiti] {ModelFolder}{model}.bbmodel non c'è o non ha lo scheletro del corpo base: non si vede addosso a nessuno");
            }
        }
    }

    public ContentDb Content { get; }

    /// <summary>I materiali tinti di tutti i personaggi.</summary>
    public TintCache Tints { get; } = new();

    /// <summary>Tinge ogni vestito e il corpo in tutti i modi che i dati offrono: da qui in poi vestire non crea texture.</summary>
    public void Prepare()
    {
        foreach (var wearable in Content.Wearables.All)
        {
            if (wearable.Model is { } model && _garments.TryGetValue(model, out var garment))
            {
                foreach (var dye in Appearances.Of(Content, wearable.DyeUse))
                {
                    foreach (var material in garment.Materials.OfType<StandardMaterial3D>())
                    {
                        Tints.Get(material, _tints[dye.Id]);
                    }
                }
            }
        }

        var body = GameScenes.Instantiate<ModularRig>(BodyScene);
        var starting = Appearances.Starting(Content);
        foreach (var skin in Appearances.Of(Content, DyeUse.Skin))
        {
            Dress(body, starting with { Skin = skin.Id });
        }

        body.Free();
    }

    /// <summary>
    /// Dà a <paramref name="body"/> l'aspetto <paramref name="appearance"/>, o quello di partenza se non c'è o non si può
    /// portare. Se ce l'ha già non fa niente: si può richiamare a ogni annuncio.
    /// </summary>
    public void Dress(ModularRig body, CharacterAppearance? appearance)
    {
        ArgumentNullException.ThrowIfNull(body);
        var look = Appearances.OrStarting(Content, appearance);
        if (body.Look == look)
        {
            return;
        }

        if (body.Look?.Skin != look.Skin && Content.Dyes.TryGet(look.Skin, out var skin))
        {
            body.Tints = Tints;
            body.Tint = [];
            foreach (var (from, to) in skin.Colors)
            {
                body.Tint[from] = to;
            }

            foreach (var error in body.Assemble())
            {
                GD.PushError($"[vestiti] {error}");
            }
        }

        body.Look = look;
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        Wear(skeleton, WearablePart.Hair, look.Hair, look.HairDye);
        Wear(skeleton, WearablePart.Top, look.Top, look.TopDye);
        Wear(skeleton, WearablePart.Bottom, look.Bottom, look.BottomDye);
        Wear(skeleton, WearablePart.Shoes, look.Shoes, look.ShoesDye);
    }

    /// <summary>La mesh della parte <paramref name="part"/> addosso a <paramref name="body"/>, o <c>null</c> se non ha niente.</summary>
    public static MeshInstance3D? Worn(Node3D body, WearablePart part) =>
        body.GetNodeOrNull<MeshInstance3D>($"Model/Skeleton3D/{NodePrefix}{part}");

    private void Wear(Skeleton3D skeleton, WearablePart part, WearableId id, DyeId dye)
    {
        var name = $"{NodePrefix}{part}";
        var worn = skeleton.GetNodeOrNull<MeshInstance3D>(name);
        if (!Content.Wearables.TryGet(id, out var wearable) || wearable.Model is not { } model || !_garments.TryGetValue(model, out var garment))
        {
            if (worn is not null)
            {
                skeleton.RemoveChild(worn);
                worn.QueueFree();
            }

            return;
        }

        if (worn is null)
        {
            worn = new MeshInstance3D { Name = name, SortingOffset = SortingStep * (1 + Array.IndexOf(InnerToOuter, part)) };
            skeleton.AddChild(worn);
            worn.Skeleton = new NodePath("..");
        }

        worn.Mesh = garment.Mesh;
        worn.Skin = garment.Skin;
        for (var surface = 0; surface < garment.Materials.Count; surface++)
        {
            if (garment.Materials[surface] is { } material)
            {
                worn.SetSurfaceOverrideMaterial(surface, Tints.Get(material, _tints[dye]));
            }
        }
    }

    // Il modello ha le ossa del corpo base, ma non per forza nello stesso ordine: si legano per nome.
    private static Garment? Load(string model)
    {
        var path = $"{ModelFolder}{model}.bbmodel";
        if (!ResourceLoader.Exists(path))
        {
            return null;
        }

        var scene = GameScenes.Instantiate<Node3D>(path);
        Garment? garment = null;
        if (scene.GetNodeOrNull<Skeleton3D>("Skeleton3D") is { } skeleton && skeleton.GetNodeOrNull<MeshInstance3D>("Mesh") is { Skin: { } bound } source)
        {
            var skin = new Skin();
            for (var bind = 0; bind < bound.GetBindCount(); bind++)
            {
                skin.AddNamedBind(skeleton.GetBoneName(bound.GetBindBone(bind)), bound.GetBindPose(bind));
            }

            garment = new Garment(source.Mesh, skin, [.. Enumerable.Range(0, source.Mesh.GetSurfaceCount()).Select(index => source.Mesh.SurfaceGetMaterial(index) as StandardMaterial3D)]);
        }

        scene.Free();
        return garment;
    }

    private sealed record Garment(Mesh Mesh, Skin Skin, IReadOnlyList<StandardMaterial3D?> Materials);
}
