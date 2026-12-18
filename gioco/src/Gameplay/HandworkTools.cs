using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Levels;
using Sanzen.Core.Models;
using Sanzen.Core.Rules.Crafting;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Gli attrezzi della Fucina che si muovono nel lavoro a mano (SNZ-334): per ogni pezzo d'arredo delle postazioni che ha una parte
/// (<see cref="HandworkPart"/>) la copia del luogo si nasconde e al suo posto se ne mette una in due mesh, il resto fermo e la parte che si
/// muove: il martello appoggiato sull'incudine non si vede (chi lavora ha il suo in mano), la mola gira mentre si affila, il mantice si
/// schiaccia a ogni pressione, l'acqua ondeggia quando il pezzo ci entra. Il fuoco della forgia cresce col calore e a ogni pressione del
/// mantice. Finito il lavoro (<see cref="Release"/>) le copie del luogo tornano come erano. A ogni fotogramma si cambiano solo trasformazioni:
/// niente si alloca. Le parti e le misure stanno in <c>handwork_tools.tscn</c>.
/// <para>SNZ-284, il Laboratorio: sulle postazioni vanno i modelli del lavoro (<see cref="HandworkProp"/>, di SNZ-285) al posto delle parti del
/// luogo che rimpiazzano (il pestello del mortaio, il brodo, le bolle e il mestolo del calderone, le bocce dell'alambicco): le erbe nei tre
/// stadi (<see cref="Herbs"/>), il liquido del colore dello stadio con le bolle e il vapore (<see cref="Brew"/>, <see cref="Liquid"/>), il
/// becco con le gocce torbide o limpide (<see cref="Drip"/>). Il colore cambia solo quando cambia lo stadio.</para>
/// </summary>
public partial class HandworkTools : Node3D
{
    /// <summary>La scena.</summary>
    public const string Scene = "res://scenes/gameplay/handwork_tools.tscn";

    /// <summary>Il nome del nodo nel luogo.</summary>
    public const string NodeName = "HandworkTools";

    private readonly List<Taken> _taken = [];
    private readonly List<(Node3D Node, Transform3D Still)> _fires = [];
    private readonly List<(PlacedPiece Placed, HandworkProp Prop, Node3D Node)> _props = [];
    private static readonly TintCache Tints = new();
    private int _herbs = -2;
    private int _boil = -2;
    private bool _stirring;
    private bool _brewing;
    private DistillDrops _drops = (DistillDrops)(-1);
    private Color? _liquid;
    private float _heat;
    private float _pumpLeft;
    private float _spinSpeed;
    private HandworkPose? _watched;
    private float _sinceGesture;

    /// <summary>Le parti che si muovono o si nascondono (<see cref="HandworkPart"/>), al più una per pezzo.</summary>
    [Export]
    public Godot.Collections.Array<Resource> Parts { get; set; } = [];

    /// <summary>I nodi del fuoco nella scena della forgia: crescono col calore e col mantice.</summary>
    [Export]
    public string[] FireNodes { get; set; } = [];

    /// <summary>Quanto cresce il fuoco al calore pieno (0,5: metà più grande).</summary>
    [Export]
    public float FireHeatGrow { get; set; }

    /// <summary>Quanto cresce ancora il fuoco a ogni pressione del mantice, che poi torna.</summary>
    [Export]
    public float FirePumpGrow { get; set; }

    /// <summary>In quanti secondi, più o meno, il fuoco segue il calore.</summary>
    [Export]
    public float FireSeconds { get; set; }

    /// <summary>Da fuori (chi guarda un altro che lavora): per quanti secondi dopo un gesto la postazione si muove ancora (la mola gira).</summary>
    [Export]
    public float WatchSeconds { get; set; }

    /// <summary>Da fuori il calore non si sa: quello che si mostra nella fusione, da 0 a 1.</summary>
    [Export]
    public float WatchHeat { get; set; }

    /// <summary>I modelli del lavoro sulle postazioni (<see cref="HandworkProp"/>), SNZ-284.</summary>
    [Export]
    public Godot.Collections.Array<Resource> Props { get; set; } = [];

    /// <summary>La scala dei modelli del lavoro rispetto ai pezzi d'arredo: quella del corpo.</summary>
    [Export]
    public float PropScale { get; set; } = 1f;

    /// <summary>Il marcatore del becco da cui cadono le gocce.</summary>
    [Export]
    public string DropSocket { get; set; } = string.Empty;

