using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un bioma (biomi.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<BiomeId>))]
public readonly record struct BiomeId(string Value) : IContentId<BiomeId>
{
    public static BiomeId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
