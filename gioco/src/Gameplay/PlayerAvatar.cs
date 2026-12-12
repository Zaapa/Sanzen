using System;
using Godot;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Gameplay;

/// <summary>
/// La pedina di un altro giocatore (SNZ-92). Qui, e solo qui, si sa che cosa fa in combattimento: <c>MatchCombat</c> lo
/// dice sull'ospite quando decide e sui client quando l'ospite lo annuncia, e la pedina lo passa a chi anima il corpo
/// (<see cref="CharacterAnimator"/>).
/// </summary>
public partial class PlayerAvatar : Node3D
{
    /// <summary>Il giocatore ha usato un'abilità, accettata dall'ospite; il gesto è già partito.</summary>
    public event Action<AbilityId>? AbilityUsed;

    /// <summary>Chi anima il corpo.</summary>
    public CharacterAnimator Animator => GetNode<CharacterAnimator>(CharacterAnimator.NodeName);

    /// <summary>Se il giocatore è morto, come l'ha detto l'ospite: il corpo cade e resta a terra; anche per chi entra dopo.</summary>
    public bool IsDead
    {
        get => Animator.IsDead;
        set => Animator.IsDead = value;
    }

    /// <summary>Se ha un'arma indossata: senza, i colpi sono pugni.</summary>
    public bool IsArmed
    {
        get => Animator.IsArmed;
        set => Animator.IsArmed = value;
    }

    /// <summary>Parte il gesto dell'abilità; oggi sono tutte colpi, e il gesto è uno.</summary>
    public void ShowAbility(AbilityId abilityId)
    {
        Animator.PlayAttack();
        AbilityUsed?.Invoke(abilityId);
    }
}
