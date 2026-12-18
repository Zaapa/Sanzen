using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Levels;

namespace Sanzen.World;

/// <summary>
/// Un luogo costruito dal suo <c>.livello</c> (ARCHITETTURA §7.5, SNZ-108), coi posti che gli dà Sanzen.Core
/// (<see cref="LevelPlan"/>): i pezzi a blocchi (<see cref="PieceBlock"/>), quelli con le particelle uno per uno, le luci e un
/// corpo fermo per ogni combinazione di strati. Non decide niente: due PC con gli stessi file hanno le stesse collisioni.
/// </summary>
public partial class LevelPlace : Node3D
{
    /// <summary>Il lato di un blocco, in celle: la misura con cui è scelto sta in ARCHITETTURA §7.5.</summary>
    public const int BlockSide = 16;

    /// <summary>
    /// Il lato dei blocchi nel dungeon (SNZ-263), per i pezzi senza <c>visibleTo</c>: lì si è fra muri e il piano composto ha centinaia di blocchi
    /// da 16 celle, quasi vuoti, nella distanza visibile; più copie per blocco sono meno chiamate. Un pezzo con la sua distanza resta a blocchi da
    /// <see cref="BlockSide"/>, perché la distanza si misura dal mezzo del blocco.
    /// </summary>
    public const int DungeonBlockSide = 64;

    // Oltre questa distanza la luce di un edificio si spegne, e prima la sua ombra: in città le luci sono tante (§7.6). Fa eccezione
    // un pezzo con la sua distanza (visibleTo): la lampada della serra, che si guarda da fuori, e quelle che si vedono solo da vicino.
    private const float BuildingLightEnd = 14f;
    private const float FadeLength = 4f;

    private const uint BodiesLayer = 1;
    private const uint CameraLayer = 2;

    /// <summary>Lo strato <c>salto</c> di project.godot: ciò che non si vede e ferma solo il personaggio, dove saltando non si deve salire (SNZ-118).</summary>
    public const uint GuardsLayer = 4;

    private readonly List<(OmniLight3D Light, float Energy)> _openings = [];
    private readonly Dictionary<Node3D, int> _zoned = [];
    private readonly Dictionary<PlacedPiece, Node3D> _scenes = [];
    private IReadOnlySet<int>? _shown;

    public LevelPlan Plan { get; private init; } = null!;

    /// <summary>Le zone di un piano del dungeon (SNZ-266), o <c>null</c> se il luogo si disegna tutto.</summary>
    public FloorSight? Sight { get; private init; }

    /// <summary>I blocchi e le copie a scena di ogni zona di <see cref="Sight"/>: le luci e i corpi non ne hanno.</summary>
    public IReadOnlyDictionary<Node3D, int> Zoned => _zoned;

    /// <summary>Quanto ci ha messo a nascere, in millisecondi.</summary>
    public double BuildMilliseconds { get; private set; }

    /// <summary>Le luci che entrano da un'apertura (SNZ-24), con la loro forza a mezzogiorno: le accende e le spegne <see cref="DayLight"/>.</summary>
    public IReadOnlyList<(OmniLight3D Light, float Energy)> Openings => _openings;

    /// <param name="plan">Il luogo pronto da costruire.</param>
    /// <param name="sight">In un piano del dungeon, le sue zone (SNZ-266): i pezzi si raggruppano per zona, e <see cref="ShowZones"/> mostra solo quelle che si vedono.</param>
    public static LevelPlace Build(LevelPlan plan, FloorSight? sight = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var watch = Stopwatch.StartNew();
        var place = new LevelPlace { Name = plan.Level.Name, Plan = plan, Sight = sight };
        try
        {
            place.AddPieces();
            place.AddBodies();
            foreach (var light in plan.Lights)
            {
                place.AddLight(new OmniLight3D { LightEnergy = light.Light.Energy }, new Vector3(light.X, light.Y, light.Z), light.Light, Colors.White, light.InBuilding);
            }
        }
        catch
        {
            place.Free();
            throw;
        }

        place.BuildMilliseconds = watch.Elapsed.TotalMilliseconds;
        GD.Print($"[livelli] {plan.Level.Name}: {plan.Pieces.Count} pezzi in {place.Blocks().Count()} blocchi, {plan.Boxes.Count + plan.Guards.Count + plan.Ramps.Count} scatole, costruito in {place.BuildMilliseconds:0.0} ms");
        return place;
    }

    /// <summary>La scena dell'ambiente di un luogo: <c>WorldEnvironment</c> e, all'aperto, <c>Sun</c>.</summary>
    public static string SurroundingsScene(string name) => $"res://scenes/world/ambienti/{name}.tscn";

