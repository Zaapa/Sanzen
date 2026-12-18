using System;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;

namespace Sanzen.Gameplay;

/// <summary>
/// Ciò che serve a un luogo per far giocare il personaggio di questo PC (T-014): la simulazione col suo
/// stato, i fatti per la UI, il personaggio e il luogo dove si trova, come salvare la partita e (T-018) ciò che
/// ha addosso, per combattere e bere le pozioni.
/// </summary>
/// <param name="Simulation">La simulazione, col suo stato della partita.</param>
/// <param name="Events">I fatti della simulazione verso la UI.</param>
/// <param name="CharacterId">Il personaggio del giocatore di questo PC.</param>
/// <param name="LocationId">Il luogo in cui si trova, come in <c>characters[].location.locationId</c>.</param>
/// <param name="Save">Salva la partita con lo stato di adesso.</param>
/// <param name="Combat">Chi decide i suoi colpi e le sue pozioni (SNZ-92).</param>
/// <param name="Carried">L'inventario, l'equipaggiamento e la classe del personaggio; senza, il personaggio non combatte.</param>
/// <param name="ProtectionSeconds">Per quanti secondi non subisce danni da quando comincia (il rientro in un dungeon, D-42).</param>
public sealed record LocalPlay(Simulation Simulation, GameEvents Events, Guid CharacterId, string LocationId, Func<Result<Campaign>> Save, ICombatAuthority Combat, CarriedItems? Carried = null, double ProtectionSeconds = 0)
{
    /// <summary>Se questo PC ha un personaggio: il server dedicato (SNZ-291) fa girare la scena senza.</summary>
    public bool HasCharacter => CharacterId != Guid.Empty;

    /// <summary>La scena del server dedicato (SNZ-291): la simulazione, i nemici e i salvataggi di chi decide, senza un personaggio di questo PC.</summary>
    public static LocalPlay WithoutCharacter(Simulation simulation, GameEvents events, string locationId, Func<Result<Campaign>> save, ICombatAuthority combat) =>
        new(simulation, events, Guid.Empty, locationId, save, combat);
}
