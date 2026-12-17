namespace Sanzen.Core.Save;

/// <summary>
/// Un corpo rimasto dove qualcuno è morto (ARCHITETTURA §8.2, SNZ-42, dalla versione 7 dello schema): di chi è, dove, il giorno
/// della morte e ciò che porta. Quello di un personaggio porta tutto ciò che aveva addosso, inventario ed equipaggiamento, monete comprese;
/// quello di un nemico (SNZ-214, dalla versione 12) il bottino tirato alla sua morte. Lo svuota chi lo raggiunge (SNZ-43); fuori dal dungeon
/// sparisce dopo <c>death.corpseDays</c> giorni, o <c>enemies.corpseDays</c> se è di un nemico (<see cref="Corpses.Expire"/>).
/// </summary>
/// <param name="CorpseId">Chi è, fra i corpi: uno nuovo a ogni morte.</param>
/// <param name="CharacterId">Il morto: il personaggio, o il combattente del nemico.</param>
/// <param name="Location">Il punto della morte.</param>
/// <param name="GameDay">Il giorno di gioco della morte.</param>
/// <param name="Items">Ciò che porta, mai vuoto come pila: nell'ordine dei posti dell'inventario, poi l'arma e l'armatura; di un nemico, nell'ordine del bottino.</param>
/// <param name="Enemy">La specie e lo stadio del nemico morto; <c>null</c> per il corpo di un personaggio.</param>
public sealed record CampaignCorpse(Guid CorpseId, Guid CharacterId, CharacterLocation Location, int GameDay, IReadOnlyList<ItemStack> Items, CorpseEnemy? Enemy = null);
