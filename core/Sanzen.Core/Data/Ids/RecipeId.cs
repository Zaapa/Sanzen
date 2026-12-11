using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un ricetta (ricette.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<RecipeId>))]
public readonly record struct RecipeId(string Value) : IContentId<RecipeId>
{
    public static RecipeId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
