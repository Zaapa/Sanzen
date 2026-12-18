using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Interactions;
using Sanzen.UI;

namespace Sanzen.Net;

/// <summary>
/// Il KO e la rianimazione nella partita (SNZ-203, ARCHITETTURA §6.1). Le regole sono di <see cref="Knockouts"/>, e decide l'ospite: chi va KO,
/// chi è rialzato, chi muore; tutti lo sanno dalla vita (<see cref="HealthUpdate.Down"/>, <see cref="MatchCombat"/>). Da soli non c'è KO.
/// <para>Su ogni PC: l'anello del KO (SNZ-210, <see cref="KnockoutRings"/>) per il personaggio di qui, che si svuota col tempo e si riempie
/// rianimando, e sopra ogni compagno a terra; e l'invito «Rianima …» sui compagni KO a portata (<c>knockout.rescueReach</c>), da tenere premuto col tasto d'interazione, come le
/// porte e i letti (<see cref="InteractionInvite"/>). Sull'ospite tenere premuto comincia la rianimazione nelle regole; sul client la chiede
/// all'ospite (<see cref="RescueRequest"/>), che la conta lui e la rifiuta se non va (chi rianima se stesso, chi è KO, chi è lontano). Il tempo
/// che si vede qui è solo un segno: rialza l'ospite. Lasciare il tasto, allontanarsi o venire colpiti interrompe; per ricominciare si ripreme.</para>
/// Nessuna RPC: la richiesta la manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è, le pedine e il combattimento.</param>
/// <param name="simulation">La simulazione di questo PC, con le regole del KO.</param>
/// <param name="events">I fatti della simulazione.</param>
/// <param name="local">Il personaggio di questo PC; <c>null</c> se non ce l'ha.</param>
/// <param name="view">Dove si guarda: il personaggio di questo PC, la camera, e se adesso può interagire (nessuna schermata aperta).</param>
public sealed class MatchKnockouts(MatchSync match, Simulation simulation, GameEvents events, Func<MatchDeaths.Own?> local, MatchKnockouts.View view)
{
    /// <summary>L'invito sul compagno KO, con <c>{name}</c>.</summary>
    public const string InviteKey = "interaction.rescue";

    /// <summary>L'invito mentre si rianima, con <c>{name}</c> e <c>{percent}</c>.</summary>
    public const string ProgressKey = "interaction.rescue.progress";

    private const string Tag = "[Sanzen] KO:";

    // Chi rianima s'inginocchia di fronte al busto del compagno, col bacino a questa distanza dal centro del busto, che sta tanto davanti al
    // bacino di chi è KO, in metri: le misure delle clip revive e ko_idle (gioco/asset/ELENCO.md, SNZ-205).
    private const float KneelFromTorso = 0.47f;
    private const float TorsoAhead = 0.30f;

    // L'anello sopra chi è a terra sta a quest'altezza dai suoi piedi, in metri.
    private const float RingHeight = 0.9f;

    private readonly Dictionary<Guid, InteractionSpot> _spots = [];
    private readonly List<InteractionSpot> _listed = [];
    private readonly List<Guid> _gone = [];
    private readonly List<string> _rescuers = [];
    private readonly Dictionary<Guid, double> _clocks = [];
    private readonly List<Guid> _clockGone = [];
    private readonly List<RingMark> _marks = [];
    private KnockoutRings? _rings;
    private InteractionInvite? _invite;
    private Guid? _target;
    private double _held;
    private bool _interrupted;
    private bool _isOpen;

    /// <summary>Il personaggio di questo PC, la camera del luogo, e se adesso può interagire.</summary>
    public sealed record View(PlayerController Player, Camera3D Camera, Func<bool> CanAct);

    /// <summary>I segni del KO: l'anello di questo PC e quelli sopra i compagni a terra.</summary>
    public KnockoutRings? Rings => _rings;

    /// <summary>L'invito a rianimare.</summary>
    public InteractionInvite? Invite => _invite;

    /// <summary>Se adesso c'è l'invito a rianimare qualcuno: gli altri inviti tacciono.</summary>
    public bool Offers => _invite?.Chosen is not null;

    /// <summary>Chi sta rianimando questo PC, come si vede qui; <c>null</c> se nessuno.</summary>
    public Guid? Rescuing => _target;

