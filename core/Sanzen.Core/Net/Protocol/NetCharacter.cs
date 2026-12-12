namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il personaggio di un membro come viaggia fra ospite e client (T-011, ARCHITETTURA §6.5): ciò che serve al
/// client per giocarlo (nome, razza, classe e job come ID di testo, livello, esperienza, inventario a posti
/// fissi ed equipaggiamento). La posizione non viaggia: chi entra compare al campo base, e dove sta lo sa
/// l'ospite dalla pedina.
/// </summary>
public sealed record NetCharacter(
    Guid CharacterId,
    Guid MemberId,
    string Name,
    string Race,
    string CharacterClass,
    string Job,
    int Level,
    int Experience,
    IReadOnlyList<NetItem?> Inventory,
    NetItem? Weapon,
    NetItem? Armor);
