using System;
using System.Collections.Generic;
using Sanzen.Gameplay;

namespace Sanzen.Net;

/// <summary>
/// I compagni della partita per i segni a schermo (SNZ-94): dove si vede la loro pedina, il nome dei personaggi presenti
/// e la vita detta dall'ospite, uguali sull'ospite e sui client. Da soli non c'è nessuno.
/// </summary>
public sealed class MatchCompanions(MatchSync match) : ICompanionSight
{
    public void AddTo(List<CompanionInSight> companions)
    {
        ArgumentNullException.ThrowIfNull(companions);

        // Chi è in un altro luogo (SNZ-24) non ha segni: di lui non si vede niente.
        var here = match.Places is { } places && match.PositionOf(match.OwnPeer) is { } own ? places.NameAt(own) : null;

        // Per indice: si chiama a ogni fotogramma, e un foreach sull'interfaccia fa nascere ogni volta il suo enumeratore.
        var present = match.Present;
        for (var i = 0; i < present.Count; i++)
        {
            if (present[i].Peer != match.OwnPeer && match.Avatars.TryGetValue(present[i].Peer, out var pawn)
                && (here is null || match.Places!.NameAt(pawn.GlobalPosition) == here))
            {
                var (health, most) = match.Combat?.ToldLife(present[i].CharacterId) ?? default;
                companions.Add(new CompanionInSight(present[i].CharacterId, present[i].Name, pawn.GlobalPosition, health, most, (pawn as PlayerAvatar)?.Lowered ?? 0f));
            }
        }
    }
}
