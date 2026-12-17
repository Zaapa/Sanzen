using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La parata con lo scudo di una classe (SNZ-190, <c>guard</c> in <c>classi.json</c>): la classe che ce l'ha alza lo scudo tenendo il comando, e
/// le regole stanno in <see cref="Rules.Combat.ShieldGuard"/>. Il codice non conosce le classi: chi ha questa voce para, chi non ce l'ha no (E-1).
/// </summary>
/// <param name="ArcDegrees">Quanto è largo, da un lato all'altro, il davanti che lo scudo copre, in gradi; fra 1 e 360.</param>
/// <param name="Reduction">Che parte del danno di un colpo parato lo scudo toglie; fra 0 e 1.</param>
/// <param name="StaminaPerBlock">Quanta stamina della classe (<see cref="StaminaDef"/>, SNZ-246) costa ogni colpo parato; fra 0 e la stamina piena.</param>
/// <param name="PaceShare">A che parte dell'andatura si va con lo scudo alzato; fra 0 (escluso) e 1.</param>
/// <param name="ParrySeconds">La parata perfetta: per quanti secondi dopo che lo scudo si alza un colpo da davanti non fa niente; 0 o più.</param>
/// <param name="ParryRearmSeconds">Per quanti secondi lo scudo deve essere stato giù perché l'alzarlo apra di nuovo la parata perfetta; 0 o più.</param>
/// <param name="RaiseSeconds">
/// Quanto ci mette lo scudo ad alzarsi a stamina finita, prima del rallentamento (SNZ-246: dura <c>combat.spentSlowdown</c> volte tanto, la persona
/// il 17/12: «si alza più piano»); con la stamina lo scudo è alzato subito, come in SNZ-190, e il gesto si vede e basta. Fra 0 e 10.
/// </param>
/// <param name="StaggerSeconds">Per quanti secondi chi ha colpito barcolla dopo una parata perfetta: non attacca e non si muove; 0 o più.</param>
/// <param name="RiposteSeconds">Entro quanti secondi dalla parata perfetta il colpo dopo fa più danno; 0 o più.</param>
/// <param name="RiposteScale">Per quanto si moltiplica il danno di quel colpo; 1 o più.</param>
public sealed record GuardDef(
    double ArcDegrees,
    double Reduction,
    double StaminaPerBlock,
    double PaceShare,
    double ParrySeconds,
    double ParryRearmSeconds,
    double RaiseSeconds,
    double StaggerSeconds,
    double RiposteSeconds,
    double RiposteScale)
{
    private const double MostSeconds = 10;
    private const double MostScale = 10;

    /// <param name="scope">Dove si scrivono gli errori.</param>
    /// <param name="field">Il nome della voce.</param>
    /// <param name="stamina">La stamina piena della classe; <c>null</c> se la classe non ne ha (e allora l'errore lo scrive la classe).</param>
    internal void Validate(ValidationScope scope, string field, double? stamina)
    {
        Require("arcDegrees", ArcDegrees, ArcDegrees is >= 1 and <= 360, "[1, 360]");
        Require("reduction", Reduction, Reduction is >= 0 and <= 1, "[0, 1]");
        Require("staminaPerBlock", StaminaPerBlock, StaminaPerBlock >= 0 && StaminaPerBlock <= (stamina ?? StaminaDef.Most), "[0, stamina.max]");
        Require("paceShare", PaceShare, PaceShare is > 0 and <= 1, "(0, 1]");
        Require("parrySeconds", ParrySeconds, ParrySeconds is >= 0 and <= MostSeconds, "[0, 10]");
        Require("parryRearmSeconds", ParryRearmSeconds, ParryRearmSeconds is >= 0 and <= MostSeconds, "[0, 10]");
        Require("raiseSeconds", RaiseSeconds, RaiseSeconds is >= 0 and <= MostSeconds, "[0, 10]");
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
