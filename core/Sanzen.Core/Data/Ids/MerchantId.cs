using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un mercante (mercanti.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<MerchantId>))]
public readonly record struct MerchantId(string Value) : IContentId<MerchantId>
{
    public static MerchantId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
