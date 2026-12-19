using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Gli stati di un combattente (SNZ-298, docs/ABILITA_CLASSE.md §1.3): provocato, in fiamme, congelato, temprato, rallentato, il gelo del boss e
/// protetto. Li mettono le abilità (il balzo del protettore, le frecce di fuoco e di ghiaccio) e li decide chi decide: l'ospite, o da soli questo PC.
/// Uno per tipo: <b>non si sommano, si rinnovano</b>. Il fuoco e il ghiaccio si annullano: la bruciatura scongela, il ghiaccio spegne il fuoco.
/// <para>
/// La resistenza dello stadio (<see cref="Resist"/>, <c>statusResist</c> in <c>specie.json</c>) toglie la sua parte di durata; il boss
/// (<see cref="Rank"/>, D5) non si congela pieno: il ghiaccio gli dà le cariche del gelo e all'ultima lo ferma per poco, poi per un po' lo rallenta
/// soltanto. La bruciatura fa il suo danno a ogni colpo (<see cref="Damage"/>), e conta come un colpo di chi l'ha messa.
/// </para>
/// <para>
/// Ogni cambio che non è il tempo che passa alza <see cref="Version"/>: chi decide manda a tutti gli stati com'erano (<see cref="Snapshot"/>) quando
/// cambia, e chi guarda li rimette (<see cref="Show"/>) e li lascia scendere col tempo, senza danno.
/// </para>
/// </summary>
public sealed class CombatStatuses
{
    // Un istante: un colpo della bruciatura che cade alla fine vale ancora.
    private const double Instant = 1e-6;

    // La bruciatura: chi l'ha messa e dove dire i suoi colpi (null su chi guarda soltanto), ogni quanto colpisce e quanto manca al prossimo.
    private Combatant? _burnBy;
    private Action<IDomainEvent>? _burnPublish;
    private double _burnTickSeconds;
    private double _burnTickLeft;

    // Chi ha provocato e chi protegge (SNZ-300), dove gli stati si decidono: la provocazione finisce se lui va KO o muore, la protezione anche se si
    // allontana oltre _shelterKeep o smette di proteggere. Su chi guarda soltanto restano null.
    private Combatant? _tauntBy;
    private Combatant? _shelterBy;
    private double _shelterKeep = double.PositiveInfinity;

    // Quanto resterà temprato alla fine del congelamento, e quanto toglie ogni carica del gelo.
    private double _temperAfter;
    private double _chillShare;

    /// <summary>Il rango di chi li porta: un boss li prende a modo suo (D5).</summary>
    public StageRank Rank { get; internal set; }

    /// <summary>Quanto resiste chi li porta: la parte di durata che ognuno perde.</summary>
    public StatusResistDef Resist { get; internal set; } = StatusResistDef.None;

    /// <summary>Sale a ogni stato messo, rinnovato, finito o tolto, e a ogni <see cref="Show"/>: il tempo che passa non lo cambia.</summary>
    public int Version { get; private set; }

    /// <summary>I secondi di provocazione che restano; 0 se non è provocato.</summary>
    public double TauntSeconds { get; private set; }

    /// <summary>Chi l'ha provocato: lo insegue e attacca soltanto lui; <c>null</c> se non è provocato.</summary>
    public Guid? TauntedBy { get; private set; }

    /// <summary>I secondi di bruciatura che restano; 0 se non brucia.</summary>
    public double BurnSeconds { get; private set; }

    /// <summary>I punti di ogni colpo della bruciatura: il più alto fra quelle che l'hanno rinnovata.</summary>
    public int BurnDamage { get; private set; }

    /// <summary>I secondi di congelamento che restano: non si muove, non attacca, non schiva. 0 se non è congelato.</summary>
    public double FrozenSeconds { get; private set; }

    /// <summary>I secondi in cui è ancora temprato: il ghiaccio non lo congela, lo rallenta (o, sul boss, gli dà solo il gelo). 0 se non lo è.</summary>
    public double TemperedSeconds { get; private set; }