    /// <summary>Le clip dei modelli del Laboratorio: il gorgo del liquido, le bolle piano e forti, il vapore, le gocce.</summary>
    [Export]
    public string[] PropClips { get; set; } = [];

    /// <summary>Per le prove: i modelli del lavoro messi sulle postazioni, col loro compito.</summary>
    public IEnumerable<(HandworkPropRole Role, Node3D Node)> PropNodes
    {
        get
        {
            foreach (var (_, prop, node) in _props)
            {
                yield return (prop.Role, node);
            }
        }
    }

    /// <summary>Per le prove: il colore del liquido, se c'è.</summary>
    public Color? LiquidColor => _liquid;

    /// <summary>Per le prove: le copie messe al posto di quelle del luogo, col pezzo, la parte e il nodo che si muove (<c>null</c> se la parte si nasconde).</summary>
    public IEnumerable<(PlacedPiece Placed, HandworkPart Part, MeshInstance3D Still, Node3D? Moving)> Copies
    {
        get
        {
            foreach (var taken in _taken)
            {
                yield return (taken.Placed, taken.Part, taken.Rest, taken.Moving);
            }
        }
    }

    /// <summary>Per le prove: i nodi del fuoco presi dalla forgia.</summary>
    public IReadOnlyList<(Node3D Node, Transform3D Still)> Fires => _fires;

    /// <summary>Gli attrezzi nel luogo <paramref name="level"/> col nome <paramref name="name"/> (uno per chi lavora): quelli che ci sono già, o nuovi.</summary>
    public static HandworkTools Attach(LevelPlace level, string name = NodeName)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (level.GetNodeOrNull<HandworkTools>(name) is { } already)
        {
            return already;
        }

