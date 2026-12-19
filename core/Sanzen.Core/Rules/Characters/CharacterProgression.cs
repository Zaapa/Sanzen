using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Lo stato della crescita dei personaggi in partita (T-014), uno per simulazione dentro
/// <c>GameState</c>: per ogni personaggio presente il livello, l'esperienza e dove si trova. Al nemico
/// ucciso (<see cref="EnemyKilled"/>, sottoscritto in <c>SimulationBuilder</c>) dà l'esperienza a tutti i
/// personaggi vicini, nell'ordine in cui sono entrati, e pubblica <see cref="CharacterLeveledUp"/> per chi
/// sale di livello. Il livello e l'esperienza vengono dal salvataggio (<see cref="Track"/>) e ci tornano
/// (<see cref="ProgressOf"/>).
/// </summary>
public sealed class CharacterProgression
{
    private readonly List<Guid> _order = [];
    private readonly Dictionary<Guid, CharacterProgress> _progress = [];
    private readonly Dictionary<Guid, CharacterPlace> _places = [];

    /// <summary>I personaggi presenti, nell'ordine in cui sono entrati.</summary>
    public IReadOnlyList<Guid> Characters => _order;

    /// <summary>Il personaggio <paramref name="characterId"/> entra in partita col livello e l'esperienza salvati.</summary>
    public void Track(Guid characterId, CharacterProgress progress)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(progress.Level, 1, nameof(progress));
        ArgumentOutOfRangeException.ThrowIfNegative(progress.Experience, nameof(progress));
        ArgumentOutOfRangeException.ThrowIfNegative(progress.JobExperience, nameof(progress));
        if (!_progress.ContainsKey(characterId))
        {
            _order.Add(characterId);
        }

