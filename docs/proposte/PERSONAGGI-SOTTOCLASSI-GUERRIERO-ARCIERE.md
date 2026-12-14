# Sottoclassi — Guerriero e Arciere

> **Correzioni da `PERSONAGGI-SOTTOCLASSI-INSIEME.md`:** «subito» vuol dire passivo e sanzen fatti con ciò che c'è o in forma provvisoria, la maestria può aspettare (SI-1); al più 2 alleati evocati per giocatore (SI-5); i sistemi e le statistiche prendono i nomi unici della tabella §4, in snake_case (SI-6); i colori mancanti vanno nella card unica della tavolozza (SI-7).

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.**
>
> Sviluppa le righe delle sottoclassi di `PERSONAGGI-GUERRIERO-ARCIERE.md` (§2.6, §3.6, GA-8, approvate) secondo
> le regole comuni di `PERSONAGGI-SOTTOCLASSI.md` (**SC-1 … SC-8**, che qui si citano e non si riscrivono). Valgono
> CI-1 … CI-8 (`PERSONAGGI-CLASSI-INSIEME.md`), JI-4 (`PERSONAGGI-JOB-INSIEME.md`), AR-1, AR-2, PL-1 e PL-2
> (`PERSONAGGI-ARTIFICIERE-PALADINO-NEGROMANTE.md`), AL-5 … AL-8 (`PERSONAGGI-CONCIATORE-ALLEVATORE.md`), MK-8
> (`PERSONAGGI-MIKO-TAIKO.md`). Dati di riferimento: `gioco/dati/classi.json`, `gioco/dati/abilita.json`, A-18 e
> T-052 in `docs/ARCHITETTURA.md`.
>
> Le decisioni sono **SG-1 …** (Guerriero) e **SA-1 …** (Arciere), in §6. I **numeri** sono del Game designer: qui
> sono solo indicativi. Scala: 1 voxel = 1/16 m, l'eroe è alto 36 (A-11, A-28). Tutti i colori sono di
> `gioco/asset/modelli/tavolozza.json`, col loro nome.

## 0. Da dove si parte

| Che cosa | Oggi | Fonte |
|---|---|---|
| Classi | `warrior` (`melee`) e `archer` (`ranged`), solo l'attacco base | `classi.json` |
| Abilità | solo `basic_strike` (`melee_arc`, 1,8 m, 100°) | `abilita.json` |
| Effetti | `damage`, `heal`, `modifier` | GA §0 |
| Sottoclassi nei dati | `subclasses` in `classi.json`: modificatori, abilità, livello di scelta; la sottoclasse è **una fonte in più** delle statistiche | T-052, A-18 |
| Che cosa la classe chiede già | Guerriero: niente di nuovo (GA-3). Arciere: `projectile`, `dash`, `then`, la velocità di SNZ-115 | GA-7, CI-3 |

**Correzioni alla scheda della classe**, dichiarate qui e motivate nei paragrafi:

1. **Guardiano e Cacciatore** avevano due abilità nella stessa riga di GA-8. SC-1 ne vuole una al sanzen e una alla
   maestria: le divido (§2.2, §3.2).
2. **Il «colpo critico» del Tiratore** (GA-8): nel gioco non ci sono i critici. Lo rendo come **carica piena**, cioè
   il danno più alto e il colpo che trapassa (§3.1). Niente sistema dei critici.
3. **Lo *yumi*** è riservato al Tiratore (GA-6). Per tenerlo suo serve una famiglia d'armi: **`longbow`** (CL-2,
   SC-7). Lo hankyu resta `bow`.
4. **Il compagno del Cacciatore** era «uno *shiba* o un falco». Scelgo lo **shiba nero** (§3.2): il falco chiede il
   volo, un sistema in più.
5. **Il Guerriero ha tre vie**: la scena del sanzen (SC-3) ha **tre gesti**, non due.
6. **I colori delle fasce** di GA-8 non valgono più (CI-6): la fascia è della classe, il simbolo della via.

## 1. Guerriero

**La fascia della classe** (CI-6): rosso, «città, tenda rossa 2» #8a3634, in ombra «tenda rossa 1» #6e2a2a.
**Il maestro**: Kanetsugu, il vecchio Kijin della porta (GA-1). Il suo dojo è il corpo di guardia sotto la porta.

**La via «subito» (SC-2) è il Lanciere**: tutte e tre le sue cose si fanno coi dati di oggi (§1.3).

### 1.1 Berserker

**Chi è.** La guardia che ha smesso di contare i nemici. Non para: **colpisce e cresce**. La furia sale a ogni colpo
andato a segno e cala appena si ferma. È il Guerriero del danno, che paga in difesa.

