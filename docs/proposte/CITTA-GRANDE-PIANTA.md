# La città grande, su più livelli (SNZ-141): pianta e sezioni

**Revisione 2 (2026-12-14), da approvare**: i lotti-bottega e la crescita verso est. La revisione 1 è stata **approvata dalla
persona il 2026-12-14**, con le risposte proposte alle domande del §9 (sotto, §10 «Decisioni»): quote, percorsi e decisioni restano.

Proposta del Level designer, approvata **prima** del livello: `gioco/livelli/citta/citta.livello` non cambia in questo giro.
La stessa pianta, disegnata, con le sezioni, le botteghe tipo e la tabella delle luci, è `mockups/proposte/citta-grande-pianta.html`
(un file HTML autonomo: SVG in linea, nessuno script).

Coordinate come nel `.livello` (§7.5): x verso est, z verso sud, in metri dall'angolo nord-ovest; «+3» è la quota a cui si cammina.

## 0. Che cosa cambia nella revisione 2

La città avrà molti negozi dei mestieri (taverna e alchimista già, altri da definire), e deve essere facile da allargare, accessibile
e da ricostruire. Le botteghe si rifanno da zero nello stile della città (SNZ-158): quelle di oggi non sono più vincoli.

- **I lotti-bottega** (§11): due misure, **piccola** 14 × 15 m e **grande** 21 × 15 m, sul modulo di 7 m delle case a schiera.
  Ogni lotto è un edificio intero, in una riga di `edifici`: si cambia la bottega cambiando il nome, senza toccare il resto.
- **La piazza dei Mercanti** ha quattro lotti, due per lato: fabbro, alchimista, taverna (grande, coi tavoli fuori), erborista.
  La piazza resta in mezzo (x 16-40) col portale, l'orologio, l'arrivo e l'uscita sud dove sono; il pergolato e l'orto vanno nel
  giardino a sud-ovest.
- **La via del Borgo** ha un lotto libero, B1, al posto della casa c8 della fila nord.
- **Il Borgo d'Oriente** (§14): la città cresce di 36 m verso est, a **168 × 37**, a quota +6 oltre la Rocca, con quattro lotti
  liberi (E1-E4). Ci si arriva senza gradini dalla piazza della Gilda, per un **androne** sotto il Belvedere. È anche la regola per
  crescere ancora. Senza di lui la città resta di 132 m con un solo lotto libero (domanda 1 del §15).
- **Le case a schiera** sono profonde 5,5 m, come i pezzi fatti in SNZ-157: la fila nord è di due moduli schiena a schiena (11 m),
  la fila sud va da z 21 a 26,5 e il vicolo delle Mura guadagna mezzo metro.
- Le luci si ricontano: al più **7** da ogni punto, anche con tutti i lotti aperti (§6).

Non cambiano: le quote, le scalinate S1-S4, le rampe R1-R2 e P1, la Gilda, la fontana, la Rocca, il Belvedere, l'arrivo
**30 · 0 · 32,5** (libero), l'`inizio 30 1 33`, l'`uscita sud 28 1 36 larga 4`, il portale (copia `30 0 1.7`, marcatore
`portale 29 1 3`) e lo spazio dell'orologio (x 33-37, z 21-25).

## 1. Dimensioni e scelta di fondo

- La città passa da **60 × 37** a **168 × 37 m** e cresce **verso est**. La parte di oggi tiene le sue coordinate; cambiano le
  botteghe (§11) e, con loro, i mercanti: `15 1 16 blacksmith` e `44 1 15 herbalist` si spostano nei lotti M1 e M4.
- **Perché solo verso est**: l'uscita sud deve stare sull'ultima fila (`LevelCheck`, z = profondità − 1) e si arriva 4 m dentro
  (`PlaceMap.ArrivalOf`). Con l'arrivo a z 32,5 la profondità resta 37: crescere a nord o a sud sposta l'arrivo.
