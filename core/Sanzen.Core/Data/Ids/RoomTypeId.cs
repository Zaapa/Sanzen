using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di una tipologia di stanza del dungeon (tipologie_stanze.json) (ARCHITETTURA §11.2, SNZ-168).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<RoomTypeId>))]
public readonly record struct RoomTypeId(string Value) : IContentId<RoomTypeId>
{
    public static RoomTypeId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
