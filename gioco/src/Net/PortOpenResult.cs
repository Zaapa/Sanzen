namespace Sanzen.Net;

/// <summary>L'esito dell'apertura della porta sul router.</summary>
/// <param name="Success">La porta è aperta.</param>
/// <param name="PublicAddress">L'indirizzo pubblico letto dal router, se c'è.</param>
/// <param name="FailureCode">Perché non è riuscita (<see cref="PortOpenFailures"/>), che la UI traduce con <c>error.&lt;codice&gt;</c>; <c>null</c> se è riuscita.</param>
/// <param name="Detail">Che cosa è successo, per il log.</param>
public sealed record PortOpenResult(bool Success, string? PublicAddress, string? FailureCode, string Detail);
