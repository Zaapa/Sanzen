using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-065: <see cref="ModularRig"/> monta i moduli sui socket dalla scena e mentre si gioca, e dà
/// la tinta al corpo e ai moduli. I modelli campione stanno in <c>res://test/modelli/</c>.
/// </summary>
public static class ModularRigCheck
{
    private const string Samples = "res://test/modelli/";
    private const string VisualScenes = "res://scenes/visual/";
    private const string BodyScene = VisualScenes + "base_body.tscn";
    private const string RigScene = "res://test/rig_campione.tscn";
    private const string Nose = "socket_naso";
    private const string NoseMesh = "Model/Skeleton3D/Attach_head/socket_naso";
    private const string Clay = "cb9989";
    private const string ClayDark = "bf9081";
    private const string JointClay = "967165";
    private const string Green = "789550";
    private const string GreenDark = "6b8446";

    public static async Task<List<string>> Run(Node host)
    {
        var failures = new List<string>();
        var nose = GD.Load<PackedScene>(Samples + "mod_naso_campione.bbmodel");
        var eye = GD.Load<PackedScene>(Samples + "mod_occhio_campione.bbmodel");
        failures.AddRange(await TheSceneMountsItsModules(host));
        failures.AddRange(await AModuleChangesWhilePlaying(host, nose, eye));
        failures.AddRange(AMissingSocketIsNamed(nose));
        failures.AddRange(TheTintReachesBodyAndModules(nose));
        failures.AddRange(AWrongTintIsNamed());
        failures.AddRange(EveryVisualSceneIsRight());
        return failures;
    }

    // L'elenco scritto nella scena: ogni modulo è sul suo socket, lo stesso modulo anche su due.
    private static async Task<List<string>> TheSceneMountsItsModules(Node host)
    {
        var failures = new List<string>();
        var rig = GD.Load<PackedScene>(RigScene).Instantiate<ModularRig>();
        host.AddChild(rig);
        foreach (var (socket, module) in new[] { (Nose, "mod_naso_campione"), ("socket_occhio_l", "mod_occhio_campione"), ("socket_occhio_r", "mod_occhio_campione") })
        {
            if (!Mounted(rig, socket).SequenceEqual([module]))
            {
                failures.Add($"moduli: su {socket} della scena c'è «{string.Join(", ", Mounted(rig, socket))}», atteso {module}");
            }
        }

        host.RemoveChild(rig);
        rig.Free();
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        return failures;
    }

    // Lo stesso corpo del giocatore, già nella partita: il modulo nuovo toglie quello di prima e segue l'osso.
    private static async Task<List<string>> AModuleChangesWhilePlaying(Node host, PackedScene nose, PackedScene eye)
    {
        var failures = new List<string>();
        var player = GD.Load<PackedScene>("res://scenes/gameplay/player_avatar.tscn").Instantiate<Node3D>();
        host.AddChild(player);
        if (player.GetNode("Body") is not ModularRig rig)
        {
            failures.Add("moduli: il corpo base non è un ModularRig, i moduli non si cambiano mentre si gioca");
        }
        else
        {
            var first = rig.Mount(Nose, nose);
            var before = rig.GetNode(NoseMesh).GetChildren().SingleOrDefault();
            var weapon = new Node3D { Name = "Altro" };
            rig.GetNode(NoseMesh).AddChild(weapon);
            var second = rig.Mount(Nose, eye);
            if (first is not null || second is not null || !Mounted(rig, Nose).SequenceEqual(["Altro", "mod_occhio_campione"]))
            {
                failures.Add($"moduli: dopo il cambio su {Nose} c'è «{string.Join(", ", Mounted(rig, Nose))}» ({first}, {second})");
            }

            var skeleton = rig.GetNode<Skeleton3D>("Model/Skeleton3D");
            skeleton.SetBonePoseRotation(skeleton.FindBone("head"), new Quaternion(Vector3.Up, Mathf.Pi / 2f));
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            var mounted = rig.GetNode(NoseMesh).GetChildren().OfType<Node3D>().LastOrDefault();

            // La testa girata a sinistra porta il naso a −X: 1,875 e 0,25 m alla scala 0,75 della scena.
            if (mounted is null || mounted.GlobalPosition.DistanceTo(new Vector3(-0.1875f, 1.40625f, 0f)) > 0.001f)
            {
                failures.Add($"moduli: girando head il modulo è in {mounted?.GlobalPosition}");
            }

            if (before is null || GodotObject.IsInstanceValid(before))
            {
                failures.Add("moduli: il modulo tolto resta in memoria");
            }

            if (rig.Mount(Nose, null) is not null || !Mounted(rig, Nose).SequenceEqual(["Altro"]))
            {
                failures.Add($"moduli: tolto il modulo, su {Nose} resta «{string.Join(", ", Mounted(rig, Nose))}»");
            }
        }

        host.RemoveChild(player);
        player.Free();
        return failures;
    }

