using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un struttura (strutture.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<StructureId>))]
public readonly record struct StructureId(string Value) : IContentId<StructureId>
{
    public static StructureId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