**La frase** (SC-4): «Il fuoco che si ferma si spegne.»

**Il gesto del maestro.** Kanetsugu batte il pugno destro sul petto tre volte, sempre più forte; al terzo colpo le
lanterne del corpo di guardia tremano. Poi dice la frase a voce bassa.

**Le tre cose** (SC-1):

| | Nome (`id`) | Forma | `affects` | Effetti | `then` |
|---|---|---|---|---|---|
| Passivo | — | fonte «sottoclasse» (A-18) | — | `modifier` permanente su `damage`, **+5 %** | — |
| Sanzen | **Ira** (`rage`) | `self` | — | `modifier` su `damage` **che si accumula**: +4 % per ogni colpo a segno, tetto 8, dura 10 s, perde un passo ogni 2 s senza colpire; e `modifier` su `damage_reduction` **−1** finché dura | — |
| Maestria | **Carica del cinghiale** (`boar_rush`) | `self` | — | `dash` in avanti, 5 m | `circle` di raggio 2 m intorno a sé, all'arrivo; `affects: enemies`; `damage` con `scale` 1,5 |

- *Ira*: il tetto e il calo rendono la furia una scelta di ritmo, non un bonus fisso. Ricarica indicativa 20 s.
- *Carica del cinghiale*: porta il Berserker **dentro** il gruppo dei nemici, dove l'Ira cresce. Ogni nemico preso
  dal cerchio conta come un colpo per l'Ira. Il nome viene dal modo di dire del cinghiale che carica a testa bassa.
  Finché `circle` non c'è, il secondo tempo è `melee_arc` a 360° (AR-2).
- **Non è il Ronin**: il Ronin colpisce una volta e tanto; il Berserker tante volte e sempre di più (come già dice
  la scheda dello Shinobi).

**Il simbolo** (SC-6): la **fiamma**, una goccia con la punta in alto. In «dungeon, fiamma 3» #ffcf62.

```
. # . .
. # # .
# # # #
. # # .
```

**L'arma della via** (SC-7): **nessuna**. Il Berserker usa la spada della classe. Una mazza a due mani (*kanabō*)
sarebbe bella, ma è un'arma e un modello in più senza un bisogno del gioco: la lascio come idea per dopo.

**Pose ed espressioni.**

- `rage`: le gambe restano piantate; `torso` si inarca indietro di 15° intorno al pivot del bacino, `head` indietro di
  20°, le due braccia (`upper_arm_l`, `upper_arm_r`) si aprono di 60° ai lati, poi tutto torna in guardia. Dura
  0,6 s. Viso: **bocca spalancata** nell'urlo, sopracciglia giù.
- Con l'Ira accesa: un respiro più corto in `idle_warrior` (il `torso` sale e scende di 1 voxel più spesso), da
  fondere sopra la guardia. Viso: **denti stretti**.
- `boar_rush`: `torso` piegato avanti di 30°, la spada bassa a destra, la spalla sinistra avanti come un ariete;
  all'arrivo una spazzata a 360° del `torso` intorno al bacino, i piedi fermi. Viso: **occhi spalancati**.

**I sistemi**: `dash` e `then` (già chiesti dall'Arciere, CI-3), `circle` (AR-2). **Nuovo**: l'**accumulo** di un
`modifier`. CI §2 non gli dà un nome; propongo **`stacks`** sul `modifier` (passo, tetto, calo), e lo dichiaro
come sistema nuovo di una sola via (SC-8). Se il Ritmo di Guerra del Taiko lo vuole, è lo stesso.

### 1.2 Guardiano

**Chi è.** La guardia che sta **davanti agli altri**. Alza lo scudo, prende i colpi da davanti e chiama a sé i
nemici perché non vadano sui compagni. È il Guerriero che regge.

**La frase** (SC-4): «Chi sta davanti sceglie chi resta in piedi.»

**Il gesto del maestro.** Kanetsugu pianta a terra lo scudo davanti a sé e porta la mano sinistra indietro, aperta,
come a coprire qualcuno alle sue spalle. Resta fermo così mentre parla.

**Le tre cose** (SC-1):

| | Nome (`id`) | Forma | `affects` | Effetti | `then` |
|---|---|---|---|---|---|
| Passivo | — | fonte «sottoclasse» | — | `modifier` permanente su `damage_reduction`, **+1** | — |
| Sanzen | **Scudo alzato** (`raised_shield`) | `self` | — | `modifier` su `damage_reduction` **+4, solo per i colpi da davanti** (arco di 120°), 3 s; `modifier` sulla velocità **−30 %**, 3 s | — |
| Maestria | **Provocazione** (`challenge`) | `self` | — | `taunt` per 4 s (PL-2); `modifier` su `damage_reduction` +1 per 4 s | — |

- **Perché lo Scudo alzato al sanzen**: è la cosa che si vede, lo scudo. La Provocazione completa l'idea (proteggere
  gli altri) e arriva alla maestria.
