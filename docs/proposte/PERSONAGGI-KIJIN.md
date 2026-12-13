# Scheda — Kijin

> **Proposta del Character designer, 13/12/2026, approvata dall'utente il 13/12/2026** («Approvo tutto»:
> J-1 … J-8 di §10 sono decisioni; J-8 resta da sciogliere con l'architetto). Seconda scheda del catalogo di
> `docs/proposte/PERSONAGGI.md` (§3), e la prima di **taglia alta**: fissa come si allunga il modello
> base, e vale da regola per Kodama, Ryujin ed Elfi. Misure in voxel da 1/16 m, ossa e socket dello
> scheletro comune (`docs/STILE-VOXEL.md` §9-§10). Dove la guida o `docs/ARCHITETTURA.md` §7.4 dicono
> altro, valgono loro. I numeri di gioco (il passivo) sono del game designer. Le decisioni sono numerate
> **J-1 … J-8** (§10).

> **Corretta il 13/12/2026** dalle decisioni approvate dell'architetto (`PERSONAGGI-ARCHITETTURA.md`, PA-R1 …
> PA-R10): orecchie e coda stanno nel modello del corpo della razza, su ossa loro (PA-R3, PA-R8); niente scala
> nelle animazioni (PA-R10); le misure si rileggono nelle convenzioni del `.bbmodel` (PA-R9).

## 1. Chi sono

La **gente-demone**: *ki* è l'oni, *jin* la persona. Discendono dagli oni delle montagne che, dopo
l'ultima guerra, hanno appeso la clava al muro e sono scesi a valle a vivere fra la gente.

- **Carattere**: rumorosi, generosi, permalosi. Amano la festa, il sake e i tamburi. Un Kijin non mente:
  dice quello che pensa, anche quando sarebbe meglio di no.
- **Il peso della storia**: in città qualcuno li guarda ancora storto. È un colore per i dialoghi degli
  NPC, non una penalità (vedi J-7).
- **Il passivo**: sono forti di schiena, **portano più peso nell'inventario**. Nessun bonus al danno:
  un Kijin Arciere è un buon arciere quanto un Kitsunebito.
- **La clava di ferro** (*kanabō*) è il loro simbolo: la tengono appesa in casa anche quando combattono
  con altro. Al campo base è un oggetto d'arredo, non un'arma della razza.

Stanno bene (senza alcun bonus) con Guerriero, Monaco, Taiko e Paladino, e coi job di Fabbro e Cuoco.

## 2. La sagoma in una riga

**Il più alto e il più largo di spalle fra le razze giocabili, con due corna sulla fronte, una criniera
che scende sulla nuca e la pelle di un colore che nessun altro ha.** Niente coda: di spalle si leggono le
corna sopra la testa e il dorso largo.

| Prova | Che cosa deve dire |
|---|---|
| Sagoma di fronte, a un colore | due coni sopra la fronte, spalle che sporgono oltre la testa |
| Sagoma di spalle, a un colore | corna e criniera sopra un dorso a trapezio |
| Sagoma di fianco | petto profondo, mani grandi, le corna appena inclinate in avanti |
| Accanto a un **Ryujin** | Ryujin: corna **ramificate** all'indietro, scaglie, **coda**. Kijin: corna **a cono** in avanti, pelle liscia, nessuna coda |
| Accanto a un **Umano** | a pari colore di pelle umana non si confondono, perché i Kijin hanno solo pelli loro (§5) |

## 3. Proporzioni: la taglia alta

### 3.1 La regola della taglia alta (vale per tutte le razze alte)

Si allungano i segmenti (le posizioni dei pivot nel padre, STILE-VOXEL §10.4) e i blocchi che li
riempiono; **nessun osso nuovo, nessun pivot fuori dall'articolazione**, così le animazioni comuni
funzionano. Il voxel artist allunga **cosce, stinchi, petto e braccio** di 1 ciascuno:

