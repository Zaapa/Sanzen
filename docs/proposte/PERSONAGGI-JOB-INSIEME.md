# I job insieme — confronto delle dieci schede

> **Proposta del Character designer, 14/12/2026, approvata dall'utente in chat il 14/12/2026.** Mette accanto le schede dei 10 job del catalogo
> `docs/proposte/PERSONAGGI.md` (§5):
> - `PERSONAGGI-FABBRO-ALCHIMISTA.md`, approvata il 14/12/2026, con le regole comuni JB-1 … JB-6;
> - `PERSONAGGI-CUOCO-CONTADINO.md`, `PERSONAGGI-CONCIATORE-ALLEVATORE.md`, `PERSONAGGI-FALEGNAME-INCISORE.md` e
>   `PERSONAGGI-CERAMISTA-MAESTRO-TE.md`, approvate il 14/12/2026.
>
> Serve a fare **una volta sola** ciò che più schede chiedono e a sciogliere i punti in cui si toccano. Fa per
> i job quello che `PERSONAGGI-CLASSI-INSIEME.md` fa per le classi. Le decisioni sono **JI-1 … JI-9** (§9).
> Quando una JI corregge una scheda, la scheda lo dice in testa.

## 1. I dieci job a colpo d'occhio

| Job | Segno sul corpo | Gesto | Che cosa dà |
|---|---|---|---|
| Fabbro | polsini con tre bruciature | `work_forge` | armi e armature di metallo |
| Alchimista | dita macchiate, borsetta | `work_alchemy` | pozioni nella zucca |
| Cuoco | fascia bianca in fronte | `work_cook` | pasti per chi li mangia |
| Contadino | cappello di paglia sulla schiena, cordino | `work_farm` | raccolto, semi, mangime |
| Conciatore | tracolla con astuccio e coltello | `work_tannery` | cuoio, armature leggere, borsa |
| Allevatore | treccia di pelo con piuma al polso | `work_stable` | uova, latte, piume; l'uribō |
| Falegname | segatura, pollice fasciato | `work_carpentry` | archi e armi di legno, oggetti da vendere |
| Incisore di rune | marchio luminoso sulla mano | `work_runes` | rune da incastonare |
| Ceramista | mani d'argilla, straccio di lino | `work_pottery` | barattoli, giare, vasi da vendere |
| Maestro del tè | fusciacca verde chiara col nodo | `work_tea` | tè per il gruppo; doni ai mercanti |

Ogni segno si legge da solo, anche di spalle. Due segni sulla stessa parte del corpo esistono solo fra classe e
job: un giocatore ha **un job solo** (D-27), quindi due segni di job non si incontrano mai (JI-6).

## 2. Che cosa si mangia, si beve e si porta: tre famiglie, non quattro

Le schede propongono quattro modi di dare un aiuto: la **pozione** (Alchimista), il **pasto** (Cuoco), il
**tè** (Maestro del tè) e il **latte di capra** (Allevatore, AL-4). Quattro sono troppe da distinguere in coop:
il latte cade fra la pozione e il pasto e non ha una regola sua. Restano tre famiglie (**JI-1**):

| | Pozione | Pasto | Tè |
|---|---|---|---|
| Chi la fa | Alchimista | Cuoco | Maestro del tè |
| A chi vale | a chi la beve | a chi lo mangia | a tutto il gruppo presente |
| Dove | ovunque, anche nel dungeon | fuori dal dungeon | nella Casa del tè |
| Quanto dura | poco (secondi o un minuto) | una spedizione | una spedizione |
| Che cosa tocca | cura, o un aiuto breve | vita massima, difesa, poco danno | velocità, ricariche |
| Quante | quante se ne portano | uno alla volta | uno alla volta |

Il **latte di capra** diventa un **materiale**: va al Cuoco (nei pasti) e all'Alchimista (in una pozione). Così
l'Allevatore dà materiali e il compagno, come ogni job di raccolta. AL-4 cambia di conseguenza.

## 3. I sistemi nuovi, fatti una volta sola

Più schede chiedono le stesse cose. Ognuna va fatta **una volta**, con **un nome** (**JI-2**):

