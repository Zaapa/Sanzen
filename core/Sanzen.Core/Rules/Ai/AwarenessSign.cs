namespace Sanzen.Core.Rules.Ai;

/// <summary>Il segno dell'icona sopra un nemico (SNZ-222, <see cref="Awareness"/>).</summary>
public enum AwarenessSign : byte
{
    /// <summary>Nessuna icona: è calmo, o torna al suo posto.</summary>
    None = 0,

    /// <summary>Sta per notarci: ha sentito qualcosa, o l'ha avvisato un vicino, e ascolta o va a vedere; l'icona si riempie.</summary>
    Noticing = 1,

    /// <summary>Ci ha scoperti e attacca: l'icona è piena, con un altro segno e un altro colore.</summary>
    Alarmed = 2,

    /// <summary>Cerca, o ha perso le tracce: l'icona si svuota col tempo della ricerca, poi sparisce.</summary>
    Searching = 3,
}
