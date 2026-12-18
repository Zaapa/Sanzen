using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La freccia sull'arco di chi tira (SNZ-301, docs/ABILITA_CLASSE.md §6): un'abilità che si incocca (<see cref="Data.Definitions.AbilityDef.Nocks"/>) col
/// comando del suo posto, e che parte col tiro seguente al posto dell'attacco base, per un tiro solo (la persona, 18/12, D3). Ripremendo lo stesso comando
/// si torna alla freccia normale, premendo l'altro si passa all'altra; si incocca anche mentre si tende, e la carica (<see cref="ShotCharge"/>) resta. Non
/// si incocca ciò che adesso non si potrebbe tirare (in ricarica, senza la stamina che costa o con la stamina finita: D4); una freccia incoccata torna
/// nella faretra quando la stamina finisce, da KO o da morti, e riponendo l'arco. Non costa niente finché non parte: la ricarica e la stamina le fa il
/// tiro (<see cref="AbilityService.Use"/>). È lo stato di chi tira, sul suo PC: a chi decide arriva il tiro, con l'abilità che è partita.
/// </summary>
public sealed class ArrowNock
{
    /// <summary>La freccia speciale incoccata; <c>null</c> se sull'arco c'è quella normale.</summary>
    public AbilityId? Nocked { get; private set; }

    /// <summary>
    /// Il comando dell'abilità <paramref name="ability"/>, che si incocca: se è già sull'arco torna nella faretra; se no, se si può tirare adesso
    /// (<paramref name="whyNot"/> nullo, da <see cref="AbilityService.WhyNot"/>), va sull'arco al posto di quella che c'era. L'esito dice com'è andata.
    /// </summary>
    public NockPress Press(AbilityId ability, string? whyNot)
    {
        if (Nocked == ability)
        {
            Nocked = null;
            return NockPress.Unnocked;
        }

        if (whyNot is not null)
        {
            return NockPress.Refused;
        }

        Nocked = ability;
        return NockPress.Nocked;
    }

    /// <summary>
    /// Si rilascia la corda: la freccia che parte. Quella incoccata se si può ancora tirare (<paramref name="whyNotNocked"/> nullo); se no torna nella
    /// faretra e parte la normale, <paramref name="basic"/>, come senza niente sull'arco.
    /// </summary>
    public AbilityId Choose(AbilityId basic, string? whyNotNocked)
    {
        if (Nocked is not { } nocked)
        {
            return basic;
        }

        if (whyNotNocked is null)
        {
            return nocked;
        }

        Nocked = null;
        return basic;
    }

    /// <summary>È partito il tiro di <paramref name="shot"/>: se era la freccia incoccata, l'arco torna a quella normale (D3).</summary>
    public void Shot(AbilityId shot)
    {
        if (Nocked == shot)
        {
            Nocked = null;
        }
    }

    /// <summary>
    /// A ogni passo: la freccia incoccata torna nella faretra se <paramref name="shooter"/> è morto, KO o ha la stamina finita. Vero se è tornata adesso.
    /// </summary>
    public bool Keep(Combatant shooter)
    {
        ArgumentNullException.ThrowIfNull(shooter);
        if (Nocked is null || !(shooter.Health.IsDead || shooter.Health.IsDown || shooter.Stamina is { IsSpent: true }))
        {
            return false;
        }

        Nocked = null;
        return true;
    }

    /// <summary>La freccia incoccata torna nella faretra (riponendo l'arco).</summary>
    public void Drop() => Nocked = null;
}

/// <summary>Com'è andato il comando di una freccia da incoccare (<see cref="ArrowNock.Press"/>).</summary>
public enum NockPress
{
    /// <summary>La freccia è sull'arco.</summary>
    Nocked,

    /// <summary>Era già sull'arco: è tornata nella faretra, e c'è quella normale.</summary>
    Unnocked,

    /// <summary>Adesso non si può tirare: sull'arco resta quella di prima.</summary>
    Refused,
}