| Misura | Base (media) | **Alta** | Differenza |
|---|---|---|---|
| Caviglia | 3 | 3 | — |
| Ginocchio | 10 | **11** | stinco 7 → 8 |
| Anca e inforcatura | 17 | **19** | coscia 7 → 8 |
| Pivot del busto (vita) | 19 | **21** | — |
| Collo / pivot della testa | 28 | **31** | petto 5 → 6 |
| Spalla (pivot) | 25 | **28** | +1 sul busto |
| Gomito | 21 | **23** | braccio 6 → 7 |
| Polso | 16 | **18** | avambraccio come il base |
| Punta delle dita | 13 | **15** (14 con la mano dei Kijin, §3.2) | 4-5 sotto l'inforcatura, come nel base |
| Cima della testa | 36 | **39** | |

In scena, alla scala 0,75: **1,83 m** (1,97 m con le corna) contro 1,69 m del base. Le porte da 3 m e i
soffitti da 4 m (ARCHITETTURA A-34) li fanno passare senza ritocchi.

### 3.2 Che cosa cambia solo per i Kijin

Oltre alla taglia alta, i Kijin sono **larghi**. La guida permette di sostituire `head`, `hand` e
`foot`; il busto largo è una **sostituzione nuova** (J-2):

| Parte | Base | Kijin | Note |
|---|---|---|---|
| Petto | 10 × 5 × 5 | **12 × 6 × 6** | `kijin_torso`, spalle squadrate più larghe |
| Spalla (pivot) | ±6 | **±7** | le braccia restano attaccate ai lati del petto |
| Larghezza con le braccia | 16 | **18** | |
| Mano | 4 × 3 × 4 | **5 × 4 × 5** | `kijin_hand`, mani grandi da lavoro |
| Piede | 3 × 3 × 5 | **4 × 3 × 6** | `kijin_foot`, scalzi o con le geta |
| Bacino, vita, addome | — | come il base | la vita stretta resta: il trapezio si legge meglio |
| Arti | 3 × 3 | **3 × 3** | spessi come il base: la forza sta nelle spalle e nelle mani |

### 3.3 Testa e viso

| Parte | Modulo | Misura | Note |
|---|---|---|---|
| Testa | `base_head` | 8 × 8 × 8 | il cubo neutro |
| Arcata | `mod_arcata_kijin` (nuovo) | 8 × 1 × 1 | sopracciglio unico e pesante sopra gli occhi; **ha il suo pivot** e si inclina per le espressioni (§6) |
| Occhi | `mod_occhio_giallo` | 2 × 2 × 1 | gialli emissivi, già nella guida |
| Naso | `mod_naso_croce` | 4 × 3 × 2 | largo |
| Bocca | `mod_bocca_zanne_su` | 6 × 4 al più | due zanne corte che salgono dal labbro di sotto: il segno degli oni |

### 3.4 Le corna: `mod_corno_kijin` (nuovo)

- **Dove**: socket nuovi `corno_sx` / `corno_dx` sull'osso `head` a **(±2, 8, 2)**, sulla cima verso la
  fronte; il destro è lo specchio del sinistro. Per il corno unico, `corno_centro` a **(0, 8, 2)**.
- **Forma**: cono a scalini, base 2 × 2, poi 2 × 1 e la punta 1 × 1; inclinato **15° in avanti**.
- **Colori**: corno avorio (i toni di `cloth_linen`), la punta più scura (`hair_grey`, il tono più
  basso).
- **Tre forme alla creazione** (J-3):

  | Forma | Altezza | Socket |
  |---|---|---|
  | **Due corna corte** *(predefinita)* | 3 | `corno_sx`, `corno_dx` |
  | **Due corna lunghe** | 5 | `corno_sx`, `corno_dx` |
  | **Un corno solo** | 4 | `corno_centro` |

- **Copricapi**: come per le orecchie dei Kitsunebito (K-5), un elmo o un cappello **lascia fuori le
  corna**. È la stessa regola per gli oggetti da testa, da chiedere una volta sola all'architetto.

