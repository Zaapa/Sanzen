# Scheda — Mastro Hagane, il fabbro

> **Proposta del Character designer, 18/12/2026, card SNZ-309, da approvare** (`NPC-CITTA.md`, NC-1, NC-2).
> Il fabbro **c'è già**: il modello `blacksmith` di SNZ-5, con la faccia che si muove di SNZ-150, approvato dalla
> persona. Questa scheda **non cambia il suo aspetto**: lo descrive com'è, gli dà un nome e un carattere, e aggiunge
> le due pose che non ha, **parla** e **lavora**. Davanti **−z**, sinistro **−x**; misure in voxel a 1/16 m.

## 1. Chi è e che ruolo ha nel gioco

**Mastro Hagane** («acciaio») batte il ferro nella stessa fucina da trent'anni; la sua bottega è stata la prima
della città, quando la città era solo una scala nella roccia. Ha cinquant'anni, la barba rossa che comincia a farsi
grigia e due occhialoni di rame che non si mette mai sugli occhi.

- **Che cosa fa**: è uno dei due mercanti della MVP. **Compra** ciò che si trova nel dungeon e che sa di ferro e di
  cuoio (minerali, armi, armature, pelli) e **vende** l'equipaggiamento base (RF-41, ND-14). La reputazione con lui
  sale vendendogli (RF-42). Dopo la MVP è il maestro del job Fabbro.
- **Dove si incontra**: di giorno all'incudine della fucina; di notte sulla soglia, poi nel retro.
- **Che cosa deve far capire**: che il bottino vale qualcosa. Guarda ogni pezzo che gli si porta, lo soppesa e
  dice che cosa ne farebbe.
- **Carattere**: brusco e sincero, parla poco e a voce alta per sopra il martello; ride solo delle sue battute;
  rispetta chi gli porta minerale buono. Sotto sotto tiene da parte i pezzi rotti dei giocatori che non sono tornati.

## 2. La sagoma

**Largo e pesante, calvo, la barba rossa a due trecce con gli anelli di rame, gli occhialoni sulla fronte, il
grembiule di cuoio e la mazza in spalla.**

| Prova | Che cosa deve dire |
|---|---|
| Di fronte, a un colore | la testa liscia sopra, la barba che scende sul petto in due punte, la mazza che sporge sopra la spalla destra |
| Di spalle | le bretelle incrociate sulla schiena, le tenaglie nella cinta |
| Accanto a Banri | Hagane è più basso, senza corna, e porta la mazza |

## 3. Le proporzioni in voxel

**Taglia media, ma largo**: 36 alla cima della testa; 1,69 m in scena, largo 1,08 m con le braccia (23 voxel).

| Punto | Pivot (x, y, z) |
|---|---|
| `pelvis` | (0, 15, 0) |
| `torso` | (0, 17, 0) |
| `head` | (0, 28, 0) |
| spalle · gomiti · polsi | (±8,5, 25,5, 0) · (±8,5, 21,5, 0) · (±8,5, 15,5, 0) |
| anche · ginocchia · caviglie | (±3, 15, 0) · (±3, 9, 0) · (±3, 2, 0) |
| attrezzo (la mazza), figlio della mano destra | (8,5, 12,5, 0) |

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Testa | 8 × 8 × 8 | calva, da 28 a 36; una corona di capelli 9 × 3 × 4 sulla nuca, basette grigie |
| Occhialoni | due lenti 3 × 3 × 1 e un ponte 2 × 1 × 1 | sulla fronte, da 33 a 36, con la cinghia che gira la testa |
| Naso | 2 × 2 × 2 | |
| Barba | 9 × 3 × 4, poi 7 × 4 × 2 | dalla bocca al petto |
| Trecce | due, 2 × 3 × 2 | in fondo alla barba, con un anello di rame ciascuna |
| Pancia · petto | 13 × 7 × 9 · 12 × 4 × 7 | la pancia più larga del petto |
| Grembiule | dal petto alle cosce, spesso 1 | di cuoio, con una tasca 4 × 2 sul petto |
| Maniche · bracciali | 5 × 5 × 5 · 5 × 3 × 5 | le maniche rimboccate |
| Guanti | 5 × 4 × 5 | |
| Stivali | 5 × 4 × 5 | col puntale di ferro |
| Mazza | manico 1 × 1 × 23, testa 4 × 7 × 4 | in spalla, la testa dietro la schiena |

