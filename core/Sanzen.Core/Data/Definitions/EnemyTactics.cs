using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Come combatte uno stadio (SNZ-223, <c>tactics</c> in <c>specie.json</c>): le schivate e il riposizionamento che il cervello usa quando
/// insegue qualcuno che ha a tiro. Senza, combatte come prima: corre addosso e attacca da fermo. Le misure sono in metri, secondi e gradi.
/// </summary>
/// <param name="DodgeChance">Con che probabilità schiva un colpo che vede arrivare; fra 0 e 1.</param>
/// <param name="DodgeCooldownSeconds">Dopo una schivata, per quanto non ne fa un'altra; almeno <paramref name="DodgeSeconds"/>, al più 60.</param>
/// <param name="DodgeMetres">Quanta strada fa schivando; maggiore di 0, al più 6.</param>
/// <param name="DodgeSeconds">In quanto la fa, e per quanto i colpi non lo toccano; maggiore di 0, al più 2.</param>
/// <param name="DodgeBackShare">Quante schivate sono all'indietro, fra 0 e 1; le altre di lato, a caso a destra o a sinistra.</param>
/// <param name="RingMetres">A che distanza dal bersaglio gli gira attorno mentre il suo attacco si ricarica; maggiore di 0, al più 20.</param>
/// <param name="CircleStepDegrees">Di quanto avanza attorno al bersaglio a ogni meta, girandogli intorno; fra 0 e 90.</param>
/// <param name="FlankDegrees">Da che angolo dalla faccia del bersaglio smette di girare (90 è il fianco, 180 la schiena); fra 0 e 180.</param>
/// <param name="RetreatHealthShare">Sotto questa parte della vita è ferito, e si tiene lontano; fra 0 e 1, e 0 non si ritira mai.</param>
/// <param name="RetreatChance">Ferito, con che probabilità sceglie di ritirarsi (SNZ-239); fra 0 e 1, e 0 non si ritira mai per la ferita.</param>
/// <param name="RetreatSeconds">Per quanto si ritira, al più; maggiore di 0, al più 30. Raggiunto da chi lo insegue, torna ad attaccare.</param>
/// <param name="RetreatPauseSeconds">Dopo una ritirata, o una scelta di non farla, per quanto non sceglie di nuovo; da 0 a 120.</param>
/// <param name="RetreatMetres">A che distanza si tiene ferito o in svantaggio; almeno <paramref name="RingMetres"/>, al più 30.</param>
/// <param name="CrowdMetres">Entro che distanza conta i giocatori e i suoi: in svantaggio se i giocatori sono più di loro; fra 0 e 50, e 0 non conta.</param>
/// <param name="SpacingMetres">Quanto si tiene lontano dagli altri nemici nella mischia; fra 0 e 10.</param>
public sealed record EnemyTactics(
    double DodgeChance,
    double DodgeCooldownSeconds,
    double DodgeMetres,
    double DodgeSeconds,
    double DodgeBackShare,
    double RingMetres,
    double CircleStepDegrees,
    double FlankDegrees,
    double RetreatHealthShare,
    double RetreatChance,
    double RetreatSeconds,
    double RetreatPauseSeconds,
    double RetreatMetres,
    double CrowdMetres,
    double SpacingMetres)
{
    internal void Validate(ValidationScope scope, string field)
    {
        Require("dodgeChance", DodgeChance, DodgeChance is >= 0 and <= 1, "[0, 1]");
        Require("dodgeSeconds", DodgeSeconds, DodgeSeconds is > 0 and <= 2, "(0, 2]");
        Require("dodgeCooldownSeconds", DodgeCooldownSeconds, DodgeCooldownSeconds >= DodgeSeconds && DodgeCooldownSeconds <= 60, "[dodgeSeconds, 60]");
        Require("dodgeMetres", DodgeMetres, DodgeMetres is > 0 and <= 6, "(0, 6]");
        Require("dodgeBackShare", DodgeBackShare, DodgeBackShare is >= 0 and <= 1, "[0, 1]");
        Require("ringMetres", RingMetres, RingMetres is > 0 and <= 20, "(0, 20]");
        Require("circleStepDegrees", CircleStepDegrees, CircleStepDegrees is >= 0 and <= 90, "[0, 90]");
        Require("flankDegrees", FlankDegrees, FlankDegrees is >= 0 and <= 180, "[0, 180]");
        Require("retreatHealthShare", RetreatHealthShare, RetreatHealthShare is >= 0 and <= 1, "[0, 1]");
        Require("retreatChance", RetreatChance, RetreatChance is >= 0 and <= 1, "[0, 1]");
        Require("retreatSeconds", RetreatSeconds, RetreatSeconds is > 0 and <= 30, "(0, 30]");
        Require("retreatPauseSeconds", RetreatPauseSeconds, RetreatPauseSeconds is >= 0 and <= 120, "[0, 120]");
        Require("retreatMetres", RetreatMetres, RetreatMetres >= RingMetres && RetreatMetres <= 30, "[ringMetres, 30]");
        Require("crowdMetres", CrowdMetres, CrowdMetres is >= 0 and <= 50, "[0, 50]");
        Require("spacingMetres", SpacingMetres, SpacingMetres is >= 0 and <= 10, "[0, 10]");

        void Require(string name, double value, bool isValid, string range)
        {
            if (!isValid)
            {
                scope.Report($"{field}.{name}", ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
            }
        }
    }
}
