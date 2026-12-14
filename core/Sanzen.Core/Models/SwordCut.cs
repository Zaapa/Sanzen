using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Quando, in un colpo con l'arma, la lama taglia e quando arriva (ARCHITETTURA §7.4 «Il colpo con l'arma»). Si misura dall'animazione: la lama
/// esce dal pugno in avanti, taglia finché gira in fretta, e arriva quando guarda dritto davanti. Cambiare l'animazione non chiede numeri.
/// </summary>
/// <param name="From">Quando comincia il taglio, in secondi.</param>
/// <param name="Contact">Quando la lama arriva su chi sta davanti.</param>
/// <param name="To">Quando il taglio finisce.</param>
public readonly record struct SwordCut(float From, float Contact, float To)
{
    private const int StepsPerSecond = 240;

    // Sotto questa parte della velocità più alta è la caricata, o il ritorno.
    private const float FastShare = 0.3f;

    public static SwordCut Of(PoseClip clip, PoseRig rig)
    {
        ArgumentNullException.ThrowIfNull(clip);
        ArgumentNullException.ThrowIfNull(rig);
        var hand = rig.Find("hand_r");
        if (hand < 0)
        {
            return default;
        }

        var count = (int)(clip.Length * StepsPerSecond);
        var ways = new Vector3[count + 1];
        for (var step = 0; step <= count; step++)
        {
            var turned = Quaternion.Identity;
            for (var bone = hand; bone >= 0; bone = rig.Parents[bone])
            {
                turned = rig.Rests[bone].Rotation * (clip.Rotation(bone, (float)step / StepsPerSecond) ?? Quaternion.Identity) * turned;
            }

            ways[step] = Vector3.Transform(-Vector3.UnitZ, turned);
        }

        float Speed(int step) => (ways[step + 1] - ways[step]).Length();
        var fastest = Enumerable.Range(0, count).MaxBy(Speed);
        var least = Speed(fastest) * FastShare;
        var (from, to) = (fastest, fastest);
        while (from > 0 && Speed(from - 1) > least)
        {
            from--;
        }

        while (to < count - 1 && Speed(to + 1) > least)
        {
            to++;
        }

        var contact = Enumerable.Range(from, to - from + 1).MinBy(step => ways[step].Z);
        return new SwordCut((float)from / StepsPerSecond, (float)contact / StepsPerSecond, (to + 1f) / StepsPerSecond);
    }
}
