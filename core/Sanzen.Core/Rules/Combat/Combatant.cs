using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Stats;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Chi combatte (ARCHITETTURA §11.1 E-2): personaggi, nemici e (dopo la MVP) NPC sono la stessa cosa, coi
/// componenti <see cref="Stats"/>, <see cref="Health"/>, <see cref="Abilities"/> e <see cref="Effects"/>; la
/// differenza è la parte (<see cref="Team"/>) e i valori, non il tipo. Gli effetti e il danno lavorano su
/// questi componenti. Dove si trova lo dice il gioco (<see cref="MoveTo"/>), che muove i corpi.
/// </summary>
public sealed class Combatant
{
    // I colpi che aspettano, dal primo arrivato.
    private readonly List<PendingBlow> _blows = [];
    private readonly List<Guid> _victims = [];

    /// <param name="id">Per un personaggio il suo <c>characterId</c>; per un nemico un'identità nuova.</param>
    /// <param name="team">La parte: i colpi non feriscono chi è della stessa.</param>
    /// <param name="stats">Le statistiche, con le basi e i modificatori delle fonti permanenti.</param>
    /// <param name="abilities">Le abilità che ha.</param>
    public Combatant(Guid id, CombatTeam team, Rules.Stats.Stats stats, IEnumerable<AbilityId>? abilities = null)
    {
        ArgumentNullException.ThrowIfNull(stats);
        Id = id;
        Team = team;
        Stats = stats;
        Health = new Health(stats);
        Abilities = new AbilitySlots(abilities);
        Effects = new ActiveEffects(stats);
        Statuses = new CombatStatuses();
    }

    public Guid Id { get; }

    public CombatTeam Team { get; }

    public Rules.Stats.Stats Stats { get; }

    public Health Health { get; }

    public AbilitySlots Abilities { get; }

    /// <summary>I modificatori a tempo.</summary>
    public ActiveEffects Effects { get; }

    /// <summary>Gli stati (SNZ-298): provocato, in fiamme, congelato, temprato, rallentato, il gelo, protetto.</summary>
    public CombatStatuses Statuses { get; }

    /// <summary>La cura delle pozioni che arriva un po' per volta (SNZ-383).</summary>
    public PotionMending Mending { get; } = new();

    /// <summary>Di un nemico, il rango del suo stadio (SNZ-298): un boss prende gli stati a modo suo. Gli altri sono <see cref="StageRank.Normal"/>.</summary>
    public StageRank Rank
    {
        get => Statuses.Rank;
        init => Statuses.Rank = value;
    }

    /// <summary>Di un nemico, quanto il suo stadio resiste agli stati (SNZ-298); gli altri non resistono.</summary>
    public StatusResistDef StatusResist
    {
        get => Statuses.Resist;
        init => Statuses.Resist = value ?? StatusResistDef.None;
    }

    /// <summary>
    /// L'esperienza che dà a chi è vicino quando muore (solo i nemici): la mette chi crea il nemico, oggi il
    /// gioco per il nemico di prova e domani la definizione della specie (T-021).
    /// </summary>
    public int ExperienceReward { get; init; }

    /// <summary>Di un nemico, la sua specie (SNZ-21); <c>null</c> per chi non è un nemico.</summary>
    public SpeciesId? Species { get; init; }

    /// <summary>Di un nemico, il suo stadio; <c>null</c> per chi non è un nemico.</summary>
    public StageId? Stage { get; init; }

    /// <summary>Di un personaggio, i tags della sua classe (SNZ-21): li porta <c>PlayerKilled</c>.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>I personaggi che ha ucciso, dal primo (SNZ-21): l'evoluzione (T-045) e la memoria della specie (T-046) li leggono.</summary>
    public IReadOnlyList<Guid> Victims => _victims;

    /// <summary>Se i colpi arrivano ma non tolgono vita: non muore mai (il manichino d'allenamento, SNZ-134).</summary>
    public bool IsUnbreakable { get; init; }

    /// <summary>Il luogo in cui si trova, come in <c>characters[].location.locationId</c>; vuoto finché il gioco non lo dice.</summary>
    public string LocationId { get; private set; } = string.Empty;

    /// <summary>Il punto in cui si trova, in metri, nelle coordinate del luogo.</summary>
    public Vector3 Position { get; private set; }

    /// <summary>I secondi in cui non subisce ancora nessun danno (chi rientra in un dungeon, D-42); 0 se non è protetto.</summary>
    public double ProtectedSeconds { get; private set; }

    /// <summary>Da ora non subisce danni per <paramref name="seconds"/> secondi (0 o più); una protezione più lunga già in corso resta.</summary>
    public void Protect(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        ProtectedSeconds = Math.Max(ProtectedSeconds, seconds);
    }

    /// <summary>
    /// Se a vita zero va KO invece di morire (SNZ-203): solo un personaggio con un compagno in piedi nella partita. Lo tiene aggiornato chi decide
    /// (<see cref="Knockouts.Allow"/>, a ogni passo); da soli resta falso, e si muore come prima.
    /// </summary>
    public bool CanGoDown { get; set; }

