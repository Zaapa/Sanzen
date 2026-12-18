namespace Sanzen.Core.Rules.Combat;

/// <summary>Di che tipo è un numero del danno (SNZ-225): ognuno ha il suo colore, o il suo segno al posto del numero.</summary>
public enum DamageNumberKind
{
    /// <summary>Il danno a un nemico, o a ciò che si può solo colpire.</summary>
    EnemyDamage,

    /// <summary>Il danno a un alleato o al personaggio di questo PC.</summary>
    AllyDamage,

    /// <summary>Una cura.</summary>
    Heal,

    /// <summary>Una parata perfetta: il segno, senza numero.</summary>
    Parry,

    /// <summary>Una schivata: il segno, senza numero.</summary>
    Dodge,

    /// <summary>Un colpo della bruciatura (SNZ-298): un numero più piccolo, arancione, a ogni colpo.</summary>
    Burn,

    /// <summary>Un colpo preso al suo posto da chi lo protegge (SNZ-298): la parola «Protetto», senza numero.</summary>
    Covered,
}
