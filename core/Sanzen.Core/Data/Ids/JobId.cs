using System.Text.Json.Serialization;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Ids;

/// <summary>ID di un job (job.json) (ARCHITETTURA §11.2).</summary>
[JsonConverter(typeof(ContentIdJsonConverter<JobId>))]
public readonly record struct JobId(string Value) : IContentId<JobId>
{
    public static JobId FromValue(string value) => new(value);

    public override string ToString() => Value;
}
