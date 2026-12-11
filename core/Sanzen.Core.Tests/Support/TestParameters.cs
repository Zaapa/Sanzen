namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Un <c>parametri.json</c> valido per i test (T-002), coi valori scelti dai test e non quelli del
/// gioco: i test che parlano dei dati veri leggono <c>gioco/dati/parametri.json</c>.
/// </summary>
public static class TestParameters
{
    public const string FileName = "parametri.json";

    public static string Valid => With();

    /// <summary>La sezione <c>progression</c> dei test (T-014): raggio 10, 30 per nemico, soglie 100, 250, 450.</summary>
    public const string Progression = """
        "progression": { "shareRadius": 10.0, "experiencePerKill": 30, "levelThresholds": [100, 250, 450], "maxHealthPerLevel": 12, "damagePerLevel": 3 }
        """;

    public static string With(int dayLengthRealMinutes = 20, int resetGameMinutes = 600, int maxHealth = 100, string progression = Progression, int damage = 5) => $$"""
        {
          "time": { "dayLengthRealMinutes": {{dayLengthRealMinutes}} },
          "dungeon": { "resetGameMinutes": {{resetGameMinutes}} },
          "player": { "maxHealth": {{maxHealth}}, "damage": {{damage}} },
          {{progression}},
          "inventory": { "slots": 4, "maxStack": 10, "giveDistance": 2.5 }
        }

        """;
}
