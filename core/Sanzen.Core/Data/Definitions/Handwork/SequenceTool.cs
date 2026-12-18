using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions.Handwork;

/// <summary>Lo strumento di una sequenza a tempo (SNZ-274, MINIGIOCO_FABBRO §3.4, D-4): come testo <c>"grindstone"</c>, <c>"rivets"</c> o <c>"string"</c>.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<SequenceTool>))]
public enum SequenceTool
{
    /// <summary>L'affilatura alla mola, per le armi con la lama.</summary>
    Grindstone,

    /// <summary>La rivettatura all'incudine, per le armature.</summary>
    Rivets,

    /// <summary>L'incordatura al banco, per gli archi.</summary>
    String,
}
