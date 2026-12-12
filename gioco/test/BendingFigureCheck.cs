using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-062: la mesh importata ha le giunture pesate, e la figura di prova di
/// <c>test_play.tscn</c> passa dal riposo alla posa di prova e torna, mentre il giocatore resta fermo nella
/// posa di riposo. Fette, pesi e forma della piega si provano senza motore, nel livello 1.
/// </summary>
public static class BendingFigureCheck
{
    private const string FigureName = "BendingFigure";
    private const double CycleSeconds = 4;

    // In radianti: circa mezzo decimo di grado.
    private const float MaxAngle = 0.001f;

    public static async Task<List<string>> Run(Node host, PackedScene testPlay)
    {
        var failures = new List<string>();
        var world = testPlay.Instantiate<Node3D>();
        host.AddChild(world);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);

        var figure = world.GetNodeOrNull<Node3D>(FigureName);
        var skeleton = figure?.GetNodeOrNull<Skeleton3D>("Model/Skeleton3D");
        if (figure is null || skeleton is null)
        {
            failures.Add($"giunture: in test_play.tscn manca {FigureName} col corpo base");
        }
        else
        {
            failures.AddRange(TheFigureStandsInFrontOfTheCamera(world, figure));
            failures.AddRange(TheImportedMeshBendsAtTheJoints(skeleton));
            failures.AddRange(await TheFigureBendsAndComesBack(host, figure, skeleton));
        }

        if (world.GetNodeOrNull<Skeleton3D>("Player/Body/Model/Skeleton3D") is not { } player
            || Enumerable.Range(0, player.GetBoneCount()).Any(bone => Angle(player, bone) > MaxAngle))
        {
            failures.Add("giunture: il corpo del giocatore non sta nella posa di riposo");
        }

        host.RemoveChild(world);
        world.Free();
        return failures;
    }

    private static List<string> TheFigureStandsInFrontOfTheCamera(Node3D world, Node3D figure)
    {
        var failures = new List<string>();
        var toCamera = world.GetNode<Camera3D>("IsoCamera").GlobalBasis.Z;
        var towards = new Vector3(toCamera.X, 0f, toCamera.Z).Normalized();
        if (figure.GlobalPosition.DistanceTo(new Vector3(3f, 0f, 0f)) > 0.001f || (-figure.GlobalBasis.Z).DistanceTo(towards) > 0.001f)
        {
            failures.Add($"giunture: la figura è in {figure.GlobalPosition} e guarda verso {-figure.GlobalBasis.Z}, non in (3, 0, 0) verso la camera {towards}");
        }

        if (figure.FindChildren("*", nameof(CollisionObject3D), owned: false).Count != 0)
        {
            failures.Add("giunture: la figura non deve avere collisione né bersaglio");
        }

        return failures;
    }

    // Se .godot/ tiene la scena importata prima delle giunture, qui si vede: ogni vertice sarebbe rigido.
    private static List<string> TheImportedMeshBendsAtTheJoints(Skeleton3D skeleton)
    {
        var weights = skeleton.GetNode<MeshInstance3D>("Mesh").Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Weights].AsFloat32Array();

        // 6 giunti, ognuno coi 3 anelli di mezzo da 8 vertici.
        var shared = weights.Chunk(4).Count(vertex => vertex.Count(weight => weight > 0.01f) == 2);
        return shared == 6 * 3 * 8 ? [] : [$"giunture: nella mesh importata {shared} vertici seguono due ossa, attesi {6 * 3 * 8}"];
    }

    private static async Task<List<string>> TheFigureBendsAndComesBack(Node host, Node3D figure, Skeleton3D skeleton)
    {
        var failures = new List<string>();

        // Da sola si muove: senza che nessuno la spinga il gomito lascia la posa di riposo.
        var elbow = skeleton.FindBone("forearm_l");
        var before = Angle(skeleton, elbow);
        for (var frame = 0; frame < 300 && Math.Abs(Angle(skeleton, elbow) - before) < 0.01f; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        if (Math.Abs(Angle(skeleton, elbow) - before) < 0.01f)
        {
            failures.Add("giunture: la figura non si muove");
        }

        // Una figura nuova, fuori dall'albero del gioco, parte da zero e va avanti solo col tempo dato qui.
        var fresh = (Node3D)figure.Duplicate();
        fresh.ProcessMode = Node.ProcessModeEnum.Disabled;
        host.AddChild(fresh);
        var bones = fresh.GetNode<Skeleton3D>("Model/Skeleton3D");
        failures.AddRange(Expect(bones, "all'inizio", 0f, 0f, 0f));
        fresh._Process(CycleSeconds / 2);
        failures.AddRange(Expect(bones, "a metà del primo ciclo", 90f, 1f, 0f));
        fresh._Process(CycleSeconds / 2);
        failures.AddRange(Expect(bones, "alla fine del primo ciclo", 0f, 0f, 0f));
        fresh._Process(CycleSeconds / 2);
        failures.AddRange(Expect(bones, "a metà del secondo ciclo", 90f, 0f, 1f));
        host.RemoveChild(fresh);
        fresh.Free();
        return failures;
    }

    // I gomiti a tanti gradi, e quanto è alzata ogni gamba (1 = coscia +45°, stinco −90°); il resto a riposo.
    private static List<string> Expect(Skeleton3D skeleton, string when, float elbows, float left, float right)
    {
        var degrees = new Dictionary<string, float>(StringComparer.Ordinal)
        {
            ["forearm_l"] = elbows,
            ["forearm_r"] = elbows,
            ["thigh_l"] = 45f * left,
            ["shin_l"] = -90f * left,
            ["thigh_r"] = 45f * right,
            ["shin_r"] = -90f * right,
        };
        var failures = new List<string>();
        for (var bone = 0; bone < skeleton.GetBoneCount(); bone++)
        {
            var expected = degrees.GetValueOrDefault(skeleton.GetBoneName(bone));
            var rest = skeleton.GetBoneRest(bone).Basis.GetRotationQuaternion();
            if (skeleton.GetBonePoseRotation(bone).AngleTo(rest * new Quaternion(Vector3.Right, Mathf.DegToRad(expected))) > MaxAngle)
            {
                failures.Add($"giunture: {when} {skeleton.GetBoneName(bone)} è a {skeleton.GetBonePoseRotation(bone).GetEuler() * (180f / Mathf.Pi)}, atteso {expected} su X");
            }
        }

        return failures;
    }

    private static float Angle(Skeleton3D skeleton, int bone) =>
        skeleton.GetBonePoseRotation(bone).AngleTo(skeleton.GetBoneRest(bone).Basis.GetRotationQuaternion());
}
