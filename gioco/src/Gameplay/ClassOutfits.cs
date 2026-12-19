using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Models;

namespace Sanzen.Gameplay;

/// <summary>
/// Mette addosso ai personaggi i pezzi della loro classe (SNZ-5, ARCHITETTURA §7.4 «Le classi addosso»): l'armatura, la faretra, le armi.
/// Quali sono lo dice la scena <c>visual</c> della classe in <c>classi.json</c>: i suoi <see cref="ModularRig.Modules"/>, e ciò che tiene nei
/// <see cref="BoneAttachment3D"/> sotto <c>Model/Skeleton3D</c>. Un'arma ha il suo posto in mano e, in un altro
/// <see cref="BoneAttachment3D"/>, uno <see cref="StowedPlace"/> col suo nome: lì sta riposta (§7.4 «Le armi riposte»). Ciò che non ha un marcatore,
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
    internal const float ShapeSortingOffset = 0.06f;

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

            var draw = new WeaponDrawing(definition.ShowsWeapon, null, (float)content.Parameters.Combat.DrawSeconds, (float)content.Parameters.Combat.DrawGripShare, (float)content.Parameters.Combat.DrawClearShare);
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
                var stowed = held.Stowed!.Value;
                weapons.Add(new WornWeapon(piece, places[held.Mount], held.Place, places[stowed.Mount], stowed.Place, PathOf(held, stowed), held.Scene));
            }
        }

        GeometryInstance3D[] shapes = [.. pieces.SelectMany(piece => piece.FindChildren("*", nameof(GeometryInstance3D), true, false)).Cast<GeometryInstance3D>()];
        foreach (var shape in shapes)
        {
            shape.SortingOffset = ShapeSortingOffset;
        }

        body.Outfit = new WornOutfit(id, [.. outfit.Modules.Select(module => module.Socket)], mounts, weapons, new List<GeometryInstance3D>(shapes), outfit.Draw with { StrikesWithWeapon = outfit.Draw.StrikesWithWeapon && weapons.Count > 0 }, outfit.Supports);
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
        var (mounts, pieces, markers) = (new List<Mount>(), new List<(string Name, Mount Mount, PackedScene Scene, Transform3D Place)>(), new Dictionary<string, Stowing>());
        foreach (var attachment in skeleton.GetChildren().OfType<BoneAttachment3D>().Where(node => node.Owner == rig))
        {
            var hanging = attachment.GetChildren().OfType<HangingPiece>().FirstOrDefault();
            var mount = new Mount(attachment.BoneName, hanging is null ? null : (hanging.Transform, hanging.Tip));
            mounts.Add(mount);
            foreach (var child in ((Node?)hanging ?? attachment).GetChildren().OfType<Node3D>())
            {
                if (!string.IsNullOrEmpty(child.SceneFilePath))
                {
                    pieces.Add((child.Name, mount, GameScenes.Load(child.SceneFilePath), child.Transform));
                }
                else if (child is StowedPlace stowed)
                {
                    markers.Add(child.Name, new Stowing(mount, stowed.Transform, stowed.Way, stowed.LeanTo));
                }
            }
        }

        foreach (var piece in pieces.Where(piece => piece.Mount.Bone.StartsWith("hand_", StringComparison.Ordinal) && !markers.ContainsKey(piece.Name)))
        {
            GD.PushError($"[classi] {path}: {piece.Name} è un'arma e non dice dove sta riposta: manca il suo StowedPlace, e resta sempre in mano");
        }

        return (mounts, [.. pieces.Select(piece => new Held(piece.Mount, piece.Scene, piece.Place, markers.TryGetValue(piece.Name, out var stowed) ? stowed : null))]);
    }

    // I suoi due posti e la strada, come li vuole chi anima il corpo.
    private static CarriedWeapon PathOf(Held held, Stowing stowed)
    {
        var hanger = stowed.Mount.Hanging?.Place ?? Transform3D.Identity;
        var lean = stowed.LeanTo.IsZeroApprox() ? Quaternion.Identity : new Quaternion(Vector3.Back, (hanger.Basis.Inverse() * stowed.LeanTo).Normalized());
        return new CarriedWeapon(
            held.Mount.Bone, ToPose(held.Place), stowed.Mount.Bone, ToPose(hanger), ToPose(stowed.Place), new(stowed.Way.X, stowed.Way.Y, stowed.Way.Z), new(lean.X, lean.Y, lean.Z, lean.W));
    }

    private static ModelPose ToPose(Transform3D place)
    {
        var turn = place.Basis.GetRotationQuaternion();
        return new ModelPose(new(turn.X, turn.Y, turn.Z, turn.W), new(place.Origin.X, place.Origin.Y, place.Origin.Z));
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

    private sealed record Held(Mount Mount, PackedScene Scene, Transform3D Place, Stowing? Stowed);

    private readonly record struct Stowing(Mount Mount, Transform3D Place, Vector3 Way, Vector3 LeanTo);
}

