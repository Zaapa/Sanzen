namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// Quanto rumore fanno i giocatori (<c>noise</c> in <c>parametri.json</c>, SNZ-21): per ogni azione il raggio, in metri, entro cui la
/// sente un nemico con l'udito 1. Le regole sono in <c>Rules/Ai/Noise</c>.
/// </summary>
/// <param name="Step">Camminare.</param>
/// <param name="Run">Correre.</param>
/// <param name="Dash">Lo scatto.</param>
/// <param name="Landing">L'atterraggio di un salto.</param>
/// <param name="Blow">Un colpo che arriva su qualcuno.</param>
/// <param name="Impact">Un proiettile che si pianta o rimbalza.</param>
/// <param name="CrouchShare">La parte del rumore che fa chi è accovacciato, fra 0 e 1 (la furtività vera è SNZ-185).</param>
/// <param name="WallShare">La parte che passa un muro fra il rumore e chi ascolta, fra 0 e 1.</param>
public sealed record NoiseParameters(double Step, double Run, double Dash, double Landing, double Blow, double Impact, double CrouchShare, double WallShare);
