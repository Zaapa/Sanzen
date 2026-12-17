namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Di un tipo di oggetto, quanti ne restano nello zaino per ogni oggetto quando la grande cassa raccoglie le cose comuni (SNZ-254,
/// <see cref="ChestDepositDef.Keep"/>): le pozioni della cintura.
/// </summary>
/// <param name="Kind">Il tipo.</param>
/// <param name="Count">Quanti, da 0.</param>
public sealed record DepositKeepDef(ItemKind Kind, int Count);
