using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un nodo di risorse o di un oggetto distruttibile (raccolta.json) (ARCHITETTURA §11.2, SNZ-34).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<GatheringId>))]
public readonly record struct GatheringId(string Value) : IContentId<GatheringId>
{
    public static GatheringId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
