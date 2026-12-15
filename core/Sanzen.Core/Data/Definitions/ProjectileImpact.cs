using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Che cosa fa un proiettile quando tocca qualcosa (<c>impact</c> in <c>proiettili.json</c>, SNZ-20).</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ProjectileImpact>))]
public enum ProjectileImpact
{
    /// <summary>Si pianta dove arriva e, in un nemico, lo segue; resta per <see cref="ProjectileDef.StuckSeconds"/>.</summary>
    Stick,

    /// <summary>Rimbalza, perdendo velocità secondo <see cref="ProjectileDef.Bounciness"/>; colpisce al più una volta.</summary>
    Bounce,

    /// <summary>Sparisce subito.</summary>
    Vanish,
}
