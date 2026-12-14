using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;

namespace Sanzen.World;

/// <summary>
/// Uno sciame di cubetti che nascono, vanno e si rimpiccioliscono fino a sparire (SNZ-111): la polvere dei passi, le scie
/// d'aria. Quanti, quanto grandi, quanto durano e come cadono lo dice la sua scena; dove e quando, chi chiama
/// <see cref="Emit"/>. Stanno tutti in un <see cref="MultiMesh"/> solo, fatto una volta: un cubetto in più non crea
/// memoria, e se i posti sono finiti non nasce. Vivono nel mondo e non seguono chi li ha fatti; col gioco in pausa stanno
/// fermi. È solo aspetto: non ferma niente, non passa in rete e ogni PC ha i suoi.
/// </summary>
public partial class CubeSwarm : MultiMeshInstance3D
{
    private Cube[] _cubes = [];
    private int _count;
    private uint _dice = 0x9E3779B9;

    /// <summary>Il cubo o la stecca, col suo materiale: la profondità è lungo il cammino.</summary>
    [Export]
    public Mesh? Shape { get; set; }

    /// <summary>Quanti insieme, al più.</summary>
    [Export]
    public int Most { get; set; }

    /// <summary>Quanto durano, in secondi; ognuno fino a un terzo di meno.</summary>
    [Export]
    public float Seconds { get; set; }

    /// <summary>Di quanto accelerano in giù, in metri al secondo quadrato.</summary>
    [Export]
    public float Gravity { get; set; }

    /// <summary>Quanta parte resta con la distanza visibile corta (il livello Bassa): 0 li spegne. Con la media ne restano tre quarti.</summary>
    [Export]
    public float LowShare { get; set; }

    /// <summary>Attorno al centro dello schermo, in gradi, dove non si disegnano mai: lì c'è il mirino.</summary>
    [Export]
    public float ClearDegrees { get; set; }

    /// <summary>Quanta parte se ne vede con la grafica scelta, da 0 a 1.</summary>
    public float Share { get; private set; } = 1f;

    /// <summary>Quanti se ne vedono adesso.</summary>
    public int Count => _count;

    /// <summary>Dove sta adesso uno di quelli che si vedono.</summary>
    public Vector3 PlaceOf(int index) => _cubes[index].At;

    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        _cubes = new Cube[Most];
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Shape, InstanceCount = Most, VisibleInstanceCount = 0 };
        SetProcess(false); // senza cubetti non costa niente: lo riaccende il primo che nasce
        GraphicsOptions.Changed += Thin;
        Thin();
    }

    public override void _ExitTree() => GraphicsOptions.Changed -= Thin;

    /// <summary>Un numero a caso fra −1 e 1, senza creare memoria.</summary>
    public float Dice()
    {
        _dice ^= _dice << 13;
        _dice ^= _dice >> 17;
        _dice ^= _dice << 5;
        return (_dice / (float)uint.MaxValue * 2f) - 1f;
    }

    /// <summary>
    /// Ne nasce uno in <paramref name="at"/>, che va a <paramref name="velocity"/>, girato lungo <paramref name="along"/> e
    /// grande <paramref name="size"/> volte la sua forma.
    /// </summary>
    public void Emit(Vector3 at, Vector3 velocity, Vector3 along, float size)
    {
        if (_count >= _cubes.Length || Share <= 0f || along.Cross(Vector3.Up).IsZeroApprox())
        {
            return;
        }

        var life = Seconds * (1f - (0.17f * (Dice() + 1f)));
        _cubes[_count++] = new Cube { At = at, Velocity = velocity, Basis = Basis.LookingAt(along, Vector3.Up), Size = size, Left = life, Life = life };
        SetProcess(true);
    }

    /// <summary>Uno solo, fermo dove sta il nodo: per la preparazione di un luogo, che lo disegna sotto «Caricamento…».</summary>
    public void ShowSample()
    {
        TopLevel = false;
        Transform = Transform3D.Identity; // davanti alla camera, con le altre copie
        SetProcess(false);
        Multimesh.SetInstanceTransform(0, Transform3D.Identity);
        Multimesh.VisibleInstanceCount = 1;
    }

    public override void _Process(double delta)
    {
        if (_count == 0)
        {
            SetProcess(false);
            return;
        }

        var seconds = (float)delta;
        var view = ClearDegrees > 0f ? GetViewport().GetCamera3D() : null;
        var eye = view?.GlobalTransform.AffineInverse() ?? Transform3D.Identity;
        var clear = Mathf.Tan(Mathf.DegToRad(ClearDegrees));
        var half = Shape!.GetAabb().Size.Z / 2f;
        var kept = 0;
        for (var index = 0; index < _count; index++)
        {
            var cube = _cubes[index];
            cube.Left -= seconds;
            if (cube.Left <= 0f)
            {
                continue;
            }

            cube.Velocity += Vector3.Down * (Gravity * seconds);
            cube.At += cube.Velocity * seconds;
            var reach = cube.Basis.Z * (half * cube.Size);
            if (view is not null && Crosses(eye * (cube.At - reach), eye * (cube.At + reach), clear))
            {
                continue;
            }

            _cubes[kept] = cube;
            Multimesh.SetInstanceTransform(kept, new Transform3D(cube.Basis * Basis.FromScale(Vector3.One * (cube.Size * Mathf.Min(1f, 2f * cube.Left / cube.Life))), cube.At));
            kept++;
        }

        _count = kept;
        Multimesh.VisibleInstanceCount = kept;
    }

    // Se a schermo la stecca, dall'uno all'altro capo, passa dal centro. I capi sono visti dalla camera, che guarda a −Z.
    private static bool Crosses(Vector3 from, Vector3 to, float clear)
    {
        if (from.Z > -0.1f || to.Z > -0.1f)
        {
            return true; // addosso alla camera, o dietro: grande, e in mezzo alla vista
        }

        var (a, b) = (new Vector2(from.X, from.Y) / -from.Z, new Vector2(to.X, to.Y) / -to.Z);
        var along = b - a;
        var nearest = along.IsZeroApprox() ? a : a + (along * Mathf.Clamp(-a.Dot(along) / along.LengthSquared(), 0f, 1f));
        return nearest.LengthSquared() < clear * clear;
    }

    // Come i pezzi che si diradano (PieceBlock).
    private void Thin()
    {
        Share = GraphicsOptions.Values?.ViewDistance switch
        {
            ViewDistance.Short => LowShare,
            ViewDistance.Medium => 0.75f,
            _ => 1f,
        };
        if (Share <= 0f)
        {
            _count = 0;
            Multimesh.VisibleInstanceCount = 0;
        }
    }

    private struct Cube
    {
        public Vector3 At;
        public Vector3 Velocity;
        public Basis Basis;
        public float Size;
        public float Left;
        public float Life;
    }
}
