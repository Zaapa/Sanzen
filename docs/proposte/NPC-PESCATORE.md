# Scheda — Kawata, il pescatore

> **Proposta del Character designer, 18/12/2026, card SNZ-309, da approvare** (`NPC-CITTA.md`, NC-1, NC-3, NC-4).
> Kappa, taglia bassa, come nella scheda della razza (`docs/proposte/PERSONAGGI-KAPPA.md`, sul ramo dei personaggi).
> Davanti **−z**, sinistro **−x**; misure in voxel a 1/16 m.

## 1. Chi è e che ruolo ha nel gioco

**Kawata** («la riva del fiume») vive dove la cascata della montagna cade in fondo alla città. Pesca da sempre, non
ha fretta di niente, e dice che il pesce si prende aspettando, come tutto il resto.

- **Che cosa fa**: dopo la MVP vende l'**attrezzatura da pesca** (canne, esche, nasse: SNZ-139) e il pesce del
  giorno; **compra** il pesce dei giocatori e le creature d'acqua del dungeon. Quando ci sarà il job del pescatore
  (PA-32) è il suo maestro, e insegna a usare il laghetto dell'hub.
- **Dove si incontra**: di giorno al suo banco del pesce, sulla piazza della locanda; di notte sul pontile in fondo
  alla parete, con la lanterna.
- **Che cosa deve far capire**: che la città non è solo dungeon. C'è l'acqua, c'è il tempo lento, c'è da mangiare.
- **Carattere**: placido, gentile, filosofo da pontile; ride gorgogliando; ama i cetrioli più di ogni moneta e li
  accetta come pagamento, se nessuno guarda.

## 2. La sagoma

**Basso, un grande guscio tondo dietro, una frangia a scodella attorno al piatto d'acqua in cima alla testa, il becco
chiaro e una canna da pesca più lunga di lui, appoggiata in diagonale sulla spalla.**

| Prova | Che cosa deve dire |
|---|---|
| Di fronte, a un colore | la testa con la frangia piatta, il becco, il bordo del guscio che spunta ai lati, la linea della canna che sale in diagonale sopra la spalla destra |
| Di spalle | un ovale (il guscio) con la testa sopra e la nassa al fianco |
| Di fianco | il guscio dietro e il becco davanti: una «C», con la canna |
| Accanto a Marugoro | tutti e due bassi; Marugoro ha la pancia davanti e la coda, Kawata il guscio dietro e niente coda |

## 3. Le proporzioni in voxel

**Taglia bassa**: 31 alla cima della testa, **33** col piatto e la frangia; 1,55 m in scena.

| Punto | Pivot (x, y, z) |
|---|---|
| `pelvis` | (0, 13, 0) |
| `torso` | (0, 15, 0) |
| `head` | (0, 23, 0) |
| spalle · gomiti · polsi | (±5,5, 20, 0) · (±5,5, 17, 0) · (±5,5, 13, 0) |
| anche · ginocchia · caviglie | (±2,5, 13, 0) · (±2,5, 8, 0) · (±2,5, 2, 0) |
| becco di sotto (`beak_jaw`), figlio della testa | (0, 25, −4) |
| attrezzo (la canna), figlio della mano destra | (5,5, 10, 0) |

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Testa | 8 × 8 × 8 | da 23 a 31 |
| Becco | di sopra 4 × 2 × 3, di sotto 4 × 1 × 2 | sul viso, al posto della bocca; due narici scure in cima; il pezzo di sotto si apre quando parla |
| Occhi | 2 × 2 × 1 | tondi e chiari, la pupilla scura al centro-basso |
| Frangia | 10 × 3 × 10 | un anello di capelli a scodella attorno alla cima |
| Piatto | 6 × 1 × 6, l'acqua 4 × 4 al centro | dentro la frangia: brilla piano |
| Petto · addome | 8 × 4 × 5 · 8 × 3 × 5 | spalle strette; il piastrone sul davanti, nella texture |
| Guscio | 12 × 9 × 4, a scalini (10 sopra e sotto) | dietro, dalla vita a 1 sotto il collo, con un bordo di 1 che gira ai fianchi |
| Braccia · mani | 3 × 5 × 3 · 5 × 3 × 4 | mani palmate, la membrana più chiara |
| Cosce · stinchi · piedi | 3 × 5 × 3 · 3 × 6 × 3 · 4 × 2 × 6 | lo stinco scende fino alla caviglia, a 2, e chiude il voxel che il piede basso (2 invece di 3) lascia; piedi palmati, piatti e lunghi |
| Gonnellino di corda | 10 × 3 × 6 | in vita, a frange |
| Nassa | 3 × 4 × 3 | al fianco sinistro, appesa alla cintura (la schiena è del guscio) |
| Cetriolo | 1 × 1 × 3 | infilato nella cintura, a destra |
| Canna da pesca | 1 × 1 × 40, coi nodi ogni 8 | sulla spalla destra, inclinata di 50°: la punta a 38 da terra, dietro di lui; la lenza 1 × 6 pende dalla punta |

