using System.Numerics;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Le regole della crescita del personaggio (T-014, RF-12), coi numeri di <c>progression</c> in
/// <c>parametri.json</c>: il livello che vale un'esperienza, l'esperienza guadagnata (anche più livelli in
/// un colpo solo), ciò che il livello aggiunge alla vita massima e al danno, e chi è abbastanza vicino a
/// un'uccisione per riceverne l'esperienza.
/// </summary>
public static class Progression
{
    /// <summary>Il livello che vale l'esperienza totale <paramref name="experience"/>: 1 più le soglie raggiunte.</summary>
    public static int LevelFor(int experience, ProgressionParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var level = 1;
        foreach (var threshold in parameters.LevelThresholds)
        {
            if (experience < threshold)
            {
                break;
            }

            level++;
        }

        return level;
    }

    /// <summary>
    /// <paramref name="progress"/> con <paramref name="amount"/> di esperienza in più: il livello sale di
    /// tutte le soglie superate, e non scende mai (nemmeno se le soglie cambiano in <c>parametri.json</c>).
    /// </summary>
    public static CharacterProgress Gain(CharacterProgress progress, int amount, ProgressionParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        // L'esperienza non supera il massimo di un int: oltre, resta lì (il livello massimo è già raggiunto).
        var experience = (int)Math.Min((long)progress.Experience + amount, int.MaxValue);
        return progress with { Level = Math.Max(progress.Level, LevelFor(experience, parameters)), Experience = experience };
    }

    /// <summary>Ciò che il livello <paramref name="level"/> aggiunge: i valori per livello, per ogni livello oltre il primo.</summary>
    public static LevelBonus Bonus(int level, ProgressionParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        var levelsGained = level - 1;
        return new LevelBonus(levelsGained * parameters.MaxHealthPerLevel, levelsGained * parameters.DamagePerLevel);
    }

    /// <summary>
    /// L'esperienza totale che porta oltre il livello <paramref name="level"/>: la sua soglia in
    /// <c>levelThresholds</c>, o nessuna all'ultimo livello (T-016, la schermata dell'inventario).
    /// </summary>
    public static int? ExperienceForNextLevel(int level, ProgressionParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        return level - 1 < parameters.LevelThresholds.Count ? parameters.LevelThresholds[level - 1] : null;
    }

    /// <summary>La vita massima al livello <paramref name="level"/>: quella di base del personaggio più quella del livello.</summary>
    public static int MaxHealth(int level, PlayerParameters player, ProgressionParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(player);
        return player.MaxHealth + Bonus(level, parameters).MaxHealth;
    }

    /// <summary>Se <paramref name="place"/> è nel luogo dell'uccisione ed entro <c>shareRadius</c> dal suo punto.</summary>
    public static bool SharesKill(CharacterPlace place, EnemyKilled kill, ProgressionParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(kill);
        ArgumentNullException.ThrowIfNull(parameters);
        return string.Equals(place.LocationId, kill.LocationId, StringComparison.Ordinal)
            && Vector3.Distance(place.Position, kill.Position) <= parameters.ShareRadius;
    }
}
