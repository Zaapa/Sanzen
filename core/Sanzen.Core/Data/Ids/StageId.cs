using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un stadio di una specie (dentro specie.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<StageId>))]
public readonly record struct StageId(string Value) : IContentId<StageId>
{
    public static StageId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
