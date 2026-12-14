# Scheda — Miko e Taiko

> **Sottoclassi:** le sottoclassi di questa scheda sono sviluppate in `PERSONAGGI-SOTTOCLASSI-MIKO-TAIKO.md`, che corregge alcune righe di qui col motivo in §0. Le correzioni valgono (SI-8 di `PERSONAGGI-SOTTOCLASSI-INSIEME.md`).

> **Corretta il 13/12/2026 da `PERSONAGGI-CLASSI-INSIEME.md`** (CI-1 … CI-8, approvate): la forma ad area si chiama `circle`; il socket della lama corta è `socket_fodero`; ogni forma dice su chi agisce (`affects`); il **colore della fascia è della classe** e il simbolo resta della sottoclasse, quindi i colori delle fasce qui sotto valgono come simbolo e tinta di riferimento, non come colore della fascia. Dove questa scheda e la nota non vanno d'accordo, vale la nota.
>
> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»). Seconda scheda delle classi del catalogo
> `docs/proposte/PERSONAGGI.md` (§4): le due classi di **supporto**, `miko` (S) e `taiko` (S/D). Segue il modello
> di `PERSONAGGI-GUERRIERO-ARCIERE.md` (approvata) e le sue regole comuni **CL-1 … CL-6**, che qui non riscrivo.
> Dà al Game designer la **fantasia, la sagoma e una proposta di abilità**; i **numeri** (cure, danni, durate,
> ricariche, livelli) restano suoi. Coordinate nelle convenzioni del `.bbmodel` (PA-R9: dietro +z, sinistro −x).
> Il gioco è cooperativo da 1 a 4: un supporto deve servire **anche a chi gioca da solo**. Le decisioni sono
> numerate **MK-1 … MK-8** (Miko) e **TK-1 … TK-8** (Taiko), in §8.

## 0. Che cosa c'è nel gioco oggi

| Che cosa | Oggi | Fonte |
|---|---|---|
| Le classi | solo `warrior` e `archer`, tutte e due con `basic_strike` | `classi.json` |
| Gli effetti registrati | **`damage`** (con `scale`), **`heal`** (il bersaglio riprende vita fino al massimo), **`modifier`** (una statistica cambia per N secondi, sommata o moltiplicata) | `Effects/` |
| Le forme del bersaglio | **`self`** e **`melee_arc`** (portata e arco fino a **360°**); **`projectile`** arriva con SNZ-20. `circle` è nella tabella dei punti d'estensione, non nel codice | `TargetShape.cs`, `TargetingDef.cs`, ARCHITETTURA §11.3 |
| Le statistiche | `max_health`, `damage`, `damage_reduction`; la velocità con SNZ-115 | `StatId.cs` |
| Le cure | le **pozioni di cura** (`healing_potion`) | `oggetti.json` |
| La morte | resta il corpo, si rinasce al campo base; **nessuna rianimazione** | RF-80 |
| Le animazioni comuni | `idle`, `walk`, `walk_left`, `walk_right`, `run`, `attack`, `guard`, `jab_left`, `jab_right`, `crouch_idle`, `crouch_walk`, `slide`, `death` | `base_animazioni.bbmodel` |
| Che cosa **non c'è** | barriere, stordimenti, aure, nemici bloccati, spinte, musica o ritmo legati al gioco; e **una forma che prenda gli alleati intorno** | — |
| Che cosa è **previsto** | l'effetto `aura` («modificatore agli alleati nel raggio») per il Goblin Capo | ARCHITETTURA §11.8 (T-049) |

Quindi: le abilità di base delle due classi si fanno **con gli effetti di oggi**, ma quelle per il gruppo valgono
**solo su chi le usa** finché non c'è la forma del gruppo (§1.2). È **il primo sistema che serve a un supporto**.

## 1. Regole comuni

Valgono **CL-1 … CL-6** (`PERSONAGGI-GUERRIERO-ARCIERE.md` §1): guardia e corsa della classe, famiglia d'armi,
`socket_mano_arma` e `socket_mano_secondaria`, prova sul manichino, fascia al braccio sinistro, velocità.
Per i supporti propongo due regole in più.

### 1.1 Un supporto serve anche da solo (MK-1)

- **Ogni abilità «per il gruppo» prende sempre anche chi la usa.** Da soli cura e potenzia sé stessi; in
  quattro, tutti quelli vicini. La stessa abilità, nessuna versione «da solo».
