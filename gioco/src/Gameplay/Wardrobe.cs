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

    /// <summary>Dove si monta il modulo della faccia (SNZ-147).</summary>
    public const string FaceSocket = "socket_bocca";

    private const string HairScene = "res://scenes/gameplay/hair_motion.tscn";
    private const string BodyScene = "res://scenes/visual/base_body.tscn";
    private const string ModelFolder = "res://asset/modelli/";

    // Mentre il corpo sfuma il motore ordina i pezzi per distanza, che qui è la stessa: prima la pelle, poi da dentro a fuori.
    private const float SortingStep = 0.01f;
    private static readonly WearablePart[] InnerToOuter = [WearablePart.Hair, WearablePart.Beard, WearablePart.Shoes, WearablePart.Bottom, WearablePart.Top];

    private readonly Dictionary<string, Garment> _garments = [];
    private readonly Dictionary<DyeId, ModelTint> _tints = [];
    private readonly Dictionary<EyesId, FacePoses> _faces = [];

    // SNZ-352: i corpi che giocano in un luogo, con la loro classe; FollowPlaces dà o toglie i pezzi secondo dove sono.
    private readonly Dictionary<ModularRig, string?> _placed = [];
    private readonly List<ModularRig> _gone = [];

    public Wardrobe(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Content = content;
        Outfits = new ClassOutfits(content);
        Pieces = new WornPieces(content);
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

        foreach (var eyes in content.Eyes.All)
        {
            var path = $"{ModelFolder}{eyes.Model}.bbmodel";
            if (!ResourceLoader.Exists(path) || FacePoses.Read(GameScenes.Load(path)) is not { } poses)
            {
                GD.PushError($"[facce] {path} non c'è o non ha le pose: {eyes.Id} non si vede");
                continue;
            }

            _faces.Add(eyes.Id, poses);
            foreach (var pose in poses.Missing(content))
            {
                GD.PushError($"[facce] {path} non ha la posa {pose}, che i dati chiedono");
            }
        }
    }

    public ContentDb Content { get; }

    /// <summary>I pezzi delle classi (SNZ-5), sopra i vestiti.</summary>
    public ClassOutfits Outfits { get; }

    /// <summary>I pezzi di ciò che si indossa (SNZ-209), sopra i vestiti, accanto a quelli delle classi.</summary>
    public WornPieces Pieces { get; }

    /// <summary>I materiali tinti di tutti i personaggi.</summary>
    public TintCache Tints { get; } = new();

    /// <summary>
    /// Se in un punto del mondo un personaggio ha addosso la sua classe (SNZ-352, <c>PlaceUse.UsesClassKit</c>): nel dungeon e nei luoghi di prova
    /// sì, in città, negli edifici e al campo base no. La mette la scena che gioca; senza, la classe si porta ovunque, come prima.
    /// </summary>
    public Func<Vector3, bool>? ClassKitAt { get; set; }

    /// <summary>
    /// Dà a <paramref name="body"/>, un personaggio che gioca in un luogo, i pezzi di <paramref name="characterClass"/> se lì la classe vale
    /// (<see cref="ClassKitAt"/>), e nessuno se no (SNZ-352, la persona 19/12/2026: fuori dal dungeon niente armi); da qui in poi
    /// <see cref="FollowPlaces"/> li dà e li toglie quando il personaggio passa da un luogo all'altro. Si può richiamare a ogni annuncio.
    /// </summary>
    public void WearInPlace(ModularRig body, string? characterClass)
    {
        ArgumentNullException.ThrowIfNull(body);
        _placed[body] = characterClass;
        WearHere(body, characterClass);
    }

    /// <summary>
    /// A ogni passo (SNZ-352): chi è entrato nel dungeon prende i pezzi della sua classe, e chi ne è uscito li lascia, con l'aspetto dell'arma
    /// che indossa (SNZ-392). Se nessuno ha cambiato luogo non fa niente; i corpi liberati si dimenticano.
    /// </summary>
    public void FollowPlaces()
    {
        foreach (var (body, characterClass) in _placed)
        {
            if (!GodotObject.IsInstanceValid(body))
            {
                _gone.Add(body);
            }
            else if (body.IsInsideTree())
            {
                WearHere(body, characterClass);
            }
        }

        foreach (var body in _gone)
        {
            _placed.Remove(body);
        }

        _gone.Clear();
    }

    private void WearHere(ModularRig body, string? characterClass)
    {
        // Dove sta il personaggio, non il corpo che si vede: in terza persona la camera lo fa seguire un fotogramma dopo, e dopo un
        // passaggio (il portale, SNZ-350) resterebbe ancora nel luogo di prima (SNZ-350).
        // Fuori dall'albero (un avatar appena fatto, SpawnAvatar) la posizione non si legge: la classe resta, come prima.
        var worn = body.IsInsideTree() && ClassKitAt is { } kitAt && !kitAt((body.GetParent() as Node3D ?? body).GlobalPosition) ? null : characterClass;
        var before = body.Outfit;
        Outfits.Wear(body, worn);
        if (body.Outfit != before)
        {
            // L'arma indossata dà di nuovo il suo aspetto a quella della classe: i pezzi si rimettono quando la classe cambia.
            Pieces.Show(body, body.WornItems);
        }
    }

    /// <summary>
    /// I materiali tinti delle facce (SNZ-147). Non si preparano tutti: pelle, capelli, occhi e forma insieme sono centinaia, e uno è
    /// una texture di 64 × 64 che si fa vestendo il personaggio.
    /// </summary>
    public TintCache FaceMaterials { get; } = new();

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

        // La scena di chi muove i capelli si legge qui, e se ha un difetto lo dice all'avvio.
        GameScenes.Instantiate<HairMotion>(HairScene).Free();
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

        if (body.Look is not { } before || (before.Skin, before.HairDye, before.Eyes, before.EyesDye) != (look.Skin, look.HairDye, look.Eyes, look.EyesDye))
        {
            GiveFace(body, look);
        }

        body.Look = look;
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        var hangs = Wear(skeleton, WearablePart.Hair, look.Hair, look.HairDye);
        hangs |= Wear(skeleton, WearablePart.Beard, look.Beard, look.HairDye, GarmentOf(look.Hair));
        Wear(skeleton, WearablePart.Top, look.Top, look.TopDye);
        Wear(skeleton, WearablePart.Bottom, look.Bottom, look.BottomDye);
        Wear(skeleton, WearablePart.Shoes, look.Shoes, look.ShoesDye);
        if (hangs)
        {
            LetHang(body, skeleton, [.. GarmentOf(look.Hair)?.Hair ?? [], .. GarmentOf(look.Beard)?.Hair ?? []]);
        }
    }

    /// <summary>
    /// Monta su <paramref name="body"/> la faccia di <paramref name="look"/>, coi suoi colori. Un corpo senza <see cref="FaceSocket"/> o
    /// senza <see cref="CharacterFace"/> resta com'è: i mercanti e i goblin non l'hanno ancora.
    /// </summary>
    public void GiveFace(ModularRig body, CharacterAppearance look)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(look);
        if (CharacterFace.Of(body) is not { } face || !_faces.TryGetValue(look.Eyes, out var poses))
        {
            return;
        }

        var tint = ModelTint.Read(look.Eyes.Value, FaceTints.Of(Content, look)).Value;
        if (body.Mount(FaceSocket, poses.Module, material => FaceMaterials.Get(material, tint)) is not null || body.Mounted(FaceSocket) is not { } module)
        {
            return;
        }

        // Mentre il corpo sfuma si disegna dopo la pelle e prima dei capelli.
        module.GetNode<MeshInstance3D>("Skeleton3D/Mesh").SortingOffset = SortingStep / 2f;
        face.Wear(module, poses, Content);
    }

    /// <summary>Vero se il modello di <paramref name="id"/> ha ossa sue, che cadono (<see cref="HairMotion"/>).</summary>
    public bool Hangs(WearableId id) => GarmentOf(id) is { Hair.Count: > 0 };

    /// <summary>La mesh della parte <paramref name="part"/> addosso a <paramref name="body"/>, o <c>null</c> se non ha niente.</summary>
    public static MeshInstance3D? Worn(Node3D body, WearablePart part) =>
        body.GetNodeOrNull<MeshInstance3D>($"Model/Skeleton3D/{NodePrefix}{part}");

    private Garment? GarmentOf(WearableId id) => Content.Wearables.TryGet(id, out var wearable) && wearable.Model is { } model ? _garments.GetValueOrDefault(model) : null;

    // Vero se il modello è cambiato. Con «like» prende il materiale di quell'altro pezzo: la barba quello dei capelli (§7.4), se no sarebbe un
    // materiale in più a personaggio; le loro texture hanno uguale la parte che la barba usa.
    private bool Wear(Skeleton3D skeleton, WearablePart part, WearableId id, DyeId dye, Garment? like = null)
    {
        var name = $"{NodePrefix}{part}";
        var worn = skeleton.GetNodeOrNull<MeshInstance3D>(name);
        if (GarmentOf(id) is not { } garment)
        {
            if (worn is not null)
            {
                skeleton.RemoveChild(worn);
                worn.QueueFree();
            }

            return worn is not null;
        }

        if (worn is null)
        {
            worn = new MeshInstance3D { Name = name, SortingOffset = SortingStep * (1 + Array.IndexOf(InnerToOuter, part)) };
            skeleton.AddChild(worn);
            worn.Skeleton = new NodePath("..");
        }

        var isNew = worn.Mesh != garment.Mesh;
        worn.Mesh = garment.Mesh;
        worn.Skin = garment.Skin;
        for (var surface = 0; surface < garment.Materials.Count; surface++)
        {
            if ((like ?? garment).Materials.ElementAtOrDefault(surface) is { } material)
            {
                worn.SetSurfaceOverrideMaterial(surface, Tints.Get(material, _tints[dye]));
            }
        }

        return isNew;
    }

    // Le ossa dei capelli, e di una barba lunga, si aggiungono allo scheletro di chi li porta, quando li mette: il corpo base resta con le sue 15, e ogni
    // capigliatura ha quelle che le servono. Uno scheletro non perde ossa: chi si cambia i capelli riusa quelle con lo stesso nome.
    private void LetHang(ModularRig body, Skeleton3D skeleton, IReadOnlyList<HairBone> hair)
    {
        var motion = skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName);
        if (motion is null && hair.Count == 0)
        {
            return;
        }

        var bones = new Dictionary<int, float>(hair.Count);
        foreach (var (name, parent, rest, thickness) in hair)
        {
            var bone = skeleton.FindBone(name);
            if (bone < 0)
            {
                bone = skeleton.AddBone(name);
            }

            skeleton.SetBoneParent(bone, skeleton.FindBone(parent));
            skeleton.SetBoneRest(bone, rest);
            skeleton.ResetBonePose(bone);
            bones.Add(bone, thickness);
        }

        if (motion is null)
        {
            motion = GameScenes.Instantiate<HairMotion>(HairScene);
            motion.Name = HairMotion.NodeName;
            skeleton.AddChild(motion);
        }

        motion.Wear(skeleton, bones, (float)Content.Parameters.Face.VisibleDistance);
        motion.LeanOn(body.Outfit?.HairSupports, body.Outfit is not { IsDrawn: true });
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

            var hair = Enumerable.Range(0, skeleton.GetBoneCount()).Where(bone => skeleton.GetBoneName(bone).StartsWith(HairMotion.BonePrefix, StringComparison.Ordinal))
                .Select(bone => new HairBone(skeleton.GetBoneName(bone), skeleton.GetBoneName(skeleton.GetBoneParent(bone)), skeleton.GetBoneRest(bone), Thickness(source.Mesh, bone, skeleton.GetBoneGlobalRest(bone).Origin, skeleton.GetBoneName(bone).StartsWith(HairMotion.BeardPrefix, StringComparison.Ordinal) ? -1f : 1f)));
            garment = new Garment(source.Mesh, skin, [.. hair], [.. Enumerable.Range(0, source.Mesh.GetSurfaceCount()).Select(index => source.Mesh.SurfaceGetMaterial(index) as StandardMaterial3D)]);
        }

        scene.Free();
        return garment;
    }

    // Quanto sporgono dal perno dell'osso, verso il corpo, le facce che lo guardano (davanti per i capelli, dietro per una barba, con facing −1).
    private static float Thickness(Mesh mesh, int bone, Vector3 pivot, float facing)
    {
        var most = 0f;
        for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
        {
            using var arrays = mesh.SurfaceGetArrays(surface);
            var (vertices, normals, bones) = (arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array(), arrays[(int)Mesh.ArrayType.Normal].AsVector3Array(), arrays[(int)Mesh.ArrayType.Bones].AsInt32Array());
            for (var corner = 0; corner < vertices.Length; corner++)
            {
                if (bones[corner * 4] == bone && normals[corner].Z * facing < -0.7f)
                {
                    most = Mathf.Max(most, (vertices[corner] - pivot).Dot(normals[corner]));
                }
            }
        }

        return most;
    }

    private sealed record HairBone(string Name, string Parent, Transform3D Rest, float Thickness);

    private sealed record Garment(Mesh Mesh, Skin Skin, IReadOnlyList<HairBone> Hair, IReadOnlyList<StandardMaterial3D?> Materials);
}
