namespace Sanzen.Core.Data.Parameters;

/// <summary>Le interazioni coi marcatori dei luoghi (<c>interaction</c> in <c>parametri.json</c>, SNZ-30, ARCHITETTURA §7.3).</summary>
/// <param name="Reach">Entro quale distanza, in metri del mondo, dal corpo del personaggio compare l'invito; maggiore di 0.</param>
public sealed record InteractionParameters(double Reach);
