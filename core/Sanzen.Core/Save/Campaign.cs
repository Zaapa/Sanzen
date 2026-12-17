namespace Sanzen.Core.Save;

/// <summary>
/// La partita salvata, <c>campaigns/&lt;campaignId&gt;/campaign.json</c> (ARCHITETTURA §8.2). Porta solo
/// gli ID dei contenuti, mai copie dei loro valori. Le card che aggiungono dati aggiungono qui i loro
/// campi, alzano <see cref="CampaignSchema.CurrentVersion"/> e scrivono la migrazione (§11.5).
/// </summary>
/// <param name="SchemaVersion">La versione dello schema con cui il file è scritto.</param>
/// <param name="Revision">Il numero del salvataggio: cresce di uno a ogni scrittura (§6.5).</param>
/// <param name="SavedAt">L'istante dell'ultimo salvataggio, dato da chi salva (Core non legge l'orologio).</param>
/// <param name="BaseCampGround">
/// Le pile che aspettano a terra al campo base (SNZ-198, dalla versione 8): quelle che leggendo il salvataggio non sono entrate nella
/// griglia di un personaggio. Le fa nascere a terra chi decide, appena la scena è pronta, e da lì sono oggetti a terra come gli altri.
/// <c>null</c> equivale a nessuna.
/// </param>
/// <param name="BaseCamp">
/// Il campo base del gruppo, con le strutture costruite sui lotti (SNZ-26, dalla versione 9). <c>null</c> solo in una partita fatta qui e
/// mai riletta, ed equivale a niente costruito.
/// </param>
/// <param name="SpentSpots">
/// I nodi di risorse consumati e gli oggetti distruttibili rotti (SNZ-34, dalla versione 10), col giorno in cui tornano com'erano: li
/// tiene chi decide. <c>null</c> equivale a nessuno.
/// </param>
/// <param name="StructureStores">
/// I depositi delle strutture di lavorazione (SNZ-216, dalla versione 11), dove finisce ciò che vi si lavora: uno per struttura, con le
/// pile al loro posto. <c>null</c> equivale a nessuno. In memoria stanno tutti qui; sul disco il deposito di una struttura costruita
/// sta col suo lotto (<see cref="CampaignPlot.Store"/>), e qui restano solo quelli delle strutture non costruite, come la Fucina del
/// luogo di prova: è <see cref="CampaignCodec"/> che li sposta.
/// </param>
/// <param name="DungeonMaps">
/// La mappa del gruppo nei dungeon (dalla versione 14, SNZ-243): per dungeon la settimana del seme con cui è scritta e, per piano, le zone
/// scritte. Una partita di prima non ne ha.
/// <param name="Chests">
/// Le casse dei luoghi (SNZ-241, dalla versione 15), con ciò che c'è dentro: quelle che qualcuno ha aperto. Nel dungeon ognuna ha la settimana
/// in cui si è riempita, e a una settimana nuova (il reset) si riempie di nuovo; al campo base resta com'è. <c>null</c> equivale a nessuna.
/// </param>
/// <param name="Reputation">
/// La reputazione del gruppo coi mercanti (SNZ-31): una voce per mercante a cui si è venduto. <c>null</c> equivale a nessuna. La versione
/// dello schema che la porta si sceglie all'unione col ramo principale.
/// </param>
/// <param name="Corpses">I corpi rimasti dove qualcuno è morto (SNZ-42, dalla versione 7): <c>null</c> solo in una partita fatta qui e mai riletta, ed equivale a nessuno (<see cref="Save.Corpses.Of"/>).</param>
public sealed record Campaign(
    int SchemaVersion,
    Guid CampaignId,
    string Name,
    int Revision,
    DateTimeOffset SavedAt,
    string GameVersion,
    CampaignTime Time,
    IReadOnlyList<CampaignMember> Members,
    IReadOnlyList<CampaignCharacter> Characters,
    IReadOnlyList<CampaignCorpse>? Corpses = null,
    IReadOnlyList<ItemStack>? BaseCampGround = null,
    CampaignBaseCamp? BaseCamp = null,
    IReadOnlyList<CampaignSpentSpot>? SpentSpots = null,
    IReadOnlyList<StructureStore>? StructureStores = null,
    IReadOnlyList<CampaignDungeonMap>? DungeonMaps = null,
    IReadOnlyList<CampaignChest>? Chests = null,
    IReadOnlyList<CampaignReputation>? Reputation = null);
