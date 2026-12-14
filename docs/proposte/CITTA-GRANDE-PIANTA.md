# La città grande, su più livelli (SNZ-141): pianta e sezioni

**Approvata dalla persona il 2026-12-14**, con le risposte proposte alle domande del §9 (sotto, «Decisioni»).

Proposta del Level designer, approvata **prima** del livello: `gioco/livelli/citta/citta.livello` non cambia in questo giro.
La stessa pianta, disegnata, con le quattro sezioni e la tabella delle luci, è `mockups/proposte/citta-grande-pianta.html`
(un file HTML autonomo: SVG in linea, nessuno script).

Coordinate come nel `.livello` (§7.5): x verso est, z verso sud, in metri dall'angolo nord-ovest; «+3» è la quota a cui si cammina.

## 1. Dimensioni e scelta di fondo

- La città passa da **60 × 37** a **132 × 37 m** e cresce **verso est**. La parte che c'è resta dov'è, **con le stesse coordinate**:
  piazza dei Mercanti, fabbro (`bottega_fabbro 4 4 270`), erborista (`bottega_erborista 38 4 90`), il portale (copia `30 0 1.7`,
  marcatore `portale 29 1 3`), i mercanti (`15 1 16 blacksmith`, `44 1 15 herbalist`), lo spazio dell'orologio (x 33-37, z 21-25),
  il pergolato, l'orto, l'`inizio 30 1 33`, l'`uscita sud 28 1 36 larga 4` e il punto d'arrivo **30 · 0 · 32,5**, che resta libero.
- **Perché solo verso est**: l'uscita sud deve stare sull'ultima fila (`LevelCheck`, z = profondità − 1) e si arriva 4 m dentro
  (`PlaceMap.ArrivalOf`). Con l'arrivo a z 32,5 la profondità resta 37: crescere a nord o a sud sposta l'arrivo (domanda 1).
- Superficie 4 884 m², meno del campo base (76 × 81 = 6 156): il costo di disegno resta nei numeri del campo.
- Strati del `.livello`: 22 (la cosa più alta è la torre della Rocca, a +19).

## 2. Le zone e le quote

