using System.Globalization;

namespace Sanzen.Core.Save;

/// <summary>
/// Le copie di riserva del server dedicato (docs/proposte/SERVER_DEDICATO.md §3.2, SNZ-292): a ogni salvataggio a intervalli una
/// copia datata di <c>campaign.json</c> in <see cref="Directory"/>; restano le <c>backupsKept</c> più recenti e, delle più vecchie,
/// la più recente di ognuno degli ultimi <see cref="DailyDays"/> giorni. Le altre si cancellano. Un file che non ha il nome di una
/// copia non si tocca mai.
/// </summary>
public static class ServerBackups
{
    /// <summary>La cartella delle copie, nella cartella del server.</summary>
    public const string Directory = "riserva";

    /// <summary>Per quanti giorni resta una copia al giorno, oltre alle più recenti.</summary>
    public const int DailyDays = 7;

    private const string Prefix = "campaign-";
    private const string Suffix = ".json";
    private const string Stamp = "yyyyMMdd-HHmmss";

    /// <summary>Il nome della copia fatta in quell'istante (UTC, al secondo).</summary>
    public static string NameOf(DateTimeOffset at) => Prefix + at.UtcDateTime.ToString(Stamp, CultureInfo.InvariantCulture) + Suffix;

    /// <summary>L'istante di una copia dal suo nome, o <c>null</c> se il nome non è quello di una copia.</summary>
    public static DateTime? TimeOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (!name.StartsWith(Prefix, StringComparison.Ordinal) || !name.EndsWith(Suffix, StringComparison.Ordinal))
        {
            return null;
        }

        var stamp = name[Prefix.Length..^Suffix.Length];
        return DateTime.TryParseExact(stamp, Stamp, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at)
            ? at
            : null;
    }

    /// <summary>I nomi delle copie da cancellare, fra <paramref name="names"/>, tenendone <paramref name="kept"/> recenti e una al giorno.</summary>
    public static IReadOnlyList<string> ToDelete(IEnumerable<string> names, int kept, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentOutOfRangeException.ThrowIfLessThan(kept, 1);
        var copies = names
            .Select(name => (Name: name, At: TimeOf(name)))
            .Where(copy => copy.At is not null)
            .Select(copy => (copy.Name, At: copy.At!.Value))
            .OrderByDescending(copy => copy.At)
            .ThenByDescending(copy => copy.Name, StringComparer.Ordinal)
            .ToList();
        var firstDay = now.UtcDateTime.Date.AddDays(-(DailyDays - 1));
        var days = new HashSet<DateTime>();
        var delete = new List<string>();
        for (var index = 0; index < copies.Count; index++)
        {
            var (name, at) = copies[index];
            var day = at.Date;
            var dailyKeeper = day >= firstDay && days.Add(day);
            if (index >= kept && !dailyKeeper)
            {
                delete.Add(name);
            }
        }

        return delete;
    }
}
