namespace Sanzen.Core.Events;

/// <summary>
/// È cominciato un giorno nuovo, a mezzanotte (ARCHITETTURA §11.3, SNZ-23). Ciò che succede una volta al giorno si
/// sottoscrive qui, in <c>SimulationBuilder</c>: il calendario non conosce chi lo ascolta.
/// </summary>
/// <param name="GameDay">Il giorno che comincia; il primo della partita è 1, e per quello l'evento non c'è.</param>
public sealed record DayStarted(int GameDay) : IDomainEvent;
