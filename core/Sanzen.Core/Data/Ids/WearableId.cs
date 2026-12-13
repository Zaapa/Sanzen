using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un vestito o di una capigliatura (vestiti.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<WearableId>))]
public readonly record struct WearableId(string Value) : IContentId<WearableId>
{
    public static WearableId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