        var tools = GameScenes.Instantiate<HandworkTools>(Scene);
        tools.Name = name;
        level.AddChild(tools);
        return tools;
    }

    /// <summary>
    /// Il pezzo <paramref name="placed"/> del luogo <paramref name="level"/> è una postazione: se ha una parte, la sua copia si nasconde e al
    /// suo posto ne va una che si muove. Una volta sola per copia.
    /// </summary>
    public void Take(LevelPlace level, PlacedPiece placed)
    {
        ArgumentNullException.ThrowIfNull(level);
        AddProps(placed);
        if (PartOf(placed.Piece.Id.Value) is not { } part || _taken.Exists(taken => taken.Placed == placed) || PieceLook.Of(placed.Piece) is not { Mesh: { } mesh })
        {
            return;
        }

        PieceBlock? block = null;
        foreach (var each in level.Blocks())
        {
            if (each.Piece == placed.Piece && each.Show(placed, false))
            {
                block = each;
                break;
            }
        }

        if (block is null)
        {
            return;
        }

        var (rest, moving) = Split(mesh, part.Box);
        var root = new Node3D { Name = $"{placed.Piece.Id.Value}_lavoro", Transform = LevelPlace.TransformOf(placed) };
        AddChild(root);
        var restMesh = new MeshInstance3D { Name = "Rest", Mesh = rest, MaterialOverride = block.MaterialOverride, CastShadow = block.CastShadow };
        root.AddChild(restMesh);
        Node3D? pivot = null;
        if (part.Motion != HandworkPartMotion.Hide)
        {
            pivot = new Node3D { Name = "Moving", Position = part.Pivot };
            root.AddChild(pivot);
            pivot.AddChild(new MeshInstance3D { Name = "Mesh", Mesh = moving, Position = -part.Pivot, MaterialOverride = block.MaterialOverride, CastShadow = block.CastShadow });
        }

        _taken.Add(new Taken(placed, part, block, root, restMesh, pivot));
    }

    /// <summary>La forgia <paramref name="forge"/> (una scena, nel luogo): il suo fuoco seguirà il calore e il mantice.</summary>
    public void TakeFire(Node3D forge)
    {
        ArgumentNullException.ThrowIfNull(forge);
        foreach (var name in FireNodes)
        {
            if (forge.GetNodeOrNull<Node3D>(name) is { } fire && !_fires.Exists(one => one.Node == fire))
            {
                _fires.Add((fire, fire.Transform));
            }
        }
    }

    public override void _Ready() => SetProcess(false);

    /// <summary>
    /// Da fuori: un gesto di chi lavora, visto da questo PC (SNZ-275), nella posa <paramref name="pose"/>. Da lì gli attrezzi si muovono da
    /// soli, a ogni fotogramma, come per chi lavora: il mantice e il fuoco, l'acqua, la mola per <see cref="WatchSeconds"/>.
    /// </summary>
    public void Watch(HandworkPose pose, HandworkGesture gesture)
    {
        (_watched, _sinceGesture) = (pose, 0f);
        Brew(pose == HandworkPose.Stir, pose == HandworkPose.Stir, pose == HandworkPose.Stir ? 1 : 0);
        Herbs(pose == HandworkPose.Pestle && gesture != HandworkGesture.Pour ? 1 : -1);
        if (gesture == HandworkGesture.Bellows)
        {
            Pump();
        }
        else if (gesture == HandworkGesture.Dip)
        {
            Dip();
        }

        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        if (_watched is not { } pose)
        {
            SetProcess(false);
            return;
        }

        _sinceGesture += (float)delta;
        Work(pose, _sinceGesture < WatchSeconds, pose is HandworkPose.Bellows or HandworkPose.Pour ? WatchHeat : 0f, (float)delta);
    }

    /// <summary>Una pressione del mantice: il mantice si schiaccia e il fuoco si alza.</summary>
    public void Pump()
    {
        foreach (var taken in _taken)
        {
            if (taken.Part.Motion == HandworkPartMotion.Pump)
            {
                taken.Time = 0f;
            }
        }

        _pumpLeft = 1f;
    }

    /// <summary>Il pezzo entra nell'acqua: l'acqua ondeggia.</summary>
    public void Dip()
    {
        foreach (var taken in _taken)
        {
            if (taken.Part.Motion == HandworkPartMotion.Ripple)
            {
                taken.Time = 0f;
            }
        }
    }

    /// <summary>
    /// Un fotogramma di <paramref name="delta"/> secondi nella posa <paramref name="pose"/>: la mola gira se si affila
    /// (<paramref name="working"/>), il fuoco segue il calore <paramref name="heat"/> (da 0 a 1).
    /// </summary>
    public void Work(HandworkPose pose, bool working, float heat, float delta)
    {
        var grinding = working && pose == HandworkPose.Grind;
        var fireShare = FireSeconds > 0f ? 1f - Mathf.Exp(-delta / FireSeconds) : 1f;
        _heat = Mathf.Lerp(_heat, pose is HandworkPose.Bellows or HandworkPose.Pour ? Mathf.Clamp(heat, 0f, 1f) : 0f, fireShare);
        _pumpLeft = Mathf.Max(0f, _pumpLeft - (delta / Mathf.Max(0.01f, FireSeconds)));
        var grow = 1f + (FireHeatGrow * _heat) + (FirePumpGrow * Mathf.Sin(Mathf.Pi * _pumpLeft));
        foreach (var (node, rest) in _fires)
        {
            node.Transform = new Transform3D(rest.Basis.Scaled(Vector3.One * grow), rest.Origin);
        }

        foreach (var taken in _taken)
        {
            if (taken.Moving is not { } moving)
            {
                continue;
            }

            var part = taken.Part;
            taken.Time += delta;
            switch (part.Motion)
            {
                case HandworkPartMotion.Spin:
                    var share = part.Seconds > 0f ? 1f - Mathf.Exp(-delta / part.Seconds) : 1f;
                    _spinSpeed = Mathf.Lerp(_spinSpeed, grinding ? part.Amount : 0f, share);
                    taken.Angle = Mathf.Wrap(taken.Angle + (_spinSpeed * delta), 0f, 360f);
                    moving.Basis = new Basis(part.Axis.Normalized(), Mathf.DegToRad(taken.Angle));
                    break;
                case HandworkPartMotion.Pump:
                    var squash = taken.Time < part.Seconds ? Mathf.Sin(Mathf.Pi * taken.Time / part.Seconds) * part.Amount : 0f;
                    moving.Basis = Basis.FromScale(Vector3.One - (part.Axis.Abs() * squash));
                    break;
                case HandworkPartMotion.Ripple:
                    var wave = part.Period > 0f ? Mathf.Sin(Mathf.Tau * taken.Time / part.Period) * Mathf.Exp(-taken.Time / Mathf.Max(0.01f, part.Seconds)) : 0f;
                    moving.Position = part.Pivot + (part.Axis * (part.Amount * wave));
                    break;
            }
        }
    }

    /// <summary>Il lavoro è finito: le copie del luogo tornano, il fuoco come prima.</summary>
    public void Release()
    {
        foreach (var taken in _taken)
        {
            if (IsInstanceValid(taken.Block))
            {
                taken.Block.Show(taken.Placed, true);
            }

            taken.Root.QueueFree();
        }

        _taken.Clear();
        foreach (var (node, rest) in _fires)
        {
            if (IsInstanceValid(node))
            {
                node.Transform = rest;
            }
        }

        _fires.Clear();
        foreach (var (_, _, node) in _props)
        {
            if (IsInstanceValid(node))
            {
                node.QueueFree();
            }
        }

        _props.Clear();
        (_herbs, _boil, _stirring, _brewing, _drops, _liquid) = (-2, -2, false, false, (DistillDrops)(-1), null);
        (_heat, _pumpLeft, _spinSpeed, _watched) = (0f, 0f, 0f, null);
        SetProcess(false);
    }

    public override void _ExitTree()
    {
        if (_taken.Count > 0 || _fires.Count > 0)
        {
            Release();
        }
    }

    /// <summary>Le erbe nel mortaio allo stadio <paramref name="stage"/> (0 foglie, 1 poltiglia, 2 polvere); con −1 il mortaio è vuoto.</summary>
    public void Herbs(int stage)
    {
        if (stage == _herbs)
        {
            return;
        }

        _herbs = stage;
        foreach (var (_, prop, node) in _props)
        {
            if (prop.Role is HandworkPropRole.Leaves or HandworkPropRole.Mash or HandworkPropRole.Powder)
            {
                node.Visible = (int)prop.Role == stage;
            }
        }
    }

    /// <summary>
    /// Il calderone: con <paramref name="brewing"/> il liquido c'è e il vapore sale, gira se <paramref name="stirring"/>; le bolle secondo il
    /// calore (<paramref name="boil"/>: 0 niente, 1 piano, 2 forti). Senza, il calderone resta com'è nel luogo, senza il suo brodo.
    /// </summary>
    public void Brew(bool brewing, bool stirring, int boil)
    {
        if (brewing == _brewing && stirring == _stirring && boil == _boil)
        {
            return;
        }

        (_brewing, _stirring, _boil) = (brewing, stirring, boil);
        foreach (var (_, prop, node) in _props)
        {
            switch (prop.Role)
            {
                case HandworkPropRole.Liquid:
                    Play(node, brewing && stirring ? Clip(0) : null);
                    break;
                case HandworkPropRole.Bubbles:
                    node.Visible = brewing && boil > 0;
                    Play(node, brewing && boil > 0 ? Clip(boil >= 2 ? 2 : 1) : null);
                    break;
                case HandworkPropRole.Steam:
                    node.Visible = brewing;
                    Play(node, brewing ? Clip(3) : null);
                    break;
            }
        }
    }

    /// <summary>
    /// Il colore del liquido del calderone, delle bolle e delle gocce limpide, <c>#rrggbb</c>: quello dello stadio, sui quattro toni «tinta»
    /// (<see cref="BrewTint"/>). I materiali tinti si fanno una volta per colore.
    /// </summary>
    public void Liquid(string color)
    {
        var shown = Color.FromHtml(color);
        if (_liquid == shown)
        {
            return;
        }

        _liquid = shown;
        var tint = ModelTint.Read(color, BrewTint.Of(color)).Value;
        foreach (var (_, prop, node) in _props)
        {
            if (prop.Role is HandworkPropRole.Liquid or HandworkPropRole.Bubbles or HandworkPropRole.ClearDrops)
            {
                Tint(node, tint);
            }
        }
    }

    /// <summary>Le superfici di <paramref name="node"/> e dei suoi figli coi toni «tinta» cambiati da <paramref name="tint"/>.</summary>
    public static void Tint(Node node, ModelTint tint)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(tint);
        foreach (var child in node.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            if (child is not MeshInstance3D { Mesh: { } mesh } instance)
            {
                continue;
            }

            for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                if (mesh.SurfaceGetMaterial(surface) is StandardMaterial3D { AlbedoTexture: not null } source)
                {
                    instance.SetSurfaceOverrideMaterial(surface, Tints.Get(source, tint));
                }
            }
        }
    }

    /// <summary>Le gocce dell'alambicco: torbide nella testa e nella coda, limpide nel cuore, nessuna fuori dalla distillazione.</summary>
    public void Drip(DistillDrops drops)
    {
        if (drops == _drops)
        {
            return;
        }

        _drops = drops;
        foreach (var (_, prop, node) in _props)
        {
            var shown = prop.Role switch
            {
                HandworkPropRole.TurbidDrops => drops is DistillDrops.Head or DistillDrops.Tail,
                HandworkPropRole.ClearDrops => drops == DistillDrops.Heart,
                _ => (bool?)null,
            };
            if (shown is { } visible)
            {
                node.Visible = visible;
                Play(node, visible ? Clip(4) : null);
            }
        }
    }

    // I modelli del lavoro sul pezzo, una volta per copia, nascosti (il becco no: c'è per tutto il lavoro).
    private void AddProps(PlacedPiece placed)
    {
        if (_props.Exists(one => one.Placed == placed))
        {
            return;
        }

        Node3D? root = null;
        Node3D? spout = null;
        foreach (var resource in Props)
        {
            if (resource is not HandworkProp { Model: { } model } prop || prop.Piece != placed.Piece.Id.Value)
            {
                continue;
            }

            root ??= new Node3D { Name = $"{placed.Piece.Id.Value}_modelli", Transform = LevelPlace.TransformOf(placed) };
            if (root.GetParent() is null)
            {
                AddChild(root);
            }

            var node = model.Instantiate<Node3D>();
            var drop = prop.Role is HandworkPropRole.TurbidDrops or HandworkPropRole.ClearDrops;
            if (drop && spout?.FindChild(DropSocket, true, false) is Node3D socket)
            {
                socket.AddChild(node);
            }
            else
            {
                node.Position = prop.Position;
                node.Scale = Vector3.One * PropScale;
                root.AddChild(node);
            }

            node.Visible = prop.Role is HandworkPropRole.Spout or HandworkPropRole.Liquid;
            spout = prop.Role == HandworkPropRole.Spout ? node : spout;
            _props.Add((placed, prop, node));
        }
    }

    private string? Clip(int index) => index < PropClips.Length ? PropClips[index] : null;

    private static void Play(Node3D node, string? clip)
    {
        if (node.GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is not { } player)
        {
            return;
        }

        if (clip is null)
        {
            player.Stop();
        }
        else if (player.CurrentAnimation != clip && player.HasAnimation(clip))
        {
            player.Play(clip);
        }
    }

    private HandworkPart? PartOf(string piece)
    {
        foreach (var resource in Parts)
        {
            if (resource is HandworkPart part && part.Piece == piece)
            {
                return part;
            }
        }

        return null;
    }

    // La mesh del pezzo in due: i triangoli coi tre vertici dentro box (la parte) e gli altri (il resto). I vertici restano quelli di prima,
    // cambiano solo gli indici.
    private static (ArrayMesh Still, ArrayMesh Moving) Split(Mesh mesh, Aabb box)
    {
        var (rest, part) = (new ArrayMesh(), new ArrayMesh());
        for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
        {
            var arrays = mesh.SurfaceGetArrays(surface);
            var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if (indices.Length == 0)
            {
                indices = new int[vertices.Length];
                for (var index = 0; index < indices.Length; index++)
                {
                    indices[index] = index;
                }
            }

            var (inside, outside) = (new List<int>(), new List<int>());
            for (var corner = 0; corner + 2 < indices.Length; corner += 3)
            {
                var into = box.HasPoint(vertices[indices[corner]]) && box.HasPoint(vertices[indices[corner + 1]]) && box.HasPoint(vertices[indices[corner + 2]]) ? inside : outside;
                into.Add(indices[corner]);
                into.Add(indices[corner + 1]);
                into.Add(indices[corner + 2]);
            }

            AddSurface(rest, arrays, outside, mesh.SurfaceGetMaterial(surface));
            AddSurface(part, arrays, inside, mesh.SurfaceGetMaterial(surface));
        }

        return (rest, part);
    }

    private static void AddSurface(ArrayMesh to, Godot.Collections.Array arrays, List<int> indices, Material? material)
    {
        if (indices.Count == 0)
        {
            return;
        }

        var copy = arrays.Duplicate();
        copy[(int)Mesh.ArrayType.Index] = indices.ToArray();
        to.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, copy);
        if (material is not null)
        {
            to.SurfaceSetMaterial(to.GetSurfaceCount() - 1, material);
        }
    }

    private sealed class Taken(PlacedPiece placed, HandworkPart part, PieceBlock block, Node3D root, MeshInstance3D rest, Node3D? moving)
    {
        public PlacedPiece Placed { get; } = placed;

        public HandworkPart Part { get; } = part;

        public PieceBlock Block { get; } = block;

        public Node3D Root { get; } = root;

        public MeshInstance3D Rest { get; } = rest;

        public Node3D? Moving { get; } = moving;

        public float Time { get; set; } = 1000f;

        public float Angle { get; set; }
    }
}
