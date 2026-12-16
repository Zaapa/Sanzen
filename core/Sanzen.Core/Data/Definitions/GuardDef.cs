using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La parata con lo scudo di una classe (SNZ-190, <c>guard</c> in <c>classi.json</c>): la classe che ce l'ha alza lo scudo tenendo il comando, e
/// le regole stanno in <see cref="Rules.Combat.ShieldGuard"/>. Il codice non conosce le classi: chi ha questa voce para, chi non ce l'ha no (E-1).
/// </summary>
/// <param name="ArcDegrees">Quanto è largo, da un lato all'altro, il davanti che lo scudo copre, in gradi; fra 1 e 360.</param>
/// <param name="Reduction">Che parte del danno di un colpo parato lo scudo toglie; fra 0 e 1.</param>
/// <param name="Stamina">La resistenza dello scudo, piena; maggiore di 0.</param>
/// <param name="StaminaPerBlock">Quanta ne costa ogni colpo parato; fra 0 e <paramref name="Stamina"/>.</param>
/// <param name="StaminaPerSecond">Quanta ne torna ogni secondo a scudo abbassato; 0 o più.</param>
/// <param name="PaceShare">A che parte dell'andatura si va con lo scudo alzato; fra 0 (escluso) e 1.</param>
/// <param name="ParrySeconds">La parata perfetta: per quanti secondi dopo che lo scudo si alza un colpo da davanti non fa niente; 0 o più.</param>
/// <param name="ParryRearmSeconds">Per quanti secondi lo scudo deve essere stato giù perché l'alzarlo apra di nuovo la parata perfetta; 0 o più.</param>
/// <param name="StaggerSeconds">Per quanti secondi chi ha colpito barcolla dopo una parata perfetta: non attacca e non si muove; 0 o più.</param>
/// <param name="RiposteSeconds">Entro quanti secondi dalla parata perfetta il colpo dopo fa più danno; 0 o più.</param>
/// <param name="RiposteScale">Per quanto si moltiplica il danno di quel colpo; 1 o più.</param>
public sealed record GuardDef(
    double ArcDegrees,
    double Reduction,
    double Stamina,
    double StaminaPerBlock,
    double StaminaPerSecond,
    double PaceShare,
    double ParrySeconds,
    double ParryRearmSeconds,
    double StaggerSeconds,
    double RiposteSeconds,
    double RiposteScale)
{
    private const double MostSeconds = 10;
    private const double MostStamina = 10000;
    private const double MostScale = 10;

    internal void Validate(ValidationScope scope, string field)
    {
        Require("arcDegrees", ArcDegrees, ArcDegrees is >= 1 and <= 360, "[1, 360]");
        Require("reduction", Reduction, Reduction is >= 0 and <= 1, "[0, 1]");
        Require("stamina", Stamina, Stamina is > 0 and <= MostStamina, "(0, 10000]");
        Require("staminaPerBlock", StaminaPerBlock, StaminaPerBlock >= 0 && StaminaPerBlock <= Stamina, "[0, stamina]");
        Require("staminaPerSecond", StaminaPerSecond, StaminaPerSecond is >= 0 and <= MostStamina, "[0, 10000]");
        Require("paceShare", PaceShare, PaceShare is > 0 and <= 1, "(0, 1]");
        Require("parrySeconds", ParrySeconds, ParrySeconds is >= 0 and <= MostSeconds, "[0, 10]");
        Require("parryRearmSeconds", ParryRearmSeconds, ParryRearmSeconds is >= 0 and <= MostSeconds, "[0, 10]");
        Require("staggerSeconds", StaggerSeconds, StaggerSeconds is >= 0 and <= MostSeconds, "[0, 10]");
        Require("riposteSeconds", RiposteSeconds, RiposteSeconds is >= 0 and <= MostSeconds, "[0, 10]");
        Require("riposteScale", RiposteScale, RiposteScale is >= 1 and <= MostScale, "[1, 10]");

        void Require(string name, double value, bool isValid, string range)
        {
            if (!isValid)
            {
                scope.Report($"{field}.{name}", ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
            }
        }
    }
}
