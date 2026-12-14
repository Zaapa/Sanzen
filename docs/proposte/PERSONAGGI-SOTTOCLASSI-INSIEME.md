# Le sottoclassi insieme — confronto delle 23 vie

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Questo documento mette accanto:
> - le regole comuni, in `PERSONAGGI-SOTTOCLASSI.md` (SC-1 … SC-8);
> - le cinque schede delle sottoclassi:
>   - `PERSONAGGI-SOTTOCLASSI-GUERRIERO-ARCIERE.md` (SG, SA);
>   - `-SPADACCINO-SHINOBI.md` (SSP, SSH);
>   - `-MONACO-ONMYOJI.md` (SMO, SON);
>   - `-MIKO-TAIKO.md` (SMK, STK);
>   - `-ARTIFICIERE-PALADINO-NEGROMANTE.md` (SAR, SPL, SNG).
>
> Fa per le sottoclassi quello che `PERSONAGGI-CLASSI-INSIEME.md` fa per le classi: **unisce i sistemi** che le
> schede hanno nominato ognuna a modo suo, **corregge le regole comuni** dove le schede le hanno messe alla prova,
> **raccoglie le correzioni** alle schede delle classi già approvate. Le decisioni sono **SI-1 … SI-10** (§8).

## 1. Le 23 vie a colpo d'occhio

| Classe | Via | Passivo | Sanzen | Maestria | «Subito» |
|---|---|---|---|---|---|
| Guerriero | Berserker | `damage` | Ira (furia che si accumula) | Carica del cinghiale | |
| | Guardiano | `damage_reduction` | Scudo alzato (para da davanti) | Provocazione | |
| | **Lanciere** | `max_health` | Spazzata a 360° | Affondo lungo | **sì** |
| Arciere | **Tiratore** | `damage` | Tiro teso (a carica, trapassa) | Kaburaya (il bersaglio subisce di più) | **sì** |
| | Cacciatore | `move_speed` | Compagno (shiba nero) | Laccio (blocca) | |
| Spadaccino | **Ronin** | `damage` | Iai (a carica) | Zanshin | **sì** |
| | Danzalame | `move_speed` | Danza delle due lame | Nagare (scatto e taglio) | |
| Shinobi | Assassino | `damage` | Velo d'ombra | Colpo alle spalle | |
| | **Sabotatore** | `move_speed` | Makibishi (zona che rallenta) | Ventaglio di kunai | **sì** |
| Monaco | Pugno di Ferro | `damage_reduction` | Corpo di ferro (danno restituito) | Rintocco della campana | |
| | **Via del Vento** | `move_speed` | Passo del vento | Turbine | **sì** |
| Onmyoji | **Elementalista** | `damage` | Ruota dei cinque (rotazione) | Il giorno propizio | **sì** |
| | Evocatore | `max_health` | Shikigami | Stormo di carta | |
| Miko | Via della Purificazione | `max_health` | Cerchio puro (zona che cura) | Barriera | |
| | **Via dei Sigilli** | `damage` | Aura del sigillo | Ofuda (blocca) | **sì** |
| Taiko | **Ritmo di Guerra** | `damage` | Tempo di marcia | Ritmo | **sì** |
| | Tuono | `damage_reduction` | Colpo di tuono (spinta) | Rombo (blocca) | |
| Artificiere | Karakuri | `max_health` | Bambola da guardia | Carica a fondo | |
| | **Polvere Nera** | `damage` | Horokubiya (bomba) | Doppia carica | **sì** |
| Paladino | Votato | `max_health` | Voto della soglia (provoca, protegge) | Mano aperta (cura) | |
| | **Giudice** | `damage` | Sentenza | Verdetto | **sì** |
| Negromante | Signore delle Ossa | `damage_reduction` | Alzati (scheletro) | Schiera dei senza nome | |
| | **Mietitore** | `max_health` | Raccolto (drenaggio) | Marchio | **sì** |

I ruoli tengono: ogni classe ha una via che la spinge verso il suo ruolo principale e una che la allarga. I tank
sono **due e diversi**: il **Guardiano para davanti** e regge da solo, il **Votato non para**, attira tutti intorno
e protegge chi gli sta vicino.

## 2. Le regole comuni messe alla prova

**SI-1 — «Subito» vuol dire passivo e sanzen.** SC-2 chiedeva che una via per classe si facesse solo con ciò che
c'è. Alla lettera non regge: Miko, Taiko e Paladino hanno almeno un sistema nuovo in ogni via. La regola diventa:
**la via «subito» ha il passivo e l'abilità del sanzen fatti con ciò che c'è, o in una forma provvisoria dichiarata;
la maestria può aspettare il suo sistema**. Le undici vie «subito» sono in grassetto in §1.

Due forme provvisorie si somigliano: il **Tiro teso** provvisorio del Tiratore e la **Freccia pesante** provvisoria
dell'Arciere (GA-7). Se escono insieme, il Tiro teso aspetta la carica e il Tiratore esce con passivo e Kaburaya.

**SI-2 — Un gesto per via.** SC-3 diceva «due gesti»: il Guerriero ha tre vie, quindi il maestro fa **un gesto per
via**, tre per Kanetsugu.