- **Il danno base non è più basso** delle altre classi: il supporto paga nella vita o nella velocità, non nel
  tempo che ci mette a finire una stanza da solo. Direzione per il Game designer; i numeri sono suoi.
- **Ogni supporto ha un'abilità che fa danno a più nemici** (il Taiko) o che **lo tiene in piedi** (la Miko):
  così, da solo, non resta senza risposte quando lo circondano.

### 1.2 La forma del gruppo (MK-2)

**Il sistema nuovo**: una forma che prende **chi sta intorno**, scegliendo **gli alleati o i nemici**.

- Proposta per l'architetto: la forma **`circle`** già nominata in ARCHITETTURA §11.3 (un raggio intorno a chi la
  usa), con un campo che dice **chi prende**: `allies` (i compagni vivi nel raggio **e chi la usa**, per MK-1) o
  `enemies`. Una forma in più, come dice §11.3, e un valore in più nei dati.
- Serve anche all'effetto **`aura`** del Goblin Capo (§11.8): «gli alleati nel raggio» è la stessa domanda.
  Un sistema per tutti e due.
- **Versione provvisoria, coi dati di oggi**: le abilità per il gruppo usano **`self`**. Quando la forma arriva si
  cambia solo `targeting` nei dati, senza codice nelle abilità (E-1).

## 2. Miko

### 2.1 Chi è

**Chi tiene i santuari di strada.** Lungo le strade delle vallate ci sono piccoli santuari con la corda sacra e il
campanello. La Miko è chi li cura: suona le campane per allontanare gli spiriti cattivi, rinnova le strisce di carta,
medica i viandanti. Quando i goblin escono, va con chi combatte e **lo tiene in piedi**.

- **Ruolo**: S. Cura e protegge; da sola regge bene, ma fa poco danno ad area.
- **Il maestro**: **Suzuha**, un Kodama che custodisce il santuario della città, col viso a maschera e i rametti
  intrecciati di nastri; insegna il sanzen della Miko (§2.7). Un Kodama non ha un aspetto da uomo o da donna: anche
  il maestro dice che la classe è di tutti.

**Il nome è per tutti (MK-3).** «Miko» nella tradizione è un nome femminile; nel gioco la classe si sceglie
**con qualunque aspetto**. Propongo:

- **«Miko» resta il nome della classe**, uguale per tutti, **senza articolo** dove si può («Classe: Miko»,
  «Sei Miko»); i maestri e gli NPC chiamano il giocatore per nome, non «la Miko». In questa scheda «la Miko»
  vuol dire «la classe».
- **Nessun vestito della classe**: la classe si legge dal bastone e dai gesti (CL-1), non dai calzoni rossi del
  santuario. Il vestito è quello scelto alla creazione.
- **Le sottoclassi prendono il nome della via, non della persona**: **Via della Purificazione** e **Via dei Sigilli**
  al posto di «Purificatrice» e «Sigillatrice», come già «Ritmo di Guerra» e «Tuono» del Taiko.
