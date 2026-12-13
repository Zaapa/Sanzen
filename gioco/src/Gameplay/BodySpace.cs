using Godot;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Gameplay;

/// <summary>
/// Se in un punto il corpo ci sta (SNZ-118, SNZ-113), fra ciò che lo ferma. Una capsula dritta e lo spigolo di un muro sono paralleli, e lì la
/// fisica a volte non trova il contatto, nemmeno a 25 cm di profondità: è così che il motore fa entrare il corpo nella pietra, e negli angoli
/// larghi quanto lui poi non lo muove più. Qui si chiede con una sfera appena più stretta (<see cref="Spare"/>) che sale dai piedi alla testa, e
/// che il contatto lo trova sempre; <see cref="PlayerController"/> non finisce un passo dove non ci sta, e fa quello che il motore non sa fare
/// dove ci sta. Un nodo della fisica spento, interrogato a mano: così non si alloca (ARCHITETTURA §9.2).
/// </summary>
public partial class BodySpace : ShapeCast3D
{
    /// <summary>Il raggio della capsula che urta, in <c>player.tscn</c>: la stessa misura per chi gioca e per l'ospite.</summary>
    public const float BodyRadius = 0.398f;

    /// <summary>Di quanto si può essere dentro qualcosa, da ogni parte: il margine del motore e ciò che gli spigoli gli fanno sbagliare. Anche per l'ospite.</summary>
    public const float Spare = 0.02f;

    // E quando si rimette fuori il corpo, di quanto: meno, se no al passo dopo sarebbe di nuovo al limite.
    private const float TidySpare = 0.005f;

    // Per uscire si guarda in cerchio, sempre più lontano.
    private const int Ways = 16;
    private const float RingStep = 0.04f;
    private const int Rings = 20;

    private const int Halvings = 5;

    // È stretto fra due cose chi da una parte e dall'altra non ha nemmeno questo posto, oltre a Spare.
    private const float Aside = 0.06f;
    private const int Axes = 8;

    private readonly SphereShape3D _loose = new() { Radius = BodyRadius - Spare };
    private readonly SphereShape3D _tidy = new() { Radius = BodyRadius - TidySpare };

    public BodySpace()
    {
        Enabled = false;
        TopLevel = true;
        MaxResults = 1;
        Shape = _loose;
    }

    /// <summary>Che cosa lo ferma, e il corpo stesso, che non conta.</summary>
    public void Prepare(uint mask, CollisionObject3D body)
    {
        CollisionMask = mask;
        AddException(body);
    }

    /// <summary>Quanto è alto adesso, dai piedi.</summary>
    public void SetHeight(MovementParameters parameters, bool isLow) =>
        TargetPosition = Vector3.Up * (parameters.HeightOf(isLow) - (2f * BodyRadius));

    /// <summary>Vero se coi piedi in <paramref name="feet"/> ci sta.</summary>
    public bool Fits(Vector3 feet)
    {
        GlobalPosition = feet + (Vector3.Up * BodyRadius);
        ForceShapecastUpdate();
        return !IsColliding() && GetClosestCollisionSafeFraction() >= 1f;
    }

    /// <summary>Vero se ci sta bene: più di così non si entra in uno spigolo nemmeno per uscire da un altro.</summary>
    public bool FitsWell(Vector3 feet)
    {
        Shape = _tidy;
        var fits = Fits(feet);
        Shape = _loose;
        return fits;
    }

    /// <summary>Vero se ci sta anche a metà strada: in un passo non si salta al di là di qualcosa.</summary>
    public bool FitsAlong(Vector3 from, Vector3 to) => Fits(to) && Fits(from.Lerp(to, 0.5f));

    /// <summary>Vero se coi piedi in <paramref name="feet"/> è stretto fra due cose, una da una parte e una da quella opposta.</summary>
    public bool IsBetween(Vector3 feet)
    {
        for (var axis = 0; axis < Axes; axis++)
        {
            var (sin, cos) = Mathf.SinCos(axis * Mathf.Pi / Axes);
            var aside = new Vector3(sin, 0f, cos) * Aside;
            if (!Fits(feet + aside) && !Fits(feet - aside))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Dove finisce un passo da <paramref name="from"/> a <paramref name="to"/>, dove non ci sta: l'ultimo punto in cui ci sta bene. Se non ci
    /// stava già prima, il più vicino in cui ci sta, alla stessa quota e non più lontano di <paramref name="most"/>;
    /// e se lì vicino non ce n'è, dove voleva il motore.
    /// </summary>
    public Vector3 Out(Vector3 from, Vector3 to, float most)
    {
        Shape = _tidy;
        var at = Fits(from) ? Furthest(from, to) : Nearest(from) is { } free ? from.MoveToward(free, most) : (Vector3?)null;
        Shape = _loose;
        return at ?? (Fits(from) ? Furthest(from, to) : to);
    }

    private Vector3 Furthest(Vector3 from, Vector3 to)
    {
        var (good, bad) = (0f, 1f);
        for (var halving = 0; halving < Halvings; halving++)
        {
            var middle = (good + bad) / 2f;
            (good, bad) = Fits(from.Lerp(to, middle)) ? (middle, bad) : (good, middle);
        }

        return from.Lerp(to, good);
    }

    private Vector3? Nearest(Vector3 feet)
    {
        for (var ring = 1; ring <= Rings; ring++)
        {
            for (var way = 0; way < Ways; way++)
            {
                var (sin, cos) = Mathf.SinCos(way * Mathf.Tau / Ways);
                var at = feet + (new Vector3(sin, 0f, cos) * ring * RingStep);
                if (Fits(at))
                {
                    return at;
                }
            }
        }

        return null;
    }
}
