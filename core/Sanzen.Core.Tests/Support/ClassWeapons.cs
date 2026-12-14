using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Sanzen.Core.Models;

namespace Sanzen.Core.Tests.Support;

/// <summary>Le armi di una classe coi loro posti, lette dalla sua scena <c>visual</c> come fa il gioco (<c>ClassOutfits</c>).</summary>
public static partial class ClassWeapons
{
    public static IReadOnlyList<CarriedWeapon> Read(string scene)
    {
        var nodes = Node().Matches(File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "scenes", "visual", scene + ".tscn")).ReplaceLineEndings("\n"))
            .Select(match => (Name: match.Groups[1].Value, Parent: match.Groups[2].Value, Text: match.Value)).ToList();
        string BoneOf(string parent) => nodes.Where(node => parent.StartsWith($"{node.Parent}/{node.Name}", StringComparison.Ordinal)).Select(node => Bone().Match(node.Text)).First(bone => bone.Success).Groups[1].Value;
        return [.. from place in nodes
                   where place.Text.Contains("type=\"Marker3D\"", StringComparison.Ordinal)
                   let hand = nodes.Single(node => node.Name == place.Name && node != place && node.Parent.StartsWith("Model/", StringComparison.Ordinal))
                   let hanger = nodes.Where(node => $"{node.Parent}/{node.Name}" == place.Parent && node.Name == "Hanging").Select(node => PoseOf(node.Text)).DefaultIfEmpty(ModelPose.Identity).First()
                   let lean = Vector("LeanTo", place.Text)
                   select new CarriedWeapon(BoneOf(hand.Parent), PoseOf(hand.Text), BoneOf(place.Parent), hanger, PoseOf(place.Text), Vector("Way", place.Text),
                       lean == Vector3.Zero ? Quaternion.Identity : Shortest(Vector3.UnitZ, Vector3.Transform(lean, Quaternion.Conjugate(hanger.Rotation))))];
    }

    private static Quaternion Shortest(Vector3 from, Vector3 to)
    {
        to = Vector3.Normalize(to);
        return Quaternion.Normalize(new Quaternion(Vector3.Cross(from, to), 1f + Vector3.Dot(from, to)));
    }

    // Godot scrive la base per righe; System.Numerics la vuole per colonne.
    private static ModelPose PoseOf(string text)
    {
        if (Numbers("transform = Transform3D", text) is not { Length: 12 } n)
        {
            return ModelPose.Identity;
        }

        var basis = new Matrix4x4(n[0], n[3], n[6], 0, n[1], n[4], n[7], 0, n[2], n[5], n[8], 0, 0, 0, 0, 1);
        return new ModelPose(Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(basis)), new Vector3(n[9], n[10], n[11]));
    }

    private static Vector3 Vector(string name, string text) => Numbers($"{name} = Vector3", text) is { Length: 3 } n ? new Vector3(n[0], n[1], n[2]) : Vector3.Zero;

    private static float[] Numbers(string start, string text)
    {
        var at = text.IndexOf(start + "(", StringComparison.Ordinal);
        return at < 0 ? [] : [.. text[(at + start.Length + 1)..text.IndexOf(')', at)].Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture))];
    }

    [GeneratedRegex("""\[node name="(\w+)"[^\]]*?parent="([^"]*)"[^\]]*\](?:\n(?!\[).*)*""")]
    private static partial Regex Node();

    [GeneratedRegex("bone_name = \"(\\w+)\"")]
    private static partial Regex Bone();
}
