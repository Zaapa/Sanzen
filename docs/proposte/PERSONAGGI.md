# Proposta — Razze, classi, sottoclassi e job di Sanzen

> **Proposta del Character designer, 13/12/2026. Rosa approvata dall'utente in chat il 13/12/2026**
> («non taglio nulla, mi piace tutto»; l'Incisore di rune al posto del Calligrafo; le razze e le classi
> occidentali dentro). Non cambia la MVP (RF-11: 1 razza, 2 classi, 2 job, niente sottoclassi): descrive
> il **catalogo dopo la MVP**, da cui le card prenderanno un contenuto alla volta. Numeri, abilità e
> bilanciamento sono del game designer; i modelli del voxel artist; le schede complete (tavolozza,
> espressioni, pose) arrivano una per card.
> Le decisioni dell'utente sono numerate **C-1 … C-6** (§7); i punti aperti in §8.

## 1. I quattro sistemi, ognuno risponde a una domanda

| Sistema | Domanda | Che cosa tocca | Quando si sceglie |
|---|---|---|---|
| **Razza** | Chi sei? | il corpo, la sagoma, 1 passivo | alla creazione, fissa |
| **Classe** | Come combatti? | l'arma, il ruolo nel gruppo, le abilità | alla creazione, fissa (D-35) |
| **Sottoclasse** | Come la classe diventa *tua*? | la build, le abilità avanzate | a un livello soglia, **fissa** (C-3) |
| **Job** | Che cosa fai al campo base? | la produzione, l'economia | alla creazione, fisso (D-27) |

Regole di disegno:

1. **Il passivo di razza non tocca il danno né le difese in combattimento**: riguarda esplorazione,
   vita al campo, economia o rapporti. Così nessuna razza è obbligata per una classe.
2. **La classe si legge dall'arma, la razza dalla testa e dalla coda.** Due spadaccini di razze diverse
   devono sembrare spadaccini entrambi, e diversi fra loro.
3. **Tutto si riconosce di spalle** (terza persona, D-53): corna, orecchie, code, ali, gusci e capigliature
   contano più del viso.
4. **Il segno del job è del corpo, non un oggetto** (tatuaggio, fascia, insegna sulla pelle o sul vestito
   di base): morendo si perde l'equipaggiamento (D-05), non l'identità.

## 2. L'eco orientale

Il tono del mondo è un fantasy con un'**eco orientale** (folklore giapponese, un po' di Cina e Corea)
che **non chiude** le strade occidentali: Nani, Elfi, Paladino e Negromante stanno nel catalogo accanto a
Kitsunebito, Onmyoji e Miko (C-1, C-4).

Gancio di lore: **sanzen**, nello Zen, è il colloquio privato fra l'allievo e il maestro. In Sanzen la
**sottoclasse si sceglie in un sanzen col maestro della propria classe**, in città, al livello soglia
(proposta: 10). Poiché la scelta è per sempre (C-3), prima del colloquio il maestro fa giocare una
**prova** per ogni sottoclasse.

## 3. Razze (12)

Taglie sul modello base alto 36 (STILE-VOXEL §2): **bassa ≈ 30, media 36, alta ≈ 40**, ottenute
allungando o accorciando i segmenti (posizioni dei pivot), **senza ossa nuove**: le animazioni restano
quelle comuni.

| ID proposto | Razza | Ispirazione | Taglia | Si riconosce di spalle da | Passivo |
|---|---|---|---|---|---|
| `human` *(MVP)* | **Umani** | — | media | capigliature, tinte regionali | **gente di città**: la reputazione coi mercanti sale più in fretta, per tutto il gruppo (UM-1) |
| `kijin` | **Kijin** | oni | alta | corna, pelle rossa o blu, spalle larghe | portano più peso nell'inventario |
| `kitsunebito` | **Kitsunebito** | volpi spirito | media | orecchie a punta e coda folta di volpe | vedono tracce e trappole nascoste |
| `tengu` | **Tengu** | tengu corvo | media | ali corte piumate, naso lungo o becco | planano nelle cadute |
| `kappa` | **Kappa** | kappa | bassa | guscio sul dorso, piatto in testa | nuotano e respirano sott'acqua |
| `tanuki` | **Tanuki** | tanuki | bassa | coda ad anelli, pancia tonda, orecchie tonde | prezzi migliori coi mercanti |
| `nekomata` | **Nekomata** | gatti a due code | media | due code, orecchie da gatto | **fiutano ciò che è stato perso**: vedono i corpi dei compagni caduti e il nemico che ne porta gli oggetti (NK-1) |
| `iwabito` | **Iwabito** | gente di roccia | bassa | spalle squadrate, venature di pietra | vedono i filoni di minerale da lontano |
| `kodama` | **Kodama** | spiriti degli alberi | alta | figura sottile, viso a maschera, rametti | i **nodi di erbe** che raccolgono ricrescono prima (KD-1) |
| `ryujin` | **Ryujin** | gente drago | alta | scaglie, corna di drago, coda | resistono al caldo e al freddo dei biomi |
| `dwarf` | **Nani** | fantasy occidentale | bassa | barba lunga e intrecciata, elmo o treccia | **mastri costruttori**: le strutture del campo base costano meno materiali (NA-1) |
| `elf` | **Elfi** | fantasy occidentale | alta | orecchie lunghe, capelli lunghi | si muovono silenziosi: i nemici li notano più tardi |

