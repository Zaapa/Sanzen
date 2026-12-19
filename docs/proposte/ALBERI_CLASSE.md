# Gli alberi di Guerriero e Arciere — proposta per la persona (SNZ-346)

Stato: **approvata** dalla persona il 18/12/2026 (commento 2688), con D5 cambiata (§8); **nei dati** dalla seconda metà
della card, nel formato di SNZ-345 (§8). La pagina da leggere, con gli alberi disegnati, è
`mockups/proposte/snz-346.html`.

Fonti: ND-06 di `docs/NUOVA_DIREZIONE.md` (ramo `docs/snz-307`); D-90 e D-91 di `docs/REQUISITI.md` (stesso ramo); le
risposte della persona del 18/12/2026 (commento 2676 su SNZ-307): **PA-31** sì (2 classi base, albero di 6-8 nodi, 1
sottoclasse che è una classe a sé), **PA-37** sì (la morte dà la metà dei punti), **PA-39** «arma e armatura di base»;
le abilità di oggi in `docs/ABILITA_CLASSE.md` e in `gioco/dati/abilita.json`.

## 0. Che cosa il gioco sa già fare (e che cosa no)

| Cosa | C'è già | Dove |
|---|---|---|
| Statistiche che un nodo può cambiare | `max_health` (vita massima), `damage` (danno), `damage_reduction` (riduzione del danno), nei dati; modificatori `add` o `multiply` | `StatId`, `Stats` |
| Effetti delle abilità | `damage` (con `scale`), `heal`, `modifier` (a tempo), `knockback`, `taunt`, `guard_ally`, `burn`, `freeze` | `Core/Rules/Combat/Effects` |
| Forme dei bersagli | `self`, `melee_arc`, `projectile` (anche con `nocks`), `circle`, `ally` | `TargetShape`, `AbilityService` |
| Armi e armature | `iron_sword`, `forged_sword`, `plain_shield` (mischia); `short_bow`, `reinforced_bow` (distanza); `leather_armor`, `iron_breastplate`, `iron_helmet`, `iron_greaves`, `iron_bracers`, `leather_boots`, `copper_amulet` | `oggetti.json` |
| Proiettili | `arrow`, `fire_arrow`, `frost_arrow` | `proiettili.json` |

**Tutti i nodi e tutte le abilità qui sotto usano solo queste cose.** Non serve nessun effetto nuovo e nessuna forma
nuova. Servono invece, e sono già nelle card della nuova direzione (non in questa):

- l'albero nei dati, i nodi, i costi, i prerequisiti e una **fonte di modificatori «albero»** permanente (oggi le fonti
  sono `race`, `class`, `level`, `equipment`, `effect`): **ND-03**;
- i punti a fine run con la regola di §3: **ND-04**;
- la sottoclasse come classe con `parentClass` e il suo equipaggiamento base: **ND-07**, **ND-08** (PA-39).

Servono di nuovo, per le 4 abilità delle sottoclassi: **i gesti e gli effetti visivi** (le clip `cleave`, `rage`,
`aimed_shot`, `hunter_breath`, le icone) per il Voxel artist, e un **proiettile `aimed_arrow`** che è solo dati
(`arrow` con un altro `visual`). Fino ad allora le abilità funzionano coi gesti di oggi (§6).

## 1. Le regole comuni degli alberi

- Ogni classe base ha **7 nodi**: le 2 abilità di oggi (la prima già sbloccata, costo 0), **4 potenziamenti** e **1
  sottoclasse**.
- Ogni sottoclasse ha **4 nodi**: le sue 2 abilità (la prima già sbloccata) e 2 potenziamenti.
- Un potenziamento è un **modificatore permanente** di una delle tre statistiche, che vale **solo nelle run fatte con
  quella classe** (ND-03). La sottoclasse **non eredita** i potenziamenti della madre (domanda D5).
- I prerequisiti sono **tutti** obbligatori (un elenco «e», niente «o»).
- I punti di una classe si spendono solo nel suo albero; una run con la sottoclasse dà punti all'albero della sottoclasse.

## 2. Gli alberi

### 2.1 Guerriero (`warrior`) — 7 nodi, 27 punti in tutto