- Superficie 6 216 m², poco più del campo base (76 × 81 = 6 156). Senza il Borgo d'Oriente, 132 × 37 = 4 884.
- Strati del `.livello`: 22 (la cosa più alta è la torre della Rocca, a +19).

## 2. Le zone e le quote

| Zona | Dove (x · z) | Quota | Che cosa c'è |
|---|---|---|---|
| Città bassa | 1-65 · 1-35 | ±0,00 | La **piazza dei Mercanti** (x 16-40, z 1-35) coi lotti M1-M2 a ovest (x 1-15) e M3-M4 a est (x 41-55), il portale a nord, l'orologio, l'arrivo e l'uscita sud. Il **giardino** col pergolato e l'orto a sud-ovest (x 1-14 · z 29-35). Le mura a est di oggi (x 59) si tolgono: la **via delle Mura** (x 56-65), da cui partono S1 e R1 |
| Borgo delle Case | 66-93 · 1-30, più P1 84-89 · 31-35 | +3,00 | A nord della **via del Borgo** (z 15-20) il lotto **B1** (x 66-79) e due case c8 schiena a schiena (x 80-87 · z 4-14,5), dietro un orto chiuso (x 80-93 · z 1-14). A sud le case chiuse c6, c8, c7 (x 67-87 · z 21-26,5). Il **vicolo delle Mura**, z 26,5-30, largo 4,5, che guarda giù sulla Salita |
| Piazza della Gilda | 94-117 · 1-30, più 108-117 · 31-35 | +6,00 | La **Gilda degli avventurieri** a nord (corpo x 95-110 · z 2-15, porta a sud nel mezzo, x 101,5-104,5); la **fontana** nel mezzo (x 100,5-105,5 · z 21-25, centro 103 · 23,5); a sud-est la bocca dell'**androne** |
| Rocca | 118-130 · 1-24 | +9,00 | La **torre di guardia** chiusa (x 121-128 · z 2-9, colmo a +19), alberi e panche. A est un parapetto che guarda giù sul Borgo d'Oriente |
| Belvedere | 118-130 · 25-35 | +12,00 | **Il punto alto**: un bastione 13 × 11 m col parapetto, che guarda a ovest su tutta la città e a est sul Borgo d'Oriente. Sotto la sua metà sud passa l'androne |
| Borgo d'Oriente | 131-166 · 1-35 | +6,00 | La **piazzetta d'Oriente** (x 131-138) e la **via d'Oriente** (z 15-21, 5 m liberi fra gli sporti) coi lotti **E1**, **E3** a nord ed **E2**, **E4** a sud |

Le case del Borgo e B1 hanno il colmo a +10/+11 e la Gilda a +17: dal Belvedere (occhi a +13,5) si guarda sopra i tetti del Borgo,
la Gilda resta a nord e non copre la vista verso ovest. Le botteghe del Borgo d'Oriente hanno il colmo a +14: dal Belvedere si vedono
i loro tetti, e la via d'Oriente in fondo.

## 3. Scalinate, rampe e androne

| Sigla | Dove (x · z) | Da → a | Larga | Lunga | Pendenza | Piani ai capi |
|---|---|---|---|---|---|---|
| S1 Scalinata Grande | 60-65 · 15-19 | ±0 → +3, sale verso est | 5 m | 6 m | 26,6° (16 alzate di 3/16 m, pedate di 6/16) | piede x 56-59 (4 m), cima nella via del Borgo |
| S2 Scalinata della Gilda | 88-93 · 15-19 | +3 → +6, verso est | 5 m | 6 m | 26,6° | piede x 84-87 (4 m), cima in piazza |
| S3 Scalinata della Rocca | 112-117 · 22-26 | +6 → +9, verso est | 5 m | 6 m | 26,6° | piede x 108-111 (4 m), cima sulla Rocca |
| S4 Scalinata del Belvedere | 124-128 · 19-24 | +9 → +12, verso sud | 5 m | 6 m | 26,6° | piede z 15-18 (4 m), cima sul Belvedere |
| R1 Salita del Borgo | 66-83 · 31-35 | ±0 → +3, verso est | 5 m | 18 m | 1:6, 9,5° | piede x 62-65, cima il pianerottolo P1 (x 84-89, 6 m) |
| R2 Salita della Gilda | 90-107 · 31-35 | +3 → +6, verso est | 5 m | 18 m | 1:6, 9,5° | piede P1, cima x 108-117 |
| **Androne** (nuovo) | 118-130 · 31-35 | +6, piano | 5 m | 13 m | — | coperto: libero fino a +10, il Belvedere sopra (+12); dalla piazza della Gilda alla piazzetta d'Oriente |

