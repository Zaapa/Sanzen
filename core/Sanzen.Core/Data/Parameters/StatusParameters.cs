namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// Gli stati sul combattente (<c>status</c> in <c>parametri.json</c>, SNZ-298, docs/ABILITA_CLASSE.md §1.3 e §8): ciò che non dipende dall'abilità che li
/// mette. La durata della bruciatura, del congelamento e della provocazione la dice l'effetto dell'abilità.
/// </summary>
/// <param name="TemperedSeconds">Dopo un congelamento, per quanti secondi il nemico è temprato; maggiore di 0.</param>
/// <param name="TemperedSlow">Quanto toglie al passo e al ritmo una freccia di ghiaccio su un temprato; in (0, 1].</param>
/// <param name="TemperedSlowSeconds">Per quanti secondi; maggiore di 0.</param>
/// <param name="ChillSlowPerStack">Quanto toglie al passo e al ritmo del boss ogni carica del gelo; in (0, 1], e le cariche insieme al più 1.</param>
/// <param name="ChillMaxStacks">Le cariche del gelo: all'ultima il boss si congela; almeno 1.</param>
/// <param name="ChillSeconds">Quanto dura il gelo, rinnovato a ogni carica; maggiore di 0.</param>
/// <param name="BossFreezeSeconds">Per quanti secondi si congela il boss all'ultima carica; maggiore di 0.</param>
/// <param name="BossTemperedSeconds">Per quanti secondi il boss è temprato dopo, e il ghiaccio lo rallenta soltanto; maggiore di 0.</param>
/// <param name="BossTauntShare">La parte della provocazione che vale su un boss; in (0, 1].</param>
public sealed record StatusParameters(
    double TemperedSeconds,
    double TemperedSlow,
    double TemperedSlowSeconds,
    double ChillSlowPerStack,
    int ChillMaxStacks,
    double ChillSeconds,
    double BossFreezeSeconds,
    double BossTemperedSeconds,
    double BossTauntShare);
