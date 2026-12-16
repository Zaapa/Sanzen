namespace Sanzen.Core.Save;

/// <summary>
/// Un corpo rimasto dove un personaggio è morto (ARCHITETTURA §8.2, SNZ-42, dalla versione 7 dello schema): di chi è, dove, il giorno
/// della morte e tutto ciò che il personaggio aveva addosso, inventario ed equipaggiamento, monete comprese. Lo svuota chi lo raggiunge
/// (T-043); fuori dal dungeon sparisce dopo <c>death.corpseDays</c> giorni (<see cref="Corpses.Expire"/>).
/// </summary>
/// <param name="CorpseId">Chi è, fra i corpi: uno nuovo a ogni morte.</param>
/// <param name="CharacterId">Il personaggio morto.</param>
/// <param name="Location">Il punto della morte.</param>
/// <param name="GameDay">Il giorno di gioco della morte.</param>
/// <param name="Items">Ciò che porta, mai vuoto come pila: nell'ordine dei posti dell'inventario, poi l'arma e l'armatura.</param>
public sealed record CampaignCorpse(Guid CorpseId, Guid CharacterId, CharacterLocation Location, int GameDay, IReadOnlyList<ItemStack> Items);
