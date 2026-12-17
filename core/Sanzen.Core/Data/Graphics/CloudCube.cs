namespace Sanzen.Core.Data.Graphics;

/// <summary>Un cubo di una nuvola a voxel (SNZ-271), in metri dal mezzo del luogo: il suo centro e quello della sua nuvola, che si muove tutta insieme.</summary>
public readonly record struct CloudCube(float X, float Y, float Z, float CloudX, float CloudZ);