        _progress[characterId] = progress;
    }

    /// <summary>Dove si trova ora il personaggio: lo dice il gioco, che muove i corpi.</summary>
    public void MoveTo(Guid characterId, CharacterPlace place)
    {
        if (!_progress.ContainsKey(characterId))
        {
            throw new KeyNotFoundException($"Il personaggio {characterId:D} non è in partita.");
        }

        _places[characterId] = place;
    }

    /// <summary>
    /// Il personaggio è uscito: non è più vicino a niente, quindi non riceve esperienza. Il livello e l'esperienza
    /// restano, e il salvataggio li scrive.
    /// </summary>
    public void Leave(Guid characterId) => _places.Remove(characterId);

    /// <summary>L'ultimo posto detto dal gioco per il personaggio; <c>null</c> se non ne ha ancora detto uno.</summary>
    public CharacterPlace? PlaceOf(Guid characterId) => _places.TryGetValue(characterId, out var place) ? place : null;

    /// <summary>Il livello e l'esperienza del personaggio presente <paramref name="characterId"/>.</summary>
    public CharacterProgress ProgressOf(Guid characterId) =>
        _progress.TryGetValue(characterId, out var progress)
            ? progress
            : throw new KeyNotFoundException($"Il personaggio {characterId:D} non è in partita.");

    /// <summary>
    /// Un lavoro riuscito (<see cref="ItemCrafted"/>, SNZ-273) dà a chi l'ha fatto l'esperienza del suo job. Il lavoro col clic dà sempre quella
    /// di <see cref="CraftingParameters.QuickCraftExperience"/>, alla Fucina come al Laboratorio; il lavoro a mano quella che dice l'evento
    /// (<see cref="ItemCrafted.Experience"/>, SNZ-275). Un lavoro senza nome di chi l'ha fatto, o di
    /// chi non è in partita, non dà niente.
    /// </summary>
    public void OnItemCrafted(ItemCrafted crafted, CraftingParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(crafted);
        ArgumentNullException.ThrowIfNull(parameters);
        if (crafted.CrafterId is not { } crafterId || !_progress.TryGetValue(crafterId, out var before))
        {
            return;
        }

        var gained = Math.Max(0, crafted.Experience ?? parameters.QuickCraftExperience);
        var experience = (int)Math.Min((long)before.JobExperience + gained, int.MaxValue);
        _progress[crafterId] = before with { JobExperience = experience };
    }

    /// <summary>
    /// Il personaggio presente <paramref name="characterId"/> sblocca il nodo <paramref name="node"/> dell'albero di
    /// <paramref name="characterClass"/> coi punti di quella classe (SNZ-345, <see cref="ClassTrees.Unlock"/>): se passa, il suo
    /// <see cref="CharacterProgress.Classes"/> è il libro nuovo; se no, niente cambia e torna il no. Lo chiama solo chi decide.
    /// </summary>
    public Result<ClassBook> UnlockNode(Guid characterId, ClassDef characterClass, ClassNodeId node)
    {
        var before = ProgressOf(characterId);
        var unlocked = ClassTrees.Unlock(before.Book, characterClass, node);
        if (unlocked.IsSuccess)
        {
            _progress[characterId] = before with { Classes = unlocked.Value };
        }

        return unlocked;
    }

    /// <summary>
    /// Il personaggio presente <paramref name="characterId"/> mette <paramref name="ability"/> (o niente) nel posto <paramref name="slot"/> della
    /// configurazione di <paramref name="characterClass"/> (SNZ-351, <see cref="ClassLoadouts.Assign"/>): se passa, il suo
    /// <see cref="CharacterProgress.Classes"/> è il libro nuovo; se no, niente cambia e torna il no. Lo chiama solo chi decide.
    /// </summary>
    public Result<ClassBook> AssignSlot(Guid characterId, ClassDef characterClass, int slot, AbilityId? ability, int slotCount)
    {
        var before = ProgressOf(characterId);
        var assigned = ClassLoadouts.Assign(before.Book, characterClass, slot, ability, slotCount);
        if (assigned.IsSuccess)
        {
            _progress[characterId] = before with { Classes = assigned.Value };
        }

        return assigned;
    }

    /// <summary>Il personaggio presente <paramref name="characterId"/> ha <paramref name="points"/> punti in più di <paramref name="characterClass"/> (SNZ-345), e di nessun'altra.</summary>
    public void AddClassPoints(Guid characterId, ClassId characterClass, int points)
    {
        var before = ProgressOf(characterId);
        _progress[characterId] = before with { Classes = ClassTrees.AddPoints(before.Book, characterClass, points) };
    }

    /// <summary>
    /// La run di un personaggio presente è finita (SNZ-347): i suoi punti vanno alla classe della run, e a nessun'altra. Di chi non è in partita, o
    /// senza punti, niente.
    /// </summary>
    public void OnClassRunEnded(ClassRunEnded ended)
    {
        ArgumentNullException.ThrowIfNull(ended);
        if (ended.Points > 0 && _progress.ContainsKey(ended.CharacterId))
        {
            AddClassPoints(ended.CharacterId, ended.Class, ended.Points);
        }
    }

    /// <summary>L'esperienza di <paramref name="kill"/> ai personaggi vicini; un <see cref="CharacterLeveledUp"/> per chi sale.</summary>
    public void OnEnemyKilled(EnemyKilled kill, ProgressionParameters parameters, Action<IDomainEvent> publish)
    {
        ArgumentNullException.ThrowIfNull(kill);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(publish);
        foreach (var characterId in _order)
        {
            // Un personaggio di cui il gioco non ha ancora detto dove sia non è vicino a niente.
            if (!_places.TryGetValue(characterId, out var place) || !Progression.SharesKill(place, kill, parameters))
            {
                continue;
            }

            var before = _progress[characterId];
            var after = Progression.Gain(before, kill.Experience, parameters);
            _progress[characterId] = after;
            if (after.Level > before.Level)
            {
                publish(new CharacterLeveledUp(characterId, before.Level, after.Level));
            }
        }
    }
}
