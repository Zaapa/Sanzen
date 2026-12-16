namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Un pezzo disegnato a mano del gruppo di stanze (SNZ-39): la voce del gruppo (<see cref="RoomPieceEntry"/>) col suo <c>.livello</c>
/// (<see cref="RoomShape"/>).
/// </summary>
/// <param name="Name">Il nome del <c>.livello</c>, che è l'<c>id</c> della voce.</param>
/// <param name="Role">Che parte fa nel piano.</param>
/// <param name="Fight">Se è una stanza di combattimento: solo lì compaiono i nemici, e il ritmo le conta.</param>
/// <param name="Neighbors">Con quali parti può confinare, senza niente in mezzo: un confine vale se lo permettono tutti e due i pezzi.</param>
/// <param name="Apart">Quali parti non gli stanno mai accanto: né confinanti né separate da un solo corridoio.</param>
/// <param name="Variants">Quante varianti di arredo ha, almeno 1.</param>
/// <param name="Shape">Le uscite e i punti, dal <c>.livello</c>.</param>
public sealed record RoomPiece(
    string Name,
    RoomRole Role,
    bool Fight,
    IReadOnlyList<RoomRole> Neighbors,
    IReadOnlyList<RoomRole> Apart,
    int Variants,
    RoomShape Shape)
{
    /// <summary>Se due pezzi possono confinare: lo permettono tutti e due.</summary>
    public bool CanBorder(RoomPiece other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Neighbors.Contains(other.Role) && other.Neighbors.Contains(Role);
    }
}