## 4. La tavolozza

Quella del modello di oggi, tutta nella tavolozza del gioco. Il colore di riconoscimento è **la barba rossa**.

| Parte | Colori | Nella tavolozza |
|---|---|---|
| Pelle | #c98d66 · #b67a55 · #9c6444 · #784a33 | città, pelle del fabbro 1-4 |
| Barba, corona, sopracciglia, baffi | #ad4f38 · #944031 · #78342a · #5c2925 | campo base, foglie rosse |
| Ciocche grigie e basette | #bfb5a7 · #ada396 · #9c9286 · #8b8277 | città, pietra chiara |
| Camicia | #ddcbad · #cdb99a · #c3ad8f · #b09a7d | lino e intonaco |
| Grembiule, bracciali | #7d5033 · #653f28 · #4d2f1e | casa, cuoio |
| Guanti, stivali, bretelle | #5a4436 · #4a362b · #3a2a22 | legno scuro |
| Brache | #565f6f · #48505f · #3b4250 · #2e3440 | casa, ardesia |
| Occhialoni, anelli della barba | #dd9c68 · #c27a48 · #a05c34 · #7a4428 | città, rame |
| Lenti (vetro affumicato) | #1d1d25 | dungeon, soffitto |
| Testa della mazza, tenaglie | #b4bac3 · #939aa5 · #757b87 · #5b606b | città, ferro chiaro |
| Manico | #b18051 · #9f6e45 · #8a5c39 · #664229 | campo base, legno |

## 5. Le espressioni

Quelle che la sua faccia fa già (SNZ-150); le sopracciglia e i baffi seguono l'espressione.

| Espressione | Viso | Quando |
|---|---|---|
| `neutral` | sopracciglia dritte, bocca nascosta dai baffi | all'incudine |
| `happy` | occhi stretti, i baffi che salgono | un buon minerale, un affare fatto |
| `suspicious` | un sopracciglio giù, l'altro su | quando soppesa un pezzo che gli si vende |
| `angry` | sopracciglia giù, baffi in giù | chi gli porta ferro arrugginito |
| `tired` | occhi a metà | la sera, sulla soglia |
| `asleep` | occhi chiusi | di notte, nel retro |

## 6. Le pose e le animazioni

Ha già **fermo** (`idle`, 4,8 s: fa saltare la mazza sulla spalla, poi si liscia la barba), **cammina** (`walk`),
`attack` e `death`. Mancano due pose.

| Animazione | Durata | Che cosa si muove |
|---|---|---|
| **parla** | 2,0 s in ciclo | posa la mazza a terra accanto al piede destro (braccio destro giù, la mazza dritta col manico in mano); la mano sinistra sale alla barba e ne tira una treccia (spalla sinistra −60°, gomito −100°); la testa si inclina di 8° verso chi parla e torna |
| **lavora** | 2,4 s in ciclo | batte sull'incudine davanti a sé: la mazza sale dalla spalla sopra la testa (spalla destra −160°, 0,8 s), scende fino all'altezza della cinta, 0,6 m davanti, in 0,2 s, rimbalza di 10° e torna su; tre colpi per ciclo, al terzo il busto si piega avanti di 10°. La mano sinistra tiene il pezzo con le tenaglie, ferma all'altezza della cinta |

L'incudine è un arredo della fucina, non del modello: la mazza scende fino a 15 da terra (la cima dell'incudine).

## 7. In città: giorno e notte

- **Giorno**: all'incudine, fa **lavora**; quando un giocatore si avvicina si gira e fa **parla**.
- **Notte**: fino a metà notte seduto sulla soglia della fucina (`tired`), la mazza appoggiata allo stipite; poi
  dorme nel retro (`asleep`).

## 8. Che cosa offre

Come oggi (RF-41, ND-14): compra minerali, armi, armature e pelli; vende l'equipaggiamento base; con la reputazione
paga di più e vende cose nuove. Dopo la MVP è il maestro del job Fabbro.

## 9. Come parla

A voce alta, frasi da tre parole, chiama tutti «ragazzo» o «ragazza».

- «Ferro buono. Chi te l'ha dato, il nono piano? Lo prendo.»
- «Questa spada l'ho fatta io. Riportamela intera, la prossima volta.»
- «Chiudo quando la parete si spegne. Cioè mai.»
