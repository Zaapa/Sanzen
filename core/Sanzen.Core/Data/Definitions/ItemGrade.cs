using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Il grado di qualità di un oggetto (SNZ-272, MINIGIOCO_FABBRO §4.1): è dell'oggetto, non della ricetta, e viaggia con la pila nello zaino, nei
/// depositi, nelle casse, nell'equipaggiamento, nel salvataggio e in rete. Come testo è <c>"common"</c>, <c>"good"</c>, <c>"fine"</c> o
/// <c>"masterwork"</c>. Il bonus di ogni grado sta in <c>parametri.json</c> (<c>inventory.grades</c>), uno per posto, in quest'ordine.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ItemGrade>))]
public enum ItemGrade
{
    /// <summary>Comune: quello di ogni oggetto che non ne dice un altro, e il pavimento del lavoro a mano.</summary>
    Common,

    /// <summary>Buono.</summary>
    Good,

    /// <summary>Fine.</summary>
    Fine,

    /// <summary>Capolavoro.</summary>
    Masterwork,
}

/// <summary>I gradi come testo, quello del salvataggio e della rete (<c>"masterwork"</c>), per la console di prova e i testi (SNZ-272).</summary>
public static class ItemGrades
{
    /// <summary>I gradi in ordine, dal Comune al Capolavoro.</summary>
    public static IReadOnlyList<ItemGrade> All { get; } = Enum.GetValues<ItemGrade>();

    /// <summary>Il nome del grado, come nel salvataggio.</summary>
    public static string Name(ItemGrade grade) => System.Text.Json.JsonNamingPolicy.SnakeCaseLower.ConvertName(grade.ToString());

    /// <summary>Il grado dal suo nome; <c>null</c> se non c'è (un nome sconosciuto, un numero, maiuscole diverse).</summary>
    public static ItemGrade? Parse(string? name) => All.Select(grade => (ItemGrade?)grade).FirstOrDefault(grade => Name(grade!.Value) == name);
}
