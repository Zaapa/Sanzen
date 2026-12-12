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
    private CharacterAnimator? _animator;
    private bool _isLifeKnown;

    /// <summary>Il giocatore ha usato un'abilità, accettata dall'ospite; il gesto è già partito.</summary>
    public event Action<AbilityId>? AbilityUsed;

    /// <summary>Chi anima il corpo.</summary>
    public CharacterAnimator Animator => _animator ??= GetNode<CharacterAnimator>(CharacterAnimator.NodeName);

    /// <summary>Se il giocatore è morto, come l'ha detto l'ospite.</summary>
    public bool IsDead => Animator.IsDead;

    /// <summary>Se ha un'arma indossata: senza, i colpi sono pugni.</summary>
    public bool IsArmed
    {
        get => Animator.IsArmed;
        set => Animator.IsArmed = value;
    }

    /// <summary>
    /// L'ospite dice se è vivo o morto: morendo il corpo cade e resta a terra. Se è già morto la prima volta che se ne sa
    /// qualcosa, è a terra da subito: chi entra dopo non lo vede cadere.
    /// </summary>
    public void ShowLife(bool isDead)
    {
        if (isDead && !_isLifeKnown)
        {
            Animator.LieDown();
        }
        else
        {
            Animator.IsDead = isDead;
        }

        _isLifeKnown = true;
    }

    /// <summary>Parte il gesto dell'abilità; oggi sono tutte colpi, e il gesto è uno.</summary>
    public void ShowAbility(AbilityId abilityId)
    {
        Animator.PlayAttack();
        AbilityUsed?.Invoke(abilityId);
    }
}