    /// <summary>
    /// Se i colpi dei nemici lasciano stare questo personaggio quando è KO (SNZ-210, <c>knockout.enemies</c> a <c>ignore</c>): un colpo già partito
    /// o di un altro goblin, che arriva a KO fatto, non fa niente e non lo uccide. Lo tiene aggiornato <see cref="Knockouts.Allow"/>.
    /// </summary>
    public bool SparedWhenDown { get; set; }

    /// <summary>I secondi in cui schiva ancora i colpi (SNZ-113); 0 se non sta schivando.</summary>
    public double DodgeSecondsLeft { get; private set; }

    /// <summary>
    /// Quanto dopo si decide un colpo su di lui, in secondi (SNZ-113): 0 per chi gioca su questo PC. Chi si collega vede tutto in
    /// ritardo, e il suo dash arriva in ritardo: l'ospite aspetta che il colpo lo abbia visto anche lui, e poi vale la regola di tutti.
    /// </summary>
    public double BlowDelaySeconds { get; set; }

    /// <summary>
    /// Il riflesso di un nemico (SNZ-223): un colpo di chi è dato sta per prenderlo, e restituisce per quanti secondi lo schiva (0 se non lo
    /// schiva). Lo mette chi decide il nemico, con <c>Rules/Ai/DodgeReflex</c>; <c>null</c> non schiva mai da sé.
    /// </summary>
    public Func<Combatant, double>? Evade { get; set; }

    /// <summary>
    /// È cominciato un dash: da ora, per <paramref name="seconds"/> secondi, i colpi non gli fanno danno. Ciò che è già arrivato resta. Lo scatto
    /// interrompe l'abilità a colpi in corso (SNZ-299): i colpi che restano non partono.
    /// </summary>
    public void Dodge(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        DodgeSecondsLeft = seconds;
        Pulses.Stop();
        StopWarding(); // e chi protegge smette (SNZ-300)
    }

    /// <summary>L'abilità a colpi in corso (SNZ-299, il turbine): il suo tempo, i colpi dovuti e l'andatura.</summary>
    public AbilityPulses Pulses { get; } = new();

    /// <summary>
    /// Il comando dello scudo è tenuto, o no (SNZ-190, <see cref="ShieldGuard.Hold"/>); durante un'abilità a colpi lo scudo resta giù (SNZ-299); mentre
    /// protegge (<see cref="IsWarding"/>, SNZ-300) è alzato da solo. Senza scudo non fa niente.
    /// </summary>
    public void HoldGuard(bool isHeld)
    {
        _guardHeld = isHeld;
        Guard?.Hold((isHeld || IsWarding) && !Pulses.IsOn);
    }

    // Il comando dello scudo com'era l'ultima volta, e se proteggeva al passo prima: quando smette o comincia lo scudo si rialza o si riabbassa.
    private bool _guardHeld;
    private bool _wasWarding;

    /// <summary>
    /// Vero mentre protegge (SNZ-300, il balzo del protettore): ha su di sé la protezione che ha messo lui (<see cref="CombatStatuses.Shelter"/>), lo
    /// scudo è alzato da solo e i colpi diretti al compagno che protegge li prende lui. Finisce se attacca, usa un'abilità, scatta o va KO.
    /// </summary>
    public bool IsWarding => Statuses.IsSheltered && Statuses.ShelteredBy == Id;

    /// <summary>Smette di proteggere (SNZ-300): attacca, usa un'abilità o scatta. Il compagno protetto smette di esserlo al suo passo.</summary>
    public void StopWarding()
    {
        if (IsWarding)
        {
            Statuses.EndShelter();
        }
    }

    /// <summary>Lo scudo, se la sua classe para (SNZ-190, <c>guard</c> in <c>classi.json</c>); <c>null</c> se no. Spende <see cref="Stamina"/>.</summary>
    public ShieldGuard? Guard { get; init; }

    /// <summary>
    /// La stamina, se la sua classe ne ha (SNZ-246, <c>stamina</c> in <c>classi.json</c>): la spendono i suoi attacchi (<see cref="AbilityService"/>)
    /// e lo scudo; <c>null</c> se no, come per i nemici, e allora gli attacchi non costano.
    /// </summary>
    public StaminaPool? Stamina { get; init; }

    /// <summary>Dove guarda, in radianti, con la convenzione di <see cref="MeleeArc"/> (SNZ-190): lo dice il gioco, come la posizione.</summary>
    public float Yaw { get; private set; }

    /// <summary>I secondi in cui barcolla ancora (SNZ-190): una sua botta è stata parata alla perfezione, e non attacca. 0 se sta saldo.</summary>
    public double StaggerSecondsLeft { get; private set; }

    /// <summary>Vero mentre barcolla.</summary>
    public bool IsStaggered => StaggerSecondsLeft > 0;

