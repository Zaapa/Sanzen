using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Lo stato di un'entità mobile in un istante (T-010): l'istante è in millisecondi sull'orologio di chi
/// lo ha deciso (l'ospite, o il client per il proprio personaggio), la posizione nel mondo e l'imbardata
/// in radianti. <paramref name="IsLow"/> dice se il corpo è basso (accovacciato, SNZ-112): vale per ciò che urta e ciò che si colpisce.
/// <paramref name="Impulse"/> è lo slancio che sta facendo (SNZ-119): una scivolata è sempre bassa.
/// <paramref name="IsAirborne"/> dice se non ha niente sotto i piedi, e serve solo a mostrarlo; <paramref name="Jumps"/> quanti salti ha fatto
/// (SNZ-118, <see cref="Rules.Characters.Jump.Count"/>): quando cambia ne è cominciato un altro. <paramref name="IsDrawn"/> dice se ha l'arma estratta, e serve solo a mostrarlo.
/// <paramref name="IsGuarding"/> dice se tiene lo scudo alzato (SNZ-190): dal client all'ospite è il comando tenuto, che l'ospite fa valere con le sue
/// regole; dall'ospite agli altri è lo scudo come l'ha deciso lui. <paramref name="IsReadingMap"/> dice se tiene in mano la pergamena con la
/// mappa del dungeon (SNZ-243): serve a mostrarlo, e l'ospite non gli fa usare abilità.
/// </summary>
public readonly record struct BodyState(long Stamp, float X, float Y, float Z, float Yaw, bool IsLow = false, ImpulseKind Impulse = ImpulseKind.None, bool IsAirborne = false, byte Jumps = 0, bool IsDrawn = false, bool IsGuarding = false, bool IsReadingMap = false)
{
    /// <summary>Se tutti i numeri sono finiti (uno stato con NaN o infiniti non si accetta).</summary>
    public bool IsFinite => float.IsFinite(X) && float.IsFinite(Y) && float.IsFinite(Z) && float.IsFinite(Yaw);

    /// <summary>La distanza fra le due posizioni.</summary>
    public float DistanceTo(BodyState other)
    {
        var dx = other.X - X;
        var dy = other.Y - Y;
        var dz = other.Z - Z;
        return MathF.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
    }
}
