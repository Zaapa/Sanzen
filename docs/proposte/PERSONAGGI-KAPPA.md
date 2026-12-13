# Scheda — Kappa

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> KP-1 … KP-8 di §10 sono decisioni; il nuoto resta in attesa dell'acqua). Quarta scheda del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3). Usa la **taglia bassa** dei Tanuki (TN-1) e le regole già
> approvate: capsula uguale per tutti (J-6), oggetti in mano della stessa misura (TN-7), sostituzioni di
> busto, mani e piedi (J-2). Misure in voxel da 1/16 m (`docs/STILE-VOXEL.md` §9-§10). Dove la guida o
> `docs/ARCHITETTURA.md` §7.4 dicono altro, valgono loro. Le decisioni sono numerate
> **KP-1 … KP-8** (§10).

> **Corretta il 13/12/2026** dalle decisioni approvate dell'architetto (`PERSONAGGI-ARCHITETTURA.md`, PA-R1 …
> PA-R10): orecchie e coda stanno nel modello del corpo della razza, su ossa loro (PA-R3, PA-R8); niente scala
> nelle animazioni (PA-R10); le misure si rileggono nelle convenzioni del `.bbmodel` (PA-R9).

## 0. Un problema prima di tutto: nel gioco non c'è l'acqua

Il passivo dei Kappa (PERSONAGGI §3) è **«nuotano e respirano sott'acqua»**. Ma requisiti, architettura,
backlog e biomi oggi **non hanno né acqua né nuoto**: il passivo non servirebbe a niente.

Proposta (KP-1): i Kappa **tengono il loro passivo** e **escono quando il gioco ha l'acqua** (fiumi e
laghi nelle regioni, stanze allagate nel dungeon). È una dipendenza da segnare: **[da decidere: utente,
level designer e developer]** se e quando l'acqua entra nel gioco. Se si vogliono i Kappa prima, il
ripiego è un passivo da fiume che non chiede l'acqua: **«i Kappa curano le ferite fuori dal combattimento
più in fretta»**, dalla leggenda dei Kappa che insegnarono agli umani a rimettere a posto le ossa.

## 1. Chi sono

La **gente di fiume**: piccoli, verdi, col becco, un guscio da tartaruga sulla schiena e un **piatto
d'acqua** sulla cima della testa. Finché il piatto è pieno sono forti; vuoto, si sentono a terra.

- **Carattere**: furbi e dispettosi coi forestieri, ma **gentilissimi** con chi è gentile con loro. Sono
  così educati che rispondono sempre a un inchino con un inchino, anche se così il piatto si svuota.
  Amano i **cetrioli** e il **sumo**: sfidano chiunque.
- **La medicina**: per la leggenda sono stati i Kappa a insegnare come si rimettono a posto le ossa. Molti
  diventano Miko o Alchimisti.
- **Il passivo**: nuotano e respirano sott'acqua (KP-1).

Stanno bene (senza alcun bonus) con Miko, Monaco, Guerriero (Guardiano) e Shinobi, e coi job di
Alchimista, Cuoco e Contadino (i cetrioli).

## 2. La sagoma in una riga

**Basso, con un grande guscio tondo sulla schiena, una frangia di capelli a scodella attorno al piatto
sulla testa e un becco al posto della bocca.** Di spalle si vede quasi solo il guscio, con la testa
sopra: è la sagoma più compatta del catalogo.

| Prova | Che cosa deve dire |
|---|---|
| Sagoma di fronte, a un colore | testa con la frangia piatta in cima, becco, il bordo del guscio che spunta ai lati |
| Sagoma di spalle, a un colore | un ovale (il guscio) con una testa sopra; nessuna coda |
| Sagoma di fianco | il guscio dietro e il becco davanti: una «C» |
| Accanto a un **Tanuki** | Tanuki: coda bassa ad anelli e **pancia davanti**. Kappa: **guscio dietro**, nessuna coda, becco |
| Accanto a **Iwabito e Nani** | loro: spalle squadrate e larghe. Kappa: spalle strette, il volume tutto dietro |
| Accanto a un **goblin** | il goblin è verde e basso anche lui: lo separano guscio, becco, frangia e **il verde dei Kappa che tira all'azzurro** (§5) |

