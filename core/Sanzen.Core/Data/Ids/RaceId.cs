using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un razza (razze.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<RaceId>))]
public readonly record struct RaceId(string Value) : IContentId<RaceId>
{
    public static RaceId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
