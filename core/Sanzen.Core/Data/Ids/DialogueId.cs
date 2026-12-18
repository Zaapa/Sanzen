using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un dialogo (dialoghi.json, SNZ-308): lo stesso dell'NPC che parla (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<DialogueId>))]
public readonly record struct DialogueId(string Value) : IContentId<DialogueId>
{
    public static DialogueId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
