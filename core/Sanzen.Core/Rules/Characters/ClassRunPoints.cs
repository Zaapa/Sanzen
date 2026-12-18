using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// La regola dei punti di classe a fine run (SNZ-347, docs/proposte/ALBERI_CLASSE.md §3, D-96): <c>perFloor</c> per piano nuovo, uno ogni
/// <c>killsPerPoint</c> nemici per difetto, <c>boss</c> per il boss vinto. Chi esce vivo ha in più <c>exitBonus</c>, ma solo se la run ha già
/// dato qualcosa; chi muore, anche divorato dal reset, tiene la parte <c>deathShare</c> per difetto, senza bonus. Tutti i numeri sono dei parametri.
/// </summary>
public static class ClassRunPoints
{
    /// <summary>I punti di piani, nemici e boss della run, prima di come finisce.</summary>
    public static int Earned(ClassRun run, ClassPointsParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var earned = ((long)Math.Max(0, run.Floors) * parameters.PerFloor) + (Math.Max(0, run.Kills) / Math.Max(1, parameters.KillsPerPoint)) + (run.Boss ? parameters.Boss : 0);
        return (int)Math.Min(earned, int.MaxValue);
    }

    /// <summary>I punti che la run dà alla sua classe, finita come dice <paramref name="ending"/>.</summary>
    public static int Of(ClassRun run, RunEnding ending, ClassPointsParameters parameters)
    {
        var earned = Earned(run, parameters);
        if (earned == 0)
        {
            return 0;
        }

        return ending == RunEnding.Exit
            ? (int)Math.Min((long)earned + parameters.ExitBonus, int.MaxValue)
            : (int)Math.Floor(earned * parameters.DeathShare);
    }
}
