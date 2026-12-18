# Scheda — Banri, il capo della gilda

> **Proposta del Character designer, 18/12/2026, card SNZ-309, da approvare** (`NPC-CITTA.md`, NC-1, NC-3, NC-4).
> Kijin, taglia alta, come nella scheda della razza (`docs/proposte/PERSONAGGI-KIJIN.md`, sul ramo dei personaggi).
> Davanti **−z**, sinistro **−x**; misure in voxel a 1/16 m.

## 1. Chi è e che ruolo ha nel gioco

**Banri** («diecimila leghe») ha camminato in tutti i dungeon che la montagna ha aperto, e ne è tornato ogni volta
con un pezzo in meno: l'ultima, con la punta del corno destro. Ha appeso le armi alla parete della gilda e ora tiene
il **registro** delle squadre: chi è sceso, a che piano è arrivato, chi è tornato.

- **Che cosa fa**: è la porta della gilda. Con lui si **spendono i punti di classe** nell'albero (ND-09, se PA-42
  resta com'è proposta) e si apre il **deposito personale** (PA-35); dopo la MVP dà le **quest** della bacheca e
  ne paga le ricompense.
- **Dove si incontra**: di giorno al banco della gilda, accanto alla bacheca degli incarichi; di notte alla locanda,
  poi nella sua stanza sopra la gilda.
- **Che cosa deve far capire**: che qui si cresce. È grande e un po' minaccioso da lontano, gentile da vicino: chi
  torna da una run trova qualcuno che chiede com'è andata e lo scrive.
- **Carattere**: lento, caloroso, ride piano e a lungo; si ricorda di tutti; non sopporta chi si vanta. Quando un
  gruppo non torna, chiude il registro e resta zitto un momento.

## 2. La sagoma

**Il più grande della città: spalle a trapezio, due corna a cono sopra la fronte (la destra mozza), una criniera
grigia sulla nuca e un grande registro sotto il braccio sinistro.**

| Prova | Che cosa deve dire |
|---|---|
| Di fronte, a un colore | due corna diverse (una intera, una mozza), spalle più larghe della testa, il rettangolo del registro sul fianco sinistro |
| Di spalle | la criniera sulla nuca e lo stemma della gilda sulla giubba |
| Accanto a Hagane | tutti e due grossi, ma Banri è più alto di 6 e ha le corna; Hagane è calvo e ha la mazza |
| Accanto al viandante | la torre del viandante è più alta, ma è di legno e colorata; Banri è tutto corpo |

## 3. Le proporzioni in voxel

**Taglia alta**: 39 alla cima della testa, **42** in cima al corno sinistro; 1,83 m in scena (1,97 con le corna).

| Punto | Pivot (x, y, z) |
|---|---|
| `pelvis` | (0, 19, 0) |
| `torso` (vita) | (0, 21, 0) |
| `head` (collo) | (0, 31, 0) |
| spalle | (±7, 28, 0) |
| gomiti | (±7, 23, 0) |
| polsi | (±7, 18, 0) |
| anche | (±2,5, 19, 0) |
| ginocchia | (±2,5, 11, 0) |
| caviglie | (±2,5, 3, 0) |

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Testa | 8 × 8 × 8 | da 31 a 39 |
| Arcata | 8 × 1 × 1 | sopracciglio unico e pesante, sopra gli occhi; ha il suo pivot e si inclina con le espressioni |
| Corno sinistro | 2 × 2 × 2, poi 1 × 1 × 1 | dalla fronte (x −2,5, y 39) in su, inclinato in avanti di 10°: cima a 42 |
| Corno destro, mozzo | 2 × 1 × 2 | a x +2,5, cima a 40; la cima è piatta e più scura, dove si è spezzato |
| Criniera | 6 × 5 × 2 | dalla cima della nuca fino al collo, dietro (z da +4 a +6) |
| Zanne | 1 × 1 × 1, due | sporgono dal labbro di sotto, ai lati della bocca |
| Petto | 12 × 6 × 6 | spalle squadrate |
| Vita · bacino | 6 × 1 × 4 · 10 × 2 × 4 | la vita stretta resta: il trapezio si legge meglio |
| Giubba senza maniche | guscio di 1 sul petto e sull'addome, fino a 2 sotto la vita | aperta davanti di 2, lo stemma della gilda dietro: 4 × 4, una montagna a tre gradini con una stella sopra |
| Braccia · avambracci | 3 × 7 × 3 · 3 × 5 × 3 | nude |
| Mani | 5 × 4 × 5 | grandi, da lavoro |
| Hakama (calzoni larghi) | cosce 4 × 8 × 4, stinchi 4 × 8 × 4 | più larghi delle gambe di 1, fino alla caviglia |
| Cintura di corda | 11 × 1 × 5 | in vita, col nodo a sinistra |
| Piedi | 4 × 3 × 6 | nei sandali di paglia (una suola alta 1) |
| Registro | 6 × 8 × 2 | sotto il braccio sinistro, figlio dell'avambraccio sinistro; la copertina sporge di mezzo voxel sulle pagine |
| Pennello | 1 × 6 × 1 | nell'osso dell'attrezzo, nella mano destra; di solito infilato nella cintura (nascosto in mano) |

