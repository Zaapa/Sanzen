namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// I giri della mescolata (SNZ-284, MINIGIOCO_ALCHIMISTA §2 e §8), da ciò che si muove in cerchio: il mouse (la direzione in cui va), la levetta
/// destra (dove punta) o i quattro tasti W D S A presi in giro. Positivi in senso orario sullo schermo, negativi al contrario: la mescolata
/// conta i giri di un verso solo, e tornare indietro li toglie.
/// </summary>
public static class StirTurns
{
    /// <summary>Un tasto dopo il precedente, nel verso giusto: un quarto di giro.</summary>
    public const double KeyTurn = 0.25;

    /// <summary>
    /// I giri fra due direzioni, <paramref name="fromRadians"/> e <paramref name="toRadians"/> (sullo schermo: 0 a destra, π/2 in giù), per la
    /// strada più corta; 0 se il salto è più largo di <paramref name="mostRadians"/> (un ripensamento o uno scatto, non un cerchio).
    /// </summary>
    public static double Between(double fromRadians, double toRadians, double mostRadians)
    {
        var turn = Math.IEEERemainder(toRadians - fromRadians, 2 * Math.PI);
        return double.IsFinite(turn) && Math.Abs(turn) <= mostRadians ? turn / (2 * Math.PI) : 0;
    }

    /// <summary>
    /// I giri fra due tasti dei quattro (0 su, 1 destra, 2 giù, 3 sinistra: W D S A): il tasto dopo in senso orario è un quarto di giro, quello
    /// prima un quarto al contrario; lo stesso, l'opposto o il primo (<paramref name="last"/> negativo) non girano.
    /// </summary>
    public static double OfKeys(int last, int key)
    {
        if (last is < 0 or > 3 || key is < 0 or > 3)
        {
            return 0;
        }

        return ((key - last + 4) % 4) switch
        {
            1 => KeyTurn,
            3 => -KeyTurn,
            _ => 0,
        };
    }
}
