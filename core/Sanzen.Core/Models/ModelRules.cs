using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Sanzen.Core.Models;

/// <summary>
/// Le regole di un modello che l'importatore non controlla, perché si vedrebbe lo stesso (ARCHITETTURA §7.4,
/// A-31): nomi, misure, texel, scheletro comune, giunti e sfarfallio. Guardano ciò che entra nella scena.
/// </summary>
internal sealed partial class ModelRules
{
    private const string LocatorPrefix = "socket_";
    private const string JointPrefix = "giunto_";

    // SNZ-146: a un texel per unità le espressioni non si distinguono. Solo i moduli della faccia ne hanno due.
    private const string FaceModelPrefix = "mod_faccia_";
    private const float FaceTexelsPerUnit = 2f;

    // Per i conti con le rotazioni e con le UV; le misure del file si confrontano esatte.
    private const float Tolerance = 1e-3f;

    // In gradi: una piega scritta a 90 può venire 90,0001.
    private const float BendTolerance = 0.01f;

    private readonly BlockModel _model;
    private readonly BlockModel? _skeleton;
    private readonly IReadOnlyDictionary<string, PngImage> _images;
    private readonly List<ModelError> _errors = [];

    private ModelRules(BlockModel model, BlockModel? skeleton, IReadOnlyDictionary<string, PngImage> images)
    {
        _model = model;
        _skeleton = skeleton;
        _images = images;
    }

    /// <param name="model">Il modello letto.</param>
    /// <param name="skeleton">Il modello base, che dà i nomi e i padri delle ossa comuni.</param>
    /// <param name="images">I PNG accanto al modello, per la loro misura vera.</param>
    public static List<ModelError> Check(BlockModel model, BlockModel? skeleton, IReadOnlyDictionary<string, PngImage> images)
    {
        var rules = new ModelRules(model, skeleton, images);
        rules.CheckBones();
        rules.CheckCubes();
        rules.CheckLocators();
        rules.CheckFlicker();
        rules.CheckWearable();
        rules.CheckAnimations();
        return rules._errors;
    }

    /// <summary>Vero se è un nome ammesso: minuscole, cifre e <c>_</c>, e una lettera all'inizio.</summary>
    public static bool IsName(string name) => NamePattern().IsMatch(name);

    private void CheckBones()
    {
        foreach (var bone in _model.Bones)
        {
            CheckName(bone.Name);
            if (HasPrefix(bone.Name, LocatorPrefix) || HasPrefix(bone.Name, JointPrefix))
            {
                Fail(bone.Name, $"un osso non si chiama {LocatorPrefix}… (locator) né {JointPrefix}… (cubi)");
            }

            CheckHalves(bone.Name, "origin", bone.Origin);
            if (_skeleton?.Bones.FirstOrDefault(common => common.Name == bone.Name) is { } common)
            {
                string parent = ParentName(_model, bone), expected = ParentName(_skeleton, common);
                if (parent != expected)
                {
                    Fail(bone.Name, $"è un osso comune: il padre è {parent}, nel modello base è {expected}");
                }
            }
        }
    }

