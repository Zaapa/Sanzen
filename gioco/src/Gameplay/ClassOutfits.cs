using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Gameplay;

/// <summary>
/// Mette addosso ai personaggi i pezzi della loro classe (SNZ-5, ARCHITETTURA §7.4 «Le classi addosso»): l'armatura, la faretra, le armi.
/// Quali sono lo dice la scena <c>visual</c> della classe in <c>classi.json</c>: i suoi <see cref="ModularRig.Modules"/>, e ciò che tiene nei
/// <see cref="BoneAttachment3D"/> sotto <c>Model/Skeleton3D</c>. Un'arma ha il suo posto in mano e, in un altro
/// <see cref="BoneAttachment3D"/>, un <see cref="Marker3D"/> col suo nome: lì sta riposta (§7.4 «Le armi riposte»). Ciò che non ha un marcatore,
/// come il fodero, sta sempre dov'è. Si aprono tutte all'avvio: mentre si gioca non si carica niente. I vestiti sono di
/// <see cref="Wardrobe"/>, e restano sotto.
/// </summary>
public sealed class ClassOutfits
{
    /// <summary>L'inizio del nome dei nodi che tengono armi e pezzi sulle ossa, sotto <c>Model/Skeleton3D</c>.</summary>
    public const string MountPrefix = "ClassMount";

    /// <summary>
    /// Il nodo della scena di una classe con le forme a cui i capelli lunghi si appoggiano (SNZ-153), una per pezzo che sporge. Ognuna dice
    /// il suo osso in <c>bone_name</c> e dove ci sta sopra nella sua trasformata, come in <c>hair_motion.tscn</c>.
    /// </summary>
    public const string HairSupports = "HairSupports";

    /// <summary>Sotto <see cref="HairSupports"/>, quelle delle armi riposte: valgono solo finché sono lì.</summary>
    public const string StowedSupports = "Stowed";

    // Mentre il corpo sfuma i pezzi si disegnano dopo i vestiti, che arrivano a 0,05 (Wardrobe).
    private const float SortingOffset = 0.06f;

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

            var draw = new WeaponDrawing(definition.ShowsWeapon, null, (float)content.Parameters.Combat.DrawSeconds, (float)content.Parameters.Combat.DrawGripShare);
            if (Load($"res://scenes/visual/{visual}.tscn", draw) is { } outfit)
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

        var mounts = new List<BoneAttachment3D>();
        var places = new Dictionary<Mount, Node3D>();
        foreach (var mount in outfit.Mounts)
        {
            var attachment = new BoneAttachment3D { Name = $"{MountPrefix}{mounts.Count}", BoneName = mount.Bone };
            places.Add(mount, attachment);
            if (mount.Hanging is var (place, tip))
            {
                var hanging = new HangingPiece { Place = place, Tip = tip };
                attachment.AddChild(hanging);
                places[mount] = hanging;
            }

            skeleton.AddChild(attachment);
            mounts.Add(attachment);
        }

        // Ogni arma è una sola, e sta in un posto o nell'altro: si comincia con tutte riposte.
        var weapons = new List<WornWeapon>();
        foreach (var held in outfit.Held)
        {
            var piece = held.Scene.Instantiate<Node3D>();
            var isStowed = held.Stowed is not null;
            piece.Transform = held.Stowed?.Place ?? held.Place;
            places[held.Stowed?.Mount ?? held.Mount].AddChild(piece);
            pieces.Add(piece);
            if (isStowed)
            {
                weapons.Add(new WornWeapon(piece, places[held.Mount], held.Place, places[held.Stowed!.Value.Mount], held.Stowed.Value.Place));
            }
        }

        GeometryInstance3D[] shapes = [.. pieces.SelectMany(piece => piece.FindChildren("*", nameof(GeometryInstance3D), true, false)).Cast<GeometryInstance3D>()];
        foreach (var shape in shapes)
        {
            shape.SortingOffset = SortingOffset;
        }

        body.Outfit = new WornOutfit(id, [.. outfit.Modules.Select(module => module.Socket)], mounts, weapons, shapes, outfit.Draw with { StrikesWithWeapon = outfit.Draw.StrikesWithWeapon && weapons.Count > 0 }, outfit.Supports);
        skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.LeanOn(outfit.Supports, isStowed: true);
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

        foreach (var mount in worn.Mounts)
        {
            skeleton.RemoveChild(mount);
            mount.QueueFree();
        }

