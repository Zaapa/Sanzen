using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Una tipologia di stanza del dungeon, da <c>gioco/dati/tipologie_stanze.json</c> (SNZ-168, ARCHITETTURA §7.5, A-34): le misure che il
/// controllo dei <c>.livello</c> pretende da una stanza che la dichiara nella riga <c>tipo</c>. Una tipologia in più è una voce di questo
/// file, senza codice. Le misure sono in metri, cioè in celle, libere da muro a muro.
/// </summary>
/// <param name="Id">L'ID, che la riga <c>tipo</c> del <c>.livello</c> nomina.</param>
/// <param name="SideMin">Il lato minimo della stanza: il quadrato libero più grande che ci sta è almeno così.</param>
/// <param name="SideMax">Il lato massimo: nessun quadrato libero più grande.</param>
/// <param name="CorridorMin">La larghezza minima di un corridoio: ogni cella che non è nel vano di una porta sta in un quadrato libero così.</param>
/// <param name="CorridorMax">La larghezza massima di un corridoio, fuori dalla stanza.</param>
/// <param name="Ceiling">Il soffitto, l'altezza libera dal pavimento.</param>
/// <param name="PassageWidth">La larghezza di una porta o di un passaggio.</param>
/// <param name="PassageHeight">E la sua altezza, al più quella del soffitto.</param>
public sealed record RoomTypeDef(RoomTypeId Id, int SideMin, int SideMax, int CorridorMin, int CorridorMax, double Ceiling, int PassageWidth, int PassageHeight)
    : IContentDef<RoomTypeId>
{
    /// <summary>Quanto può essere grande una misura: il lato più lungo di un <c>.livello</c>.</summary>
    public const int Most = 512;

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        Require(scope, "sideMin", SideMin, SideMin is > 0 and <= Most, $"(0, {Most}]");
        Require(scope, "sideMax", SideMax, SideMax >= SideMin && SideMax <= Most, $"[sideMin, {Most}]");
        Require(scope, "corridorMin", CorridorMin, CorridorMin is > 0 and <= Most, $"(0, {Most}]");
        Require(scope, "corridorMax", CorridorMax, CorridorMax >= CorridorMin && CorridorMax <= Most, $"[corridorMin, {Most}]");
        Require(scope, "ceiling", Ceiling, Ceiling is > 0 and <= 32, "(0, 32]");
        Require(scope, "passageWidth", PassageWidth, PassageWidth > 0 && PassageWidth <= CorridorMin, "(0, corridorMin]");
        Require(scope, "passageHeight", PassageHeight, PassageHeight > 0 && PassageHeight <= Ceiling, "(0, ceiling]");
    }

    private static void Require(ValidationScope scope, string field, double value, bool isValid, string range)
    {
        if (!isValid)
        {
            scope.Report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
        }
    }
}