    /// <summary>La copia <paramref name="placed"/> di un pezzo fatto da una scena (non in un blocco), o <c>null</c> (SNZ-334: il fuoco della forgia).</summary>
    public Node3D? SceneOf(PlacedPiece placed) => _scenes.TryGetValue(placed, out var node) && IsInstanceValid(node) ? node : null;

    public IEnumerable<PieceBlock> Blocks() => GetChildren().OfType<PieceBlock>();

    /// <summary>
    /// Mostra i pezzi delle zone <paramref name="zones"/> e nasconde quelli delle altre (SNZ-266). Solo grafica, di questo PC: i corpi e le luci
    /// restano. Senza <see cref="Sight"/> non fa niente.
    /// </summary>
    public void ShowZones(IReadOnlySet<int> zones)
    {
        ArgumentNullException.ThrowIfNull(zones);
        if (Sight is null || (_shown is not null && _shown.SetEquals(zones)))
        {
            return;
        }

        _shown = zones;
        foreach (var (node, zone) in _zoned)
        {
            node.Visible = zones.Contains(zone);
        }
    }

    /// <summary>Dove sta la copia di un pezzo, nel luogo.</summary>
    public static Transform3D TransformOf(PlacedPiece placed) =>
        new(new Basis(Vector3.Up, Mathf.DegToRad(placed.Degrees)).Scaled(Vector3.One * placed.Scale), new Vector3(placed.X, placed.Y, placed.Z));

    private void AddPieces()
    {
        var dungeon = Plan.Level.Kind.IsDungeonRoom();
        foreach (var group in Plan.Pieces.Select(placed => (Placed: placed, Zone: ZoneOf(placed))).GroupBy(one => (one.Placed.Piece, one.Zone, X: Block(one, dungeon, one.Placed.X), Z: Block(one, dungeon, one.Placed.Z)), one => one.Placed))
        {
            if (PieceLook.Of(group.Key.Piece) is not { } look)
            {
                // Solo la luce: quella di più lampade insieme.
                AddLightsOf(group);
                continue;
            }

            if (look.Mesh is null)
            {
                foreach (var placed in group)
                {
                    InZone(AddScene(look, placed), group.Key.Zone);
                }

                continue;
            }

            var block = PieceBlock.Create(look, group.Key.Piece, [.. group]);
            block.Name = group.Key.Zone is { } zone ? $"{group.Key.Piece.Id.Value}_z{zone}_{group.Key.X}_{group.Key.Z}" : $"{group.Key.Piece.Id.Value}_{group.Key.X}_{group.Key.Z}";
            AddChild(block);
            InZone(block, group.Key.Zone);
            AddLightsOf(group);
        }
    }

    private void AddLightsOf(IEnumerable<PlacedPiece> copies)
    {
        foreach (var placed in copies.Where(placed => placed.Light is not null))
        {
            AddLightOf(placed, null);
        }
    }

    // La zona di una copia: quella del mezzo della sua mesh, che di un pezzo girato sullo spigolo della sua stanza sta dentro la stanza; se il
    // mezzo è fuori da ogni zona, quella a mezza cella dal suo posto; se no nessuna, e la copia si vede sempre.
    private int? ZoneOf(PlacedPiece placed)
    {
        if (Sight is not { } sight)
        {
            return null;
        }

        var middle = PieceLook.Of(placed.Piece)?.Mesh is { } mesh ? TransformOf(placed) * mesh.GetAabb().GetCenter() : new Vector3(placed.X, placed.Y, placed.Z);
        return sight.ZoneAt(middle.X, middle.Z) ?? sight.ZoneNear(placed.X, placed.Z);
    }

    private void InZone(Node3D node, int? zone)
    {
        if (zone is { } id)
        {
            _zoned[node] = id;
        }
    }

    private static int SideOf(bool dungeon, PieceDef piece) => dungeon && piece.VisibleTo is null ? DungeonBlockSide : BlockSide;

    // Il blocco di una copia lungo un asse. In una zona di un piano (SNZ-266) i pezzi senza visibleTo stanno tutti in un blocco: la zona è già il
    // pezzo che si mostra o si nasconde, ed è più piccola di un blocco del dungeon.
    private static int Block((PlacedPiece Placed, int? Zone) one, bool dungeon, float at) =>
        one.Zone is not null && one.Placed.Piece.VisibleTo is null ? 0 : Mathf.FloorToInt(at / SideOf(dungeon, one.Placed.Piece));

    private Node3D AddScene(PieceLook look, PlacedPiece placed)
    {
        var piece = GameScenes.Instantiate<Node3D>(look.Scene);
        piece.Transform = TransformOf(placed);
        AddChild(piece, true);
        _scenes[placed] = piece;
        LimitSight(piece, placed.Piece);
        if (placed.Light is not null)
        {
            AddLightOf(placed, piece.GetNode<MeshInstance3D>("Mesh"));
        }

        return piece;
    }