| Nodo (id) | Nome IT · EN | Tipo | Effetto | Costo | Richiede |
|---|---|---|---|---|---|
| `warrior_whirlwind` | Turbine · Whirlwind | abilità | sblocca `whirlwind` (già sbloccato) | 0 | — |
| `warrior_leap` | Balzo del protettore · Guardian Leap | abilità | sblocca `guardian_leap` | 3 | Turbine |
| `warrior_tough` | Tempra · Toughness | potenziamento | `max_health` add **+20** | 2 | Turbine |
| `warrior_edge` | Filo della lama · Keen Edge | potenziamento | `damage` multiply **+0,10** | 3 | Turbine |
| `warrior_hide` | Pelle d'acciaio · Steel Skin | potenziamento | `damage_reduction` add **+1** | 3 | Tempra |
| `warrior_tough2` | Tempra del veterano · Veteran's Toughness | potenziamento | `max_health` add **+20** | 4 | Pelle d'acciaio |
| `warrior_berserker` | Berserkr · Berserker | sottoclasse | sblocca la classe `berserker` | **12** | Balzo del protettore, Filo della lama |

Strada più corta alla sottoclasse: Balzo (3) + Filo della lama (3) + Berserkr (12) = **18 punti**.

### 2.2 Arciere (`archer`) — 7 nodi, 27 punti in tutto

| Nodo (id) | Nome IT · EN | Tipo | Effetto | Costo | Richiede |
|---|---|---|---|---|---|
| `archer_fire` | Freccia di fuoco · Fire Arrow | abilità | sblocca `fire_arrow` (già sbloccato) | 0 | — |
| `archer_frost` | Freccia di ghiaccio · Frost Arrow | abilità | sblocca `frost_arrow` | 3 | Freccia di fuoco |
| `archer_vigor` | Vigore · Vigor | potenziamento | `max_health` add **+15** | 2 | Freccia di fuoco |
| `archer_eye` | Occhio fermo · Steady Eye | potenziamento | `damage` multiply **+0,10** | 3 | Freccia di fuoco |
| `archer_leather` | Cuoio conciato · Tanned Leather | potenziamento | `damage_reduction` add **+1** | 3 | Vigore |
| `archer_eye2` | Occhio del falco · Hawk's Eye | potenziamento | `damage` multiply **+0,10** | 4 | Occhio fermo |
| `archer_hunter` | Cacciatore · Hunter | sottoclasse | sblocca la classe `hunter` | **12** | Freccia di ghiaccio, Occhio fermo |

Strada più corta alla sottoclasse: Ghiaccio (3) + Occhio fermo (3) + Cacciatore (12) = **18 punti**. L'arciere, che sta
lontano, prende meno vita e un secondo potenziamento del danno al posto della seconda vita.

### 2.3 Sottoclasse del Guerriero: Berserkr (`berserker`) — 4 nodi, 8 punti

