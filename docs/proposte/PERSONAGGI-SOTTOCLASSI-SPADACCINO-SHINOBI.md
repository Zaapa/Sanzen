# Sottoclassi — Spadaccino e Shinobi

> **Correzioni da `PERSONAGGI-SOTTOCLASSI-INSIEME.md`:** «subito» vuol dire passivo e sanzen fatti con ciò che c'è o in forma provvisoria, la maestria può aspettare (SI-1); al più 2 alleati evocati per giocatore (SI-5); i sistemi e le statistiche prendono i nomi unici della tabella §4, in snake_case (SI-6); i colori mancanti vanno nella card unica della tavolozza (SI-7).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Sviluppa le righe delle sottoclassi della scheda
> `PERSONAGGI-SPADACCINO-SHINOBI.md` (approvata il 13/12/2026: §2.6, §2.7, §3.6, §3.7, SP-6, SP-7, SH-7, SH-8),
> con le regole comuni **SC-1 … SC-8** di `PERSONAGGI-SOTTOCLASSI.md`, che qui si citano e non si riscrivono.
> Valgono CI-1 … CI-8 (`PERSONAGGI-CLASSI-INSIEME.md`) e JI-4 (`PERSONAGGI-JOB-INSIEME.md`). I **numeri** sono del
> Game designer: quelli qui sotto sono **indicativi**. Coordinate nelle convenzioni del `.bbmodel` (PA-R9).
> Le decisioni sono **SSP-1 … SSP-8** (Spadaccino) e **SSH-1 … SSH-9** (Shinobi), in §6; i dubbi in §7.
>
> **Correzioni alla scheda della classe**, ognuna col suo motivo (§5): la Danza delle due lame diventa un tasto
> suo invece di cambiare l'attacco base; la seconda lama diventa un oggetto da equipaggiare; il simbolo della
> Danzalame passa dal vortice alla croce; il Sabotatore lascia il Fumogeno, che diventa l'aspetto del Velo
> d'ombra dell'Assassino; il simbolo del Sabotatore passa dalla nuvola al chiodo.

## 0. Da dove si parte

| Che cosa | Oggi | Fonte |
|---|---|---|
| Le forme | `self` e `melee_arc` nel codice; `projectile` con SNZ-20; `circle` nominata in ARCHITETTURA | `TargetShape.cs`, ARCHITETTURA |
| Gli effetti | `damage` (con `scale`), `heal`, `modifier` | `abilita.json`, `Effects/` |
| Le statistiche | `max_health`, `damage`, `damage_reduction`; la velocità (`speed`) con SNZ-115 | `StatId.cs` |
| Le sottoclassi nei dati | `subclasses` in `classi.json`: modificatori, abilità, livello di scelta; la sottoclasse è una fonte in più (A-18) | ARCHITETTURA, T-052 |
| Che cosa chiede già la classe | Spadaccino: lo scatto `dash` e il danno lungo il percorso (Taglio di passaggio). Shinobi: `projectile` (Kunai), il `modifier` sul nemico colpito (Metsubushi), `speed` (CL-6) | scheda della classe §5 |

Quindi una via è «subito» (SC-2) se usa solo questi. Le due vie «subito» qui sotto hanno una **versione
provvisoria** fatta con questi, come l'Affondo e la Lama rapida della classe; la versione piena arriva col sistema
condiviso, cambiando solo i dati.

**Come si legge un'abilità.** Ogni abilità è scritta come dato, nella forma di `abilita.json`: la forma
(`targeting.shape`), il lato (`affects`, CI-2: `enemies` se manca), gli effetti e l'eventuale secondo tempo
(`then`, CI-3). I campi dei sistemi che ancora non ci sono (la carica, la catena, la zona posata, il velo, il lato
del colpo, più proiettili) hanno qui un **nome di lavoro** (`charge`, `chain`, `zone`, `veil`, `backScale`,
`count`): il nome vero lo fissa il confronto (`PERSONAGGI-SOTTOCLASSI-INSIEME.md`), uguale per tutte le vie che
usano lo stesso sistema (SC-8).

## 1. Le fasce

Il colore della fascia è **della classe** (CI-6); il simbolo, in chiaro, è della via; la nappa della maestria ha il
colore del simbolo (SC-5). Tutti i colori qui sotto sono in `gioco/asset/modelli/tavolozza.json`.

| Classe | Colore della fascia | Via | Simbolo e nappa |
|---|---|---|---|
| Spadaccino | **blu notte** #27364f («casa, tappeto blu 1») | Ronin | ocra chiaro #e0c07c («casa, ricamo 2») |
| | | Danzalame | acciaio chiaro #b4bac3 («città, ferro chiaro 4») |
| Shinobi | **scuro** #4b4753 («dungeon, stipite 1») | Assassino | grigio cenere #bfb5a7 («città, pietra chiara 5») |
| | | Sabotatore | arancio #e09746 («campo base, foglie arancio 5») |

