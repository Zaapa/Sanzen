using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di una forma degli occhi (occhi.json, SNZ-147).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<EyesId>))]
public readonly record struct EyesId(string Value) : IContentId<EyesId>
{
    public static EyesId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
