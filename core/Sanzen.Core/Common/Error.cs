namespace Sanzen.Core.Common;

/// <summary>
/// Un esito atteso che non è riuscito (ARCHITETTURA §9.2): un codice stabile, che la UI traduce con la
/// chiave <c>error.&lt;codice&gt;</c>, e il dettaglio coi valori del caso.
/// </summary>
public record Error(string Code, string Detail)
{
    public override string ToString() => $"{Code}: {Detail}";
}