- Il blu notte di CI-6 non aveva un codice: propongo #27364f. Lo scuro di CI-6 (#473e4a) è della tavolozza di
  STILE-VOXEL §4.1, non di `tavolozza.json`: il tono più vicino che c'è è #4b4753 (§7, dubbio 1).
- **L'arancio del Sabotatore c'è già** in `tavolozza.json`, non emissivo (#e09746): la domanda aperta §8.1 della
  scheda della classe si chiude senza un colore nuovo. Non si confonde col Taiko: lì l'arancio (#cf7a35) è tutta
  la fascia, qui è un simbolo piccolo su una fascia scura.

## 2. Spadaccino — Ronin e Danzalame

La maestra è **Sumire** (SP-1). Il suo dojo ha il pavimento di legno consumato e un manichino di paglia su un palo.

**La via «subito» dello Spadaccino è il Ronin** (SC-2): con la versione provvisoria dello Iai usa solo
`melee_arc`, `damage`, `modifier` e `speed`. La Danzalame aspetta la catena.

### 2.1 Ronin

**Chi è.** Lo spadaccino senza padrone, che ha smesso di duellare per mestiere e combatte una volta sola, quando
serve. Tiene la lama **nel fodero** fino all'ultimo: chi lo guarda non sa quando colpirà. Poi la lama esce, taglia
e torna dentro, e il suono del fodero che si chiude arriva dopo il colpo.

**La frase (SC-4).** «Un colpo solo. Il resto è attesa.»

**Il gesto del maestro (SC-3).** Sumire sta davanti al manichino, la lama nel fodero, gli occhi chiusi. Un solo
taglio orizzontale, e la lama è già dentro; un attimo dopo la testa di paglia del manichino scivola via.
Animazione `sanzen_ronin`: busto fermo, solo il braccio destro (pivot alla spalla) fa mezzo giro; la sinistra
non lascia il fodero.

**Il passivo.** `modifier` permanente su `damage`, **+5 %** (indicativo). È il colpo che pesa di più.

**L'abilità del sanzen: Iai (`iai`).** Si tiene premuto: la katana torna nel fodero (se era in mano) e il Ronin
carica, camminando piano. Lasciando: un taglio largo davanti, che fa più male quanto più ha caricato. Usa
**le abilità a carica** (CI §2), lo stesso sistema del *Tiro teso* del Tiratore.

```json
{ "id": "iai", "cooldownSeconds": 6,
  "charge": { "minSeconds": 0.3, "maxSeconds": 1.5, "scaleAtMax": 3.0, "moveScale": 0.4 },
  "targeting": { "shape": "melee_arc", "range": 2.6, "arcDegrees": 140, "affects": "enemies" },
  "effects": [ { "type": "damage", "scale": 1.2 } ] }
```

- Lasciato prima di `minSeconds` è un colpo normale (`scale` 1,2); a carica piena vale `scaleAtMax`.
- Mentre carica cammina più piano (`moveScale`), si gira con la mira, non corre e non usa altre abilità.
- **Versione provvisoria, finché non c'è la carica**: lo stesso arco con `scale` **2,4** e ricarica 8 s, a un tocco.
  Quando la carica arriva, si aggiunge il blocco `charge` nei dati.
- **La lama nel fodero è uno stato del modello**: si vede, non cambia le regole (SP-6). Senza katana (CI-4) lo Iai
  si fa a mano tesa, di taglio, e fa il danno a mani nude.

**L'abilità della maestria: Zanshin (`zanshin`).** *Zanshin* è la mente che resta in guardia dopo il colpo. Il
Ronin fa mezzo passo indietro con la mano sull'elsa: per qualche secondo subisce meno danno e si muove più svelto.
Completa lo Iai: colpo, poi fuori portata, senza diventare un difensore.

```json
{ "id": "zanshin", "cooldownSeconds": 14,
  "targeting": { "shape": "self" },
  "effects": [ { "type": "modifier", "stat": "damage_reduction", "value": 0.25, "seconds": 3 },
               { "type": "modifier", "stat": "speed", "value": 0.2, "seconds": 3 } ] }
```

Solo forme ed effetti che ci sono, più `speed` di SNZ-115, che la classe chiede già.

**Il simbolo (SC-6): la mezzaluna.** Una curva **aperta**, vuota dentro, aperta a destra.

```
. # # .
# . . .
# . . .
. # # .
```

**L'arma della via (SC-7).** Nessuna: il Ronin usa la katana e il fodero della classe (`arma_katana`, `mod_saya`,
SP-3). Non aggiunge famiglie ai `tags`.

