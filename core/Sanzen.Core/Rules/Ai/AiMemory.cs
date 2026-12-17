using System.Numerics;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// Ciò che un nemico ricorda fra un passo e l'altro (SNZ-21): lo tiene chi lo muove e lo ridà al cervello, che ne restituisce uno nuovo.
/// </summary>
/// <param name="Mode">Che cosa sta facendo.</param>
/// <param name="Point">Il punto che conta: dove ha sentito, dove ha visto per l'ultima volta chi inseguiva.</param>
/// <param name="Target">Chi insegue.</param>
/// <param name="Seconds">Quanto gli resta in allerta o a cercare.</param>
/// <param name="PatrolIndex">Verso quale punto di pattuglia va.</param>
/// <param name="GrudgeSeconds">Inseguendo chi l'ha colpito: per quanto ancora non rinuncia, nemmeno oltre <c>senses.giveUpDistance</c>.</param>
/// <param name="RetreatSeconds">Combattendo (SNZ-239), per quanto ancora si ritira, ferito; 0 non si ritira.</param>
/// <param name="PauseSeconds">Combattendo (SNZ-239), per quanto ancora non ritira la scelta di ritirarsi (dopo averla fatta, o dopo averla scartata).</param>
/// <param name="Orbit">Combattendo (SNZ-223), da che parte gira attorno al bersaglio: 1 a sinistra, −1 a destra, 0 non ha ancora scelto.</param>
public sealed record AiMemory(AiMode Mode, Vector3 Point = default, Guid Target = default, double Seconds = 0, int PatrolIndex = 0, double GrudgeSeconds = 0, int Orbit = 0, double RetreatSeconds = 0, double PauseSeconds = 0)
{
    /// <summary>Appena comparso: fermo al suo posto.</summary>
    public static AiMemory Start { get; } = new(AiMode.Idle);
}
