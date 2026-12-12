using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Un'animazione campionata a <see cref="FramesPerSecond"/>: per ogni osso lo scarto dalla posa di riposo, così vale
/// per ogni corpo con lo stesso scheletro anche se i pivot sono altrove. La rotazione si applica dopo quella di
/// riposo, la posizione (in metri) si aggiunge. Un osso senza traccia ha <c>null</c>.
/// </summary>
/// <param name="Name">Il nome, come nel file.</param>
/// <param name="Length">La durata in secondi; l'ultimo campione è lì.</param>
/// <param name="Loops">Vero se ricomincia.</param>
/// <param name="Rotations">Per ogni osso, i campioni della rotazione.</param>
/// <param name="Positions">Per ogni osso, i campioni della posizione.</param>
public sealed record PoseClip(
    string Name, float Length, bool Loops, IReadOnlyList<Quaternion[]?> Rotations, IReadOnlyList<Vector3[]?> Positions)
{
    public const int FramesPerSecond = 30;

    public Quaternion? Rotation(int bone, float time) => Rotations[bone] is { } samples ? Between(samples, time, Quaternion.Slerp) : null;

    public Vector3? Position(int bone, float time) => Positions[bone] is { } samples ? Between(samples, time, Vector3.Lerp) : null;

    /// <summary>L'istante di un campione: l'ultimo cade alla fine anche se la durata non è un numero intero di fotogrammi.</summary>
    public static float TimeOf(int frame, float length) => Math.Min((float)frame / FramesPerSecond, length);

    /// <summary>Quanti campioni servono, compresi il primo e l'ultimo.</summary>
    public static int FrameCount(float length) => (int)MathF.Ceiling((length * FramesPerSecond) - 0.01f) + 1;

    private static T Between<T>(T[] samples, float time, Func<T, T, float, T> blend)
    {
        var at = Math.Clamp(time * FramesPerSecond, 0f, samples.Length - 1);
        var frame = Math.Min((int)at, samples.Length - 1);
        return frame == samples.Length - 1 ? samples[frame] : blend(samples[frame], samples[frame + 1], at - frame);
    }
}
