using System.Numerics;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>Un compagno che il balzo può scegliere (SNZ-300), come lo misura il gioco.</summary>
/// <param name="Id">Il suo combattente.</param>
/// <param name="Position">Dove stanno i suoi piedi, in metri.</param>
/// <param name="IsInClearView">Se fra chi balza e lui non c'è un muro.</param>
public readonly record struct LeapAlly(Guid Id, Vector3 Position, bool IsInClearView);

/// <summary>Dove porta un balzo (SNZ-300): il punto d'arrivo e il compagno scelto, se c'è (<see cref="Ally"/>; senza, il balzo in avanti di D2).</summary>
/// <param name="Landing">Dove si atterra, in metri.</param>
/// <param name="Ally">Il compagno verso cui si balza; <c>null</c> senza compagni a portata.</param>
/// <param name="AllyAt">Dove sta il compagno scelto; senza, il punto d'arrivo.</param>
public readonly record struct LeapPlan(Vector3 Landing, Guid? Ally, Vector3 AllyAt);

/// <summary>
/// Il balzo del protettore (SNZ-300, docs/ABILITA_CLASSE.md §2): verso chi si balza, dove si atterra, come si vola e quanto lontano può arrivare chi
/// lo dice da un altro PC. Solo regole: chi c'è e dove lo misura il gioco (la fisica e i muri), che muove il corpo.
/// <list type="bullet">
/// <item><b>Chi sceglie</b> (§2.1): il compagno vivo (anche KO) più vicino al mirino, cioè con la direzione più vicina a quella della mira, entro
/// <see cref="TargetingDef.Range"/> metri dai piedi ai piedi, senza muri in mezzo e non più di <see cref="TargetingDef.MaxRise"/> metri più in alto;
/// a parità di direzione il più vicino.</item>
/// <item><b>Dove atterra</b>: a <see cref="TargetingDef.LandGap"/> metri dal compagno, dalla parte del nemico più vicino a lui entro la portata; senza
/// nemici, dalla parte da cui si arriva.</item>
/// <item><b>Senza compagni</b> (D2, la persona 18/12): <see cref="TargetingDef.SoloMetres"/> metri in avanti, verso la mira.</item>
/// </list>
/// </summary>
public static class GuardianLeap
{
    // Sotto, due punti sono lo stesso punto.
    private const float Same = 1e-4f;

    /// <summary>
    /// Dove porta il balzo di chi sta in <paramref name="from"/> e mira verso <paramref name="aimYaw"/> (radianti, come i nodi di Godot: 0 è −Z), coi
    /// compagni <paramref name="allies"/> e i nemici <paramref name="foes"/> (dove stanno i piedi) che ha attorno.
    /// </summary>
    public static LeapPlan Plan(Vector3 from, float aimYaw, TargetingDef targeting, IReadOnlyList<LeapAlly> allies, IReadOnlyList<Vector3> foes)
    {
        ArgumentNullException.ThrowIfNull(targeting);
        ArgumentNullException.ThrowIfNull(allies);
        ArgumentNullException.ThrowIfNull(foes);
        if (Choose(from, aimYaw, targeting, allies) is not { } ally)
        {
            var solo = from + (Forward(aimYaw) * (float)targeting.SoloMetres);
            return new LeapPlan(solo, null, solo);
        }

        var side = Nearest(ally.Position, foes, targeting.Range) is { } foe ? Flat(foe - ally.Position) : Flat(from - ally.Position);
        if (side.LengthSquared() < Same)
        {
            side = -Forward(aimYaw); // sopra il compagno: si atterra davanti a lui, dalla parte da cui si arriva
        }

        var landing = ally.Position + (Vector3.Normalize(side) * (float)targeting.LandGap);
        return new LeapPlan(landing with { Y = ally.Position.Y }, ally.Id, ally.Position);
    }

    /// <summary>
    /// Sull'ospite, per il balzo di un client (SNZ-300): se <paramref name="to"/> può essere l'arrivo di un balzo partito da <paramref name="from"/>,
    /// con <paramref name="slack"/> metri di margine per la rete: non più lontano della portata più la distanza dal compagno (o del balzo in avanti), e
    /// non più in alto della salita ammessa.
    /// </summary>
    public static bool Reaches(Vector3 from, Vector3 to, TargetingDef targeting, double slack)
    {
        ArgumentNullException.ThrowIfNull(targeting);
        var most = Math.Max(targeting.Range + targeting.LandGap, targeting.SoloMetres) + slack;
        return Flat(to - from).Length() <= most && to.Y - from.Y <= targeting.MaxRise + slack;
    }

    /// <summary>
    /// La velocità del corpo dopo <paramref name="elapsed"/> secondi di un volo di <paramref name="seconds"/> secondi da <paramref name="from"/> a
    /// <paramref name="to"/>, con l'arco alto <paramref name="arcHeight"/> metri a metà: in piano costante, in verticale la salita e la discesa di
    /// una parabola, più la differenza di quota.
    /// </summary>
    public static Vector3 Velocity(Vector3 from, Vector3 to, double seconds, double arcHeight, double elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        var across = Flat(to - from) / (float)seconds;
        var share = Math.Clamp(elapsed / seconds, 0, 1);
        var up = ((to.Y - from.Y) / seconds) + (4 * arcHeight / seconds * (1 - (2 * share)));
        return across with { Y = (float)up };
    }

    // Il compagno più vicino al mirino, a portata.
    private static LeapAlly? Choose(Vector3 from, float aimYaw, TargetingDef targeting, IReadOnlyList<LeapAlly> allies)
    {
        LeapAlly? chosen = null;
        var (bestTurn, bestDistance) = (double.MaxValue, double.MaxValue);
        for (var index = 0; index < allies.Count; index++)
        {
            var ally = allies[index];
            var way = Flat(ally.Position - from);
            var distance = way.Length();
            if (!ally.IsInClearView || distance > targeting.Range || ally.Position.Y - from.Y > targeting.MaxRise)
            {
                continue;
            }

            var turn = distance < Same ? 0 : Math.Abs(Math.IEEERemainder(Math.Atan2(-way.X, -way.Z) - aimYaw, Math.Tau));
            if (turn < bestTurn - 1e-6 || (Math.Abs(turn - bestTurn) <= 1e-6 && distance < bestDistance))
            {
                (chosen, bestTurn, bestDistance) = (ally, turn, distance);
            }
        }

        return chosen;
    }

    // Il nemico più vicino al compagno, entro la portata; null se nessuno.
    private static Vector3? Nearest(Vector3 at, IReadOnlyList<Vector3> foes, double range)
    {
        Vector3? nearest = null;
        var best = range;
        for (var index = 0; index < foes.Count; index++)
        {
            var distance = Flat(foes[index] - at).Length();
            if (distance <= best)
            {
                (nearest, best) = (foes[index], distance);
            }
        }

        return nearest;
    }

    private static Vector3 Forward(float yaw) => new(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw));

    private static Vector3 Flat(Vector3 offset) => offset with { Y = 0f };
}
