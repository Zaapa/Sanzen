namespace Sanzen.Core.Rules.Dialogue;

/// <summary>I codici degli esiti attesi dei dialoghi (SNZ-308): la UI li traduce con <c>error.&lt;codice&gt;</c>.</summary>
public static class DialogueErrorCodes
{
    /// <summary>L'NPC non ha un dialogo.</summary>
    public const string NoDialogue = "dialogue_none";

    /// <summary>Il dialogo non ha quel nodo.</summary>
    public const string UnknownNode = "dialogue_unknown_node";

    /// <summary>La scelta non c'è in quel nodo, o adesso per chi parla non si vede (una condizione non vale).</summary>
    public const string ChoiceUnavailable = "dialogue_choice_unavailable";
}