    // Come in PieceBlock: la distanza di visibleTo vale per ogni mesh della copia, misurata dal mezzo della mesh (la luce ha la sua sfumatura).
    internal static void LimitSight(Node root, PieceDef piece)
    {
        if (piece.VisibleTo is not { } metres)
        {
            return;
        }

        foreach (var mesh in root.FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>())
        {
            mesh.VisibilityRangeEnd = (float)metres + (mesh.GetAabb().Size.Length() / 2f);
        }
    }

    /// <summary>Il gruppo dei nodi delle luci delle copie col gruppo <paramref name="group"/> (<c>gruppo &lt;nome&gt;</c> nel <c>.livello</c>, SNZ-40).</summary>
    public static StringName LightGroup(string group) => "luci_" + group;

    private void AddLightOf(PlacedPiece placed, MeshInstance3D? flame)
    {
        var (own, spec) = (placed.Piece.Light!, placed.Light!.Value);
        OmniLight3D light = own.Flickers ? new FlickeringLight { LightEnergy = spec.Energy, Steady = spec.Energy, Flame = flame } : new OmniLight3D { LightEnergy = spec.Energy };
        if (placed.Group is { } group)
        {
            light.AddToGroup(LightGroup(group)); // le luci che un sistema cerca per gruppo: quelle che il Buio del boss spegne (SNZ-40)
        }

        if (own.Daylight)
        {
            _openings.Add((light, spec.Energy));
        }

        AddLight(light, TransformOf(placed) * new Vector3((float)own.At[0], (float)own.At[1], (float)own.At[2]), spec, Color.FromHtml(own.Color), placed.InBuilding, (float)(placed.Piece.VisibleTo ?? BuildingLightEnd));
    }

    private void AddLight(OmniLight3D light, Vector3 at, LevelLightSpec spec, Color color, bool inBuilding, float end = BuildingLightEnd)
    {
        light.Name = "Light";
        light.Position = at;
        light.LightColor = color;
        light.OmniRange = spec.Range;
        light.OmniAttenuation = 1.2f;
        light.ShadowEnabled = spec.Shadow;
        light.ShadowBias = 0.05f;
        if (inBuilding)
        {
            light.DistanceFadeEnabled = true;
            light.DistanceFadeBegin = end - FadeLength;
            light.DistanceFadeLength = FadeLength;
            light.DistanceFadeShadow = end - FadeLength;
        }

        AddChild(light, true);
    }

    private void AddBodies()
    {
        var solids = Plan.Boxes.Select(box => (Layer: LayerOf(box.Walk, box.Camera), Shape: ShapeOf(box), At: new Vector3(box.X0 + box.X1, box.Y0 + box.Y1, box.Z0 + box.Z1) / 2f))
            .Concat(Plan.Guards.Select(guard => (Layer: GuardsLayer, Shape: ShapeOf(guard), At: new Vector3(guard.X0 + guard.X1, guard.Y0 + guard.Y1, guard.Z0 + guard.Z1) / 2f)))
            .Concat(Plan.Ramps.Select(ramp => (Layer: LayerOf(ramp.Walk, ramp.Camera), Shape: ShapeOf(ramp), At: new Vector3(ramp.X0, ramp.Y0, ramp.Z0))));
        foreach (var layer in solids.GroupBy(solid => solid.Layer))
        {
            var body = new StaticBody3D { Name = $"Solid{layer.Key}", CollisionLayer = layer.Key, CollisionMask = 0 };
            foreach (var (_, shape, at) in layer)
            {
                var owner = body.CreateShapeOwner(body);
                body.ShapeOwnerSetTransform(owner, new Transform3D(Basis.Identity, at));
                body.ShapeOwnerAddShape(owner, shape);
            }

            AddChild(body);
        }
    }

    private static uint LayerOf(bool walk, bool camera) => (walk ? BodiesLayer : 0) | (camera ? CameraLayer : 0);

    private static Shape3D ShapeOf(LevelBox box) => new BoxShape3D { Size = new Vector3(box.X1 - box.X0, box.Y1 - box.Y0, box.Z1 - box.Z0) };

    // Il cuneo di una scala: i quattro angoli della base, e i due in alto.
    private static Shape3D ShapeOf(LevelRamp ramp)
    {
        var points = new List<Vector3>();
        foreach (var x in new[] { ramp.X0, ramp.X1 })
        {
            foreach (var z in new[] { ramp.Z0, ramp.Z1 })
            {
                points.Add(new Vector3(x - ramp.X0, 0f, z - ramp.Z0));
                if (ramp.HeightAt(x, z) > ramp.Y0)
                {
                    points.Add(new Vector3(x - ramp.X0, ramp.HeightAt(x, z) - ramp.Y0, z - ramp.Z0));
                }
            }
        }

        return new ConvexPolygonShape3D { Points = [.. points] };
    }
}
