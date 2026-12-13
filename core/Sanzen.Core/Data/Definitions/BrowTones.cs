using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Le sopracciglia di una tinta dei capelli (SNZ-147).</summary>
/// <param name="Tones">I due toni.</param>
/// <param name="Skin">La pelle per cui valgono, e allora vincono; <c>null</c> per tutte le altre.</param>
public sealed record BrowTones(IReadOnlyList<string> Tones, DyeId? Skin = null);
