# Scheda — Marugoro, lo chef della locanda

> **Proposta del Character designer, 18/12/2026, card SNZ-309, da approvare** (`NPC-CITTA.md`, NC-1, NC-3, NC-5).
> Tanuki, taglia bassa, come nella scheda della razza (`docs/proposte/PERSONAGGI-TANUKI.md`, sul ramo dei
> personaggi). Davanti **−z**, sinistro **−x**; misure in voxel a 1/16 m.

## 1. Chi è e che ruolo ha nel gioco

**Marugoro** («il tondo») ha aperto la locanda il giorno in cui ha capito che chi torna dal dungeon ha due bisogni,
un letto e una zuppa, e che lui sapeva fare benissimo la seconda. Il letto è venuto dopo.

- **Che cosa fa**: è **l'oste della locanda** (PA-36, NC-5): i quattro letti dove una partita comincia, dove si
  rinasce e dove si dorme prima dell'hub. Dopo la MVP **cucina pasti** che danno bonus per la run, con la carne e il
  pesce che si portano dal dungeon (DIR-04: la carne di un lupo raro, cucinata da lui, dà dei bonus); **compra**
  carne, pesce e ingredienti. Quando ci sarà il job dello chef (PA-32) è il suo maestro.
- **Dove si incontra**: di giorno in cucina, dietro il bancone; di notte al bancone, poi sulla panca accanto al
  focolare.
- **Che cosa deve far capire**: che la città è casa. È il primo NPC che un giocatore vede quando apre gli occhi.
- **Carattere**: gioviale, chiacchierone, generoso fino a rimetterci; assaggia tutto due volte; dopo pranzo si
  appisola in piedi. Batte la pancia quando è contento, come un tamburo.

## 2. La sagoma

**Basso e tondo, una testa grande con le guance di pelo e due orecchie tonde, la pancia che sporge sotto il
grembiule, una coda grossa ad anelli che pende in basso, la fascia rossa annodata in fronte con le code che
sporgono dietro, e un grande mestolo in mano.**

| Prova | Che cosa deve dire |
|---|---|
| Di fronte, a un colore | testa grande con due semicerchi sopra, la pancia che allarga il busto, il mestolo che sale sopra la spalla |
| Di spalle | la coda che pende verso il basso e si arriccia in fondo, le due code della fascia |
| Di fianco | la pancia davanti e la coda dietro: un fagiolo |
| Accanto a Kawata | Kawata ha il guscio dietro e niente coda; Marugoro la pancia davanti e la coda |

## 3. Le proporzioni in voxel

**Taglia bassa**: 32 alla cima della testa (la testa con le guance è alta 9), **34** con le orecchie; 1,59 m in scena.

| Punto | Pivot (x, y, z) |
|---|---|
| `pelvis` | (0, 13, 0) |
| `torso` | (0, 15, 0) |
| `head` | (0, 23, 0) |
| spalle · gomiti · polsi | (±5, 20, 0) · (±5, 17, 0) · (±5, 13, 0) |
| anche · ginocchia · caviglie | (±2,5, 13, 0) · (±2,5, 8, 0) · (±2,5, 2, 0) |
| coda (`tail`), figlia del bacino | (0, 13, +2,5) |
| attrezzo (il mestolo), figlio della mano destra | (5, 10, 0) |

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Testa con le guance | 10 × 9 × 8 | da 23 a 32; le guance di pelo sporgono di 1 ai lati |
| Maschera | nella texture | la mascherina scura attorno agli occhi, righe 3-6 |
| Orecchie | due, 3 × 2 × 2 | tonde, in cima ai lati, fino a 34 |
| Naso | 2 × 2 × 2 | scuro, in punta al muso |
| Fascia in fronte | 11 × 2 × 9 | sopra gli occhi; il nodo dietro con due code 1 × 3 × 1 che sporgono di 2 |
| Petto | 8 × 4 × 5 | spalle strette |
| Pancia | 10 × 3 × 7 | sporge di 2 davanti e di 1 ai lati; scende fino al bacino, senza vita stretta |
| Bacino | 10 × 2 × 5 | |
| Giubba da cuoco | guscio di 1 sul petto e sulle braccia | incrociata davanti, maniche fino al gomito |
| Grembiule | 8 × 9 × 1 | dalla pancia alle ginocchia, legato dietro |
| Braccia · mani | 3 × 3 × 3, 3 × 4 × 3 · 4 × 3 × 4 | corte; le mani del base, che sembrano grandi |
| Cosce · stinchi · piedi | 3 × 5 × 3 · 3 × 5 × 3 · 3 × 3 × 5 | nei sandali |
| Coda | 4 × 4 × 9, in tre segmenti di 3 | pende all'indietro e in giù di 35°, con tre anelli scuri; la punta si arriccia in su di 1 |
| Mestolo | manico 1 × 14 × 1, coppa 3 × 2 × 3 | dritto in su dalla mano destra, la coppa sopra la spalla |

