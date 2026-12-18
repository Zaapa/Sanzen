using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il personaggio di un membro come viaggia fra ospite e client (T-011, ARCHITETTURA §6.5): ciò che serve al
/// client per giocarlo (nome, razza, classe e job come ID di testo, livello, esperienza, aspetto, inventario a griglia
/// con le pile nei loro posti, SNZ-198, ed equipaggiamento, un posto per pila: SNZ-209; le classi coi punti e i nodi sbloccati, SNZ-345). La posizione non è qui: da dove comincia lo dice l'offerta
/// dell'ospite (<see cref="CharacterOffer.Place"/>), e dove sta lo sa l'ospite dalla pedina.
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
    IReadOnlyList<NetPlacedItem> Inventory,
    IReadOnlyList<NetWornItem> Equipment,
    CharacterAppearance? Appearance = null,
    int JobExperience = 0,
    IReadOnlyList<NetClassStanding>? Classes = null);
