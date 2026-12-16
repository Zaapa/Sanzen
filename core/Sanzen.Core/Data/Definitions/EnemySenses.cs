using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>I sensi di uno stadio (SNZ-21): li legge il cervello, in <c>Rules/Ai</c>. Le misure sono in metri e in gradi.</summary>
/// <param name="SightDistance">Fin dove vede un giocatore davanti a sé; maggiore di 0.</param>
/// <param name="SightDegrees">Quanto è largo il suo sguardo, da un lato all'altro; fra 1 e 360.</param>
/// <param name="Hearing">Quanto ci sente: un rumore si sente fino al suo raggio per questo numero; 0 è sordo.</param>
/// <param name="GiveUpDistance">Oltre, chi inseguiva rinuncia e torna al suo posto; almeno <paramref name="SightDistance"/>.</param>
/// <param name="AlertRadius">Fin dove avvisa i vicini quando si mette in allerta; 0 non avvisa nessuno.</param>
/// <param name="GrudgeSeconds">Per quanto, dopo un colpo, insegue chi l'ha colpito anche oltre <paramref name="GiveUpDistance"/>: un arciere lontano
/// non colpisce senza risposta; 0 rinuncia come sempre.</param>
public sealed record EnemySenses(double SightDistance, double SightDegrees, double Hearing, double GiveUpDistance, double AlertRadius, double GrudgeSeconds)
{
    internal void Validate(ValidationScope scope, string field)
    {
        Require("sightDistance", SightDistance, SightDistance is > 0 and <= 200, "(0, 200]");
        Require("sightDegrees", SightDegrees, SightDegrees is >= 1 and <= 360, "[1, 360]");
        Require("hearing", Hearing, Hearing is >= 0 and <= 10, "[0, 10]");
        Require("giveUpDistance", GiveUpDistance, GiveUpDistance >= SightDistance && GiveUpDistance <= 400, "[sightDistance, 400]");
        Require("alertRadius", AlertRadius, AlertRadius is >= 0 and <= 200, "[0, 200]");
        Require("grudgeSeconds", GrudgeSeconds, GrudgeSeconds is >= 0 and <= 600, "[0, 600]");

        void Require(string name, double value, bool isValid, string range)
        {
            if (!isValid)
            {
                scope.Report($"{field}.{name}", ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
            }
        }
    }
}