    // Un vestito si muove con le ossa del corpo base: una che manca, in più (non dei capelli) o spostata lo stacca da lì. E i due si disegnano
    // uno sull'altro: con un lato sullo stesso piano di uno del corpo, la pelle trasparirebbe a chiazze. Le facce sopra e sotto
    // dei pezzi del corpo no: sono i tagli fra un pezzo e l'altro, e non si vedono.
    private void CheckWearable()
    {
        if (!_model.IsWearable || _skeleton is null)
        {
            return;
        }

        foreach (var common in _skeleton.Bones)
        {
            if (_model.Bones.FirstOrDefault(bone => bone.Name == common.Name) is not { } bone)
            {
                Fail(common.Name, $"manca: un vestito ha tutte le ossa di {_skeleton.FileName}");
            }
            else if (bone.Origin != common.Origin || bone.Rotation != common.Rotation)
            {
                Fail(common.Name, $"origin {Show(bone.Origin)}, rotation {Show(bone.Rotation)}: in {_skeleton.FileName} sono {Show(common.Origin)} e {Show(common.Rotation)}");
            }
        }

        foreach (var bone in _model.Bones.Where(bone => _skeleton.Bones.All(common => common.Name != bone.Name)))
        {
            if (!_model.FileName.StartsWith("abito_capelli_", StringComparison.Ordinal) || HairBone().Match(bone.Name) is not { Success: true } name)
            {
                Fail(bone.Name, $"non è un osso di {_skeleton.FileName}: in un vestito non si muoverebbe");
                continue;
            }

            // I capelli lunghi cadono (SNZ-145): una fila di ossa dalla testa, dritte a riposo.
            var number = int.Parse(name.Groups["number"].ValueSpan, CultureInfo.InvariantCulture);
            var above = number == 1 ? "head" : $"{name.Groups["strand"].Value}_{number - 1}";
            if (bone.Parent < 0 || _model.Bones[bone.Parent].Name != above)
            {
                Fail(bone.Name, $"le ossa dei capelli stanno in fila sotto head, da 1 in poi: questa va in {above}");
            }

            if (bone.Rotation != Vector3.Zero)
            {
                Fail(bone.Name, $"rotation {Show(bone.Rotation)}: un osso dei capelli è senza rotazione");
            }
        }

        _errors.AddRange(FlickerBetween(_model, _skeleton, onlySides: true));
    }

    /// <summary>I cubi di <paramref name="model"/> che sfarfallerebbero con quelli di <paramref name="other"/>, portati insieme dallo stesso corpo.</summary>
    public static IEnumerable<ModelError> FlickerBetween(BlockModel model, BlockModel other, bool onlySides = false) =>
        from cube in model.Cubes
        from worn in other.Cubes
        where cube.Rotation == Vector3.Zero && worn.Rotation == Vector3.Zero
        let sides = OverlappingSides(worn, cube, onlySides)
        where sides.Count > 0
        select new ModelError(model.FileName, cube.Name, $"sfarfalla con {worn.Name} di {other.FileName}: facce sovrapposte sullo stesso piano ({string.Join(", ", sides)})");

    private void CheckCubes()
    {
        var boneNames = (_skeleton?.Bones ?? []).Select(bone => WithoutSide(bone.Name)).ToHashSet(StringComparer.Ordinal);
        foreach (var cube in _model.Cubes)
        {
            CheckName(cube.Name);
            if (HasPrefix(cube.Name, LocatorPrefix))
            {
                Fail(cube.Name, $"{LocatorPrefix}… è il nome dei locator, non dei cubi");
            }

            if (boneNames.Contains(WithoutSide(cube.Name)))
            {
                Fail(cube.Name, "un cubo non prende il nome di un osso");
            }

            var size = cube.To - cube.From;
            if (!IsWhole(size))
            {
                Fail(cube.Name, $"misura {Show(size)}: ogni lato è un numero intero di unità");
            }

            CheckHalves(cube.Name, "from", cube.From);
            CheckHalves(cube.Name, "origin", cube.Origin);
            CheckTexels(cube, size);
            CheckJoint(cube);
        }
    }

    private void CheckLocators()
    {
        foreach (var locator in _model.Locators)
        {
            CheckName(locator.Name);
            if (!HasPrefix(locator.Name, LocatorPrefix))
            {
                Fail(locator.Name, $"un locator si chiama {LocatorPrefix}<nome>");
            }

            CheckHalves(locator.Name, "position", locator.Position);
        }
    }

