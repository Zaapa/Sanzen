using System.Numerics;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// La schivata di un nemico (SNZ-223): quando un colpo sta per prenderlo, se vede chi lo tira (davanti a sé, entro lo sguardo dei suoi sensi),
/// se non è impegnato in un suo attacco e se la schivata di prima è passata da <see cref="EnemyTactics.DodgeCooldownSeconds"/>, lo schiva con la
/// probabilità <see cref="EnemyTactics.DodgeChance"/>: all'indietro, via da chi colpisce, o di lato. Non schiva mai di continuo. Lo usa chi decide
/// il nemico, con i suoi numeri a caso; qui niente caso, così la prova sceglie.
/// </summary>
/// <param name="tactics">Come combatte lo stadio.</param>
public sealed class DodgeReflex(EnemyTactics tactics)
{
    private readonly EnemyTactics _tactics = tactics ?? throw new ArgumentNullException(nameof(tactics));

    /// <summary>Quanto manca perché possa schivare di nuovo, in secondi; 0 se può.</summary>
    public double CooldownLeft { get; private set; }

    /// <summary>Il tempo passa.</summary>
    public void Step(double seconds)
    {
        if (seconds > 0)
        {
            var left = CooldownLeft - seconds;
            CooldownLeft = left > 1e-9 ? left : 0; // gli avanzi dei passi sommati non lasciano un recupero di un nulla
        }
    }

    /// <summary>
    /// Un colpo di chi sta in <paramref name="attackerAt"/> sta per prendere il nemico in <paramref name="at"/>, girato verso <paramref name="yaw"/>
    /// (0 è −Z). Restituisce dove schiva, una direzione piana lunga 1, o <c>null</c> se non schiva. <paramref name="roll"/> decide se schiva (sotto
    /// <see cref="EnemyTactics.DodgeChance"/>), <paramref name="sideRoll"/> da che parte (sotto <see cref="EnemyTactics.DodgeBackShare"/> all'indietro,
    /// se no di lato, a metà fra destra e sinistra); tutti e due fra 0 e 1.
    /// </summary>
    public Vector3? TryDodge(EnemySenses senses, Vector3 at, float yaw, Vector3 attackerAt, bool isBusy, double roll, double sideRoll)
    {
        ArgumentNullException.ThrowIfNull(senses);
        if (isBusy || CooldownLeft > 0 || roll >= _tactics.DodgeChance || !Sight.Covers(senses, at, yaw, attackerAt))
        {
            return null;
        }

        CooldownLeft = _tactics.DodgeCooldownSeconds;
        var off = new Vector3(at.X - attackerAt.X, 0f, at.Z - attackerAt.Z);

        // Via da chi colpisce; se gli sta addosso, all'indietro rispetto a dove guarda.
        var away = off.LengthSquared() > 1e-6f ? Vector3.Normalize(off) : new Vector3(MathF.Sin(yaw), 0f, MathF.Cos(yaw));
        if (sideRoll < _tactics.DodgeBackShare)
        {
            return away;
        }

        var side = new Vector3(away.Z, 0f, -away.X);
        return (sideRoll - _tactics.DodgeBackShare) / (1 - _tactics.DodgeBackShare) < 0.5 ? side : -side;
    }
}
