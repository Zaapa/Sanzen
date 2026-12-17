namespace Sanzen.Core.Rules.Toasts;

/// <summary>Quanti avvisi mostrare uno per uno e quanti riassumere in uno solo (SNZ-269).</summary>
/// <param name="Shown">Gli avvisi mostrati ognuno per sé.</param>
/// <param name="Hidden">Quelli riassunti nell'ultima riga («e altri 5 oggetti»); 0 se la riga non serve.</param>
public readonly record struct ToastPlan(int Shown, int Hidden);

/// <summary>La pila degli avvisi piccoli (SNZ-269): sta in un numero massimo di righe, e se gli avvisi sono di più l'ultima riga li riassume.</summary>
public static class ToastStackRules
{
    /// <summary>Con <paramref name="total"/> avvisi e al più <paramref name="mostLines"/> righe: se non bastano, una riga resta per il riassunto.</summary>
    public static ToastPlan Plan(int total, int mostLines)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(mostLines, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(total);
        if (total <= mostLines)
        {
            return new ToastPlan(total, 0);
        }

        var shown = mostLines - 1;
        return new ToastPlan(shown, total - shown);
    }
}