### 3.5 La criniera: `mod_criniera_kijin` (nuovo)

Sul socket `cappello`: capelli folti e dritti, 8 × 3 × 8 sulla cima con una ciocca di 6 × 5 × 2 che
scende **sulla nuca fino al collo**. È metà della sagoma vista di spalle. Tinta `hair_*`, a scelta.

## 4. Il corpo e il vestito di base

- **Pelle** solo fra le tinte dei Kijin (§5).
- **Vestito di base** (quello che resta dopo la morte): il **perizoma a strisce di tigre**, il segno
  classico degli oni, con le braghe di tigre fino al ginocchio (`mod_coscia_braghe` con la texture a
  strisce, J-5); una **corda spessa** in vita, intrecciata, col nodo davanti; un gilet corto senza maniche
  (*happi*) aperto sul petto, nelle tinte `cloth_*`. Le braccia nude mostrano la pelle: è il colore di
  riconoscimento.
- **Piedi**: scalzi, o con le *geta* (zoccoli di legno a due denti) dipinte nella texture.
- Il **segno del job** (PERSONAGGI §5.1) si aggiunge sopra come per tutte le razze.

## 5. Tavolozza

Il colore saturo di riconoscimento (STILE-VOXEL §6) è **la pelle**. Perciò il vestito di base resta
spento: niente rossi forti addosso a un Kijin rosso.

Tinte **nuove** in `gioco/dati/tinte.json`, `use: "skin"`, con 4 toni come le altre (J-4):

| ID | Kijin | Toni proposti | Da dove |
|---|---|---|---|
| `skin_oni_red` *(predefinita)* | **Rosso** | #b2574a · #a04c41 · #8c4038 · #76352f | dal rosso #7a343f del riferimento, schiarito |
| `skin_oni_blue` | **Blu** | #6f84a0 · #61768f · #536780 · #46586e | |
| `skin_oni_ash` | **Cenere** | #978ea1 · #887f92 · #776f81 · #665f70 | la lavanda #978ea1 del riferimento |
| `skin_oni_green` | **Verde** | #7b8a5a · #6c7a4f · #5d6a44 · #4e5a3a | dal verde spento #67774e del riferimento, più chiaro |

