using System;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Save;
using Sanzen.Gameplay;

namespace Sanzen.Net;

/// <summary>
/// Le pile che aspettano a terra al campo base (SNZ-198, <see cref="Campaign.BaseCampGround"/>): quelle che, leggendo un salvataggio
/// di prima della griglia, non sono entrate nell'inventario del loro personaggio. Appena la scena è pronta chi decide (l'ospite, o da
/// soli questo PC) le fa nascere a terra al campo base, per tutti, e salva la partita senza: da lì sono oggetti a terra come gli altri.
/// Nessuna RPC: le entità le manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita, che fa nascere le entità.</param>
/// <param name="current">La partita di chi decide, com'è adesso.</param>
/// <param name="commit">Tiene e salva la partita cambiata.</param>
/// <param name="baseCamp">Il punto del campo base, nel mondo.</param>
public sealed class MatchLeftovers(MatchSync match, Func<Campaign?> current, Func<Campaign, Result<Campaign>> commit, Func<Vector3> baseCamp)
{
    private const string Tag = "[Sanzen] oggetti:";

    private bool _done;

    /// <summary>Un passo di fisica: la prima volta che c'è la partita, chi decide fa nascere le pile e le toglie dalla partita.</summary>
    public void Step()
    {
        if (_done || match.IsClient || current() is not { } campaign)
        {
            return;
        }

        _done = true;
        if (campaign.BaseCampGround is not { Count: > 0 } piles)
        {
            return;
        }

        var at = match.FloorUnder(baseCamp());
        foreach (var stack in piles)
        {
            match.SpawnEntity(GroundItem.Kind, at, 0f, true, CharacterWire.PileToText(CarriedItems.ToPile(stack)!));
        }

        var saved = commit(campaign with { BaseCampGround = [] });
        GD.Print($"{Tag} {piles.Count} pile senza posto nella griglia sono a terra al campo base{(saved.IsSuccess ? string.Empty : $" (partita NON salvata: {saved.Errors[0]})")}");
    }
}
