using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un tipo di proiettile (proiettili.json, SNZ-20).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<ProjectileId>))]
public readonly record struct ProjectileId(string Value) : IContentId<ProjectileId>
{
    public static ProjectileId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
