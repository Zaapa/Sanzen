using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La geometria di un modello (ARCHITETTURA §7.4): una superficie per texture usata, 4 vertici per faccia
/// disegnata. Ogni cubo è rigido sull'osso del suo gruppo; i <c>giunto_*</c> hanno i lati divisi in fette e
/// passano dall'osso padre a quello del gruppo, anello per anello (<see cref="ModelJoints"/>).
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
            var weights = new CubeWeights(model, cube);
            foreach (var face in cube.Faces)
            {
                if (!surfaces.TryGetValue(face.Texture, out var arrays))
                {
                    arrays = new SurfaceArrays();
                    surfaces.Add(face.Texture, arrays);
                }

                AddFace(arrays, cube, face, pose, weights, model.Textures[face.Texture].UvSize);
            }
        }

        return [.. surfaces.Select(pair => pair.Value.ToSurface(pair.Key))];
    }

    private static void AddFace(SurfaceArrays arrays, ModelCube cube, ModelFace face, ModelPose pose, CubeWeights weights, Vector2 uvSize)
    {
        var (topLeft, topRight, bottomLeft, normal) = Corners(face.Side, cube.From, cube.To);
        var first = arrays.Positions.Count;
        var isSide = face.Side is not (CubeSide.Up or CubeSide.Down);
        var slices = weights.IsJoint && isSide ? ModelJoints.Slices : 1;
        for (var row = 0; row <= slices; row++)
        {
            var down = (float)row / slices;
            var texelY = float.Lerp(face.UvStart.Y, face.UvEnd.Y, down);
            Add(Vector3.Lerp(topLeft, bottomLeft, down), new Vector2(face.UvStart.X, texelY));
            Add(Vector3.Lerp(topRight, topRight + bottomLeft - topLeft, down), new Vector2(face.UvEnd.X, texelY));
        }

        for (var slice = 0; slice < slices; slice++)
        {
            // Orario visto da fuori, come vuole Godot.
            var topRow = first + (2 * slice);
            arrays.Indices.AddRange(CutsFromTopLeft(face.Side, slice, slices)
                ? [topRow, topRow + 1, topRow + 3, topRow, topRow + 3, topRow + 2]
                : [topRow, topRow + 1, topRow + 2, topRow + 2, topRow + 1, topRow + 3]);
        }

        void Add(Vector3 corner, Vector2 texel)
        {
            arrays.Positions.Add(pose.Apply((corner - cube.Origin) * ModelPoses.MetersPerUnit));
            arrays.Normals.Add(Vector3.Transform(normal, pose.Rotation));
            arrays.Uvs.Add(texel / uvSize);
            var ofChild = weights.OfChild(corner.Y);
            arrays.Bones.AddRange([cube.Bone, weights.Parent, 0, 0]);
            arrays.Weights.AddRange([ofChild, 1 - ofChild, 0, 0]);
        }
    }

    // La diagonale di ogni fetta di un giunto. In un giunto alto quanto è spesso, piegato di 90°, gli angoli
    // interni dei tre anelli di mezzo e quello esterno dell'anello centrale finiscono in fila: un triangolo
    // con due angoli interni e quell'esterno si schiaccia in una riga. Nei lati est e ovest le diagonali
    // partono perciò dall'angolo +Z dell'anello centrale, che nel ginocchio (piega −X) è quello interno.
    private static bool CutsFromTopLeft(CubeSide side, int slice, int slices) =>
        slices > 1 && side is CubeSide.East or CubeSide.West && (slice < slices / 2) == (side == CubeSide.West);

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

    // Quanto un punto del cubo segue l'osso del suo gruppo: del tutto, se il cubo non è un giunto.
    private sealed class CubeWeights
    {
        private readonly ModelCube _cube;
        private readonly bool _childIsUp;

        public CubeWeights(BlockModel model, ModelCube cube)
        {
            _cube = cube;
            IsJoint = ModelJoints.IsJoint(cube);
            if (IsJoint)
            {
                Parent = model.Bones[cube.Bone].Parent;
                _childIsUp = ModelJoints.ChildOffset(model.Cubes, cube) > 0;
            }
        }

        public bool IsJoint { get; }

        public int Parent { get; }

        public float OfChild(float y)
        {
            if (!IsJoint)
            {
                return 1;
            }

            var up = (y - _cube.From.Y) / (_cube.To.Y - _cube.From.Y);
            return _childIsUp ? up : 1 - up;
        }
    }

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
