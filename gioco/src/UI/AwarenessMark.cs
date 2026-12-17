using Godot;
using Sanzen.Core.Rules.Ai;

namespace Sanzen.UI;

/// <summary>Un'icona sopra un nemico che sta per notarci (SNZ-222): dove sta sullo schermo, e il suo segno con quanto è piena.</summary>
public readonly record struct AwarenessMark(Vector2 At, Awareness Awareness);
