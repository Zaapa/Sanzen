using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// L'abilità a colpi in corso di un combattente (SNZ-299, il turbine, <see cref="AbilityDef.Pulses"/>): da quando parte conta il tempo, e a ogni
/// istante dei dati un colpo è dovuto. I colpi li prende chi decide (<see cref="TryTake"/>), che cerca la forma e li fa applicare ad
/// <see cref="AbilityService.Pulse"/>; chi la mostra soltanto (il client, che aspetta l'ospite) ne tiene il tempo e l'andatura, senza colpi.
/// Finché dura si va a <see cref="AbilityDef.PaceShare"/> del passo, senza correre e senza scudo; lo scatto la interrompe, e i colpi che restano
/// non partono (<see cref="Stop"/>), come da morti, da KO e congelati.
/// </summary>
public sealed class AbilityPulses
{
    private AbilityDef? _ability;
    private bool _decides;
    private double _elapsed;

    // Il prossimo colpo da contare, e il prossimo da prendere: quelli in mezzo sono dovuti.
    private int _counted;
    private int _taken;

    /// <summary>Vero mentre dura.</summary>
    public bool IsOn => _ability is not null && _elapsed < _ability.DurationSeconds;

    /// <summary>L'abilità in corso; <c>null</c> se non ce n'è una.</summary>
    public AbilityId? Ability => IsOn ? _ability!.Id : null;

    /// <summary>Da quanti secondi dura quella in corso.</summary>
    public double Elapsed => _elapsed;

    /// <summary>A che parte dell'andatura si va: quella dell'abilità mentre dura, se no tutta.</summary>
    public float PaceShare => IsOn ? (float)_ability!.PaceShare : 1f;

    /// <summary>Vero mentre dura un balzo (SNZ-300, la forma <c>ally</c>): in volo non si fa nient'altro, nemmeno un'altra abilità della classe.</summary>
    public bool IsLeaping => IsOn && _ability!.Targeting.IsLeap;

    /// <summary>Quanti secondi mancano alla fine di quella in corso; 0 se non ce n'è una.</summary>
    public double SecondsLeft => IsOn ? _ability!.DurationSeconds - _elapsed : 0;

    /// <summary>Vero se c'è un colpo dovuto da prendere (<see cref="TryTake"/>).</summary>
    public bool HasDue => _taken < _counted;

    /// <summary>Quanti colpi sono partiti, presi da chi decide, da quando esiste.</summary>
    public int Struck { get; private set; }

    /// <summary>
    /// Parte <paramref name="ability"/>, da adesso; quella di prima, se c'era, finisce lì. Se <paramref name="decides"/>, i suoi colpi saranno dovuti a
    /// chi decide; se no si tiene solo il tempo.
    /// </summary>
    public void Start(AbilityDef ability, bool decides)
    {
        ArgumentNullException.ThrowIfNull(ability);
        if (!ability.IsPulsed)
        {
            throw new ArgumentException($"{ability.Id} non è un'abilità a colpi.", nameof(ability));
        }

        (_ability, _decides, _elapsed, _counted, _taken) = (ability, decides, 0, 0, 0);
    }

    /// <summary>Finisce adesso: i colpi che restano, anche quelli dovuti e non ancora presi, non partono.</summary>
    public void Stop()
    {
        if (_ability is not null)
        {
            _elapsed = Math.Max(_elapsed, _ability.DurationSeconds);
            _taken = _counted;
        }
    }

    /// <summary>Passano <paramref name="seconds"/> secondi: i colpi il cui istante è arrivato diventano dovuti.</summary>
    public void Tick(double seconds)
    {
        if (!IsOn)
        {
            return;
        }

        _elapsed += seconds;
        var pulses = _ability!.Pulses!;
        while (_decides && _counted < pulses.Count && pulses[_counted] <= _elapsed)
        {
            _counted++;
        }
    }

    /// <summary>
    /// Il prossimo colpo dovuto, se ce n'è uno: l'abilità, quale colpo è (da 0) e quanti ne ha. Chi decide lo prende una volta sola, e lo fa applicare.
    /// </summary>
    public bool TryTake(out AbilityId ability, out int pulse, out int pulses)
    {
        if (_ability is null || _taken >= _counted)
        {
            (ability, pulse, pulses) = (default, -1, 0);
            return false;
        }

        (ability, pulse, pulses) = (_ability.Id, _taken, _ability.Pulses!.Count);
        _taken++;
        Struck++;
        return true;
    }
}