| Sistema | Lo chiedono | Nota |
|---|---|---|
| **Oggetto che porta effetti qualsiasi** (non solo `heal`) | Tonico del bue (FA-7), pasti (CU-6), rune (IR-3) | oggi un oggetto porta solo `heal` |
| **Effetto che dura una spedizione** | pasti (CU-3), tè (MT-3) | finisce all'uscita dal dungeon o alla morte |
| **Modificatore senza durata, legato a un oggetto** | rune (IR-3), armature | e il bonus dell'equipaggiamento deve contare anche `max_health` |
| **Nodi di raccolta che ricrescono** | erbe (FA-8), legno (FL-5), argilla (CE-6), foglie di tè (MT-8), nidi e tane (AL-7) | uno solo, con un `type` per materiale; nasce dai nodi di minerale |
| **Crescita a giorni, nel salvataggio** | Campi (CO-5) | solo il Contadino, ma va nel salvataggio |
| **Effetto a chi sta in un cerchio** | tè (MT-3) | riusa la forma `circle` di CLASSI-INSIEME, con `affects: allies` |
| **Spazio in più** | Borsa (CN-4), Giara della scorta (CE-4) | lo stesso sistema: «più posti», per l'inventario o per il baule |
| **Statistiche nuove**: velocità, ricariche | tè (MT-4) | la velocità arriva con SNZ-115; le ricariche sono nuove |

Il compagno dell'Allevatore **riusa `summon`** (AR-1), come propone la scheda: nessun sistema in più.

## 4. Da dove vengono i materiali