- Due vie per ogni quota fino a +6: le scale nel mezzo (S1, S2) e la **strada in salita** lungo le mura a sud (R1, P1, R2), senza
  gradini, che con l'androne porta anche al Borgo d'Oriente. Rocca e Belvedere hanno una scala sola (S3, S4): lì non ci sono lotti.
- Misure del §7.5: scale larghe almeno 2 m (qui 5), al più 40° (qui 26,6°), 2 m piani ai capi (qui 4), 3 m liberi sopra (cielo aperto).
  Corridoi almeno 4 m: il vicolo delle Mura è il più stretto, 4,5 m; l'androne è un corridoio largo 5 e alto 4.
- `muro_ala_rampa` ha una sola altezza (1,2-2 m sul suo piede): lungo R1 e R2 si posa su file di `contenimento`, 0, 1 e 2 celle
  sotto i tre moduli di rampa.

## 4. Sezioni (nell'HTML)

- **A-A**, lungo x a z = 17,5: l'alchimista, la piazza dei Mercanti, la taverna, S1, la via del Borgo +3, S2, la piazza +6, la Rocca +9
  e la via d'Oriente +6; dietro, B1, le case, la Gilda, la torre ed E1-E3.
- **F-F** (nuova), lungo x a z = 33: il giardino, l'arrivo, l'erborista, R1, P1, R2, la piazza +6, l'androne sotto il Belvedere e le
  botteghe E2-E4.
- **B-B**, lungo z a x = 72: la bottega B1 sul +3, la via del Borgo, la casa c6, il vicolo col parapetto e 2 m più giù la Salita del
  Borgo (+1,0 in quel punto).
- **D-D**, lungo z a x = 103: la Gilda sul +6, la fontana (bordo a +6,6, colonna a +8,6), il parapetto e la Salita della Gilda (+5,2).
- **C-C**, lungo z a x = 126: la torre sul +9, la Rocca, S4 che sale da +9 a +12, il Belvedere e, sotto, l'androne a +6.
- **E-E** (nuova), lungo z a x = 146: E1, la via d'Oriente ed E2 sul +6.
- Le botteghe tipo: la pianta della piccola e della grande, e la sezione della piccola lungo l'asse della porta.

## 5. I bordi, il salto e lo scatto (§7.3, §7.5)

- Mura di 1 m su tutto il giro, con la cima almeno 4 m sopra la quota a cui si cammina accanto: +4 nella Città bassa (come oggi),
  +8 lungo il Borgo, +10 lungo la Gilda e il Borgo d'Oriente, +14 a nord della Rocca, +16 attorno al Belvedere.
- Il muro est della revisione 1 (x 131) diventa un ciglio: 3 m sotto la Rocca e 6 sotto il Belvedere, di `contenimento`, col
  parapetto in cima. Il muro est nuovo è a x 167.
- **Parapetto di 1 m** dove si cadrebbe di più di 1 m: i cigli fra le quote (x 66, 94, 118, 131, il ciglio del Belvedere a z 25) e i
  lati delle salite (z 31 sopra R1 e R2). Sopra parapetti, case, botteghe, gilda e mura `LevelGuards` mette lo strato `salto`: non si
  sale sui tetti e non si scavalca un ciglio, né saltando né scattando in volo.
