using System;
using Godot;
using Sanzen.Core.Common;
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
    private Hurtbox? _hurtbox;
    private bool _isLow;
    private ImpulseKind _impulse;
    private bool _isAirborne;
    private byte _jumps;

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

    /// <summary>Di quanto si abbassa chi si accovaccia, in metri (SNZ-112): lo dice chi ha i parametri del movimento.</summary>
    public float CrouchDrop { get; set; }

    /// <summary>Di quanto è abbassato a schermo adesso, in metri: scende e risale con la posa.</summary>
    public float Lowered => CrouchDrop * (Animator.Motion?.LowWeight ?? 0f);

    /// <summary>Se il giocatore è accovacciato: si abbassano ciò che si vede e ciò che si colpisce. Viaggia con la posizione.</summary>
    public bool IsLow
    {
        get => _isLow;
        set
        {
            if (value != _isLow)
            {
                _isLow = value;
                Animator.IsLow = value;
                (_hurtbox ??= GetNode<Hurtbox>("Hurtbox")).Lower(value ? CrouchDrop : 0f);
            }
        }
    }

    /// <summary>Lo slancio che sta facendo (SNZ-119): viaggia con la posizione.</summary>
    public ImpulseKind Impulse
    {
        get => _impulse;
        set
        {
            if (value != _impulse)
            {
                _impulse = value;
                (Animator.IsSliding, Animator.IsDashing) = (value == ImpulseKind.Slide, value == ImpulseKind.Dash);
            }
        }
    }

    /// <summary>Se è per aria (SNZ-118): viaggia con la posizione.</summary>
    public bool IsAirborne
    {
        get => _isAirborne;
        set
        {
            if (value != _isAirborne)
            {
                _isAirborne = value;
                Animator.IsAirborne = value;
            }
        }
    }

    /// <summary>Quanti salti ha fatto: viaggia con la posizione, e se cambia ne comincia uno. Si dice dopo <see cref="IsAirborne"/>.</summary>
    public byte Jumps
    {
        get => _jumps;
        set
        {
            if (value != _jumps && _isAirborne)
            {
                Animator.PlayJump();
            }

            _jumps = value;
        }
    }

    /// <summary>Se ha l'arma estratta: viaggia con la posizione.</summary>
    public bool IsWeaponDrawn
    {
        get => Animator.IsWeaponDrawn;
        set => Animator.IsWeaponDrawn = value;
    }

    /// <summary>Se tiene lo scudo alzato (SNZ-190), come l'ha deciso l'ospite: viaggia con la posizione.</summary>
    public bool IsGuarding
    {
        get => Animator.IsGuarding;
        set => Animator.IsGuarding = value;
    }

    /// <summary>Se tiene in mano la pergamena con la mappa del dungeon (SNZ-243): posa e pergamena, per gli altri come per sé.</summary>
    public bool IsReadingMap
    {
        get => Animator.IsHoldingMap;
        set => Animator.IsHoldingMap = value;
    }

    /// <summary>
    /// L'ospite dice se è vivo o morto: morendo il corpo cade e resta a terra. Se è già morto la prima volta che se ne sa
    /// qualcosa, è a terra da subito: chi entra dopo non lo vede cadere.
    /// </summary>
    public void ShowLife(bool isDead) => ShowLife(isDead, isDown: false);

    /// <summary>Come <see cref="ShowLife(bool)"/>, e se è KO (SNZ-203): KO cade e resta a terra come da morto, ma striscia.</summary>
    public void ShowLife(bool isDead, bool isDown)
    {
        if ((isDead || isDown) && !_isLifeKnown)
        {
            Animator.LieDown(isDown);
        }
        else
        {
            (Animator.IsDead, Animator.IsDown) = (isDead, isDown);
        }

        _isLifeKnown = true;
    }

    /// <summary>Se il giocatore è KO, come l'ha detto l'ospite (SNZ-203).</summary>
    public bool IsDown => Animator.IsDown;

    /// <summary>È stato colpito: la faccia di dolore (SNZ-147). Una parata perfetta non fa male (SNZ-190).</summary>
    public void ShowHurt() => CharacterFace.Of(this)?.Hurt();

    /// <summary>
    /// Parte il gesto dell'abilità: il suo, se i dati gliene danno uno (<paramref name="gesture"/>, SNZ-299: il turbine), se no il colpo di sempre.
    /// </summary>
    public void ShowAbility(AbilityId abilityId, string? gesture = null)
    {
        if (gesture is not null)
        {
            Animator.PlayAttack(gesture);
        }
        else
        {
            Animator.PlayAttack();
        }

        Sanzen.World.AbilityLooks.Of(this)?.Show(this, abilityId); // i suoi effetti (SNZ-374): l'arrivo del balzo lo dice il suo AbilityCaster
        AbilityUsed?.Invoke(abilityId);
    }
}
