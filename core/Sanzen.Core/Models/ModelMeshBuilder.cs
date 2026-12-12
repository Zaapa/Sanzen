using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La geometria di un modello (ARCHITETTURA §7.4): una superficie per texture usata, 4 vertici per faccia
/// disegnata. Ogni cubo è rigido sull'osso del suo gruppo, anche i <c>giunto_*</c> (si piegano con T-062).
/// </summary>
public static class ModelMeshBuilder
{
    public static IReadOnlyList<ModelSurface> Build(BlockModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var surfaces = new SortedDictionary<int, SurfaceArrays>();
        foreach (var cube in model.Cubes)
        {
            var pose = ModelPoses.CubeInModel(model, cube);
            foreach (var face in cube.Faces)
            {
                if (!surfaces.TryGetValue(face.Texture, out var arrays))
                {
                    arrays = new SurfaceArrays();
                    surfaces.Add(face.Texture, arrays);
                }

                AddFace(arrays, cube, face, pose, model.Textures[face.Texture].UvSize);
            }
        }

        return [.. surfaces.Select(pair => pair.Value.ToSurface(pair.Key))];
    }

    private static void AddFace(SurfaceArrays arrays, ModelCube cube, ModelFace face, ModelPose pose, Vector2 uvSize)
    {
        var (topLeft, topRight, bottomLeft, normal) = Corners(face.Side, cube.From, cube.To);
        var first = arrays.Positions.Count;
        Add(topLeft, face.UvStart);
        Add(topRight, new Vector2(face.UvEnd.X, face.UvStart.Y));
        Add(bottomLeft, new Vector2(face.UvStart.X, face.UvEnd.Y));
        Add(topRight + bottomLeft - topLeft, face.UvEnd);

        // Orario visto da fuori, come vuole Godot.
        arrays.Indices.AddRange([first, first + 1, first + 2, first + 2, first + 1, first + 3]);

        void Add(Vector3 corner, Vector2 texel)
        {
            arrays.Positions.Add(pose.Apply((corner - cube.Origin) * ModelPoses.MetersPerUnit));
            arrays.Normals.Add(Vector3.Transform(normal, pose.Rotation));
            arrays.Uvs.Add(texel / uvSize);
            arrays.Bones.AddRange([cube.Bone, 0, 0, 0]);
            arrays.Weights.AddRange([1, 0, 0, 0]);
        }
    }

    // Gli angoli di una faccia guardata da fuori, come li dispone Blockbench: i lati hanno in alto l'alto
    // del cubo, la faccia sopra ha in alto il davanti (−Z) e quella sotto il dietro (+Z), tutte e due con
    // −X a sinistra.
    private static (Vector3 TopLeft, Vector3 TopRight, Vector3 BottomLeft, Vector3 Normal) Corners(CubeSide side, Vector3 a, Vector3 b) => side switch
    {
        CubeSide.North => (new(b.X, b.Y, a.Z), new(a.X, b.Y, a.Z), new(b.X, a.Y, a.Z), -Vector3.UnitZ),
        CubeSide.East => (new(b.X, b.Y, b.Z), new(b.X, b.Y, a.Z), new(b.X, a.Y, b.Z), Vector3.UnitX),
        CubeSide.South => (new(a.X, b.Y, b.Z), new(b.X, b.Y, b.Z), new(a.X, a.Y, b.Z), Vector3.UnitZ),
        CubeSide.West => (new(a.X, b.Y, a.Z), new(a.X, b.Y, b.Z), new(a.X, a.Y, a.Z), -Vector3.UnitX),
        CubeSide.Up => (new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z), new(a.X, b.Y, b.Z), Vector3.UnitY),
        CubeSide.Down => (new(a.X, a.Y, b.Z), new(b.X, a.Y, b.Z), new(a.X, a.Y, a.Z), -Vector3.UnitY),
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, null),
    };

    private sealed class SurfaceArrays
    {
        public List<Vector3> Positions { get; } = [];

        public List<Vector3> Normals { get; } = [];

        public List<Vector2> Uvs { get; } = [];

        public List<int> Indices { get; } = [];

        public List<int> Bones { get; } = [];

        public List<float> Weights { get; } = [];

        public ModelSurface ToSurface(int texture) => new(texture, Positions, Normals, Uvs, Indices, Bones, Weights);
    }
}
