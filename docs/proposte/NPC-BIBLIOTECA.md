# Scheda — Kuroba, la bibliotecaria

> **Proposta del Character designer, 18/12/2026, card SNZ-309, da approvare** (`NPC-CITTA.md`, NC-1, NC-3, NC-7).
> Tengu nella forma Karasu (il corvo), taglia media, come nella scheda della razza
> (`docs/proposte/PERSONAGGI-TENGU.md`, sul ramo dei personaggi). Davanti **−z**, sinistro **−x**; misure in voxel a
> 1/16 m.

## 1. Chi è e che ruolo ha nel gioco

**Kuroba** («piuma nera») è arrivata in città dietro a un libro: lo cercava da anni, l'ha trovato qui, e non se n'è
più andata. Ora la biblioteca è sua: tomi, rotoli, mappe dei piani disegnate da chi è tornato, e i bastoni di chi
la magia la fa davvero.

- **Che cosa fa**: dopo la MVP **vende bastoni e tomi**, «il fabbro dei maghi» (DIR-02), per la classe del mago e
  dell'evocatore (PA-31); **compra** i libri e le pergamene che si trovano nel dungeon. Presta, a chi glielo chiede,
  i libri che raccontano la montagna.
- **Dove si incontra**: di giorno fra gli scaffali della biblioteca; di notte sulla terrazza più alta, sotto
  l'altare, a guardare le stelle.
- **Che cosa deve far capire**: che la montagna ha una storia, e che il dungeon si può studiare.
- **Carattere**: precisa, a bassa voce, gentile e un po' severa; fa mille domande su ciò che si è visto laggiù e
  annota tutto. Si emoziona per un frammento di pergamena più che per un forziere.

## 2. La sagoma

**Ali nere chiuse a «V» rovesciata sulla schiena, un becco nero a uncino con gli occhiali tondi, un piccolo copricapo
sulla fronte, una pila di tomi sul braccio sinistro e un bastone a uncino più alto di lei nella destra.**

| Prova | Che cosa deve dire |
|---|---|
| Di fronte, a un colore | il becco che sporge, le punte delle ali dietro le spalle, la linea dritta del bastone che supera la testa, la pila di tomi a sinistra |
| Di spalle | le due ali chiuse dalle scapole a metà coscia |
| Di fianco | il becco davanti, le ali dietro come un mantello rigido, la veste lunga |
| Accanto a Kawata | Kawata: becco piatto e chiaro, guscio, basso. Kuroba: becco scuro a uncino, ali, alta sulle geta |
| Accanto a Yomogi | tutte e due col bastone; Yomogi è bassa col cappello largo, Kuroba alta con le ali |

## 3. Le proporzioni in voxel

**Taglia media** sulle geta a dente alto: il corpo base alzato di 2; **38** alla cima della testa, 1,78 m in scena.

| Punto | Pivot (x, y, z) |
|---|---|
| `pelvis` | (0, 19, 0) |
| `torso` | (0, 21, 0) |
| `head` | (0, 30, 0) |
| spalle · gomiti · polsi | (±6,5, 27,5, 0) · (±6,5, 24, 0) · (±6,5, 19, 0) |
| anche · ginocchia · caviglie | (±2,5, 19, 0) · (±2,5, 12, 0) · (±2,5, 4, 0) |
| ali (`wing_l`, `wing_r`), figlie del busto | (±2, 27, +2,5) |
| attrezzo (il bastone), figlio della mano destra | (6,5, 15, 0) |

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Testa | 8 × 8 × 8 | da 30 a 38, coperta di piume corte |
| Becco | 4 × 3 × 4 a uncino | sul viso, la punta piega in giù di 1: al posto di naso e bocca |
| Occhi | 2 × 2 × 1 | orbita scura e pupilla accesa, lo sguardo del rapace |
| Occhiali | due anelli 3 × 3 × 1, aperti al centro, e un ponte 1 × 1 × 1 | sulla radice del becco, davanti agli occhi |
| Copricapo | 3 × 3 × 3 | sulla fronte, nero, legato con un cordino |
| Pompon | quattro, 2 × 2 × 1 | in colonna sul petto, sulla stola: il colore di riconoscimento |
| Petto · vita · bacino | 10 × 5 × 5 · 6 × 1 × 4 · 10 × 2 × 4 | come il base |
| Veste lunga | guscio di 1, dal petto a metà stinco | aperta davanti di 2 sopra la cintura, una stola sulle spalle 12 × 2 × 6 |
| Ali, chiuse | copritrici 2 × 4 × 5, remiganti 2 × 9 × 4 a scalini | all'indietro di 15° e in fuori di 5°, le punte a 16 da terra |
| Braccia · mani | 3 × 6 × 3 · 4 × 3 × 4 | maniche larghe 5 × 4 × 5 sugli avambracci; le mani coperte di piume corte, come la testa |
| Geta | 3 × 2 × 5 | due denti di legno sotto ogni piede |
| Tomi | tre: 6 × 2 × 4, 5 × 2 × 4, 6 × 1 × 4 | in pila sull'avambraccio sinistro piegato, sfalsati di 1 |
| Bastone a uncino | 1 × 34 × 1, con l'uncino 3 × 2 × 1 in cima | serve a tirare giù i libri dagli scaffali alti: la cima a 40 |

