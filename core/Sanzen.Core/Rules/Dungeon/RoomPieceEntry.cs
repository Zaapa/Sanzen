namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Una voce di <c>gioco/livelli/stanze/&lt;gruppo&gt;/gruppo.json</c> (SNZ-39, ARCHITETTURA §7.5): le regole di un pezzo. Le chiavi e la
/// forma sono quelle di §11.2; ciò che il <c>.livello</c> già dice (uscite, punti) qui non si ripete.
/// </summary>
public sealed record RoomPieceEntry(
    string Id,
    RoomRole Role,
    IReadOnlyList<RoomRole> Neighbors,
    bool Fight = false,
    IReadOnlyList<RoomRole>? Apart = null,
    int Variants = 1);

/// <summary>La forma del file del gruppo: un solo campo, <c>entries</c>.</summary>
internal sealed record RoomGroupFile(IReadOnlyList<RoomPieceEntry> Entries);
