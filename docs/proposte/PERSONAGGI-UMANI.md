# Scheda — Umani

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> UM-1 … UM-5 di §8 sono decisioni). Dodicesima e ultima scheda delle razze del
> catalogo di `docs/proposte/PERSONAGGI.md` (§3). Gli Umani sono **già nel gioco**: sono la razza della MVP
> (`human` in `gioco/dati/razze.json`, RF-11), col corpo `base.bbmodel` e le nove scelte dell'aspetto di oggi
> (SNZ-121). Questa scheda **non cambia la MVP**: dice chi sono, li mette alla pari con le altre razze e aggiunge
> due cose per **dopo** la MVP (il passivo e il *mon*). Scritta con le decisioni tecniche approvate
> (`docs/proposte/PERSONAGGI-ARCHITETTURA.md`): coordinate nelle convenzioni del `.bbmodel` (davanti **−z**,
> dietro **+z**, sinistro **−x**). Le decisioni sono numerate **UM-1 … UM-5** (§8).

## 0. Il passivo, nel gioco di oggi

Il catalogo dava agli Umani **due** cose: «più esperienza nel job; rapporti con gli NPC più rapidi». Ogni razza
ha **un** passivo (PERSONAGGI §1), e una delle due metà non ha appigli:

- **«più esperienza nel job»**: i job **non hanno esperienza né livelli** (si ha un job e lo si usa, D-27, D-36);
  l'esperienza è solo quella del combattimento (RF-12). Non c'è niente da accelerare.
- **«rapporti con gli NPC più rapidi»**: c'è già. Vendendo a un mercante si guadagna **reputazione con lui**, che
  sale a soglie, e a ogni soglia il mercante paga di più o vende cose nuove (D-08, RF-42). E la reputazione è **del
  gruppo** (D-41).

Proposta (UM-1): il passivo degli Umani è solo **«Gente di città»: la reputazione coi mercanti sale più in
fretta** quando vende un Umano. Poiché la reputazione è del gruppo, **ne gode tutto il gruppo**: un Umano in
squadra fa aprire prima le soglie dei mercanti a tutti. Non tocca il combattimento, e non si sovrappone ai Tanuki
(che pagano meno, ma non salgono più in fretta).

## 1. Chi sono

La **gente della città**. Le altre razze vengono dai boschi, dai fiumi, dalle montagne o da oltre il mare; gli
Umani sono quelli che hanno costruito **le strade, i mercati e le case** dove tutti si incontrano.

- **Carattere**: vivono meno degli altri, e per questo hanno fretta. Sono **curiosi, adattabili, ambiziosi**:
  imparano un po' da tutti, e fanno da **colla** fra razze che da sole non si parlerebbero.
- **I mercanti** della città sono quasi tutti Umani, e si fidano prima di chi parla come loro: da qui il passivo.
- **Le famiglie**: ogni famiglia umana ha il suo **mon**, lo stemma che si porta sulla schiena (§4).

Stanno bene con **tutte** le classi e **tutti** i job: è la loro identità.

## 2. La sagoma

**Il corpo del base, senza niente in più.** Gli Umani sono la **misura di riferimento** di tutte le altre razze:
le schede dicono «come il base», «più alto del base», «senza la coda che hanno gli altri».

Senza orecchie, corna o code, un Umano si riconosce **per sottrazione** e per **ciò che sceglie**:

| Prova | Che cosa deve dire |
|---|---|
| Sagoma di fronte e di spalle | il cubo della testa coi capelli, nessuna punta sopra o dietro: la sagoma più pulita del catalogo |
| Accanto a un **Elfo** | stessa testa e capelli, ma l'Elfo è più alto (39) e ha le orecchie lunghe ai lati |
| Accanto a un **Nekomata** o un **Kitsunebito** | stesso corpo medio: loro hanno orecchie in cima e code |
| Di spalle, fra le altre razze | il **mon** sulla schiena (§4), quando c'è |

## 3. Proporzioni, tavolozza, scelte

- **Corpo**: `base.bbmodel` così com'è, taglia **media**, corporatura **`media`**: 36, 1,69 m in scena.
- **Viso**: quello di oggi.
- **Le scelte sono le più ampie del catalogo**: tutte le **pelli** comuni (`skin_*`, cinque), tutte le **tinte dei
  capelli** (sei), **tutti i vestiti** della corporatura `media` (oggi capelli corti, lunghi, treccia, nessuno;
  camicia, tunica, gilet; pantaloni, calzoncini, kilt; scarpe basse, stivali), e tutti quelli che verranno.
- **Colore di riconoscimento**: gli Umani non ne hanno uno fisso. Il loro colore è **quello che sceglie il
  giocatore** per i vestiti. Alla creazione, la proposta di partenza ne mette uno solo saturo (per esempio la
  tunica rossa `cloth_red` su pantaloni lino), per rispettare la regola (STILE-VOXEL §6).

