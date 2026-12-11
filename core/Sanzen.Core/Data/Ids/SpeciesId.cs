using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un specie (specie.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<SpeciesId>))]
public readonly record struct SpeciesId(string Value) : IContentId<SpeciesId>
{
    public static SpeciesId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
