using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Gameplay;

namespace Sanzen.World;

/// <summary>
/// I capelli lunghi nel gioco esportato (SNZ-145), dentro <see cref="StyleSamples.CheckArgument"/>: una pedina si accovaccia, le molle
/// girano, e le ciocche devono stare sopra la schiena. Una con una barba lunga (SNZ-151) va avanti e indietro, e la barba sta davanti al petto. Le forme d'appoggio si perdevano nell'esportazione, e nel progetto non si vedeva.
/// </summary>
public static class HairSample
{
    private const string AvatarScene = "res://scenes/gameplay/player_avatar.tscn";

    // In unità del modello: dove arriva la schiena vestita dietro il busto, e quanto ci può entrare la punta di una ciocca.
    private const float BackDepth = 2.5f;
    private const float MostInside = 0.3f;

    // Dove arriva il petto vestito con mezzo spessore di una barba, e di quanto e quanto in fretta va avanti e indietro chi ha la barba: in metri, e in radianti al secondo.
    private const float ChestDepth = 5f;
    private const float Sway = 0.8f;
    private const float SwaySpeed = 6f;

    // Quanto dura, e quanti gradi almeno le molle devono spostare una ciocca mentre ci si abbassa: fermi non direbbe niente.
    private const double StandingSeconds = 0.5;
    private const double Seconds = 1.5;
    private const float LeastDegrees = 1f;

    // Quanto sta almeno dietro il busto la punta del dreadlock che cade sopra la faretra dell'arciere (SNZ-153), in piedi: chi si china li ha aperti comunque.
    private const string OverTheQuiver = "hair_back4_2";
    private const float LeastBehind = 5.5f;

    /// <summary>Quanti difetti hanno i capelli lunghi e i dreadlock, e quelli sopra i pezzi di una classe; ognuno è anche un errore nel registro.</summary>
    public static async Task<int> Faults(Main main, Camera3D camera)
    {
        var faults = new List<string>();
        foreach (var (hair, characterClass) in new[] { ("hair_long", null), ("hair_dreadlocks", null), ("hair_long", "warrior"), ("hair_dreadlocks", "archer") })
        {
            faults.AddRange(await FaultsOf(main, camera, hair, characterClass));
        }

        // Le barbe lunghe le dicono i modelli: se ne toglie una dai dati, qui non si cambia niente.
        foreach (var beard in Appearances.Of(main.Simulation!.Content, WearablePart.Beard).Where(one => main.Wardrobe!.Hangs(one.Id)))
        {
            foreach (var characterClass in new[] { null, "warrior", "archer" })
            {
                faults.AddRange(await FaultsOf(main, camera, beard.Id.Value, characterClass, isBeard: true));
            }
        }

        foreach (var fault in faults)
        {
            GD.PushError($"[capelli] {fault}");
        }

        return faults.Count;
    }

    private static async Task<List<string>> FaultsOf(Main main, Camera3D camera, string hair, string? characterClass, bool isBeard = false)
    {
        var content = main.Simulation!.Content;
        var avatar = GameScenes.Instantiate<PlayerAvatar>(AvatarScene);
        main.World.AddChild(avatar);
        avatar.Animator.SetSpeeds(ProvisionalParameters.LoadMovement().Value);
        var body = avatar.GetNode<ModularRig>("Body");
        var starting = Appearances.Starting(content);
        main.Wardrobe!.Dress(body, isBeard ? starting with { Beard = new WearableId(hair) } : starting with { Hair = new WearableId(hair) });
        main.Wardrobe.Outfits.Wear(body, characterClass);
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        var motion = skeleton.GetNode<HairMotion>(HairMotion.NodeName);
        var bones = Enumerable.Range(0, skeleton.GetBoneCount()).Where(bone => skeleton.GetBoneName(bone).StartsWith(HairMotion.BonePrefix, System.StringComparison.Ordinal)).ToList();
        var (head, torso) = (skeleton.FindBone("head"), skeleton.FindBone("torso"));
        var roots = bones.Where(bone => skeleton.GetBoneParent(bone) == head).ToList();
        var tips = bones.Where(bone => skeleton.GetBoneChildren(bone).Length == 0).ToList();
        var hung = roots.ToDictionary(bone => bone, _ => Quaternion.Identity);
        var (frames, turned, inside, behind) = (0, 0f, isBeard ? float.NegativeInfinity : 0f, 0f);
        var over = isBeard ? -1 : skeleton.FindBone(OverTheQuiver);
        var what = characterClass is null ? hair : $"{hair} con {characterClass}";
        List<string> lost = [];
        motion.ModificationProcessed += () => frames++;
        skeleton.SkeletonUpdated += () =>
        {
            if (frames > 1)
            {
                turned = Mathf.Max(turned, roots.Max(bone => Mathf.RadToDeg(skeleton.GetBonePoseRotation(bone).AngleTo(hung[bone]))));
                var depth = tips.Max(bone => Depth((skeleton.GetBoneGlobalPose(torso).AffineInverse() * skeleton.GetBoneGlobalPose(bone)).Origin.Z * 16f));
                inside = isBeard ? Mathf.Max(inside, depth) : depth;
                behind = over < 0 || avatar.IsLow ? behind : (skeleton.GetBoneGlobalPose(torso).AffineInverse() * skeleton.GetBoneGlobalPose(over)).Origin.Z * 16f;
                lost = [.. motion.LostShapes()];
            }
        };

        for (var time = 0.0; time < StandingSeconds + Seconds; time += main.GetProcessDeltaTime())
        {
            await main.ToSignal(main.GetTree(), SceneTree.SignalName.ProcessFrame);
            avatar.IsLow = !isBeard && time > StandingSeconds; // da in piedi: chi nasce accovacciato non si abbassa
            avatar.GlobalPosition = camera.GlobalPosition - (camera.GlobalBasis.Z * 3f) + (isBeard ? avatar.GlobalBasis.Z * Sway * Mathf.Sin((float)time * SwaySpeed) : Vector3.Zero);
            foreach (var bone in roots)
            {
                hung[bone] = skeleton.GetBonePoseRotation(bone); // com'è appesa, senza le molle
            }
        }

        List<string> faults = [.. lost.Select(shape => $"{what}: {shape} non sta dove la scena la mette")];
        if (frames < 10 || turned < LeastDegrees || (!isBeard && avatar.Animator.Motion?.LowWeight < 0.99f))
        {
            faults.Add($"{what}: le molle non hanno girato ({frames} fotogrammi, {turned:0.0}° al più, basso {avatar.Animator.Motion?.LowWeight:0.00})");
        }

        if ((characterClass is null) != (motion.ClassShapes == 0) || (characterClass == "archer" && !isBeard && behind < LeastBehind))
        {
            faults.Add($"{what}: {motion.ClassShapes} forme della classe, e il dreadlock sopra la faretra a {behind:0.0} unità dal busto (almeno {LeastBehind})");
        }

        if (inside > MostInside)
        {
            faults.Add($"{what}: una punta sta {inside:0.0} unità dentro {(isBeard ? "il petto" : "la schiena, accovacciati")} (al più {MostInside})");
        }

        GD.Print($"[campioni] {what}: {frames} fotogrammi di molle, {turned:0.0}° al più, punte a {-inside:0.0} unità {(isBeard ? "dal petto" : "dalla schiena")}, {lost.Count} forme perse, {motion.ClassShapes} della classe, sopra la faretra {behind:0.0}");
        avatar.QueueFree();
        return faults;

        float Depth(float z) => isBeard ? ChestDepth + z : BackDepth - z;
    }
}