| Materiale | Chi lo dà nel gioco | Ripiego senza il job | Chi lo usa |
|---|---|---|---|
| minerale di ferro | nodi (c'è) | — | Fabbro, Ceramista (smalto) |
| erbe (yomogi, zenzero) | nodi; il Contadino coltiva lo yomogi | nodi della regione | Alchimista, Maestro del tè |
| riso, daikon | Contadino | città | Cuoco; la crusca va all'Allevatore |
| foglie di tè | nodi; il Contadino coltiva il cespuglio | nodi della regione | Maestro del tè |
| carne | mostri della regione | città | Cuoco |
| pelli | mostri della regione e del dungeon | città (pelle grezza) | Conciatore |
| uova, latte, piume | Allevatore | città (uova); nidi (piume) | Cuoco, Alchimista, Falegname |
| legno caduto, bambù secco | nodi | città | Falegname |
| argilla | banchi sulle rive | città | Ceramista |
| pietra da sigillo, frammento del dungeon | nodi; nemici e forzieri del dungeon | città (solo la runa grezza) | Incisore |

Regola (**JI-3**): **ogni materiale ha un ripiego** in città o nella regione. Nessun job resta fermo perché un
altro manca: con 10 job e al massimo 4 giocatori, nel gruppo ne mancano sempre almeno sei. È la regola che la
scheda del Contadino (CO-4) dà al raccolto, estesa a tutto.

Il **mangime** dell'Allevatore (crusca di riso) entra fra i prodotti del Contadino, come chiede la scheda
(dubbio 3).

## 5. Chi fa le armi e le armature

**JI-4** — il confine si fa **sul materiale**, non sulla classe:

| Materiale | Job | Esempi |
|---|---|---|
| metallo, o una lama | Fabbro | spade, naginata, Hankyu rinforzato, Corazza a lamelle (*kozane*) |
| solo legno, archi senza ferro | Falegname | Hankyu laminato, Yumi laccato, Bastone stagionato |
| cuoio e pelle | Conciatore | Giubba affumicata, Corazza di cuoio cucita, Borsa |

- La **Corazza di cuoio cucita** passa dal Fabbro al Conciatore **con lo stesso ID e lo stesso modello**, quando
  le pelli arrivano (FA-4, CN-5).
- **Due archi migliori dello stesso hankyu**, uno del Fabbro e uno del Falegname: li tengo **tutti e due**, vicini
  nei numeri e diversi nei materiali. Se uno solo dei due job è nel gruppo, l'Arciere ha comunque il suo arco
  migliore. L'alternativa (il Falegname fa solo lo yumi) lo lascia senza armi fino al Tiratore.
- Il ***kozane* solo per il corpo a corpo**, proposto dalla scheda del Conciatore, tocca FA-3: lo decide il Game
  designer. Io propongo di **no**: le armature restano per tutte le classi, come in FA-3, e la differenza fra
  leggera e pesante la fanno i numeri.

## 6. Le rune

**JI-5** — si incastona **dall'inventario**, chiunque, come propone IR-3. La schermata di lavorazione (SNZ-29)
resta una sola, che produce oggetti e non li modifica. L'Incisore conta perché **solo lui fa le rune**: la città
vende solo quella grezza. Se un giorno si vuole più peso per la Bottega, si aggiunge allora.

## 7. Le mani e gli altri segni a strati

**JI-6** — il socket **`mano`** (chiesto da MO-2, FA-5, CE-1, FL-1 e IR-1) si fa una volta, con la regola degli
strati di IR-9: la pelle, poi **la classe** che sporge di 1 (le bende del Monaco), poi **il job** che sporge di
2 (dita macchiate, mani d'argilla, pollice fasciato, marchio). Per le mani di Kijin e Iwabito ogni modulo ha una
variante, come già le dita dell'Alchimista.

Allo stesso modo il **`socket_cappello_schiena`** (PA-R5) entra fra i socket dei segni di JB-2 (CO-2), e un
modulo **`mod_bocca_soffio`** comune serve a tutti i job che soffiano al pezzo pronto: Falegname, Incisore,
Ceramista, Conciatore.

## 8. Colori

**JI-7** — **il verde del tè e il verde dell'Arciere**. La fusciacca del Maestro del tè prende i **verdi chiari**
con l'orlo di lino. La fascia dell'Arciere resta **verde bosco scuro, senza orli** (MT-2): CI-6 non cambia,
viene precisato. Si prova nel foglio dei manichini, da lontano.

**JI-8** — **i colori che mancano**: la tracolla del Conciatore cita due colori dello stile (`c` #462e31 e
`d` #5b3e40) che `tavolozza.json` non ha; la scheda usa intanto i colori «casa, cuoio». Il Ceramista e il Maestro
del tè usano colori di `tinte.json` che la tavolozza dei moduli non ha. È lo stesso problema del grigio acciaio
(CI-7): **una sola card** per allineare stile, `tavolozza.json` e `tinte.json`, del Voxel artist.

## 9. Decisioni (approvate il 14/12/2026)

| # | Decisione |
|---|---|
| **JI-1** | **Tre famiglie di aiuti**: pozione (a chi la beve, ovunque, breve), pasto (a chi lo mangia, fuori dal dungeon, una spedizione, corpo), tè (al gruppo, nella Casa del tè, una spedizione, ritmo). Il **latte di capra diventa un materiale** per Cuoco e Alchimista: AL-4 cambia |
| **JI-2** | I **sistemi nuovi si fanno una volta**: oggetto con effetti qualsiasi; effetto che dura una spedizione; modificatore legato a un oggetto; nodi che ricrescono; crescita a giorni; effetto nel cerchio (`circle`, `affects: allies`); «più posti»; le statistiche velocità e ricariche. Il compagno riusa `summon` |
| **JI-3** | **Ogni materiale ha un ripiego** in città o nella regione: nessun job resta fermo per un altro che manca. Il Contadino dà anche il **mangime** all'Allevatore |
| **JI-4** | Armi e armature si dividono **sul materiale**: metallo al Fabbro, legno al Falegname, cuoio al Conciatore. I **due hankyu** restano tutti e due. Proposta per il Game designer: le armature restano per tutte le classi (niente *kozane* solo per il corpo a corpo) |
| **JI-5** | Le **rune si incastonano dall'inventario**, chiunque; la schermata di lavorazione resta una sola |
| **JI-6** | Il socket **`mano`** si fa una volta, **a strati** (classe +1, job +2), con le varianti per le mani grandi. `socket_cappello_schiena` entra fra i socket dei segni; **`mod_bocca_soffio`** è comune a tutti i job |
| **JI-7** | Il **verde chiaro** è del Maestro del tè, il **verde bosco scuro senza orli** dell'Arciere; si prova sui manichini |
| **JI-8** | I colori che mancano (tracolla, colori dei moduli in `tinte.json`) vanno nella **stessa card** del grigio acciaio (CI-7) |
| **JI-9** | Ogni scheda dice in testa le correzioni che riceve da queste JI |

## 10. Punti aperti, per il Game designer

1. **Spiedini e Tonico del bue** toccano tutti e due `damage`: si sommano? (Proposta: sì, uno è del pasto e uno
   della pozione.)
2. **Il tè senza ricariche**: se la statistica non si fa, il tè resta sulla velocità e il Matcha va ripensato. Il
   tè non deve prendere vita o difesa, che sono del pasto.
3. **Il Cacciatore con l'uribō**: due animali per lo stesso giocatore, o uno solo in tutto?
4. **L'NPC del tè** dopo la MVP (T-051 fa oggetti, il tè non lo è): serve il Sencha all'alba a chi è al campo?
5. **Umani e dono**: il bonus degli Umani vale anche sul Tè dell'ospite? (Proposta: no.)
6. **Pose nuove**: seduto (Ceramista) e in ginocchio (Maestro del tè) sono animazioni nuove per tutte le taglie.
