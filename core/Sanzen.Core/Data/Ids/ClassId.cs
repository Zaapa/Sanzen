using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un classe (classi.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<ClassId>))]
public readonly record struct ClassId(string Value) : IContentId<ClassId>
{
    public static ClassId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
