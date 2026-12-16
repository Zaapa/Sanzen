namespace Sanzen.Core.Rules.Combat;

/// <summary>L'icona al centro dell'anello del KO (SNZ-210).</summary>
public enum KnockoutIcon
{
    /// <summary>La croce: chi è KO aspetta.</summary>
    Cross,

    /// <summary>Il cuore: un compagno lo sta rianimando.</summary>
    Heart,
}

/// <summary>
/// L'anello del KO (SNZ-210): quanto è pieno (da 0 a 1) e quale icona ha. Da KO si svuota col tempo che resta, con la croce; mentre un compagno
/// rianima si riempie col progresso della rianimazione, col cuore; se si stacca, torna al tempo che resta. Solo il conto: lo disegnano i nodi.
/// </summary>
public readonly record struct KnockoutGauge(double Fill, KnockoutIcon Icon)
{
    /// <summary>L'anello di chi ha <paramref name="secondsLeft"/> secondi su <paramref name="totalSeconds"/>; <paramref name="rescueProgress"/> è il progresso (0-1) di chi lo rianima, <c>null</c> se nessuno.</summary>
    public static KnockoutGauge Of(double secondsLeft, double totalSeconds, double? rescueProgress) =>
        rescueProgress is { } progress
            ? new KnockoutGauge(Math.Clamp(progress, 0, 1), KnockoutIcon.Heart)
            : new KnockoutGauge(totalSeconds > 0 ? Math.Clamp(secondsLeft / totalSeconds, 0, 1) : 0, KnockoutIcon.Cross);
}
