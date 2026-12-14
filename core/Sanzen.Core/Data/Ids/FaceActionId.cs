using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un'azione che cambia la faccia (azioni_faccia.json, SNZ-152).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<FaceActionId>))]
public readonly record struct FaceActionId(string Value) : IContentId<FaceActionId>
{
    public static FaceActionId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