- Ogni ciglio è alto almeno 3 m, più dei 1,05 a cui si sale saltando: da sotto non si sale.
- Uno scatto in volo porta fino a 11,5 m: nessun varco aperto fra due posti calpestabili non collegati a piedi; i cigli sono chiusi.
- Fuori dalle mura, a nord, a sud e a est, crinali e vette (`crinale_a`, `crinale_b`, `vetta_larga`) come al campo base: dal
  Belvedere non si deve vedere il vuoto oltre la mappa.

## 6. Le luci

Contate come al campo base: a 1,5 e a 6 m sopra ogni punto calpestabile, botteghe comprese, ogni mezzo metro, quelle che non sfumano
entro 20 m e le altre fin dove si spengono (lanterna 18 m, luce di bottega 14, `luce_camera` 9). **Il punto peggiore ne ha 7** (al più
8), sia coi lotti liberi chiusi sia con tutti aperti, ciascuno con la sua luce; nessuna luce ha l'ombra. Le luci delle botteghe di oggi
(le tre del fabbro; serra, lampada e camera dell'erborista) se ne vanno con loro.

- **Per bottega**: la piccola una `luce_lampada` a 3,5 m sopra il banco, la grande due; si spengono a 14 m. È un vincolo del lotto:
  una bottega che lo rispetta non cambia il conto.
- **Lanterne** (`lanterna_strada`): della revisione 1 restano 67,5 · 20,8, 62,5 · 30,5, 76 · 30,4, 88,5 · 35,3, 116,5 · 30,4,
  119,5 · 21,5, 124 · 13,5, 119,5 · 35,2, 130,3 · 26; si spostano 67,5 · 14,2 → **67,5 · 15,6** e 85 · 14,2 → **81 · 15,6** (dove
  ora ci sono B1 e le case); nuove 16,4 · 15 e 40,6 · 22 (piazza dei Mercanti), 134 · 3, 141 · 16,4, 153 · 20,6, 166,4 · 16,4
  (Borgo d'Oriente). `torcia` ai lati della porta della Gilda, 100,5 · 16,6 e 105,5 · 16,6; una `luce_camera` nell'androne, 124,5 · 33,5.
- Nessuna lanterna, panca o tavolo nei 4 × 4 m davanti alla porta di una bottega.

## 7. I pezzi e il codice

### Fatti dall'altro team in SNZ-157 (ramo `feat/snz-157`)

| Pezzo | Come sono | Che cosa cambia nella pianta |
|---|---|---|
| `casa_schiera_6`, `_7`, `_8` | Fronte 6, 7, 8 m, **profonde 5,5 m** (non 6), colmo 7,1-7,9 m; scatola intera, origine a metà del fronte | Fila sud z 21-26,5; fila nord due moduli schiena a schiena (11 m); il vicolo largo 4,5 |
| `torre_guardia`, `fontana`, `lanterna_strada` | Come chiesti | — |
| `scalinata_larga`, `muro_ala` | 5 m, sale 3 in 6; il fianco da 1,5 a 4 m | — |
| `rampa_strada`, `muro_ala_rampa` | Il fianco ha **una sola altezza** (da 1,2 a 2 m sul suo piede) | Si posa su file di `contenimento` (§3) |
| `contenimento`, `contenimento_cima`, `parapetto`, `parapetto_lungo`, `parapetto_angolo` | Celle di 1 m; parapetti da 1 e 2 m | — |
| `portone_gilda` (e `_anta`), `bacheca_incarichi`, `insegna_gilda`, `stendardo_gilda` | Come chiesti | — |

### Nuovi

| Pezzo | Chi | Misure |
|---|---|---|
| La bottega piccola e la grande nello stile della città: muri, fronte con la porta e le finestre, tetto | Voxel artist, SNZ-158 | §12 |
| Bancone da 6 e da 9 m (o a moduli da 1,5) | SNZ-158 | Profondo 1 m, alto 1 |
| Insegne: fabbro, alchimista, erborista, taverna, e una vuota per la bottega chiusa | SNZ-158 | 3 × 0,8 m sopra la porta; 0,8 × 0,8 a bandiera; senza scritte |
| La bottega chiusa, per i lotti liberi | SNZ-158 | La piccola, con le imposte e la porta chiuse: non si entra |
| Arredi della taverna e del dehors: tavoli, panche, barili, camino, una tettoia | SNZ-158 | Tavolo 2 × 1 m; 2 m fra un arredo e l'altro (§7.5) |
| `arco_androne`, le due bocche dell'androne | Voxel artist | Vano 5 × 4 m in un muro di `contenimento`, spesso 1 |
| I mercanti nuovi in `mercanti.json`: la taverna e l'alchimista | Altro team | Id e testi |

### Dal codice

SNZ-143, che in `develop` 387fc9f **non c'è ancora** (arriva dall'altro team non prima di venerdì):

- **Le quote all'aperto.** Oggi il §7.5 dice «All'aperto la quota resta una» e `edifici` ha solo `<nome> <x> <z> <gradi>`, senza quota.
  Serve: (a) un edificio messo a una quota (`edifici <nome> <x> <y> <z> <gradi>` o simile), per la Gilda a +6, B1 a +3 ed E1-E4 a
  +6; (b) che `LevelGuards` lasci calpestabile la cima di un terrapieno pieno; (c) che `LevelCheck` provi il bordo alto 4 m a ogni
  quota, non solo a terra; (d) le case chiuse e la torre come copie a quota +3 e +9 vanno già (`copie` ha la y); **(e) nuovo**: un
  passaggio coperto all'aperto, l'androne, con le misure di un corridoio (largo 5, alto 4) e il terrapieno pieno sopra.

Fuori da SNZ-143, per il Developer (proposte di card nella consegna):

- **Davanti al banco.** `TownCheck` e `InteractionCheck` mettono chi compra 2,7 m **a nord** del mercante (`-z`). Nei lotti le porte
  guardano a est, a ovest, a sud e a nord: il «davanti» va preso dal giro dell'edificio in cui sta il marcatore.
- **Il mercante nel blocco.** Il marcatore `mercante` sta nel file della bottega, così si cambia col lotto. Il gioco lo legge già da
  `LevelPlan.Markers` (`InteractionCatalog`); le prove che cercano i mercanti nel luogo vanno guardate.
- **`bottega_fabbro`** resta finché `InteractionCheck` e `LoftCheck` la usano (il soppalco); la città usa i file nuovi (`citta_*`).
- **Le prove con le coordinate della città** (`TownCheck`, `PlacesCheck`): l'arrivo, l'uscita, l'orologio e il punto 30,5 · 12,5
  della piazza non cambiano.

## 8. Lista di collaudo (quando ci sarà il livello)

1. Si arriva dal campo base: a 30 · 32,5 non c'è niente; da lì si vede in fondo il portale, ai lati le botteghe, a destra la taverna
   coi tavoli fuori e la Salita del Borgo che sale.
2. Su per S1, S2, S3 e S4, e per R1-P1-R2 fino all'androne e al Borgo d'Oriente, camminando, correndo e scattando: si sale senza
   fermarsi, nessun gradino trattiene.
3. In ogni bottega aperta: si entra senza gradino, il banco si vede dalla porta, in quattro davanti al banco ci si sta senza
   spingersi, la camera non resta incastrata dietro il banco o negli arredi.
4. Le botteghe chiuse si capiscono chiuse: imposte e porta chiuse, insegna vuota; non ci si entra.
5. Dal Belvedere: si vede tutta la città fino alle mura a ovest e il Borgo d'Oriente a est; oltre le mura crinali e vette, mai il vuoto.
6. Contro ogni parapetto: saltando e scattando in volo non si passa; dal Borgo non si sale sulla Piazza saltando.
7. La fontana: ci si sale sul bordo; la colonna non si scavalca.
8. Di notte: le strade, le scale e l'androne sono illuminati e nessuna zona è buia del tutto; le luci non tremano strane; F11 per i
   numeri, anche nel Borgo d'Oriente.

## 9. Domande alla persona (revisione 1)

1. **La forma della città.** La pianta rispetta l'arrivo a 30 · 32,5, quindi la città è lunga e stretta: 132 × 37 m. Se la si vuole
   più profonda (per esempio 120 × 80, coi quartieri anche a nord), l'uscita sud scende sul nuovo bordo e l'arrivo si sposta di
   altrettanto: la parte di oggi resta com'è, ma vanno aggiornate le prove che hanno le coordinate (`PlacesCheck`, `TownCheck`) e
   ciò che l'altro team fa sul viaggio. *Proposta: tenere 132 × 37 per questa card, e decidere la città profonda dopo averla giocata.*
2. **Cadere giù dai cigli.** I cigli fra le quote sono chiusi da un parapetto, come vogliono le misure del §7.5. Si vuole qualche punto
   aperto da cui saltare giù (senza danno), una scorciatoia in discesa? *Proposta: no per ora, tutti chiusi.*
3. **Le case.** Chiuse, solo facciate: nessuna in cui si entra. *Proposta: sì.*
4. **La Gilda dentro.** Arredata, senza funzione e senza nessuno finché non c'è una card che le dia un incarico o un mercante.
   *Proposta: sì; chi scrive il suo `.livello` di `tipo edificio` lo decide chi coordina, noi o l'altro team.*
5. **Le mura a est della Città bassa** (x 59) si tolgono per aprire la via delle Mura. *Proposta: sì.*

## 10. Decisioni (2026-12-14)

1. Forma: 132 × 37, lunga e stretta; la città profonda, se serve, dopo averla giocata.
2. Cigli: tutti chiusi dal parapetto.
3. Case: solo chiuse, senza interni.
4. Gilda: arredata, senza funzione né persone per ora. Il suo `.livello` di tipo edificio lo scriviamo noi (Level designer), coi pezzi dell'altro team.
5. Le mura est di oggi (x 59) si tolgono.

Il livello si scrive quando in develop ci sono SNZ-143 (le cose del §7) e i pezzi nuovi.

La revisione 2 tiene la forma lunga e stretta: cresce solo in lunghezza (168 × 37), con la profondità e l'arrivo di prima.

## 11. I lotti-bottega

- **Due misure**, sul modulo di 7 m delle case a schiera: **piccola (P)** 14 × 15 m e **grande (G)** 21 × 15 m. Un lotto grande
  prende il posto di un piccolo più una casa da 7; un lotto libero può tenere anche case.
- **Il lotto è l'edificio intero**: il corpo, profondo 14 m coi muri di 1 m (interno di 12 m, il minimo di §7.5 per una bottega), e
  davanti lo **sporto**, una fila di 1 m lastricata con l'insegna e la gronda, a filo della strada. Dentro il file della bottega ci
  sono il banco, il marcatore `mercante`, gli arredi e le luci: **si cambia la bottega cambiando il nome nella sua riga di `edifici`**,
  senza toccare il resto. Tutti i file di una misura hanno la stessa impronta. Il dehors della taverna è fatto di copie del luogo:
  va e viene con le sue righe.
- **I nomi dei file**: `citta_fabbro`, `citta_alchimista`, `citta_erborista`, `citta_taverna`, `citta_bottega_chiusa`
  (`gioco/livelli/edifici/`). I nomi delle botteghe di oggi restano a chi li usa (§7).
- **Davanti alla porta**, nel luogo, 4 × 4 m liberi: niente lanterne, panche o tavoli.

| Lotto | Misura | Dove (x · z), con lo sporto | Quota | Su | Porta | Mercante (x · z) | Chi ci va |
|---|---|---|---|---|---|---|---|
| M1 | piccola | 1-16 · 1-15 | ±0 | piazza dei Mercanti | a est, x 15, z 6-10 | 5,5 · 8,5 | **fabbro** |
| M2 | piccola | 1-16 · 15-29 | ±0 | piazza dei Mercanti | a est, x 15, z 20-24 | 5,5 · 22,5 | **alchimista** |
| M3 | grande | 41-56 · 1-22 | ±0 | piazza dei Mercanti | a ovest, x 42, z 9-14 | 51,5 · 11,5 | **taverna**, col dehors (x 36-41 · z 2-8, tre tavoli) |
| M4 | piccola | 41-56 · 22-36 | ±0 | piazza dei Mercanti | a ovest, x 42, z 27-31 | 51,5 · 28,5 | **erborista** |
| B1 | piccola | 66-80 · 1-16 | +3 | via del Borgo | a sud, z 15, x 71-75 | 72,5 · 5,5 | libero |
| E1 | piccola | 139-153 · 1-16 | +6 | via d'Oriente | a sud, z 15, x 144-148 | 145,5 · 5,5 | libero |
| E2 | piccola | 139-153 · 21-36 | +6 | via d'Oriente | a nord, z 22, x 144-148 | 146,5 · 31,5 | libero |
| E3 | piccola | 153-167 · 1-16 | +6 | via d'Oriente | a sud, z 15, x 158-162 | 159,5 · 5,5 | libero |
| E4 | piccola | 153-167 · 21-36 | +6 | via d'Oriente | a nord, z 22, x 158-162 | 160,5 · 31,5 | libero |

Quattro mestieri e **cinque lotti liberi**. Il fabbro e l'erborista restano dove li si trova oggi, a ovest e a est della piazza; la
taverna sta accanto al portale, dove si torna dalla regione. La piazza della Gilda non ha lotti: fra la Gilda, la fontana, S2 e S3
non entra un corpo profondo 14 m senza spostarle; è da lei che si va nel Borgo d'Oriente. Il mercante è la cella subito dietro il
banco, sull'asse della porta (nella piccola mezza cella di lato, perché la porta di 4 m ha l'asse su una linea di celle).

