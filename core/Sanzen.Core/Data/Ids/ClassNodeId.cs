using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un nodo dell'albero di una classe (dentro classi.json, unico nella sua classe; SNZ-345, ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<ClassNodeId>))]
public readonly record struct ClassNodeId(string Value) : IContentId<ClassNodeId>
{
    public static ClassNodeId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
