using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di una tabella del bottino dei piani (bottino_piani.json) (ARCHITETTURA §11.2, SNZ-227).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<FloorLootId>))]
public readonly record struct FloorLootId(string Value) : IContentId<FloorLootId>
{
    public static FloorLootId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