- *Alternativa*: un nome nuovo per tutti, **Kannagi** (l'antico nome di chi serve gli dèi, uomo o donna). Più
  neutro, ma cambia un nome approvato nel catalogo (C-4) e si capisce meno. **Raccomando di tenere «Miko».**

### 2.2 La sagoma

**Dritta e verticale.** Il busto alto, le spalle aperte, il **bastone in piedi nella mano sinistra** coi campanelli
all'altezza degli occhi e i nastri che pendono. La destra è libera: prega, lancia, cura.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle, a riposo | il bastone **in diagonale** sulla schiena (`socket_arma_riposo`), i campanelli sopra la spalla sinistra, i nastri che pendono sul fianco destro |
| In guardia | il bastone verticale a sinistra, la destra aperta davanti al petto |
| Accanto a un Arciere | anche l'Arciere ha una linea verticale a sinistra: ma l'arco è **curvo e vuoto in cima**; il bastone è **dritto**, con una **testa di campanelli** e i nastri che si muovono |

**Perché nella sinistra**: come lo hankyu (GA-5), il bastone è sottile e sta al lato della figura, lontano dal centro
dello schermo; la destra resta per i gesti delle abilità (e per l'ofuda della Via dei Sigilli).

### 2.3 Il bastone dei campanelli: `arma_bastone_suzu` (nuovo)

Un'arma nuova, **`bell_staff`** (famiglia **`bell`**, già nell'elenco di CL-2, più `melee`). È un bastone da
santuario con in cima i **campanelli della danza sacra** (*kagura suzu*) e le strisce di carta e di stoffa.

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Puntale | 1 × 1 × 1 | ferro, in fondo |
| Asta | 1 × 20 × 1 | legno scuro laccato |
| Impugnatura | 1 × 3 × 1 dentro l'asta, da 8 a 10 dal fondo | fasciata nel **colore primario dei vestiti**, come la spada (GA-4) |
| Cima dei campanelli | **5 × 5 × 5** | tre anelli: in basso 8 campanelli sul bordo di un 5 × 5, in mezzo 4 su un 3 × 3, in cima 1 campanello |
| Nastri | 4 strisce sotto i campanelli | 2 di **carta a zig-zag** (*shide*), 1 × 6, scalate di 1 ogni 2; 2 di **stoffa**, 1 × 8, nel colore primario dei vestiti |

- **Lunghezza**: **26** voxel (≈ 1,63 m), senza i nastri.
- **Pivot** al centro dell'impugnatura (9 dal fondo), sul `socket_mano_secondaria`. Il bastone attraversa il pugno:
  con l'avambraccio in avanti sta **in verticale**, la cima in alto. Nella guardia la mano è a ≈ 18 da terra e i
  campanelli finiscono a ≈ 35, **sotto la cima della testa** (36).
- **I nastri sono un osso** (`nastri`, figlio del bastone, col pivot sotto i campanelli), come la corda dell'arco
  (GA-6): ondeggiano nella guardia e restano indietro nella corsa. Rigidi, **niente scala** (PA-R10).

### 2.4 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base | un **colpo di puntale** in avanti; i campanelli suonano | `basic_strike` (`melee_arc` + `damage`) | `jab_left` (c'è): la spinta col braccio sinistro, che tiene il bastone |
| **Preghiera dei campanelli** (`bell_prayer`) | **cura** chi la usa e i compagni vicini | **oggi**: `self` + `heal`. **Poi**: la forma del gruppo (MK-2) + `heal` | `bell_prayer`: alza il bastone davanti a sé e lo scuote tre volte col polso; la destra aperta col palmo in avanti; la testa china |
| **Campana che protegge** (`warding_bell`) | per qualche secondo, chi la usa e i vicini **subiscono meno** | **oggi**: `self` + `modifier` su `damage_reduction`. **Poi**: la forma del gruppo | `warding_bell`: pianta il bastone a terra davanti a sé, le due mani sopra; un'onda di polvere ai piedi (le particelle di SNZ-113) |

- **La Preghiera al livello 1**: è la classe. La Campana più avanti.
- **Nessun effetto nuovo**: le due abilità escono **oggi**, su chi le usa; con la forma del gruppo diventano di
  gruppo, cambiando solo i dati.
- **Accanto alle pozioni**: la Preghiera non deve rendere inutili le pozioni di cura. Direzione: una cura più
  piccola di una pozione, con una ricarica; la pozione resta per le emergenze.
- **Modificatori della classe** (direzione): `max_health` come l'Arciere, `damage` uguale (MK-1); nessuna
  velocità diversa.

### 2.5 Da sola

Chi gioca da solo con la Miko **si cura e si protegge**: la Preghiera e la Campana valgono su di lei, e il
colpo di puntale fa il danno di tutti. È una classe lenta ma **difficile da far cadere**. Ciò che le manca da sola
è il danno a più nemici: lo porta la **Via dei Sigilli** (§2.7), che blocca e indebolisce.

### 2.6 Pose ed espressioni

- `idle_miko` (CL-1): busto dritto, il pugno sinistro avanti all'altezza del petto (col bastone in verticale), la
  destra aperta davanti al petto; ogni tanto **un piccolo inchino** del busto e una scossa del polso sinistro.
  Disarmata, la stessa posa: la mano sinistra chiusa, come attorno a un bastone che non c'è.
- `run_miko`: il bastone **inclinato in avanti** davanti al corpo, tenuto basso; la destra pompa; i nastri restano
  indietro.
- Espressione nella Preghiera: **occhi chiusi**, bocca chiusa e serena; nella Campana: **sguardo fisso** avanti.
- Nella `death` il bastone cade con lei (l'arma si perde, RF-80): niente di nuovo.

### 2.7 Le sottoclassi (dopo la MVP, SNZ-52)

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Via della Purificazione** | cure più forti e **protezione** | *Cerchio puro* — un cerchio a terra che cura chi ci sta dentro per qualche secondo; *Barriera* — uno scudo di luce che **assorbe** i prossimi colpi, su chi la usa e sui vicini | fascia **oro del santuario** (`città, oro 2` #dcab48, in ombra `città, oro 1` #b5832c) con il **campanello** in bruno (`campo base, legno 1` #664229) | le **zone posate a terra** (le stesse delle trappole del Cacciatore); la **barriera** (punti che si consumano prima della vita). *Provvisoria*: Barriera = `modifier` forte su `damage_reduction` per pochi secondi |
| **Via dei Sigilli** | gli **ofuda**: talismani di carta che **bloccano** e un'**aura** che indebolisce | *Ofuda* — lancia un talismano che **blocca** il primo nemico colpito per qualche secondo; *Aura del sigillo* — i nemici vicini fanno meno danno per qualche secondo | fascia **viola glicine** (`campo base, fiori viola 3` #7d5ba0, in ombra `fiori viola 2` #634683) con l'**ofuda** chiaro (`campo base, fiori bianchi 3` #ece7dc) | la forma `projectile` (SNZ-20); lo **stato «bloccato»** (fermo e senza attacchi: lo stesso del Tuono, §3.9); la forma del gruppo rivolta ai **nemici**. *Provvisorie*: Ofuda = `projectile` + `modifier` sulla velocità (rallenta invece di bloccare, dopo SNZ-115); Aura = `melee_arc` a 360° + `modifier` negativo su `damage` dei nemici colpiti, **nessun sistema nuovo** |

**L'ofuda** (`ofuda`, nuovo, solo della Via dei Sigilli): una striscia di carta **2 × 4 × 1** col segno d'inchiostro
e il sigillo rosso; nel tiro sta sul `socket_mano_arma` (la destra libera), poi vola come la freccia di SNZ-20.

## 3. Taiko

### 3.1 Chi è

**Chi porta il tamburo dei segnali.** In ogni villaggio delle vallate c'è un grande tamburo: suona per le feste e
**chiama a raccolta** quando arrivano i goblin. Il Taiko è chi se lo carica sulla schiena e lo porta dove si
combatte: il suo battito **tiene insieme il gruppo**, e un colpo forte fa tremare la terra.

- **Ruolo**: S/D. Potenzia chi gli sta vicino e colpisce tutti i nemici intorno.
- **Il maestro**: **Dongorō**, un vecchio Tanuki che suona il tamburo grande della città alle feste di luna (i
  Tanuki si battono la pancia come un tamburo, `PERSONAGGI-TANUKI.md`); insegna il sanzen del Taiko (§3.9).

### 3.2 La sagoma

**La gobba del tamburo.** Di profilo, una **massa tonda dietro la schiena**, dalla vita alle spalle; i gomiti alti,
una bacchetta per mano. È l'unica classe che si riconosce **di profilo** prima che di fronte.

| Prova | Che cosa deve dire |
|---|---|
| Di spalle | il tamburo copre la schiena; dalla camera, che guarda un po' dall'alto, si vede **la pelle di sopra** col *tomoe* dipinto |
| Di profilo | il tamburo sporge **9** dietro la schiena (telaio e tamburo): il personaggio è profondo il doppio |
| In guardia | le bacchette basse ai fianchi, le punte in avanti; i gomiti un po' larghi |
| Accanto a un Guerriero | il Guerriero è **largo di lato**, il Taiko è **profondo**; di spalle il Guerriero ha la linea diagonale della spada, il Taiko un blocco tondo |

### 3.3 Il tamburo e le bacchette: `mod_tamburo` e `arma_bachi` (nuovi)

Un'arma nuova, **`taiko_drum`** (famiglia **`drum`**, più `melee`): le **bacchette** in mano e il **tamburo**
sulla schiena, che è un **modulo dell'arma** come la faretra dell'Arciere (GA-6): **sparisce se l'arma non c'è**.
Morendo si perde tutto, e il Taiko rinasce leggero.

**Le bacchette** (`arma_bachi`, *bachi*): **1 × 9 × 1** (≈ 56 cm), legno chiaro; le 2 in fondo fasciate nel
**colore primario dei vestiti**. Pivot a 2 dal fondo, sul `socket_mano_arma` e sul `socket_mano_secondaria`: lo
**stesso file** nelle due mani, a specchio. Crescono lungo −y del pugno, come la spada. **Restano sempre in mano**:
sono leggere, e così il Taiko si riconosce anche camminando in città. Nessun posto a riposo.

**Il tamburo** (`mod_tamburo`, un *nagadō-daiko* piccolo), sul `socket_schiena`:

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Corpo | **8 × 10 × 8**, in piedi (le pelli in alto e in basso) | sezione tonda a gradini: gli spigoli tolti, 6 di lato in cima e in fondo |
| Pelle di sopra e di sotto | 1 strato ciascuna, dentro i 10 | color pelle conciata; su quella di sopra il ***tomoe*** a tre virgole dipinto |
| Borchie | un giro sotto ogni pelle, una ogni 2 voxel | **a filo** del corpo, solo colore: se sporgessero toccherebbero le braccia |
| Telaio | 6 × 8 × 1 fra la schiena e il tamburo | legno scuro |
| Cinghie | 2 di larghezza, dal telaio sopra le spalle fino alla vita, davanti | cuoio, toni `c`/`d`; passano fra il collo (x ±2) e le braccia (x ±4,5) |

- **Dove sta sul base**: il tamburo va **da 18 a 28 da terra** (dalla vita a 1 sopra la cima delle spalle), staccato
  di 1 dalla schiena (il telaio). Proposta per il socket: **(0, 4, 3)** dal pivot del `torso`, al centro della
  faccia del telaio che tocca la schiena; il modulo cresce verso **+z** (dietro). La conferma l'architetto.
- **Perché 8 di diametro**: le braccia del base stanno da x ±4,5 a ±7,5. Un tamburo largo più di 8 **sfrega le
  braccia** quando oscillano indietro nella camminata. Il tamburo è «grosso» in **altezza e profondità**, non in
  larghezza: di spalle sta dentro la figura del busto.
- **Perché la cima a 28**: la testa va da 28 a 36 e da z −4 a +4. Più in alto, il tamburo toccherebbe la nuca
  quando la testa guarda in su.
- **Le gambe**: le cosce, anche nella corsa, restano sotto il bacino (17); il fondo del tamburo è a 18.

### 3.4 Il tamburo sulle altre razze

Il tamburo ha la **stessa misura per tutti** (TN-7). Il corpo dice dove sta il `socket_schiena` (PA-R5).

| Razza | Dove va il tamburo | Che cosa guardare |
|---|---|---|
| Taglia alta (Kijin, Ryujin, Kodama, Elfi) | sulla schiena, cima a 1 sopra le spalle | i Kijin hanno le braccia più larghe: c'è più spazio. Gli Elfi: il tamburo sopra il mantello corto, come la faretra |
| Taglia bassa (Tanuki, Iwabito, Nani) | sulla schiena, cima a 1 sopra le spalle | il fondo scende **sotto il bacino**: nella corsa la coscia può toccarlo; si guarda nel foglio (C2). Tanuki: la coda pende **sotto** il tamburo |
| **Kappa** (guscio) e **Tengu** (ali) | **al fianco sinistro, fuori dalla mano**: la faccia interna a x −8,5, appeso alla cinghia che scende dalla spalla destra | la figura si allarga di 9 a sinistra, ed è voluto (PA-R5: «il tamburo al fianco di un Kappa sarà grande»); così non tocca né il braccio, né la coscia, né il guscio o l'ala |
| Kitsunebito | sulla schiena | la coda sale dietro fino a ≈ 27 e **passa dove sta il tamburo**. Se nel foglio si toccano, il tamburo va al fianco come Kappa e Tengu (la stessa via che i Nekomata hanno già scritto per sé) |
| Nekomata | sulla schiena | le code salgono dietro il tamburo; se si toccano, al fianco (`PERSONAGGI-NEKOMATA.md` §8) |

**Le animazioni del tamburo al fianco.** Nelle abilità il Taiko batte la pelle di sopra **da sopra le spalle** (§3.8).
Con il tamburo al fianco quel gesto batte l'aria. Propongo (TK-4) che **i corpi di Kappa e Tengu portino le loro
versioni** di `drum_beat` e `drum_slam`, coi colpi di lato: per PA-R3 un'animazione della razza con lo stesso nome
**vince osso per osso**. Sono due animazioni per razza, usate solo dal Taiko. Serve che l'architetto confermi che la
razza vince anche sulle animazioni **di classe** (è il punto di CL-3 su come si fondono).

### 3.5 Il tamburo e la camera

Con la camera unica (PA-R4: perno a 1,5 m dai piedi, cioè ≈ 32 voxel del base; camera a ≈ 2,1 m):

- la cima del tamburo (28) sta **sotto il perno** e **sotto la testa**: la camera, che guarda un po' dall'alto,
  vede la pelle di sopra, ma il tamburo **non copre il mondo davanti**;
- di spalle il tamburo è largo 8, **meno del busto** (10): non allarga il personaggio sullo schermo. Sporge solo
  verso la camera, di 9 (≈ 42 cm in scena), e quindi appare un po' più grosso della schiena;
- al fianco (Kappa, Tengu) allarga la figura da un lato: quando la camera è sopra quella spalla (si cambia spalla,
  `camera_swap_shoulder`) il tamburo è il pezzo più vicino al centro. Sta sotto la vita del personaggio, lontano dal
  centro dello schermo; **si guarda nel collaudo**, con le due spalle.

### 3.6 Le abilità (proposta per il Game designer)

| Abilità | Che cosa fa | Con che cosa si fa | Animazione |
|---|---|---|---|
| Attacco base | due colpi rapidi di bacchetta, sinistra e destra | `basic_strike` | `jab_left` e `jab_right` (ci sono), alternati se il gioco lo permette; se no `jab_right` |
| **Battito di guerra** (`war_beat`) | per qualche secondo chi lo usa e i vicini **fanno più danno** | **oggi**: `self` + `modifier` su `damage`. **Poi**: la forma del gruppo (MK-2) | `drum_beat`: le braccia salgono sopra la testa e le bacchette scendono dietro, sulla pelle di sopra: **due colpi** («don, don»); la testa batte il tempo |
| **Onda del tamburo** (`drum_wave`) | un colpo forte che fa male a **tutti i nemici intorno** | `melee_arc` con arco di **360°** + `damage` con `scale` (la forma lo permette già) | `drum_slam`: un colpo solo con le due bacchette insieme, il busto che si piega in avanti; un anello di polvere a terra (le particelle di SNZ-113) |

- **Il Battito al livello 1**: è la classe, e da solo vale su chi lo usa. L'Onda più avanti.
- **Nessun effetto nuovo** per le due abilità; il Battito diventa di gruppo con MK-2.
- **Da verificare** (Developer): che `melee_arc` a 360° non prenda i **compagni** vicini; vale anche per il
  Fendente largo del Guerriero.
- **Modificatori della classe** (direzione, CL-6): `max_health` un po' più alto dell'Arciere (porta un tamburo),
  **velocità un po' più bassa**; `damage` uguale.

### 3.7 Da solo

Chi gioca da solo col Taiko **si potenzia** col Battito e **sgombera chi lo circonda** con l'Onda: è il supporto
che da solo combatte meglio. Ciò che gli manca è la cura: restano le pozioni.

### 3.8 Pose ed espressioni

- `idle_taiko` (CL-1): bacchette basse ai fianchi, punte avanti; ogni tanto **batte due colpi** sulle cosce o
  nell'aria, a tempo. Disarmato, la stessa posa: batte con le mani aperte.
- `run_taiko`: gomiti alti e larghi, le bacchette che pompano come in una marcia; il busto un po' avanti per il
  peso del tamburo.
- Espressione nel Battito: **bocca aperta che grida** il tempo; nell'Onda: **denti stretti**.
- Nella `death`: se il corpo cade **sulla schiena**, il tamburo entra nel pavimento. Si guarda nel foglio (C2);
  se succede, il Taiko ha la sua `death` che cade di fianco.

### 3.9 Le sottoclassi (dopo la MVP, SNZ-52)

| Sottoclasse | L'idea | L'abilità che aggiunge | Il segno (CL-5) | Che cosa serve al gioco |
|---|---|---|---|---|
| **Ritmo di Guerra** | il gruppo combatte **a tempo**: i battiti tengono vivi i potenziamenti | *Tempo di marcia* — il gruppo corre più veloce per qualche secondo; *Ritmo* (passiva) — chi usa un'abilità **a tempo** col battito (che si vede e si sente) allunga i potenziamenti del Taiko | fascia **arancio brace** (`campo base, foglie arancio 4` #cf7a35, in ombra `foglie arancio 3` #b8622c) con **due bacchette incrociate** scure (`dungeon, legno scuro 1` #3a2a22) | il **ritmo**: un battito di gioco che si vede e si sente, e un controllo «a tempo» con una finestra larga, che regga il ritardo della rete; la forma del gruppo; la velocità (SNZ-115). *Provvisoria*: Tempo di marcia = `self` + `modifier` sulla velocità |
| **Tuono** | colpi di tamburo che **spingono** e **stordiscono** | *Colpo di tuono* — un'onda a cono davanti che **respinge** i nemici; *Rombo* — i nemici vicini restano **storditi** per un attimo | fascia **turchese tempesta** (`città, vortice 3` #3f9aa6, in ombra `città, vortice 2` #235c78) col **fulmine** chiaro (`città, oro 3` #f3cd74) | la **spinta**; lo **stato «bloccato»** (lo stesso della Via dei Sigilli: un sistema per due). *Provvisorie*: Colpo di tuono = `melee_arc` largo + `damage` alto; Rombo = `melee_arc` a 360° + `modifier` negativo su `damage` dei nemici |

## 4. La tavolozza degli oggetti

Solo colori della tavolozza del gioco (`gioco/asset/modelli/tavolozza.json` e STILE-VOXEL §4.1). «Tinta» vuol dire il
**colore primario dei vestiti** scelto alla creazione, coi quattro toni `tinta` della tavolozza, come la spada.

| Oggetto | Parte | Colore |
|---|---|---|
| `arma_bastone_suzu` | asta | `dungeon, legno scuro 2` #4a362b, `legno scuro 3` #5a4436 |
| | puntale | `città, ferro chiaro 2` #757b87 |
| | impugnatura, nastri di stoffa | tinta |
| | campanelli | `città, oro 2` #dcab48; in ombra `città, oro 1` #b5832c; il punto di luce `città, oro 3` #f3cd74 |
| | nastri di carta | `campo base, fiori bianchi 3` #ece7dc, `fiori bianchi 4` #faf6ee |
| `ofuda` | carta | `casa, cera 2` #ece2c2 |
| | segno d'inchiostro | `dungeon, ferro 2` #2a2b33 |
| | sigillo | `casa, tappeto 3` #8c3d45 |
| `arma_bachi` | legno | `campo base, legno 5` #c39362, `legno 4` #b18051 |
| | fasciatura | tinta |
| `mod_tamburo` | corpo | `campo base, legno 2` #8a5c39, `legno 3` #9f6e45 |
| | pelli | `casa, cera 1` #d8cba6, `casa, tela 3` #bba67f |
| | *tomoe* | `città, tenda rossa 2` #8a3634 |
| | borchie | `città, ferro chiaro 3` #939aa5, `ferro chiaro 2` #757b87 |
| | telaio | `dungeon, legno scuro 1` #3a2a22 |
| | cinghie | `c` #462e31, `d` #5b3e40 (STILE-VOXEL §4.1) |

Le fasce delle quattro sottoclassi sono in §2.7 e §3.9: **oro**, **viola glicine**, **arancio brace**, **turchese
tempesta**, diverse dal rosso, blu, verde, bianco e marrone del Guerriero e dell'Arciere.

## 5. Che cosa serve, in pratica

**Per le due classi (quando escono):**

1. **Game designer**: `miko` e `taiko` in `classi.json` (con le famiglie `bell` e `drum`, CL-2); le armi
   `bell_staff` e `taiko_drum` in `oggetti.json`; i numeri delle quattro abilità e dei modificatori.
2. **Voxel artist**: `arma_bastone_suzu` (con l'osso `nastri`), `arma_bachi`, `mod_tamburo`; le animazioni
   `idle_miko`, `run_miko`, `bell_prayer`, `warding_bell`, `idle_taiko`, `run_taiko`, `drum_beat`, `drum_slam`;
   le versioni di `drum_beat` e `drum_slam` nei corpi di Kappa e Tengu (TK-4); nel foglio delle taglie (C2), il
   tamburo sulle tre taglie, sulle code (Kitsunebito, Nekomata, Tanuki) e nella `death`.
3. **Architetto**: la forma del gruppo (MK-2), il `socket_schiena` per il tamburo (TK-3) e al fianco per Kappa e
   Tengu, la precedenza razza > classe nelle animazioni (TK-4).
4. **Developer Godot**: la forma del gruppo; il tamburo come modulo dell'arma (come la faretra); la prova che
   `melee_arc` a 360° non prende i compagni.

**Dopo, con le sottoclassi**: le zone a terra, la barriera, lo stato «bloccato» (Sigilli e Tuono), la spinta, il
ritmo, l'ofuda come proiettile.

## 6. Dipendenze

| Che cosa | Aspetta |
|---|---|
| Abilità di gruppo che valgono sui compagni | la forma del gruppo (MK-2); fino ad allora `self` |
| Velocità del Taiko | SNZ-115 |
| Ofuda (Via dei Sigilli) | SNZ-20 (`projectile`) |
| Tempo di marcia, Ofuda provvisorio | SNZ-115 |
| Prova delle sottoclassi | SNZ-133 (manichino) e SNZ-52 (sottoclassi) |
| Il tamburo al fianco | i socket di funzione nei corpi di Kappa e Tengu (PA-R5, C2) |

## 7. Che cosa non cambia

Gli effetti `damage`, `heal`, `modifier`; le forme di oggi; le animazioni comuni; le regole CL-1 … CL-6; nessuna
rianimazione. Gli ID `miko` e `taiko` restano quelli del catalogo. Le abilità sono **dati** (E-1).

## 8. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| **MK-1** | **Un supporto serve anche da solo**: ogni abilità per il gruppo prende anche chi la usa; il danno base dei supporti non è più basso; vale per la Miko e per il Taiko |
| **MK-2** | Il primo sistema nuovo è **la forma del gruppo**: `circle` (ARCHITETTURA §11.3) con un campo `allies`/`enemies`; serve anche all'`aura` del Goblin Capo. Fino ad allora le abilità di gruppo usano `self` |
| **MK-3** | **«Miko» per tutti**: nome della classe uguale per chiunque, senza articolo nei testi, nessun vestito della classe; le sottoclassi diventano **Via della Purificazione** e **Via dei Sigilli**. Alternativa scartata ma possibile: **Kannagi** |
| **MK-4** | **Miko**: chi tiene i santuari di strada, S, dritta, **bastone nella sinistra**; maestro **Suzuha** (Kodama) |
| **MK-5** | L'arma `bell_staff` (famiglia `bell`) è `arma_bastone_suzu`: **26** voxel, cima di campanelli 5 × 5 × 5, nastri su un osso |
| **MK-6** | Abilità: **Preghiera dei campanelli** (`heal`, livello 1) e **Campana che protegge** (`damage_reduction`); attacco base col puntale (`jab_left`); nessun effetto nuovo |
| **MK-7** | Via della Purificazione: Cerchio puro e Barriera, fascia **oro** col campanello; Via dei Sigilli: Ofuda e Aura del sigillo, fascia **viola glicine** con l'ofuda |
| **MK-8** | Lo **stato «bloccato»** è un sistema solo, per la Via dei Sigilli e per il Tuono |
| **TK-1** | **Taiko**: chi porta il tamburo dei segnali, S/D, la gobba del tamburo; maestro **Dongorō** (Tanuki); MK-1 e MK-2 valgono anche qui |
| **TK-2** | L'arma `taiko_drum` (famiglia `drum`): le **bacchette** in mano (9 voxel, sempre in mano) e il **tamburo** come modulo dell'arma, che sparisce senza l'arma |
| **TK-3** | Il tamburo è **8 × 10 × 8**, in piedi, da 18 a 28 da terra sul base, staccato di 1 dalla schiena; `socket_schiena` proposto a (0, 4, 3) dal `torso`, da confermare. Largo 8 per non toccare le braccia, cima a 28 per non toccare la nuca |
| **TK-4** | Su **Kappa e Tengu** il tamburo va **al fianco sinistro, fuori dalla mano**; i loro corpi portano le versioni di lato di `drum_beat` e `drum_slam`, che vincono per PA-R3 (da confermare: la razza vince anche sulla classe). Kitsunebito e Nekomata: sulla schiena, al fianco se le code lo toccano |
| **TK-5** | Camera unica: il tamburo sta sotto il perno e sotto la testa, e di spalle è più stretto del busto; al fianco si guarda nel collaudo con le due spalle |
| **TK-6** | Abilità: **Battito di guerra** (`damage` a tempo, livello 1) e **Onda del tamburo** (`melee_arc` a 360°); attacco base con `jab_left`/`jab_right`; nessun effetto nuovo |
| **TK-7** | Ritmo di Guerra: Tempo di marcia e Ritmo, fascia **arancio brace** con le bacchette incrociate; Tuono: Colpo di tuono e Rombo, fascia **turchese tempesta** col fulmine |
| **TK-8** | Il Taiko è un po' **più lento** e ha un po' **più vita** (CL-6); i valori sono del Game designer |