        body.Outfit = null;
        skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.LeanOn(null, isStowed: true);
    }

    private static Outfit? Load(string path, WeaponDrawing draw)
    {
        if (!ResourceLoader.Exists(path))
        {
            return null;
        }

        var scene = GameScenes.Instantiate<Node3D>(path);
        Outfit? outfit = null;
        if (scene is ModularRig rig && rig.GetNodeOrNull<Skeleton3D>("Model/Skeleton3D") is { } skeleton)
        {
            var (mounts, held) = HeldIn(rig, skeleton, path);
            outfit = new Outfit([.. rig.Modules.Select(module => (module.Key, module.Value))], mounts, held, SupportsIn(rig, skeleton, path), draw with { Gesture = rig.DrawGesture });
        }

        scene.Free();
        return outfit;
    }

    // I socket del corpo sono anche loro sotto un BoneAttachment3D, ma sono del modello: qui contano i nodi che ha messo la scena della classe.
    private static (List<Mount> Mounts, List<Held> Held) HeldIn(ModularRig rig, Skeleton3D skeleton, string path)
    {
        var (mounts, pieces, markers) = (new List<Mount>(), new List<(string Name, Mount Mount, PackedScene Scene, Transform3D Place)>(), new Dictionary<string, (Mount Mount, Transform3D Place)>());
        foreach (var attachment in skeleton.GetChildren().OfType<BoneAttachment3D>().Where(node => node.Owner == rig))
        {
            var hanging = attachment.GetChildren().OfType<HangingPiece>().FirstOrDefault();
            var mount = new Mount(attachment.BoneName, hanging is null ? null : (hanging.Transform, hanging.Tip));
            mounts.Add(mount);
            foreach (var child in ((Node?)hanging ?? attachment).GetChildren().OfType<Node3D>())
            {
                if (!string.IsNullOrEmpty(child.SceneFilePath))
                {
                    pieces.Add((child.Name, mount, GD.Load<PackedScene>(child.SceneFilePath), child.Transform));
                }
                else if (child is Marker3D)
                {
                    markers.Add(child.Name, (mount, child.Transform));
                }
            }
        }

        foreach (var piece in pieces.Where(piece => piece.Mount.Bone.StartsWith("hand_", StringComparison.Ordinal) && !markers.ContainsKey(piece.Name)))
        {
            GD.PushError($"[classi] {path}: {piece.Name} è un'arma e non dice dove sta riposta: manca il suo Marker3D, e resta sempre in mano");
        }

        return (mounts, [.. pieces.Select(piece => new Held(piece.Mount, piece.Scene, piece.Place, markers.TryGetValue(piece.Name, out var stowed) ? stowed : null))]);
    }

    // Le forme restano impacchettate: ogni personaggio coi capelli lunghi ne ha una copia sua.
    private static PackedScene? SupportsIn(ModularRig rig, Skeleton3D skeleton, string path)
    {
        if (rig.GetNodeOrNull(HairSupports) is not { } supports)
        {
            return null;
        }

        var stowed = supports.GetNodeOrNull(StowedSupports);
        if (stowed is not null)
        {
            stowed.Owner = supports;
        }

        foreach (var shape in supports.GetChildren().Concat(stowed?.GetChildren() ?? []).Where(shape => shape != stowed))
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

    private sealed record Outfit(IReadOnlyList<(string Socket, PackedScene Module)> Modules, IReadOnlyList<Mount> Mounts, IReadOnlyList<Held> Held, PackedScene? Supports, WeaponDrawing Draw);

    // Un punto su un osso; se il pezzo pende, dove e fin dove arriva la punta. Due con lo stesso osso restano due.
    private sealed class Mount(string bone, (Transform3D Place, Vector3 Tip)? hanging)
    {
        public string Bone { get; } = bone;

        public (Transform3D Place, Vector3 Tip)? Hanging { get; } = hanging;
    }

    private sealed record Held(Mount Mount, PackedScene Scene, Transform3D Place, (Mount Mount, Transform3D Place)? Stowed);
}

/// <summary>Come una classe estrae la sua arma.</summary>
/// <param name="StrikesWithWeapon">Se i suoi colpi sono fatti con l'arma: allora il colpo è quello con l'arma, mai un pugno.</param>
/// <param name="Gesture">Il gesto (<see cref="ModularRig.DrawGesture"/>).</param>
/// <param name="Seconds">Quanto dura.</param>
/// <param name="GripShare">A che punto la mano è sull'arma.</param>
public sealed record WeaponDrawing(bool StrikesWithWeapon, string? Gesture, float Seconds, float GripShare);

/// <summary>Un'arma addosso a un personaggio, coi suoi due posti.</summary>
public sealed record WornWeapon(Node3D Piece, Node3D Hand, Transform3D InHand, Node3D Stow, Transform3D Stowed);

/// <summary>I pezzi della classe che un personaggio ha addosso; li mette <see cref="ClassOutfits"/>.</summary>
/// <param name="Class">La classe.</param>
/// <param name="Sockets">I socket occupati.</param>
/// <param name="Mounts">I nodi sulle ossa che tengono le armi e i pezzi senza socket.</param>
/// <param name="Weapons">Le armi, che passano dal loro posto alla mano.</param>
/// <param name="Shapes">Tutto ciò che si disegna.</param>
/// <param name="Draw">Come le estrae.</param>
/// <param name="HairSupports">Le forme a cui si appoggiano i capelli lunghi (<see cref="ClassOutfits.HairSupports"/>), o <c>null</c>.</param>
public sealed record WornOutfit(
    ClassId Class, IReadOnlyList<string> Sockets, IReadOnlyList<BoneAttachment3D> Mounts, IReadOnlyList<WornWeapon> Weapons, IReadOnlyList<GeometryInstance3D> Shapes, WeaponDrawing Draw, PackedScene? HairSupports = null)
{
    /// <summary>Vero se le armi sono in mano, falso se sono riposte: mai un po' e un po'.</summary>
    public bool IsDrawn { get; private set; }

    /// <summary>Mette tutte le armi in mano, o tutte al loro posto; i capelli di <paramref name="skeleton"/> si appoggiano a quelle riposte. Se ci sono già non fa niente: si può chiamare a ogni fotogramma.</summary>
    public void Show(Skeleton3D skeleton, bool isDrawn)
    {
        if (isDrawn == IsDrawn)
        {
            return;
        }

        IsDrawn = isDrawn;
        foreach (var (piece, hand, inHand, stow, stowed) in Weapons)
        {
            piece.GetParent().RemoveChild(piece);
            (isDrawn ? hand : stow).AddChild(piece);
            piece.Transform = isDrawn ? inHand : stowed;
        }

        skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.LeanOnStowed(!isDrawn);
    }
}
