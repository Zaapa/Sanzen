namespace Sanzen.UI;

/// <summary>I segni di ciò che sta attorno (SNZ-94, RF-104). Ognuno ha la sua forma: il colore non serve a distinguerli.</summary>
public enum MarkKind
{
    /// <summary>Un colpo subito: un arco attorno al mirino; alle spalle, due archi larghi.</summary>
    Blow,

    /// <summary>Qualcuno fuori schermo sta per colpire: un triangolo con l'esclamativo, sul bordo.</summary>
    Threat,

    /// <summary>Un compagno fuori schermo: un cerchio con la punta, sul bordo, col nome e la distanza.</summary>
    CompanionAway,

    /// <summary>Un compagno inquadrato: il nome e la barra della vita sopra di lui.</summary>
    CompanionInView,
}
