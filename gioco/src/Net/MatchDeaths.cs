using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Death;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Net;

/// <summary>
/// La morte e la rinascita nella partita (SNZ-42, ARCHITETTURA §6.1). Decide l'ospite; da soli decide questo PC, con lo stesso codice e
/// senza messaggi. A vita zero (<see cref="PlayerKilled"/>) tutto ciò che il personaggio ha addosso passa al suo corpo, nel punto della
/// morte (<see cref="Corpses.Die"/>), la partita si salva e il corpo nasce per tutti come entità (<see cref="Corpse"/>). Passati
/// <c>death.respawnSeconds</c> (<see cref="RespawnDue"/>) il personaggio torna a vita piena accanto a un letto del campo base: quello di
/// questo PC lo sposta la scena, quello di un client l'ospite, con una correzione (<see cref="MatchSync.Respawn"/>). Il livello e
/// l'esperienza non cambiano. A ogni giorno nuovo i corpi vecchi fuori dal dungeon spariscono (<see cref="Corpses.Expire"/>).
/// <para>Un corpo si svuota (SNZ-43) con <see cref="MatchItems"/>, che decide con <see cref="CorpseLoot"/>: qui si trova il corpo di
/// un'entità (<see cref="Find"/>) e, presa una parte, lo si tiene cambiato nella partita (<see cref="Loot"/>), senza salvare: salva chi
/// decide, una volta sola, con l'inventario di chi ha preso. Il corpo rinasce per tutti col testo nuovo e un numero nuovo, e vuoto sparisce.</para>
/// <para>Il nemico ucciso (SNZ-214) lascia il suo corpo col bottino tirato alla morte (<see cref="EnemyFell"/>, <see cref="Corpses.Fall"/>), che si
/// salva e nasce per tutti come il corpo di un personaggio, con la specie e lo stadio nel testo; senza bottino non lascia niente. Svuotato,
/// rinasce vuoto per <c>enemies.fadeSeconds</c>, il tempo di sparire sfumando, e poi sparisce. Fuori dal dungeon resta
/// <c>enemies.corpseDays</c> giorni.</para>
/// <para>Sul client il personaggio di questo PC si vuota da sé quando l'ospite dice che è morto, con la stessa regola
/// (<see cref="Belongings.Strip"/>), e lo dice nel rapporto: l'ospite l'ha già vuotato, e finché aspetta di rinascere non tiene i suoi
/// rapporti (<see cref="HostedCharacters"/>). Il resto lo sa dai messaggi che ci sono già: la vita, la posizione, le entità.</para>
/// Nessuna RPC: la correzione la manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è, dove, e le entità.</param>
/// <param name="simulation">La simulazione di questo PC, coi combattenti e chi aspetta di rinascere.</param>
/// <param name="events">I fatti della simulazione.</param>
/// <param name="local">Il personaggio di questo PC: chi è, il suo nodo e ciò che ha addosso; <c>null</c> se non ce l'ha.</param>
/// <param name="campaign">La partita di chi decide, e come la si tiene e salva.</param>
/// <param name="places">Dove si rinasce e come un punto del mondo si salva.</param>
public sealed class MatchDeaths(MatchSync match, Simulation simulation, GameEvents events, Func<MatchDeaths.Own?> local, MatchDeaths.Keeper campaign, MatchDeaths.Places places)
{
    private const string Tag = "[Sanzen] morte:";

    // Il numero dell'entità di ogni corpo nato qui, e com'è girato.
    private readonly Dictionary<Guid, (int Id, float Yaw)> _entities = [];

    // I corpi dei nemici svuotati che stanno sparendo: il numero dell'entità e quando toglierla, in millisecondi del motore.
    private readonly List<(int Id, ulong At)> _fading = [];
    private bool _isOpen;
    private bool _corpsesShown;
    private bool _stripped;

    /// <summary>Il personaggio di questo PC: chi è, il nodo che si muove e ciò che ha addosso.</summary>
    public sealed record Own(Guid CharacterId, PlayerController Player, CarriedItems Carried);

    /// <summary>La partita di chi decide: com'è adesso, e come tenerla cambiata e, se chiesto, salvarla.</summary>
    public sealed record Keeper(Func<Campaign?> Current, Func<Campaign, bool, Result<Campaign>> Commit);

