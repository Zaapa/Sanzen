using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Localization;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Ciò che si prende con <c>interact</c> (SNZ-43): le pile a terra e i corpi a portata del personaggio di questo PC, come posti
/// dell'invito (<see cref="InteractionInvite.Nearby"/>), che sceglie fra loro e i posti dei luoghi con la stessa regola. Il posto sta
/// sull'entità, che se lo porta via quando sparisce. Usarlo, su una pila, chiede di raccoglierla per la stessa strada della schermata
/// (<see cref="IItemExchange.PickUp"/>); su un corpo apre la lista dei suoi oggetti. Che cosa è a portata lo dice chi decide le
/// raccolte: qui nessuna regola.
/// </summary>
/// <param name="find">Mette nella lista, svuotata, le pile e i corpi a portata adesso, col numero della loro entità; senza allocare.</param>
/// <param name="pickUp">Chiede di raccogliere la pila col numero dato.</param>
/// <param name="openCorpse">Apre la lista del corpo col numero dato.</param>
public sealed class ItemsInReach(Action<List<(int Id, Node3D Entity)>> find, Action<int> pickUp, Action<int> openCorpse)
{
    /// <summary>Il testo dell'invito su una pila, con <c>{name}</c>.</summary>
    public const string PickUpKey = "interaction.pick_up";

    /// <summary>Il testo dell'invito su un corpo, con <c>{name}</c>.</summary>
    public const string CorpseKey = "interaction.corpse";

    /// <summary>Il testo dell'invito sul corpo di un nemico, con <c>{name}</c>, il nome della specie (SNZ-214).</summary>
    public const string EnemyCorpseKey = "interaction.enemy_corpse";

    private const string SpotName = "Invite";

    private readonly List<(int Id, Node3D Entity)> _found = [];
    private readonly List<InteractionSpot> _spots = [];
    private readonly Dictionary<int, InteractionSpot> _made = [];
    private readonly List<GroundItem> _named = [];
    private readonly List<GroundItem> _namedNow = [];
    private ulong _frame = ulong.MaxValue;

    /// <summary>I posti a portata adesso, gli stessi per tutto il fotogramma.</summary>
    public IReadOnlyList<InteractionSpot> Spots()
    {
        var frame = Engine.GetProcessFrames();
        if (frame == _frame)
        {
            return _spots;
        }

        _frame = frame;
        _spots.Clear();
        find(_found);
        _namedNow.Clear();
        foreach (var (id, entity) in _found)
        {
            if (entity is GroundItem { } item)
            {
                item.NameShown = true;
                _namedNow.Add(item);
            }

            if ((_made.TryGetValue(id, out var spot) && GodotObject.IsInstanceValid(spot) ? spot : Make(id, entity)) is { } made)
            {
                _spots.Add(made);
            }
        }

        // Il nome si legge solo di ciò che invita adesso: le pile che escono dalla portata lo perdono (SNZ-245).
        foreach (var gone in _named)
        {
            if (GodotObject.IsInstanceValid(gone) && !_namedNow.Contains(gone))
            {
                gone.NameShown = false;
            }
        }

        _named.Clear();
        _named.AddRange(_namedNow);
        return _spots;
    }

    private InteractionSpot? Make(int id, Node3D entity)
    {
        InteractionSpot? spot = entity switch
        {
            GroundItem item => InteractionSpot.On(SpotName, () => Fill(PickUpKey, item.Pile is { } pile ? ItemText.Of(pile) : string.Empty), () => pickUp(id)),
            Corpse corpse => InteractionSpot.On(SpotName, () => Fill(corpse.IsEnemy ? EnemyCorpseKey : CorpseKey, corpse.DeadName), () => openCorpse(id)),
            _ => null,
        };
        if (spot is null)
        {
            return null;
        }

        // Le entità sparite si portano via il loro posto: qui se ne dimentica il numero.
        foreach (var gone in _made.Where(made => !GodotObject.IsInstanceValid(made.Value)).Select(made => made.Key).ToList())
        {
            _made.Remove(gone);
        }

        entity.AddChild(spot);
        _made[id] = spot;
        return spot;
    }

    private static string Fill(string key, string name) =>
        TextTemplate.Fill(TranslationServer.Translate(key).ToString(), new Dictionary<string, string> { ["name"] = name });
}
