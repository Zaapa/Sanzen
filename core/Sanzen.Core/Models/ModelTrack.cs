using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>I fotogrammi chiave di un osso su un canale, in ordine di tempo; ce n'è almeno uno.</summary>
public sealed record ModelTrack(int Bone, ModelChannel Channel, IReadOnlyList<ModelKey> Keys)
{
    /// <summary>Lo scarto dal riposo a <paramref name="time"/> secondi; prima e dopo le chiavi, la più vicina.</summary>
    public Vector3 At(float time)
    {
        var next = 0;
        while (next < Keys.Count && Keys[next].Time <= time)
        {
            next++;
        }

        if (next == 0 || next == Keys.Count || Keys[next - 1].IsStep)
        {
            return Keys[Math.Max(0, next - 1)].Value;
        }

        ModelKey from = Keys[next - 1], to = Keys[next];
        return Vector3.Lerp(from.Value, to.Value, (time - from.Time) / (to.Time - from.Time));
    }
}
