namespace Sanzen.Core.Levels;

/// <summary>
/// I punti con nome della stanza del boss (SNZ-40, <see cref="LevelMarkerKind.Point"/>): li scrive chi disegna la sala, ognuno con la sua parola
/// (<c>boss &lt;x&gt; &lt;strato&gt; &lt;z&gt; [gradi]</c>, <c>rinforzo</c>, <c>chiusura … [larga &lt;celle&gt;]</c>, <c>portale_vittoria</c>) o col
/// marcatore generico <c>punto &lt;x&gt; &lt;strato&gt; &lt;z&gt; &lt;nome&gt;</c>, e il gioco li cerca per nome. Uno che manca ha il suo ripiego,
/// scritto qui per ognuno.
/// </summary>
public static class BossPoints
{
    /// <summary>Dove compare il boss. Senza, al primo punto <c>nemico</c> della stanza.</summary>
    public const string Boss = "boss";

    /// <summary>Da dove entrano quelli che chiama l'Editto, uno o più. Senza, attorno a lui.</summary>
    public const string Summon = "rinforzo";

    /// <summary>Dove si apre l'uscita verso la città, ucciso il boss: accanto all'ingresso della sala. Senza, dove è comparso il boss.</summary>
    public const string Exit = "portale_vittoria";

    /// <summary>
    /// Il vano che si sbarra quando comincia lo scontro e si riapre quando il boss cade: una cella o più, sul bordo della stanza, col lato del
    /// bordo. Senza, la soglia (<see cref="Threshold"/>).
    /// </summary>
    public const string Closure = "chiusura";

    /// <summary>Il gruppo delle copie con luce che il Buio spegne (<see cref="LevelCopy.Group"/>). Senza nessuna, ogni luce entro la sua portata.</summary>
    public const string DarkGroup = "buio";

    /// <summary>
    /// La soglia della sala: le uscite della stanza del boss che il piano usa, col lato e la larghezza dell'uscita. Non si scrive: la mette chi
    /// compone il piano (<see cref="FloorAssembly"/>). Da qui entra chi usa il comando «boss» della console.
    /// </summary>
    public const string Threshold = "soglia_boss";
}
