namespace Sanzen.Core.Rules.Ai;

/// <summary>Che cosa sta facendo un nemico (SNZ-21): lo stato del suo cervello, in <see cref="AiMemory"/>.</summary>
public enum AiMode
{
    /// <summary>Fermo al suo posto.</summary>
    Idle,

    /// <summary>Gira fra i suoi punti di pattuglia.</summary>
    Patrol,

    /// <summary>Ha sentito qualcosa, o l'ha avvisato un vicino: si gira da quella parte e ascolta.</summary>
    Alert,

    /// <summary>Va a vedere dove ha sentito.</summary>
    Investigate,

    /// <summary>Insegue chi ha visto, e se lo raggiunge lo attacca.</summary>
    Chase,

    /// <summary>Ha perso chi inseguiva, o non ha trovato niente: cerca intorno al punto.</summary>
    Search,

    /// <summary>Ha rinunciato: torna al suo posto.</summary>
    Return,
}