## 12. Le botteghe da modellare (SNZ-158)

Misure dal filo esterno, la porta sul fronte. Disegnate nell'HTML («Le botteghe tipo»).

| | Piccola (P) | Grande (G) |
|---|---|---|
| Lotto (edificio) | 14 × 15 m: corpo 14 × 14, sporto 1 | 21 × 15 m: corpo 21 × 14, sporto 1 |
| Interno libero | 12 × 12 m | 19 × 12 m |
| Altezza | Gronda 5,5 m, colmo 8 m; catena o soffitto a 4,5 m (almeno 4 liberi, §7.5) | Gronda 5,5 m, colmo 9 m; catena o soffitto a 4,5 m |
| Porta | Vano 4 × 3,5 m nel mezzo del fronte, profondo 1; senza ante, una tenda corta sopra i 2,4 m; soglia a filo, nessun gradino | Vano 5 × 3,5 m nel mezzo |
| Finestre | Due sul fronte, 2 m larghe, davanzale a 1, bordo alto a 2,1 (§7.5) | Quattro sul fronte, uguali |
| Bancone | 6 × 1 m, alto 1, di traverso; la faccia davanti a 7 m dalla porta | 9 × 1 m, alto 1, nello stesso posto |
| Mercante | La cella subito dietro il banco; chi compra sta 2,7 m davanti a lui, 1,2 m prima del banco. Dal banco al muro di fondo 4 m | Uguale |
| Davanti al banco | 8 × 4 m liberi: quattro o cinque giocatori in fila al banco | 10 × 4 m liberi; i tavoli ai lati |
| Ai lati del banco | 3 m liberi per parte, per passare dietro | 5 m per parte |
| Arredi | Scaffali e merce contro il muro di fondo e i fianchi; 2 m fra l'uno e l'altro e dal banco (§7.5) | Quattro tavoli 2 × 1 con le panche, due per lato; il camino su un fianco; barili sul fondo |
| Insegna | Sopra la porta, 3 × 0,8 m, bordo basso a 4 m; una a bandiera, 0,8 × 0,8 m, da 3 m in su, che sporge 1 m sullo sporto. Una per mestiere, senza scritte | Uguale |
| Luci | Una `luce_lampada` a 3,5 m sopra il banco, si spegne a 14 m, senza ombra | Due, uguali |
| La bottega chiusa | La piccola con le imposte e la porta chiuse e l'insegna vuota; non si entra (corpo pieno) | — |

