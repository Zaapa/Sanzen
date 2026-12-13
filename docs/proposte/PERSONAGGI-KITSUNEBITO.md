# Scheda — Kitsunebito

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> K-1 … K-7 di §9 sono decisioni). Prima scheda completa del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3). È il punto di partenza del voxel artist: misure in voxel da 1/16 m,
> ossa e socket dello scheletro comune (`docs/STILE-VOXEL.md` §9-§10). Dove la guida o
> `docs/ARCHITETTURA.md` §7.4 dicono altro, valgono loro. I numeri di gioco (il passivo) sono del game
> designer. Le decisioni sono numerate **K-1 … K-7** (§9).

> **Corretta il 13/12/2026** dalle decisioni approvate dell'architetto (`PERSONAGGI-ARCHITETTURA.md`, PA-R1 …
> PA-R10): orecchie e coda stanno nel modello del corpo della razza, su ossa loro (PA-R3, PA-R8); niente scala
> nelle animazioni (PA-R10); le misure si rileggono nelle convenzioni del `.bbmodel` (PA-R9).

## 1. Chi sono

La **gente-volpe** dei boschi di bambù e dei santuari di confine. *Bito* vuol dire «persona»: sono volpi
spirito che hanno scelto un corpo quasi umano per vivere fra la gente, e ne hanno tenuto **orecchie,
coda e occhi**.

- **Carattere**: beffardi, curiosi, golosi di segreti; ma **un patto con una volpe non si rompe**. In città
  li si chiama per fare da testimoni agli accordi.
- **Nel dungeon** sentono l'odore della paura e vedono le orme che gli altri non vedono: da qui il passivo,
  **vedono tracce e trappole nascoste**.
- **Le code**: per il folklore una volpe mette una coda in più col tempo e la saggezza. Da noi le code
  crescono **col livello** (§4.3): una progressione che si vede e che la morte non toglie, perché il
  livello resta.
- **Il fuoco di volpe** (*kitsunebi*): una fiammella che fluttua accanto alla mano. Qui è solo
  un'emote e una luce d'atmosfera, non un'abilità: le abilità sono della classe.

Stanno bene (senza alcun bonus) con Shinobi, Onmyoji, Miko e Arciere, e coi job di Maestro del tè e
Alchimista.

## 2. La sagoma in una riga

**Il corpo del base, due orecchie a triangolo che salgono dalla cima della testa e una coda grossa che
sale dietro con la punta chiara.** Di spalle si legge prima la coda, poi le orecchie.

| Prova | Che cosa deve dire |
|---|---|
| Sagoma di fronte, a un colore | i due triangoli sopra il cubo della testa |
| Sagoma di spalle, a un colore | la coda a fiamma che sale dal bacino e supera le scapole |
| Sagoma di fianco | la coda curva a «S» dietro, le orecchie un po' inclinate in avanti |
| Accanto a un **Nekomata** | Nekomata: code **sottili e lunghe**, orecchie corte. Kitsunebito: coda **grossa a fiamma**, orecchie alte |
| Accanto a un **Tanuki** | Tanuki: basso, coda **ad anelli scuri**, orecchie tonde. Kitsunebito: taglia media, coda **a punta chiara**, orecchie a punta |

## 3. Proporzioni

Taglia **media**: il corpo è **il modello base così com'è** (36 di altezza, STILE-VOXEL §9.2). Non si
scala nessun segmento. Con le orecchie l'altezza arriva a **41**.

### 3.1 Testa e viso

| Parte | Modulo | Misura | Note |
|---|---|---|---|
| Testa | `base_head` | 8 × 8 × 8 | il cubo neutro: la volpe sta nelle orecchie, non nel muso (K-1) |
| Occhi | `mod_occhio_volpe` (nuovo) | 2 × 2 × 1 | iride ambra `E`/`F` emissiva, con il voxel interno-alto `k`: lo sguardo a mandorla |
| Naso | `mod_naso_piccolo` | 4 × 2 × 2 | la punta (1 voxel al centro, in alto) in `k`: un nasino da volpe |
| Bocca | `mod_bocca_chiusa` | 6 × 4 al più | gli angoli in su: il sorriso furbo è l'espressione di riposo |
| Segni | `mod_segni_volpe` (nuovo, facoltativo) | due righe 1 × 2 sotto gli occhi | rosso volpe; si sceglie alla creazione (K-4) |

### 3.2 Le orecchie: `mod_orecchio_volpe` (nuovo)

