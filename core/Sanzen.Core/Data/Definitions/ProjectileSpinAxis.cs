using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Attorno a quale asse del suo aspetto gira in volo un proiettile (<c>spinAxis</c> in <c>proiettili.json</c>, SNZ-20). L'aspetto ha la punta
/// verso −Z e il sopra verso +Y, come i nodi di Godot.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ProjectileSpinAxis>))]
public enum ProjectileSpinAxis
{
    /// <summary>Lungo il volo, come una freccia che ruota sulle penne.</summary>
    Forward,

    /// <summary>In verticale, come uno shuriken lanciato in piano.</summary>
    Up,

    /// <summary>Di traverso, come un coltello che si ribalta.</summary>
    Side,
}