    /// <summary>I secondi di rallentamento da temprato che restano; 0 se non è rallentato.</summary>
    public double SlowSeconds { get; private set; }

    /// <summary>Quanto toglie il rallentamento da temprato al passo e al ritmo; 0 se non è rallentato.</summary>
    public double SlowShare { get; private set; }

    /// <summary>Le cariche del gelo (solo il boss); 0 se non ne ha.</summary>
    public int ChillStacks { get; private set; }

    /// <summary>I secondi del gelo che restano; finiti, le cariche tornano a zero.</summary>
    public double ChillSeconds { get; private set; }

    /// <summary>I secondi in cui un compagno lo protegge ancora; 0 se non è protetto.</summary>
    public double ShelterSeconds { get; private set; }

    /// <summary>Chi lo protegge; <c>null</c> se nessuno.</summary>
    public Guid? ShelteredBy { get; private set; }

    /// <summary>
    /// I secondi che restano al bere una pozione (SNZ-383, <see cref="Potions"/>): intanto si va più piano e non si attacca, e si vede la fialetta alla
    /// bocca. Un colpo non lo interrompe; da KO o da morti finisce. 0 se non beve.
    /// </summary>
    public double DrinkSeconds { get; private set; }

    public bool IsTaunted => TauntSeconds > 0;

    public bool IsBurning => BurnSeconds > 0;

    public bool IsFrozen => FrozenSeconds > 0;

    public bool IsTempered => TemperedSeconds > 0;

    public bool IsSlowed => SlowSeconds > 0;

    public bool IsChilled => ChillStacks > 0;

    public bool IsSheltered => ShelterSeconds > 0;

    public bool IsDrinking => DrinkSeconds > 0;

    /// <summary>Se ha almeno uno stato.</summary>
    public bool IsAny => IsTaunted || IsBurning || IsFrozen || IsTempered || IsSlowed || IsChilled || IsSheltered || IsDrinking;

    /// <summary>
    /// La parte del passo e del ritmo d'attacco che gli resta: 0 congelato, meno del tutto rallentato o col gelo, se no 1. Vale dove gli stati si
    /// decidono; chi guarda soltanto non sa quanto toglie ogni carica.
    /// </summary>
    public double PaceShare => IsFrozen ? 0 : Math.Clamp((1 - SlowShare) * (1 - (ChillStacks * _chillShare)), 0, 1);

    /// <summary>
    /// <paramref name="by"/> lo provoca per <paramref name="seconds"/> secondi: meno la resistenza, e su un boss la parte di
    /// <see cref="StatusParameters.BossTauntShare"/>. Una provocazione nuova riparte da capo, verso chi l'ha messa. Falso se non lo prende (immune).
    /// </summary>
    public bool Taunt(Combatant by, double seconds, StatusParameters status)
    {
        ArgumentNullException.ThrowIfNull(by);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        var lasts = seconds * (Rank == StageRank.Boss ? status.BossTauntShare : 1) * (1 - Resist.Taunt);
        if (!(lasts > 0))
        {
            return false;
        }

        (TauntSeconds, TauntedBy, _tauntBy) = (lasts, by.Id, by);
        Version++;
        return true;
    }

    /// <summary>La provocazione finisce prima (chi l'ha messa va KO o muore).</summary>
    public void EndTaunt()
    {
        if (IsTaunted)
        {
            (TauntSeconds, TauntedBy, _tauntBy) = (0, null, null);
            Version++;
        }
    }

    /// <summary>
    /// <paramref name="by"/> lo mette in fiamme: per <paramref name="seconds"/> secondi, meno la resistenza, un colpo ogni <paramref name="tickSeconds"/> da
    /// <paramref name="damagePerTick"/> punti, detto a <paramref name="publish"/>. Rinnovata, riparte da capo e tiene il danno più alto; il ritmo dei colpi
    /// resta. Scongela chi è congelato. Falso se non la prende (immune).
    /// </summary>
    public bool Burn(Combatant by, int damagePerTick, double seconds, double tickSeconds, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(by);
        ArgumentNullException.ThrowIfNull(publish);
        ArgumentOutOfRangeException.ThrowIfNegative(damagePerTick);
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tickSeconds);
        var lasts = seconds * (1 - Resist.Burn);
        if (!(lasts > 0))
        {
            return false;
        }

