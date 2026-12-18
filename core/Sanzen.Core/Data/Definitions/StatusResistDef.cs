using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Quanto uno stadio resiste agli stati (SNZ-298, <c>statusResist</c> in <c>specie.json</c>): per ognuno la parte della durata che toglie, da 0 (nessuna,
/// e vale se manca) a 1 (immune). Una creatura di fuoco ha <c>{ "burn": 1 }</c>, una di ghiaccio <c>{ "freeze": 1 }</c>.
/// </summary>
public sealed record StatusResistDef
{
    /// <summary>Nessuna resistenza: lo stadio senza <c>statusResist</c>.</summary>
    public static StatusResistDef None { get; } = new();

    /// <summary>Contro la bruciatura; da 0 a 1.</summary>
    public double Burn { get; init; }

    /// <summary>Contro il congelamento, il rallentamento da temprato e il gelo; da 0 a 1.</summary>
    public double Freeze { get; init; }

    /// <summary>Contro la provocazione; da 0 a 1.</summary>
    public double Taunt { get; init; }

    /// <summary>Contro la spinta dei colpi (SNZ-40: il turbine sul boss), la parte della strada che toglie; da 0 a 1.</summary>
    public double Push { get; init; }

    internal void Validate(ValidationScope scope, string field)
    {
        Require("burn", Burn);
        Require("freeze", Freeze);
        Require("taunt", Taunt);
        Require("push", Push);

        void Require(string name, double value)
        {
            if (!(value is >= 0 and <= 1))
            {
                scope.Report($"{field}.{name}", ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [0, 1]");
            }
        }
    }
}