- **Il colpo da davanti**: lo Scudo alzato vale solo per i colpi che arrivano entro i 120° davanti al Guardiano. È
  ciò che lo distingue da Tenere la linea (che vale da ogni lato, GA-3). Ricarica indicativa 8 s.
- **Non è il Votato**: il Guardiano **para e chiama a sé**; il Votato protegge tutti quelli che ha intorno (PL-6).
  Usano lo stesso scudo (PL-1) e la stessa aggro (PL-2).

**Il simbolo**: lo **scudo**, pieno, con la punta in basso. In «campo base, fiori bianchi 3» #ece7dc.

```
# # # #
# # # #
# # # #
. # # .
```

**L'arma della via** (SC-7): lo scudo **`scudo_tedate`** (nuovo), famiglia `shield`, posto `offhand` (CI §2, PL-1).

- È lo scudo da braccio del Guardiano, **più piccolo** dello `scudo_chiave` del Paladino (10 × 16): si distinguono
  di fronte. Il Paladino è un muro; il Guardiano para.
- **Misure**: **8 × 11 × 1** (≈ 50 × 69 cm), rettangolare, i due angoli in basso tagliati di 1. Bordo di ferro di 1
  tutto intorno, che sporge di 1 sul davanti; al centro una borchia 2 × 2 × 1.
- **Pivot** sulla cinghia, sul `socket_mano_secondaria`, davanti all'avambraccio a 2 dal pugno (come PL).
- **Tavolozza**: campo nel **colore primario dei vestiti** («tinta, principale» #d2d2d8, ritinta); bordo «città,
  ferro chiaro 2» #757b87, in ombra «ferro chiaro 1» #5b606b; borchia «ferro chiaro 3» #939aa5.
- **Chi lo fa** (JI-4): ha il ferro, quindi il **Fabbro**. La città ne vende uno di legno senza bordo, di base.
- **A riposo**: lo scudo sulla schiena (`socket_schiena`), la spada al fianco (`socket_fianco`), come il Paladino
  (CI-5).
- La via aggiunge **`shield`** ai `tags` del Guerriero. Senza scudo lo Scudo alzato si usa lo stesso (CI-4): il
  braccio sinistro para (la `guard` comune).

**Pose ed espressioni.**

- `idle_guardian`, solo con lo scudo in mano: lo scudo alto a sinistra, il bordo all'altezza del mento, la spada
  bassa dietro. Si fonde sopra `idle_warrior` (CL-1).
- `run_guardian`: lo scudo avanti, il braccio sinistro piegato a 90°; la spada come in `run_warrior`.
- `raised_shield`: `upper_arm_l` avanti di 80°, `forearm_l` piegato a 90° verso il centro; lo scudo copre dal petto
  al naso. Il `torso` si abbassa di 1. Viso: **occhi sopra il bordo**, fissi, sopracciglia giù.
- `challenge`: due colpi di piatto della spada sul bordo dello scudo (`forearm_r` che ruota di 40° intorno al
  gomito, due volte). Viso: **un angolo della bocca su**, il sorriso di sfida.

**I sistemi**: il posto `offhand` e la famiglia `shield` (PL-1), `taunt` (PL-2), la velocità (SNZ-115). **Nuovo**:
la **parata da davanti**, cioè un `modifier` che vale solo per i colpi da un arco davanti. Lo dichiaro come sistema
di una sola via (SC-8); il Paladino potrà usarlo.

### 1.3 Lanciere

**Chi è.** La guardia della porta con la **naginata**: tiene i nemici a distanza, spazza intorno a sé, infilza chi
arriva in fila. È il Guerriero dello spazio: il gruppo sta dentro il cerchio della sua asta.

**La frase** (SC-4): «Più lunga è l'asta, più corto è il passo del nemico.»

**Il gesto del maestro.** Kanetsugu fa girare la naginata sopra la testa una volta, larga, poi ne posa il calcio a
terra con un colpo secco, la lama in alto.

**Le tre cose** (SC-1):

| | Nome (`id`) | Forma | `affects` | Effetti | `then` |
|---|---|---|---|---|---|
| Passivo | — | fonte «sottoclasse» | — | `modifier` permanente su `max_health`, **+5 %** | — |
| Sanzen | **Spazzata** (`naginata_sweep`) | `circle` intorno a sé, raggio 2,6 m (oggi `melee_arc` a 360°, AR-2) | `enemies` | `damage` con `scale` 1,2 | — |
| Maestria | **Affondo lungo** (`long_thrust`) | `melee_arc` stretto: 4 m, 30° | `enemies` | `damage` con `scale` 2; prende **tutti** quelli in fila | — |

- **Subito** (SC-2): `melee_arc` a 360° e un `melee_arc` stretto e lungo esistono già; la portata della naginata
  c'è già (`WithMeleeReach`). Solo `affects` (CI-2) serve perché la Spazzata non prenda i compagni: è la
  correzione che serve già oggi all'attacco base, non un sistema della via.
- **Spazzata e Fendente largo**: il Fendente è a 200° davanti; la Spazzata è a 360° e arriva più lontano. Ricarica
  indicativa 6 s.
- **L'Affondo lungo** prende i nemici in fila: è il «trapassa» del corpo a corpo, senza un sistema nuovo (la forma ad
  arco prende già tutti quelli dentro).

