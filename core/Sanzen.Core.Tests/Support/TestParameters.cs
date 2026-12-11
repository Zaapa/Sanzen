namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Un <c>parametri.json</c> valido per i test (T-002), coi valori scelti dai test e non quelli del
/// gioco: i test che parlano dei dati veri leggono <c>gioco/dati/parametri.json</c>.
/// </summary>
public static class TestParameters
{
    public const string FileName = "parametri.json";

    public static string Valid => With();

    public static string With(int dayLengthRealMinutes = 20, int resetGameMinutes = 600, int maxHealth = 100) => $$"""
        {
          "time": { "dayLengthRealMinutes": {{dayLengthRealMinutes}} },
          "dungeon": { "resetGameMinutes": {{resetGameMinutes}} },
          "player": { "maxHealth": {{maxHealth}} },
          "inventory": { "slots": 4, "maxStack": 10, "giveDistance": 2.5 }
        }

        """;
}