/// <summary>Come una classe estrae la sua arma.</summary>
/// <param name="StrikesWithWeapon">Se i suoi colpi sono fatti con l'arma: allora il colpo è quello con l'arma, mai un pugno.</param>
/// <param name="Gesture">Il gesto (<see cref="ModularRig.DrawGesture"/>).</param>
/// <param name="Seconds">Quanto dura.</param>
/// <param name="GripShare">A che punto la mano è sull'arma.</param>
/// <param name="ClearShare">A che punto l'arma è uscita dal suo posto.</param>
public sealed record WeaponDrawing(bool StrikesWithWeapon, string? Gesture, float Seconds, float GripShare, float ClearShare);

/// <summary>
/// Un'arma addosso a un personaggio, coi suoi due posti e la strada dall'uno all'altro; <paramref name="Look"/> è la scena con cui la classe la
/// porta, quella che torna quando l'arma indossata non ne dice un'altra (SNZ-392, <see cref="ShowLook"/>).
/// </summary>
public sealed record WornWeapon(Node3D Piece, Node3D Hand, Transform3D InHand, Node3D Stow, Transform3D Stowed, CarriedWeapon Path, PackedScene Look)
{
    // Il primo aspetto è quello della classe: l'arma nasce dalla sua scena.
    private PackedScene? _shown;

    /// <summary>
    /// Dà all'arma l'aspetto di <paramref name="look"/> (SNZ-392: il <c>held</c> dell'arma indossata, o <see cref="Look"/>): i figli di
    /// <see cref="Piece"/> lasciano il posto a quelli della scena, coi loro nomi, e il nodo resta lo stesso, dov'è. Dice le forme tolte e
    /// quelle nuove; se l'aspetto è già quello non fa niente e le dà vuote.
    /// </summary>
    public (IReadOnlyList<GeometryInstance3D> Gone, IReadOnlyList<GeometryInstance3D> Come) ShowLook(PackedScene look)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (look == (_shown ?? Look))
        {
            return ([], []);
        }

        var gone = Piece.FindChildren("*", nameof(GeometryInstance3D), true, false).Cast<GeometryInstance3D>().ToList();
        foreach (var child in Piece.GetChildren())
        {
            Piece.RemoveChild(child);
            child.QueueFree();
        }

        var fresh = look.Instantiate<Node3D>();
        foreach (var child in fresh.GetChildren())
        {
            fresh.RemoveChild(child);
            Piece.AddChild(child);
        }

