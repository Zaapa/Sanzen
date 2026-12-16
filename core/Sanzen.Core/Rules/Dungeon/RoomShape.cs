namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Ciò che il <c>.livello</c> di un pezzo dice al compositore (SNZ-39): le uscite (i marcatori <c>uscita</c>) e quanti punti
/// <c>nemico</c>, <c>bottino</c> e <c>distruttibile</c> ha. Lo ricava dal luogo letto chi carica il gruppo: il compositore non legge
/// i <c>.livello</c> (ARCHITETTURA §11.4).
/// </summary>
public sealed record RoomShape(IReadOnlyList<RoomSide> Exits, int EnemyPoints, int LootPoints, int BreakablePoints);
