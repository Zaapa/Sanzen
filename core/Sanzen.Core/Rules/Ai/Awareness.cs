using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// L'icona sopra un nemico che sta per notarci (SNZ-222): il segno e quanto è piena, da 0 a 1. La decide chi fa pensare il nemico, dal suo
/// cervello (<see cref="AiMemory"/>): calmo, di pattuglia o di ritorno non ha icona; in allerta si riempie fino a <c>enemies.awareness.alertFill</c>,
/// andando a vedere fino a <c>investigateFill</c>; quando ci ha scoperti è piena e cambia segno; cercando si svuota col tempo della ricerca. È
/// l'attenzione del nemico verso il gruppo, la stessa per tutti: chi gioca la vede entro <c>showDistance</c> dal suo personaggio
/// (<see cref="IsShownAt"/>). Per viaggiare sta in un byte (<see cref="Pack"/>).
/// </summary>
/// <param name="Sign">Il segno.</param>
/// <param name="Fill">Quanto è piena, da 0 a 1.</param>
public readonly record struct Awareness(AwarenessSign Sign, double Fill)
{
    /// <summary>Nessuna icona.</summary>
    public static Awareness None => default;

    // Il segno nei due bit alti, quanto è piena nei sei bassi.
    private const int SignShift = 6;
    private const int FillSteps = (1 << SignShift) - 1;

    /// <summary>L'icona di un nemico che ricorda <paramref name="memory"/>.</summary>
    public static Awareness Of(AiMemory memory, EnemyParameters enemies)
    {
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(enemies);
        var icon = enemies.Awareness;
        return memory.Mode switch
        {
            AiMode.Alert => new Awareness(AwarenessSign.Noticing, icon.AlertFill * Elapsed(memory.Seconds, enemies.AlertSeconds)),
            AiMode.Investigate => new Awareness(AwarenessSign.Noticing, icon.AlertFill + ((icon.InvestigateFill - icon.AlertFill) * Elapsed(memory.Seconds, enemies.SearchSeconds))),
            AiMode.Chase => new Awareness(AwarenessSign.Alarmed, 1),
            AiMode.Search => new Awareness(AwarenessSign.Searching, 1 - Elapsed(memory.Seconds, enemies.SearchSeconds)),
            _ => None,
        };
    }

    /// <summary>Se chi gioca la vede, col suo personaggio a <paramref name="distance"/> metri dal nemico.</summary>
    public bool IsShownAt(double distance, EnemyAwarenessParameters awareness)
    {
        ArgumentNullException.ThrowIfNull(awareness);
        return Sign != AwarenessSign.None && distance <= awareness.ShowDistance;
    }

    /// <summary>In un byte: il segno nei due bit alti, quanto è piena nei sei bassi (64 gradini).</summary>
    public byte Pack() => (byte)(((int)Sign << SignShift) | (int)Math.Round(Math.Clamp(Fill, 0, 1) * FillSteps));

    /// <summary>Dal byte di <see cref="Pack"/>.</summary>
    public static Awareness Unpack(byte packed) => new((AwarenessSign)(packed >> SignShift), (double)(packed & FillSteps) / FillSteps);

    // Quanto del tempo di una fase è passato, da 0 a 1, dai secondi che restano su quelli che dura.
    private static double Elapsed(double secondsLeft, double totalSeconds) => totalSeconds > 0 ? Math.Clamp(1 - (secondsLeft / totalSeconds), 0, 1) : 1;
}