        fresh.Free();
        _shown = look;
        return (gone, [.. Piece.FindChildren("*", nameof(GeometryInstance3D), true, false).Cast<GeometryInstance3D>()]);
    }

    /// <summary>Vero se riposta sta sul busto, dove cadono i capelli.</summary>
    public bool IsOnTheBack { get; } = Path.StowBone == "torso";

    /// <summary>Vero se adesso non sta né al suo posto né in mano: ci sta andando.</summary>
    public bool IsTravelling { get; private set; }

    /// <summary>Se adesso la porta la mano.</summary>
    public bool IsOnHand => Piece.GetParent() == Hand;

    /// <summary>La mette su un nodo o sull'altro, dove sta rispetto a lui. A ogni fotogramma si può: se è già lì non fa niente.</summary>
    public void Put(bool isOnHand, Transform3D place)
    {
        var parent = isOnHand ? Hand : Stow;
        if (Piece.GetParent() != parent)
        {
            Piece.GetParent().RemoveChild(Piece);
            parent.AddChild(Piece);
            Piece.Transform = place;
        }
        else if (IsTravelling || !Piece.Transform.IsEqualApprox(place))
        {
            Piece.Transform = place;
        }

        IsTravelling = !place.IsEqualApprox(isOnHand ? InHand : Stowed);
    }
}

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
    /// <summary>Vero se le armi della schiena le portano le mani, falso se sono riposte: le altre possono essere uscite prima.</summary>
    public bool IsDrawn { get; private set; }

    /// <summary>Toglie da <see cref="Shapes"/> le forme <paramref name="gone"/> e ci mette <paramref name="come"/> (SNZ-392: l'arma ha cambiato aspetto).</summary>
    public void Reshape(IReadOnlyList<GeometryInstance3D> gone, IReadOnlyList<GeometryInstance3D> come)
    {
        ArgumentNullException.ThrowIfNull(gone);
        ArgumentNullException.ThrowIfNull(come);
        if (Shapes is List<GeometryInstance3D> shapes)
        {
            shapes.RemoveAll(shape => gone.Contains(shape));
            foreach (var shape in come)
            {
                shape.SortingOffset = ClassOutfits.ShapeSortingOffset;
                shapes.Add(shape);
            }
        }
    }

    /// <summary>Vero mentre un'arma va da un posto all'altro.</summary>
    public bool IsTravelling
    {
        get
        {
            for (var index = 0; index < Weapons.Count; index++)
            {
                if (Weapons[index].IsTravelling)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Mette tutte le armi in mano, o tutte al loro posto, senza gesto; i capelli di <paramref name="skeleton"/> si appoggiano a quelle riposte.</summary>
    public void Show(Skeleton3D skeleton, bool isDrawn)
    {
        for (var index = 0; index < Weapons.Count; index++)
        {
            Weapons[index].Put(isDrawn, isDrawn ? Weapons[index].InHand : Weapons[index].Stowed);
        }

        Lean(skeleton, isDrawn);
    }

    /// <summary>Mette ogni arma dove la porta il corpo adesso, anche a metà strada, e gira verso la mano ciò a cui è appesa. Si chiama a ogni fotogramma, con le ossa già in posa.</summary>
    public void Show(Skeleton3D skeleton, CharacterMotion motion)
    {
        ArgumentNullException.ThrowIfNull(motion);
        var isDrawn = IsDrawn;
        for (var index = 0; index < Weapons.Count && index < motion.WeaponCount; index++)
        {
            var weapon = Weapons[index];
            var (isOnHand, local, lean) = motion.WeaponAt(index);
            weapon.Put(isOnHand, new Transform3D(new Basis(new Quaternion(local.Rotation.X, local.Rotation.Y, local.Rotation.Z, local.Rotation.W)), new Vector3(local.Position.X, local.Position.Y, local.Position.Z)));
            if (weapon.Stow is HangingPiece hanger)
            {
                hanger.Lean = new Quaternion(lean.X, lean.Y, lean.Z, lean.W);
            }

            isDrawn = weapon.IsOnTheBack ? isOnHand : isDrawn;
        }

        Lean(skeleton, isDrawn);
    }

    private void Lean(Skeleton3D skeleton, bool isDrawn)
    {
        if (isDrawn != IsDrawn)
        {
            IsDrawn = isDrawn;
            skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.LeanOnStowed(!isDrawn);
        }
    }
}
