using System.Numerics;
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
    }

    public Guid Id { get; }

    public CombatTeam Team { get; }

    public Rules.Stats.Stats Stats { get; }

    public Health Health { get; }

    public AbilitySlots Abilities { get; }

    /// <summary>I modificatori a tempo.</summary>
    public ActiveEffects Effects { get; }

    /// <summary>
    /// L'esperienza che dà a chi è vicino quando muore (solo i nemici): la mette chi crea il nemico, oggi il
    /// gioco per il nemico di prova e domani la definizione della specie (T-021).
    /// </summary>
    public int ExperienceReward { get; init; }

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

    public void MoveTo(string locationId, Vector3 position)
    {
        ArgumentNullException.ThrowIfNull(locationId);
        LocationId = locationId;
        Position = position;
    }

    /// <summary>Passano <paramref name="deltaSeconds"/> secondi: ricariche, effetti a tempo e protezione.</summary>
    public void Tick(double deltaSeconds)
    {
        Abilities.Tick(deltaSeconds);
        Effects.Tick(deltaSeconds);
        ProtectedSeconds = Math.Max(0, ProtectedSeconds - deltaSeconds);
    }
}
