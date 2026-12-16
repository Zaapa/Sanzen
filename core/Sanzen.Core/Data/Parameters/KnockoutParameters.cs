namespace Sanzen.Core.Data.Parameters;

/// <summary>Il KO prima della morte, e i compagni che rianimano (<c>knockout</c> in <c>parametri.json</c>, SNZ-203).</summary>
/// <param name="Seconds">Per quanti secondi si resta KO prima di morire, se nessuno rianima; maggiore di 0.</param>
/// <param name="RescueSeconds">Per quanti secondi un compagno tiene premuto il tasto d'interazione per rianimare; maggiore di 0.</param>
/// <param name="RescueReach">Fino a che distanza, in metri, un compagno rianima chi è KO; maggiore di 0.</param>
/// <param name="RescueHealthShare">La parte della vita massima con cui si rialza chi è rianimato; in (0, 1].</param>
/// <param name="CrawlShare">A che parte dell'andatura del passo si striscia da KO; in (0, 1].</param>
/// <param name="Enemies">
/// Che cosa fanno i nemici con chi è KO: <c>ignore</c> lo lasciano, <c>engaged</c> lo finisce solo chi lo stava già colpendo, <c>always</c> lo
/// finiscono tutti quelli che lo vedono.
/// </param>
public sealed record KnockoutParameters(double Seconds, double RescueSeconds, float RescueReach, double RescueHealthShare, float CrawlShare, string Enemies)
{
    /// <summary>I nemici lasciano chi è KO.</summary>
    public const string EnemiesIgnore = "ignore";

    /// <summary>Lo finisce solo il nemico che lo stava già colpendo.</summary>
    public const string EnemiesEngaged = "engaged";

    /// <summary>Lo finiscono tutti i nemici che lo vedono.</summary>
    public const string EnemiesAlways = "always";

    /// <summary>I valori ammessi di <see cref="Enemies"/>.</summary>
    public static IReadOnlyList<string> EnemyChoices { get; } = [EnemiesIgnore, EnemiesEngaged, EnemiesAlways];
}