## 4. La tavolozza

Il colore di riconoscimento è **l'oro dei pompon**; il resto è nero, chiaro e grigio-azzurro.

| Parte | Colori | Nella tavolozza |
|---|---|---|
| Piume (testa, ali, mani) | #3a3b45 · #2a2b33 · #25252e · #1b1c22 | `hair_black` |
| Punte delle remiganti | #1b1c22 | `hair_black`, il più scuro |
| Becco, punta | #1b1c22 · #3a3b45 | `hair_black` |
| Copricapo | #1b1c22 | `hair_black` |
| Occhi: orbita e pupilla accesa | #1b1c22 · #e8a44a | `hair_black` · città, vetro acceso 1 |
| Occhiali | #939aa5 · #757b87 | città, ferro chiaro 3 · 2 |
| Pompon | #d5b55c · #c19d45 | `cloth_ochre` |
| Veste | #ebdcc1 · #ddcbad · #cdb99a · #b09a7d | `cloth_linen` |
| Stola, maniche | #567b84 · #466a74 · #3a5a64 | `cloth_blue` |
| Geta | #8a5c39 · #664229 | campo base, legno 2 · 1 |
| Tomi: dorsi | #6b2f2c · #2f5149 · #34426b | casa, libri 1 · 2 · 3 |
| Tomi: pagine | #ece2c2 · #d8cba6 | casa, cera |
| Bastone | #9f6e45 · #8a5c39 · #664229 | campo base, legno |
| Uncino | #757b87 · #5b606b | città, ferro chiaro 2 · 1 |

## 5. Le espressioni

Il becco non sorride: l'espressione sta negli occhi, nelle piume della testa e nelle ali.

| Espressione | Viso | Corpo |
|---|---|---|
| `neutral` | occhi aperti, pupilla al centro | ali chiuse |
| `happy` | occhi a mezzaluna | le ali si scostano di 5° e tornano, come un fremito |
| `surprised` | occhi tondi e grandi | le ali si aprono di 15° e restano |
| `suspicious` | un occhio stretto, la testa di lato di 15° | |
| `determined` | occhi stretti | le ali strette al corpo |
| `asleep` | occhi chiusi | la testa china, il becco sul petto |

## 6. Le pose e le animazioni

| Animazione | Durata | Che cosa si muove |
|---|---|---|
| **fermo** | 2,8 s in ciclo | il busto respira di 1; la testa scatta di 10° a destra e a sinistra, ferma fra uno scatto e l'altro, come gli uccelli; il bastone piantato; i tomi sul braccio sinistro |
| **parla** | 2,2 s in ciclo | il bastone si appoggia alla spalla destra (spalla destra −20°, gomito −80°); la mano sinistra alza i tomi verso chi parla (spalla sinistra −40°) e l'indice destro batte due volte sul tomo di sopra; la testa si inclina di 15° |
| **lavora** | 3,6 s in ciclo | sistema un libro in alto: il braccio destro alza il bastone a uncino sopra la testa (spalla −160°), tira giù un tomo (l'uncino scende di 30°), poi il braccio sinistro posa in alto il tomo di sopra della pila (spalla sinistra −150°); le ali si aprono di 10° per l'equilibrio e si richiudono |
| **cammina** | 0,7 s in ciclo | quella del corpo base, a passi corti per le geta; le ali non si muovono |

Le ali hanno la loro animazione di riposo (respirano con il busto, ±2°), come nella scheda dei Tengu.

## 7. In città: giorno e notte

- **Giorno**: fra gli scaffali della biblioteca, fa **lavora**; quando un giocatore si avvicina fa **parla**.
- **Notte**: sulla terrazza più alta, sotto l'altare, accanto all'astrolabio, in piedi e ferma col becco al cielo
  (la testa su di 30°); a notte fonda torna in biblioteca e dorme seduta al suo tavolo (`asleep`). Se l'ordalia
  invade la terrazza (PA-40), quella notte resta in biblioteca (NC-7).

## 8. Che cosa offre

Dopo la MVP, quando c'è la classe del mago (PA-31): **bastoni e tomi**, cioè le armi del mago e dell'evocatore; i
tomi rari solo con la reputazione. Compra libri e pergamene del dungeon. Nella MVP la biblioteca non c'è (PA-42).

## 9. Come parla

A voce bassa, frasi esatte, molte domande; dice «interessante» quando è contenta.

- «Hai visto delle scritte sulle pareti del sesto piano? Descrivimele. Tutte.»
- «Questo bastone è di frassino della parete nord. Non lo vendo a chi urla in biblioteca.»
- «Interessante. Lo annoto. Ora vai, prima che mi venga un'altra domanda.»
