namespace Sanzen.Core.Rules.Combat;

/// <summary>I perché di una rianimazione che non comincia (SNZ-203): stabili, come quelli del combattimento.</summary>
public static class KnockoutErrorCodes
{
    /// <summary>Chi rianima è anche chi è KO: nessuno si rialza da sé.</summary>
    public const string Self = "rescue_self";

    /// <summary>Chi vuole rianimare è KO o morto.</summary>
    public const string RescuerHelpless = "rescue_rescuer_helpless";

    /// <summary>Chi si vuole rianimare non è KO, o non è un personaggio in partita.</summary>
    public const string NotDown = "rescue_not_down";

    /// <summary>Chi si vuole rianimare è oltre <c>knockout.rescueReach</c>, o in un altro luogo.</summary>
    public const string TooFar = "rescue_too_far";
}
