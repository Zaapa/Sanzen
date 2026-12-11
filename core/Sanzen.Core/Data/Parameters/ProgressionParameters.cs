namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// La crescita del personaggio (<c>progression</c> in <c>parametri.json</c>, T-014, RF-12).
/// </summary>
/// <param name="ShareRadius">
/// La distanza, in metri, entro la quale un personaggio nello stesso luogo del nemico ucciso ne riceve
/// l'esperienza; maggiore di 0.
/// </param>
/// <param name="ExperiencePerKill">
/// L'esperienza di base di un nemico ucciso; maggiore di 0. È il valore di oggi per ogni nemico: quando
/// le specie avranno la loro quantità nella definizione (T-021), la darà chi pubblica l'uccisione.
/// </param>
/// <param name="LevelThresholds">
/// L'esperienza totale per raggiungere il livello 2, 3, 4…: almeno una, ognuna maggiore di 0 e della
/// precedente. Il livello massimo è il numero delle soglie più 1.
/// </param>
/// <param name="MaxHealthPerLevel">I punti di vita massima in più per ogni livello oltre il primo; 0 o più.</param>
/// <param name="DamagePerLevel">I punti di danno in più per ogni livello oltre il primo; 0 o più.</param>
public sealed record ProgressionParameters(
    double ShareRadius,
    int ExperiencePerKill,
    IReadOnlyList<int> LevelThresholds,
    int MaxHealthPerLevel,
    int DamagePerLevel);
