using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Models;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.World;

/// <summary>
/// I pezzi a cubetti di ciò che si rompe, ognuno col suo colore e la sua misura (SNZ-244): cadono girando, rimbalzano sul pavimento di dove
/// stava l'oggetto, si posano piatti e si rimpiccioliscono fino a sparire (<see cref="ShardFlight"/>). Come <see cref="CubeSwarm"/> stanno
/// tutti in un <see cref="MultiMesh"/> solo, fatto una volta: un pezzo in più non crea memoria, e se i posti sono finiti non nasce. La forma
/// è un cubo di un metro, che ogni pezzo scala alla sua misura; come volano lo dice la scena. È solo aspetto: non ferma niente e non passa
/// in rete.
/// </summary>
public partial class ShardSwarm : MultiMeshInstance3D
{
    private Piece[] _pieces = [];
    private int _count;
    private uint _dice = 0x2545F491;
    private ShardRules _rules;

    /// <summary>Il cubo di un metro, col materiale che prende il colore di ogni copia.</summary>
    [Export]
    public Mesh? Shape { get; set; }

    /// <summary>Quanti insieme, al più.</summary>
    [Export]
    public int Most { get; set; }

    /// <summary>Di quanto accelerano in giù, in metri al secondo quadrato; negativa, salgono.</summary>
    [Export]
    public float Gravity { get; set; }

    /// <summary>La parte di velocità che resta dopo un rimbalzo.</summary>
    [Export]
    public float Bounce { get; set; }

    /// <summary>Di quanto rallentano posati, in metri al secondo quadrato.</summary>
    [Export]
    public float Friction { get; set; }

    /// <summary>La parte di velocità che l'aria toglie ogni secondo.</summary>
    [Export]
    public float Drag { get; set; }

    /// <summary>Sotto questa velocità, in metri al secondo, un rimbalzo non c'è più e il pezzo si posa.</summary>
    [Export]
    public float Settle { get; set; }

    /// <summary>Quanto girano in aria, al più, in gradi al secondo.</summary>
    [Export]
    public float SpinDegrees { get; set; }

    /// <summary>Quanta parte resta con la distanza visibile corta (il livello Bassa): 0 li spegne. Con la media ne restano tre quarti.</summary>
    [Export]
    public float LowShare { get; set; }

    /// <summary>Quanta parte se ne vede con la grafica scelta, da 0 a 1.</summary>
    public float Share { get; private set; } = 1f;

    /// <summary>Quanti se ne vedono adesso.</summary>
    public int Count => _count;

    /// <summary>Dove sta adesso uno di quelli che si vedono.</summary>
    public Vector3 PlaceOf(int index) => ToGodot(_pieces[index].Flight.At);

    /// <summary>Il colore di uno di quelli che si vedono.</summary>
    public Color ColorOf(int index) => _pieces[index].Color;

    /// <summary>Il pavimento di uno di quelli che si vedono.</summary>
    public float FloorOf(int index) => _pieces[index].Flight.Floor;

    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        _pieces = new Piece[Most];
        _rules = new ShardRules(Gravity, Bounce, Friction, Drag, Settle);
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = Shape,
            InstanceCount = Most,
            VisibleInstanceCount = 0,
        };
        SetProcess(false); // senza pezzi non costa niente: lo riaccende il primo che nasce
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
    /// Ne nasce uno in <paramref name="at"/>, che va a <paramref name="velocity"/>, grande <paramref name="size"/> metri, del colore
    /// <paramref name="color"/>, che dura <paramref name="seconds"/> secondi e non scende sotto <paramref name="ground"/> (l'altezza del
    /// pavimento: ci si posa sopra).
    /// </summary>
    public void Emit(Vector3 at, Vector3 velocity, float ground, Vector3 size, Color color, float seconds)
    {
        if (_count >= _pieces.Length || Share <= 0f || seconds <= 0f)
        {
            return;
        }

        var axis = new Vector3(Dice(), Dice(), Dice());
        axis = axis.IsZeroApprox() ? Vector3.Up : axis.Normalized();
        var turn = new Vector3(Dice(), Dice(), Dice());
        var basis = turn.IsZeroApprox() ? Basis.Identity : new Basis(turn.Normalized(), Mathf.Pi * Dice());
        _pieces[_count++] = new Piece
        {
            Flight = new Shard { At = ToCore(at), Velocity = ToCore(velocity), Floor = ground + (size.Y / 2f), Left = seconds },
            Basis = basis,
            Axis = axis,
            Spin = Mathf.DegToRad(SpinDegrees) * Dice(),
            Size = size,
            Color = color,
            Life = seconds,
        };
        Multimesh.SetInstanceColor(_count - 1, color);
        SetProcess(true);
    }

    /// <summary>Uno solo, fermo dove sta il nodo: per la preparazione di un luogo, che lo disegna sotto «Caricamento…».</summary>
    public void ShowSample(Color color)
    {
        TopLevel = false;
        Transform = Transform3D.Identity; // davanti alla camera, con le altre copie
        SetProcess(false);
        Multimesh.SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * 0.1f), Vector3.Zero));
        Multimesh.SetInstanceColor(0, color);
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
        var kept = 0;
        for (var index = 0; index < _count; index++)
        {
            var piece = _pieces[index];
            var flying = !piece.Flight.OnFloor;
            if (!ShardFlight.Step(ref piece.Flight, seconds, _rules))
            {
                continue;
            }

            if (flying && piece.Flight.OnFloor)
            {
                // Si posa piatto, girato solo attorno all'alto.
                piece.Basis = new Basis(Vector3.Up, Mathf.Pi * Dice());
            }
            else if (flying)
            {
                piece.Basis = piece.Basis.Rotated(piece.Axis, piece.Spin * seconds).Orthonormalized();
            }

            _pieces[kept] = piece;
            var shrink = Mathf.Min(1f, 2f * piece.Flight.Left / piece.Life);
            Multimesh.SetInstanceTransform(kept, new Transform3D(piece.Basis * Basis.FromScale(piece.Size * shrink), ToGodot(piece.Flight.At)));
            if (kept != index)
            {
                Multimesh.SetInstanceColor(kept, piece.Color);
            }

            kept++;
        }

        _count = kept;
        Multimesh.VisibleInstanceCount = kept;
    }

    // Come i pezzi che si diradano (PieceBlock) e gli altri sciami.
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

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    private static Vector3 ToGodot(CoreVector3 vector) => new(vector.X, vector.Y, vector.Z);

    private struct Piece
    {
        public Shard Flight;
        public Basis Basis;
        public Vector3 Axis;
        public float Spin;
        public Vector3 Size;
        public Color Color;
        public float Life;
    }
}
