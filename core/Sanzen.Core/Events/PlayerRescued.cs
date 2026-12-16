namespace Sanzen.Core.Events;

/// <summary>Un compagno ha rialzato un personaggio KO (SNZ-203), con la vita di <c>knockout.rescueHealthShare</c>. Lo pubblica solo chi decide.</summary>
/// <param name="CharacterId">Il personaggio rialzato.</param>
/// <param name="RescuerId">Il compagno che l'ha rialzato.</param>
/// <param name="Health">La vita con cui si rialza.</param>
public sealed record PlayerRescued(Guid CharacterId, Guid RescuerId, int Health) : IDomainEvent;