## 4. La tavolozza

Il colore di riconoscimento è **l'acqua del piatto**, azzurra e accesa piano. La pelle è un verde spento che tira
all'azzurro, il guscio bruno.

| Parte | Colori | Nella tavolozza |
|---|---|---|
| Pelle | #698e7e · #577c6d · #486a5e · #3b584f | città, tegole verdi 5 · 4 · 3 · 2 (NC-4) |
| Membrana di mani e piedi | #698e7e | città, tegole verdi 5 |
| Guscio | #8a5c39 · #664229 · #5a4436 · #4a362b | `cloth_brown` |
| Bordo delle piastre del guscio | #4a362b | `cloth_brown`, il più scuro |
| Piastrone | #bba67f · #a68f69 · #8f7a58 | casa, tela |
| Becco | #dba55c · #c4853f · #664229 | casa, pane 3 · 2 · campo base, legno 1 (la punta) |
| Narici, pupille | #1b1c22 | `hair_black` |
| Occhi | #faf6ee · #ece7dc | campo base, fiori bianchi 4 · 3 (non i grigi «tinta», che il gioco ricolora nei vestiti) |
| Frangia | #715542 · #604737 · #4f3a2e | `hair_brown` |
| Bordo del piatto | #d6d0c6 · #b9b3ac | `hair_grey` |
| Acqua del piatto, accesa piano | #8fd9cf · #3f9aa6 | città, vortice 4 · 3 |
| Gonnellino, nassa | #bba67f · #a68f69 · #8f7a58 | casa, tela |
| Cetriolo | #678550 · #527042 | `cloth_green` |
| Canna | #c39362 · #b18051 · #8a5c39 | campo base, legno 5 · 4 · 2 (i nodi) |
| Lenza | #bfb5a7 | città, pietra chiara 5 |

## 5. Le espressioni

Il becco non ride: ride il becco di sotto, che si apre, e gli occhi.

| Espressione | Viso | Quando |
|---|---|---|
| `neutral` | occhi a metà, becco chiuso | quasi sempre |
| `happy` | occhi chiusi a mezzaluna, il becco di sotto aperto di 1 | un pesce, un cetriolo, una chiacchiera |
| `surprised` | occhi tondi, becco aperto di 2 | qualcosa abbocca |
| `sad` | occhi giù; il piatto si scurisce (l'acqua passa al tono #3f9aa6 solo) | il pesce è scappato |
| `tired` | occhi chiusi a metà | l'alba, dopo una notte sul pontile |
| `asleep` | occhi chiusi, la testa sul petto | quando si addormenta con la canna in mano |

## 6. Le pose e le animazioni

| Animazione | Durata | Che cosa si muove |
|---|---|---|
| **fermo** | 3,0 s in ciclo | la canna sulla spalla; il busto respira di 1; ogni tanto la mano sinistra prende il cetriolo dalla cintura, lo guarda e lo rimette (spalla sinistra −60°); la testa ondeggia di 4° |
| **parla** | 2,4 s in ciclo | pianta la canna dritta accanto a sé (il braccio destro scende, la canna verticale); la mano sinistra si posa sul piastrone e batte piano due volte; il becco di sotto si apre e si chiude (0 → 15° intorno al suo pivot) a ritmo con le parole; la testa annuisce di 5° |
| **lavora** | 4,0 s in ciclo | pesca: la canna va dalla spalla in avanti (spalla destra da −30° a −80°, 0,4 s), la lenza parte; poi ferma, la canna a 30° sopra l'orizzontale, la punta che vibra di 2° ogni secondo; alla fine tira (spalla −120°, 0,3 s) e torna alla posa di partenza |
| **cammina** | 0,7 s in ciclo | quella delle razze basse, a passi corti; i piedi palmati battono piatti; il guscio non si muove |

## 7. In città: giorno e notte

- **Giorno**: al suo banco del pesce sulla piazza della locanda, fa **fermo**; quando un giocatore si avvicina fa
  **parla**.
- **Notte**: sul pontile in fondo alla parete, dove cade la cascata, seduto sul bordo con le gambe giù (anche −90°,
  ginocchia +90°), una lanterna accanto, fa **lavora**. A notte fonda si addormenta così (`asleep`), con la canna in
  mano.

## 8. Che cosa offre

Dopo la MVP (PA-32, SNZ-139): canne, esche e nasse; il pesce del giorno; compra pesce e creature d'acqua del dungeon;
è il maestro del job del pescatore. Nella MVP il pescatore non c'è (PA-42).

## 9. Come parla

Lento, con le pause, frasi corte come un'onda; chiama tutti «amico dell'acqua».

- «Amico dell'acqua… il pesce non ha fretta. Perché dovresti averla tu?»
- «Questa canna la vendo. Quella sulla mia spalla no: mi conosce.»
- «Un cetriolo? Per me? Prendi pure due esche. Tre.»
