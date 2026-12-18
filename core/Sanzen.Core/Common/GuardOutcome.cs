namespace Sanzen.Core.Common;

/// <summary>Che cosa ha fatto lo scudo di chi è colpito (SNZ-190, lo scudo di <c>Rules/Combat</c>): lo dicono il colpo e il messaggio della vita.</summary>
public enum GuardOutcome
{
    /// <summary>Niente: lo scudo era giù, o il colpo veniva da dietro o di lato.</summary>
    None,

    /// <summary>Il colpo è parato: meno danno, e costa resistenza.</summary>
    Blocked,

    /// <summary>La parata perfetta: nessun danno, chi ha colpito barcolla e il contrattacco fa più danno.</summary>
    Parried,

    /// <summary>
    /// Il colpo l'ha preso al suo posto un compagno che lo proteggeva (SNZ-298, lo stato «protetto»): nessun danno a chi era colpito, che mostra la
    /// parola «Protetto». Lo dice <c>Damage.Covered</c>.
    /// </summary>
    Covered,
}
