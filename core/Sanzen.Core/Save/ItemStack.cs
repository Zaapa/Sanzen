using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Una pila di oggetti (ARCHITETTURA §8.2): l'identità dell'istanza (serve ai conflitti di raccolta),
/// l'ID dell'oggetto, la quantità e, dalla versione 16 dello schema (SNZ-272), il grado (<c>grade</c>; le pile di prima sono Comuni).
/// </summary>
public sealed record ItemStack(Guid ItemInstanceId, ItemId ItemId, int Quantity, ItemGrade Grade = ItemGrade.Common);