    /// <summary>I secondi in cui il suo prossimo colpo è un contrattacco, dopo una parata perfetta (SNZ-190); 0 se non lo è.</summary>
    public double RiposteSecondsLeft { get; private set; }

    private double _riposteScale = 1;
    private double _exposedScale = 1;

    /// <summary>Per quanti secondi ancora è scoperto (SNZ-40, l'inciampo del boss): i colpi che prende valgono <see cref="TakenScale"/> volte.</summary>
    public double ExposedSecondsLeft { get; private set; }

    /// <summary>Quante volte vale il danno che prende adesso: quello di quando è scoperto, o 1.</summary>
    public double TakenScale => ExposedSecondsLeft > 0 ? _exposedScale : 1;

    /// <summary>Resta scoperto per <paramref name="seconds"/> secondi: i colpi che prende valgono <paramref name="scale"/> volte (SNZ-40).</summary>
    public void Expose(double seconds, double scale)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        ArgumentOutOfRangeException.ThrowIfNegative(scale);
        (ExposedSecondsLeft, _exposedScale) = (seconds, scale);
    }

    /// <summary>Si gira verso <paramref name="yaw"/>, in radianti.</summary>
    public void Face(float yaw) => Yaw = yaw;

    /// <summary>Barcolla per <paramref name="seconds"/> secondi; un barcollare più lungo già in corso resta.</summary>
    public void Stagger(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        StaggerSecondsLeft = Math.Max(StaggerSecondsLeft, seconds);
    }

    /// <summary>Per <paramref name="seconds"/> secondi il suo prossimo colpo fa <paramref name="scale"/> volte il danno.</summary>
    public void Riposte(double seconds, double scale)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        (RiposteSecondsLeft, _riposteScale) = (seconds, scale);
    }

    /// <summary>Il moltiplicatore del colpo che parte adesso: quello del contrattacco, che così finisce, o 1.</summary>
    internal double TakeRiposte()
    {
        if (RiposteSecondsLeft <= 0)
        {
            return 1;
        }

        RiposteSecondsLeft = 0;
        return _riposteScale;
    }

    internal void Await(PendingBlow blow) => _blows.Add(blow);

    internal void Remember(Guid victim) => _victims.Add(victim);

    public void MoveTo(string locationId, Vector3 position)
    {
        ArgumentNullException.ThrowIfNull(locationId);
        LocationId = locationId;
        Position = position;
    }

    /// <summary>
    /// Passano <paramref name="deltaSeconds"/> secondi: ricariche, effetti a tempo, protezione e schivata, scudo e stamina, barcollare e contrattacco, i colpi
    /// che aspettavano, gli stati (SNZ-298), coi colpi della bruciatura, e l'abilità a colpi in corso (SNZ-299).
    /// </summary>
    public void Tick(double deltaSeconds)
    {
        Abilities.Tick(deltaSeconds);
        Effects.Tick(deltaSeconds);
        ProtectedSeconds = Math.Max(0, ProtectedSeconds - deltaSeconds);
        DodgeSecondsLeft = Math.Max(0, DodgeSecondsLeft - deltaSeconds);
        StaggerSecondsLeft = Math.Max(0, StaggerSecondsLeft - deltaSeconds);
        RiposteSecondsLeft = Math.Max(0, RiposteSecondsLeft - deltaSeconds);
        ExposedSecondsLeft = Math.Max(0, ExposedSecondsLeft - deltaSeconds);
        if (Guard is { } guard)
        {
            guard.Tick(deltaSeconds); // la stamina la fa tornare lo scudo, che sa se è alzato
        }
        else
        {
            Stamina?.Tick(deltaSeconds);
        }

        for (var index = 0; index < _blows.Count; index++)
        {
            var blow = _blows[index];
            _blows[index] = blow with { SecondsLeft = blow.SecondsLeft - deltaSeconds };
        }

        while (_blows.Count > 0 && _blows[0].SecondsLeft <= 0)
        {
            var blow = _blows[0];
            _blows.RemoveAt(0);
            Damage.Settle(blow.Attacker, this, blow.Amount, blow.Publish);
        }

        Statuses.Tick(deltaSeconds, this);

        // SNZ-383: da KO o da morti il bere finisce e la cura in arrivo si perde; se no arriva un po' per volta.
        if (Health.IsDead || Health.IsDown)
        {
            Statuses.EndDrink();
            Mending.Stop();
        }
        else
        {
            Mending.Tick(deltaSeconds, this);
        }

        // L'abilità a colpi (SNZ-299) va avanti finché si sta in piedi, vivi e non congelati.
        if (Health.IsDead || Health.IsDown || Statuses.IsFrozen)
        {
            Pulses.Stop();
        }
        else
        {
            Pulses.Tick(deltaSeconds);
        }

        // Comincia o smette di proteggere (SNZ-300): lo scudo si alza da solo, o torna com'è il comando.
        if (IsWarding != _wasWarding)
        {
            _wasWarding = IsWarding;
            Guard?.Hold((_guardHeld || _wasWarding) && !Pulses.IsOn);
        }
    }
}
