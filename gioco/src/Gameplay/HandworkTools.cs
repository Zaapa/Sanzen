using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Levels;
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
/// </summary>
public partial class HandworkTools : Node3D
{
    /// <summary>La scena.</summary>
    public const string Scene = "res://scenes/gameplay/handwork_tools.tscn";

    /// <summary>Il nome del nodo nel luogo.</summary>
    public const string NodeName = "HandworkTools";

    private readonly List<Taken> _taken = [];
    private readonly List<(Node3D Node, Transform3D Still)> _fires = [];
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