    /// <summary>A che punto è la rianimazione di questo PC, da 0 a 1, come si vede qui.</summary>
    public double Progress => _target is null ? 0 : Math.Min(1, _held / Parameters.RescueSeconds);

    private KnockoutParameters Parameters => simulation.Content.Parameters.Knockout;

    /// <summary>La scena è pronta: il segno, l'invito, e i fatti che li cambiano.</summary>
    public void Open()
    {
        if (_isOpen)
        {
            return;
        }

        _isOpen = true;
        _rings = GameScenes.Instantiate<KnockoutRings>(KnockoutRings.Scene);
        match.AddChild(_rings);
        _invite = GameScenes.Instantiate<InteractionInvite>(InteractionInvite.Scene);
        _invite.Name = "RescueInvite";
        (_invite.Player, _invite.Camera, _invite.Reach) = (view.Player, view.Camera, Parameters.RescueReach);
        _invite.CanAct = () => view.CanAct() && local() is { Player: { IsDead: false, IsDown: false } };
        match.AddChild(_invite);
        events.CombatantDamaged += OnDamaged;
        events.PlayerDowned += OnDowned;
        events.PlayerRescued += OnRescued;
    }

    /// <summary>La scena si chiude.</summary>
    public void Close()
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        if (GodotObject.IsInstanceValid(view.Player))
        {
            (view.Player.KneelAt, view.Player.Animator.IsReviving) = (null, false);
        }

