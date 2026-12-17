namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// Un cubo di una nuvola a voxel (SNZ-271), in metri dal mezzo del luogo: il suo centro, il mezzo della sua nuvola, che si muove tutta
/// insieme, e la quota del fondo della nuvola, da cui si ombreggia e attorno a cui rimpicciolisce.
/// </summary>
public readonly record struct CloudCube(float X, float Y, float Z, float CloudX, float CloudZ, float CloudBottom);
