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

    // Oltre questa distanza la luce di un edificio si spegne, e prima la sua ombra: in città le luci sono tante (§7.6).
    private const float BuildingLightEnd = 24f;
    private const float FadeLength = 6f;

    private const uint BodiesLayer = 1;
    private const uint CameraLayer = 2;

    public LevelPlan Plan { get; private init; } = null!;

    /// <summary>Quanto ci ha messo a nascere, in millisecondi.</summary>
    public double BuildMilliseconds { get; private set; }

    public static LevelPlace Build(LevelPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var watch = Stopwatch.StartNew();
        var place = new LevelPlace { Name = plan.Level.Name, Plan = plan };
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
        GD.Print($"[livelli] {plan.Level.Name}: {plan.Pieces.Count} pezzi in {place.Blocks().Count()} blocchi, {plan.Boxes.Count} scatole, costruito in {place.BuildMilliseconds:0.0} ms");
        return place;
    }

    /// <summary>La scena dell'ambiente di un luogo: <c>WorldEnvironment</c> e, all'aperto, <c>Sun</c>.</summary>
    public static string SurroundingsScene(string name) => $"res://scenes/world/ambienti/{name}.tscn";

    public IEnumerable<PieceBlock> Blocks() => GetChildren().OfType<PieceBlock>();

    /// <summary>Dove sta la copia di un pezzo, nel luogo.</summary>
    public static Transform3D TransformOf(PlacedPiece placed) =>
        new(new Basis(Vector3.Up, Mathf.DegToRad(placed.Degrees)).Scaled(Vector3.One * placed.Scale), new Vector3(placed.X, placed.Y, placed.Z));

    private void AddPieces()
    {
        foreach (var group in Plan.Pieces.GroupBy(placed => (placed.Piece, X: Block(placed.X), Z: Block(placed.Z))))
        {
            if (PieceLook.Of(group.Key.Piece) is not { } look)
            {
                continue;
            }

            if (look.Mesh is null)
            {
                foreach (var placed in group)
                {
                    AddScene(look, placed);
                }

                continue;
            }

            var block = PieceBlock.Create(look, group.Key.Piece, [.. group]);
            block.Name = $"{group.Key.Piece.Id.Value}_{group.Key.X}_{group.Key.Z}";
            AddChild(block);
            foreach (var placed in group.Where(placed => placed.Light is not null))
            {
                AddLightOf(placed, null);
            }
        }
    }

    private static int Block(float at) => Mathf.FloorToInt(at / BlockSide);

    private void AddScene(PieceLook look, PlacedPiece placed)
    {
        var piece = GameScenes.Instantiate<Node3D>(look.Scene);
        piece.Transform = TransformOf(placed);
        AddChild(piece, true);
        if (placed.Light is not null)
        {
            AddLightOf(placed, piece.GetNode<MeshInstance3D>("Mesh"));
        }
    }

    private void AddLightOf(PlacedPiece placed, MeshInstance3D? flame)
    {
        var (own, spec) = (placed.Piece.Light!, placed.Light!.Value);
        OmniLight3D light = own.Flickers ? new FlickeringLight { LightEnergy = spec.Energy, Steady = spec.Energy, Flame = flame } : new OmniLight3D { LightEnergy = spec.Energy };
        AddLight(light, TransformOf(placed) * new Vector3((float)own.At[0], (float)own.At[1], (float)own.At[2]), spec, Color.FromHtml(own.Color), placed.InBuilding);
    }

    private void AddLight(OmniLight3D light, Vector3 at, LevelLightSpec spec, Color color, bool inBuilding)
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
            light.DistanceFadeBegin = BuildingLightEnd - FadeLength;
            light.DistanceFadeLength = FadeLength;
            light.DistanceFadeShadow = BuildingLightEnd - (2f * FadeLength);
        }

        AddChild(light, true);
    }

    private void AddBodies()
    {
        foreach (var layer in Plan.Boxes.GroupBy(box => (box.Walk ? BodiesLayer : 0) | (box.Camera ? CameraLayer : 0)))
        {
            var body = new StaticBody3D { Name = $"Solid{layer.Key}", CollisionLayer = layer.Key, CollisionMask = 0 };
            foreach (var box in layer)
            {
                var owner = body.CreateShapeOwner(body);
                body.ShapeOwnerSetTransform(owner, new Transform3D(Basis.Identity, new Vector3(box.X0 + box.X1, box.Y0 + box.Y1, box.Z0 + box.Z1) / 2f));
                body.ShapeOwnerAddShape(owner, new BoxShape3D { Size = new Vector3(box.X1 - box.X0, box.Y1 - box.Y0, box.Z1 - box.Z0) });
            }

            AddChild(body);
        }
    }
}