**SI-3 — Il livello della maestria è un parametro.** T-052 ha solo il livello di scelta: aggiungere il **livello
della maestria** alla card, in `classi.json` accanto a quello della scelta.

**SI-4 — La nappa è uguale per tutti.** SC-5 resta: un modulo, il colore del simbolo. L'Elementalista non fa
eccezione con cinque fili: la sua nappa prende il colore del suo simbolo come le altre.

## 3. Gli alleati evocati: un tetto

Cinque fonti chiamano alleati: il Cacciatore (shiba), l'Evocatore (shikigami), il Karakuri (bambola), il Signore
delle Ossa (scheletri) e l'Allevatore (uribō, JOB-INSIEME). **SI-5**, dalla scheda dell'Artificiere (SAR-1):

- **al più 2 alleati per giocatore**, da qualsiasi fonte: 8 in coop a 4;
- chiamarne uno di troppo **spegne il più vecchio** chiamato da un'abilità; l'uribō non si spegne;
- ogni alleato porta la **tinta del padrone** (collarino, laccio, punta della carta);
- quindi **sì, due animali** per un Cacciatore Allevatore (shiba e uribō): chiude la domanda di JOB-INSIEME §10.3;
- lo **Stormo di carta** (tre shikigami per pochi secondi) conta come un solo alleato.

Gli scheletri alti come un eroe (36 voxel) affollano la scena: propongo al Voxel artist uno scheletro **curvo**, che
stia sotto la testa degli eroi.

## 4. I sistemi, coi nomi unici

Le schede hanno dato nomi di lavoro diversi. **SI-6** — un nome per sistema; i nomi dei campi li conferma
l'architetto. Le statistiche seguono quelle di oggi (`max_health`, `damage`, `damage_reduction`): **snake_case**.

| Sistema | Nome | Lo usano | Note |
|---|---|---|---|
| Abilità a carica | `charge` | Tiro teso, Iai | tenere premuto; più a lungo, più forte |
| Danno che si accumula | `stacks` | Ira | un `modifier` che sale a ogni colpo, con un tetto, e cala da fermo |
| Colpo che trapassa | `pierce` | Tiro teso | il proiettile non si ferma al primo |
| Sequenza di passi | `chain` | Danza delle due lame, Ruota dei cinque | ogni uso fa il passo dopo; la Danza ha una finestra di tempo, la Ruota no |
| Zona posata a terra | `zone` | Makibishi, Laccio, Cerchio puro | con `affects` |
| Stato «bloccato» | `stun` | Laccio, Ofuda, Rombo | un secondo blocco di fila dura la metà; i grossi meno |
| Barriera | `barrier` | Barriera | punti che si consumano prima della vita |
| Provocazione | `taunt` | Provocazione, Voto della soglia | i nemici scelgono chi attaccare |
| Parata da davanti | `block` | Scudo alzato | un arco davanti, non tutto intorno |
| Alleati evocati | `summon` + `count` | quattro vie e l'Allevatore | col tetto di SI-5 |
| Scatto come effetto | `dash` | Carica del cinghiale, Nagare, Passo del vento, Doppia carica | è lo scatto di SNZ-113 |
| Spinta | `knockback` | Colpo di tuono | già in ARCHITETTURA §11.3 |
| Furtività | `veil` | Velo d'ombra | i compagni lo vedono scurito, i nemici lo perdono |
| Colpo alle spalle | `back_scale` | Colpo alle spalle | moltiplicatore se colpisce da dietro |
| Più proiettili | `count` su `projectile` | Ventaglio di kunai | |
| Centro della forma | `center` (`self`, `impact`) | Horokubiya | il cerchio nasce dove cade la bomba |
| Danno contro i forti | `rank_scale` | Sentenza, Verdetto | più danno sui nemici di rango alto |
| Ripetere per bersaglio | `repeat_per_hit` su `then` | Raccolto | cura fissa per nemico colpito, al più 3 |
| Ritmo | `rhythm` | Ritmo | colpi a tempo |
| Statistiche nuove | `move_speed`, `damage_return` | passivi, Corpo di ferro | `move_speed` è quella di SNZ-115 |

**Ciò che c'è già**: la Kaburaya e il Rintocco della campana sono un `modifier` negativo di `damage_reduction` sul
nemico colpito; `AbilityService` lo sa fare oggi. Per questo la Kaburaya fa del Tiratore una via «subito».

**Una dipendenza da ricordare**: la Spazzata a 360° del Lanciere e il Turbine della Via del Vento colpiscono tutto
intorno. Finché `affects` non c'è (CI-2, la segnalazione n. 12), feriscono i compagni: non escono prima.

## 5. Le armi delle vie

