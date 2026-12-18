using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Death;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Net;

/// <summary>
/// Chi cade nel vuoto torna al campo base (SNZ-114, ARCHITETTURA §6.1). Decide l'ospite; da soli decide questo PC, con lo stesso codice e
/// senza messaggi. Chi è più in basso di <c>death.voidDepth</c> metri sotto il fondo del luogo (<see cref="Voids.IsLost"/>) non ha un
/// pavimento dove atterrare: torna accanto al suo letto del campo base (lo stesso punto della rinascita, <see cref="MatchDeaths.Places.BedOf"/>),
/// con inventario, vita ed esperienza com'erano. Quello di questo PC lo sposta la scena; quello di un client l'ospite, con l'epoca nuova e la
/// correzione della rinascita (<see cref="MatchSync.Respawn"/>): l'ospite non respinge il ritorno, e gli altri lo vedono arrivare da lì.
/// Nessuna RPC. Chi aspetta di rinascere non c'entra: ci torna da sé.
/// <para>Anche una pila a terra rimasta senza pavimento (un aggiornamento ha cambiato il luogo) non si perde: ogni secondo si guarda, e se per
/// due volte di fila sotto non c'è niente, rinasce nel campo base, uguale, dove c'è un pavimento.</para>
/// </summary>
/// <param name="match">La partita: chi c'è, dove, e le entità.</param>
/// <param name="simulation">La simulazione di questo PC, coi combattenti e chi aspetta di rinascere.</param>
/// <param name="local">Il personaggio di questo PC; <c>null</c> se non ce l'ha.</param>
/// <param name="places">Dove si torna e come un punto del mondo si salva.</param>
/// <param name="safeSpot">Un punto sicuro del campo base, per ciò che non ha un personaggio.</param>
/// <param name="save">Salva la partita.</param>
public sealed class MatchFalls(MatchSync match, Simulation simulation, Func<MatchDeaths.Own?> local, MatchDeaths.Places places, Func<Vector3> safeSpot, Action save)
{
    private const string Tag = "[Sanzen] vuoto:";

    // Ogni quanti passi di fisica si guardano le pile a terra.
    private const int ItemsEvery = 60;

    private readonly HashSet<int> _suspects = [];
    private int _steps;

    /// <summary>Un passo di fisica: chi decide guarda chi è nel vuoto e le pile senza pavimento; un client non fa niente.</summary>
    public void Step()
    {
        if (match.IsClient)
        {
            return;
        }

        var depth = simulation.Content.Parameters.Death.VoidDepth;
        var own = local();
        if (own is not null && Voids.IsLost(own.Player.GlobalPosition.Y, depth) && !simulation.State.Deaths.IsWaiting(own.CharacterId))
        {
            ReturnOwn(own);
        }

        var seats = match.Present;
        for (var index = 0; index < seats.Count; index++)
        {
            var present = seats[index];
            if (own is not null && present.CharacterId == own.CharacterId || match.IsDead(present.Peer) || simulation.State.Deaths.IsWaiting(present.CharacterId))
            {
                continue;
            }

            if (match.TryGetLastPosition(present.Peer, out var at) && Voids.IsLost(at.Y, depth))
            {
                var bed = places.PointOf(places.BedOf(present.CharacterId));
                if (match.Respawn(present.Peer, bed))
                {
                    GD.Print($"{Tag} il personaggio {present.CharacterId:D} era a {at.Y:0.0} m: torna al letto del campo base ({bed.X:0.00}, {bed.Y:0.00}, {bed.Z:0.00})");
                }
            }
        }

        if (++_steps % ItemsEvery == 0)
        {
            WatchItems();
        }
    }

    private void ReturnOwn(MatchDeaths.Own own)
    {
        var bed = places.BedOf(own.CharacterId);
        var at = places.PointOf(bed);
        GD.Print($"{Tag} il personaggio {own.CharacterId:D} era a {own.Player.GlobalPosition.Y:0.0} m: torna al letto del campo base, in {bed.LocationId} ({at.X:0.00}, {at.Y:0.00}, {at.Z:0.00})");
        own.Player.PutBack(at);
        simulation.State.Progression.MoveTo(own.CharacterId, new CharacterPlace(bed.LocationId, new CoreVector3(at.X, at.Y, at.Z)));
        save();
    }

    // Una pila a terra va dov'è, finché sotto c'è un pavimento. Il luogo può non essere ancora costruito (lo si costruisce adesso): la
    // seconda occhiata, un secondo dopo, è quella che vale.
    private void WatchItems()
    {
        var seen = new HashSet<int>();
        foreach (var (id, root) in match.Entities.ToList())
        {
            if (root is not GroundItem { Pile: { } pile } || !GodotObject.IsInstanceValid(root))
            {
                continue;
            }

            match.Places?.Prepare(root.GlobalPosition);
            if (match.HasFloorUnder(root.GlobalPosition))
            {
                continue;
            }

            seen.Add(id);
            if (!_suspects.Contains(id))
            {
                continue;
            }

            var (was, yaw) = (root.GlobalPosition, root.GlobalRotation.Y);
            if (match.RemoveEntity(id))
            {
                match.SpawnEntity(GroundItem.Kind, match.FloorUnder(safeSpot()), yaw, true, CharacterWire.PileToText(pile));
                GD.Print($"{Tag} una pila a terra era a ({was.X:0.0}, {was.Y:0.0}, {was.Z:0.0}) senza pavimento sotto: ora è nel campo base");
            }
        }

        _suspects.Clear();
        _suspects.UnionWith(seen);
    }
}
