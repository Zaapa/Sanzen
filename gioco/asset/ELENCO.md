# Elenco degli asset

File → uso (criterio di T-005 e T-006, `docs/ARCHITETTURA.md` §7.1 e §11.6).

## Modelli Blockbench (`gioco/asset/modelli/`)

Il formato e i nomi sono in `docs/ARCHITETTURA.md` §7.4.

| File | Uso |
|---|---|
| `tavolozza.json` | I colori ammessi nelle texture dei modelli, ognuno col nome; li controlla `strumenti/verifica_modelli` (T-063). |
| `base.bbmodel` · `base.png` | Corpo comune dei personaggi: 15 ossa, 25 cubi (6 `giunto_*`, a filo coi pezzi dalla T-071), 16 socket; alto 36 unità. Lo monta a scala 0,75 `gioco/scenes/visual/base_body.tscn`, mostrato dal giocatore locale (`player.tscn`) e dalle pedine degli altri (`player_avatar.tscn`). |
| `base_animazioni.bbmodel` | Animazioni provvisorie del corpo comune (SNZ-88): lo scheletro di `base.bbmodel`, nessun cubo. `idle` (2,4 s, ciclo), `walk`, `walk_left`, `walk_right` (0,8 s, ciclo; un ciclo copre 3,75 m in avanti e 1,875 m di lato nella misura del modello, 2,81 m e 1,41 m a scala 0,75), `run` (0,8 s, ciclo, 5,63 m nella misura del modello, 4,22 m a scala 0,75; la scrive `prova/genera_corsa.py`, SNZ-111), `crouch_idle` (2,4 s, ciclo) e `crouch_walk` (0,8 s, ciclo, 1,55 m a scala 0,75), accovacciati (le scrive `prova/genera_accovacciata.py`, SNZ-112), `slide` (0,8 s, si ferma sull'ultima posa; la scivolata, la scrive `prova/genera_scivolata.py`, SNZ-119), `jump` e `leap` (0,8 s, il volo dallo stacco ai piedi che cercano terra: il salto da fermi e quello in corsa, con la gamba sinistra davanti; il punto lo dice la velocità verticale) e `land` (0,4 s, l'atterraggio), che si fermano sull'ultima posa (le scrive `prova/genera_salto.py`, SNZ-118), `dash` e `dash_back` (0,4 s, si fermano sull'ultima posa; nel gioco durano quanto il dash, la gamba sinistra davanti; le scrive `prova/genera_scatto.py`, SNZ-113), `attack` (0,5 s, una volta, colpo a 0,1667 s, solo busto, testa e braccia), `guard` (1,2 s, ciclo, la guardia a mani nude), `jab_right` e `jab_left` (0,4333 s, una volta, speculari, colpo a 0,1333 s a 0,79 m davanti al centro del corpo; cominciano e finiscono nella posa di `guard`), `death` (1,2 s, resta a terra). |

### Vestiti e capelli (SNZ-120)

La prima serie. Li scrive `prova/genera_vestiti.py`, con la guida di `docs/ARCHITETTURA.md` §7.4; `prova/foglio_vestiti.py` li disegna addosso
al corpo e cerca la pelle che spunta. Accanto a ogni `.bbmodel` il suo PNG. Li mostra `Wardrobe`, da `gioco/dati/vestiti.json`; i colori sono in
`gioco/dati/tinte.json`. Fra parentesi l'ID.

| File | Triangoli | Uso |
|---|---|---|
| `abito_capelli_corti` | 130 | Corti e spettinati (`hair_short`): una calotta e sei ciuffi girati ognuno per conto suo. |
| `abito_capelli_lunghi` | 118 | Lunghi e sciolti (`hair_long`). Fino alle spalle seguono `head`; quelli sulla schiena cadono (`hair_back_1` … `_3`). |
| `abito_capelli_treccia` | 142 | Tirati indietro, con la treccia e il nastro rosso (`hair_braid`); la treccia cade (`hair_back_1` … `_4`). Un'altra scelta, `hair_none`, non ha modello. |
| `abito_capelli_caschetto` | 72 | Dritti e tagliati pari sopra le spalle, con la frangia piena (`hair_bob`, SNZ-145 come i sei che seguono). |
| `abito_capelli_ricci` | 180 | Una nuvola di ricci larga quasi quanto le spalle (`hair_curls`): non le tocca. |
| `abito_capelli_coda` | 118 | Coda alta e larga, col laccio rosso (`hair_ponytail`): fa l'arco e cade (`hair_back_1` … `_4`). |
| `abito_capelli_chignon` | 118 | Crocchia tonda in cima alla testa, col nastro rosso alla base (`hair_bun`). Il più alto: arriva a y = 42,5. |
| `abito_capelli_trecce` | 226 | La riga in mezzo e due trecce dietro le spalle, coi nastri rossi (`hair_two_braids`); cadono (`hair_left_*`, `hair_right_*`). |
| `abito_capelli_dreadlock` | 166 | Cordoni di lunghezze diverse con qualche anello d'oro (`hair_dreadlocks`); quelli sulla schiena cadono, ognuno per conto suo (`hair_back1_*` … `hair_back4_*`). |
| `abito_capelli_cresta` | 106 | Tempie rasate e cresta a ventaglio fino alla nuca (`hair_mohawk`). |
| `abito_capelli_rasati` | 82 | Un velo a filo della testa, con l'attaccatura squadrata e le basette (`hair_buzz`). |
| `abito_capelli_ciuffo` | 130 | Lati rasati e un ciuffo pieno buttato da una parte (`hair_quiff`). |
| `abito_capelli_indietro` | 106 | Lisci, pettinati all'indietro, a punta sulla nuca (`hair_swept_back`). |
| `abito_capelli_mossi` | 154 | Mossi e spettinati, di media lunghezza: coprono le orecchie (`hair_wavy`). |
| `abito_capelli_mezza_coda` | 130 | Un codino corto legato col cuoio e il resto sciolto fino alle spalle (`hair_half_up`); le tre ciocche in fondo cadono (`hair_left_*`, `hair_back_*`, `hair_right_*`). |
| `abito_capelli_corona` | 84 | Niente in cima, folti ai lati e sulla nuca (`hair_horseshoe`). |
| `abito_sopra_camicia` | 272 | Camicia da contadino (`shirt`): colletto aperto, lacci, maniche gonfie al polso, infilata nella cintura. |
| `abito_sopra_tunica` | 294 | Tunica (`tunic`) a maniche corte sul lino, cintura, scarsella davanti, orli ricamati. La falda in vita è ferma, i teli seguono le cosce. |
| `abito_sopra_gilet` | 200 | Gilet di cuoio (`vest`) aperto sulla camicia di lino con le maniche rimboccate, bracciali. Il gomito resta nudo apposta. |
| `abito_sotto_pantaloni` | 180 | Pantaloni lunghi (`trousers`), con una toppa di cuoio sul ginocchio. |
| `abito_sotto_corti` | 204 | Brache corte e gonfie, e le gambe fasciate di lino (`shorts`). |
| `abito_sotto_gonnellino` | 216 | Gonnellino a pieghe sulle calzebraghe di lana (`kilt`): ogni coscia porta la sua metà. |
| `abito_scarpe_basse` | 68 | Scarpe basse a punta, con la fibbia e il calzino (`low_shoes`). |
| `abito_scarpe_stivali` | 144 | Stivali fin sotto il ginocchio, col risvolto (`boots`). |

