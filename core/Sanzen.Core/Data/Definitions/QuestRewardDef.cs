using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Il premio di un annuncio (SNZ-364, <c>reward</c> in <c>quest.json</c>, docs/BACHECA_QUEST.md §1.1), che si ritira al bancone. Le monete sono
/// quelle del primo livello di difficoltà del dungeon: quanto crescono negli altri lo dice <c>guild.coinsPerDifficultyLevel</c>.
/// </summary>
/// <param name="Coins">Le monete, sempre: da 1.</param>
public sealed record QuestRewardDef(int Coins)
{
    /// <summary>I punti di classe (solo taglie e capo, D2 di SNZ-359), da 0; vanno alla classe della run in cui la quest si chiude.</summary>
    public int ClassPoints { get; init; }

    /// <summary>Gli oggetti in più, ognuno da <c>oggetti.json</c> e da 1.</summary>
    public IReadOnlyList<QuestItemDef> Items { get; init; } = [];

    internal void Validate(ValidationScope scope, string field)
    {
        if (Coins < 1)
        {
            scope.Report($"{field}.coins", ContentErrorCodes.OutOfRange, $"{Coins.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }

        if (ClassPoints < 0)
        {
            scope.Report($"{field}.classPoints", ContentErrorCodes.OutOfRange, $"{ClassPoints.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
        }

        for (var index = 0; index < Items.Count; index++)
        {
            Items[index].Validate(scope, $"{field}.items[{index}]");
        }
    }
}
