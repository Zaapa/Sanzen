using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Gameplay;

/// <summary>
/// Mette addosso ai personaggi i pezzi della loro classe (SNZ-5, ARCHITETTURA §7.4 «Le classi addosso»): l'armatura, la faretra,
/// l'arma in mano. Quali sono lo dice la scena <c>visual</c> della classe in <c>classi.json</c>: i suoi
/// <see cref="ModularRig.Modules"/>, e ciò che tiene nei <see cref="BoneAttachment3D"/> sotto <c>Model/Skeleton3D</c>, che si vede
/// solo se la classe ha <c>showsWeapon</c>. Si aprono tutte all'avvio: mentre si gioca non si carica niente. I vestiti sono di
/// <see cref="Wardrobe"/>, e restano sotto.
/// </summary>
public sealed class ClassOutfits
{
    /// <summary>L'inizio del nome del nodo che tiene l'arma, sotto <c>Model/Skeleton3D</c>.</summary>
    public const string HandPrefix = "ClassHand";

    /// <summary>
    /// Il nodo della scena di una classe con le forme a cui i capelli lunghi si appoggiano (SNZ-153), una per pezzo che sporge. Ognuna dice
    /// il suo osso in <c>bone_name</c> e dove ci sta sopra nella sua trasformata, come in <c>hair_motion.tscn</c>.
    /// </summary>
    public const string HairSupports = "HairSupports";

    // Mentre il corpo sfuma i pezzi si disegnano dopo i vestiti, che arrivano a 0,04 (Wardrobe).
    private const float SortingOffset = 0.05f;

    private readonly Dictionary<ClassId, Outfit> _outfits = [];

    public ClassOutfits(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        foreach (var definition in content.Classes.All)
        {
            if (definition.Visual is not { } visual)
            {
                continue;
            }

            if (Load($"res://scenes/visual/{visual}.tscn", definition.ShowsWeapon) is { } outfit)
            {
                _outfits.Add(definition.Id, outfit);
            }
            else
            {
                GD.PushError($"[classi] la scena {visual}.tscn di {definition.Id} non c'è o non è un personaggio a moduli: i suoi pezzi non si vedono");
            }
        }
    }

    /// <summary>Le classi che hanno qualcosa da mettere addosso.</summary>
    public IReadOnlyCollection<ClassId> Classes => _outfits.Keys;

    /// <summary>
    /// Dà a <paramref name="body"/> i pezzi di <paramref name="characterClass"/> al posto di quelli che ha. Una classe che non c'è, anche
    /// arrivata dalla rete, non ne dà nessuno. Se li ha già non fa niente: si può richiamare a ogni annuncio.
    /// </summary>
    public void Wear(ModularRig body, string? characterClass)
    {
        ArgumentNullException.ThrowIfNull(body);
        var id = new ClassId(characterClass ?? string.Empty);
        var outfit = _outfits.GetValueOrDefault(id);
        if (body.Outfit?.Class == (outfit is null ? null : id))
        {
            return;
        }

        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        TakeOff(body, skeleton);
        if (outfit is null)
        {
            return;
        }

        var pieces = new List<Node3D>();
        foreach (var (socket, module) in outfit.Modules)
        {
            // Coi colori suoi: la tinta della pelle non c'entra.
            if (body.Mount(socket, module, material => material) is { } error)
            {
                GD.PushError($"[classi] {id}: {error}");
            }
            else
            {
                pieces.Add(body.Mounted(socket)!);
            }
        }

        var hands = new List<BoneAttachment3D>();
        foreach (var held in outfit.Held)
        {
            var hand = new BoneAttachment3D { Name = $"{HandPrefix}{hands.Count}", BoneName = held.Bone };
            var weapon = held.Scene.Instantiate<Node3D>();
            weapon.Transform = held.Place;
            hand.AddChild(weapon);
            skeleton.AddChild(hand);
            hands.Add(hand);
            pieces.Add(weapon);
        }

        GeometryInstance3D[] shapes = [.. pieces.SelectMany(piece => piece.FindChildren("*", nameof(GeometryInstance3D), true, false)).Cast<GeometryInstance3D>()];
        foreach (var shape in shapes)
        {
            shape.SortingOffset = SortingOffset;
        }

        body.Outfit = new WornOutfit(id, [.. outfit.Modules.Select(module => module.Socket)], hands, shapes, outfit.Supports);
        skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.LeanOn(outfit.Supports);
    }