| Zona | Dove (x · z) | Quota | Che cosa c'è |
|---|---|---|---|
| Città bassa (com'è oggi) | 1-65 · 1-35 | ±0,00 | Tutto ciò che c'è. Le mura a est (x 59) si tolgono: al loro posto la **via delle Mura** (x 56-65), da cui partono S1 e R1 |
| Borgo delle Case | 66-93 · 1-30, più P1 84-89 · 31-35 | +3,00 | Due file di **case chiuse a schiera**: a nord x 67-88 · z 2-12 (8+6+8 m), a sud x 67-87 · z 21-26 (6+8+7 m). In mezzo la **via del Borgo**, z 14-20, larga 7. A sud il **vicolo delle Mura**, z 27-30, largo 4, che guarda giù sulla Salita. Un cortile x 89-93 · z 1-14 |
| Piazza della Gilda | 94-117 · 1-30, più 108-117 · 31-35 | +6,00 | La **Gilda degli avventurieri** a nord (corpo x 95-110 · z 2-15, 16 × 14, porta a sud nel mezzo, x 101,5-104,5); la **fontana** nel mezzo (x 100,5-105,5 · z 21-25, centro 103 · 23,5), 5 m dalla porta della gilda; la piazza si apre verso sud |
| Rocca | 118-130 · 1-24 | +9,00 | La **torre di guardia** chiusa (x 121-128 · z 2-9, colmo a +19), alberi e panche |
| Belvedere | 118-130 · 25-35 | +12,00 | **Il punto alto**: un bastione 13 × 11 m col parapetto, che guarda a ovest e a nord-ovest su tutta la città, lungo i 130 m del suo asse lungo |

Le case del Borgo hanno il colmo a +10/+11 e la Gilda a +17: dal Belvedere (occhi a +13,5) si guarda sopra i tetti del Borgo,
la Gilda resta a nord e non copre la vista verso ovest.

## 3. Scalinate e rampe

| Sigla | Dove (x · z) | Da → a | Larga | Lunga | Pendenza | Piani ai capi |
|---|---|---|---|---|---|---|
| S1 Scalinata Grande | 60-65 · 15-19 | ±0 → +3, sale verso est | 5 m | 6 m | 26,6° (16 alzate di 3/16 m, pedate di 6/16) | piede x 56-59 (4 m), cima nella via del Borgo |
| S2 Scalinata della Gilda | 88-93 · 15-19 | +3 → +6, verso est | 5 m | 6 m | 26,6° | piede x 84-87 (4 m), cima in piazza |
| S3 Scalinata della Rocca | 112-117 · 22-26 | +6 → +9, verso est | 5 m | 6 m | 26,6° | piede x 108-111 (4 m), cima sulla Rocca |
| S4 Scalinata del Belvedere | 124-128 · 19-24 | +9 → +12, verso sud | 5 m | 6 m | 26,6° | piede z 15-18 (4 m), cima sul Belvedere |
| R1 Salita del Borgo | 66-83 · 31-35 | ±0 → +3, verso est | 5 m | 18 m | 1:6, 9,5° | piede x 62-65, cima il pianerottolo P1 (x 84-89, 6 m) |
| R2 Salita della Gilda | 90-107 · 31-35 | +3 → +6, verso est | 5 m | 18 m | 1:6, 9,5° | piede P1, cima x 108-117 |

- Due vie per ogni quota fino a +6: le scale nel mezzo (S1, S2) e la **strada in salita** lungo le mura a sud (R1, P1, R2), senza
  gradini. Rocca e Belvedere hanno una scala sola (S3, S4).
- Misure del §7.5: scale larghe almeno 2 m (qui 5), al più 40° (qui 26,6°), 2 m piani ai capi (qui 4), 3 m liberi sopra (cielo aperto).
  Corridoi almeno 4 m: il vicolo delle Mura è il più stretto, 4 m.

## 4. Sezioni (nell'HTML)

- **A-A**, lungo x a z = 17,5: Città bassa ±0 → S1 → via del Borgo +3 → S2 → piazza +6 → ciglio della Rocca +9; dietro, le case, la Gilda, la torre e il Belvedere.
- **B-B**, lungo z a x = 72: mura nord, casa c8 sul +3, via del Borgo, casa c6, vicolo delle Mura col parapetto, e 2 m più giù la Salita del Borgo (+1,0 in quel punto), contro le mura sud.
- **D-D**, lungo z a x = 103: la Gilda sul +6, la fontana (bordo a +6,6, colonna a +8,6), il parapetto e la Salita della Gilda (+5,2 in quel punto).
- **C-C**, lungo z a x = 126: la torre sul +9, la Rocca, S4 che sale da +9 a +12 e il Belvedere, con le mura a +16.

## 5. I bordi, il salto e lo scatto (§7.3, §7.5)

- Mura di 1 m su tutto il giro, con la cima almeno 4 m sopra la quota a cui si cammina accanto: +4 nella Città bassa (come oggi),
  +8 lungo il Borgo, +10 lungo la Gilda, +14 a nord della Rocca, +16 attorno al Belvedere.
- **Parapetto di 1 m** dove si cadrebbe di più di 1 m: i cigli fra le quote (x 66, 94, 118, il ciglio del Belvedere a z 25) e i lati
  delle salite (z 31 sopra R1 e R2). Sopra parapetti, case, gilda e mura `LevelGuards` mette lo strato `salto`: non si sale sui tetti
  e non si scavalca un ciglio, né saltando né scattando in volo.
- Ogni ciglio è alto 3 m, più dei 1,05 a cui si sale saltando: da sotto non si sale.
- Uno scatto in volo porta fino a 11,5 m: nessun varco aperto fra due posti calpestabili non collegati a piedi; i cigli sono chiusi.
- Fuori dalle mura, a nord e a sud, crinali e vette (`crinale_a`, `crinale_b`, `vetta_larga`) come al campo base: dal Belvedere,
  sopra le mura basse della Città bassa, non si deve vedere il vuoto oltre la mappa.

## 6. Le luci

Contate come al campo base: a 1,5 e a 6 m sopra ogni punto calpestabile, ogni mezzo metro, quelle che non sfumano entro 20 m e le
altre fin dove si spengono (le luci delle botteghe comprese, con la serra a 36 m). **Il punto peggiore ne ha 7** (al più 8), nella
piazza dei Mercanti, come oggi; nessuna luce nuova ha l'ombra.

Luci nuove (13): `lanterna_strada` a 67,5 · 14,2 e 67,5 · 20,8 (cima di S1), 85 · 14,2 (via del Borgo), 62,5 · 30,5 (piede di R1),
76 · 30,4 (vicolo), 88,5 · 35,3 (P1), 116,5 · 30,4 (piazza), 119,5 · 21,5 (cima di S3), 124 · 13,5 (Rocca), 119,5 · 35,2 e
130,3 · 26 (Belvedere); `torcia` ai lati della porta della Gilda, 100,5 · 16,6 e 105,5 · 16,6.

## 7. I pezzi che servono dall'altro team

| Pezzo | Misure | Collisione e note |
|---|---|---|
| `fontana` | Vasca 5 × 5 m (ottagonale o quadrata con gli angoli smussi), bordo alto 0,6 e largo 0,5; colonna centrale Ø 1,2 m con la tazza a 2,6 m; acqua che si muove (scena di `visual/`) | Origine nel mezzo. Il bordo (0,6 < 1,05) è una scatola su cui si sale; la colonna ferma ed è più alta di 1,05 (strato `salto` sopra). Niente luce |
| Case chiuse a schiera: `casa_schiera_6`, `casa_schiera_8`, `casa_schiera_7` | Fronte 6, 8 e 7 m, profonde 6 m (fila sud) e 11 m (fila nord: un modulo profondo 11 o due da 5,5); 2 piani, gronda a 5,5 m, colmo a 7-8 m; porta e finestre finte, non si apre niente | Scatola intera, ferma corpi e camera. Origine a metà del fronte, il fronte a sud a 0 gradi. Tre intonaci e i tetti di colore che ci sono (`tetto_*`), perché a schiera non sembrino uguali. Si mettono anche a quota +3 |
| `torre_guardia` | 8 × 8 m, colmo a 10 m sul suo piede | Chiusa, come le case. Va a +9 |
| La Gilda | Edificio di `tipo edificio`: corpo 16 × 14 m (interno 14 × 12, §7.5), portone 3 × 3,5 a sud, colmo a 11 m; dentro bancone, `bacheca_incarichi` (2 × 0,3 × 2,2 m), panche e tavoli; `insegna_gilda` e due `stendardo_gilda` (1 × 4 m) sulla facciata | Si entra; le misure di botteghe e arredi del §7.5. Va a +6 |
| `scalinata_larga` | 5 m larga, sale 3 m in 6 m (16 alzate di 3/16, pedate di 6/16 m), 26,6°; pietra come le strade | `ramp` `[-0.5, 0, -0.5, 4.5, 3, 5.5]` (cuneo che sale verso nord a 0 gradi), gradini solo disegnati, come `scala` |
| `muro_ala` | Il fianco di una scalinata: 6 m, da 0 a 3 m di altezza, più 1 m di parapetto sopra | Ferma chi cammina; spesso 0,5 m, fuori dai 5 m della scala |
| `rampa_strada` | Modulo 5 × 6 m che sale di 1 m (1:6, 9,5°); tre in fila fanno R1 o R2 | `ramp` `[-0.5, 0, -0.5, 4.5, 1, 5.5]`; lastricato con un cordolo ai lati |
| `muro_ala_rampa` | Fianco di un modulo di rampa: 6 m, da 1 a 2 m (tre altezze: 0-1, 1-2, 2-3) | Come `muro_ala` |
| `contenimento` | Cella 1 × 1 × 1 m di muro a grossi blocchi, con una scarpa appena accennata | Cella intera, come `muro_pietra_chiara`, ma di aspetto diverso dalle mura: fa i cigli alti 3 m fra le quote |
| `contenimento_cima` | Cella 1 × 1 × 1 m con la lastra di coronamento sporgente 10 cm | Come sopra, l'ultima fila del ciglio |
| `parapetto` | 1 m alto, 0,4 spesso, moduli da 1 e 2 m, più `parapetto_angolo`; pietra come il coronamento | Solo strato `corpi`, come `ringhiera` (`blocksCamera: false`) |
| `lanterna_strada` | Palo di 3 m con la lanterna; luce calda, forza 1,6, portata 7 | `visibleTo` 18 m, così si conta meno. Scatola del palo 0,3 × 0,3 m |

E dal codice (SNZ-143, che in `develop` 387fc9f **non c'è ancora**):

- **Le quote all'aperto.** Oggi il §7.5 dice «All'aperto la quota resta una» e `edifici` ha solo `<nome> <x> <z> <gradi>`, senza quota.
  Serve: (a) un edificio messo a una quota (`edifici <nome> <x> <y> <z> <gradi>` o simile), per la Gilda a +6; (b) che `LevelGuards`
  lasci calpestabile la cima di un terrapieno pieno (oggi copre con lo strato `salto` ogni cosa più alta di 1,05 che non sia un
  soppalco toccato da una scala, quindi anche il Borgo, la piazza e la Rocca); (c) che `LevelCheck` provi il bordo alto 4 m a
  ogni quota, non solo a terra; (d) le case chiuse e la torre come copie a quota +3 e +9 vanno già (`copie` ha la y).
- **Le prove con le coordinate della città** (`TownCheck`, `PlacesCheck`, `InteractionCheck`): con la crescita a est non cambiano.

## 8. Lista di collaudo (quando ci sarà il livello)

1. Si arriva dal campo base: a 30 · 32,5 non c'è niente, e da lì si vede in fondo il portale e, a destra, la Salita del Borgo che sale.
2. Su per S1, S2, S3 e S4, e per R1-P1-R2, camminando, correndo e scattando: si sale senza fermarsi, nessun gradino trattiene.
3. Dal Belvedere: si vede tutta la città fino alle mura a ovest; oltre le mura crinali e vette, mai il vuoto.
4. Contro ogni parapetto: saltando e scattando in volo non si passa; dal Borgo non si sale sulla Piazza saltando.
5. La fontana: ci si sale sul bordo; la colonna non si scavalca.
6. Di notte: le strade e le scale sono illuminate e nessuna zona è buia del tutto; le luci non tremano strane; F11 per i numeri.

## 9. Domande alla persona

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

Il livello si scrive quando in develop ci sono SNZ-143 (le quattro cose del §7) e i pezzi nuovi.
