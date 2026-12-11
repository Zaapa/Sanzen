using System;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;

namespace Sanzen.Gameplay;

/// <summary>
/// Ciò che serve a un luogo per far giocare il personaggio di questo PC (T-014): la simulazione col suo
/// stato, i fatti per la UI, il personaggio e il luogo dove si trova, e come salvare la partita.
/// </summary>
/// <param name="Simulation">La simulazione, col suo stato della partita.</param>
/// <param name="Events">I fatti della simulazione verso la UI.</param>
/// <param name="CharacterId">Il personaggio del giocatore di questo PC.</param>
/// <param name="LocationId">Il luogo in cui si trova, come in <c>characters[].location.locationId</c>.</param>
/// <param name="Save">Salva la partita con lo stato di adesso.</param>
public sealed record LocalPlay(Simulation Simulation, GameEvents Events, Guid CharacterId, string LocationId, Func<Result<Campaign>> Save);
