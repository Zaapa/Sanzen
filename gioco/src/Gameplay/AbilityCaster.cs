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
/// Rete (non di questa card): oggi tutto succede su questo PC. In multigiocatore il client manderà
/// all'ospite la richiesta «usa l'abilità», e sarà l'ospite a cercare i bersagli e a chiamare
/// <see cref="Cast"/> col combattente del client; la vita la replicherà la rete (ARCHITETTURA §6.1).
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
    public Result<AbilityUse>? Cast(AbilityId abilityId, AimDirection aim)
    {
        if (_simulation is null || Caster is null || GetParent() is not Node3D body)
        {
            return null;
        }

        var ability = _simulation.Content.Abilities.Get(abilityId);
        IReadOnlyList<Combatant> targets = TargetFinder.Find(body, aim, ability.Targeting);
        return _simulation.Abilities.Use(Caster, abilityId, targets);
    }
}
