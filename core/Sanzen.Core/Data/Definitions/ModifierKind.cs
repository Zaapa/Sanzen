using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Come un modificatore cambia una statistica (ARCHITETTURA §11.1 E-2): la statistica finale è
/// <c>(base + Σ Add) × (1 + Σ Multiply)</c>. Nei dati è <c>"add"</c> o <c>"multiply"</c>.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ModifierKind>))]
public enum ModifierKind
{
    /// <summary>Si somma alla base.</summary>
    Add,

    /// <summary>Si somma al moltiplicatore: 0.1 vuol dire il 10 % in più.</summary>
    Multiply,
}
