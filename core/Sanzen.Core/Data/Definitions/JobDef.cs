using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un job, da <c>gioco/dati/job.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-027 e T-028), con la loro validazione.
/// </summary>
public sealed record JobDef(JobId Id) : IContentDef<JobId>;