- **Misura**: 3 largo × 5 alto × 2 profondo, a scalini: righe da 3, 3, 2, 2, 1 (si stringe verso la
  punta).
- **Dove**: sulla **cima** della testa, non sul fianco. Serve un socket nuovo, `orecchio_alto_sx` /
  `orecchio_alto_dx` sull'osso `head` a **(±2,5, 8, 0)**; il destro è lo specchio del sinistro.
- **Inclinazione di riposo**: 10° in fuori e 10° in avanti (cubi ruotati, li ammette Blockbench).
- **Colori**: fuori il pelo (§5); la faccia davanti, una colonna 1 × 3 al centro, in chiaro; la **punta**
  (le due righe in alto) scura `k`.
- **Pivot alla base**, così le orecchie ruotano e fanno le espressioni (§6).
- **Copricapi**: un cappello o un elmo su un Kitsunebito **lascia fuori le orecchie** (due fori, o la
  variante «sopra le orecchie»). **[da decidere: architetto e voxel artist]** come gli oggetti da testa
  sanno della razza (K-5).

### 3.3 La coda: osso `tail_1` (nuovo, figlio di `pelvis`)

STILE-VOXEL §10.4 lo permette: «una specie con ossa in più (coda, ali) le aggiunge come figlie».

- **Pivot**: dietro al bacino, **(0, 1, −2)** dal pivot del `pelvis`.
- **Forma**, tre blocchi che si allargano e poi si chiudono, come una fiamma:

  | Pezzo | Misura (l × a × p) | Note |
  |---|---|---|
  | radice | 3 × 3 × 4 | esce dal bacino |
  | corpo | 5 × 5 × 6 | la parte grossa |
  | punta | 4 × 4 × 3 | **chiara**, sempre (§5) |

- **Lunghezza** 13, alzata di **35°** in su all'indietro e piegata di 10° verso destra: la punta arriva
  all'altezza delle scapole (≈ 27) e non copre la testa vista da dietro nella camera sopra la spalla.
- **Le animazioni comuni non la toccano**: ha la sua animazione di riposo (§7) che gira sopra le altre.

### 3.4 Più code col livello

| Code | Quando | Disposizione |
|---|---|---|
| 1 | dalla creazione | al centro, piegata a destra |
| 2 | alla scelta della sottoclasse (il sanzen, liv. 10) | a ventaglio, ±20° |
| 3 | a un livello alto (proposta 30, game designer) | ventaglio a ±30° e una al centro |

**Cinque ossa** sullo stesso pivot (PA-R10): `tail_1` al centro, `tail_2_l` / `tail_2_r` a ±20°, `tail_3_l` /
`tail_3_r` a ±30°. Con una coda si vede `tail_1`; con due, `tail_2_*`; con tre, `tail_1` e `tail_3_*`. Le altre sono nascoste. **Al massimo 3**
(non le nove del folklore) per tenere leggibile la sagoma e la camera (K-3). Solo aspetto, nessun bonus.

## 4. Il corpo e il vestito di base

- **Corpo**: il base, con la **pelle** a scelta fra le tinte `skin_*` di `gioco/dati/tinte.json`.
- **Vestito di base** (quello che resta dopo la morte): kimono corto a maniche strette sopra le braghe,
  fascia in vita con il nodo **dietro, sotto la coda**, così non la copre. Usa i moduli esistenti
  `mod_busto_fasce`, `mod_coscia_braghe`, `mod_stinco_bende` con le tinte `cloth_*`.
- **Piedi**: quelli del base (sandali di paglia dipinti nella texture).
- Il **segno del job** (PERSONAGGI §5.1) si aggiunge sopra come per tutte le razze.

## 5. Tavolozza

Un solo colore saturo di riconoscimento (STILE-VOXEL §6): **l'arancio volpe** del pelo.

| Parte | Colore | Da dove |
|---|---|---|
| Pelo (orecchie, coda) | **segue la tinta dei capelli** scelta alla creazione | `hair_*` in `tinte.json`: nessun dato nuovo (K-2) |
| Punta della coda, interno delle orecchie | chiaro caldo #ebdcc1 · #ddcbad | i toni di `cloth_linen` |
| Punta delle orecchie | quasi nero `k` #3d303c | tavolozza comune |
| Occhi | ambra `E` #f1c669 · `F` #e6b25a, emissivi | tavolozza comune |
| Segni del viso | rosso #a33b48 · #832839 | i toni di `cloth_red` |

Le quattro **volpi** che si ottengono con le tinte che ci sono già:

