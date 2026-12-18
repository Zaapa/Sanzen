using System.Numerics;

namespace Sanzen.Core.Events;

/// <summary>
/// Un colpo ha spinto via qualcuno (SNZ-299, l'effetto <c>knockback</c>): chi lo muove (sul PC che decide, il nemico) lo porta di
/// <paramref name="Metres"/> metri in <paramref name="Seconds"/> secondi, in piano, lontano da <paramref name="From"/>.
/// </summary>
/// <param name="TargetId">Chi è spinto.</param>
/// <param name="SourceId">Chi l'ha colpito.</param>
/// <param name="Metres">Di quanto.</param>
/// <param name="Seconds">In quanto tempo.</param>
/// <param name="From">Da dove è partito il colpo: la spinta va dritta lontano da qui.</param>
public sealed record CombatantKnockedBack(Guid TargetId, Guid SourceId, double Metres, double Seconds, Vector3 From) : IDomainEvent;
