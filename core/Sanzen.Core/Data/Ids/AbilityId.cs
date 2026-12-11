using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un abilità (abilita.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<AbilityId>))]
public readonly record struct AbilityId(string Value) : IContentId<AbilityId>
{
    public static AbilityId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
