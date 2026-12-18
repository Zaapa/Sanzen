using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Una run nel dungeon di un personaggio, finché non finisce (SNZ-347): la classe con cui si fa e che cosa ha dato finora, cioè i piani nuovi
/// raggiunti scendendo dalla scala, i nemici abbattuti e se ha vinto il boss. Sta nello stato della partita (<see cref="ClassRuns"/>) e nel
/// salvataggio (<c>characters[].run</c>, versione 21): chi esce dalla partita a metà run e rientra la continua.
/// </summary>
/// <param name="Class">La classe della run, decisa quando la run comincia.</param>
/// <param name="Floors">I piani nuovi raggiunti nella run; da 0.</param>
/// <param name="Kills">I nemici abbattuti nella run; da 0.</param>
/// <param name="Boss">Se nella run si è vinto il boss.</param>
public readonly record struct ClassRun(ClassId Class, int Floors, int Kills, bool Boss)
{
    /// <summary>La run che comincia: niente ancora.</summary>
    public static ClassRun Begin(ClassId runClass) => new(runClass, 0, 0, false);
}
