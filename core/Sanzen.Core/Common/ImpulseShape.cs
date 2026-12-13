namespace Sanzen.Core.Common;

/// <summary>
/// Com'è fatto uno slancio (SNZ-119): parte a una velocità, resta veloce, e frena piano fino a un'altra. Le velocità sono
/// parti di quella di corsa di chi lo fa, così vale per ogni personaggio. La strada è la stessa a ogni ritmo di passi, e
/// la stessa funzione la usano chi si muove e l'ospite che controlla.
/// </summary>
/// <param name="StartShare">A che parte della corsa parte: 1 è proprio la corsa.</param>
/// <param name="EndShare">A che parte finisce, non più in fretta di come parte.</param>
/// <param name="Seconds">Quanto dura.</param>
/// <param name="RestSeconds">Quanto passa, dalla fine, prima di uno slancio nuovo.</param>
public readonly record struct ImpulseShape(float StartShare, float EndShare, float Seconds, float RestSeconds)
{
    /// <summary>La velocità dopo <paramref name="time"/> secondi, in parti della corsa.</summary>
    public float SpeedAt(float time)
    {
        var done = DoneAt(time);
        return StartShare + ((EndShare - StartShare) * done * done * (3f - (2f * done)));
    }

    /// <summary>La strada fra due istanti dello slancio, in secondi di corsa: per la velocità di corsa, sono metri. Finito, non se ne fa più.</summary>
    public float Distance(float from, float to) => DistanceTo(to) - DistanceTo(from);

    private float DistanceTo(float time)
    {
        var done = DoneAt(time);
        var slower = (done * done * done) - (done * done * done * done / 2f);
        return Seconds * ((StartShare * done) + ((EndShare - StartShare) * slower));
    }

    private float DoneAt(float time) => Seconds > 0f ? Math.Clamp(time / Seconds, 0f, 1f) : 1f;
}