        events.CombatantDamaged -= OnDamaged;
        events.PlayerDowned -= OnDowned;
        events.PlayerRescued -= OnRescued;
        _spots.Clear();
        _clocks.Clear();
    }

    /// <summary>Un passo di fisica: i compagni KO da rianimare, il segno del KO di questo PC, e la rianimazione di questo PC.</summary>
    public void Step(double delta)
    {
        if (!_isOpen || match.Combat is not { } combat)
        {
            return;
        }

        FollowDowned(combat);
        CountRescues(combat, delta);
        ShowRings(combat);
        FollowOwnRescue(combat);
        Kneel(combat);
        ShowRescuers(combat);
    }

    // ---------------------------------------------------------------- ospite: decide

    /// <summary>Il client <paramref name="peer"/> tiene premuto per rianimare un compagno, o si stacca: una richiesta che non va si scarta.</summary>
    public void Decide(int peer, RescueRequest? request)
    {
        if (match.Combat?.FighterOf(peer) is not { } rescuer || request is null)
        {
            match.LogRefusal(peer, $"{Tag} rianimazione dal peer {peer} illeggibile o senza personaggio: scartata");
            return;
        }

        if (!request.IsHolding)
        {
            simulation.State.Knockouts.Release(rescuer.Id);
            return;
        }

        var why = simulation.State.Combat.TryGet(request.TargetId, out var target)
            ? simulation.State.Knockouts.Hold(rescuer, target, Parameters)
            : KnockoutErrorCodes.NotDown;
        if (why is not null)
        {
            match.LogRefusal(peer, $"{Tag} rianimazione di {request.TargetId:D} dal peer {peer} rifiutata ({why})");
        }
    }

    // ---------------------------------------------------------------- questo PC rianima

    // Il tasto sul compagno KO: premuto a ogni fotogramma, e una volta lasciato.
    private void Hold(Guid targetId, bool isHolding, double delta)
    {
        if (!isHolding)
        {
            Release();
            _interrupted = false;
            return;
        }

        if (_interrupted)
        {
            return;
        }

        if (_target != targetId)
        {
            Release();
            if (!Begin(targetId))
            {
                _interrupted = true;
                return;
            }
        }

        _held += delta;
    }

    private bool Begin(Guid targetId)
    {
        if (!match.IsClient)
        {
            if (match.Combat?.FighterOf(match.OwnPeer) is not { } own || !simulation.State.Combat.TryGet(targetId, out var target))
            {
                return false;
            }

            if (simulation.State.Knockouts.Hold(own, target, Parameters) is { } why)
            {
                GD.Print($"{Tag} la rianimazione di {targetId:D} non comincia ({why})");
                return false;
            }
        }
        else
        {
            match.RequestRescue(new RescueRequest(targetId, true));
        }

        (_target, _held) = (targetId, 0);
        return true;
    }

    private void Release()
    {
        if (_target is not { } target)
        {
            return;
        }

        if (!match.IsClient)
        {
            if (match.Combat?.FighterOf(match.OwnPeer) is { } own)
            {
                simulation.State.Knockouts.Release(own.Id);
            }
        }
        else
        {
            match.RequestRescue(new RescueRequest(target, false));
        }

        (_target, _held) = (null, 0);
    }

    // Chi rianima e viene colpito smette, e per ricominciare ripreme (sull'ospite lo dicono anche le regole).
    private void OnDamaged(CombatantDamaged damaged)
    {
        if (_target is not null && damaged.TargetId == local()?.CharacterId)
        {
            Release();
            _interrupted = true;
        }
    }

    // Quando chi si rianima non è più KO (rialzato o morto) la rianimazione è finita; sull'ospite anche quando le regole l'hanno interrotta.
    private void FollowOwnRescue(MatchCombat combat)
    {
        if (_target is not { } target)
        {
            return;
        }

        var isOver = combat.DownSeconds(target) is null
            || (!match.IsClient && match.Combat?.FighterOf(match.OwnPeer) is { } own && simulation.State.Knockouts.Rescuing(own.Id) != target);
        if (isOver)
        {
            (_target, _held, _interrupted) = (null, 0, true);
        }
    }

    // Rianimando, questo PC va da sé a inginocchiarsi di fronte al busto del compagno; smesso, torna a comandare chi gioca.
    private void Kneel(MatchCombat combat)
    {
        if (_target is not { } target || combat.PawnOf(target) is not { } pawn)
        {
            view.Player.KneelAt = null;
            return;
        }

        var ahead = -pawn.GlobalBasis.Z with { Y = 0f };
        var torso = pawn.GlobalPosition + (ahead.LengthSquared() > 1e-6f ? ahead.Normalized() * TorsoAhead : Vector3.Zero);
        var away = (view.Player.GlobalPosition - torso) with { Y = 0f };
        away = away.LengthSquared() > 1e-6f ? away.Normalized() : -ahead.Normalized();
        view.Player.KneelAt = (torso + (away * KneelFromTorso), torso);
    }

    // In ginocchio, su ogni PC, chi rianima secondo l'ospite; questo PC appena preme.
    private void ShowRescuers(MatchCombat combat)
    {
        var present = match.Present;
        for (var index = 0; index < present.Count; index++)
        {
            var id = present[index].CharacterId;
            if (id == local()?.CharacterId || combat.PawnOf(id) is not { } pawn)
            {
                continue;
            }

            var isReviving = false;
            for (var other = 0; other < present.Count && !isReviving; other++)
            {
                isReviving = combat.RescuerOf(present[other].CharacterId) == id;
            }

            pawn.Animator.IsReviving = isReviving;
        }

        view.Player.Animator.IsReviving = _target is not null && combat.DownSeconds(_target.Value) is not null;
    }

    // ---------------------------------------------------------------- i compagni KO e il segno

    // Un invito su ogni pedina KO; chi si rialza o muore lo perde.
    private void FollowDowned(MatchCombat combat)
    {
        var changed = false;
        _gone.Clear();
        foreach (var (id, spot) in _spots)
        {
            if (combat.DownSeconds(id) is null || combat.PawnOf(id) is null || !GodotObject.IsInstanceValid(spot))
            {
                _gone.Add(id);
            }
        }

        foreach (var id in _gone)
        {
            if (_spots.Remove(id, out var spot) && GodotObject.IsInstanceValid(spot))
            {
                spot.QueueFree();
            }

            changed = true;
        }

        var present = match.Present;
        for (var index = 0; index < present.Count; index++)
        {
            var (id, name) = (present[index].CharacterId, present[index].Name);
            if (_spots.ContainsKey(id) || combat.DownSeconds(id) is null || combat.PawnOf(id) is not { } pawn)
            {
                continue;
            }

            var spot = RescueSpot(id, name);
            pawn.AddChild(spot);
            _spots[id] = spot;
            changed = true;
        }

        if (changed && _invite is not null)
        {
            _listed.Clear();
            _listed.AddRange(_spots.Values);
            _invite.Spots = [.. _listed];
        }
    }

    // Le funzioni stanno qui e non nel ciclo che le chiama: lì il compilatore crea l'oggetto delle variabili catturate a ogni giro, anche
    // quando non c'è niente da creare, e quel ciclo gira a ogni passo di fisica (SNZ-296).
    private InteractionSpot RescueSpot(Guid id, string name) =>
        InteractionSpot.Held($"Rescue_{id:N}", () => Invitation(id, name), (isHolding, delta) => Hold(id, isHolding, delta));

    private string Invitation(Guid id, string name) =>
        _target == id
            ? TextTemplate.Fill(TranslationServer.Translate(ProgressKey).ToString(), new Dictionary<string, string>
            {
                ["name"] = name,
                ["percent"] = ((int)Math.Floor(Progress * 100)).ToString(CultureInfo.InvariantCulture),
            })
            : TextTemplate.Fill(TranslationServer.Translate(InviteKey).ToString(), new Dictionary<string, string> { ["name"] = name });

    // Il progresso, da 0 a 1, di chi rianima <paramref name="id"/>; <c>null</c> se nessuno lo rianima. Chi rianima lo sa da sé; l'ospite dalle
    // regole; gli altri lo contano dal momento in cui l'ospite ha detto chi rianima (è un segno: rialza l'ospite).
    private double? RescueProgress(MatchCombat combat, Guid id)
    {
        if (_target == id)
        {
            return Progress;
        }

        if (combat.RescuerOf(id) is not { } rescuer)
        {
            return null;
        }

        return (!match.IsClient ? simulation.State.Knockouts.HeldSeconds(rescuer) : _clocks.GetValueOrDefault(id)) is { } held
            ? Math.Min(1, held / Parameters.RescueSeconds)
            : 0;
    }

    // Sul client, da quando l'ospite dice chi rianima ciascun compagno.
    private void CountRescues(MatchCombat combat, double delta)
    {
        if (!match.IsClient)
        {
            return;
        }

        var present = match.Present;
        for (var index = 0; index < present.Count; index++)
        {
            var id = present[index].CharacterId;
            _clocks[id] = combat.RescuerOf(id) is not null ? _clocks.GetValueOrDefault(id) + delta : 0;
        }

        _clockGone.Clear();
        foreach (var id in _clocks.Keys)
        {
            if (combat.RescuerOf(id) is null)
            {
                _clockGone.Add(id);
            }
        }

        foreach (var id in _clockGone)
        {
            _clocks.Remove(id);
        }
    }

    // L'anello di questo PC (se è KO) e quelli sopra i compagni a terra.
    private void ShowRings(MatchCombat combat)
    {
        if (_rings is null)
        {
            return;
        }

        var ownId = local()?.CharacterId;
        var seconds = ownId is { } own ? combat.DownSeconds(own) : null;
        _rescuers.Clear();
        string? reviver = null;
        if (seconds is not null)
        {
            var present = match.Present;
            for (var index = 0; index < present.Count; index++)
            {
                var other = present[index];
                if (other.CharacterId != ownId && combat.ToldLife(other.CharacterId) is { Health: > 0 })
                {
                    _rescuers.Add(other.Name);
                }

                if (other.CharacterId != ownId && combat.RescuerOf(ownId!.Value) == other.CharacterId)
                {
                    reviver = other.Name;
                }
            }
        }

        _rings.ShowOwn(seconds is { } left ? KnockoutGauge.Of(left, Parameters.Seconds, RescueProgress(combat, ownId!.Value)) : null, seconds ?? 0, _rescuers, reviver);
        _marks.Clear();
        var camera = view.Camera;
        var presentNow = match.Present;
        for (var index = 0; index < presentNow.Count; index++)
        {
            var id = presentNow[index].CharacterId;
            if (id == ownId || combat.DownSeconds(id) is not { } timeLeft || combat.PawnOf(id) is not { } pawn)
            {
                continue;
            }

            var above = pawn.GlobalPosition + (Vector3.Up * RingHeight);
            if (!camera.IsPositionBehind(above))
            {
                _marks.Add(new RingMark(camera.UnprojectPosition(above), KnockoutGauge.Of(timeLeft, Parameters.Seconds, RescueProgress(combat, id))));
            }
        }

        _rings.ShowOthers(_marks);
    }

    private void OnDowned(PlayerDowned down) =>
        GD.Print($"{Tag} il personaggio {down.CharacterId:D} è KO in {down.LocationId}: ha {Parameters.Seconds.ToString(CultureInfo.InvariantCulture)} s per essere rianimato");

    private void OnRescued(PlayerRescued rescued) =>
        GD.Print($"{Tag} il personaggio {rescued.CharacterId:D} è rianimato da {rescued.RescuerId:D}, con vita {rescued.Health}");
}