    private static void TakeOff(ModularRig body, Skeleton3D skeleton)
    {
        if (body.Outfit is not { } worn)
        {
            return;
        }

        foreach (var socket in worn.Sockets)
        {
            body.Mount(socket, null);
        }

        foreach (var hand in worn.Hands)
        {
            skeleton.RemoveChild(hand);
            hand.QueueFree();
        }

        body.Outfit = null;
        skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.LeanOn(null);
    }

    private static Outfit? Load(string path, bool showsWeapon)
    {
        if (!ResourceLoader.Exists(path))
        {
            return null;
        }

        var scene = GameScenes.Instantiate<Node3D>(path);
        Outfit? outfit = null;
        if (scene is ModularRig rig && rig.GetNodeOrNull<Skeleton3D>("Model/Skeleton3D") is { } skeleton)
        {
            outfit = new Outfit(
                [.. rig.Modules.Select(module => (module.Key, module.Value))],
                showsWeapon ? [.. skeleton.GetChildren().OfType<BoneAttachment3D>().SelectMany(HeldIn)] : [],
                SupportsIn(rig, skeleton, path));
        }

        scene.Free();
        return outfit;
    }

    // I socket del corpo sono anche loro sotto un BoneAttachment3D, ma non sono scene: si prendono solo quelle.
    private static IEnumerable<Held> HeldIn(BoneAttachment3D hand) =>
        hand.GetChildren().OfType<Node3D>().Where(held => !string.IsNullOrEmpty(held.SceneFilePath))
            .Select(held => new Held(hand.BoneName, GD.Load<PackedScene>(held.SceneFilePath), held.Transform));

    // Le forme restano impacchettate: ogni personaggio coi capelli lunghi ne ha una copia sua.
    private static PackedScene? SupportsIn(ModularRig rig, Skeleton3D skeleton, string path)
    {
        if (rig.GetNodeOrNull(HairSupports) is not { } supports)
        {
            return null;
        }

        foreach (var shape in supports.GetChildren())
        {
            shape.Owner = supports;
            if (shape is not SpringBoneCollision3D { Transform: var onBone } collision || skeleton.FindBone(collision.BoneName) < 0 || onBone.IsEqualApprox(Transform3D.Identity))
            {
                GD.PushError($"[classi] {path}: {HairSupports}/{shape.Name} non è una forma d'appoggio, o non dice il suo osso e dove ci sta sopra");
            }
        }

        var packed = new PackedScene();
        packed.Pack(supports);
        return packed;
    }

    private sealed record Outfit(IReadOnlyList<(string Socket, PackedScene Module)> Modules, IReadOnlyList<Held> Held, PackedScene? Supports);

    private sealed record Held(string Bone, PackedScene Scene, Transform3D Place);
}

/// <summary>I pezzi della classe che un personaggio ha addosso; li mette <see cref="ClassOutfits"/>.</summary>
/// <param name="Class">La classe.</param>
/// <param name="Sockets">I socket occupati.</param>
/// <param name="Hands">I nodi che tengono l'arma in mano; nessuno se non la tiene.</param>
/// <param name="Shapes">Tutto ciò che si disegna.</param>
/// <param name="HairSupports">Le forme a cui si appoggiano i capelli lunghi (<see cref="ClassOutfits.HairSupports"/>), o <c>null</c>.</param>
public sealed record WornOutfit(ClassId Class, IReadOnlyList<string> Sockets, IReadOnlyList<BoneAttachment3D> Hands, IReadOnlyList<GeometryInstance3D> Shapes, PackedScene? HairSupports = null)
{
    /// <summary>Vero se ha un'arma in mano: allora il colpo è quello con l'arma, mai un pugno.</summary>
    public bool HoldsWeapon => Hands.Count > 0;
}