## 4. La tavolozza

Il colore di riconoscimento è **la pelle**: tutto il resto è spento, come vuole la scheda Kijin.

| Parte | Colori | Nella tavolozza |
|---|---|---|
| Pelle, rosso mattone | #ac6a4d · #9a573f · #874835 · #713b2d | città, tegole 5 · 4 · 3 · 2 (NC-4) |
| Interno della bocca | #5a2f26 | città, tegole 1 |
| Occhi, gialli e accesi | #f5c56b · #e8a44a | città, vetro acceso 2 · 1 |
| Corna | #ddcbad · #cdb99a · #b09a7d | i toni di `cloth_linen` |
| Punta del corno sinistro, rottura del destro | #998e81 | `hair_grey`, il tono più scuro |
| Criniera e arcata | #d6d0c6 · #b9b3ac · #aa9e90 · #998e81 | `hair_grey` |
| Zanne | #ebdcc1 · #cdb99a | `cloth_linen` |
| Giubba | #567b84 · #466a74 · #3a5a64 · #2f4a53 | `cloth_blue` |
| Stemma della gilda | #ebdcc1 | `cloth_linen`, il più chiaro |
| Hakama | #565f6f · #48505f · #3b4250 | casa, ardesia 4 · 3 · 2 |
| Cintura di corda | #ebdcc1 · #ddcbad | `cloth_linen` |
| Sandali | #bba67f · #a68f69 · #8f7a58 | casa, tela 3 · 2 · 1 |
| Registro: copertina | #7d5033 · #653f28 · #4d2f1e | casa, cuoio 3 · 2 · 1 |
| Registro: pagine | #ece2c2 · #d8cba6 | casa, cera 2 · 1 |
| Pennello: manico e punta | #9f6e45 · #25252e | campo base, legno 3 · `hair_black` |

## 5. Le espressioni

| Espressione | Viso | Quando |
|---|---|---|
| `neutral` | arcata dritta, bocca chiusa con le zanne in vista | al banco, mentre legge |
| `happy` | occhi chiusi a mezzaluna, arcata su di 1, bocca larga | quando un gruppo torna, e quando ride |
| `surprised` | occhi grandi, arcata su di 1, bocca aperta di 2 | una run arrivata più in fondo del solito |
| `determined` | arcata giù di 1 al centro, bocca dritta | quando parla di una quest difficile |
| `sad` | arcata giù ai lati, occhi a metà | quando un gruppo non torna |
| `asleep` | occhi chiusi, bocca socchiusa | di notte, nella sua stanza |

L'arcata è un pezzo solo: si alza e si abbassa intera, o si piega al centro di 10° per `determined` e ai lati per
`sad`.

## 6. Le pose e le animazioni

| Animazione | Durata | Che cosa si muove |
|---|---|---|
| **fermo** | 3,2 s in ciclo | il busto sale e scende di 1 (respiro largo); a metà ciclo la mano destra sale a toccare il corno mozzo: spalla destra −100° in avanti, gomito −90°, poi torna. Il registro resta sotto il braccio sinistro |
| **parla** | 2,4 s in ciclo | il braccio sinistro si apre di 30° e porta il registro davanti al petto, aperto in piano (il registro ruota di 90° sull'avambraccio); l'indice destro scorre le righe (polso ±10°); la testa annuisce di 6° due volte |
| **lavora** | 3,0 s in ciclo | scrive nel registro: il pennello compare nella mano destra, il braccio destro fa tre tratti corti (gomito ±15°) sul registro aperto davanti al petto; poi alza il braccio destro sopra la testa (spalla −150°) per appendere un foglio alla bacheca e lo preme col palmo |
| **cammina** | 0,9 s in ciclo | quella del corpo base, col passo lungo dei Kijin; il registro sotto il braccio non dondola: il braccio sinistro oscilla di ±8° invece di ±20° |

Tutte le pose si fanno sulle ossa comuni; l'arcata ha il suo osso nella testa, il registro e il pennello stanno sulle
ossa del braccio.

## 7. In città: giorno e notte

- **Giorno**: al banco della gilda, girato verso la porta, la bacheca alla sua destra. Fa **lavora** finché nessuno
  gli parla.
- **Notte**: fino a metà notte alla locanda, al tavolo d'angolo, seduto (le gambe piegate a 90° alle anche e alle
  ginocchia), col registro chiuso sul tavolo; poi sale nella sua stanza sopra la gilda e dorme (`asleep`).

## 8. Che cosa offre

- **Nella MVP**: l'albero della classe (si apre parlandogli, PA-42) e il deposito personale (PA-35).
- **Dopo la MVP**: le quest della bacheca, con monete e oggetti come ricompensa, e le spedizioni della gilda (T-057).

## 9. Come parla

Voce bassa e lenta, frasi corte, dà del tu a tutti e chiama le squadre «i miei».

- «Siediti, prima. Poi mi racconti fin dove sei sceso.»
- «Il corno? L'ho lasciato al nono piano. Lui è rimasto, io no.»
- «Nessuno è tornato da quella stanza da tre settimane. Tu torni, intesi?»
