namespace Sanzen.Core.Models;

/// <summary>Un'animazione di un <c>.bbmodel</c>, com'è nel file; per usarla si campiona (<see cref="PoseClips.Sample"/>).</summary>
public sealed record ModelAnimation(string Name, float Length, ModelLoop Loop, IReadOnlyList<ModelTrack> Tracks);
