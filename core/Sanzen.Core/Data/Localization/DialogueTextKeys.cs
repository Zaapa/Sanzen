namespace Sanzen.Core.Data.Localization;

/// <summary>
/// Le chiavi dei testi dei dialoghi (SNZ-308), ricavate e mai scritte nei dati (ARCHITETTURA §11.2): la battuta di un nodo,
/// <c>dialogue.&lt;npc&gt;.&lt;nodo&gt;</c>, e una scelta, <c>dialogue.&lt;npc&gt;.&lt;nodo&gt;.&lt;scelta&gt;</c>.
/// </summary>
public static class DialogueTextKeys
{
    public const string Type = "dialogue";

    /// <summary>La battuta del nodo <paramref name="node"/> dell'NPC <paramref name="npc"/>.</summary>
    public static string LineKey(string npc, string node) => $"{Type}.{npc}.{node}";

    /// <summary>Il testo della scelta <paramref name="choice"/> del nodo <paramref name="node"/>.</summary>
    public static string ChoiceKey(string npc, string node, string choice) => $"{Type}.{npc}.{node}.{choice}";
}
