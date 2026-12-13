using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Le suole: i punti che seguono i piedi, coi quali si misura quanta strada fa un passo e si tiene il corpo sopra il
/// pavimento.
/// </summary>
public sealed class Soles
{
    /// <summary>In metri del modello: un punto della suola così vicino al pavimento lo tocca.</summary>
    public const float ContactHeight = 0.25f / 16f;

    // In metri del modello al secondo: meno di così non è un passo.
    private const float LeastSpeed = 0.1f;

    private readonly PoseRig _rig;
    private readonly (int Bone, Vector3[] Points)[] _feet;
    private readonly ModelPose[] _posed;
    private readonly Vector3[] _lowest;

    /// <param name="rig">Lo scheletro, con <c>foot_l</c> e <c>foot_r</c>.</param>
    /// <param name="vertices">I vertici della mesh a riposo.</param>
    /// <param name="bones">Le 4 ossa di ogni vertice.</param>
    /// <param name="weights">I 4 pesi di ogni vertice.</param>
    public Soles(PoseRig rig, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> bones, IReadOnlyList<float> weights)
    {
        ArgumentNullException.ThrowIfNull(rig);
        _rig = rig;
        _posed = new ModelPose[rig.Names.Count];
        _feet = [.. new[] { rig.Find("foot_l"), rig.Find("foot_r") }.Where(foot => foot >= 0)
            .Select(foot => (foot, rig.PointsOf(foot, vertices, bones, weights).ToArray()))];
        _lowest = new Vector3[_feet.Length];
    }

    /// <summary>Per ogni piede, sinistro e destro, il punto più basso della suola nell'ultima posa data a <see cref="Lowest"/>.</summary>
    public IReadOnlyList<Vector3> LowestPoints => _lowest;

    /// <summary>Il punto più basso delle suole in una posa, in metri del modello.</summary>
    public float Lowest(IReadOnlyList<Quaternion> rotations, IReadOnlyList<Vector3> positions)
    {
        _rig.Pose(rotations, positions, _posed);
        var lowest = float.PositiveInfinity;
        for (var foot = 0; foot < _feet.Length; foot++)
        {
            var (bone, points) = _feet[foot];
            _lowest[foot] = new Vector3(0f, float.PositiveInfinity, 0f);
            foreach (var point in points)
            {
                var posed = _posed[bone].Apply(point);
                _lowest[foot] = posed.Y < _lowest[foot].Y ? posed : _lowest[foot];
            }

            lowest = Math.Min(lowest, _lowest[foot].Y);
        }

        return lowest;
    }

    /// <summary>
    /// Quanto va il corpo coi passi di <paramref name="clip"/>, in metri del modello al secondo, in avanti (X) e a
    /// sinistra (Y): i punti che toccano terra in due campioni di fila scorrono dalla parte opposta. Si misura, così vale
    /// anche per un'animazione nuova.
    /// </summary>
    public Vector2 SpeedOf(PoseClip clip)
    {
        ArgumentNullException.ThrowIfNull(clip);
        var rotations = new Quaternion[_rig.Names.Count];
        var positions = new Vector3[_rig.Names.Count];
        var (sum, count) = (Vector2.Zero, 0);
        var before = new List<Vector3>();
        for (var frame = 0; frame < PoseClip.FrameCount(clip.Length); frame++)
        {
            var time = PoseClip.TimeOf(frame, clip.Length);
            for (var bone = 0; bone < rotations.Length; bone++)
            {
                rotations[bone] = clip.Rotation(bone, time) ?? Quaternion.Identity;
                positions[bone] = clip.Position(bone, time) ?? Vector3.Zero;
            }

            _rig.Pose(rotations, positions, _posed);
            var now = _feet.SelectMany(foot => foot.Points.Select(point => _posed[foot.Bone].Apply(point))).ToList();
            foreach (var (from, to) in before.Zip(now).Where(pair => pair.First.Y < ContactHeight && pair.Second.Y < ContactHeight))
            {
                // Il davanti è −Z e la sinistra −X: il piede che va verso +Z porta avanti, verso +X a sinistra.
                sum += new Vector2(to.Z - from.Z, to.X - from.X);
                count++;
            }

            before = now;
        }

        return count == 0 ? Vector2.Zero : sum / count * PoseClip.FramesPerSecond;
    }

    /// <summary>
    /// Perché coi passi di <paramref name="clip"/> non si va, o <c>null</c> se va bene: <c>walk</c>, <c>run</c> e <c>crouch_walk</c> devono portare
    /// avanti, <c>walk_left</c> a sinistra e <c>walk_right</c> a destra. Delle altre animazioni non dice niente.
    /// </summary>
    public string? Problem(PoseClip clip)
    {
        ArgumentNullException.ThrowIfNull(clip);
        var (way, where) = clip.Name switch
        {
            CharacterMotion.Walk or CharacterMotion.Run or CharacterMotion.CrouchWalk => (Vector2.UnitX, "avanti"),
            CharacterMotion.WalkLeft => (Vector2.UnitY, "a sinistra"),
            CharacterMotion.WalkRight => (-Vector2.UnitY, "a destra"),
            _ => (Vector2.Zero, string.Empty),
        };
        return way == Vector2.Zero || Vector2.Dot(SpeedOf(clip), way) >= LeastSpeed
            ? null
            : $"coi suoi passi non si va {where}: in nessun momento una suola appoggiata a terra (entro 0,25 unità) scorre dalla parte opposta";
    }
}
