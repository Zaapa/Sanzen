# Scheda — Nonna Yomogi, l'erborista e alchimista

> **Proposta del Character designer, 18/12/2026, card SNZ-309, da approvare** (`NPC-CITTA.md`, NC-1, NC-2).
> L'erborista **c'è già**: il modello `herbalist` di SNZ-5, con la faccia che si muove di SNZ-150, approvato dalla
> persona. Questa scheda **non cambia il suo aspetto**: la descrive com'è, le dà un nome e un carattere, la fa
> **alchimista** della città (DIR-02: il luogo delle pozioni) e aggiunge le due pose che non ha, **parla** e
> **lavora**. Davanti **−z**, sinistro **−x**; misure in voxel a 1/16 m.

## 1. Chi è e che ruolo ha nel gioco

**Nonna Yomogi** («artemisia») sale ogni mattina i gradini della città col suo bastone, e nessuno sa quanti anni
abbia: settanta, dice lei, da almeno vent'anni. Conosce ogni erba che cresce nelle crepe del dungeon, e le pozioni
della città sono sue.

- **Che cosa fa**: è la seconda mercante della MVP. **Compra** le erbe e le pozioni che si trovano nel dungeon e
  **vende** le pozioni base (RF-41, ND-14); la reputazione con lei sale vendendole (RF-42). È la maestra del job
  Alchimista (scheda del job, §3.1).
- **Dove si incontra**: di giorno al banco della bottega delle erbe; di notte al calderone del retro.
- **Che cosa deve far capire**: che si torna vivi. Chi esce dal dungeon ferito trova da lei la cura, e un
  rimprovero affettuoso.
- **Carattere**: dolce e testarda, curiosa, un po' sorda quando le conviene. Annusa tutto. Dà consigli che nessuno
  ha chiesto e ha quasi sempre ragione.

## 2. La sagoma

**Piccola e curva, sotto un grande cappello di paglia a falda larga coi fiori, la gerla piena d'erbe sulla schiena,
il bastone nodoso nella destra e un mazzetto nella sinistra.**

| Prova | Che cosa deve dire |
|---|---|
| Di fronte, a un colore | il disco largo del cappello (15) sopra un corpo stretto (9), il bastone verticale a destra |
| Di spalle | la gerla con le erbe che spuntano sopra le spalle |
| Accanto a Kawata | tutti e due bassi, ma lei ha il cappello largo e il bastone; lui il guscio e la canna in diagonale |

## 3. Le proporzioni in voxel

**Bassa e curva**: la cima della testa a 30,5, la punta piegata del cappello a 37; 1,36 m in scena alla testa, 1,66
col cappello. La testa è avanti di 2 rispetto al busto: è la curva della schiena.

| Punto | Pivot (x, y, z) |
|---|---|
| `pelvis` | (0, 13, 0) |
| `torso` | (0, 15, 0) |
| `head` | (0, 23,5, −2) |
| spalle · gomiti · polsi | (±6, 21, −0,5) · (±6, 17, −0,5) · (±6, 12, −0,5) |
| anche · ginocchia · caviglie | (±2,5, 13, 0) · (±2,5, 8, 0) · (±2,5, 2, 0) |
| attrezzo (il bastone), figlio della mano destra | (6, 9,5, −0,5) |

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Testa | 7 × 7 × 7 | più piccola del cubo di 8: è vecchia e minuta; il naso 2 × 2 × 2, le gote |
| Capelli | 8 × 5 × 4, crocchia 4 × 3 × 3 | bianchi, raccolti dietro |
| Cappello | falda 15 × 1 × 15, coppa 8 × 3 × 8, punta piegata | alzato di 8° sul davanti, così il viso si vede; due fiori e una foglia sul nastro |
| Petto · vita | 9 × 5 × 6 · 8 × 3 × 5 | |
| Scialle | 14 × 3 × 8, con la punta 6 × 4 × 1 sul davanti | annodato con un fermaglio di rame |
| Gonna | 10 × 6 × 8, l'orlo sulle cosce | col grembiule chiaro davanti, 6 × 6 × 1 |
| Gerla | 8 × 9 × 5, orlo 9 × 2 × 6 | sulla schiena, quattro ciuffi d'erba e quattro fiori che escono |
| Maniche larghe · mani | 5 × 3 × 5 · 3 × 3 × 3 | |
| Mazzetto | 3 × 3 × 3 di foglie, fiori di lavanda | nella mano sinistra |
| Bastone | 1 × 1 × 30, nodo in cima e un ricciolo | con un mazzo d'erbe appeso |

