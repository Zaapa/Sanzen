using System;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;

namespace Sanzen.World;

/// <summary>
/// Fa entrare in partita i manichini d'allenamento di un luogo appena costruito (SNZ-134). Quali e dove lo dice il suo
/// <c>.livello</c>: ognuno è un pezzo, e il suo numero nel luogo gli dà la stessa identità su ogni PC.
/// </summary>
/// <param name="simulation">La simulazione di questo PC.</param>
/// <param name="events">I fatti: i colpi, anche quelli detti dall'ospite.</param>
/// <param name="placeOf">Dove si vede chi combatte.</param>
public sealed class TrainingDummies(Simulation simulation, GameEvents events, Func<Guid, Vector3?> placeOf)
{
    /// <summary>I manichini di <paramref name="level"/>, che è già nella scena.</summary>
    /// <param name="level">Il luogo costruito.</param>
    /// <param name="key">Che cosa distingue questa copia del luogo, uguale su ogni PC.</param>
    /// <param name="locationId">Il luogo, come lo dicono i personaggi.</param>
    public void Enter(LevelPlace level, string key, string locationId)
    {
        ArgumentNullException.ThrowIfNull(level);
        var index = 0;
        foreach (var dummy in level.GetChildren().OfType<TrainingDummy>())
        {
            dummy.Enter(TrainingTarget.Create(TrainingTarget.IdOf(key, index++)), simulation, events, locationId, placeOf);
        }
    }
}
