using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Net;

/// <summary>
/// Il combattimento della partita (SNZ-92, ARCHITETTURA §6.1, A-33). Decide l'ospite: i colpi, le pozioni, la vita, il
/// crescita di tutti; da soli decide questo PC, con lo stesso codice e senza messaggi.
/// <para>Sull'ospite ogni client che ha un personaggio e la scena pronta ha il suo combattente di Sanzen.Core, fatto col
/// livello e l'equipaggiamento della partita dell'ospite, e la sua pedina ha l'area da colpire e il nodo che usa le
/// abilità. Una richiesta dice dove mira; da dove parte lo sa l'ospite, dall'ultima posizione buona. Ciò che cambia lo
/// dice a tutti: la vita di ognuno, e a ogni client il suo livello.</para>
/// <para>Che cosa fanno gli altri giocatori (il gesto di un'abilità, l'arma, la morte) lo sa la loro pedina, su ogni PC:
/// <see cref="PlayerAvatar"/>.</para>
/// <para>Sul client una richiesta fa partire il gesto e la ricarica e nient'altro: i combattenti di qui mostrano la vita
/// detta dall'ospite (<see cref="HealthUpdate"/>) e nessuno muore da sé.</para>
/// Nessuna RPC: le manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è, dove, e le pedine.</param>
/// <param name="simulation">La simulazione di questo PC.</param>
/// <param name="events">I fatti verso la UI, e quelli che l'ospite manda ai client.</param>
/// <param name="rules">Le regole degli oggetti, per l'equipaggiamento e le pozioni.</param>
/// <param name="carried">Ciò che ha addosso il personaggio di questo PC; <c>null</c> senza personaggio.</param>
/// <param name="locationId">Il luogo della scena, quando la partita non ha i luoghi del gioco (<see cref="MatchSync.Places"/>).</param>
/// <param name="protection">Per quanti secondi un personaggio non subisce danni da dove comincia (D-42).</param>
/// <param name="save">Salva la partita.</param>
public sealed class MatchCombat(
    MatchSync match,
    Simulation simulation,
    GameEvents events,
    ItemRules rules,
    Func<CarriedItems?> carried,
    string locationId,
    Func<CampaignCharacter, double> protection,
    Func<Result<Campaign>> save) : ICombatAuthority
{
    private const string Tag = "[Sanzen] combattimento:";
    private const double EarlySeconds = NetTiming.CooldownMarginMsec / 1000.0;

    // Ogni quanti passi si rimisura il ritardo di chi è collegato.
    private const int DelaySteps = 30;

    // I posti dell'equipaggiamento in ordine, per confrontarli senza allocare (SNZ-209).
    private static readonly EquipmentSlot[] Slots = Enum.GetValues<EquipmentSlot>();

    private readonly Potions _potions = new(simulation.Content.Items, rules, simulation.Abilities, simulation.Content.Parameters.Combat);
    private readonly Dictionary<int, Member> _members = [];

    // SNZ-345: dove si trova la classe madre, per i potenziamenti del suo albero nella sottoclasse; uno solo, così il passo non alloca.
    private readonly Func<ClassId, ClassDef?> _classOf = id => simulation.Content.Classes.TryGet(id, out var found) ? found : null;

    // Chi c'è in questo passo: si riusa, perché si guarda a ogni passo.
    private readonly Dictionary<int, CampaignCharacter> _present = [];

    // La vita detta per ultima: sull'ospite ciò che i client sanno, sul client ciò che l'ospite ha detto. Down: i secondi di KO (SNZ-203), che
    // sul client scendono da sé fino a che l'ospite non dice altro; 0 se non è KO. RescuedBy: chi lo sta rianimando.
    private readonly Dictionary<Guid, (int Health, int Max, double Down, Guid? RescuedBy)> _told = [];
    private readonly List<Guid> _toldIds = [];

    // Gli stati (SNZ-298): sull'ospite la versione detta per ultima a tutti, per chi combatte; sul client quelli detti dall'ospite di chi qui non combatte
    // (i compagni), che scendono col tempo. Quelli di chi qui combatte stanno sul suo combattente.
    private readonly Dictionary<Guid, int> _toldStatus = [];
    private readonly Dictionary<Guid, CombatStatuses> _shownStatuses = [];
    private readonly List<Guid> _goneStatuses = [];
    private int _lastNumber;
    private AbilityId _lastAbility;

    // La stamina che l'ultima richiesta ha speso sul client (SNZ-246): se l'ospite la rifiuta, torna.
    private StaminaSpent _lastSpent;
    private long _tick;
    private int _untilDelay;

    /// <summary>Sul client: l'ospite non ha accettato la richiesta con questo numero, per questo motivo.</summary>
    public event Action<int, string>? Refused;

    /// <summary>La vita detta per ultima dall'ospite per un personaggio o un nemico; <c>null</c> se non se ne sa niente.</summary>
    public int? ToldHealth(Guid combatantId) => _told.TryGetValue(combatantId, out var life) ? life.Health : null;

    /// <summary>Come <see cref="ToldHealth"/>, con la vita massima.</summary>
    public (int Health, int Max)? ToldLife(Guid combatantId) => _told.TryGetValue(combatantId, out var life) ? (life.Health, life.Max) : null;

    /// <summary>
    /// Se il personaggio è KO (SNZ-203), i secondi che gli restano prima di morire: chi decide li sa dalle regole, il client da ciò che ha detto
    /// l'ospite; <c>null</c> se non è KO o non se ne sa niente.
    /// </summary>
    public double? DownSeconds(Guid characterId) =>
        !match.IsClient ? simulation.State.Knockouts.SecondsLeft(characterId)
        : _told.TryGetValue(characterId, out var life) && life.Down > 0 ? life.Down : null;

    /// <summary>Chi sta rianimando il personaggio KO (SNZ-203), come l'ha detto l'ospite; <c>null</c> se nessuno.</summary>
    public Guid? RescuerOf(Guid characterId) => _told.TryGetValue(characterId, out var life) && life.Down > 0 ? life.RescuedBy : null;

    /// <summary>
    /// Gli stati di un personaggio o di un nemico (SNZ-298): chi decide li sa dalle regole, il client da ciò che ha detto l'ospite; <c>null</c> se non se ne
    /// sa niente.
    /// </summary>
    public CombatStatuses? StatusesOf(Guid combatantId) =>
        simulation.State.Combat.TryGet(combatantId, out var combatant) ? combatant.Statuses : _shownStatuses.GetValueOrDefault(combatantId);

    /// <summary>Sul client: il personaggio è uscito. Se rientra, la vita e gli stati li ridice l'ospite.</summary>
    public void Forget(Guid characterId)
    {
        _told.Remove(characterId);
        _shownStatuses.Remove(characterId);
    }

    /// <summary>La scena è pronta: da ora chi decide segue i colpi e le morti.</summary>
    public void Open()
    {
        if (!match.IsClient)
        {
            events.CombatantDamaged += OnDamaged;
            events.CombatantDodged += OnDodged;
            events.EnemyKilled += OnEnemyKilled;
        }
    }

    /// <summary>La scena si chiude: i combattenti dei membri escono con lei.</summary>
    public void Close()
    {
        events.CombatantDamaged -= OnDamaged;
        events.CombatantDodged -= OnDodged;
        events.EnemyKilled -= OnEnemyKilled;
        foreach (var member in _members.Values.ToList())
        {
            Remove(member);
        }
    }

    /// <summary>Un passo di fisica: sull'ospite chi c'è e ciò che è cambiato, sul client la vita detta dall'ospite.</summary>
    public void Step(double delta)
    {
        ShowPawns();
        if (match.IsClient)
        {
            CountDown(delta);
            ShowTold();
            KeepShownStatuses(delta);
            return;
        }

        UpdateMembers();
        MeasureDelays();
        if (match.IsHost && carried() is null)
        {
            // Senza personaggio la scena non fa avanzare la simulazione: qui, per i membri.
            simulation.Tick(new SimTick(++_tick, delta));
        }

        TellChanges();
        if (match.IsHost && ArmedHasChanged())
        {
            match.AnnouncePresent();
        }
    }

    private bool ArmedHasChanged()
    {
        for (var index = 0; index < match.Present.Count; index++)
        {
            if (match.Present[index].Armed != IsArmed(match.Present[index].Peer) || WornHasChanged(match.Present[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Sull'ospite: se il personaggio del peer ha un'arma indossata.</summary>
    public bool IsArmed(int peer) => EquipmentOf(peer)?.Weapon is not null;

    /// <summary>Sull'ospite: gli ID di ciò che il personaggio del peer indossa, nell'ordine dei posti (SNZ-209), perché tutti lo vedano.</summary>
    public IReadOnlyList<string> WornOf(int peer) => EquipmentOf(peer) is { } equipment ? [.. equipment.Worn.Select(worn => worn.Pile.ItemId.Value)] : [];

    private CharacterEquipment? EquipmentOf(int peer) => peer == match.OwnPeer ? carried()?.Equipment : _members.GetValueOrDefault(peer)?.Worn.Equipment;

    // Se ciò che il peer indossa non è più quello detto a tutti; senza allocare, perché si chiede a ogni fotogramma.
    private bool WornHasChanged(PresentCharacter present)
    {
        var equipment = EquipmentOf(present.Peer);
        var told = present.Worn ?? [];
        var index = 0;
        foreach (var slot in Slots)
        {
            if (equipment?[slot] is { } pile)
            {
                if (index >= told.Count || told[index] != pile.ItemId.Value)
                {
                    return true;
                }

                index++;
            }
        }

        return index != told.Count;
    }

    /// <summary>
    /// Da chi decide: se il personaggio del peer è morto. Da morti non ci si muove e non si cede né si raccoglie niente;
    /// ricevere sì, e ciò che si riceve resta dopo la rinascita (SNZ-42).
    /// </summary>
    public bool IsDead(int peer) => FighterOf(peer)?.Health.IsDead == true;

    /// <summary>Da chi decide: se il personaggio del peer è KO (SNZ-203).</summary>
    public bool IsDown(int peer) => FighterOf(peer)?.Health.IsDown == true;

    /// <summary>Da chi decide: il combattente del personaggio del peer, o <c>null</c>.</summary>
    public Combatant? FighterOf(int peer) =>
        peer == match.OwnPeer ? simulation.State.Combat.All.FirstOrDefault(combatant => combatant.Team == CombatTeam.Players && _members.Values.All(member => member.Combatant != combatant))
            : _members.GetValueOrDefault(peer)?.Combatant;

    // ---------------------------------------------------------------- il personaggio di questo PC

    public Result<AbilityUse>? Use(AbilityCaster caster, AbilityId abilityId, AimDirection aim)
    {
        ArgumentNullException.ThrowIfNull(caster);
        var draw = caster.Draw; // Cast la consuma
        if (!match.IsClient)
        {
            var used = caster.Cast(abilityId, aim);
            if (used is { IsSuccess: true } && caster.Caster is { } host)
            {
                Announce(host.Id, abilityId, aim, draw, match.OwnPeer);
            }

            return used;
        }

        if (caster.Caster is not { } own)
        {
            return null;
        }

        var begun = simulation.Abilities.Begin(own, abilityId);
        if (begun.IsSuccess && match.HostInWorld)
        {
            (_lastAbility, _lastSpent) = (abilityId, begun.Value.Stamina);
            match.RequestAbility(new AbilityRequest(++_lastNumber, abilityId.Value, aim.Yaw, aim.Pitch, draw));
        }

        return begun;
    }

    public Result<ItemId>? Drink(Combatant drinker, ItemId potion)
    {
        ArgumentNullException.ThrowIfNull(drinker);
        if (carried() is not { } own)
        {
            return null;
        }

        if (match.IsClient)
        {
            // SNZ-220 (protocollo 29): la richiesta dice quale pozione, quella del posto del rombo.
            if (!own.Settling && match.HostInWorld && _potions.CanDrink(drinker, own.Inventory, potion))
            {
                // Come per gli oggetti che passano di mano: fino alla risposta l'inventario lo cambia solo l'ospite.
                own.Settling = true;
                match.RequestPotion(potion);

                // SNZ-383: il bere si vede subito; quanto dura davvero lo ridice l'ospite, con gli stati.
                drinker.Statuses.Drink(simulation.Content.Parameters.Combat.DrinkSeconds);
            }

            return null;
        }

        var drunk = _potions.Drink(drinker, own.Inventory, potion);
        if (drunk.IsSuccess && save() is { IsSuccess: false } saved)
        {
            GD.PrintErr($"[Sanzen] pozione bevuta ma partita non salvata: {saved.Errors[0]}");
        }

        return drunk;
    }

    // ---------------------------------------------------------------- ospite: decide

    /// <summary>Il client <paramref name="peer"/> usa un'abilità; una richiesta che non passa non cambia niente e ha il suo no.</summary>
    public void DecideAbility(int peer, AbilityRequest? request)
    {
        if (WhyNot(peer, request) is { } why)
        {
            match.LogRefusal(peer, $"{Tag} richiesta {request?.Number} del peer {peer} rifiutata ({why})");
            match.SendRefusal(peer, new AbilityRefusal(request?.Number ?? 0, why));
            return;
        }

        var tolerance = simulation.Content.Parameters.Combat.RemoteReachTolerance;
        var (member, abilityId, aim) = (_members[peer], new AbilityId(request!.AbilityId), new AimDirection(request.Yaw, request.Pitch));
        // La carica la dice il client (SNZ-20): fra 0 e 1, e non più di quanta ne ha caricata dal suo tiro di prima (col margine della rete, come la
        // ricarica), così scritta a mano non vale più di un tiro carico del tutto né lo è a ogni ricarica. Il tiro di prima è di qualunque freccia: la
        // speciale si tende sulla stessa corda (SNZ-301). Con la stamina finita la corda si tende più piano (SNZ-246), col margine della rete anche per lei.
        var since = simulation.Abilities.SinceShot(member.Combatant, abilityId) + EarlySeconds;
        var combatParameters = simulation.Content.Parameters.Combat;
        member.Combatant.Stamina?.Anticipate(EarlySeconds);
        var chargeSeconds = combatParameters.ChargeSeconds * (member.Combatant.Stamina?.SlowdownWithin(EarlySeconds) ?? 1);
        var draw = (float)ShotCharge.Bound(request.Draw, since, chargeSeconds, combatParameters.LeastCharge);
        member.Caster.Draw = draw;
        if (member.Caster.Cast(abilityId, aim, match.PositionOf(peer), tolerance, EarlySeconds) is { IsSuccess: true })
        {
            if (member.Caster.LeapOf(abilityId) is { } leap && member.Caster.Landing is { } landing)
            {
                // Il balzo lo porta lontano (SNZ-300): l'ospite aspetta il suo arrivo, dove l'ha deciso lui.
                match.ExpectLeap(peer, leap, landing, tolerance + MoveAuthority.DistanceSlack);
            }

            match.Strike(peer);
            PawnOf(member.Combatant.Id)?.ShowAbility(abilityId, member.Caster.GestureOf(abilityId));
            Announce(member.Combatant.Id, abilityId, aim, draw, peer);
        }
    }

    /// <summary>
    /// È arrivato il primo stato di un dash del client <paramref name="peer"/>, ed è buono (SNZ-113): da adesso, sull'orologio dell'ospite,
    /// schiva per <paramref name="seconds"/> secondi. Né prima né di più, qualunque cosa dicano i messaggi dopo.
    /// </summary>
    public void Dodge(int peer, double seconds)
    {
        if (_members.TryGetValue(peer, out var member) && !member.Combatant.Health.IsDown)
        {
            member.Combatant.Dodge(seconds); // da KO non si scatta (SNZ-203)
        }
    }

    /// <summary>
    /// È arrivato uno stato buono del client <paramref name="peer"/> (SNZ-190): se tiene il comando dello scudo e dove guarda. Lo scudo lo alzano le
    /// regole di qui, col tempo di qui: la parata perfetta conta da quando lo stato arriva, e i colpi su di lui si decidono quando li ha visti
    /// (<see cref="Combatant.BlowDelaySeconds"/>). Restituisce se lo scudo è alzato, come lo vedranno tutti.
    /// </summary>
    public bool Guard(int peer, bool isHeld, float yaw)
    {
        if (!_members.TryGetValue(peer, out var member))
        {
            return false;
        }

        member.Combatant.Face(yaw);
        member.Combatant.HoldGuard(isHeld && !member.Combatant.Health.IsDead && !member.Combatant.Health.IsDown); // giù durante il turbine (SNZ-299)
        return member.Combatant.Guard is { IsRaised: true };
    }

    // Un colpo su chi è collegato si decide quando l'ha visto e ciò che ha fatto è tornato qui: l'andata, il ritorno, e il ritardo con cui
    // mostra gli altri. Così schiva allo stesso momento, a schermo, di chi ospita. Con un tetto: chi ha la rete peggiore, o la finge,
    // rimanda il danno di poco e non lo evita.
    private void MeasureDelays()
    {
        if (_members.Count == 0 || --_untilDelay > 0)
        {
            return;
        }

        _untilDelay = DelaySteps;
        foreach (var member in _members.Values)
        {
            member.Combatant.BlowDelaySeconds = Math.Min(NetTiming.MaxBlowDelayMsec / 1000.0, match.Session!.RoundTripSeconds(member.Peer) + (NetTiming.InterpolationDelayMsec / 1000.0));
        }
    }

    // Il gesto di un giocatore, agli altri client, con la mira e la carica decise qui (SNZ-20: per il proiettile): chi l'ha fatto l'ha già visto.
    private void Announce(Guid characterId, AbilityId abilityId, AimDirection aim, float draw, int by)
    {
        if (!match.IsHost)
        {
            return;
        }

        foreach (var peer in match.Session!.PeersInWorld.Where(peer => peer != by))
        {
            match.SendUsed(peer, new AbilityUsed(characterId, abilityId.Value, aim.Yaw, aim.Pitch, draw));
        }
    }

    /// <summary>Il client <paramref name="peer"/> beve: la pozione tolta e la cura stanno nello stesso passo (A-37).</summary>
    public void DecidePotion(int peer, ItemId potion)
    {
        match.Items?.DecideDrink(peer, _members.TryGetValue(peer, out var member) ? member.Combatant : null, _potions, potion);
        TellChanges();
    }

    /// <summary>Il client <paramref name="peer"/> ha la scena pronta: la vita di tutti, com'è adesso.</summary>
    public void Welcome(int peer)
    {
        foreach (var combatant in simulation.State.Combat.All)
        {
            match.SendHealth(peer, new HealthUpdate(combatant.Id, combatant.Health.Current, combatant.Health.Max, null, 0, Down: DownOf(combatant), RescuedBy: RescuedBy(combatant)));
            if (combatant.Statuses.IsAny)
            {
                match.SendStatus(peer, UpdateOf(combatant.Id, combatant.Statuses.Snapshot()));
            }
        }
    }

    private string? WhyNot(int peer, AbilityRequest? request)
    {
        if (request is null || !_members.TryGetValue(peer, out var member) || request.Number <= member.LastNumber)
        {
            return CombatErrorCodes.InvalidRequest;
        }

        member.LastNumber = request.Number;
        if (match.ReadsMap(peer))
        {
            return CombatErrorCodes.MapInHand; // con la pergamena in mano non si attacca (SNZ-243)
        }

        return request.IsFinite ? simulation.Abilities.WhyNot(member.Combatant, new AbilityId(request.AbilityId), EarlySeconds) : CombatErrorCodes.InvalidAim;
    }

    // I membri con un personaggio e la scena pronta combattono. Prima esce chi non c'è più: chi rientra nello stesso
    // passo, con un altro peer, ha lo stesso personaggio.
    private void UpdateMembers()
    {
        if (!match.IsHost && _members.Count == 0)
        {
            return;
        }

        _present.Clear();
        if (match.IsHost && match.Session is { Characters: { } characters } session)
        {
            foreach (var seat in session.JoinedPlayers)
            {
                if (session.IsInWorld(seat.PeerId) && characters.CharacterOf(seat.MemberId) is { } character && simulation.State.Progression.Characters.Contains(character.CharacterId))
                {
                    _present[seat.PeerId] = character;
                }
            }
        }

        foreach (var member in _members.Values)
        {
            if (!_present.ContainsKey(member.Peer))
            {
                Remove(member); // togliere mentre si scorre va bene, per Dictionary
            }
        }

        foreach (var (peer, character) in _present)
        {
            if (_members.GetValueOrDefault(peer) is { } before && before.Worn.CharacterClass.Id != character.CharacterClass)
            {
                // SNZ-350: la classe della run, scelta all'altare: attacco base, stamina e scudo sono del combattente, che rinasce con la classe nuova.
                simulation.State.Combat.Remove(before.Combatant.Id);
                _members.Remove(peer);
                GD.Print($"{Tag} il personaggio {character.CharacterId:D} del peer {peer} ora gioca da {character.CharacterClass.Value}");
            }

            if ((_members.GetValueOrDefault(peer) ?? Enter(peer, character)) is { } member)
            {
                Follow(member, character);
            }
        }
    }

    private Member? Enter(int peer, CampaignCharacter character)
    {
        if (!match.Avatars.TryGetValue(peer, out var avatar) || simulation.State.Combat.TryGet(character.CharacterId, out _))
        {
            return null;
        }

        var worn = new CarriedItems(character, simulation.Content);
        var entered = simulation.State.Progression.ProgressOf(character.CharacterId);
        var combatant = PlayerCombatants.Create(character.CharacterId, worn.CharacterClass, rules.BonusOf(worn.Equipment), simulation.Content.Parameters, entered.Book, _classOf);
        combatant.Protect(protection(character));
        simulation.State.Combat.Add(combatant);
        avatar.GetNode<Hurtbox>("Hurtbox").Combatant = combatant;
        var caster = avatar.GetNode<AbilityCaster>("AbilityCaster");
        caster.Bind(simulation, combatant);
        caster.Origin = () => match.PositionOf(peer); // i colpi del turbine (SNZ-299) dall'ultima posizione buona, come l'uso
        caster.Landed = at => match.Land(peer, at); // all'atterraggio del balzo (SNZ-300) è dove l'ha deciso l'ospite, finché non arriva il suo stato
        GD.Print($"{Tag} il personaggio {character.CharacterId:D} del peer {peer} combatte: vita {combatant.Health.Current}");
        _untilDelay = 0;
        return _members[peer] = new Member(peer, combatant, caster, character.Equipment, worn);
    }

    // Dove si trova, e l'equipaggiamento e i potenziamenti dell'albero della sua classe (SNZ-345) di adesso nelle fonti delle statistiche.
    private void Follow(Member member, CampaignCharacter character)
    {
        if (match.PositionOf(member.Peer) is { } at)
        {
            var place = match.Places?.NameAt(at) ?? locationId;
            var position = new CoreVector3(at.X, at.Y, at.Z);
            member.Combatant.MoveTo(place, position);
            simulation.State.Progression.MoveTo(character.CharacterId, new CharacterPlace(place, position));
        }

        // SNZ-347: nel piano la run comincia, fuori finisce, coi punti della classe con cui gioca.
        simulation.Runs.Follow(character.CharacterId, character.CharacterClass);

        if (!ReferenceEquals(member.Equipment, character.Equipment))
        {
            member.Equipment = character.Equipment;
            member.Worn = new CarriedItems(character, simulation.Content);
        }

        var progress = simulation.State.Progression.ProgressOf(character.CharacterId);
        PlayerCombatants.Refresh(member.Combatant, rules.BonusOf(member.Worn.Equipment), member.Worn.CharacterClass, progress.Book, _classOf,
            simulation.Content.Parameters.Combat.AbilitySlots);
        if (member.Told != progress)
        {
            member.Told = progress;
            match.SendProgress(member.Peer, new ProgressUpdate(character.CharacterId, progress.JobExperience, ClassBooks.ToNet(progress.Book)));
        }
    }

    private void Remove(Member member)
    {
        _members.Remove(member.Peer);
        simulation.State.Combat.Remove(member.Combatant.Id);
        simulation.State.Progression.Leave(member.Combatant.Id);
        simulation.State.Deaths.Forget(member.Combatant.Id); // chi esce da morto rientra già rinato (SNZ-42)
        simulation.State.Knockouts.Forget(member.Combatant.Id); // e chi esce da KO, in piedi (SNZ-203)
        _told.Remove(member.Combatant.Id);
        _toldStatus.Remove(member.Combatant.Id);
    }

    private void OnDamaged(CombatantDamaged damaged)
    {
        if (damaged is { Guard: not (GuardOutcome.Parried or GuardOutcome.Covered), Burn: false })
        {
            PawnOf(damaged.TargetId)?.ShowHurt();
        }

        if (simulation.State.Combat.TryGet(damaged.TargetId, out var target))
        {
            Tell(new HealthUpdate(damaged.TargetId, damaged.HealthLeft, target.Health.Max, damaged.SourceId, damaged.Amount, Guard: damaged.Guard, Down: DownOf(target), RescuedBy: RescuedBy(target), Burn: damaged.Burn));
        }
    }

    private void OnDodged(CombatantDodged dodged)
    {
        if (simulation.State.Combat.TryGet(dodged.TargetId, out var target))
        {
            Tell(new HealthUpdate(dodged.TargetId, target.Health.Current, target.Health.Max, dodged.SourceId, 0, Dodged: true));
        }
    }

    // La partita la salva la scena, col personaggio di questo PC; chi ospita senza personaggio la salva qui.
    private void OnEnemyKilled(EnemyKilled kill)
    {
        if (match.IsHost && carried() is null && save() is { IsSuccess: false } saved)
        {
            GD.PrintErr($"{Tag} nemico ucciso ma partita non salvata: {saved.Errors[0]}");
        }
    }

    // Le cure, chi comincia a combattere, la vita massima che cambia, il KO che finisce (SNZ-203) e chi è rianimato non hanno un evento qui:
    // si vedono dalla differenza.
    private void TellChanges()
    {
        if (!match.IsHost)
        {
            return;
        }

        var all = simulation.State.Combat.All;
        for (var index = 0; index < all.Count; index++)
        {
            var combatant = all[index];
            var rescuedBy = RescuedBy(combatant);
            if (!_told.TryGetValue(combatant.Id, out var told)
                || (told.Health, told.Max, told.Down > 0, told.RescuedBy) != (combatant.Health.Current, combatant.Health.Max, combatant.Health.IsDown, rescuedBy))
            {
                Tell(new HealthUpdate(combatant.Id, combatant.Health.Current, combatant.Health.Max, null, 0, Down: DownOf(combatant), RescuedBy: rescuedBy));
            }

            // Gli stati (SNZ-298): quando uno è messo, rinnovato, finito o tolto; i secondi che restano scendono da sé su ogni PC.
            var statuses = combatant.Statuses;
            if (_toldStatus.TryGetValue(combatant.Id, out var version) ? version != statuses.Version : statuses.IsAny)
            {
                TellStatus(combatant.Id, statuses);
            }
        }
    }

    private void TellStatus(Guid combatantId, CombatStatuses statuses)
    {
        _toldStatus[combatantId] = statuses.Version;
        var update = UpdateOf(combatantId, statuses.Snapshot());
        foreach (var peer in match.Session!.PeersInWorld)
        {
            match.SendStatus(peer, update);
        }
    }

    // Da KO (SNZ-203) i secondi che restano, almeno un millesimo: il messaggio dice KO solo se è più di 0. Col colpo che mette KO le regole non
    // contano ancora: tutto il tempo del parametro.
    private double DownOf(Combatant combatant) =>
        combatant.Health.IsDown ? Math.Max(0.001, simulation.State.Knockouts.SecondsLeft(combatant.Id) ?? simulation.Content.Parameters.Knockout.Seconds) : 0;

    private Guid? RescuedBy(Combatant combatant) => combatant.Health.IsDown ? simulation.State.Knockouts.RescuerOf(combatant.Id) : null;

    private void Tell(HealthUpdate update)
    {
        if (!match.IsHost)
        {
            return;
        }

        _told[update.CombatantId] = (update.Health, update.Max, update.Down, update.RescuedBy);
        foreach (var peer in match.Session!.PeersInWorld)
        {
            match.SendHealth(peer, update);
        }
    }

    // ---------------------------------------------------------------- le pedine degli altri

    /// <summary>La pedina di un personaggio che qui si vede; <c>null</c> per quello di questo PC, e per chi non c'è.</summary>
    public PlayerAvatar? PawnOf(Guid characterId) =>
        match.Present.FirstOrDefault(present => present.CharacterId == characterId) is { } present ? match.Avatars.GetValueOrDefault(present.Peer) as PlayerAvatar : null;

    private void ShowPawns()
    {
        for (var index = 0; index < match.Present.Count; index++)
        {
            var present = match.Present[index];
            if (match.Avatars.GetValueOrDefault(present.Peer) is PlayerAvatar pawn)
            {
                if (_told.TryGetValue(present.CharacterId, out var life))
                {
                    pawn.ShowLife(life.Health == 0 && life.Down <= 0, life.Down > 0);
                    pawn.Animator.ShowHealth(life.Health, life.Max);
                }

                pawn.IsArmed = present.Armed;

                // SNZ-383: la fialetta alla bocca, finché l'ospite dice che beve.
                pawn.Animator.IsDrinking = StatusesOf(present.CharacterId)?.IsDrinking ?? false;
            }
        }
    }

    // ---------------------------------------------------------------- client: mostra

    /// <summary>
    /// Un altro giocatore ha usato un'abilità: lo mostra la sua pedina, e se l'abilità ha un proiettile (SNZ-20) lo fa partire da lei, con la mira e
    /// la carica dell'ospite, solo per farlo vedere: il colpo l'ha deciso l'ospite.
    /// </summary>
    public void Receive(AbilityUsed? used)
    {
        if (used is null || PawnOf(used.CharacterId) is not { } pawn)
        {
            return;
        }

        var abilityId = new AbilityId(used.AbilityId);
        pawn.ShowAbility(abilityId, simulation.Content.Abilities.TryGet(abilityId, out var ability) ? ability.Gesture : null); // il gesto suo, come il giro del turbine (SNZ-299)
        if (used.IsFinite && simulation.Content.Abilities.TryGet(abilityId, out _) && pawn.GetNodeOrNull<AbilityCaster>("AbilityCaster") is { } caster)
        {
            caster.Watch(simulation);
            caster.Show(abilityId, new AimDirection(used.Yaw, used.Pitch), (float)ShotCharge.Bound(used.Draw));
        }
    }

    /// <summary>
    /// L'ospite non ha accettato una richiesta: se è l'ultima, la ricarica che aveva fatto partire non c'è più, la stamina che aveva speso torna, e
    /// un'abilità a colpi che aveva cominciato a mostrare finisce (SNZ-299).
    /// </summary>
    public void Receive(AbilityRefusal? refusal)
    {
        if (refusal is null)
        {
            return;
        }

        if (refusal.Number == _lastNumber)
        {
            // Sul client i soli combattenti sono i nemici e il personaggio di questo PC.
            if (simulation.State.Combat.All.FirstOrDefault(combatant => combatant.Team == CombatTeam.Players) is { } own)
            {
                own.Abilities.CancelCooldown(_lastAbility);
                own.Stamina?.Refund(_lastSpent);
                if (own.Pulses.Ability == _lastAbility)
                {
                    own.Pulses.Stop(); // il turbine che l'ospite non ha accettato non gira più (SNZ-299)
                }

                _lastSpent = default;
            }
        }

        GD.Print($"{Tag} l'ospite non ha accettato la richiesta {refusal.Number} ({refusal.Code})");
        Refused?.Invoke(refusal.Number, refusal.Code);
    }

    /// <summary>La vita di qualcuno, detta dall'ospite; se è un colpo, anche il suo segnale.</summary>
    public void Receive(HealthUpdate? update)
    {
        if (update is null)
        {
            GD.PushError($"{Tag} vita illeggibile: scartata");
            return;
        }

        // Una cura non ha un messaggio suo: si vede dalla vita che sale (SNZ-225), come la vede l'ospite quando la dice.
        var healed = _told.TryGetValue(update.CombatantId, out var before)
            ? DamageNumber.HealIn(new ToldHealth(before.Health, before.Max, before.Down > 0), new ToldHealth(update.Health, update.Max, update.IsDown), update.HitBy is not null || update.Dodged)
            : 0;
        _told[update.CombatantId] = (update.Health, update.Max, update.Down, update.RescuedBy);
        ShowTold();
        if (healed > 0)
        {
            events.Raise(new CombatantHealed(update.CombatantId, healed, update.Health));
        }

        if (update is { Dodged: true, HitBy: { } missed })
        {
            events.Raise(new CombatantDodged(update.CombatantId, missed));
        }
        else if (update.HitBy is { } source)
        {
            if (update is { Guard: not (GuardOutcome.Parried or GuardOutcome.Covered), Burn: false })
            {
                PawnOf(update.CombatantId)?.ShowHurt();
            }

            // Lo scudo del personaggio di qui ha parato: la sua resistenza scende come sull'ospite (SNZ-190).
            if (update.Guard == GuardOutcome.Blocked && simulation.State.Combat.TryGet(update.CombatantId, out var guarded))
            {
                guarded.Guard?.Blocked();
            }

            events.Raise(new CombatantDamaged(update.CombatantId, source, update.Lost, update.Health) { Guard = update.Guard, Burn = update.Burn });
        }
    }

    // Sul client, gli stati mostrati a parte (SNZ-298): scendono col tempo, e quelli finiti, o di chi ora combatte qui (un nemico comparso: passano a
    // lui), si tolgono, così un nemico scomparso non li lascia indietro (dalla review di SNZ-298). La lista è sempre la stessa: nessuna allocazione a ogni passo.
    private void KeepShownStatuses(double delta)
    {
        foreach (var (id, statuses) in _shownStatuses)
        {
            statuses.Tick(delta);
            if (simulation.State.Combat.TryGet(id, out var combatant))
            {
                combatant.Statuses.Show(statuses.Snapshot()); // detti prima che comparisse: passano a lui
                _goneStatuses.Add(id);
            }
            else if (!statuses.IsAny)
            {
                _goneStatuses.Add(id);
            }
        }

        foreach (var id in _goneStatuses)
        {
            _shownStatuses.Remove(id);
        }

        _goneStatuses.Clear();
    }

    /// <summary>Gli stati di qualcuno, detti dall'ospite (SNZ-298): sul suo combattente, se qui combatte, se no a parte; da qui scendono col tempo.</summary>
    public void Receive(StatusUpdate? update)
    {
        if (update is null)
        {
            GD.PushError($"{Tag} stati illeggibili: scartati");
            return;
        }

        if (!simulation.State.Combat.TryGet(update.CombatantId, out var combatant))
        {
            if (!_shownStatuses.TryGetValue(update.CombatantId, out var shown))
            {
                _shownStatuses[update.CombatantId] = shown = new CombatStatuses();
            }

            shown.Show(SnapshotOf(update));
            return;
        }

        combatant.Statuses.Show(SnapshotOf(update));
    }

    private static StatusUpdate UpdateOf(Guid combatantId, StatusSnapshot shown) =>
        new(combatantId, shown.Taunt, shown.Burn, shown.Frozen, shown.Tempered, shown.Slowed, shown.Chill, shown.Chilled, shown.Sheltered, shown.ShelteredBy, shown.Drinking);

    private static StatusSnapshot SnapshotOf(StatusUpdate update) =>
        new(update.Taunt, update.Burn, update.Frozen, update.Tempered, update.Slowed, update.Chill, update.Chilled, update.Sheltered, update.ShelteredBy, update.Drinking);

    /// <summary>L'esperienza del job e le classi (SNZ-345) del personaggio di questo PC, dette dall'ospite (SNZ-348: livello ed esperienza non ci sono più).</summary>
    public void Receive(ProgressUpdate? update)
    {
        var progression = simulation.State.Progression;
        var classes = ClassBooks.FromNet(update?.Classes);
        if (update is null || update.JobExperience < 0 || classes is null || !progression.Characters.Contains(update.CharacterId))
        {
            GD.PushError($"{Tag} crescita illeggibile o di un altro personaggio: scartata");
            return;
        }

        progression.Track(update.CharacterId, new CharacterProgress(update.JobExperience, classes));
    }

    private void ShowTold()
    {
        var all = simulation.State.Combat.All;
        for (var index = 0; index < all.Count; index++)
        {
            var combatant = all[index];
            if (_told.TryGetValue(combatant.Id, out var life))
            {
                combatant.Health.Show(life.Health, life.Down > 0);
            }
        }
    }

    // Sul client i secondi di KO detti dall'ospite scendono da sé; restano più di 0 finché l'ospite non dice che è morto o rialzato.
    private void CountDown(double delta)
    {
        _toldIds.Clear();
        foreach (var (id, life) in _told)
        {
            if (life.Down > 0)
            {
                _toldIds.Add(id);
            }
        }

        foreach (var id in _toldIds)
        {
            var life = _told[id];
            _told[id] = life with { Down = Math.Max(0.001, life.Down - delta) };
        }
    }

    /// <summary>Sull'ospite, il personaggio di un client che combatte.</summary>
    private sealed class Member(int peer, Combatant combatant, AbilityCaster caster, CampaignEquipment equipment, CarriedItems worn)
    {
        public int Peer { get; } = peer;

        public Combatant Combatant { get; } = combatant;

        public AbilityCaster Caster { get; } = caster;

        /// <summary>L'equipaggiamento della partita da cui viene <see cref="Worn"/>.</summary>
        public CampaignEquipment Equipment { get; set; } = equipment;

        public CarriedItems Worn { get; set; } = worn;

        /// <summary>La crescita che il client sa.</summary>
        public CharacterProgress? Told { get; set; }

        /// <summary>Il numero dell'ultima richiesta arrivata.</summary>
        public int LastNumber { get; set; }
    }
}
