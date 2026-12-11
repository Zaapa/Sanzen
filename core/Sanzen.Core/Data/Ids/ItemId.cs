using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un oggetto (oggetti.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<ItemId>))]
public readonly record struct ItemId(string Value) : IContentId<ItemId>
{
    public static ItemId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