        if (IsFrozen)
        {
            Thaw();
        }

        if (IsBurning)
        {
            BurnDamage = Math.Max(BurnDamage, damagePerTick);
        }
        else
        {
            (BurnDamage, _burnTickLeft) = (damagePerTick, tickSeconds);
        }

        (BurnSeconds, _burnTickSeconds, _burnBy, _burnPublish) = (lasts, tickSeconds, by, publish);
        Version++;
        return true;
    }

    /// <summary>
    /// Una freccia di ghiaccio, che congela per <paramref name="seconds"/> secondi meno la resistenza (docs/ABILITA_CLASSE.md §5). Spegne il fuoco. Chi è
    /// già congelato resta com'è (non si rinnova); chi è temprato è solo rallentato; il boss prende una carica del gelo, e all'ultima, se non è temprato,
    /// si congela per <see cref="StatusParameters.BossFreezeSeconds"/> e le cariche ripartono (D5). Dopo un congelamento è temprato. L'esito dice com'è
    /// andata.
    /// </summary>
    public FreezeOutcome Freeze(double seconds, StatusParameters status)
    {
        ArgumentNullException.ThrowIfNull(status);
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        var share = 1 - Resist.Freeze;
        if (!(share > 0))
        {
            return FreezeOutcome.Resisted;
        }

        var outcome = Rank == StageRank.Boss ? Chill(share, status)
            : IsFrozen ? FreezeOutcome.Unchanged
            : IsTempered ? Slow(status.TemperedSlow, status.TemperedSlowSeconds * share)
            : Congeal(seconds * share, status.TemperedSeconds);
        if (IsBurning)
        {
            PutOut();
        }

        Version++;
        return outcome;
    }

    /// <summary>
    /// <paramref name="by"/> lo protegge per <paramref name="seconds"/> secondi, finché i due restano entro <paramref name="keepMetres"/> metri e
    /// <paramref name="by"/> protegge (<see cref="Combatant.IsWarding"/>, SNZ-300): una protezione nuova riparte da capo, con chi l'ha messa. Messa da
    /// chi la porta, è la sua: lo scudo alzato da solo, e la protezione dei compagni dura finché dura questa.
    /// </summary>
    public void Shelter(Combatant by, double seconds, double keepMetres = double.PositiveInfinity)
    {
        ArgumentNullException.ThrowIfNull(by);
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(keepMetres);
        if (seconds > 0)
        {
            (ShelterSeconds, ShelteredBy, _shelterBy, _shelterKeep) = (seconds, by.Id, by, keepMetres);
            Version++;
        }
    }

    /// <summary>Comincia a bere una pozione, per <paramref name="seconds"/> secondi (SNZ-383): un bere nuovo riparte da capo.</summary>
    public void Drink(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (seconds > 0)
        {
            DrinkSeconds = seconds;
            Version++;
        }
    }

    /// <summary>Il bere finisce prima (da KO).</summary>
    public void EndDrink()
    {
        if (IsDrinking)
        {
            DrinkSeconds = 0;
            Version++;
        }
    }

    /// <summary>La protezione finisce prima (il compagno si allontana, chi protegge attacca, scatta o va KO).</summary>
    public void EndShelter()
    {
        if (IsSheltered)
        {
            (ShelterSeconds, ShelteredBy, _shelterBy, _shelterKeep) = (0, null, null, double.PositiveInfinity);
            Version++;
        }
    }

    /// <summary>
    /// Chi prende al suo posto un colpo di <paramref name="attacker"/> su <paramref name="owner"/> (SNZ-300): chi lo protegge, se protegge ancora, è in
    /// piedi, è entro la distanza e il colpo lo può ferire; se no <c>null</c>. Lo sa solo dove gli stati si decidono.
    /// </summary>
    internal Combatant? CoverOf(Combatant owner, Combatant attacker) =>
        IsSheltered && _shelterBy is { } guardian && guardian != owner && guardian.IsWarding && !guardian.Health.IsDead && !guardian.Health.IsDown
        && Flat(guardian.Position - owner.Position) <= _shelterKeep && Damage.CanHurt(attacker, guardian) ? guardian : null;

    /// <summary>Gli stati come sono adesso, per chi guarda.</summary>
    public StatusSnapshot Snapshot() =>
        new(TauntSeconds, BurnSeconds, FrozenSeconds, TemperedSeconds, SlowSeconds, ChillStacks, ChillSeconds, ShelterSeconds, ShelteredBy, DrinkSeconds);

    /// <summary>
    /// Su chi guarda: gli stati come li ha detti chi decide. Da qui scendono col tempo, e la bruciatura non fa danno: i colpi li dice chi decide.
    /// </summary>
    public void Show(StatusSnapshot shown)
    {
        TauntSeconds = Math.Max(0, shown.Taunt);
        (TauntedBy, _tauntBy) = (null, null);
        (BurnSeconds, _burnBy, _burnPublish) = (Math.Max(0, shown.Burn), null, null);
        FrozenSeconds = Math.Max(0, shown.Frozen);
        _temperAfter = 0; // il temprato che segue lo dirà chi decide
        TemperedSeconds = Math.Max(0, shown.Tempered);
        SlowSeconds = Math.Max(0, shown.Slowed);
        (ChillStacks, ChillSeconds) = (Math.Max(0, shown.Chill), Math.Max(0, shown.Chilled));
        (ShelterSeconds, ShelteredBy, _shelterBy, _shelterKeep) = (Math.Max(0, shown.Sheltered), shown.ShelteredBy, null, double.PositiveInfinity);
        DrinkSeconds = Math.Max(0, shown.Drinking);
        Version++;
    }

    /// <summary>Passano <paramref name="deltaSeconds"/> secondi, su chi guarda: gli stati scendono, senza danno.</summary>
    public void Tick(double deltaSeconds) => Tick(deltaSeconds, null);

    /// <summary>
    /// Passano <paramref name="deltaSeconds"/> secondi su <paramref name="owner"/>: gli stati scendono, e la bruciatura colpisce quando tocca. Da morto
    /// li perde tutti.
    /// </summary>
    internal void Tick(double deltaSeconds, Combatant? owner)
    {
        if (!(deltaSeconds > 0) || !IsAny)
        {
            return;
        }

        if (owner is { Health.IsDead: true })
        {
            // Un morto non brucia e non resta congelato (SNZ-299, dalla review di SNZ-298): anche dove gli stati si mostrano soltanto.
            Show(default);
            return;
        }

        if (IsBurning)
        {
            BurnFor(deltaSeconds, owner);
        }

        if (owner is not null)
        {
            EndEarly(owner);
        }

        var changed = false;
        if (IsTaunted && (TauntSeconds -= deltaSeconds) <= Instant)
        {
            (TauntSeconds, TauntedBy, _tauntBy, changed) = (0, null, null, true);
        }

        if (IsDrinking && (DrinkSeconds -= deltaSeconds) <= Instant)
        {
            (DrinkSeconds, changed) = (0, true);
        }

        if (IsSheltered && (ShelterSeconds -= deltaSeconds) <= Instant)
        {
            (ShelterSeconds, ShelteredBy, _shelterBy, _shelterKeep, changed) = (0, null, null, double.PositiveInfinity, true);
        }

        // Prima il temprato, poi il congelamento: il temprato che comincia adesso non perde questo passo.
        if (IsTempered && (TemperedSeconds -= deltaSeconds) <= Instant)
        {
            (TemperedSeconds, changed) = (0, true);
        }

        if (IsFrozen && (FrozenSeconds -= deltaSeconds) <= Instant)
        {
            Thaw();
            changed = true;
        }

        if (IsSlowed && (SlowSeconds -= deltaSeconds) <= Instant)
        {
            (SlowSeconds, SlowShare, changed) = (0, 0, true);
        }

        if (ChillSeconds > 0 && (ChillSeconds -= deltaSeconds) <= Instant)
        {
            (ChillSeconds, ChillStacks, changed) = (0, 0, true);
        }

        if (changed)
        {
            Version++;
        }
    }

    // SNZ-300: la provocazione finisce se chi l'ha messa va KO o muore; la protezione propria se chi la porta va KO; quella di un compagno se chi
    // protegge smette, va KO o muore, o se i due si allontanano oltre la distanza: allora smette anche chi protegge (docs/ABILITA_CLASSE.md §2.3).
    private void EndEarly(Combatant owner)
    {
        if (_tauntBy is { } taunter && (taunter.Health.IsDead || taunter.Health.IsDown))
        {
            EndTaunt();
        }

        if (!IsSheltered || _shelterBy is not { } guardian)
        {
            return;
        }

        if (guardian == owner)
        {
            if (owner.Health.IsDown)
            {
                EndShelter();
            }

            return;
        }

        // Solo la protezione del balzo (con la sua distanza) dipende da chi protegge: quella messa da altre regole dura il suo tempo.
        if (double.IsPositiveInfinity(_shelterKeep))
        {
            return;
        }

        var isFar = Flat(guardian.Position - owner.Position) > _shelterKeep;
        if (isFar || !guardian.IsWarding || guardian.Health.IsDead || guardian.Health.IsDown)
        {
            EndShelter();
            if (isFar && guardian.IsWarding)
            {
                guardian.Statuses.EndShelter();
            }
        }
    }

    private static double Flat(System.Numerics.Vector3 offset) => Math.Sqrt((offset.X * offset.X) + (offset.Z * offset.Z));

    // I colpi della bruciatura che cadono in questo passo, finché dura; poi il tempo.
    private void BurnFor(double deltaSeconds, Combatant? owner)
    {
        while (_burnTickLeft <= deltaSeconds + Instant && _burnTickLeft <= BurnSeconds + Instant)
        {
            if (owner is not null && _burnBy is { } by && _burnPublish is { } publish && BurnDamage > 0)
            {
                Damage.Scorch(by, owner, BurnDamage, publish);
            }

            if (!(_burnTickSeconds > 0))
            {
                break; // chi guarda soltanto non sa il ritmo
            }

            _burnTickLeft += _burnTickSeconds;
        }

        _burnTickLeft -= deltaSeconds;
        if ((BurnSeconds -= deltaSeconds) <= Instant)
        {
            PutOut();
        }
    }

    private void PutOut()
    {
        (BurnSeconds, BurnDamage, _burnBy, _burnPublish, _burnTickLeft) = (0, 0, null, null, 0);
        Version++;
    }

    // Finito il congelamento, o sciolto dal fuoco: temprato per il tempo deciso quando si è congelato.
    private void Thaw()
    {
        FrozenSeconds = 0;
        TemperedSeconds = Math.Max(TemperedSeconds, _temperAfter);
        _temperAfter = 0;
        Version++;
    }

    private FreezeOutcome Congeal(double seconds, double temperAfter)
    {
        (FrozenSeconds, _temperAfter) = (seconds, temperAfter);
        return FreezeOutcome.Frozen;
    }

    private FreezeOutcome Slow(double share, double seconds)
    {
        (SlowShare, SlowSeconds) = (share, seconds);
        return FreezeOutcome.Slowed;
    }

    // Il boss (D5): una carica del gelo e il suo tempo rinnovato; all'ultima, se non è temprato né già fermo, si congela e le cariche ripartono.
    private FreezeOutcome Chill(double share, StatusParameters status)
    {
        _chillShare = status.ChillSlowPerStack;
        var stacks = Math.Min(ChillStacks + 1, status.ChillMaxStacks);
        if (stacks >= status.ChillMaxStacks && !IsTempered && !IsFrozen)
        {
            (ChillStacks, ChillSeconds) = (0, 0);
            return Congeal(status.BossFreezeSeconds * share, status.BossTemperedSeconds);
        }

        (ChillStacks, ChillSeconds) = (stacks, status.ChillSeconds * share);
        return FreezeOutcome.Chilled;
    }
}