## 3. Proporzioni

**Taglia bassa** (TN-1): 31 di altezza, 1,45 m in scena; testa 8 come il base. Col piatto e la frangia
la cima arriva a **33**.

### 3.1 Il busto e il guscio

Il busto è **quello della taglia bassa**, senza pancia (non è un Tanuki). Il guscio è un **modulo** sul
socket `busto` dell'osso `torso`, così segue il busto quando si piega:

| Pezzo | Modulo | Misura (l × a × p) | Note |
|---|---|---|---|
| **Guscio** (carapace) | `mod_guscio_kappa` (nuovo) | **12 × 9 × 4** | dietro al petto e all'addome, dalla vita fino a 1 sotto il collo; sporge 1 sotto la vita a coprire l'attacco del bacino. A scalini: 12 al centro, 10 sopra e sotto, gli spigoli tolti |
| **Piastrone** | nella texture del busto | il davanti del petto e dell'addome | a piastre chiare; non è un modulo, così non ingrossa il davanti |
| **Bordo del guscio** | parte del guscio | 1 voxel che gira dai fianchi verso il davanti | da fronte si vede spuntare ai lati: si capisce che è un guscio |

Il guscio sta tutto dietro (da z −2,5 a −6,5) e non tocca le braccia, che stanno ai lati.

**Che cosa si porta sulla schiena**: un Kappa non porta niente sulla schiena, perché c'è il guscio. La
faretra dell'Arciere, il tamburo del Taiko, lo zaino dell'Artificiere e le armi a riposo **vanno al
fianco** (KP-6). **[da decidere: architetto e voxel artist]** un punto d'aggancio al fianco per gli oggetti
che le altre razze portano sulla schiena.

### 3.2 Testa e viso

| Parte | Modulo | Misura | Note |
|---|---|---|---|
| Testa | `base_head` | 8 × 8 × 8 | il cubo neutro |
| Becco | `mod_becco_kappa` (nuovo) | 4 × 3 × 3 | sul socket `bocca`, al posto della bocca; **in due pezzi**: la parte di sopra 4 × 2 × 3 e quella di sotto 4 × 1 × 2 col suo pivot, che si apre (§6). Due narici `k` in cima |
| Naso | nessuno | — | le narici sono sul becco |
| Occhi | `mod_occhio_chiaro` | 2 × 2 × 1 | tondi e chiari, col voxel della pupilla `k` al centro-basso: lo sguardo curioso |
| Frangia | `mod_frangia_kappa` (nuovo) | 10 × 3 × 10 | un anello di capelli a scodella attorno alla cima, sul socket `cappello`; è il taglio che in Giappone si chiama proprio «alla Kappa» |
| Piatto | `mod_piatto_kappa` (nuovo) | 6 × 1 × 6 | dentro la frangia, sulla cima: un bordo chiaro e l'**acqua** al centro, 4 × 4, nel colore di riconoscimento (§5) |

**Copricapi**: al contrario di orecchie e corna (K-5), qui **un copricapo copre frangia e piatto**, e
basta: nessun foro, nessuna regola nuova (KP-5).

### 3.3 Mani e piedi palmati

| Parte | Base (bassa) | Kappa | Note |
|---|---|---|---|
| Mano | 4 × 3 × 4 | **`kappa_hand` 5 × 3 × 4** | dita aperte con la membrana fra le dita nella texture (tono più chiaro) |
| Piede | 3 × 3 × 5 | **`kappa_foot` 4 × 2 × 6** | più piatto e più lungo, palmato: nella corsa schiaffeggia il terreno |