| Volpe | Tinta del pelo | Nota |
|---|---|---|
| **Rossa** *(predefinita)* | `hair_chestnut` | quella che si vede per prima alla creazione |
| **Argentata** | `hair_grey` | |
| **Nera** | `hair_black` | la punta chiara della coda risalta di più |
| **Dorata** | `hair_blond` | |

Grana: come la pelle, macchie di 2 × 2 × 2 voxel (STILE-VOXEL §4.2). Sul pelo della coda le macchie
**seguono la lunghezza** (strisce di 2 × 2 × 3) per suggerire le ciocche, senza righe dipinte.

## 6. Espressioni

In terza persona il viso si vede poco: **le orecchie e la coda fanno metà dell'espressione** e si leggono
di spalle.

| Espressione | Occhi e bocca | Orecchie | Coda |
|---|---|---|---|
| **Riposo** (furba) | occhi normali, bocca chiusa agli angoli in su | inclinate in avanti di 10° | ondeggia piano |
| **Attenta** | occhi aperti | dritte, 0° | ferma, alta |
| **Felice** | occhi a mezzaluna (riga bassa `k`) | in fuori di 20° | ondeggia veloce |
| **Arrabbiata** | sopracciglio scuro sopra l'occhio, bocca a zanne in giù | **piatte all'indietro**, −60° | rigida, dritta |
| **Spaventata** | occhi grandi, bocca aperta | indietro di −40° | bassa e **rigida**, la punta che trema (niente scala, PA-R10) |
| **Ferita / triste** | occhi socchiusi | basse ai lati, 45° in fuori | bassa, tocca quasi terra |
| **Curiosa** | un occhio più aperto | una dritta e una piegata di 30° | punta che si muove |

Gli occhi diversi sono texture del modulo occhio; le orecchie e la coda sono **rotazioni**, nessun
modello in più.

## 7. Pose

Le pose di prova del base (STILE-VOXEL §9.4) valgono anche qui; in più, per il voxel artist:

1. **Riposo**: peso su una gamba, coda che ondeggia di ±8° in 2 s, ogni tanto un'orecchia che scatta.
2. **Corsa**: coda distesa dietro (alzata 10°), orecchie all'indietro di −30°.
3. **Salto e caduta**: coda che sale in alto all'inizio e scende in fondo, come un contrappeso.
4. **Seduta al campo base**: in ginocchio, la **coda avvolta davanti ai piedi**.
5. **Emote del fuoco di volpe**: una mano aperta all'altezza del petto, la fiammella sopra il palmo
   (particella, non voxel), le orecchie dritte.
6. **Il patto**: inchino con le mani giunte e la coda ferma; per i dialoghi con gli NPC.
7. **Morte**: crollo in avanti, le orecchie che si abbassano per ultime, la coda che si posa.

## 8. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| `mod_orecchio_volpe` | voxel artist | nuovo |
| socket `orecchio_alto_sx` / `_dx` su `head` | voxel artist (e architetto per la regola dei copricapi) | nuovo |
| `mod_occhio_volpe`, `mod_segni_volpe` | voxel artist | nuovi |
| ossa `tail_1`, `tail_2_l/_r`, `tail_3_l/_r` con la coda, nel modello del corpo | voxel artist | nuove, figlie di `pelvis` |
| animazione di riposo della coda e delle orecchie | voxel artist | nuova, sopra le comuni |
| razza `kitsunebito` in `gioco/dati/razze.json` | developer / game designer | nuova voce |
| passivo «vede tracce e trappole» | game designer e developer | effetto nuovo |
| testi it/en del nome e della descrizione | chi scrive i testi | nuovi |

## 9. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| K-1 | Viso **umano** con nasino da volpe, niente muso: la volpe sta in orecchie, coda e occhi |
| K-2 | Il pelo **segue la tinta dei capelli**: quattro volpi senza dati nuovi |
| K-3 | Le code crescono col livello: **1, 2 al sanzen, 3 a un livello alto**, al massimo 3, solo aspetto |
| K-4 | I segni rossi sotto gli occhi sono **facoltativi** alla creazione (eccezione alla regola «la lingua è l'unico rosso del viso») |
| K-5 | Copricapi: le orecchie restano fuori; serve una regola per gli oggetti da testa (architetto) |
| K-6 | Il fuoco di volpe è **solo un'emote**, non un'abilità |
| K-7 | Nome in inglese: **Kitsunebito** anche in inglese (con «Foxfolk» nel sottotitolo della descrizione) |
