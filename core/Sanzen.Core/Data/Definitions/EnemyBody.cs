using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La misura del corpo di uno stadio (SNZ-175, <c>body</c> in <c>specie.json</c>): la capsula che urta e che si colpisce, e da dove
/// vede e sente. Senza, vale quella della scena del nemico, fatta per un umanoide come il goblin. Le misure sono in metri.
/// </summary>
/// <param name="Radius">Il raggio della capsula; maggiore di 0, al più 3.</param>
/// <param name="Height">L'altezza della capsula, da terra; almeno due raggi, al più 6.</param>
/// <param name="EyeHeight">A che altezza ha gli occhi; maggiore di 0, al più <paramref name="Height"/>.</param>
public sealed record EnemyBody(double Radius, double Height, double EyeHeight)
{
    private const double MostRadius = 3;
    private const double MostHeight = 6;

    internal void Validate(ValidationScope scope, string field)
    {
        Require("radius", Radius, Radius is > 0 and <= MostRadius, "(0, 3]");
        Require("height", Height, Height >= 2 * Radius && Height <= MostHeight, "[2 · radius, 6]");
        Require("eyeHeight", EyeHeight, EyeHeight > 0 && EyeHeight <= Height, "(0, height]");

        void Require(string name, double value, bool isValid, string range)
        {
            if (!isValid)
            {
                scope.Report($"{field}.{name}", ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
            }
        }
    }
}