## 4. La tavolozza

Quella del modello di oggi, tutta nella tavolozza del gioco. Il colore di riconoscimento è **lo scialle verde**.

| Parte | Colori | Nella tavolozza |
|---|---|---|
| Pelle | #ecd0b4 · #dcbb9d · #c29c80 · #9a755f | città, pelle dell'erborista 1-4 |
| Capelli, sopracciglia | #faf6ee · #ece7dc · #d6d0c6 · #b9b3ac | campo base, fiori bianchi |
| Vestito e gonna | #8a6f99 · #745a84 · #5f476f · #4c375a | città, tegole viola |
| Scialle, nastro, foglie | #74b95f · #4f9a4e · #3b7a41 · #2c5b34 | erba fresca |
| Grembiule | #ebdcc1 · #ddcbad · #cdb99a · #c3ad8f | lino e intonaco |
| Cappello | #d5b55c · #c19d45 · #aa8737 · #8e6f2c | campo base, foglie ocra |
| Gerla | #bba67f · #a68f69 · #8f7a58 · #664229 | casa, tela e legno |
| Bastone | #82644e · #715542 · #604737 · #4f3a2e | campo base, corteccia |
| Fiori di lavanda | #9a7abb · #7d5ba0 · #634683 · #4b3566 | campo base, fiori viola |
| Fiori di calendula | #efb867 · #e09746 · #cf7a35 · #b8622c | campo base, foglie arancio |
| Fermaglio dello scialle, cinta | #dd9c68 · #c27a48 · #7d5033 · #653f28 | città, rame · casa, cuoio |

## 5. Le espressioni

Quelle che la sua faccia fa già (SNZ-150).

| Espressione | Viso | Quando |
|---|---|---|
| `neutral` | occhi socchiusi e rugosi, bocca piccola | al banco |
| `happy` | occhi chiusi, gote su | un'erba rara, un cliente che torna |
| `suspicious` | un occhio aperto e uno chiuso | quando annusa una pozione che le si vende |
| `surprised` | occhi aperti, bocca tonda | chi torna dal dungeon conciato male |
| `sad` | occhi giù | quando qualcuno non torna più a comprare |
| `tired` | occhi chiusi a metà | la notte tarda, al calderone |

## 6. Le pose e le animazioni

Ha già **fermo** (`idle`, 4,4 s: porta il mazzetto al naso e lo annusa due volte, col bastone piantato),
**cammina** (`walk`, il bastone che poggia col piede sinistro), `attack` e `death`. Mancano due pose.

| Animazione | Durata | Che cosa si muove |
|---|---|---|
| **parla** | 2,6 s in ciclo | il bastone resta piantato; la mano sinistra porge il mazzetto in avanti (spalla sinistra −50°, gomito −30°) e lo agita due volte (polso ±15°); la testa annuisce piano, 5°, e si piega di lato di 8° come chi ascolta con l'orecchio buono |
| **lavora** | 3,2 s in ciclo | mescola il calderone col bastone, che è anche il suo mestolo: il bastone si inclina in avanti di 40° (la punta nel calderone, 0,5 m davanti a lei) e la mano destra gira in tondo (spalla destra ±20° in avanti e di lato, sfasati di un quarto); a metà ciclo la mano sinistra lascia cadere il mazzetto nel calderone (il mazzetto si nasconde) e ricompare alla fine, preso dalla gerla (la mano va sopra la spalla sinistra, −150°) |

Il calderone è un arredo della bottega, non del modello.

## 7. In città: giorno e notte

- **Giorno**: al banco della bottega delle erbe, fa **fermo** e annusa; quando un giocatore si avvicina fa **parla**.
- **Notte**: al calderone acceso nel retro della bottega, fa **lavora** fino all'alba (`tired` a notte fonda). La
  luce del calderone si vede dalla strada.

## 8. Che cosa offre

Come oggi (RF-41, ND-14): compra erbe e pozioni del dungeon; vende le pozioni base; con la reputazione paga di più e
vende cose nuove. Dopo la MVP è la maestra del job Alchimista.

## 9. Come parla

Lenta, affettuosa, con un proverbio a ogni frase; chiama tutti «tesoro».

- «Tesoro, hai la faccia di chi ha dormito in una stanza di goblin. Siediti.»
- «Quest'erba la prendo, è buona. Quella no: puzza di cantina.»
- «Una pozione al giorno, e il dungeon ti tiene lontano. O era il contrario?»
