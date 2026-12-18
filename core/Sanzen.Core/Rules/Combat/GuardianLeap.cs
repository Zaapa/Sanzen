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
    /// Un muro sulla strada del balzo (SNZ-300): il corpo si ferma <see cref="TargetingDef.LandGap"/> metri prima del punto <paramref name="wall"/>
    /// in cui il volo da <paramref name="from"/> a <paramref name="landing"/> lo tocca, sulla stessa linea (e alla quota di quel tratto); mai dietro la
    /// partenza. Il balzo da soli non passa i muri, e chi lo decide (l'ospite per un client) li conta.
    /// </summary>
    public static Vector3 StopAtWall(Vector3 from, Vector3 landing, Vector3 wall, TargetingDef targeting)
    {
        ArgumentNullException.ThrowIfNull(targeting);
        var across = Flat(landing - from);
        var length = across.Length();
        if (length < Same)
        {
            return landing;
        }

        var direction = across / length;
        var kept = Math.Clamp(Vector3.Dot(Flat(wall - from), direction) - (float)targeting.LandGap, 0f, length);
        return Vector3.Lerp(from, landing, kept / length);
    }

    /// <summary>
    /// Sull'ospite, per il balzo di un client (SNZ-300): se <paramref name="at"/>, la posizione che il client dice, sta sul volo da
    /// <paramref name="from"/> verso <paramref name="landing"/>, l'arrivo che ha deciso l'ospite: in piano entro <paramref name="slack"/> metri dalla
    /// linea fra i due, e in quota fra il più basso dei due e il più alto più l'arco, col margine. Un arrivo altrove, alla stessa distanza o oltre un
    /// muro, non è il balzo.
    /// </summary>
    public static bool OnTheWay(Vector3 from, Vector3 landing, Vector3 at, double arcHeight, double slack)
    {
        var across = Flat(landing - from);
        var share = across.LengthSquared() < Same ? 0f : Math.Clamp(Vector3.Dot(Flat(at - from), across) / across.LengthSquared(), 0f, 1f);
        var nearest = from + (across * share);
        var (low, high) = (Math.Min(from.Y, landing.Y) - slack, Math.Max(from.Y, landing.Y) + arcHeight + slack);
        return Flat(at - nearest).Length() <= slack && at.Y >= low && at.Y <= high;
    }

    /// <summary>Se <paramref name="at"/> è arrivato in <paramref name="landing"/>, col margine della rete <paramref name="slack"/>.</summary>
    public static bool Arrived(Vector3 landing, Vector3 at, double slack) => Flat(at - landing).Length() <= slack;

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
