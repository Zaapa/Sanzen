using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un annuncio della bacheca della gilda (quest.json) (ARCHITETTURA §11.2, SNZ-364).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<QuestId>))]
public readonly record struct QuestId(string Value) : IContentId<QuestId>
{
    public static QuestId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
