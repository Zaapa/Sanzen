namespace Sanzen.Core.Rules.Crafting;

/// <summary>Il momento di una fase del lavoro a mano (SNZ-276, MINIGIOCO_FABBRO §3): che cosa chiede adesso, e che cosa mostra l'indicatore.</summary>
public enum HandworkMoment
{
    /// <summary>Nessuno: la fase non si gioca.</summary>
    None,

    /// <summary>Il mantice della fusione: il termometro sale a ogni Lavora.</summary>
    Bellows,

    /// <summary>La colata: si tiene Lavora e lo stampo si riempie.</summary>
    Pour,

    /// <summary>La martellatura: l'anello si stringe sul segno.</summary>
    Ring,

    /// <summary>La pausa fra due anelli o due segni.</summary>
    Rest,

    /// <summary>La tempra: il pezzo si raffredda e cambia colore.</summary>
    Cool,

    /// <summary>La tempra: il pezzo è nell'acqua, il vapore sale finché si tiene Lavora.</summary>
    Steam,

    /// <summary>La sequenza: un segno con la sua barra.</summary>
    Prompt,

    /// <summary>
    /// L'avviso (SNZ-338): all'inizio di ogni fase e fra il mantice e la colata si dice che cosa viene dopo (<see cref="HandworkPlay.Coming"/>);
    /// per <c>noticeSeconds</c> i comandi non contano, e il momento dopo comincia solo con una pressione nuova.
    /// </summary>
    Notice,
}
