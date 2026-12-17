using System.Numerics;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// L'aggancio di chi tiene premuto l'attacco di mischia (SNZ-267). Finché il tasto è tenuto e non c'è un nemico agganciato, si cerca il nemico vivo
/// più vicino davanti (nell'arco di <see cref="CombatParameters.LockOnArcDegrees"/> attorno allo sguardo, con la convenzione di
/// <see cref="MeleeArc.Forward"/>) entro <see cref="CombatParameters.LockOnRange"/>. Agganciato, lo si tiene ovunque sia, anche alle spalle, finché
/// il tasto è tenuto, è vivo, c'è ancora e sta entro <see cref="CombatParameters.LockOnKeepRange"/>. Sciolto perché è morto, sparito o lontano,
/// non se ne cerca un altro finché non si rilascia e si ripreme: la camera non salta da sola su un nemico nuovo.
/// <para>Solo il chi: la camera, il corpo che si gira e il segno li fa il gioco. Niente si crea a ogni passo.</para>
/// </summary>
public sealed class LockOn(CombatParameters parameters)
{
    private readonly CombatParameters _parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));

    // Sciolto durante questa pressione: non si cerca più fino al rilascio.
    private bool _spent;

    /// <summary>Il nemico agganciato, o <c>null</c>.</summary>
    public Guid? Target { get; private set; }

    /// <summary>
    /// Un passo: col tasto tenuto (<paramref name="isHeld"/>), da <paramref name="from"/> guardando con l'angolo <paramref name="yaw"/> (radianti), fra i
    /// nemici <paramref name="candidates"/>. Ritorna il nemico agganciato adesso, o <c>null</c>.
    /// </summary>
    public Guid? Step(bool isHeld, Vector3 from, float yaw, IReadOnlyList<LockOnCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        if (!isHeld)
        {
            (Target, _spent) = (null, false);
            return null;
        }

        if (Target is { } target)
        {
            if (!Keeps(target, from, candidates))
            {
                (Target, _spent) = (null, true);
            }

            return Target;
        }

        if (!_spent)
        {
            Target = Nearest(from, yaw, candidates);
        }

        return Target;
    }

    private bool Keeps(Guid target, Vector3 from, IReadOnlyList<LockOnCandidate> candidates)
    {
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (candidate.Id == target)
            {
                return candidate.IsAlive && Vector3.Distance(from, candidate.Position) <= _parameters.LockOnKeepRange;
            }
        }

        return false;
    }

    private Guid? Nearest(Vector3 from, float yaw, IReadOnlyList<LockOnCandidate> candidates)
    {
        Guid? nearest = null;
        var best = double.MaxValue;
        var origin = new Vector2(from.X, from.Z);
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            var distance = Vector3.Distance(from, candidate.Position);
            if (candidate.IsAlive && distance <= _parameters.LockOnRange && distance < best
                && MeleeArc.IsWithinArc(origin, yaw, new Vector2(candidate.Position.X, candidate.Position.Z), _parameters.LockOnArcDegrees))
            {
                (nearest, best) = (candidate.Id, distance);
            }
        }

        return nearest;
    }
}