## 13. Senza gradini

- **Piazza dei Mercanti** (M1-M4): alla quota dell'arrivo, ±0, nessuna rampa.
- **Via del Borgo** (B1, +3): dall'arrivo per la Salita del Borgo (R1, 1:6), il pianerottolo P1 e il vicolo delle Mura, che sbuca
  nella via a est delle case (x 88-93).
- **Borgo d'Oriente** (E1-E4, +6): R1, P1, la Salita della Gilda (R2), la piazza della Gilda e l'androne, piano.
- **Dentro ogni bottega** un piano solo, alla quota della strada: il banco e il mercante stanno lì. Nessun lotto dietro una scala.

## 14. Come cresce la città

1. **Solo verso est.** Tutto ciò che c'è tiene le sue coordinate; la profondità resta 37 m, l'arrivo 30 · 32,5 e l'uscita sud non si
   muovono, e le prove con le coordinate restano buone.
2. **Un lotto cambia bottega** cambiando il nome nella sua riga di `edifici` (§11). Una bottega nuova è un file nuovo di una delle due
   misure, col suo mercante, al più una luce (P) o due (G).
3. **Il primo passo** è il Borgo d'Oriente: l'androne sotto il Belvedere (x 118-130 · z 31-35, a +6), la piazzetta d'Oriente
   (x 131-138) e la via d'Oriente coi lotti E1-E4, fino al muro est a x 167.
