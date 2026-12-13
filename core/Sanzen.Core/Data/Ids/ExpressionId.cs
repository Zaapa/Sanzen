using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un'espressione della faccia (espressioni.json, SNZ-147).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<ExpressionId>))]
public readonly record struct ExpressionId(string Value) : IContentId<ExpressionId>
{
    public static ExpressionId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
