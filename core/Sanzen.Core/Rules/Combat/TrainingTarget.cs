using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Le regole del manichino d'allenamento (SNZ-134): si colpisce come un nemico ma non lo è, non perde vita e non muore, quindi
/// non dà niente. Non passa dalla rete: la sua identità viene dal luogo, uguale per tutti come i suoi dati, e un colpo su di lui
/// arriva a ogni PC coi messaggi della vita.
/// </summary>
public static class TrainingTarget
{
    private const int IdBytes = 16;

    /// <summary>L'identità di quello numero <paramref name="index"/> del luogo <paramref name="place"/>, la stessa su ogni PC.</summary>
    public static Guid IdOf(string place, int index) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes(FormattableString.Invariant($"{place}\n{index}"))).AsSpan(0, IdBytes));

    /// <summary>Il suo combattente. La vita è 1 e resta 1: non la mostra e non la perde.</summary>
    public static Combatant Create(Guid id) =>
        new(id, CombatTeam.Objects, new Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 1 })) { IsUnbreakable = true };

    /// <summary>
    /// Da che parte di chi guarda verso <paramref name="yaw"/> (come in <see cref="MeleeArc.Forward"/>) sta
    /// <paramref name="offset"/>, da lui a chi colpisce, sul piano X–Z. Quattro quarti uguali; chi gli sta addosso è davanti.
    /// </summary>
    public static HitSide SideOf(float yaw, Vector2 offset)
    {
        var forward = MeleeArc.Forward(yaw);
        var ahead = Vector2.Dot(offset, forward);
        var right = Vector2.Dot(offset, new Vector2(-forward.Y, forward.X));
        return MathF.Abs(right) > MathF.Abs(ahead)
            ? right > 0 ? HitSide.Right : HitSide.Left
            : ahead >= 0 ? HitSide.Front : HitSide.Back;
    }
}