    /// <summary>
    /// Il punto accanto al letto in cui rinasce un personaggio, il punto del mondo di un posto salvato, il contrario, quali luoghi sono
    /// dungeon e se il luogo del proprio corpo è chiuso a un personaggio (il blocco del morto, SNZ-44: finché non c'è, mai).
    /// </summary>
    public sealed record Places(Func<Guid, CharacterLocation> BedOf, Func<CharacterLocation, Vector3> PointOf, Func<Vector3, CharacterLocation> LocationOf, Func<string, bool> IsDungeon,
        Func<Guid, CharacterLocation, bool> IsBarred);

    /// <summary>Un corpo della partita col numero della sua entità e il punto in cui sta.</summary>
    public sealed record Found(CampaignCorpse Corpse, Vector3 Position);

    /// <summary>I corpi nati per tutti da qui: di ognuno, il numero della sua entità.</summary>
    public IReadOnlyDictionary<Guid, int> Shown => _entities.ToDictionary(entity => entity.Key, entity => entity.Value.Id);

    /// <summary>La scena è pronta: chi decide segue le morti, le rinascite e i giorni.</summary>
    public void Open()
    {
        if (match.IsClient || _isOpen)
        {
            return;
        }

        _isOpen = true;
        events.PlayerKilled += OnPlayerKilled;
        events.RespawnDue += OnRespawnDue;
        events.DayStarted += OnDayStarted;
    }

    /// <summary>La scena si chiude.</summary>
    public void Close()
    {
        if (_isOpen)
        {
            _isOpen = false;
            events.PlayerKilled -= OnPlayerKilled;
            events.RespawnDue -= OnRespawnDue;
            events.DayStarted -= OnDayStarted;
        }

        _entities.Clear();
        _fading.Clear();
    }

    /// <summary>Un passo di fisica: chi decide fa nascere i corpi della partita, appena c'è; sul client il personaggio morto si vuota.</summary>
    public void Step()
    {
        for (var index = _fading.Count - 1; index >= 0; index--)
        {
            if (Time.GetTicksMsec() >= _fading[index].At)
            {
                match.RemoveEntity(_fading[index].Id);
                _fading.RemoveAt(index);
            }
        }

        if (_isOpen && !_corpsesShown && campaign.Current() is { } current)
        {
            _corpsesShown = true;
            foreach (var corpse in Corpses.Of(current))
            {
                Show(current, corpse, 0f);
            }
        }

        if (match.IsClient && local() is { } own)
        {
            var isDead = own.Player.IsDead;
            if (isDead && !_stripped)
            {
                var taken = Belongings.Strip(own.Carried.Inventory, own.Carried.Equipment);
                own.Carried.OwnerIsDead = true;
                GD.Print($"{Tag} morto: {taken.Count} pile restano al corpo");
                Save();
            }

            _stripped = isDead;
        }
    }

    private void OnPlayerKilled(PlayerKilled kill)
    {
        if (campaign.Current() is not { } current)
        {
            return;
        }

        var at = new Vector3(kill.Position.X, kill.Position.Y, kill.Position.Z);
        var corpseId = Guid.NewGuid();

        // Il personaggio di questo PC ha addosso ciò che dice la scena, non ancora la partita.
        var own = local();
        if (own is not null && own.CharacterId == kill.CharacterId)
        {
            current = current with { Characters = [.. current.Characters.Select(character => character.CharacterId == own.CharacterId ? own.Carried.WriteTo(character) : character)] };
        }

        var dead = Corpses.Die(current, kill.CharacterId, places.LocationOf(at), simulation.State.Calendar.Day, corpseId);
        if (own is not null && own.CharacterId == kill.CharacterId)
        {
            Belongings.Strip(own.Carried.Inventory, own.Carried.Equipment);
        }

        var saved = campaign.Commit(dead, true);
        var corpse = Corpses.Of(dead).FirstOrDefault(corpse => corpse.CorpseId == corpseId);
        GD.Print($"{Tag} il personaggio {kill.CharacterId:D} è morto in {places.LocationOf(at).LocationId}: il corpo porta {corpse?.Items.Count ?? 0} pile; {(saved.IsSuccess ? "partita salvata" : $"partita NON salvata ({saved.Errors[0]})")}");
        if (corpse is not null)
        {
            Show(dead, corpse, YawOf(kill.CharacterId));
        }
    }

