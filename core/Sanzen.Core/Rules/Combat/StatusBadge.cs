namespace Sanzen.Core.Rules.Combat;

/// <summary>Che cosa dice un'icona di stato (SNZ-302, docs/ABILITA_CLASSE.md §1.3 e §7), nell'ordine in cui si mostrano.</summary>
public enum StatusBadgeKind
{
    /// <summary>Provocato: lo scudo rosso, al posto dell'icona dell'attenzione.</summary>
    Taunted,

    /// <summary>In fiamme.</summary>
    Burning,

    /// <summary>Congelato.</summary>
    Frozen,

    /// <summary>Il gelo del boss, a cariche.</summary>
    Chilled,

    /// <summary>Temprato (e rallentato): il fiocco spento.</summary>
    Tempered,

    /// <summary>Protetto da un compagno.</summary>
    Sheltered,
}

/// <summary>Un'icona di stato (SNZ-302): che cosa dice, quanto resta del suo tempo (da 1 a 0) e, per il gelo, le cariche.</summary>
/// <param name="Kind">Lo stato.</param>
/// <param name="Fill">La parte del tempo che resta: l'arco che si svuota.</param>
/// <param name="Stacks">Le cariche del gelo; 0 per gli altri.</param>
public readonly record struct StatusBadge(StatusBadgeKind Kind, double Fill, int Stacks = 0);