    private static List<string> AMissingSocketIsNamed(PackedScene nose)
    {
        var failures = new List<string>();
        var rig = Body();
        rig.Modules = new() { ["socket_proboscide"] = nose, [Nose] = nose };
        var errors = rig.Assemble();
        if (errors.Count != 1 || !errors[0].ToString().Contains("socket_proboscide", StringComparison.Ordinal)
            || !errors[0].ToString().Contains("base_body.tscn", StringComparison.Ordinal) || Mounted(rig, Nose).Count != 1)
        {
            failures.Add($"moduli: un socket che non c'è deve dare un errore che lo nomina, e montare gli altri: «{string.Join(" | ", errors)}»");
        }

        if (rig.Mount("socket_coda", nose)?.ToString().Contains("socket_coda", StringComparison.Ordinal) != true)
        {
            failures.Add("moduli: montando su un socket che non c'è mentre si gioca l'errore non lo nomina");
        }

        rig.Free();
        return failures;
    }

    private static List<string> TheTintReachesBodyAndModules(PackedScene nose)
    {
        var failures = new List<string>();
        var tinted = GD.Load<PackedScene>(RigScene).Instantiate<ModularRig>();
        var plain = Body();
        plain.Modules = new() { [Nose] = nose };
        var errors = tinted.Assemble().Concat(plain.Assemble()).ToList();
        if (errors.Count > 0)
        {
            failures.Add($"tinta: {string.Join(" | ", errors)}");
        }

        foreach (var (what, path) in new[] { ("corpo", "Model/Skeleton3D/Mesh"), ("modulo", NoseMesh + "/mod_naso_campione/Mesh") })
        {
            HashSet<string> before = Colors(plain, path), after = Colors(tinted, path);
            var expected = before.Select(color => color switch { Clay => Green, ClayDark => GreenDark, _ => color }).ToHashSet();
            if (!before.Contains(Clay) || !before.Contains(ClayDark) || !after.SetEquals(expected))
            {
                failures.Add($"tinta: {what} senza tinta {string.Join(" ", before)}, con la tinta {string.Join(" ", after)}");
            }
        }

        // Un modulo senza quei colori non è un errore, e resta com'è.
        if (!Colors(tinted, "Model/Skeleton3D/Attach_head/socket_occhio_l/mod_occhio_campione/Mesh").Contains(JointClay))
        {
            failures.Add("tinta: il modulo senza colori da cambiare non è rimasto com'era");
        }

        // Anche un modulo messo dopo prende la tinta.
        tinted.Mount("socket_cappello", nose);
        if (!Colors(tinted, "Model/Skeleton3D/Attach_head/socket_cappello/mod_naso_campione/Mesh").Contains(Green))
        {
            failures.Add("tinta: un modulo montato mentre si gioca non la prende");
        }

        tinted.Free();
        plain.Free();
        return failures;
    }

    private static List<string> AWrongTintIsNamed()
    {
        var failures = new List<string>();
        foreach (var (color, why) in new[] { ("#123456", "non c'è nella texture"), ("verde", "non è un colore") })
        {
            var rig = Body();
            rig.Tint = new() { [color] = "#" + Green, ["#" + Clay] = "#" + Green };
            var errors = rig.Assemble();
            if (errors.Count != 1 || !errors[0].ToString().Contains(color, StringComparison.Ordinal)
                || !Colors(rig, "Model/Skeleton3D/Mesh").Contains(Clay))
            {
                failures.Add($"tinta: {color} {why}: atteso un errore che lo nomina e il corpo com'era, avuto «{string.Join(" | ", errors)}»");
            }

            rig.Free();
        }

        return failures;
    }

    // Le scene d'aspetto vere: un socket o un colore sbagliato nei loro elenchi si vede qui, senza giocare.
    private static List<string> EveryVisualSceneIsRight()
    {
        var failures = new List<string>();
        foreach (var file in DirAccess.GetFilesAt(VisualScenes).Where(file => file.EndsWith(".tscn", StringComparison.Ordinal)))
        {
            var scene = GD.Load<PackedScene>(VisualScenes + file).Instantiate();
            if (scene is ModularRig rig)
            {
                failures.AddRange(rig.Assemble().Select(error => $"moduli: {error}"));
            }

            scene.Free();
        }

        return failures;
    }

    private static ModularRig Body() => GD.Load<PackedScene>(BodyScene).Instantiate<ModularRig>();

    private static List<string> Mounted(ModularRig rig, string socket) =>
        [.. rig.GetNode<Node3D>("Model").GetNode($"%{socket}").GetChildren().Select(child => child.Name.ToString())];

    // I colori che si vedono, senza i pixel trasparenti.
    private static HashSet<string> Colors(Node rig, string mesh)
    {
        var colors = new HashSet<string>();
        if (rig.GetNodeOrNull<MeshInstance3D>(mesh)?.GetActiveMaterial(0) is StandardMaterial3D { AlbedoTexture: { } texture })
        {
            var image = texture.GetImage();
            for (var index = 0; index < image.GetWidth() * image.GetHeight(); index++)
            {
                var pixel = image.GetPixel(index % image.GetWidth(), index / image.GetWidth());
                if (pixel.A > 0)
                {
                    colors.Add(pixel.ToHtml(includeAlpha: false));
                }
            }
        }

        return colors;
    }
}
