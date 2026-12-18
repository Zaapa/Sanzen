using Sanzen.Core.Save;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-292 (SERVER_DEDICATO §3.2): le copie di riserva del server. Restano le più recenti e una al giorno per 7 giorni; le altre si
/// cancellano; un file che non è una copia non si tocca.
/// </summary>
public sealed class ServerBackupsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheName_CarriesTheUtcTime()
    {
        var at = new DateTimeOffset(2026, 12, 18, 21, 5, 9, TimeSpan.FromHours(1));

        Assert.Equal("campaign-20261218-200509.json", ServerBackups.NameOf(at));
        Assert.Equal(new DateTime(2026, 12, 18, 20, 5, 9, DateTimeKind.Utc), ServerBackups.TimeOf(ServerBackups.NameOf(at)));
        Assert.Null(ServerBackups.TimeOf("campaign.json"));
        Assert.Null(ServerBackups.TimeOf("campaign-20261318-200509.json"));
    }

    [Fact]
    public void TheNewestAreKept_AndTheOlderOfTheSameDayGo()
    {
        var names = Enumerable.Range(0, 6).Select(minutes => ServerBackups.NameOf(Now.AddMinutes(-5 * minutes))).ToList();

        var deleted = ServerBackups.ToDelete(names, 3, Now);

        Assert.Equal(names.Skip(3), deleted);
    }

    [Fact]
    public void OnePerDay_StaysForSevenDays()
    {
        var recent = Enumerable.Range(0, 3).Select(minutes => ServerBackups.NameOf(Now.AddMinutes(-minutes))).ToList();
        var older = Enumerable.Range(1, 9)
            .SelectMany(days => new[] { ServerBackups.NameOf(Now.AddDays(-days).AddHours(-1)), ServerBackups.NameOf(Now.AddDays(-days).AddHours(-2)) })
            .ToList();

        var deleted = ServerBackups.ToDelete([.. older, .. recent, "campaign.json", "leggimi.txt"], 3, Now);

        // Dei giorni da -1 a -6 resta la copia più recente; quelle di -7, -8 e -9 vanno via tutte.
        var keptDaily = Enumerable.Range(1, 6).Select(days => ServerBackups.NameOf(Now.AddDays(-days).AddHours(-1)));
        Assert.Equal(older.Except(keptDaily).Order(StringComparer.Ordinal), deleted.Order(StringComparer.Ordinal));
        Assert.DoesNotContain("campaign.json", deleted);
        Assert.DoesNotContain("leggimi.txt", deleted);
    }
}
