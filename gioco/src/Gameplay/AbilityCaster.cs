using System.Collections.Generic;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Gameplay.Targeting;

namespace Sanzen.Gameplay;

/// <summary>
/// Chi usa le abilità (ARCHITETTURA §11.1 E-2): un nodo figlio del corpo che, per un'abilità, trova i bersagli
/// con la sua forma (<see cref="TargetFinder"/>, dalla posizione del corpo e dalla direzione della mira) e chiede a
/// Sanzen.Core di applicarla (<see cref="AbilityService.Use"/>). Nessuna regola qui.
/// <para>
/// Lo chiama solo chi decide (SNZ-92): da soli questo PC, in rete l'ospite, per il suo personaggio e per la pedina di
/// ogni client, così i bersagli si trovano con lo stesso codice per tutti.
/// </para>
/// </summary>
public partial class AbilityCaster : Node3D
{
    private Simulation? _simulation;

    /// <summary>Il combattente che usa le abilità; <c>null</c> finché il corpo non entra in partita.</summary>
    public Combatant? Caster { get; private set; }

    public void Bind(Simulation simulation, Combatant caster)
    {
        _simulation = simulation;
        Caster = caster;
    }

    /// <summary>Usa <paramref name="abilityId"/> nella direzione <paramref name="aim"/>; <c>null</c> se non è in partita.</summary>
    /// <param name="abilityId">L'abilità.</param>
    /// <param name="aim">La direzione della mira.</param>
    /// <param name="from">Da dove parte; senza, da dove si vede il corpo. La pedina di un client si vede in ritardo, e parte dalla sua ultima posizione buona.</param>
    /// <param name="extraReach">La portata in più della mischia, per un client (<c>combat.remoteReachTolerance</c>).</param>
    /// <param name="earlySeconds">Di quanto la richiesta di un client può anticipare la ricarica (<see cref="AbilityService.Use"/>).</param>
    public Result<AbilityUse>? Cast(AbilityId abilityId, AimDirection aim, Vector3? from = null, double extraReach = 0, double earlySeconds = 0)
    {
        if (_simulation is null || Caster is null || GetParent() is not Node3D body)
        {
            return null;
        }

        var targeting = _simulation.Content.Abilities.Get(abilityId).Targeting.WithMeleeReach(extraReach);
        var targets = TargetFinder.Find(body.GetWorld3D(), from ?? body.GlobalPosition, aim, targeting);
        return _simulation.Abilities.Use(Caster, abilityId, targets, earlySeconds);
    }
}