### Facce (SNZ-146)

Un modulo per forma degli occhi, sul `socket_bocca` del corpo; ognuno ha tutte le espressioni, le bocche e le pose delle altre. Li scrive
`prova/genera_facce.py`; come si usano è in `docs/ARCHITETTURA.md` §7.4, «La faccia». Accanto a ogni `.bbmodel` il suo PNG.

| File | Triangoli | Uso |
|---|---|---|
| `mod_faccia_grandi` | 82 | Occhi grandi e squadrati, la palpebra dritta. |
| `mod_faccia_tondi` | 82 | Occhi tondi e alti, la palpebra ad arco. |
| `mod_faccia_mandorla` | 82 | Occhi bassi e allungati, la punta in su verso la tempia. |
| `mod_faccia_bottone` | 82 | Occhi scuri e piccoli, senza bianco; il colore è una riga sotto la pupilla. |

### Pezzi d'ambiente (SNZ-6, stile approvato il 12/12/2026)

Accanto a ogni `.bbmodel` il suo PNG. I generatori, in Python senza librerie, sono quattro e si lanciano in
quest'ordine: `prova/genera_ambienti.py` (terreno, natura, dungeon e la tavolozza), `prova/genera_edifici.py` (città, regione,
distruttibili), `prova/genera_arredi.py` (gli interni e l'esterno delle botteghe), `prova/genera_mestieri.py` (gli arredi dei mestieri), `prova/genera_campioni.py` (gli edifici e la piazza campione in `gioco/livelli/`, e le scene della Fucina e del camino); poi `strumenti/verifica_modelli --correggi`. Una cella è 16 unità, 1 m.
Che cosa ferma, l'ombra e la luce di ogni pezzo stanno in `gioco/dati/pezzi.json` (`docs/ARCHITETTURA.md` §7.5): un pezzo nuovo si scrive anche lì.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_terreno_erba` · `amb_terreno_terra` · `amb_sentiero` | 12 | Campo base: cella di terreno d'autunno, di terra con sassi, di ciottoli. Si cammina sulla faccia di sopra; si girano di 90° a caso. |
| `amb_erba_alta` | 140 | Campo base: un ciuffo alto fino a 1 m. Si disegna a blocchi (`PieceBlock`) col materiale `materiali/erba_vento.tres`, che lo muove. |
| `amb_fiore_viola` · `amb_fiore_bianco` · `amb_fiore_rosso` | 108 | Campo base: una piantina con due corolle, alta mezzo metro, da mettere rada dove l'erba è bassa. Si disegna come l'erba, con lo stesso shader (`materiali/stelo_vento.tres`). Solo da vedere: non si raccoglie. |
| `amb_foglia` | 12 | Campo base: la foglia che cade (`materiali/foglia_cade.tres`). |
| `amb_foglie_a_terra` · `amb_ciottoli` | 100 · 70 | Campo base: da spargere sul terreno, alti al più 12 cm, senza collisione. |
| `amb_albero_arancio` · `amb_albero_rosso` · `amb_albero_ocra` | 408 | Campo base: tre alberi d'autunno alti circa 4,7 m, per chiudere il bordo. La chioma esce dalla cella, il tronco no. Corteccia e chioma hanno due texture, perché il vento muove solo la seconda: si istanzia `scenes/visual/amb_albero_*.tscn`. |
| `amb_roccia` | 120 | Campo base: masso con erba in cima, alto 1,4 m e largo 1,8. |
| `amb_cassa` · `amb_cassa_rotto` | 156 · 216 | Cassa distruttibile, intera e rotta. |
| `amb_letto` | 144 | Campo base: il letto, due celle, la testata a −Z. |
| `amb_torcia_palo` | 168 | Torcia all'aperto, alta 2,4 m. La fiamma è emissiva; la luce va in `socket_luce`. |
| `amb_torcia` | 168 | Torcia da muro: il muro sta dalla parte di +Z della sua cella. La luce va in `socket_luce`. |
| `amb_pavimento_pietra_scura` · `amb_muro_pietra_scura` · `amb_soffitto_pietra_scura` | 12 | Dungeon: celle piene, che combaciano girate come si vuole. |
| `amb_stipite_pietra_scura` | 36 | Dungeon: un lato della porta, alto 3 m, il vano dalla parte di +X. L'altro lato è girato di 180°. |
| `amb_architrave_pietra_scura` | 36 | Dungeon: sopra la porta di 2 × 3 m, largo 4 celle; l'origine è nella prima. |
| `amb_muro_intonaco` · `amb_muro_legno` · `amb_muro_pietra_chiara` | 12 | Città e campo base: celle piene di muro; intonaco, travi per spigoli e vani, pietra per la base delle case e le mura. Quattro impilate chiudono un bordo. |
| `amb_solaio_legno` | 12 | Città e campo base: pavimento (a y = −1) e soffitto (a y = 4) degli interni, assi sopra e sotto. |
| `amb_porta_telaio` · `amb_porta_anta` | 36 · 48 | Città e campo base: porta di 2 × 3 m. Il telaio ha l'origine nella prima delle due celle; l'anta ce l'ha sul cardine, a x = −5/16 m e 21/16 m dal telaio, la seconda girata di 180°. Aperte si girano di 90°. |
| `amb_tetto` · `amb_tetto_colmo` | 48 · 24 | Città e campo base: cella di falda piena, che sale di 1 m verso +Z, coi fianchi d'intonaco; e la fila in cima. |
| `amb_palizzata` | 104 | Bordo all'aperto: una cella, alta 4,3 m. |
| `amb_baule` | 108 | Campo base: il baule, il davanti a −Z. |
| `amb_lotto_vuoto` | 276 | Campo base: cinque celle per cinque da costruire, con paletti e corda. Il terreno sotto va messo a parte. |
| `amb_portale` | 228 | Arco di pietra col passaggio di 2 × 3 m, alto 4,3 m. Si istanzia `scenes/visual/amb_portale.tscn`, col velo che gira. |
| `amb_fuoco` | 60 | La fiamma delle torce da sola, per braci e bracieri. Si istanzia `scenes/visual/amb_fuoco.tscn`. |
| `amb_nodo_minerale` | 144 | Regione: minerale da raccogliere, roccia scura e cristalli azzurri che fanno luce. I sassi da guardare (`amb_roccia`) sono chiari e senza cristalli. |
| `amb_nodo_erba` | 216 | Regione: erba da raccogliere, cespo verde vivo coi germogli accesi. Erba alta e fiori da guardare non hanno quel verde né luce. |
| `amb_barile` · `amb_barile_rotto` | 48 · 144 | Barile distruttibile, intero e rotto. |
| `amb_vaso` · `amb_vaso_rotto` | 72 · 132 | Vaso distruttibile, intero e rotto. |

### La conca: montagna, cascata, laghetto e fuoco (SNZ-136)

Li scrivono `prova/genera_conca.py`, `prova/genera_roccia.py` (le masse di roccia e la loro grana) e `prova/genera_conca_luogo.py`: si lancia il primo. Fanno modelli, righe
di `pezzi.json`, scene e il luogo di prova `conca_campione`, dove sono montati tutti; poi `strumenti/verifica_modelli --correggi`. Come si montano è in
`docs/ARCHITETTURA.md` §7.5, «La conca». Aspettano il giudizio della persona.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_montagna_a` · `amb_montagna_b` · `amb_montagna_c` | 1096 · 1300 · 1036 | Parete dritta, 8 m, alta 11-14: strati inclinati e spezzati, gradoni con erba, pini e cespugli, massi al piede. Dividono la texture `amb_montagna.png`, che passa da un pezzo all'altro senza salti. |
| `amb_montagna_corta` | 506 | La stessa, 4 m. |
| `amb_montagna_angolo_dentro` · `amb_montagna_angolo_fuori` | 1560 · 562 | L'angolo della conca, 4 m per lato, arrotondato; lo sperone, un quadrato di 4 m. |
| `amb_montagna_passaggio` · `amb_montagna_porta` | 2012 · 224 | L'arco verso la città, 16 m, col vano di 6 × 4,5 m; il portone di tronchi che lo chiude, nello stesso posto. |
| `amb_crinale_a` · `amb_crinale_b` | 670 · 546 | La seconda fascia, alta 36 e 28 m, larga 36: bosco d'autunno ai piedi. Solo da vedere. Texture `amb_crinale.png`. |
| `amb_vetta_alta` · `amb_vetta_larga` | 1634 · 1680 | Le vette innevate, alte 56 e 46 m, larghe 56. Solo da vedere. Texture `amb_vetta.png`. Crinale e vette: un'unità vale 25 cm, e si istanzia la scena. |
| `amb_cascata` · `amb_cascata_stretta` · `amb_cascata_acqua` | 2066 · 924 · 618 | La parete con le tre balze, 16 m o 8, e l'acqua che ci scende con la schiuma e gli spruzzi. Si istanziano le scene `amb_cascata.tscn` e `amb_cascata_stretta.tscn`. |
| `amb_laghetto` · `amb_laghetto_riva` · `amb_laghetto_riva_sassi` · `amb_laghetto_angolo` · `amb_laghetto_punta` | 4 · 52 · 84 · 52 · 44 | Celle d'acqua bassa, al posto del terreno: fondo a −0,44 m, pelo a −0,12. Si istanzia la scena, col pelo che si muove. Texture `amb_laghetto.png` e `amb_laghetto_acqua.png`. |
| `amb_pontile` | 252 | Un pontile piano di assi, 3 × 4 m, coi pali. |
| `amb_sassi_laghetto` · `amb_canne` · `amb_ninfee` | 66 · 180 · 110 | Massi, canne con le spighe (mosse dal vento) e foglie col fiore. Si posano a quota 0, anche in acqua. |
| `amb_pino` · `amb_pino_medio` · `amb_pino_alto` | 240 · 288 · 336 | Pini snelli, alti 6, 10 e 14 m. |
| `amb_cespuglio` | 62 | Un cespuglio d'autunno alto 1,2 m. |
| `amb_fuoco_campo` | 290 | Il fuoco da campo: sassi, cenere, ceppi e braci accese. Si istanzia la scena, con tre fiamme, le scintille a cubetti e una luce che trema. |

### Gli interni nella roccia (SNZ-136)

Li scrivono `prova/genera_grotta.py` e `prova/genera_grotta_luogo.py`: si lancia il primo, poi `strumenti/verifica_modelli --correggi`. Come si montano è in
`docs/ARCHITETTURA.md` §7.5, «Gli interni nella roccia»; montati, `--luogo=grotta_campione`. La texture è `amb_montagna.png`, e il legno è in `amb_grotta_legno.png`. Si istanzia la scena, che ha
lo shader; `amb_montagna_*` e `amb_grotta_trave` non ne hanno. Aspettano il giudizio della persona.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_grotta_parete_a` · `amb_grotta_parete_b` · `amb_grotta_parete_media` · `amb_grotta_parete_corta` | 384 · 304 · 162 · 134 | Parete di una stanza, 4, 4, 2 e 1 m, alta 4 fino al soffitto: strati inclinati e chiazze entro 0,38 m. |
| `amb_grotta_angolo_dentro` · `amb_grotta_angolo_fuori` | 296 · 78 | L'angolo smussato di una stanza, e lo spigolo che sporge. |
| `amb_grotta_pavimento` · `amb_grotta_soffitto` | 2 · 410 | Una cella spianata; una lastra di 4 × 4 m, a 4 m da terra. |
| `amb_grotta_arco` | 706 | Il passaggio di 2 × 3 m con ritti, architrave e soglia di legno, in 4 m di parete. |
| `amb_grotta_fenditura` | 324 | Chiude il vano di un arco e lascia una spaccatura da cui entra la luce del giorno. |
| `amb_grotta_puntello` · `amb_grotta_trave` | 90 · 36 | Il palo con la mensola e il saettone, contro la parete; la trave di 4 m sotto il soffitto. |
| `amb_grotta_sassi` | 70 | Sassi bassi al piede di una parete: non fermano. |
| `amb_grotta_sorgente` | 808 | La sorgente calda, 6 × 4 m: scalini nella roccia, acqua di 5 × 3,4 m e vapore. Texture sue `amb_grotta_acqua.png` e `amb_grotta_vapore.png`. |
| `amb_montagna_sbocco` | 1010 | Un modulo della prima fascia, 8 m, coi vani per l'uscita e per la fenditura. |
| `amb_montagna_giunto` | 466 | Il costone che abbraccia lo spigolo di una casa, dove entra nella montagna. |
| `amb_scintille` | 192 | Le scintille del fuoco da campo: 16 cubetti, texture `amb_scintille_emissivo.png`. Non è un pezzo: sta nella scena del fuoco. |

### Il manichino d'allenamento (SNZ-133)

Lo disegna `prova/genera_manichino.py`, animazioni comprese; con `--misure` ne controlla ingombri, distanze e angoli senza scrivere.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_manichino_allenamento` | 648 | Bersaglio da colpire: ceppo, palo, paglia legata, testa di sacco e un tondo dipinto sul petto. Guarda −Z, alto 1,84 m; la base sta in 0,51 m di raggio, la traversa esce fino a 0,63. Non è un arredo fermo: ha tre ossa, `base`, `sway` (perno all'uscita del palo, a 5 unità da terra) e `dummy_head`, e un `AnimationPlayer` con `idle` (4 s, ciclo) e `hit_front`, `hit_back`, `hit_left`, `hit_right` (0,533 s, una volta). Il nome dice da che parte arriva il colpo: la sinistra è la sua, −X. Non è `amb_manichino`, il sostegno delle armature. |

### Arredi ed edifici in cui si entra (SNZ-109)

Li disegnano `prova/genera_arredi.py` e, quelli dei mestieri, `prova/genera_mestieri.py`. Un edificio non è un modello: è un file di
`gioco/livelli/edifici/`, con celle e arredi, scritto da `prova/genera_campioni.py`. Un arredo contro un muro ha il muro a +Z e il davanti a −Z.

| Pezzo | Triangoli | Uso |
|---|---|---|
| `amb_tavolo` · `amb_panca` | 72 · 48 | Due celle di lunghezza, verso +X. |
| `amb_sedia` · `amb_sgabello` · `amb_comodino` | 108 · 60 · 96 | Una cella; lo schienale e il dietro a +Z. |
| `amb_scaffale` · `amb_armadio` | 300 · 84 | Due celle, alti 2,4 m, pieno il primo: contro il muro. |
| `amb_bancone` | 48 | Una cella di bancone, che si affianca; il cliente sta a −Z. |
| `amb_tappeto_rosso` · `amb_tappeto_blu` · `amb_pelle` | 36 · 36 · 72 | A terra, alti un voxel: tre celle per due, e una pelliccia. |
| `amb_arazzo` · `amb_quadro` | 60 · 24 | Da appendere: l'altezza la dà chi li posa. |
| `amb_lampada_tavolo` · `amb_lampada_soffitto` · `amb_candela` | 108 · 240 · 36 | Vetri e fiamme emissivi; la luce va in `socket_luce`. Quella da soffitto ha la catena che finisce 2 m sopra la sua origine. |
| `amb_camino` | 132 | Tre celle, con la cappa fino a 5 m. Si istanzia `scenes/visual/amb_camino.tscn`, col fuoco delle torce e la luce con l'ombra. |
| `amb_tazza` · `amb_libri` · `amb_pane` | 36 · 60 · 72 | Da posare sui mobili, senza collisione. |
| `amb_sacchi` · `amb_secchio` · `amb_legna` | 108 · 72 · 108 | A terra; la legna contro il muro. |
| `amb_incudine` · `amb_mola` · `amb_vasca` | 96 · 144 · 144 | Il lavoro del fabbro: incudine sul ceppo, mola a pedale, vasca della tempra (due celle). |
| `amb_rastrelliera` · `amb_botte_lance` · `amb_manichino` | 228 · 120 · 168 | Armi e armature in mostra; la rastrelliera è larga due celle. |
| `amb_scudo` · `amb_attrezzi` | 108 · 132 | Da appendere: lo scudo con due spade, la tavola degli attrezzi (due celle). |
| `amb_lingotti` · `amb_elmo` · `amb_spada` | 72 · 48 · 48 | Da posare sul banco, senza collisione. |
| `amb_tetto_ardesia` · `amb_tetto_ardesia_colmo` · `amb_tetto_verde` · `amb_tetto_verde_colmo` | 48 · 24 · 48 · 24 | Falda bassa, una cella per due, sottile, con le assi a vista da sotto: sale di 1 m in 2 m verso +Z; e la fila in cima. |
| `amb_tetto_bruno` · `amb_tetto_bruno_colmo` | 48 · 24 | La stessa falda in scandole annerite dal fumo: la Fucina. |
| `amb_tetto_rosso` · `amb_tetto_viola` · `amb_tetto_viola_colmo` | 48 · 48 · 24 | Falda ripida, a 45°: una cella per due, sale di 2 m in 2 m verso +Z, piena ai lati, quindi senza timpano. La rossa ha in cima `amb_tetto_colmo`. |
| `amb_vetrata` · `amb_vetrata_vetro` | 24 · 4 | Una cella di vetrata, da accostare in ogni verso, l'esterno a −Z: un montante e una traversa di un voxel, e il vetro, da posare insieme. |
| `amb_timpano_legno` · `amb_capriata` | 36 · 144 | Chiude fra il muro e la falda, negli stessi posti della falda; la capriata è lunga 12 m, con l'origine a metà sull'orlo del muro e la catena rialzata di 1,6 m (`CATENA`): sotto ci passa la camera. |
| `amb_mezza_capriata` | 60 | La metà verso −X, per una falda sola che finisce contro il muro sotto il colmo. |
| `amb_finestra` · `amb_finestra_alta` | 84 · 96 | Apertura vera, due celle per due di muro, l'esterno a −Z. Posata a 1 m dal pavimento il vano va da 1 a 2,1 m; in quella alta comincia mezzo metro più su, per un piano a quota e mezzo. |
| `amb_finestra_vetro` | 4 | Il vetro, da posare con ogni finestra (0,5 m più su in quella alta) col materiale `materiali/vetro.tres`. La collisione è quella del muro, senza buco. |
| `amb_soppalco` · `amb_ringhiera` | 24 · 60 | Solaio spesso 6 voxel, si cammina sulla faccia di sopra; una cella di ringhiera alta 1 m, lungo X. |
| `amb_colonna` | 60 | Regge l'orlo del soppalco: alta 4,125 m, zoccolo di pietra e due saette, con la mensola lungo X. |
| `amb_scala` | 432 | La scala di un soppalco: larga 2 m, 18 gradini, 4,5 m in su e 5,6 in avanti, verso −Z, col corrimano a +X. L'origine è nella cella in cima, quella con x minore. La collisione è la rampa di `pezzi.json`; il corrimano la ha in `scala_parapetto`, che non si vede e si posa con lei. |
| `amb_letto_grande` · `amb_specchio` | 168 · 84 | La camera: letto largo 1,6 m con la testata a −Z; specchio in piedi col dietro a +Z. |
| `amb_camino_canna` · `amb_catena` | 12 · 72 | La cappa di `amb_camino` che sale, a passi di 1,375 m; 1,1 m di catena per le lampade. |
| `amb_comignolo` | 84 | La canna sopra il tetto, alta 2 m; sotto si continua con `amb_muro_pietra_chiara`. |
| `amb_pilastro_legno` · `amb_trave` | 12 · 12 | Una cella di palo e una di trave a vista, in alto nella cella, lungo X. |
| `amb_speziale` · `amb_semenzaio` · `amb_tenda` | 240 · 240 · 108 | L'erborista: il mobile a cassettini coi barattoli, il banco dei germogli, la tenda tirata da un lato (bastone a 3,3 m, sopra la camera). Due celle ciascuno. |
| `amb_tramezzo` | 72 | Una cella di parete di assi sottile, alta 4 m, sul mezzo della cella, lungo X: divide le stanze. |
| `amb_serra_volta` · `amb_serra_volta_vetro` | 192 · 32 | Una campata della volta di una serra, larga 3,5 m: telaio e vetri, da posare insieme. È un quarto di volta, da un muretto alto 1 m (l'esterno a −Z) fin contro un muro a 6,5 m, dove arriva a 6,25 m; la forma è in `quota()` di `prova/genera_mestieri.py`, coi listelli di un voxel. La collisione sta in `serra_corpo`, che non si vede e si posa una volta sola, a metà di 14 m. |
| `amb_serra_arco` · `amb_serra_testa` · `amb_serra_testa_vetro` | 96 · 84 · 84 | L'arco che regge la volta, fra due campate e ai capi; la vetrata che la chiude sul davanti e sul retro, sotto il suo arco, col telaio a parte. |
| `amb_pergola` | 120 | Una cella di pergolato col fogliame, da posare a 3 m da terra o più, su travi e pilastri. |
| `amb_pianta_vaso` · `amb_pianta_alta` · `amb_cesto` | 108 · 120 · 96 | Il cespo fiorito, l'alberello da serra alto 2,4 m, il cesto delle erbe. |
| `amb_mazzi_erbe` · `amb_fioriera` · `amb_edera` | 180 · 180 · 168 | Da appendere: i mazzi a seccare (due celle), la cassetta di fiori sotto una finestra di fuori (due celle), il rampicante su una cella di muro alta due. |
| `amb_mortaio` · `amb_bilancia` · `amb_ampolle` | 60 · 96 · 120 | Da posare sui banchi, senza collisione; le ampolle sono accese. |
| `amb_forgia` · `amb_forgia_canna` | 204 · 24 | La Fucina: focolare di tre celle per due, le braci a 1 m, la cappa fino a 5 m; la canna la continua in su per 2,25 m. Si istanzia `scenes/visual/amb_forgia.tscn`, col fuoco e la luce. |
| `amb_camino_grande` | 120 | Il camino della Fucina, due celle per due, alto 4,5 m: si infila nel colmo, sopra la forgia. |
| `amb_mantice` · `amb_banco_lavoro` · `amb_scaffale_lingotti` | 156 · 204 · 360 | Il mantice col becco a +X, il banco con la morsa, lo scaffale di lingotti e minerale: due celle ciascuno. |
| `amb_carrello` · `amb_carbone` · `amb_crogiolo` · `amb_branda` | 180 · 120 · 96 · 120 | Il carrello del minerale, la cassa del carbone, il metallo fuso acceso, il giaciglio di chi guarda il fuoco. |
| `amb_alambicco` · `amb_calderone` | 132 · 144 | Il Laboratorio: fornello, rame e boccia accesa (due celle); il paiolo verde acceso sulle braci, con `socket_luce`. |
| `amb_scaffale_pozioni` · `amb_libreria` · `amb_banco_alchimia` | 624 · 204 · 48 | Bocce accese in fila, i libri, il piano di pietra coi cassettini: due celle ciascuno. |
| `amb_leggio` · `amb_astrolabio` | 72 · 324 | Il libro aperto, chi legge sta a −Z; la sfera armillare d'ottone alta 1,4 m. |
| `amb_banderuola` · `amb_carta_stelle` · `amb_tappeto_viola` | 120 · 36 · 36 | Il Laboratorio: la luna d'ottone sul colmo, la carta del cielo da appendere (due celle), il tappeto. |
| `amb_credenza` · `amb_attaccapanni` | 228 · 132 | La casa: la credenza coi piatti (due celle); i pioli col mantello, da appendere. |
| `amb_tavola_apparecchiata` · `amb_pentole` | 240 · 120 | Tovaglia, quattro posti e zuppiera, sopra `amb_tavolo`; la stecca con padelle e paiolo, da appendere (due celle). |
| `amb_insegna_fabbro` · `amb_insegna_erborista` | 108 · 132 | Appese a un braccio, l'incudine e il mortaio con le foglie disegnati sui due lati; il muro sta a +Z. |
| `amb_insegna_fucina` · `amb_insegna_laboratorio` · `amb_insegna_casa` | 144 · 132 · 180 | Come le altre due: il martello sul fuoco, la boccia viola, la casetta col cuore. |

**Ciò che si muove** (SNZ-6). Shader in `gioco/asset/materiali/`, scene in `gioco/scenes/visual/`:

| File | Che cosa muove |
|---|---|
| `vento.tres` | Il vento, uno solo: direzione e ritmo. Lo includono gli shader di erba, chiome e foglie. |
| `stelo_vento.tres` (`erba_vento.tres` è il materiale dell'erba), in `amb_erba_alta` e `amb_fiore_*` | Erba alta e fiori. |
| `chioma_vento.tres`, nelle tre scene `amb_albero_*` | Le chiome; il tronco resta fermo. |
| `fiamma.tres`, in `amb_torcia`, `amb_torcia_palo` e `amb_fuoco` | La fiamma a scatti: il ritmo è `SCATTI`, lì dentro; dopo averlo cambiato si rilancia `prova/genera_campioni.py`, che dà lo stesso passo alla luce, e si cambia `FlickeringLight.Pace`. Il parametro `vigore` lo dà la luce. |
| `scintille.tscn`, dentro torce e `amb_fuoco` | 7 cubetti che salgono: particelle. |
| `scintille.tres`, in `amb_scintille`, dentro `amb_fuoco_campo` | 16 cubetti del modello che salgono a scatti (SNZ-136), coi colori pieni: niente particelle, non possono vedersi neri. Le fiamme sono `amb_fiamma.tscn`, `amb_fuoco` senza particelle. |
| `roccia_interna.tres`, sugli `amb_grotta_*` di roccia | Non si muove: posa la texture della montagna dal posto nel mondo, così fra i pezzi non ci sono giunte. `sopra` e `sotto` schiariscono il pavimento e scuriscono il soffitto. |
| `acqua_calda.tres`, in `amb_grotta_sorgente` | Come `acqua_laghetto.tres`, più lenta e con le bolle. |
| `vapore.tres`, in `amb_grotta_sorgente` | 32 cubi appena visibili che salgono e svaniscono, mossi dai vertici. `denso` è quanto si vede, `alto` fin dove sale. |
| `cascata.tres`, in `amb_cascata_acqua` | L'acqua che cade (SNZ-136): la texture scorre a scatti, a fasce, ognuna col suo passo. Opaca. |
| `schiuma.tres`, in `amb_cascata_acqua` | La schiuma sobbalza a cubi interi, a scatti; 32 spruzzi saltano e ricadono. Solo vertici, niente particelle: nel gioco si vedevano nere. Resta chiara anche in ombra. |
| `vetta.tres`, su crinale e vette | Le disegna quattro volte più grandi, dietro a ogni altra cosa e con la loro foschia: il taglio della camera e la nebbia del luogo non le toccano. |
| `acqua_laghetto.tres`, sulle cinque celle `amb_laghetto*` | Il pelo del laghetto: quadretti che cambiano tono piano, senza giunture fra le celle. `velo` è quanto copre il fondo. È la sola trasparenza. |
| `foot_dust.tscn`, `wind_trails.tscn` e `dash_wind.tscn`, in `run_effects.tscn` | La polvere dai piedi, le scie d'aria di chi corre (SNZ-111) e il vento di chi scatta (SNZ-113): li muove `World/CubeSwarm`, i valori sono nelle scene. |
| `vortice.tres`, in `amb_portale` | Il velo a spirale del portale, a scatti, e le rune che pulsano. |
| `vetro.tres`, su `amb_finestra_vetro` e `amb_vetrata_vetro` | Non si muove: entro 6 m dalla camera (`da`) il vetro non si vede, da 11 m in su (`a`) da fuori è scuro e appena caldo: quanto, lo dice `spento`. Scarta i pixel a retino, senza trasparenza. |
| `vetro_serra.tres`, su `amb_serra_volta_vetro` e `amb_serra_testa_vetro` | Non si muove e non cambia con la distanza: si vede sempre dentro, con un velo chiaro e continuo, senza strisce né puntini. `riflesso` è il colore, `velo` e `taglio` quanto se ne vede, di fronte e di taglio. Il velo si somma a ciò che sta dietro: le lastre non hanno un ordine da sbagliare. |
| `foglia_cade.tres`, sulle copie di `amb_foglia` | Foglie che cadono dalle chiome e restano un momento a terra: 48 in Alta, 36 in Media, nessuna in Bassa. |

## Archivio voxel (`gioco/asset/voxel/`)

I `.voxt` sono ritirati (§7.4): nessun codice li legge. Le sezioni sul modello base, sui moduli e sui modelli
voxel, qui sotto, li descrivono com'erano: ogni modello era un insieme di parti rigide montate nella scena
`gioco/scenes/visual/<visual>.tscn`, dove `<visual>` è il nome citato dal campo `visual` delle definizioni.
I modelli seguono la guida di stile `docs/STILE-VOXEL.md` (1.3: 1 voxel = 1/16 m per tutto, base alto 36,
decisioni dell'utente). Ogni personaggio deriva dal modello base (`base_*.voxt`, scheletro comune di STILE-VOXEL §9);
i moduli (`mod_*.voxt`) sono nodi figli dell'osso che li porta, montati sul socket (§10, opzione C).

## Scene `visual`

`base_body.tscn` (T-060): il corpo base, `base.bbmodel` a scala 0,75, con `ModularRig` alla radice (T-065) e nessun modulo. Non è ancora il `visual` di una
definizione. Il Goblin e il Goblin Veterano della 0.1 sono in archivio e vanno rifatti dal modello
base (STILE-VOXEL §10.4).

Le `amb_*.tscn` sono pezzi che si muovono, o col loro vetro (sopra). Fucina e Laboratorio non sono modelli: sono gli edifici `fucina.livello`
e `laboratorio.livello` (SNZ-109).

## Modello base e moduli (non sono un `visual`)

Lo scheletro comune: le 15 ossa di STILE-VOXEL §9.1, con 9 file. Montaggio di prova
`prova/montaggi/base.montaggio`; combinazioni `prova/montaggi/umano.montaggio` e
`prova/montaggi/goblin_base.montaggio`. Anteprime `mockups/proposte/voxel-base.html` (tavola accanto al
riferimento) e `mockups/proposte/voxel-moduli.html` (quote, pose, combinazioni). Tutti i file qui sotto
sono generati da `prova/genera_base.py`.

## Modelli voxel (`gioco/asset/voxel/`)

| File | Uso |
|---|---|
| `base_foot.voxt` | Modello base: piede a blocco (foot), 3 × 3 × 5, sporge di 2 in avanti, il tallone in linea con la gamba; pivot alla caviglia; lato sinistro, il destro a specchio. |
| `base_forearm.voxt` | Modello base: avambraccio (forearm), 3 × 5 × 3 con l'ingrossamento del polso 4 × 2 × 4 in fondo (più largo di 1 sul fuori e davanti); pivot al gomito; lato sinistro, il destro a specchio. |
| `base_hand.voxt` | Modello base: mano a blocco (hand), 4 × 3 × 4, in linea col blocco del polso, che continua; pivot al polso; lato sinistro, il destro a specchio. |
| `base_head.voxt` | Modello base: testa (head), cubo 8 × 8 × 8 a facce piane, senza tratti (i tratti sono moduli, §10); pivot sopra il collo. |
| `base_pelvis.voxt` | Modello base: bacino (pelvis), radice dello scheletro: blocco 10 × 2 × 4 che scende fino all'attacco delle cosce, i fianchi più larghi della vita; pivot fra le anche, alla sua base. |
| `base_shin.voxt` | Modello base: gamba (shin), 3 × 7 × 3 allineata alla coscia, con l'ingrossamento del ginocchio 4 × 2 × 4 in cima (più largo di 1 sul fuori e davanti); pivot al ginocchio; lato sinistro, il destro a specchio. |
| `base_thigh.voxt` | Modello base: coscia (thigh), 3 × 7 × 3; pivot all'anca; sopra il pivot solo il nucleo del giunto, dentro il bacino; lato sinistro, il destro a specchio. |
| `base_torso.voxt` | Modello base: busto (torso) a strati, vita 6 × 1 × 4, addome 8 × 2 × 5, petto 10 × 5 × 5 a spalle squadrate, più largo della testa, e collo 4 × 1 × 4; pivot alla vita. |
| `base_upper_arm.voxt` | Modello base: braccio (upper_arm), 3 × 6 × 3, al lato del petto con la cima in piano con lui; pivot alla spalla, 2 strati sotto la cima; lato sinistro, il destro a specchio. |
| `mod_avambraccio_bende.voxt` | Variante di avambraccio: due giri di benda alti 1; nodo figlio di forearm, pivot al gomito. |
| `mod_bocca_chiusa.voxt` | Modulo bocca: labbro 6 × 1 con gli angoli in su e la fessura scura sotto; pivot al centro in x, base, dietro. |
| `mod_bocca_ghigno.voxt` | Modulo bocca: ghigno 6 × 3, aperta coi denti in alto e gli angoli che salgono. |
| `mod_bocca_lingua.voxt` | Modulo bocca: aperta con la lingua rossa larga 2 che esce di 3 e pende. |
| `mod_bocca_mento.voxt` | Modulo bocca: mento a blocco 4 × 2 che sporge di 2. |
| `mod_bocca_zanne_giu.voxt` | Modulo bocca: labbro 6 × 1 e due zanne 1 × 2 che scendono agli angoli, lunghe 3, sotto il mento (vampiri, bestie); pivot alla base del labbro. |
| `mod_bocca_zanne_su.voxt` | Modulo bocca: mascella 6 × 1 che sporge di 2 e due zanne 1 × 3 che salgono agli angoli (goblin, orchi). |
| `mod_braccio_cinghie.voxt` | Variante di braccio: due cinghie di cuoio alte 1 sul braccio; nodo figlio di upper_arm, pivot alla spalla. |
| `mod_busto_cinghia.voxt` | Variante di busto: cinghia a tracolla larga 2, dalla spalla sinistra all'anca destra, davanti e dietro; nodo figlio di torso, pivot alla vita. |
| `mod_busto_fasce.voxt` | Variante di busto: fascia alta 2 sul petto basso e collare attorno al collo; nodo figlio di torso, pivot alla vita. |
| `mod_coscia_braghe.voxt` | Variante di coscia: braghe di stoffa bruna che coprono la coscia per 5 strati, fino sopra il ginocchio; nodo figlio di thigh, pivot all'anca. |
| `mod_coscia_fascia.voxt` | Variante di coscia: fascia scura alta 3 in cima alla coscia; nodo figlio di thigh, pivot all'anca. |
| `mod_naso_croce.voxt` | Modulo naso: a croce, 4 × 3, il centro sporge di 2. |
| `mod_naso_piccolo.voxt` | Modulo naso: piccolo, base 4 × 1 e punta 2 × 2 che sporge di 2; pivot al centro in x, base, dietro. |
| `mod_naso_suino.voxt` | Modulo naso: grugno 4 × 2 che sporge di 2, con due narici scure. |
| `mod_naso_uncino.voxt` | Modulo naso: a uncino, 2 × 4, piega in giù e sporge di 3 (goblin). |
| `mod_occhio_chiaro.voxt` | Modulo occhio (socket occhio): 2 × 2 × 1, chiaro, a quadratini, sporge di 1 dalla faccia; sinistro, il destro a specchio; pivot al centro in x, base, dietro. |
| `mod_occhio_giallo.voxt` | Modulo occhio (socket occhio): 2 × 2 × 1, giallo luminoso, sporge di 1 dalla faccia; sinistro, il destro a specchio; pivot al centro in x, base, dietro. |
| `mod_occhio_orbita.voxt` | Modulo occhio: orbita scura 2 × 2 con la pupilla arancio luminosa verso il naso; sinistro, il destro a specchio. |
| `mod_occhio_verde.voxt` | Modulo occhio (socket occhio): 2 × 2 × 1, verde luminoso, sporge di 1 dalla faccia; sinistro, il destro a specchio; pivot al centro in x, base, dietro. |
| `mod_orecchio_lungo.voxt` | Modulo orecchio: lungo, spesso 3, esce di 7, sale di 6 e va indietro di 2 (elfi). |
| `mod_orecchio_punta.voxt` | Modulo orecchio: a punta, larga 6 all'attacco, spessa 3 (2 in punta), esce di 8 e sale di 6, interno in cavità (goblin); sinistro, il destro a specchio; pivot al lato interno, base, centro in z. |
| `mod_orecchio_tondo.voxt` | Modulo orecchio: tondo a blocco 2 × 4 × 4 con la cavità (bestie). |
| `mod_orecchio_umano.voxt` | Modulo orecchio: umano, 2 × 4 × 3, il bordo attorno alla cavità. |
| `mod_stinco_bende.voxt` | Variante di gamba: due giri di benda scura alti 1 sullo stinco; nodo figlio di shin, pivot al ginocchio. |
| `mod_testa_cresta.voxt` | Forma di testa: cranio con l'arcata che sporge di 1, la cima smussata, una cresta 2 × 2 e le tempie a blocco (bestie, orchi); sostituisce head. |
| `mod_testa_guance.voxt` | Forma di testa: il cubo 8 × 8 × 8 con le guance, due blocchi 1 × 2 × 2 ai lati in basso; sostituisce head; pivot alla base del collo. |
| `mod_testa_muso.voxt` | Forma di testa: il cubo con il muso, una mascella 6 × 3 che sporge di 2 e due nocche ai lati (goblin, orchi, bestie); sostituisce head. |

## Archivio (`gioco/asset/voxel/archivio/`)

Messi da parte con la 0.6, non in uso e non letti dalla verifica: il modello base e i moduli a 1/32 m
della 0.5 (`base_*`, `mod_*`), il Goblin (`goblin_gamba`, `goblin_braccio`, `goblin_corpo`, `goblin_testa`,
`goblin_lama`) e il Goblin Veterano (`goblin_veteran_corpo`, `goblin_veteran_testa`,
`goblin_veteran_spallaccio`, `goblin_veteran_ascia`) della 0.1. I loro montaggi sono in
`prova/montaggi/archivio/`, i generatori in `prova/archivio/`.