    // Di ogni osso si dice il campione peggiore: gli altri vengono con lui.
    private void CheckAnimations()
    {
        var soles = _model.Animations.Count > 0 ? ReadSoles() : null;
        foreach (var animation in _model.Animations)
        {
            if (!IsName(animation.Name))
            {
                Fail(animation.Name, "il nome di un'animazione non è della forma ^[a-z][a-z0-9_]*$");
            }

            var clip = PoseClips.Sample(_model, animation);
            if (soles?.Problem(clip) is { } problem)
            {
                Fail(animation.Name, problem);
            }

            foreach (var (bone, rotations) in _model.Bones.Zip(clip.Rotations))
            {
                if (bone.Parent < 0 || rotations is null)
                {
                    continue;
                }

                var limit = BendLimits.Of(bone.Name, animation.Name);
                var (angle, frame) = rotations.Select((rotation, index) => (BendLimits.Angle(rotation), index)).Max();
                if (angle > limit + BendTolerance)
                {
                    Fail($"{animation.Name}, {bone.Name}", string.Create(
                        CultureInfo.InvariantCulture,
                        $"piega di {angle:0.#}° a {PoseClip.TimeOf(frame, animation.Length):0.###} s: al più {limit:0}°"));
                }
            }
        }
    }

    // I piedi del modello o, se è un file di sole animazioni, quelli del modello base, che ha lo stesso scheletro.
    private Soles? ReadSoles()
    {
        var body = _model.Cubes.Count > 0 ? _model : _skeleton;
        if (body is null || !body.Bones.Select(bone => bone.Name).SequenceEqual(_model.Bones.Select(bone => bone.Name)))
        {
            return null;
        }

        var rig = PoseRig.Of(body);
        if (rig.Find("foot_l") < 0 || rig.Find("foot_r") < 0)
        {
            return null;
        }

        // Un modello può avere più texture, e quindi più superfici.
        var surfaces = ModelMeshBuilder.Build(body);
        return new Soles(
            rig,
            [.. surfaces.SelectMany(surface => surface.Positions)],
            [.. surfaces.SelectMany(surface => surface.Bones)],
            [.. surfaces.SelectMany(surface => surface.Weights)]);
    }

    private void CheckName(string name)
    {
        if (!IsName(name) || name is LocatorPrefix or JointPrefix)
        {
            Fail(name, "il nome non è della forma ^[a-z][a-z0-9_]*$, con qualcosa dopo il prefisso");
        }

        if (name.Split('_').Any(part => part is "sx" or "dx"))
        {
            Fail(name, "il lato è il suffisso _l o _r, non _sx o _dx");
        }
    }

    private void CheckHalves(string name, string field, Vector3 value)
    {
        if (!IsWhole(value * 2))
        {
            Fail(name, $"{field} {Show(value)}: posizioni e pivot vanno a multipli di 0,5");
        }
    }

    // Conta i texel del PNG vero, non le unità UV: con uv_width 64 e un PNG largo 128 sono il doppio.
    private void CheckTexels(ModelCube cube, Vector3 size)
    {
        var perUnit = HasPrefix(_model.FileName, FaceModelPrefix) ? FaceTexelsPerUnit : 1f;
        foreach (var face in cube.Faces)
        {
            var texture = _model.Textures[face.Texture];
            var density = _images.TryGetValue(texture.FileName, out var image)
                ? new Vector2(image.Width, image.Height) / texture.UvSize
                : Vector2.One;
            var texels = Vector2.Abs(face.UvEnd - face.UvStart) * density;
            var expected = face.Side switch
            {
                CubeSide.North or CubeSide.South => new Vector2(size.X, size.Y),
                CubeSide.East or CubeSide.West => new Vector2(size.Z, size.Y),
                _ => new Vector2(size.X, size.Z),
            };
            if (Vector2.Distance(texels, expected * perUnit) > Tolerance)
            {
                Fail(cube.Name, $"faccia {Key(face.Side)}: copre {Show(texels)} texel, ma misura {Show(expected)} unità{(perUnit > 1f ? ", da 2 texel" : string.Empty)}");
            }
        }
    }