| Arma | Via | Famiglia | Chi la fa (JI-4) |
|---|---|---|---|
| Naginata, 34 voxel | Lanciere | `polearm` | Fabbro |
| Scudo *tedate*, 8 × 11 × 1 | Guardiano | `shield` | Fabbro |
| Yumi, 36 voxel | Tiratore | `longbow` | Falegname |
| Wakizashi, 13 voxel | Danzalame | `offhand` | Fabbro |
| *Tekko*, sulle nocche | Pugno di Ferro | `fist` | Fabbro |
| Bacchetta | Evocatore | `wand` | Falegname |
| Tanegashima | Polvere Nera | `firearm` | Fabbro |
| *Kakochō* | Signore delle Ossa | `grimoire` (della classe) | Falegname |

La wakizashi diventa **un'arma a sé** sul socket secondario, non un pezzo della katana (SSP): così la fa il Fabbro
e si cambia come le altre. Lo scudo del Guardiano è **più piccolo** di quello del Paladino.

## 6. Colori

**SI-7 — Una sola card per la tavolozza.** Le schede delle sottoclassi hanno trovato altri colori che stanno nello
stile (STILE-VOXEL §4.1) ma non in `tavolozza.json`:
- la lavanda dell'Onmyoji #978ea1, che CI-6 dava per presente;
- lo scuro dello Shinobi #473e4a;
- il `k` #3d303c;
- i bruni del bastone e del ventaglio.

Si sommano al grigio acciaio (CI-7) e ai colori di JOB-INSIEME (JI-8). **Una card sola, del Voxel artist**:
allineare lo stile, `tavolozza.json` e `tinte.json`, e fissare gli undici colori delle fasce. Le proposte delle
schede valgono come punto di partenza: l'Artificiere #8a5c39 e il Paladino #ece7dc.

## 7. Correzioni alle schede delle classi

Le schede delle sottoclassi correggono le schede delle classi approvate, ognuna col suo motivo in §0. **SI-8** — le
correzioni valgono; ogni scheda della classe lo dice in testa. Le principali:

- **Guerriero e Arciere**:
  - Guardiano e Cacciatore avevano due abilità insieme: ora una è del sanzen e una della maestria;
  - il «critico» del Tiratore diventa la carica piena, perché il gioco non ha critici;
  - la tagliola del Cacciatore diventa un laccio;
  - il compagno è uno shiba e non un falco, che chiederebbe il volo.
- **Spadaccino e Shinobi**:
  - la Danza della Danzalame è un tasto suo e non cambia l'attacco base;
  - il simbolo della Danzalame passa dal vortice alla croce, quello del Sabotatore dalla nuvola al chiodo;
  - la wakizashi è un'arma a sé;
  - il Sabotatore lascia il Fumogeno all'Assassino, come aspetto del Velo.
- **Monaco e Onmyoji**:
  - il *tekko* va sul socket dell'arma, non su quello della mano;
  - il Pugno di Ferro tiene il bastone fra le sue armi.
- **Miko e Taiko**:
  - nei Sigilli l'Aura passa al sanzen e l'Ofuda alla maestria;
  - il Ritmo da passivo diventa un'abilità;
  - i simboli scuri diventano chiari.
- **Artificiere, Paladino e Negromante**:
  - la tanegashima a riposo va al fianco;
  - il drenaggio è una cura fissa;
  - l'arma della via del Signore delle Ossa è il *kakochō*;
  - la lanterna vale anche per la falce;
  - nel Mietitore il Raccolto è del sanzen e il Marchio della maestria.

**SI-9 — Il catalogo prende i nomi di MK-3.** In `PERSONAGGI.md` §4 la Miko ha ancora «Purificatrice» e
«Sigillatrice»: diventano **Via della Purificazione** e **Via dei Sigilli**.

## 8. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **SI-1** | La via **«subito»** ha passivo e sanzen fatti con ciò che c'è o in forma provvisoria dichiarata; la maestria può aspettare. Undici vie, una per classe (§1). Se Tiro teso e Freccia pesante provvisori escono insieme, il Tiro teso aspetta la carica |
| **SI-2** | Nella scena del sanzen il maestro fa **un gesto per via** (tre per il Guerriero) |
| **SI-3** | Il **livello della maestria** è un parametro in `classi.json`, accanto a quello della scelta; va aggiunto a T-052 |
| **SI-4** | La **nappa** è uguale per tutti, nel colore del simbolo, Elementalista compreso |
| **SI-5** | **Al più 2 alleati per giocatore**, da qualsiasi fonte; uno di troppo spegne il più vecchio; l'uribō resta; tinta del padrone su ognuno; lo Stormo conta uno; scheletri curvi, sotto la testa degli eroi |
| **SI-6** | **Un nome per sistema** (tabella §4); statistiche in snake_case (`move_speed`, `damage_return`); i nomi dei campi li conferma l'architetto. Spazzata e Turbine aspettano `affects` |
| **SI-7** | **Una card sola** per allineare stile, `tavolozza.json` e `tinte.json` e fissare gli undici colori delle fasce |
| **SI-8** | Le **correzioni** delle schede delle sottoclassi alle schede delle classi valgono; ogni scheda della classe lo dice in testa |
| **SI-9** | Il catalogo usa **Via della Purificazione** e **Via dei Sigilli** (MK-3) |
| **SI-10** | Le sottoclassi restano **dopo la MVP** (RF-11): queste schede sono il materiale di T-052 / SNZ-52 e delle card dei sistemi |