## 4. Il mon di famiglia

Il segno degli Umani, al posto dell'anatomia delle altre razze: uno **stemma di famiglia sulla schiena**, come i
*mon* giapponesi sul retro dei kimono. In terza persona il giocatore guarda la sua schiena per tutta la partita:
è il posto migliore del gioco per un segno personale.

- **Dove**: una placca 4 × 4 × 0,5 **sulla schiena**, sull'osso `torso`, centrata a **(0, 25, +3)**: mezzo voxel
  fuori dal guscio più largo dei vestiti «sopra» di oggi (che sulla schiena arriva a +2,5). Si vede sopra camicia,
  tunica e gilet.
- **Come**: è un **tratto** scelto alla creazione (PA-R8). Ogni mon è una placca su un **osso suo** nel modello
  del corpo umano; quello scelto si mostra, gli altri si nascondono. **Una chiamata di disegno sola**, la texture
  del corpo: nessun materiale in più.
- **I mon proposti** (disegni semplici a 4 × 4 texel, chiari su un tondo scuro):

  | Mon | Disegno |
  |---|---|
  | **Nessuno** *(predefinito)* | — |
  | **Gru** | un'ala aperta |
  | **Onda** | tre archi |
  | **Ginkgo** | una foglia a ventaglio |
  | **Tomoe** | tre virgole in cerchio |
  | **Ciliegio** | un fiore a cinque petali |
  | **Ruota** | un cerchio coi raggi |

- **Colori**: il disegno nei toni di `cloth_linen`, il tondo nel tono più scuro di `cloth_brown`: si legge su ogni
  colore di vestito.
- **Cosa lo copre**: la faretra, il tamburo e lo zaino sulla schiena ne coprono una parte. Va bene: il mon si
  vede quando si gira in città e al campo base.
- **[da guardare: voxel artist]** nel foglio dei vestiti, che la placca non tocchi il guscio di un vestito
  «sopra» più largo, se ne verranno.

## 5. Espressioni

Niente orecchie, code o ali: gli Umani parlano col **viso** (occhi e bocca, nella texture) e col **corpo**. Sono
l'espressività «normale» che le altre razze esagerano.

| Espressione | Viso | Corpo |
|---|---|---|
| **Riposo** | sereno | peso su una gamba |
| **Felice** | occhi a mezzaluna, sorriso | spalle aperte |
| **Arrabbiata** | sopracciglia giù (dipinte), bocca dritta | un passo avanti, pugni chiusi |
| **Sorpresa** | occhi grandi, bocca aperta | un passo indietro |
| **Triste** | occhi bassi | spalle e testa giù |
| **Pensierosa** | gli occhi di lato | una mano al mento |

## 6. Pose

1. **Riposo**: la posa di riferimento del base; il peso che passa da una gamba all'altra.
2. **Corsa**: quella di oggi.
3. **Seduta al campo base**: sul bordo del letto o su una panca, i gomiti sulle ginocchia.
4. **Emote dell'affare fatto**: una stretta di mano nell'aria, poi un pollice in su.
5. **Il saluto**: un inchino corto, la mano destra sul petto.
6. **Morte**: quella di oggi.

Emote, seduta e saluto aspettano il sistema delle emote, come per le altre razze.

## 7. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| il corpo, il viso, i vestiti, le tinte | — | **esistenti** (MVP) |
| `human.bbmodel` (o `base.bbmodel` con le ossa dei mon): le sei placche dei mon | voxel artist | nuove, dopo la MVP |
| il tratto «mon» nell'aspetto | developer | con i tratti delle altre razze (PERSONAGGI-ARCHITETTURA §8.3), dopo la MVP |
| passivo «la reputazione coi mercanti sale più in fretta» | game designer e developer | effetto nuovo, sulla reputazione che c'è già, dopo la MVP |
| testi it/en del nome, della descrizione e dei mon | chi scrive i testi | nuovi |

## 8. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| UM-1 | Il passivo degli Umani è uno solo: **«Gente di città»: la reputazione coi mercanti sale più in fretta** quando vende un Umano, e ne gode il gruppo. Via «più esperienza nel job», che non esiste |
| UM-2 | Corpo del **base** senza anatomia, corporatura `media`, **tutte** le pelli, le tinte dei capelli e i vestiti: la misura di riferimento del catalogo |
| UM-3 | Il **mon di famiglia** sulla schiena, scelto alla creazione fra sei disegni e «nessuno», come tratto su ossa che si mostrano e si nascondono |
| UM-4 | Gli Umani **non hanno un colore fisso**: è quello dei vestiti scelti; la proposta di partenza ne ha uno solo saturo |
| UM-5 | La **MVP non cambia**: il passivo e il mon arrivano dopo, coi sistemi delle altre razze |