**L'idea.** Il guerriero che lascia lo scudo: più danno, meno difesa, colpi larghi che spingono via. Dove il Guerriero
protegge i compagni, il Berserkr apre la strada. Non alza lo scudo (la classe non ha `guard`, come l'arciere).

- **Arma base**: `iron_sword` (spada di ferro). **Armatura base**: `leather_armor` (armatura di cuoio) e `iron_bracers`
  (bracciali di ferro). Niente scudo. Statistiche di classe come il Guerriero (stamina 100, 20 al secondo).

| Nodo (id) | Nome IT · EN | Tipo | Effetto | Costo | Richiede |
|---|---|---|---|---|---|
| `berserker_cleave` | Fendente devastante · Cleave | abilità | sblocca `cleave` (già sbloccato) | 0 | — |
| `berserker_rage` | Furia · Rage | abilità | sblocca `rage` | 3 | Fendente devastante |
| `berserker_thirst` | Sete di battaglia · Battle Thirst | potenziamento | `damage` multiply **+0,10** | 3 | Fendente devastante |
| `berserker_scars` | Cicatrici · Scars | potenziamento | `max_health` add **+20** | 2 | Fendente devastante |

**Fendente devastante** (`cleave`, R · LB + X): un colpo largo davanti, che spinge via.

```json
{ "id": "cleave", "targeting": { "shape": "melee_arc", "range": 2.4, "arcDegrees": 180 },
  "cooldownSeconds": 8, "staminaCost": 35,
  "effects": [ { "type": "damage", "scale": 2.0 }, { "type": "knockback", "metres": 1.5, "seconds": 0.25 } ] }
```

**Furia** (`rage`, F · LB + Y): per 8 s il danno sale della metà, ma si prende di più.

```json
{ "id": "rage", "targeting": { "shape": "self" }, "cooldownSeconds": 20, "staminaCost": 20,
  "effects": [ { "type": "modifier", "stat": "damage", "kind": "multiply", "value": 0.5, "durationSeconds": 8 },
               { "type": "modifier", "stat": "damage_reduction", "kind": "add", "value": -2, "durationSeconds": 8 } ] }
```

### 2.4 Sottoclasse dell'Arciere: Cacciatore (`hunter`) — 4 nodi, 8 punti

**L'idea.** L'arciere che lascia la magia degli elementi per il tiro preciso e la vita nei boschi: un colpo pesante
mirato con calma e un respiro che lo rimette in piedi e gli ferma la mano. Meno controllo, più danno su un bersaglio
solo; sa cavarsela da solo.

- **Arma base**: `short_bow` (arco corto). **Armatura base**: `leather_armor` (armatura di cuoio) e `leather_boots`
  (stivali di cuoio). Statistiche di classe come l'Arciere.

| Nodo (id) | Nome IT · EN | Tipo | Effetto | Costo | Richiede |
|---|---|---|---|---|---|
| `hunter_aimed` | Tiro mirato · Aimed Shot | abilità | sblocca `aimed_shot` (già sbloccato) | 0 | — |
| `hunter_breath` | Respiro del cacciatore · Hunter's Breath | abilità | sblocca `hunter_breath` | 3 | Tiro mirato |
| `hunter_hand` | Mano ferma · Steady Hand | potenziamento | `damage` multiply **+0,10** | 3 | Tiro mirato |
| `hunter_stride` | Passo leggero · Light Step | potenziamento | `max_health` add **+15** | 2 | Tiro mirato |

**Tiro mirato** (`aimed_shot`, R · LB + X): si incocca come le frecce di fuoco e di ghiaccio (un tiro solo); colpisce
due volte e mezzo una freccia normale e spinge indietro.

```json
{ "id": "aimed_shot", "targeting": { "shape": "projectile", "projectile": "aimed_arrow", "launchHeight": 1.5 },
  "cooldownSeconds": 10, "staminaCost": 40, "nocks": true,
  "effects": [ { "type": "damage", "scale": 2.5 }, { "type": "knockback", "metres": 1.5, "seconds": 0.2 } ] }
```

**Respiro del cacciatore** (`hunter_breath`, F · LB + Y): rende 20 di vita e per 6 s il danno sale di un terzo.

```json
{ "id": "hunter_breath", "targeting": { "shape": "self" }, "cooldownSeconds": 18, "staminaCost": 25,
  "effects": [ { "type": "heal", "amount": 20 },
               { "type": "modifier", "stat": "damage", "kind": "multiply", "value": 0.3, "durationSeconds": 6 } ] }
```

### 2.5 L'arma e l'armatura base delle classi base (PA-39)

| Classe | Arma base | Armatura base |
|---|---|---|
| Guerriero | `iron_sword` | `leather_armor`, `plain_shield` |
| Arciere | `short_bow` | `leather_armor` |
| Berserkr | `iron_sword` | `leather_armor`, `iron_bracers` |
| Cacciatore | `short_bow` | `leather_armor`, `leather_boots` |

## 3. La regola dei punti per run

Un gruppo nuovo `classPoints` in `parametri.json` (forma proposta, per ND-04):

| Campo | Valore | Che cosa conta |
|---|---|---|
| `perFloor` | 1 | Ogni **piano nuovo raggiunto** nella run (il passaggio dal piano N al N+1); al più 9 nel dungeon di 10 piani |
| `killsPerPoint` | 10 | 1 punto ogni 10 **nemici abbattuti**, per difetto; contano quelli abbattuti dal giocatore o dai compagni entro `progression.shareRadius` (15 m), come l'esperienza di oggi |
| `boss` | 5 | Il **boss** dell'ultimo piano vinto (RF-111; per quando ci sarà) |
| `exitBonus` | 2 | **Uscita viva** (estrazione dalla stanza di riposo, uscita dal piano 1, uscita dopo il boss), **solo se la run ha già dato almeno 1 punto** con piani, nemici o boss: entrare e uscire subito non dà niente |
| `deathShare` | 0,5 | **Morte** (anche divorati dal reset): la metà dei punti di piani, nemici e boss, per difetto; niente bonus d'uscita (PA-37, decisione della persona) |

Esempi di una run:

| Run | Piani nuovi | Nemici | Boss | Fine | Punti |
|---|---|---|---|---|---|
| Prima prova: piano 1 e 2 | 1 | 15 | — | uscita | 1 + 1 + 2 = **4** |
| Prima prova finita male | 1 | 15 | — | morte | (1 + 1) / 2 = **1** |
| Run media: fino al piano 4 | 3 | 35 | — | uscita | 3 + 3 + 2 = **8** |
| Morte al piano 4 | 3 | 35 | — | morte | (3 + 3) / 2 = **3** |
| Run buona: fino al piano 7 | 6 | 60 | — | uscita | 6 + 6 + 2 = **14** |
| Dungeon finito | 9 | 90 | sì | uscita | 9 + 9 + 5 + 2 = **25** |

I nemici per piano sono una stima: 8 stanze, il 60 % con nemici (`dungeon.floor`), circa 2 a stanza, quindi circa 10 a
piano. Con i numeri veri si ritoccano `killsPerPoint` e i costi (lista di collaudo, §5).

## 4. In quante run si sblocca la sottoclasse

Servono **18 punti** (la strada più corta, §2.1 e §2.2); l'albero intero della classe base ne costa **27**.

| Chi gioca | Le sue run | Sottoclasse (18 punti) | Albero intero (27 punti) |
|---|---|---|---|
| Chi comincia | una run da 4 e una morte da 1, alternate | **7 run** (4+1+4+1+4+1+4 = 19) | 11 run |
| Prudente | esce sempre presto, 4 a run | **5 run** | 7 run |
| Regolare | arriva al piano 4, 8 a run | **3 run** | 4 run |
| Esperto | arriva al piano 7, 14 a run | **2 run** | 2 run |
| Il dungeon intero | 25 a run | **1 run** | 2 run (27) |

Le sottoclassi costano 8 punti in tutto: con la sottoclasse si arriva all'albero intero in 1-2 run regolari. I punti
che un personaggio di oggi porta con sé (PA-37 (b): 1 punto per livello oltre il primo; al più 9) bastano per i due
potenziamenti più cari, non per la sottoclasse.

## 5. Lista di collaudo (per quando ci saranno i dati)

| Passi | Si deve vedere | Sarebbe un difetto |
|---|---|---|
| Personaggio nuovo, guerriero: entrare nel dungeon | Turbine c'è già (R); il Balzo no | Il Balzo si usa senza averlo sbloccato |
| Run fino al piano 2, 15 nemici, uscire dalla stanza di riposo | «Guerriero: +4 punti» | Punti diversi, o punti all'arciere |
| Entrare e uscire subito dal piano 1 | Nessun punto | +2 punti |
| Morire al piano 4 dopo circa 35 nemici | «+3 punti» (la metà, senza bonus d'uscita) | 0, o i punti interi |
| Sbloccare Berserkr con 18 punti e partire con lui | Spada e armatura di cuoio con bracciali, niente scudo; R = Fendente, F bloccato | Si alza lo scudo, o c'è il Turbine |
| Fendente in mezzo a tre goblin davanti | Tre numeri grandi, i goblin spinti via | Un goblin davanti senza numero |
| Furia, poi farsi colpire da un goblin | Danno nostro più alto, danno preso più alto per 8 s | Nessuna differenza, o dura per sempre |
| Cacciatore: Tiro mirato su un goblin a 15 m | Un numero grande, il goblin spinto indietro | Danno di una freccia normale |
| Respiro del cacciatore ferito | +20 vita, danno più alto per 6 s | Vita oltre il massimo |
| **Ritmo**: dieci run da principiante | Sottoclasse fra la quinta e l'ottava run, sentita come un traguardo | Arriva alla seconda run, o non arriva mai |
| **Equilibrio**: Berserkr e Guerriero con l'albero intero contro 5 goblin | Il Berserkr finisce prima ma rischia di più | Il Berserkr è meglio in tutto, o non serve a niente |

## 6. Che cosa serve per i dati (seconda metà della card)

- Il formato dell'albero, il campo `parentClass`, l'equipaggiamento base e il gruppo `classPoints` li fissano ND-03,
  ND-04, ND-07 e ND-08: i dati di questa card si scrivono nello schema che quelle card mettono in `docs/ARCHITETTURA.md`.
- `classi.json`: due voci nuove, `berserker` (`parentClass: "warrior"`, `tags: ["melee"]`, niente `guard`) e `hunter`
  (`parentClass: "archer"`, `tags: ["ranged"]`), con `abilities` nell'ordine dei tasti.
- `abilita.json`: `cleave`, `rage`, `aimed_shot`, `hunter_breath` (§2.3, §2.4). `proiettili.json`: `aimed_arrow`.
- `testi.csv`: i nomi e le descrizioni dei 22 nodi, delle 2 classi e delle 4 abilità, IT ed EN.
- **Gesti e visivi** (card per il Voxel artist, da proporre): clip `cleave` e `rage` del guerriero, la posa del tiro
  mirato, il proiettile `aimed_arrow`, 4 icone d'abilità. Fino ad allora: `cleave` col gesto del colpo base, `rage` e
  `hunter_breath` senza gesto, `aimed_arrow` col visivo della freccia.

## 7. Le domande per la persona

| # | Domanda | Proposta |
|---|---|---|
| D1 | Quale abilità è **già sbloccata** all'inizio? | Guerriero: **Turbine** (serve anche da soli; il Balzo serve coi compagni). Arciere: **Freccia di fuoco** |
| D2 | La sottoclasse del Guerriero: **Berserkr** (attacco, senza scudo) o **Sentinella** (ancora più difesa, scudo pesante)? | **Berserkr**: è diverso dal Guerriero, che già protegge |
| D3 | La sottoclasse dell'Arciere: **Cacciatore** con l'arco di oggi o **Balestriere** con una balestra nuova (modello, animazione e ricarica nuovi: una card in più)? | **Cacciatore**: non serve niente di nuovo oltre ai gesti |
| D4 | Il ritmo: la sottoclasse in **5-7 run** per chi comincia (costo 12, 18 punti in tutto)? | **Sì**; si ritocca giocando |
| D5 | I potenziamenti della classe madre valgono **anche con la sottoclasse**? | **No**, come dice ND-03: ogni classe ha il suo albero; la sottoclasse si fa crescere in 1-2 run |

## 8. Come è entrata nei dati (seconda metà, 18/12/2026)

- **Le risposte**: D1 Turbine e Freccia di fuoco già sbloccate; D2 Berserkr; D3 Cacciatore; D4 sì; **D5 cambiata**: i
  potenziamenti sbloccati nell'albero della classe madre valgono anche nelle run con la sottoclasse (`parent` in
  `classi.json`, SNZ-345). Le descrizioni dei potenziamenti di Guerriero e Arciere lo dicono («nelle run da Guerriero e da
  Berserkr»). I valori restano quelli approvati.
- **La prima abilità non è un nodo.** Il formato di SNZ-345 vuole `cost` da 1: l'abilità già sbloccata è il primo posto di
  `abilities` e nessun nodo la sblocca; un'abilità di `abilities` è bloccata finché il nodo che la nomina non è sbloccato
  (regola per chi scrive il codice, ND-05). Così gli alberi hanno **6 nodi** (Guerriero, Arciere, 27 punti ciascuno) e
  **3 nodi** (Berserkr, Cacciatore, 8 punti ciascuno); i nodi senza prerequisiti sono quelli che richiedevano la prima
  abilità.
- **Nei dati**: `classi.json` (alberi, `berserker` e `hunter` con `parent`), `abilita.json` (`cleave`, `rage`,
  `aimed_shot`, `hunter_breath`), `proiettili.json` (`aimed_arrow`, con `standIn` `arrow`), `testi.csv` (IT ed EN).
- **Non ancora nei dati, perché lo schema non li ha** (campi sconosciuti fermano l'avvio): l'arma e l'armatura base delle
  classi (§2.5, ND-08 / SNZ-349) e il gruppo `classPoints` di `parametri.json` (§3, SNZ-347). I valori sono quelli di §2.5 e
  §3.
