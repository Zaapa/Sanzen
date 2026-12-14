namespace Sanzen.Core.Models;

/// <summary>
/// Un braccio che estrae o ripone la sua arma, per <see cref="DrawMotion"/>: a che punto è del gesto, da 0 (riposta) a 1 (in mano), e che cosa ne
/// segue. Il punto va avanti e indietro e non salta mai: chi è interrotto riparte da dov'è.
/// </summary>
internal sealed class WeaponSide
{
    // Quanta parte del gesto serve perché il braccio ci entri, e perché ne esca.
    private const float EaseShare = 0.2f;

    // In quanto un colpo toglie al braccio il gesto che era a metà, in secondi: quanto ci mette il colpo a prendere il corpo.
    private const float CutSeconds = 0.05f;

    // Quanto del tratto dopo l'uscita serve perché l'arma segua del tutto la mano, e perché il fodero torni al suo posto.
    private const float CatchShare = 0.6f;
    private const float SwingBackShare = 0.7f;

    private float _linear;

    /// <summary>A che punto del gesto la mano è sull'arma, e a che punto l'arma è uscita dal suo posto.</summary>
    public float GripShare { get; set; } = 0.3f;

    /// <inheritdoc cref="GripShare"/>
    public float ClearShare { get; set; } = 0.55f;

    /// <summary>A che punto è, da 0 a 1.</summary>
    public float Progress { get; set; }

    /// <summary>Il punto del gesto che il braccio mostra: quando il gesto è tolto di mezzo resta quello che era.</summary>
    public float Shown { get; private set; }

    /// <summary>Quanto il braccio fa il gesto, da 0 a 1.</summary>
    public float Weight => _linear * _linear * (3f - (2f * _linear));

    /// <summary>Vero da metà della strada in poi: da lì, se il gesto non si può finire, l'arma va in mano.</summary>
    public bool IsInHand => Progress >= (GripShare + ClearShare) / 2f;

    /// <summary>Vero se l'arma è fuori dal suo posto, e la porta la mano.</summary>
    public bool IsClear => Progress >= ClearShare;

    /// <summary>Quanto l'arma è uscita, da 0 a 1.</summary>
    public float Out => Smooth((Progress - GripShare) / (ClearShare - GripShare));

    /// <summary>Quanto segue la mano, da 0 (sta ancora dov'era appesa) a 1.</summary>
    public float Caught => Smooth((Progress - ClearShare) / (CatchShare * (1f - ClearShare)));

    /// <summary>Quanto la mano deve stare sull'arma, da 0 a 1.</summary>
    public float Hold => Smooth((Progress - (0.5f * GripShare)) / (0.5f * GripShare)) * (1f - Caught);

    /// <summary>Quanto ciò a cui è appesa è girato verso la mano, da 0 a 1.</summary>
    public float Lean => Smooth((Progress - (0.4f * GripShare)) / ((0.6f * GripShare) + (0.4f * (ClearShare - GripShare))))
        * (1f - Smooth((Progress - ClearShare) / (SwingBackShare * (1f - ClearShare))));

    /// <summary>Va verso un capo o l'altro in <paramref name="whole"/> secondi per tutta la strada.</summary>
    public void Go(bool isDrawn, float seconds, float whole) =>
        Progress = whole <= 0f ? (isDrawn ? 1f : 0f) : Math.Clamp(Progress + ((isDrawn ? seconds : -seconds) / whole), 0f, 1f);

    /// <summary>Dopo ogni passo: quanto il braccio fa il gesto, se lo può fare.</summary>
    public void Settle(bool canGesture, float seconds)
    {
        var wanted = canGesture ? Math.Min(1f, Math.Min(Progress, 1f - Progress) / EaseShare) : 0f;
        Shown = wanted > 0f ? Progress : Shown;
        _linear = Math.Max(wanted, _linear - (seconds / CutSeconds));
    }

    public void Forget() => _linear = 0f;

    public static float Smooth(float share)
    {
        var clamped = Math.Clamp(share, 0f, 1f);
        return clamped * clamped * (3f - (2f * clamped));
    }
}
