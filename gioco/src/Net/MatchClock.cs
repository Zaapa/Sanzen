using System;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Time;
using Sanzen.Core.Sim;

namespace Sanzen.Net;

/// <summary>
/// L'ora della partita uguale per tutti (SNZ-23, ARCHITETTURA §6.4). La decide l'ospite, che la dice a chi entra, a ogni salto e ogni
/// <see cref="NetTiming.TimeIntervalSec"/> secondi; il client la segue (<see cref="GameCalendar.Follow"/>), e se l'ospite tace si ferma.
/// Nessuna RPC: le manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è.</param>
/// <param name="simulation">La simulazione, col calendario.</param>
/// <param name="hasCharacter">Se questo PC ha già il suo personaggio: da lì in poi la simulazione la fa avanzare la scena.</param>
public sealed class MatchClock(MatchSync match, Simulation simulation, Func<bool> hasCharacter)
{
    private readonly GameCalendar _calendar = simulation.State.Calendar;
    private double _elapsed = double.NegativeInfinity;
    private double _wait;
    private double _silence;
    private long _tick;

    /// <summary>Un passo di fisica.</summary>
    public void Step(double delta)
    {
        if (match.IsHost)
        {
            StepHost(delta);
        }
        else if (match.IsClient)
        {
            StepClient(delta);
        }
    }

    /// <summary>Sull'ospite: il gioco si è fermato, o riprende.</summary>
    public void TellAll(bool isPassing)
    {
        if (!match.IsHost || !_calendar.IsDeciding)
        {
            return;
        }

        _wait = NetTiming.TimeIntervalSec;
        var update = Now(isPassing);
        foreach (var peer in match.Session!.PeersInWorld)
        {
            match.SendTime(peer, update);
        }
    }

    /// <summary>Sull'ospite: il client <paramref name="peer"/> è appena entrato. Se qui non si gioca ancora, l'ora gliela dice il primo passo.</summary>
    public void Welcome(int peer)
    {
        if (_calendar.IsDeciding)
        {
            match.SendTime(peer, Now(!match.GetTree().Paused));
        }
    }

    /// <summary>Sul client: l'ora detta dall'ospite; <c>null</c> se il messaggio non si legge, e resta quella di prima.</summary>
    public void Receive(TimeUpdate? update)
    {
        if (update is null)
        {
            match.LogRefusal(MatchSync.HostPeer, "[Sanzen] tempo: un'ora che non esiste, scartata");
            return;
        }

        _silence = 0;
        _calendar.Follow(update.Day, update.MinuteOfDay, update.TotalGameMinutes, update.PartOfMinute);
        if (!update.IsPassing)
        {
            _calendar.Hold();
        }
    }

    private TimeUpdate Now(bool isPassing) => new(_calendar.Day, _calendar.MinuteOfDay, _calendar.PartOfMinute, _calendar.TotalGameMinutes, isPassing);

    private void StepHost(double delta)
    {
        if (!_calendar.IsDeciding)
        {
            return;
        }

        // Un salto (il mattino dopo, il comando di prova, la partita appena ripresa) si dice subito.
        _wait -= delta;
        var elapsed = _calendar.ElapsedMinutes;
        var jumped = Math.Abs(elapsed - _elapsed) > GameCalendar.JumpMinutes;
        _elapsed = elapsed;
        if (jumped || _wait <= 0)
        {
            TellAll(true);
        }
    }

    private void StepClient(double delta)
    {
        _silence += delta;
        if (_silence > NetTiming.TimeSilenceSec)
        {
            _calendar.Hold();
        }

        if (!hasCharacter())
        {
            // Mentre si crea il personaggio la scena non fa avanzare la simulazione, ma dietro si vede il cielo.
            simulation.Tick(new SimTick(++_tick, delta));
        }
    }
}
