using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di una tinta di pelle, capelli o vestiti (tinte.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<DyeId>))]
public readonly record struct DyeId(string Value) : IContentId<DyeId>
{
    public static DyeId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