**Il simbolo**: le **due lame incrociate**, una X, vuota ai lati. In «città, ferro chiaro 4»
#b4bac3.

```
# . . #
. # # .
. # # .
# . . #
```

Le tre sagome del Guerriero sono diverse (SC-6): **goccia** in verticale (Berserker), **blocco pieno** (Guardiano),
**X** in diagonale, vuota ai lati (Lanciere).

**L'arma della via** (SC-7): la naginata **`arma_naginata`** (nuovo), famiglia **`polearm`** (CL-2).

- **Misure**: lunga **34** voxel (≈ 2,13 m): calcio 1 × 1 × 1, asta 1 × 25 × 1, ghiera (*habaki*) 2 × 1 × 2, lama 7
  di sezione 1 × 2 che piega indietro di 1 negli ultimi 2.
- **Pivot** sulla mano destra, a 10 dal calcio, sul `socket_mano_arma`; la sinistra la regge più in alto.
- **Tavolozza**: asta laccata «dungeon, legno scuro 1» #3a2a22, in luce «legno scuro 2» #4a362b; fasciatura sotto
  la ghiera nel **colore primario dei vestiti** (#d2d2d8, ritinta); ghiera d'ottone «città, oro 1» #b5832c; calcio
  «città, ferro chiaro 1» #5b606b; lama «ferro chiaro 3» #939aa5, filo «ferro chiaro 4» #b4bac3. Il grigio acciaio
  vero arriva con CI-7: allora la lama prende quello.
- **Chi la fa** (JI-4): ha la lama, quindi il **Fabbro**. La città ne vende una di base.
- **A riposo**: sulla schiena in diagonale (`socket_arma_riposo`), la lama in alto sopra la spalla sinistra.
- La via aggiunge **`polearm`** ai `tags` del Guerriero. Senza naginata la Spazzata si usa lo stesso (CI-4), con la
  portata della spada.

**Pose ed espressioni.**

- `idle_lancer`, solo con la naginata in mano: a due mani, l'asta in diagonale davanti, la lama in alto a sinistra;
  il peso sulla gamba dietro. Si fonde sopra `idle_warrior`.
- `run_lancer`: l'asta orizzontale lungo il fianco destro, la lama avanti e bassa.
- `naginata_sweep`: il `pelvis` ruota di 360° intorno all'asse verticale in 0,5 s, le braccia tese avanti con l'asta
  orizzontale all'altezza dei fianchi; i piedi ruotano con lui. Viso: **occhi socchiusi**, calmo.
- `long_thrust`: passo lungo avanti col piede sinistro, le due braccia distese avanti, l'asta che scorre nella
  sinistra. Viso: **bocca aperta** nel grido (*kiai*).

**I sistemi**: nessuno nuovo. `circle` (AR-2) quando c'è, `affects` (CI-2), la famiglia `polearm` (solo dati).

## 2. Arciere

**La fascia della classe** (CI-6, MT-2): verde bosco scuro senza orli, «città, tenda verde 1» #3f5a34, in ombra
«dungeon, muschio 1» #36493f. **La maestra**: Hayame, la Tengu della torre di guardia (GA-5). Il suo dojo è la
cima della torre, coi bersagli di paglia sui tetti intorno.

**La via «subito» (SC-2) è il Tiratore**, con il Tiro teso provvisorio (§2.1). Il Cacciatore aspetta `summon`, le
zone posate e lo stato «bloccato».

### 2.1 Tiratore

**Chi è.** L'Arciere che **aspetta il momento**. Tende a lungo lo *yumi* e scocca una freccia sola, quella giusta,
che passa attraverso tutto ciò che trova. Poi segna il nemico per il gruppo con una freccia che fischia.

**La frase** (SC-4): «Una freccia sola, se è quella giusta.»

**Il gesto del maestro.** Hayame tende lo *yumi* senza freccia e lo tiene teso a lungo, immobile; poi lascia la
corda, che vibra e suona. Solo dopo parla.

**Le tre cose** (SC-1):

| | Nome (`id`) | Forma | `affects` | Effetti | `then` |
|---|---|---|---|---|---|
| Passivo | — | fonte «sottoclasse» | — | `modifier` permanente su `damage`, **+5 %** | — |
| Sanzen | **Tiro teso** (`drawn_shot`) | `projectile`, **a carica** (tenere premuto, fino a 1,5 s) | `enemies` | `damage` con `scale` da 1 a 3 secondo la carica; a carica piena **trapassa** fino a 3 nemici | — |
| Maestria | **Kaburaya** (`whistling_arrow`) | `projectile` | `enemies` | `damage` con `scale` 0,5; `modifier` su `damage_reduction` del colpito **−2** per 6 s | — |

- **Il Tiro teso provvisorio** (per SC-2): finché le cariche e il colpo che trapassa non ci sono, è un
  `projectile` con `damage` a `scale` 2,5 e ricarica lunga (indicativa 8 s), senza tenere premuto. Poi si cambia nei
  dati. È vicino alla Freccia pesante provvisoria di GA-7: se tutte e due servono insieme, il Game designer ne
  sposta una.
- **La *kaburaya*** è la freccia con la punta a bulbo che fischia in volo. Il nemico colpito **subisce di più da
  tutti**: il Tiratore sceglie, il gruppo colpisce. Si fa coi dati di oggi (un `modifier` va già sul colpito, CI
  §1.1).

**Il simbolo**: il **bersaglio**, un anello vuoto. In «campo base, fiori bianchi 3» #ece7dc.

```
. # # .
# . . #
# . . #
. # # .
```

**L'arma della via** (SC-7): lo *yumi* **`arma_yumi`** (nuovo), famiglia **`longbow`** (nuova, CL-2; §0, punto 3).

- **Misure**: alto **36** voxel (≈ 2,25 m, quanto l'eroe; GA-6), sezione 1 × 1, curvo a tre tratti come lo hankyu
  (le punte piegano avanti di 1). Impugnatura fasciata di 3 **a un terzo dal basso**, come negli archi giapponesi;
  in guardia la punta alta supera la testa.
- **Pivot** sull'impugnatura, sul `socket_mano_secondaria`. La corda è l'osso `bowstring` come nello hankyu
  (GA-6): niente scala.
- **Tavolozza**: lacca «dungeon, legno scuro 1» #3a2a22, in luce «legno scuro 2» #4a362b; legature di rattan ogni 4
  «casa, tela 1» #8f7a58 (come lo Yumi laccato di FL-4); impugnatura nel **colore primario dei vestiti**
  (#d2d2d8, ritinta); corda «campo base, fiori bianchi 3» #ece7dc.
- **Chi lo fa** (JI-4): solo legno, quindi il **Falegname** (Yumi laccato, FL-4). La città ne vende uno di base.
- **A riposo**: in diagonale sulla schiena (`socket_arma_riposo`), la faretra resta al fianco.
- La via aggiunge **`longbow`** ai `tags` dell'Arciere. Senza *yumi* il Tiro teso si usa lo stesso (CI-4).

**Pose ed espressioni.**

- Nessuna guardia nuova: `idle_archer` e `run_archer` vanno bene, lo *yumi* è solo più alto.
- `drawn_shot`: è `shoot_heavy` (GA §3.4) che **si ferma teso** finché si tiene premuto: `upper_arm_r` indietro,
  l'osso `bowstring` tirato fino alla guancia; il `torso` trema di 1 voxel a carica piena. Viso: **un occhio
  chiuso**, il sopracciglio che si abbassa piano piano.
- `whistling_arrow`: tiro rapido verso l'alto di 10° (la freccia fischia). Viso: **labbra a cerchio**, come chi
  fischia.

**I sistemi**: `projectile` (SNZ-20). **Dopo**: le **abilità a carica** (CI §2, con il Ronin), che chiamo
**`charge`**; il **colpo che trapassa**, che CI non nomina: propongo **`pierce`** sul proiettile e lo dichiaro
come sistema nuovo di una sola via (SC-8). La famiglia `longbow` è solo dati.

### 2.2 Cacciatore

**Chi è.** L'Arciere delle colline che **non caccia da solo**: ha un cane nero da caccia, uno *shiba*, che corre sul
nemico che lui colpisce, e conosce i lacci che si tendono fra l'erba.

**La frase** (SC-4): «Chi caccia da solo torna a mani vuote.»

**Il gesto del maestro.** Hayame fischia due note; uno *shiba* nero sale di corsa le scale della torre e si siede ai
suoi piedi. Lei indica con l'arco un laccio teso sul pavimento.

**Le tre cose** (SC-1):

| | Nome (`id`) | Forma | `affects` | Effetti | `then` |
|---|---|---|---|---|---|
| Passivo | — | fonte «sottoclasse» | — | `modifier` permanente sulla velocità (SNZ-115), **+5 %** | — |
| Sanzen | **Compagno** (`call_shiba`) | `self` | — | `summon` di `ally_shiba` (AR-1): durata 15 s, tetto 1; attacca il nemico che il padrone ha colpito per ultimo | — |
| Maestria | **Laccio** (`snare`) | **zona posata** davanti ai piedi, raggio 0,5 m, dura 20 s, tetto 2 | `enemies` | al primo nemico che ci passa: stato **«bloccato»** per 3 s (MK-8) e `damage` con `scale` 0,5 | — |

- **Perché il Compagno al sanzen**: è ciò che il Cacciatore *è*; il Laccio lo completa (il nemico fermo è facile per
  il cane e per le frecce). Ricarica indicativa del Compagno 30 s.
- **Il Laccio al posto della Tagliola**: la tagliola di ferro è dura da leggere in voxel e non è delle colline. Il
  laccio (*kukuri wana*) è un cappio di corda legato a un bambù piegato: stessa regola, eco giapponese.
- **Non è il Sabotatore**: il Laccio **blocca uno**; i Makibishi **rallentano tutti** (SH).

**Il simbolo**: l'**impronta**, due dita sopra e un cuscinetto sotto: sparsa in alto, piena in basso. In «campo
base, foglie ocra 6» #e8d084.

```
# . . #
. . . .
. # # .
. # # .
```

Le due sagome dell'Arciere sono diverse (SC-6): **anello vuoto** (Tiratore), **punti sopra e blocco sotto**
(Cacciatore).

**L'arma della via** (SC-7): **nessuna**. Il Cacciatore usa lo hankyu.

**Il compagno: `ally_shiba`** (nuovo; la scheda completa in sei parti arriva con la sua card, AL-8).

- **Sagoma**: un cane da caccia snello e **alto sulle zampe**, le orecchie dritte a punta e la coda **arricciata**
  sopra la schiena. Nero focato (*kuro*): il pelo scuro, le macchie fulve sopra gli occhi e sulle zampe, il petto
  crema.
- **Misure**: lungo 14, largo 5, alto 11 alle orecchie. Corpo 8 × 5 × 5 a 4 da terra; testa 5 × 5 × 4 con muso
  2 × 2 × 2; orecchie 2 × 2 × 1 (un voxel tolto in cima, a triangolo); zampe 2 × 4 × 2; coda 2 × 3 × 2 piegata in
  avanti; fazzoletto al collo 5 × 1 × 5 con un nodo 1 × 1 × 1 sotto il mento.
- **Tavolozza**: pelo «dungeon, legno scuro 1» #3a2a22, in luce «legno scuro 2» #4a362b; macchie fulve «casa, pane
  2» #c4853f; petto, guance e sotto la coda «campo base, lino 2» #ddcbad; naso e occhi «dungeon, ferro 1» #1b1c22;
  lingua «campo base, foglie rosse 5» #c56746; fazzoletto nel **verde dell'Arciere** «città, tenda verde 1»
  #3f5a34, in ombra «dungeon, muschio 1» #36493f; nodo nella **tinta del padrone** («tinta, principale» #d2d2d8,
  ritinta).
- **Ossa**: `body`, `head`, quattro zampe, `tail` (le stesse dell'uribō). Pose: `idle` (seduto: le zampe dietro
  ruotano di 90° in avanti intorno all'anca), `run`, `attack` (balzo: `body` su di 2 e avanti, `head` avanti di
  30°), `appear` (arriva di corsa da dietro il padrone), `leave` (corre via e sparisce in un soffio di foglie).
- **Espressioni**: le orecchie sono parti della testa ma ruotano: **dritte** quando segue, **indietro** di 30°
  quando attacca; la lingua fuori quando è seduto.

**Come si distingue dall'uribō** (AL-5, AL-6): stesso sistema, cose diverse.

| | Uribō (Allevatore) | Shiba (Cacciatore) |
|---|---|---|
| Lo chiama | un **oggetto** (il sonaglio) | un'**abilità** di classe |
| Dura | fino al ritorno al campo | **15 s**, poi `leave` |
| Sagoma | **basso e tondo**, 12 × 6 × 8, zampe corte, codina dritta | **alto e snello**, 14 × 5 × 11, zampe lunghe, coda arricciata |
| Colore | bruno con le strisce chiare | **nero** col petto crema |
| Al collo | collarino nella tinta del padrone, sonaglio d'ottone | **fazzoletto verde** dell'Arciere, nodo nella tinta del padrone |
| Forza | debole, distrae | un po' più forte, ma breve (indicativo: metà del danno del padrone) |

Lo *shiba* nero non è arancio: così non si confonde con il pelo dei Kitsunebito.

**Due animali per giocatore?** (JOB-INSIEME §10.3, AL dubbio 1). **Propongo di sì**:

- il **tetto** di `summon` (AR-1) si conta **per figura**, non per giocatore: uno *shiba*, un uribō;
- i due non si sovrappongono quasi mai: lo *shiba* dura 15 s, l'uribō un giorno. Un Cacciatore col sonaglio ha due
  animali per poco;
- in coop a quattro i compagni restano **piccoli e lontani dai piedi**: la proposta di AL-5 che gli alleati non
  fermino i giocatori vale anche qui.

Il Game designer può aggiungere un tetto di gruppo, se in quattro gli alleati sono troppi.

**Il Laccio: `trappola_laccio`** (oggetto posato, nuovo).

- **Misure**: un cappio di corda 6 × 1 × 6 a terra (vuoto 4 × 4 al centro) e un bambù 1 × 6 × 1 piantato accanto,
  piegato verso il cappio. Quando scatta, il bambù si raddrizza e il cappio sale di 2 intorno alla gamba.
- **Tavolozza**: corda «casa, tela 2» #a68f69; bambù «casa, tela 3» #bba67f, nodi «casa, tela 1» #8f7a58.

**Pose ed espressioni del Cacciatore.**

- `call_shiba`: due dita della destra alla bocca (`upper_arm_r` su di 100°, `forearm_r` piegato verso il viso), il
  fischio. Viso: **guance gonfie**, poi un sorriso.
- `snare`: in ginocchio su una gamba, la destra posa il laccio davanti a sé. È una posa a terra breve: se la posa in
  ginocchio del Maestro del tè (JOB-INSIEME §10.6) si fa, è la stessa. Viso: **concentrato**, la bocca stretta.

**I sistemi**: `summon` (AR-1), le **zone posate** a terra (CI §2, con il Sabotatore e la Purificazione), lo
**stato «bloccato»** (MK-8, con i Sigilli e il Tuono), la velocità (SNZ-115). Nessun sistema nuovo.

## 3. I sistemi, tutti insieme

| Sistema (nome di CI) | Lo chiede qui | Stato | Altri che lo usano |
|---|---|---|---|
| `affects` (CI-2) | Spazzata, Carica, Affondo | da fare per tutti | tutte le aree |
| `circle` (AR-2) | Spazzata, Carica | da fare; oggi `melee_arc` a 360° | Polvere Nera, Paladino, Miko, Taiko |
| `dash`, `then` (CI-3) | Carica del cinghiale | li porta l'Arciere della MVP | Spadaccino, Monaco, Mietitore |
| posto `offhand`, famiglia `shield` (PL-1) | Guardiano | da fare | Paladino |
| `taunt` (PL-2) | Provocazione | da fare | Votato |
| velocità (SNZ-115) | Scudo alzato, passivo del Cacciatore | in arrivo | Arciere, razze |
| a carica, **`charge`** | Tiro teso | da fare | Ronin |
| `summon` (AR-1) | Compagno | da fare | Karakuri, Ossa, Evocatore, uribō |
| zone posate | Laccio | da fare | Sabotatore, Purificazione |
| stato «bloccato» (MK-8) | Laccio | da fare | Sigilli, Tuono |
| **`stacks`** (accumulo) | Ira | **nuovo**, una via | forse Ritmo di Guerra |
| **parata da davanti** | Scudo alzato | **nuovo**, una via | forse Paladino |
| **`pierce`** (trapassa) | Tiro teso | **nuovo**, una via | — |
| famiglie `polearm`, `longbow` (CL-2) | Lanciere, Tiratore | solo dati | — |

## 4. Che cosa serve, in pratica

1. **Game designer**: i numeri; le `subclasses` in `classi.json` (T-052) coi passivi e le abilità; il **livello
   della maestria** (SC-1), che T-052 non nomina: oggi c'è solo il livello di scelta.
2. **Voxel artist**: `scudo_tedate`, `arma_naginata`, `arma_yumi`, `ally_shiba`, `trappola_laccio`; i cinque simboli
   sulla fascia; le animazioni `rage`, `boar_rush`, `idle_guardian`, `run_guardian`, `raised_shield`, `challenge`,
   `idle_lancer`, `run_lancer`, `naginata_sweep`, `long_thrust`, `drawn_shot`, `whistling_arrow`, `call_shiba`,
   `snare`, e quelle dello *shiba*. Ogni modello nuovo ha prima la sua scheda.
3. **Architetto**: come si scrivono nei dati l'accumulo, la parata da davanti e il colpo che trapassa.
4. **Developer Godot**: i sistemi della tabella §3, in ordine di chi li aspetta.

## 5. Dipendenze

| Che cosa | Aspetta |
|---|---|
| Lanciere (subito) | T-052, SNZ-133; `affects` per non ferire i compagni |
| Tiratore (subito, provvisorio) | T-052, SNZ-20; poi `charge` e `pierce` |
| Berserker | `stacks`; `dash` e `then` (SNZ-113, CI-3) |
| Guardiano | `offhand` (PL-1), la parata da davanti, `taunt` (PL-2), SNZ-115 |
| Cacciatore | `summon` (AR-1), zone posate, stato «bloccato» (MK-8), SNZ-115 |

## 6. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **SG-1** | La via **«subito»** del Guerriero è il **Lanciere**: Spazzata (`melee_arc` a 360°, poi `circle`) e Affondo lungo (`melee_arc` stretto e lungo), passivo su `max_health`. Nessun sistema nuovo |
| **SG-2** | **Berserker**: passivo su `damage`; *Ira* (un `modifier` su `damage` che si accumula, col calo da fermo e −1 di difesa); *Carica del cinghiale* (`dash` + `then` con `circle`). Chiede l'accumulo, che chiamo **`stacks`**. Nessuna arma della via |
| **SG-3** | **Guardiano**: passivo su `damage_reduction`; *Scudo alzato* al sanzen (parata **solo da davanti**, sistema nuovo), *Provocazione* alla maestria (`taunt`, PL-2). Corregge GA-8, che le dava insieme |
| **SG-4** | Lo scudo del Guardiano è **`scudo_tedate`**, 8 × 11 × 1, più piccolo di quello del Paladino; lo fa il Fabbro; a riposo sulla schiena con la spada al fianco |
| **SG-5** | La naginata è **`arma_naginata`**, 34 voxel, famiglia `polearm`; la fa il Fabbro (JI-4) |
| **SG-6** | Fascia rossa #8a3634; simboli **goccia** (Berserker, #ffcf62), **blocco pieno** (Guardiano, #ece7dc), **X** (Lanciere, #b4bac3). La nappa (SC-5) prende il colore del simbolo |
| **SG-7** | Pose di via solo con l'arma della via in mano (`idle_guardian`, `run_guardian`, `idle_lancer`, `run_lancer`), fuse sopra la guardia della classe; disarmati vale CL-1. La scena di Kanetsugu ha **tre gesti** |
| **SA-1** | La via **«subito»** dell'Arciere è il **Tiratore**, col *Tiro teso* provvisorio (`projectile` forte, senza carica) finché non ci sono `charge` e `pierce` |
| **SA-2** | **Tiratore**: passivo su `damage`; *Tiro teso* (carica fino a 1,5 s, a carica piena trapassa); *Kaburaya* (il colpito subisce di più da tutti). Il «critico» di GA-8 diventa la carica piena |
| **SA-3** | Lo *yumi* è **`arma_yumi`**, 36 voxel, nuova famiglia **`longbow`** per tenerlo del Tiratore (GA-6); lo fa il Falegname (FL-4) |
| **SA-4** | **Cacciatore**: passivo sulla velocità; *Compagno* al sanzen (`summon`), *Laccio* alla maestria (zona posata + stato «bloccato»). Il laccio di corda e bambù sostituisce la tagliola di ferro |
| **SA-5** | Il compagno è uno **shiba nero** (`ally_shiba`), alto e snello col **fazzoletto verde** dell'Arciere: diverso dall'uribō in sagoma, colore, durata e chiamata. Il falco resta fuori (chiede il volo) |
| **SA-6** | **Due animali per giocatore: sì.** Il tetto di `summon` si conta per figura; il Game designer può aggiungere un tetto di gruppo |
| **SA-7** | Fascia verde #3f5a34 senza orli (MT-2); simboli **anello vuoto** (Tiratore, #ece7dc) e **impronta** (Cacciatore, #e8d084) |
