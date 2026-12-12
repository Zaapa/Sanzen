using System;
using Godot;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Gameplay;

/// <summary>
/// La pedina di un altro giocatore (SNZ-92). Qui, e solo qui, si sa che cosa fa in combattimento: <c>MatchCombat</c> lo
/// dice sull'ospite quando decide e sui client quando l'ospite lo annuncia. Chi la anima si aggancia a questi due eventi.
/// </summary>
public partial class PlayerAvatar : Node3D
{
    private bool _isDead;

    /// <summary>Il giocatore ha usato un'abilità, accettata dall'ospite: parte il gesto.</summary>
    public event Action<AbilityId>? AbilityUsed;

    /// <summary>Il giocatore è morto (vero) o è di nuovo vivo (falso).</summary>
    public event Action<bool>? DeathChanged;

    /// <summary>Se il giocatore è morto, come l'ha detto l'ospite; anche per chi entra dopo.</summary>
    public bool IsDead
    {
        get => _isDead;
        set
        {
            if (_isDead != value)
            {
                _isDead = value;
                DeathChanged?.Invoke(value);
            }
        }
    }

    public void ShowAbility(AbilityId abilityId) => AbilityUsed?.Invoke(abilityId);
}