## 4. Il corpo e il vestito di base

- **Pelle** solo fra le tinte dei Kappa (§5).
- **Vestito di base** (quello che resta dopo la morte): la **cintura da sumo** (*mawashi*) spessa, blu
  indaco (i toni di `cloth_blue`), annodata dietro **sotto il guscio**; braghe corte (`mod_coscia_braghe`);
  bende agli stinchi (`mod_stinco_bende`). **Niente giacca**: il guscio non la lascerebbe chiudere. Due
  bretelle di corda incrociate sul piastrone tengono a posto la cintura.
- **L'oggetto di sempre**: un **cetriolo** infilato nella cintura, 1 × 1 × 4 (`mod_cetriolo_kappa`, nuovo,
  sull'osso `pelvis`). Parte del vestito di base, come la zucca dei Tanuki (TN-5).
- Il **segno del job** (PERSONAGGI §5.1) si aggiunge sopra come per tutte le razze. Il cappello di paglia
  del Contadino va **sopra il guscio**, appeso al bordo.

## 5. Tavolozza

Il colore saturo di riconoscimento (STILE-VOXEL §6) è **l'acqua del piatto**: un azzurro chiaro che
brilla piano (emissivo debole). La pelle è verde ma spenta, il guscio bruno.

Tinte **nuove** in `gioco/dati/tinte.json`, `use: "skin"`, con 4 toni come le altre. Il verde dei Kappa
**tira all'azzurro**, per stare lontano dal goblin (#789550) e dal verde dei Kijin (#7b8a5a), che tirano
al giallo:

| ID | Kappa | Toni proposti |
|---|---|---|
| `skin_kappa_jade` *(predefinita)* | **Giada** | #6f9a86 · #618a77 · #537a69 · #466a5b |
| `skin_kappa_teal` | **Verde acqua** | #5f8c8e · #527c7e · #456b6e · #395b5e |
| `skin_kappa_slate` | **Ardesia** | #6e7f8c · #61717d · #54636e · #47555f |

| Parte | Colore | Da dove |
|---|---|---|
| Guscio | oliva #7b7561 del riferimento e i toni di `cloth_brown`; le piastre bordate di 1 voxel più scuro | |
| Piastrone | i toni di `cloth_ochre`, spenti | |
| Becco | ocra #ce925d del riferimento, la punta in `cloth_brown` | |
| Frangia | **segue la tinta dei capelli** (K-2) | `hair_*` |
| Acqua del piatto | azzurro #9fd3dc · #86c2cc, **emissivo debole** | nuovo colore della tavolozza |
| Membrana di mani e piedi | il tono più chiaro della pelle | |
| Cetriolo | i toni di `cloth_green` | |

## 6. Espressioni

Il becco non sorride. I Kappa parlano con **il becco che si apre, gli occhi, il piatto e la testa che
rientra nel guscio**.

