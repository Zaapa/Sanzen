using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Riconosce le azioni che cambiano la faccia di un personaggio (SNZ-152, ARCHITETTURA §7.4 «La faccia») da ciò che ogni PC sa già
/// di lui: il colpo, il salto, il corpo e la vita. Così è uguale per il proprio e per la pedina degli altri, senza messaggi. Quale
/// faccia, e per quanto, lo dicono i dati a <see cref="FaceMotion"/>. Non alloca.
/// </summary>
/// <param name="face">La faccia del personaggio.</param>
/// <param name="parameters">Da quando una caduta è alta e la vita è poca.</param>
public sealed class FaceActions(FaceMotion face, FaceParameters parameters)
{
    private float _highest;
    private bool _isRunJump;
    private int _health;
    private int _mostHealth;

    /// <summary>Dà un colpo.</summary>
    public void Attack() => face.Act(FaceActionDef.Attack);

    /// <summary>Ha raccolto qualcosa.</summary>
    public void PickUp() => face.Act(FaceActionDef.PickUp);

    /// <summary>Salta, andando a <paramref name="speed"/> metri al secondo: di corsa se è più vicino alla sua corsa che al suo passo.</summary>
    public void Jump(float speed, float walkSpeed, float runSpeed)
    {
        _isRunJump = speed > (walkSpeed + runSpeed) / 2f;
        if (_isRunJump)
        {
            face.Act(FaceActionDef.RunJump);
        }
    }

    /// <summary>Come sta il corpo adesso, a ogni fotogramma.</summary>
    /// <param name="isDashing">Se sta scattando.</param>
    /// <param name="isAirborne">Se non ha un pavimento sotto i piedi.</param>
    /// <param name="height">Dov'è, in metri.</param>
    public void Body(bool isDashing, bool isAirborne, float height)
    {
        if (isDashing)
        {
            face.Hold(FaceActionDef.Dash);
        }

        if (!isAirborne)
        {
            (_highest, _isRunJump) = (height, false);
            return;
        }

        _highest = Math.Max(_highest, height);
        if (_isRunJump)
        {
            face.Hold(FaceActionDef.RunJump);
        }

        if (_highest - height >= parameters.HighFallMeters)
        {
            face.Hold(FaceActionDef.HighFall);
        }
    }

    /// <summary>
    /// Quanta vita ha adesso, a ogni passo. Chi era vivo e ne ha di più, con la stessa massima, ha bevuto: oggi niente altro cura.
    /// </summary>
    public void Life(int health, int most)
    {
        if (_health > 0 && health > _health && most == _mostHealth)
        {
            face.Act(FaceActionDef.Potion);
        }

        (_health, _mostHealth) = (health, most);
        if (health > 0 && health <= most * parameters.LowHealthShare)
        {
            face.Hold(FaceActionDef.LowHealth);
        }
    }
}