    private void OnRespawnDue(RespawnDue due)
    {
        var bed = places.BedOf(due.CharacterId);
        var at = places.PointOf(bed);
        if (!simulation.State.Combat.TryGet(due.CharacterId, out var fighter))
        {
            return; // è uscito: rientrando è già rinato
        }

        fighter.Health.Revive();
        if (local() is { } own && own.CharacterId == due.CharacterId)
        {
            own.Player.PutBack(at);
            own.Carried.OwnerIsDead = false;
            simulation.State.Progression.MoveTo(due.CharacterId, new CharacterPlace(bed.LocationId, new CoreVector3(at.X, at.Y, at.Z)));
            Save();
        }
        else if (match.Present.FirstOrDefault(present => present.CharacterId == due.CharacterId) is { } present)
        {
            match.Respawn(present.Peer, at);
        }

        GD.Print($"{Tag} il personaggio {due.CharacterId:D} rinasce al letto, in {bed.LocationId} ({bed.X:0.00}, {bed.Y:0.00}, {bed.Z:0.00})");
    }

    private void OnDayStarted(DayStarted started)
    {
        if (campaign.Current() is not { } current)
        {
            return;
        }

        var parameters = simulation.Content.Parameters;
        var (after, gone) = Corpses.Expire(current, started.GameDay, parameters.Death.CorpseDays, parameters.Enemies.CorpseDays, places.IsDungeon);
        if (gone.Count == 0)
        {
            return;
        }

        foreach (var corpse in gone)
        {
            if (_entities.Remove(corpse.CorpseId, out var shown))
            {
                match.RemoveEntity(shown.Id);
            }
        }

        var saved = campaign.Commit(after, true);
        GD.Print($"{Tag} giorno {started.GameDay}: {gone.Count} corpi spariscono; {(saved.IsSuccess ? "partita salvata" : $"partita NON salvata ({saved.Errors[0]})")}");
    }

    /// <summary>
    /// Su chi decide (SNZ-214): il nemico <paramref name="enemyId"/>, della specie e dello stadio detti, è morto in <paramref name="at"/>, girato
    /// di <paramref name="yaw"/>, col bottino <paramref name="loot"/>. Il suo corpo entra nella partita, che si salva, e nasce per tutti; si
    /// vede quando il nemico, finita l'animazione della morte, sparisce. Senza bottino, o senza partita, niente.
    /// </summary>
    public void EnemyFell(Guid enemyId, SpeciesId species, StageId stage, Vector3 at, float yaw, IReadOnlyList<ItemPile> loot)
    {
        ArgumentNullException.ThrowIfNull(loot);
        if (!_isOpen || campaign.Current() is not { } current || loot.Count == 0)
        {
            return;
        }

        var corpseId = Guid.NewGuid();
        var where = places.LocationOf(at);
        var fallen = Corpses.Fall(current, enemyId, new CorpseEnemy(species, stage), where, simulation.State.Calendar.Day, corpseId,
            [.. loot.Select(CarriedItems.ToStack).OfType<ItemStack>()]);
        var saved = campaign.Commit(fallen, true);
        GD.Print($"{Tag} il nemico {species.Value}/{stage.Value} lascia il corpo in {where.LocationId} con {loot.Count} pile; {(saved.IsSuccess ? "partita salvata" : $"partita NON salvata ({saved.Errors[0]})")}");
        if (Corpses.Of(fallen).FirstOrDefault(corpse => corpse.CorpseId == corpseId) is { } corpse)
        {
            Show(fallen, corpse, yaw);
        }
    }

    // ---------------------------------------------------------------- svuotare un corpo (SNZ-43)

    /// <summary>Su chi decide: il corpo che è l'entità <paramref name="entityId"/>, e dove sta; <c>null</c> se non c'è più (preso, sparito, rinato con un altro numero).</summary>
    public Found? Find(int entityId)
    {
        var corpseId = _entities.Where(entity => entity.Value.Id == entityId).Select(entity => (Guid?)entity.Key).FirstOrDefault();
        if (corpseId is null || campaign.Current() is not { } current)
        {
            return null;
        }

        return Corpses.Of(current).FirstOrDefault(corpse => corpse.CorpseId == corpseId) is { } corpse && match.Entities.TryGetValue(entityId, out var node)
            ? new Found(corpse, node.GlobalPosition)
            : null;
    }