| Espressione | Occhi | Becco | Testa e piatto |
|---|---|---|---|
| **Riposo** | aperti, curiosi | chiuso | l'acqua del piatto ondeggia piano |
| **Felice** | a mezzaluna | aperto di 15° | la testa dondola a destra e a sinistra |
| **Dispettosa** | uno socchiuso | aperto di 5° di lato | |
| **Arrabbiata** | stretti, sopracciglio scuro nella texture | spalancato di 30° | l'acqua del piatto si agita |
| **Spaventata** | grandi | chiuso di colpo | **la testa rientra nel guscio**: scende di 2 voxel (lo fa l'animazione, il pivot non si sposta) |
| **Ferita / stanca** | socchiusi | aperto di 5° | il piatto **si svuota**: l'acqua si abbassa e perde la luce |

Il piatto che si svuota sotto una certa vita è il modo dei Kappa di dire «sono ferito», visibile anche
dagli altri giocatori (KP-7). Si riempie da solo quando la vita risale.

## 7. Pose

Le pose di prova del base (STILE-VOXEL §9.4) valgono anche qui, con le misure basse; in più, per il
voxel artist:

1. **Riposo**: leggermente curvo in avanti sotto il peso del guscio, le mani palmate aperte.
2. **Corsa**: passi a schiaffo coi piedi piatti, il guscio che dondola.
3. **Nuoto** (quando ci sarà l'acqua, KP-1): a pancia in giù, il guscio fuori dall'acqua come una barca,
   gambe a rana.
4. **Seduta al campo base**: a gambe incrociate, mangia il cetriolo.
5. **Emote del sumo**: lo *shiko*, una gamba alzata di lato e battuta a terra, poi l'altra.
6. **L'inchino**: inchino profondo e un po' d'acqua che cade dal piatto (particella); il piatto poi si
   riempie da solo.
7. **Morte**: cade all'indietro **sul guscio**, dondola due volte e si ferma.

## 8. Capsula, camera, oggetti

- **Capsula uguale per tutte le razze** (J-6): il guscio sporge dietro, ma resta dentro il raggio di
  0,5 m di quella dei colpi. Nessun vantaggio né svantaggio.
- **Oggetti in mano alla stessa misura** (TN-7). Gli oggetti **sulla schiena** vanno al fianco (§3.1,
  KP-6).
- **Camera**: taglia bassa, come i Tanuki; rientra nel punto J-8 per l'architetto. Il guscio è alto fin
  sotto la testa: dalla camera sopra la spalla **non copre la vista**.

## 9. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| varianti basse di cosce, stinchi, braccia e busto | voxel artist | già decise coi Tanuki (TN-1) |
| `mod_guscio_kappa` | voxel artist | nuovo |
| `kappa_hand`, `kappa_foot` | voxel artist | nuove (sostituzioni) |
| `mod_becco_kappa` in due pezzi, `mod_frangia_kappa`, `mod_piatto_kappa`, `mod_cetriolo_kappa` | voxel artist | nuovi |
| texture del piastrone e della membrana | voxel artist | nuove |
| colore dell'acqua del piatto (emissivo) | voxel artist, nella tavolozza comune | nuovo |
| un punto d'aggancio al fianco per gli oggetti da schiena | architetto e voxel artist | nuovo |
| l'acqua del piatto che segue la vita | developer | nuovo (piccolo) |
| tinte `skin_kappa_*` in `gioco/dati/tinte.json` | game designer o developer | 3 voci nuove |
| razza `kappa` in `gioco/dati/razze.json` | developer / game designer | nuova voce |
| acqua e nuoto nel mondo, per il passivo | utente, level designer, developer | **non esistono ancora** (KP-1) |
| testi it/en del nome e della descrizione | chi scrive i testi | nuovi |

## 10. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| KP-1 | Il passivo resta **il nuoto**, e i Kappa escono **quando il gioco ha l'acqua**. Ripiego, se li si vuole prima: curano le ferite fuori dal combattimento più in fretta |
| KP-2 | **Taglia bassa** senza pancia, con un **guscio** 12 × 9 × 4 come modulo sul busto e il piastrone dipinto davanti |
| KP-3 | Viso col **becco in due pezzi** (si apre), occhi tondi, **frangia a scodella** e **piatto d'acqua** in cima |
| KP-4 | Tre pelli **solo dei Kappa**, verdi che tirano all'azzurro: giada (predefinita), verde acqua, ardesia |
| KP-5 | Un **copricapo copre** frangia e piatto: nessuna regola speciale |
| KP-6 | Gli oggetti che le altre razze portano **sulla schiena**, sui Kappa vanno **al fianco** |
| KP-7 | L'acqua del piatto **si svuota quando il Kappa è ferito** e si riempie quando guarisce: si vede anche dagli altri |
| KP-8 | Vestito di base con la **cintura da sumo** indaco, niente giacca, e un **cetriolo** nella cintura che non si perde morendo |
