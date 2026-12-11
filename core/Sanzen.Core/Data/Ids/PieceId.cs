using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un pezzo d'ambiente (pezzi.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<PieceId>))]
public readonly record struct PieceId(string Value) : IContentId<PieceId>
{
    public static PieceId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
