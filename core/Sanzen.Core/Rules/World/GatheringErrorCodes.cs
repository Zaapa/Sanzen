namespace Sanzen.Core.Rules.World;

/// <summary>I codici degli esiti attesi della raccolta e dei distruttibili (SNZ-34): stabili, come quelli dell'inventario.</summary>
public static class GatheringErrorCodes
{
    /// <summary>Il nodo è già consumato, o il distruttibile già rotto: non dà niente finché non torna com'era.</summary>
    public const string Spent = "gathering_spent";

    /// <summary>I dati non hanno nessuna voce di <c>raccolta.json</c> per quel marcatore.</summary>
    public const string Unknown = "gathering_unknown";
}