    // Il centro vero del giunto, col cubo ruotato attorno al suo origin, deve stare sul pivot del suo osso.
    private void CheckJoint(ModelCube cube)
    {
        if (!HasPrefix(cube.Name, JointPrefix))
        {
            return;
        }

        var middle = (cube.From + cube.To) / 2;
        var center = cube.Origin + Vector3.Transform(middle - cube.Origin, ModelPoses.RotationOf(cube.Rotation));
        var bone = _model.Bones[cube.Bone];
        if (Vector3.Distance(center, bone.Origin) > Tolerance)
        {
            Fail(cube.Name, $"il suo centro {Show(center)} non è sul pivot {Show(bone.Origin)} di {bone.Name}");
        }
    }

    // Due facce disegnate sullo stesso piano, dallo stesso verso e una sull'altra: la scheda video non sa quale
    // mostrare. Si confrontano i cubi non ruotati che seguono le stesse rotazioni a riposo.
    private void CheckFlicker()
    {
        for (var second = 1; second < _model.Cubes.Count; second++)
        {
            for (var first = 0; first < second; first++)
            {
                ModelCube a = _model.Cubes[first], b = _model.Cubes[second];
                if (a.Rotation != Vector3.Zero || b.Rotation != Vector3.Zero || RotatedAncestor(a.Bone) != RotatedAncestor(b.Bone))
                {
                    continue;
                }

                var sides = OverlappingSides(a, b, onlySides: false);
                if (sides.Count > 0)
                {
                    Fail(b.Name, $"sfarfalla con {a.Name}: facce sovrapposte sullo stesso piano ({string.Join(", ", sides)})");
                }
            }
        }
    }

    private static List<string> OverlappingSides(ModelCube a, ModelCube b, bool onlySides) =>
        [.. b.Faces.Select(face => face.Side).Where(side => !(onlySides && side is CubeSide.Up or CubeSide.Down) && a.Faces.Any(face => face.Side == side) && Overlap(a, b, side)).Select(Key)];

    private static bool Overlap(ModelCube a, ModelCube b, CubeSide side)
    {
        var axis = side switch
        {
            CubeSide.East or CubeSide.West => 0,
            CubeSide.Up or CubeSide.Down => 1,
            _ => 2,
        };
        var isFar = side is CubeSide.East or CubeSide.Up or CubeSide.South;
        return (isFar ? a.To[axis] == b.To[axis] : a.From[axis] == b.From[axis])
            && Enumerable.Range(0, 3).Where(other => other != axis)
                .All(other => Math.Max(a.From[other], b.From[other]) < Math.Min(a.To[other], b.To[other]));
    }

    // L'antenato ruotato più vicino: da lì in giù le posizioni assolute del file si confrontano fra loro.
    private int RotatedAncestor(int bone)
    {
        while (bone >= 0 && _model.Bones[bone].Rotation == Vector3.Zero)
        {
            bone = _model.Bones[bone].Parent;
        }

        return bone;
    }

    private void Fail(string element, string reason) => _errors.Add(new ModelError(_model.FileName, element, reason));

    private static bool HasPrefix(string name, string prefix) => name.StartsWith(prefix, StringComparison.Ordinal);

    private static string ParentName(BlockModel model, ModelBone bone) => bone.Parent < 0 ? "nessuno" : model.Bones[bone.Parent].Name;

    private static string WithoutSide(string name) =>
        name.EndsWith("_l", StringComparison.Ordinal) || name.EndsWith("_r", StringComparison.Ordinal) ? name[..^2] : name;

    private static bool IsWhole(Vector3 value) => float.IsInteger(value.X) && float.IsInteger(value.Y) && float.IsInteger(value.Z);

    private static string Key(CubeSide side) => side.ToString().ToLowerInvariant();

    private static string Show(Vector3 value) =>
        string.Create(CultureInfo.InvariantCulture, $"({value.X:0.###}, {value.Y:0.###}, {value.Z:0.###})");

    private static string Show(Vector2 value) => string.Create(CultureInfo.InvariantCulture, $"{value.X:0.###} × {value.Y:0.###}");

    [GeneratedRegex(@"^[a-z][a-z0-9_]*\z")]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"^(?<strand>hair_[a-z0-9]+)_(?<number>[1-9])\z")]
    private static partial Regex HairBone();
}