## 4. La tavolozza

Il colore di riconoscimento è **la fascia rossa**. Tutto il resto è di terra e di tela.

| Parte | Colori | Nella tavolozza |
|---|---|---|
| Pelo (testa, guance, orecchie, braccia, gambe, coda) | #715542 · #604737 · #4f3a2e · #3a2a22 | `hair_brown` |
| Maschera, anelli e punta della coda | #25252e · #1b1c22 | `hair_black` |
| Interno delle orecchie, muso | #ebdcc1 · #ddcbad | `cloth_linen` |
| Naso | #1b1c22 | `hair_black` |
| Occhi | #a5662c · #653f28 | `eyes_brown` |
| Fascia in fronte | #a33b48 · #832839 · #651c2c | `cloth_red` |
| Giubba | #466a74 · #3a5a64 · #2f4a53 | `cloth_blue`, i toni scuri |
| Grembiule | #ece2c2 · #d8cba6 | casa, cera |
| Sandali | #bba67f · #a68f69 | casa, tela |
| Mestolo | #c39362 · #b18051 · #9f6e45 | campo base, legno 5 · 4 · 3 |

## 5. Le espressioni

Parla col viso, con le orecchie e con la coda.

| Espressione | Viso | Corpo |
|---|---|---|
| `neutral` | occhi aperti, bocca chiusa all'insù | coda ferma |
| `happy` | occhi chiusi a mezzaluna, bocca aperta | la coda scodinzola di ±15° |
| `surprised` | occhi grandi, bocca tonda | la coda si alza dritta, −30° |
| `disgusted` | occhi stretti, la lingua fuori | quando assaggia qualcosa che non va |
| `tired` | occhi a metà | la testa ciondola, dopo pranzo |
| `asleep` | occhi chiusi | seduto sulla panca, le mani sulla pancia |

## 6. Le pose e le animazioni

| Animazione | Durata | Che cosa si muove |
|---|---|---|
| **fermo** | 3,0 s in ciclo | il mestolo dritto in mano; il busto respira di 1; la coda dondola di ±6°; a fine ciclo la mano sinistra batte due volte sulla pancia (spalla sinistra −30°, gomito −70°) |
| **parla** | 2,2 s in ciclo | appoggia il mestolo sulla spalla destra (spalla −20°, gomito −110°); la mano sinistra si apre verso chi parla (spalla −60° in fuori); la testa si inclina di 10° e annuisce; la coda scodinzola di ±10° |
| **lavora** | 3,0 s in ciclo | mescola la pentola davanti a sé: il mestolo giù (spalla destra −40°), la mano destra gira in tondo (±20° in avanti e di lato, sfasati di un quarto); al terzo giro porta il mestolo alla bocca (spalla −90°, gomito −120°), assaggia, la testa si piega indietro di 10° e la coda scodinzola |
| **cammina** | 0,7 s in ciclo | quella delle razze basse; la pancia non si muove, la coda dondola di ±10° in opposizione ai passi |

## 7. In città: giorno e notte

- **Giorno**: in cucina, dietro il bancone della locanda, fa **lavora**; quando un giocatore si avvicina fa **parla**.
- **Notte**: al bancone, fino a metà notte, fa **fermo** e **parla** (serve la cena); a notte fonda dorme seduto
  sulla panca accanto al focolare (`asleep`, le gambe piegate a 90°, le mani sulla pancia). Chi si sveglia alla
  locanda la mattina lo trova già in cucina.

## 8. Che cosa offre

- **Nella MVP** (PA-36, se resta com'è proposta): la locanda e i suoi letti; parlandogli si sa qual è il proprio.
- **Dopo la MVP**: i pasti che danno bonus per la run, cucinati con la carne e il pesce del dungeon; compra carne,
  pesce e ingredienti; è il maestro del job dello chef (PA-32).

## 9. Come parla

Allegro, a raffica, con le mani; chiama tutti «pancia vuota».

- «Pancia vuota! Sei tornato! Siediti, la zuppa è quasi pronta. Quasi.»
- «Carne di lupo del quinto piano? Dammela, e domani scendi con le gambe di un cervo.»
- «Il tuo letto è il secondo a sinistra. Non quello che russa: quello è del viandante di stanotte.»