Il verde va controllato accanto al goblin (#789550): se si confondono, si scurisce o si toglie.

| Parte | Colore |
|---|---|
| Corna | i toni di `cloth_linen`, la punta col tono più basso di `hair_grey` |
| Occhi | `E` #f1c669 · `F` #e6b25a, emissivi |
| Zanne | `W` #cbb3a2 · punta `w` #e7cfbe (tavolozza comune) |
| Strisce di tigre | `cloth_ochre` con strisce in `k` #3d303c |
| Corda in vita | i toni di `cloth_linen` |

## 6. Espressioni

Niente orecchie né coda che si muovono: i Kijin parlano con **l'arcata, la bocca e le spalle**. Per
questo l'arcata è un pezzo a parte, col suo pivot.

| Espressione | Occhi e bocca | Arcata | Corpo |
|---|---|---|---|
| **Riposo** | occhi normali, bocca chiusa con le zanne | dritta | spalle larghe e ferme |
| **Felice** (una risata) | occhi a mezzaluna, bocca aperta | su di 10° | testa all'indietro, spalle che sobbalzano |
| **Arrabbiata** | occhi stretti, bocca a ghigno (`mod_bocca_ghigno`) | **giù di 20°** al centro | spalle alzate, mani chiuse |
| **Sorpresa** | occhi grandi, bocca aperta | su di 20° | mezzo passo indietro |
| **Ferita / triste** | occhi socchiusi | giù di 10° ai lati | spalle che cadono, testa bassa |
| **Imbarazzata** (raro, ed è il bello) | occhi di lato | su di 5° | una mano grande dietro la nuca |

## 7. Pose

Le pose di prova del base (STILE-VOXEL §9.4) valgono anche qui, con le misure alte; in più, per il voxel
artist:

1. **Riposo**: piedi larghi, peso basso, braccia un po' staccate dal corpo, il respiro che si vede nelle
   spalle.
2. **Corsa**: busto in avanti, braccia larghe; pesante ma non lenta.
3. **Seduta al campo base**: a gambe incrociate per terra, i gomiti sulle ginocchia.
4. **Emote del tamburo**: si batte il petto due volte coi pugni (piace al Taiko).
5. **Emote del brindisi**: alza una ciotola di sake e la svuota d'un fiato.
6. **Il saluto**: inchino corto e secco, un pugno nel palmo dell'altra mano.
7. **Morte**: cade in ginocchio, poi di lato; l'ultima cosa che si abbassa è l'arcata.

## 8. Capsula, camera e combattimento

- **Capsula uguale per tutte le razze**: quella del giocatore (`gioco/scenes/gameplay/player.tscn`:
  urto 0,4 × 1,8 m, colpo 0,5 × 1,9 m) non cambia coi Kijin. Una capsula più grande vorrebbe dire
  essere colpiti di più, e la razza non deve toccare il combattimento (PERSONAGGI §1). Le corna escono un
  po' dalla capsula: si vedono passare attraverso i rami bassi, ed è accettato (J-6).
- **Camera sopra la spalla**: con il dorso largo e la testa più alta, un Kijin copre più schermo degli
  altri. **[da decidere: architetto]** se la camera si sposta in base alla taglia (alta, media, bassa) o
  resta una sola (J-8).

## 9. Che cosa serve, in pratica

| Pezzo | Chi | Nuovo o esistente |
|---|---|---|
| varianti alte di `thigh`, `shin`, `upper_arm` e del busto | voxel artist | nuove, valgono per tutte le razze alte |
| `kijin_torso`, `kijin_hand`, `kijin_foot` | voxel artist | nuove (sostituzioni) |
| `mod_arcata_kijin`, `mod_corno_kijin`, `mod_criniera_kijin` | voxel artist | nuovi |
| socket `corno_sx` / `_dx` / `_centro` su `head` | voxel artist (e architetto per i copricapi) | nuovi |
| `mod_occhio_giallo`, `mod_naso_croce`, `mod_bocca_zanne_su`, `mod_bocca_ghigno`, `mod_coscia_braghe` | — | esistenti |
| texture a strisce di tigre | voxel artist | nuova |
| tinte `skin_oni_*` in `gioco/dati/tinte.json` | game designer o developer | 4 voci nuove |
| razza `kijin` in `gioco/dati/razze.json` | developer / game designer | nuova voce |
| passivo «più peso nell'inventario» | game designer e developer | effetto nuovo |
| testi it/en del nome e della descrizione | chi scrive i testi | nuovi |

## 10. Decisioni (approvate dall'utente il 13/12/2026)

| # | Decisione |
|---|---|
| J-1 | **Taglia alta = +1 a coscia, stinco, petto e braccio** (39 di altezza): la regola vale per tutte le razze alte |
| J-2 | I Kijin hanno anche un **busto largo** (12), **mani e piedi grandi**: una sostituzione del busto, nuova rispetto alla guida |
| J-3 | Tre forme delle corna alla creazione: **due corte** (predefinita), **due lunghe**, **una sola** |
| J-4 | Quattro pelli **solo dei Kijin**: rosso (predefinita), blu, cenere, verde |
| J-5 | Vestito di base con **perizoma e braghe a strisce di tigre**, corda in vita e gilet *happi* |
| J-6 | **Capsula uguale per tutte le razze**: le corna possono uscirne |
| J-7 | La diffidenza della città è **solo colore nei dialoghi**, nessuna penalità nei rapporti con gli NPC |
| J-8 | Camera per taglia o camera unica: da decidere con l'architetto |
