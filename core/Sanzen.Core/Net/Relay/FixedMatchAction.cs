namespace Sanzen.Core.Net.Relay;

/// <summary>Che cosa il server dedicato manda ora al relay per la partita fissa (<see cref="FixedMatchPlan.Next"/>).</summary>
public enum FixedMatchAction
{
    None,

    /// <summary><c>CLAIM</c>, insieme alla domanda della versione (<c>PROBE</c>).</summary>
    Claim,

    /// <summary><c>RENEW</c> col gettone corrente.</summary>
    Renew,
}