Nani e Iwabito sono entrambi bassi e legati alla montagna: si distinguono per **materiale** (i Nani carne
e barba, gli Iwabito pietra viva) e per **passivo**. Lo stesso vale per Elfi e Kodama (carne e capelli
contro legno e maschera).

### 3.1 Che cosa serve al modello base

- **L'anatomia sta nel corpo della razza** (PA-R8, `PERSONAGGI-ARCHITETTURA.md`): corna, orecchie, coda,
  ali, guscio, becco, arcata, barba, rametti fanno parte del modello del corpo; le parti scelte alla
  creazione o che cambiano (le forme delle corna, le code col livello) sono ossa che si mostrano o si
  nascondono. I moduli restano per l'equipaggiamento. Così si sta nel limite di materiali per personaggio.
- **Ossa in più**: **coda** (Kitsunebito, Tanuki, Nekomata con due, Ryujin) e **ali** (Tengu). La guida
  lo permette già (STILE-VOXEL §10.4: «una specie con ossa in più (coda, ali) le aggiunge come figlie»);
  le animazioni comuni non le toccano, quindi ogni razza con coda o ali ha la **sua animazione di
  riposo** che gira sopra le altre: si fonde osso per osso con le comuni (PA-R3). Le parti che si muovono
  per le espressioni (orecchie, arcata, becco) hanno un osso loro. **Niente scala** nelle animazioni
  (PA-R10): le gonfiature si dicono con la posa.
- **Taglie**: tre varianti di lunghezze dei segmenti (TN-1, J-1); i vestiti si generano per corporatura
  (PA-R1) e la creazione mostra solo ciò che calza alla razza (PA-R7).

## 4. Classi (11) e sottoclassi

Ruoli: **T** regge e attira i nemici, **D** danno, **S** supporto, **C** controllo.