4. **Ogni passo dopo** sono 14 m: il muro est si sposta di 14 m e la via d'Oriente si allunga, con un lotto piccolo per lato (a nord
   z 1-16, porta a sud; a sud z 21-36, porta a nord). Oppure 21 m, con un grande da una parte e un piccolo più una casa da 7
   dall'altra. Una `lanterna_strada` per passo, su un confine fra lotti, a lati alterni (z 16,4 o 20,6). Mura nord, sud ed est con
   la cima a +10, e i crinali fuori.
5. **Una quota nuova** solo con una rampa 1:6 dalla via d'Oriente (R3, 18 m per 3 m): niente lotti dietro una scala.
6. **Ogni passo** si ricontano le luci (al più 8: con una lanterna ogni 14 m e una luce per bottega restano 7) e la persona guarda i
   fotogrammi con F11. Senza il Borgo d'Oriente, la città resta di 132 m e la bocca dell'androne resta murata nel ciglio.

## 15. Domande alla persona (revisione 2)

1. **Il Borgo d'Oriente subito?** Nella città di 132 m entrano cinque lotti con le misure di §7.5: i quattro mestieri e uno libero
   (B1). Coi 36 m del Borgo d'Oriente la città fa 168 × 37, resta lunga e stretta con l'arrivo dov'è, e i lotti liberi sono cinque.
   *Proposta: sì, subito.*
2. **L'interno di 12 × 12** per ogni bottega, la misura minima di §7.5: lotti più piccoli farebbero entrare più botteghe, ma la camera
   in terza persona ci starebbe stretta. *Proposta: tenerlo.*
3. **La taverna nella piazza dei Mercanti**, accanto al portale, coi tavoli fuori. In piazza della Gilda non c'è posto.
   *Proposta: sì.*
4. **I lotti liberi** come botteghe chiuse, con le imposte e la porta chiuse e l'insegna vuota. *Proposta: sì.*
5. **Il pergolato e l'orto** si spostano nel giardino a sud-ovest (x 1-14 · z 29-35). *Proposta: sì.*
6. **La porta delle botteghe** senza ante: un vano largo, con una tenda corta in alto. *Proposta: sì.*