**Pose ed espressioni.**

| Animazione | Parti rigide e pivot | Espressione |
|---|---|---|
| `iai_charge` | busto abbassato di 1 e girato di 20° a sinistra (pivot al `pelvis`); la destra sull'elsa (spalla e gomito piegati); la sinistra tiene il fodero e col pollice spinge la *tsuba* di 1 voxel fuori; si tiene finché si carica | occhi chiusi, bocca chiusa |
| `iai_release` | la destra estrae e taglia in orizzontale da sinistra a destra (pivot alla spalla, 140°); in 4 fotogrammi la lama torna nel fodero; il fodero (`mod_saya`) ruota di 10° indietro e torna | occhi aperti di colpo, sguardo fermo |
| `zanshin` | mezzo passo indietro (gamba destra, pivot all'anca); busto dritto, testa alta; la destra resta sull'elsa | sguardo fermo, bocca chiusa |
| `idle_ronin` | come `idle_swordsman` (SP-1), ma la katana è **sempre nel fodero** a riposo e la *tsuba* non si muove | occhi socchiusi |

### 2.2 Danzalame

**Chi è.** Chi ha imparato la spada ballando nelle feste dei templi, prima che nei dojo: due lame, una per mano, e
ogni colpo prepara il seguente. Non si ferma davanti al nemico: gli gira intorno, sempre **davanti a lui**.

**La frase (SC-4).** «Ogni colpo apre la porta al seguente.»

**Il gesto del maestro (SC-3).** Sumire prende una seconda lama dalla rastrelliera, fa tre tagli sul manichino senza
fermarsi e chiude con le due lame incrociate a X davanti al petto. Animazione `sanzen_danzalame`: le due braccia
si muovono a turno (pivot alle spalle), il busto gira di 30° a ogni colpo (pivot al `pelvis`).

**Il passivo.** `modifier` permanente su `speed`, **+5 %** (indicativo): il passo della danza.

**L'abilità del sanzen: Danza delle due lame (`blade_dance`).** Un tasto suo. Premuto a ritmo, dentro la finestra,
fa tre colpi diversi; il terzo è un doppio taglio a X che fa più male. Usa **la catena** (CI §2), lo stesso sistema
dell'Elementalista.

```json
{ "id": "blade_dance", "cooldownSeconds": 4,
  "chain": { "windowSeconds": 0.6, "steps": [
    { "targeting": { "shape": "melee_arc", "range": 2.0, "arcDegrees": 70 },  "effects": [ { "type": "damage", "scale": 0.8 } ] },
    { "targeting": { "shape": "melee_arc", "range": 2.0, "arcDegrees": 70 },  "effects": [ { "type": "damage", "scale": 0.8 } ] },
    { "targeting": { "shape": "melee_arc", "range": 2.2, "arcDegrees": 90 },  "effects": [ { "type": "damage", "scale": 1.8 } ] } ] } }
```

- Se la finestra scade, la catena ricomincia dal primo colpo e parte la ricarica.
- Colpisce **davanti** (90° al più): non si pesta col Lanciere, che spazza a 360° (§2.6 della classe).

**L'abilità della maestria: Nagare (`nagare`).** *Nagare*, «la corrente». Uno scatto corto **di lato**, intorno al
nemico, con un taglio lungo il percorso. Se arriva dentro la finestra della Danza, il colpo dopo è il **terzo**
della catena.

```json
{ "id": "nagare", "cooldownSeconds": 7,
  "targeting": { "shape": "self" },
  "effects": [ { "type": "dash", "direction": "side", "distance": 3.0 } ],
  "then": { "targeting": { "shape": "melee_arc", "range": 1.8, "arcDegrees": 120 },
            "effects": [ { "type": "damage", "scale": 1.0 } ] } }
```

- È il `dash` e il danno lungo il percorso che la classe chiede già per il Taglio di passaggio, con la direzione
  di lato (data). Finché il danno lungo il percorso non c'è, il secondo tempo è l'arco all'arrivo, come sopra.
- Il salto al terzo colpo è un aggancio della catena: se il Game designer non lo vuole, Nagare resta uno scatto
  che taglia.

**Il simbolo (SC-6): la croce delle due lame.** Due diagonali che si incrociano: **piena al centro**, simmetrica. Contro
la mezzaluna, che è una curva aperta da una parte sola.

```
# . . #
. # # .
. # # .
# . . #
```

**L'arma della via (SC-7): la seconda lama, `mod_wakizashi`.**

- **Misure** (SP-7, invariate): **13** voxel; impugnatura 4, *tsuba* 3 × 3 × 1, lama 8 di sezione 1 × 2, curva di 1
  negli ultimi 4.
- **Dove sta**: in mano sul `socket_mano_secondaria`; a riposo sul `socket_fodero`, **sopra** la katana.
- **Che cos'è** (corregge SP-7): un **oggetto suo**, della famiglia nuova **`wakizashi`**, che la Danzalame aggiunge
  ai `tags`. Si equipaggia nel posto **`offhand`** (CI §2, quello dello scudo di Guardiano e Paladino). Con la
  seconda lama la katana passa a una mano (SP-7).
- **Chi la fa** (JI-4): il **Fabbro**, perché è una lama. In città si vende una «Wakizashi di ferro» di base.
- **Senza la seconda lama** (CI-4) la Danza si fa con la sola katana, a una mano: il terzo colpo sono due diagonali
  di fila invece della X, col danno della sola katana.
- **Tavolozza**: lama #939aa5 e filo #b4bac3 («città, ferro chiaro 3» e «4»); dorso #5b606b («ferro chiaro 1»);
  *tsuba* #2a2b33 («dungeon, ferro 2»); fasciatura dell'impugnatura nel colore primario dei vestiti, come la
  katana (§7, dubbio 2: la katana usa i colori di STILE-VOXEL).

**Pose ed espressioni.**

| Animazione | Parti rigide e pivot | Espressione |
|---|---|---|
| `dance_1` | la katana nella destra taglia in diagonale dall'alto a destra (pivot alla spalla destra); la sinistra con la wakizashi resta indietro | sguardo fermo |
| `dance_2` | la wakizashi taglia in orizzontale da sinistra a destra (pivot alla spalla sinistra); il busto gira di 30° (pivot al `pelvis`) | sguardo fermo |
| `dance_3` | le due lame scendono insieme e si incrociano a X davanti al petto, poi si aprono (due spalle, in specchio) | occhi stretti, bocca aperta di 1 |
| `nagare` | busto basso e inclinato verso la direzione dello scatto; le due lame basse e indietro; all'arrivo la lama esterna taglia | occhi stretti |
| `idle_danzalame` | come `idle_swordsman`, ma con le due else al fianco e le due mani **vuote, rilassate**; ogni tanto un passo di lato e ritorno | il mento alto, mezzo sorriso (bocca di 2 voxel in su ai lati) |

## 3. Shinobi — Assassino e Sabotatore

Il maestro è **Kagerō** (SH-1). Il manichino del suo dojo è **appeso e gira** (§3.1 della classe): si volta verso chi
gli sta davanti.

**La via «subito» dello Shinobi è il Sabotatore** (SC-2): con le versioni provvisorie del Makibishi e del Ventaglio
usa solo `melee_arc`, `damage`, il `modifier` sul nemico colpito e `speed`, che la classe chiede già. L'Assassino
aspetta la furtività e il colpo alle spalle, che servono solo a lui.

### 3.1 Assassino

**Chi è.** Chi il villaggio manda quando nessuno deve sapere chi è stato. Getta un fumogeno ai piedi, sparisce dagli
occhi dei nemici per pochi secondi e riappare **dietro** a quello che ha scelto.

**La frase (SC-4).** «Chi non ti vede non si difende.»

**Il gesto del maestro (SC-3).** Kagerō schiaccia un fumogeno sul pavimento; il fumo copre il suo posto e lui
riappare dietro il manichino appeso, che non si è girato, e gli tocca la schiena con due dita. Animazione
`sanzen_assassino`: il braccio destro scende di scatto (pivot alla spalla), il modello sparisce per 1 secondo e
ricompare dietro al manichino col busto piegato.

**Il passivo.** `modifier` permanente su `damage`, **+5 %** (indicativo). **Non tocca la percezione dei nemici**:
quella è dell'Elfo (EL-1) e del Velo, e non deve diventare un terzo pezzo.

**L'abilità del sanzen: Velo d'ombra (`shadow_veil`).** Per qualche secondo i nemici **non lo vedono**, anche quelli
che già lo inseguono. Usa **la furtività** (CI §2), sulla percezione del cervello `chaser` (T-021).

```json
{ "id": "shadow_veil", "cooldownSeconds": 18,
  "targeting": { "shape": "self" },
  "effects": [ { "type": "veil", "seconds": 4 } ] }
```

- **Si rompe** quando l'Assassino fa danno a qualcuno, o quando lo subisce. Finisce comunque dopo `seconds`.
- **Che cosa fanno i nemici.** Chi lo inseguiva **lo perde**: va al punto dove l'ha visto l'ultima volta e poi
  rinuncia, come nel `chaser` di oggi. Se vede un altro giocatore, insegue quello.
- **Velato non vuol dire intoccabile.** Un attacco ad area o un proiettile già lanciato lo colpiscono se lo trovano:
  il Velo toglie la vista, non il corpo. E un colpo che lo prende rompe il Velo.

**In coop.** Il Velo è uno stato del giocatore, come un `modifier`: lo tiene chi decide le regole (l'ospite) e
arriva a tutti. La percezione dei nemici gira lì, quindi non c'è niente da nascondere ai client.

| Chi guarda | Che cosa vede |
|---|---|
| Lui stesso | il suo personaggio **scurito** (tinto verso #2e3440, «casa, ardesia 1») con fili di fumo grigio (#9c9286, «città, pietra chiara 3») che salgono dai piedi; un'icona dell'occhio chiuso sulla barra delle abilità, col tempo che resta |
| I compagni | **lo stesso**: lo vedono sempre, scurito e col fumo, col nome e la barra della vita al loro posto. Nessuno perde di vista un compagno |
| I compagni, con le loro abilità | lo trovano come sempre: una cura o un'aura per gli alleati (`affects: allies`) lo prende anche velato |
| I nemici | nessun segno: lo ignorano. Il nemico che lo stava inseguendo gira la testa a cercarlo |

Lo scurito e il fumo sono **uguali per tutti** di proposito: l'invisibilità vera serve solo contro i nemici, e
loro non guardano lo schermo. Una conseguenza da sapere: col Velo i nemici **passano ai compagni**. È voluto, ed è
il motivo per cui l'Assassino ha la ricarica più lunga delle quattro vie.

**L'Assassino e l'Elfo (EL-1, §3.7 della classe).** Restano due cose diverse e si sommano senza moltiplicarsi:

| | Elfo (EL-1) | Velo d'ombra |
|---|---|---|
| Quando | sempre | 4 s, a comando, con la ricarica |
| Che cosa | il raggio in cui un nemico **se ne accorge** è più corto | i nemici **non lo vedono affatto**, anche se lo inseguono |
| Insieme | durante il Velo il passivo dell'Elfo non conta; quando il Velo finisce, i nemici lo ritrovano col **raggio corto** dell'Elfo | |

Né la classe né il passivo dell'Assassino toccano il raggio: lo Shinobi resta non furtivo (SH-2).

**L'abilità della maestria: Colpo alle spalle (`backstab`).** Un affondo corto, al rovescio, che fa **molto** più male
se arriva da dietro al nemico. Usa **il colpo alle spalle** (CI §2, solo dell'Assassino).

```json
{ "id": "backstab", "cooldownSeconds": 5,
  "targeting": { "shape": "melee_arc", "range": 1.4, "arcDegrees": 40, "affects": "enemies" },
  "effects": [ { "type": "damage", "scale": 1.2, "backScale": 3.0, "backArcDegrees": 120 } ] }
```

- «Da dietro» vuol dire: l'Assassino sta nei 120° alle spalle del nemico (`backArcDegrees`), misurati sul suo sguardo.
- Il Velo e il Colpo vanno insieme: col Velo si arriva dietro, il Colpo rompe il Velo. Ma ognuno funziona da solo.
- Sul manichino di Kagerō si prova bene: il manichino si gira verso chi gli sta davanti, tranne che col Velo.

**Il simbolo (SC-6): l'occhio chiuso.** Una linea **orizzontale e sottile**, vuota: la palpebra che scende.

```
. . . .
# . . #
. # # .
. . . .
```

**L'arma della via (SC-7).** Nessuna: la lama corta e i kunai della classe (SH-4). Il **fumogeno** del Velo è
l'oggetto che la scheda della classe dava al Sabotatore (§3.6): una sfera 2 × 2 × 2 #3a3b45 («dungeon, ferro 3»)
con una miccia di 1 #a68f69 («casa, tela 2»), presa dalla borsa dei kunai (SH-8). È un modulo dell'animazione, non
un oggetto dell'inventario.

**Pose ed espressioni.**

| Animazione | Parti rigide e pivot | Espressione |
|---|---|---|
| `shadow_veil` | la sinistra pesca il fumogeno dalla borsa e lo schiaccia ai piedi (pivot alla spalla, poi al gomito); il busto scende di 2 (pivot al `pelvis`) | occhi stretti, bocca chiusa |
| `veil_walk` | è il `crouch_walk` comune, col modello scurito; nessuna animazione nuova per camminare | occhi stretti |
| `backstab` | la destra con la lama al rovescio scende dall'alto verso il basso e in avanti (pivot alla spalla, gomito piegato a 90°); la sinistra si apre in avanti, all'altezza della spalla del nemico | occhi spalancati di 1, bocca chiusa |
| `idle_assassino` | come `idle_shinobi`, ma la testa non guarda indietro: guarda **fisso avanti** | occhi stretti |

### 3.2 Sabotatore

**Chi è.** Chi arriva prima. Il campo di battaglia lo **prepara lui**: chiodi per terra dove il nemico deve passare,
kunai a ventaglio quando arriva. Non combatte dove capita: sceglie dove.

**La frase (SC-4).** «La battaglia la vince chi ha scelto il terreno.»

**Il gesto del maestro (SC-3).** Kagerō spazza la mano a terra fra sé e l'allievo: una manciata di chiodi si sparge
sulle assi. Poi apre la sinistra con tre kunai fra le dita e li lancia a ventaglio nel manichino appeso. Animazione
`sanzen_sabotatore`: un braccio dopo l'altro (pivot alle spalle), il busto basso.

**Il passivo.** `modifier` permanente su `speed`, **+5 %** (indicativo): chi posa le trappole deve anche andarsene.

**L'abilità del sanzen: Makibishi (`makibishi`).** Sparge chiodi a terra davanti a sé: chi ci passa **rallenta** e
si ferisce un poco. Usa **le zone posate** (CI §2), lo stesso sistema della *Tagliola* del Cacciatore e della Via
della Purificazione: la Tagliola **blocca un** nemico, i Makibishi **rallentano tutti** quelli che passano (§3.6
della classe).

```json
{ "id": "makibishi", "cooldownSeconds": 10,
  "targeting": { "shape": "zone", "range": 3.0, "radius": 1.5, "seconds": 8, "maxActive": 2, "affects": "enemies" },
  "effects": [ { "type": "modifier", "stat": "speed", "value": -0.4, "seconds": 1 },
               { "type": "damage", "scale": 0.2, "oncePerTarget": true } ] }
```

- La zona si posa a 3 m davanti, sul terreno; dura `seconds`; al più `maxActive` per giocatore.
- **In coop**: `affects: enemies`, quindi i compagni ci passano sopra senza rallentare. I chiodi si vedono per tutti.
- **Versione provvisoria, finché non ci sono le zone posate**: un `melee_arc` corto e largo (2 m, 120°) col
  `modifier` su `speed` **sul nemico colpito** per 3 s, come il Metsubushi (CI §1.1). Chiodi sparsi a terra come
  solo aspetto, per 3 s.
- **Gli oggetti**: tanti voxel 1 × 1 × 1 #2a2b33 («dungeon, ferro 2»), con la punta più chiara #5b606b sui più
  vicini; si portano nella borsa dei kunai (SH-8).

**L'abilità della maestria: Ventaglio di kunai (`kunai_fan`).** Tre kunai insieme, a ventaglio, verso il mirino. Usa
**più proiettili insieme** (CI §2, solo del Sabotatore), sul `projectile` della classe (SNZ-20).

```json
{ "id": "kunai_fan", "cooldownSeconds": 6,
  "targeting": { "shape": "projectile", "count": 3, "spreadDegrees": 30, "affects": "enemies" },
  "effects": [ { "type": "damage", "scale": 0.7 } ] }
```

- Ogni kunai colpisce un nemico solo e si ferma sui muri, come il Kunai della classe.
- **Versione provvisoria**: un `melee_arc` lungo e stretto (5 m, 30°), con `damage` `scale` 1,4: il ventaglio è già un
  cono. I tre kunai in volo sono solo aspetto finché non c'è `count`.

**Il simbolo (SC-6): il chiodo.** Il makibishi visto di lato: **pieno e in basso**, con le punte che toccano terra.
Contro l'occhio chiuso, che è una linea sottile e vuota.

```
. # # .
. # # .
# # # #
# . . #
```

**L'arma della via (SC-7).** Nessuna: la lama corta, i kunai e la borsa della classe (SH-4, SH-8).

**Pose ed espressioni.**

| Animazione | Parti rigide e pivot | Espressione |
|---|---|---|
| `scatter_makibishi` | la sinistra va alla borsa, poi spazza bassa da destra a sinistra col palmo in giù (pivot alla spalla); il busto si piega di 30° (pivot al `pelvis`) | occhi bassi, verso terra |
| `fan_kunai` | la sinistra porta tre kunai fra le dita all'altezza del petto e li lancia in orizzontale, il braccio che si apre di 90° (pivot alla spalla) | sguardo che segue il kunai centrale |
| `idle_sabotatore` | come `idle_shinobi`; ogni tanto la sinistra **controlla la borsa** e la batte una volta | bocca chiusa da un lato (2 voxel di lato in su) |

## 4. I sistemi che chiedono

Coi nomi di CLASSI-INSIEME §2 (CI-1). Nessun sistema nuovo oltre a quella tabella.

| Via | Sistema | Insieme a | Subito? |
|---|---|---|---|
| Ronin | **le abilità a carica** | Tiratore | no: versione provvisoria a un tocco |
| Ronin | `speed` (SNZ-115) | la classe (CL-6) | sì |
| Danzalame | **la catena** | Elementalista | no |
| Danzalame | lo **scatto** `dash`, il danno lungo il percorso | la classe (Taglio di passaggio), Arciere, Monaco | come la classe |
| Danzalame | il posto **`offhand`** per la seconda lama | Guardiano, Paladino | no |
| Assassino | **la furtività** | nessuno | no |
| Assassino | **il colpo alle spalle** | nessuno | no |
| Sabotatore | **le zone posate** | Cacciatore, Via della Purificazione | no: versione provvisoria ad arco |
| Sabotatore | **più proiettili insieme**, sul `projectile` di SNZ-20 | nessuno | no: versione provvisoria a cono |
| Sabotatore | `speed` (SNZ-115), il `modifier` sul nemico colpito | la classe | sì |

**I dati delle sottoclassi** (T-052), come esempio della forma, coi numeri del Game designer:

```json
{ "id": "swordsman", "tags": ["katana"], "basicAttack": "katana_strike",
  "subclasses": [
    { "id": "ronin",     "modifiers": [ { "stat": "damage", "value": 0.05 } ], "abilities": [ "iai", "zanshin" ] },
    { "id": "danzalame", "modifiers": [ { "stat": "speed",  "value": 0.05 } ], "abilities": [ "blade_dance", "nagare" ], "tags": [ "wakizashi" ] } ] }
```

La prima abilità è quella del sanzen, la seconda quella della maestria; il livello della scelta e quello della
maestria sono parametri del Game designer (proposta del catalogo: 10 per la scelta).

## 5. Che cosa cambia nella scheda della classe, e perché

| Dove | Prima | Ora | Perché |
|---|---|---|---|
| §2.6, SP-6 | la Danza **cambia l'attacco base** in una catena | la Danza è **un tasto suo**; `katana_strike` resta | SC-1: la sottoclasse aggiunge e non toglie; T-052 non ha un campo per cambiare l'attacco base. I tasti restano cinque |
| §2.6, SP-6 | simbolo della Danzalame: il **vortice** | la **croce** delle due lame | un vortice in 4 × 4 non si legge; la croce è il terzo colpo della Danza ed è una sagoma diversa dalla mezzaluna (SC-6) |
| §2.7, SP-7 | `mod_wakizashi` è un **modulo** della katana, mostrato solo alla Danzalame | è un **oggetto** della famiglia `wakizashi`, nel posto `offhand`, fatto dal Fabbro | SC-7 e JI-4 vogliono l'arma della via fatta coi job e venduta in città; il posto `offhand` arriva comunque con lo scudo. Misure, socket e tavolozza restano |
| §3.6, SH-7 | il Sabotatore ha **tre** abilità: Fumogeno, Makibishi, Ventaglio | **due**: Makibishi e Ventaglio | SC-1 ne dà due. E il Fumogeno («i nemici perdono di vista») è furtività, che SH-2 dà **solo** all'Assassino |
| §3.6 | il fumogeno è un oggetto del Sabotatore | è l'**aspetto del Velo d'ombra** | l'oggetto c'è già ed è il gesto giusto per sparire |
| §3.6, SH-7 | simbolo del Sabotatore: la **nuvola** | il **chiodo** (makibishi) | senza Fumogeno la nuvola non dice più niente della via |
| §8.1 della classe | l'arancio del Sabotatore manca | c'è: #e09746 in `tavolozza.json`, come colore del simbolo | la fascia è della classe (CI-6); serve solo un simbolo arancio |

## 6. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **SSP-1** | **Il Ronin è la via «subito» dello Spadaccino** (SC-2): Iai provvisorio a un tocco; la carica arriva col Tiratore, cambiando solo i dati |
| **SSP-2** | **Ronin**: passivo `damage` +5 %; sanzen **Iai** (`melee_arc` 140° con **le abilità a carica**, la katana torna nel fodero); maestria **Zanshin** (`self`, `damage_reduction` e `speed` per pochi secondi). Frase: «Un colpo solo. Il resto è attesa.» |
| **SSP-3** | Simbolo del Ronin: la **mezzaluna** (curva aperta); nappa e simbolo #e0c07c. Nessuna arma della via |
| **SSP-4** | **Danzalame**: passivo `speed` +5 %; sanzen **Danza delle due lame** (`blade_dance`, **la catena** di tre colpi, un tasto suo); maestria **Nagare** (`dash` di lato, poi un taglio; porta al terzo colpo). Frase: «Ogni colpo apre la porta al seguente.» |
| **SSP-5** | Simbolo della Danzalame: la **croce** delle due lame (corregge il vortice); nappa e simbolo #b4bac3 |
| **SSP-6** | `mod_wakizashi` (13 voxel, SP-7) è un **oggetto** della famiglia `wakizashi`, nel posto `offhand`, fatto dal **Fabbro**; senza, la Danza si fa con la sola katana (CI-4) |
| **SSP-7** | Fascia dello Spadaccino **blu notte #27364f** (CI-6 senza codice) |
| **SSP-8** | Gesti di Sumire: lo Iai che taglia la testa di paglia (`sanzen_ronin`); tre tagli e le lame a X (`sanzen_danzalame`) |
| **SSH-1** | **Il Sabotatore è la via «subito» dello Shinobi** (SC-2): Makibishi provvisorio ad arco col rallentamento sul nemico colpito, Ventaglio provvisorio a cono |
| **SSH-2** | **Assassino**: passivo `damage` +5 %, **non sulla percezione**; sanzen **Velo d'ombra** (**la furtività**, 4 s, si rompe facendo o subendo danno); maestria **Colpo alle spalle** (**il colpo alle spalle**, `backScale` nei 120° dietro). Frase: «Chi non ti vede non si difende.» |
| **SSH-3** | **Il Velo in coop**: stato tenuto dall'ospite; lui e i compagni lo vedono **scurito e col fumo**, mai sparito; le abilità per gli alleati lo trovano; i nemici lo perdono e passano ai compagni; aree e proiettili lo colpiscono |
| **SSH-4** | **Assassino ed Elfo** (EL-1): durante il Velo il passivo dell'Elfo non conta; dopo, i nemici lo ritrovano col raggio corto dell'Elfo. Lo Shinobi resta non furtivo (SH-2) |
| **SSH-5** | Simbolo dell'Assassino: l'**occhio chiuso** (linea orizzontale, vuota); nappa e simbolo #bfb5a7. Il **fumogeno** passa al Velo come aspetto |
| **SSH-6** | **Sabotatore**: passivo `speed` +5 %; sanzen **Makibishi** (**le zone posate**, come la Tagliola, `affects: enemies`, rallenta); maestria **Ventaglio di kunai** (**più proiettili insieme**, 3 a 30°). Il **Fumogeno esce** dalla via. Frase: «La battaglia la vince chi ha scelto il terreno.» |
| **SSH-7** | Simbolo del Sabotatore: il **chiodo** (pieno, in basso; corregge la nuvola); nappa e simbolo **arancio #e09746**, che c'è già in `tavolozza.json` |
| **SSH-8** | Fascia dello Shinobi **#4b4753**, il tono di `tavolozza.json` più vicino allo scuro di CI-6 |
| **SSH-9** | Gesti di Kagerō: il fumogeno e le due dita sulla schiena del manichino (`sanzen_assassino`); i chiodi e i tre kunai (`sanzen_sabotatore`) |

## 7. Dubbi

1. **Due tavolozze.** La scheda della classe e CI-6 usano i colori di STILE-VOXEL §4.1 (#473e4a, #b9a8a2, #3d303c),
   che non sono in `tavolozza.json`. Qui uso solo `tavolozza.json`: per lo Shinobi #4b4753 invece di #473e4a.
   Proposta: il Voxel artist sceglie una delle due fonti per le fasce, e l'altra si allinea.
2. **L'acciaio.** La katana (SP-3) ha la lama nei colori di §4.1; la wakizashi qui usa i «ferro chiaro» di
   `tavolozza.json`, che sono il grigio acciaio che CI-7 dava per mancante. Le due lame devono essere uguali:
   proposta, il Voxel artist usa i ferro chiaro per tutte e due, nella card di CI-7.
3. **Il posto `offhand` per la seconda lama** (SSP-6). Se la persona preferisce non legare la Danzalame allo
   scudo, si torna a SP-7: la wakizashi è un modulo della katana, e il Fabbro la fa insieme alla katana.
4. **I nomi di lavoro** dei campi (`charge`, `chain`, `zone`, `veil`, `backScale`, `count`) devono essere gli stessi
   delle schede del Tiratore, del Cacciatore e dell'Elementalista: li fissa il confronto delle sottoclassi.
5. **La forma `zone`** dei Makibishi: è una forma che resta nel tempo, non un `circle` istantaneo. Se il confronto
   preferisce un effetto che posa un `circle` che dura, cambia solo il nome.
6. Nella scheda della classe, §1 e SH-3 nominano due volte `socket_fodero` (era `socket_arma_corta`, CI-1) e la lama
   corta «dietro la vita», mentre CI §3 lo mette al fianco sinistro. Qui non cambia niente, ma va sistemato nella
   scheda della classe.