| ID proposto | Classe | Ruolo | Arma (la sagoma) | Sottoclassi |
|---|---|---|---|---|
| `warrior` *(MVP)* | **Guerriero** | T/D | spada e scudo, o arma a due mani | **Berserker** (furia, danno crescente) · **Guardiano** (scudo, protegge gli altri) · **Lanciere** (naginata, portata e colpi a spazzata) |
| `archer` *(MVP)* | **Arciere** | D | arco lungo | **Tiratore** (colpi caricati, critici) · **Cacciatore** (trappole, un compagno animale) |
| `swordsman` | **Spadaccino** | D | katana al fianco | **Ronin** (un colpo dal fodero, enorme) · **Danzalame** (due lame, combo) |
| `shinobi` | **Shinobi** | D/C | kunai, lame corte | **Assassino** (furtività, colpi alle spalle) · **Sabotatore** (fumogeni, trappole, kunai da lancio) |
| `monk` | **Monaco** | D/T | pugni fasciati, bastone | **Pugno di Ferro** (corpo a corpo duro) · **Via del Vento** (schivate, mobilità) |
| `onmyoji` | **Onmyoji** | D/C | ventaglio o bacchetta, sigilli | **Elementalista** (i cinque elementi: legno, fuoco, terra, metallo, acqua) · **Evocatore di shikigami** |
| `miko` | **Miko** | S | campanelli, bastone con nastri | **Via della Purificazione** (cure, barriere) · **Via dei Sigilli** (ofuda, aure, nemici bloccati) |
| `taiko` | **Taiko** | S/D | tamburo sulla schiena, bacchette | **Ritmo di Guerra** (potenzia il gruppo a tempo) · **Tuono** (onde d'urto, stordimenti) |
| `artificer` | **Artificiere** | D/C | zaino d'ingranaggi, arma da fuoco | **Karakuri** (automi meccanici) · **Polvere Nera** (archibugio, bombe) |
| `paladin` | **Paladino** | T/S | martello o spada, scudo grande | **Votato** (regge e cura chi gli sta vicino) · **Giudice** (punizioni sacre, danno sui nemici forti) |
| `necromancer` | **Negromante** | D/C | falce o grimorio, lanterna | **Signore delle Ossa** (scheletri che combattono) · **Mietitore** (drena vita, maledizioni) |

Schede delle classi: **Guerriero e Arciere** in `PERSONAGGI-GUERRIERO-ARCIERE.md` (approvata il 13/12/2026), con le regole comuni a tutte le classi CL-1 … CL-6; **Spadaccino e Shinobi**, **Monaco e Onmyoji**, **Miko e Taiko**, **Artificiere, Paladino e Negromante** nelle schede omonime (approvate il 13/12/2026). Il confronto fra tutte, coi sistemi in comune e le fasce, è in `PERSONAGGI-CLASSI-INSIEME.md` (approvato il 13/12/2026, CI-1 … CI-8).

Sottoclassi: le regole comuni sono in `PERSONAGGI-SOTTOCLASSI.md` (SC-1 … SC-8); le 23 vie nelle schede `PERSONAGGI-SOTTOCLASSI-GUERRIERO-ARCIERE.md`, `-SPADACCINO-SHINOBI.md`, `-MONACO-ONMYOJI.md`, `-MIKO-TAIKO.md` e `-ARTIFICIERE-PALADINO-NEGROMANTE.md`; il confronto in `PERSONAGGI-SOTTOCLASSI-INSIEME.md` (SI-1 … SI-10). Tutto approvato il 14/12/2026.

Copertura dei ruoli: ogni ruolo ha almeno tre classi, così un gruppo di 4 trova sempre un supporto e un
tank anche senza ripetere le classi.

L'idea «il Negromante sente dove è morto un compagno» è passata ai Nekomata come passivo di razza (NK-1, NK-8).

## 5. Job (10)

Ogni job ha la sua struttura al campo base (D-07) e solo chi ha quel job la usa (D-27). Con 10 job e al
massimo 4 giocatori il gruppo **deve scegliere**: il resto lo coprono la città (in versione di base,
D-36) e gli NPC assunti dopo la MVP.

| ID proposto | Job | Struttura | Prende | Produce |
|---|---|---|---|---|
| `blacksmith` *(MVP)* | **Fabbro** | Fucina | minerali | armi, armature |
| `alchemist` *(MVP)* | **Alchimista** | Laboratorio | erbe | pozioni |
| `cook` | **Cuoco** | Cucina | carne, pesce, raccolto | pasti con buff prima del dungeon |
| `tanner` | **Conciatore** | Conceria | pelli di mostri | armature leggere, borse |
| `carpenter` | **Falegname** | Segheria | legno | archi, bastoni, mobili del campo |
| `runesmith` | **Incisore di rune** | Bottega delle rune | pietre runiche e frammenti del dungeon | rune da incastonare nell'equipaggiamento (C-5) |
| `potter` | **Ceramista** | Fornace | argilla | contenitori, urne, oggetti da vendere |
| `farmer` | **Contadino** | Campi | semi | raccolto per Cuoco, Alchimista e Maestro del tè |
| `breeder` | **Allevatore** | Stalla | uova, cuccioli | compagni animali, materiali |
| `tea_master` | **Maestro del tè** | Casa del tè | foglie di tè | tè con buff per tutto il gruppo; rapporti con gli NPC |

Scheda dei job: **Fabbro e Alchimista** in `PERSONAGGI-FABBRO-ALCHIMISTA.md` (approvata il 14/12/2026), con le regole comuni a tutti i job JB-1 … JB-6. Gli altri otto: **Cuoco e Contadino**, **Conciatore e Allevatore**, **Falegname e Incisore di rune**, **Ceramista e Maestro del tè** nelle schede omonime (approvate il 14/12/2026); il confronto fra tutti è in `PERSONAGGI-JOB-INSIEME.md` (approvato il 14/12/2026, JI-1 … JI-9).

Le rune incastonate si perdono con l'equipaggiamento quando si muore: è una scelta voluta, perché
rinnova la domanda all'Incisore.

### 5.1 Il segno del job sul corpo

| Job | Segno |
|---|---|
| Fabbro | bruciature a scintilla sugli avambracci |
| Alchimista | dita macchiate di colore |
| Cuoco | fascia bianca in fronte |
| Conciatore | cinghia di cuoio a tracolla |
| Falegname | segatura nei capelli, pollice fasciato |
| Incisore di rune | runa tatuata sul dorso della mano, che brilla piano |
| Ceramista | mani grigie d'argilla secca |
| Contadino | cappello di paglia appeso alla schiena |
| Allevatore | piuma o pelo intrecciato al polso |
| Maestro del tè | fusciacca verde col nodo sul fianco |

Il segno fa parte del vestito di base e della pelle, non dell'equipaggiamento.

## 6. Che cosa resta com'è

- I dati: ogni razza, classe e job è una voce nel suo file di `gioco/dati/` (D-47); gli ID qui sopra sono
  **proposti** e diventano definitivi solo quando entrano in `develop`.
- La MVP: `human`, `warrior`, `archer`, `blacksmith`, `alchemist`.
- Il bilanciamento: i passivi sono indicazioni di tipo, i numeri li decide il game designer.

## 7. Decisioni dell'utente (13/12/2026, in chat)

| # | Decisione |
|---|---|
| C-1 | Eco orientale sì, senza precludere altre strade |
| C-2 | Più di 5 razze |
| C-3 | La sottoclasse, una volta scelta, **non si cambia** |
| C-4 | Le 12 razze, le 11 classi e i 10 job di questa proposta entrano tutti, comprese le razze e le classi occidentali (Nani, Elfi, Paladino, Negromante) |
| C-5 | L'**Incisore di rune** sostituisce il Calligrafo |
| C-6 | Si tiene tutto: nessun taglio alla rosa |

## 8. Punti aperti

1. **Livello soglia** della sottoclasse (proposta: 10) e forma della prova col maestro. → game designer.
2. ~~Animazione delle ossa in più~~: **decisa** (PA-R3, approvata il 13/12/2026).
3. **Ordine di uscita** dopo la MVP: quali razze, classi e job vengono per primi. → utente e project manager.
4. **Nomi in inglese** (il gioco è in italiano e inglese, [Q10] dei requisiti): da fissare con i testi.
5. **Schede complete** (tavolozza, espressioni, pose) una per razza, una card ciascuna. → character designer.
   Fatte: **Kitsunebito** (`docs/proposte/PERSONAGGI-KITSUNEBITO.md`, approvata il 13/12/2026);
   **Kijin** (`docs/proposte/PERSONAGGI-KIJIN.md`, approvata il 13/12/2026), che fissa anche la regola della taglia alta;
   **Tanuki** (`docs/proposte/PERSONAGGI-TANUKI.md`, approvata il 13/12/2026), che fissa la regola della taglia bassa;
   **Kappa** (`docs/proposte/PERSONAGGI-KAPPA.md`, approvata il 13/12/2026): il loro passivo chiede
   l'acqua, che il gioco non ha ancora; escono quando c'è (KP-1);
   **Tengu** (`docs/proposte/PERSONAGGI-TENGU.md`, approvata il 13/12/2026), con le ali;
   **Nekomata** (`docs/proposte/PERSONAGGI-NEKOMATA.md`, approvata il 13/12/2026), con un passivo nuovo (§8 punto 7);
   **Ryujin** (`docs/proposte/PERSONAGGI-RYUJIN.md`, approvata il 13/12/2026): il loro passivo chiede il
   clima dei biomi, che il gioco non ha ancora; escono quando c'è (RY-1).
   **Iwabito e Nani** (`docs/proposte/PERSONAGGI-IWABITO-NANI.md`, scheda doppia, approvata il 13/12/2026): nuovo
   passivo per i Nani, perché veleni e cibo guasto non esistono.
   **Kodama ed Elfi** (`docs/proposte/PERSONAGGI-KODAMA-ELFI.md`, scheda doppia, approvata il 13/12/2026): il passivo
   dei Kodama passa dalle piante del campo (che non ci sono) ai nodi di erbe.
   **Umani** (`docs/proposte/PERSONAGGI-UMANI.md`, approvata il 13/12/2026): la razza della MVP, col passivo ridotto a
   uno e il *mon* di famiglia sulla schiena. Con questa, le schede delle 12 razze sono tutte scritte e approvate.
6. **I vestiti e le taglie** — **decisi** il 13/12/2026 (PA-R1, PA-R7: un vestito per corporatura,
   generato dallo script). Il problema era questo: il sistema dei vestiti (ARCHITETTURA, SNZ-121) fa ogni vestito sul **corpo
   base**, con i suoi 15 gruppi e i gusci a misure fisse. Le taglie bassa e alta (TN-1, J-1) e i busti
   speciali (Kijin, Tanuki; il guscio dei Kappa) cambiano quelle misure: un vestito del base non calza.
   Nelle schede, «vestito di base» vuol dire le scelte di `vestiti.json` per quella razza.
7. ~~Il passivo dei Nekomata~~ — **rifatto** il 13/12/2026 (NK-1). Il problema era: («niente danno da caduta») oggi non serve: nel gioco da un bordo si cade
   senza danno per tutti (SNZ-110). Da ripensare con la loro scheda (TG-8).
8. **Le decisioni tecniche** sulle razze (vestiti, copricapi, ossa, camera unica, agganci per funzione,
   scarpe che alzano) sono in `docs/proposte/PERSONAGGI-ARCHITETTURA.md`, approvata il 13/12/2026; le card
   che ne seguono (C0-C11) sono in quel documento, §11.