    /// <summary>Su chi decide: il personaggio del peer, se ce l'ha.</summary>
    public Guid? CharacterOf(int peer) => peer == match.OwnPeer
        ? local()?.CharacterId
        : match.Present.FirstOrDefault(present => present.Peer == peer)?.CharacterId;

    /// <summary>Su chi decide: se il luogo del corpo è chiuso al personaggio <paramref name="characterId"/> (SNZ-44).</summary>
    public bool IsBarred(Guid characterId, CampaignCorpse corpse)
    {
        ArgumentNullException.ThrowIfNull(corpse);
        return places.IsBarred(characterId, corpse.Location);
    }

    /// <summary>
    /// Su chi decide: al corpo resta <paramref name="left"/>. La partita lo tiene senza salvare (salva chi ha deciso, con l'inventario di chi
    /// ha preso); il corpo rinasce per tutti col testo nuovo, girato com'era, e se non gli resta niente sparisce.
    /// </summary>
    public void Loot(CampaignCorpse corpse, IReadOnlyList<ItemStack> left)
    {
        ArgumentNullException.ThrowIfNull(corpse);
        ArgumentNullException.ThrowIfNull(left);
        if (campaign.Current() is not { } current)
        {
            return;
        }

        var after = Corpses.Loot(current, corpse.CorpseId, left);
        campaign.Commit(after, false);
        var yaw = 0f;
        if (_entities.Remove(corpse.CorpseId, out var shown))
        {
            yaw = shown.Yaw;
            match.RemoveEntity(shown.Id);
        }

        if (Corpses.Of(after).FirstOrDefault(each => each.CorpseId == corpse.CorpseId) is { } still)
        {
            Show(after, still, yaw);
        }
        else if (corpse.Enemy is not null && Show(after, corpse with { Items = [] }, yaw, false) is var fading and > 0)
        {
            // SNZ-214: il corpo del nemico svuotato sparisce sfumando, poi se ne va per tutti.
            _fading.Add((fading, Time.GetTicksMsec() + (ulong)(simulation.Content.Parameters.Enemies.FadeSeconds * 1000)));
        }

        GD.Print($"{Tag} dal corpo {corpse.CorpseId:D} restano {left.Count} pile{(left.Count == 0 ? ": sparisce" : string.Empty)}");
    }

    // Il corpo nasce per tutti, col numero della sua entità; se è da tenere, lo si ricorda come il corpo della partita.
    private int Show(Campaign current, CampaignCorpse corpse, float yaw, bool kept = true)
    {
        var character = current.Characters.FirstOrDefault(character => character.CharacterId == corpse.CharacterId);
        var look = new CorpseLook(corpse.CorpseId, corpse.CharacterId, character?.CharacterClass.Value ?? string.Empty, character?.Appearance, character?.Name ?? string.Empty,
            [.. corpse.Items.Select(stack => new NetItem(stack.ItemInstanceId, stack.ItemId.Value, stack.Quantity))], corpse.Enemy?.Species.Value, corpse.Enemy?.Stage.Value);
        var at = match.FloorUnder(places.PointOf(corpse.Location));
        var id = match.SpawnEntity(Corpse.Kind, at, yaw, false, Corpse.TextOf(look));
        if (id > 0 && kept)
        {
            _entities[corpse.CorpseId] = (id, yaw);
        }

        return id;
    }

    // Girato come quando è caduto: il personaggio di questo PC o la pedina di un altro.
    private float YawOf(Guid characterId)
    {
        if (local() is { } own && own.CharacterId == characterId)
        {
            return own.Player.GlobalRotation.Y;
        }

        return match.Combat?.PawnOf(characterId) is { } pawn ? pawn.GlobalRotation.Y : 0f;
    }

    private void Save()
    {
        if (campaign.Current() is { } current && campaign.Commit(current, true) is { IsSuccess: false } saved)
        {
            GD.PrintErr($"{Tag} partita non salvata: {saved.Errors[0]}");
        }
    }
}
