# SNZ-369 — nota di consegna (voxel-artist-2)

**Fatto**
- `amb_bab_bacheca` rifatta con lo stesso nome e lo stesso ingombro sul muro (due celle, muro a +Z; la riga di `pezzi.json` non cambia): assi di noce scure, testata di rosette col medaglione d'oro, tettoia blu, mensola; otto fogli chiari e grandi (fino a 0,5 × 0,6 m) coi chiodi d'oro, due coi sigilli rossi (le taglie), due col nastro blu. 348 triangoli. Generatore: `prova/genera_babilonia.py`, `bacheca()`.
- La segretaria `guild_secretary` (+ `guild_secretary.png`, scena `gioco/scenes/visual/guild_secretary.tscn`, faccia `mod_faccia_segretaria`): veste di smalto blu con l'orlo d'oro, fascia rossa, capelli neri a crocchia col diadema; `idle` di 6 s: incide la tavoletta d'argilla posata sul bancone e a 3,2-5,5 s alza la testa verso chi arriva. 794 triangoli. Generatori: `prova/genera_segretaria.py` (nuovo) e `prova/genera_facce.py` (il volto in più; gli altri moduli escono identici).
- `ELENCO.md` aggiornato (bacheca, segretaria, faccia).

**Prove**: `strumenti/verifica_modelli` prima 1989 file e dopo 1993 file, nessun problema. `strumenti/import` (APPDATA isolato in build/prove-appdata) verde prima e dopo. Nota: la prima import in un worktree nuovo fallisce coi font (`tema.tres`); la seconda passa.

**Render**: li fa il coordinatore con bbmodel_render. Quelli fatti prima con un client mio sono tolti (regola 67).

**Per Q-7 (level designer)**: la segretaria va con l'origine **0,8 m dietro l'asse di `amb_bab_bancone`**, girata verso il bancone (−Z): così né i piedi né la tavoletta (0,79-0,81 m, 0,375 m davanti a lei) entrano nella pietra.

**Da collaudare (la persona)**: la bacheca si legge da 10-20 m nella gilda? I fogli si distinguono dal legno? La segretaria: colori e acconciatura; il pugno destro sta davanti al petto mentre scrive (si può abbassare se non piace); il gesto di alzare la testa.

**Resta**: approvazione dei render; la segretaria non ha `mercanti.json`/dialoghi (codice o dati, non del voxel artist). Il canale BroTeam non rispondeva: proposta di design non pubblicata.

## Seconda revisione
- **Segretaria, `idle`**: tiene la tavoletta bassa davanti al petto (centro 0,375 m davanti, a 0,79-0,81 m da terra) e ci scrive di lato col calamo, che ora esce dal pugno quasi dritto in avanti (10°) invece che a 45°. Il polso destro non è più piegato, e mentre alza la testa le braccia non si muovono più. Controllo numerico in Python (non bbmodel_sample_pose, che non ho), a 0; 0,5; 1; 1,5; 2; 3; 4; 5 s: il punto più alto di mani, avambracci e calamo sta da 0,8 a 1,9 unità **sotto** la base del collo (la testa meno 1,5 unità), e niente sta davanti al viso. La spalla resta dov'è.
- **Bacheca, scrittura più sottile**: una toppa nuova, `fogli`, solo per la bacheca. Un texel è già lo spessore minimo (1 texel per unità, ARCHITETTURA 7.4), quindi le righe restano di un texel. Ora però c'è una riga ogni tre texel invece che ogni due, con più carta chiara fra una riga e l'altra, e l'inchiostro è più chiaro (noce 4 invece di noce 2). Le righe restano storte (scendono o salgono di un texel a metà) e di lunghezze diverse. La toppa va nel primo posto libero di `amb_babilonia.png`: gli altri pezzi non cambiano UV. Se serve ancora più sottile, bisogna passare a 2 texel per unità, che oggi è ammesso solo per le facce: è una card per l'architetto.
- Prove: `verifica_modelli` dà 1997 file, nessun problema; `import` è verde.

## Terza revisione (la persona: «sistemiamo le guance, possiamo mantenere lo stile fantasy»)
- Guance: la pelle del viso e delle mani ora è uniforme. Ho tolto le macchie del materiale pelle, le borse dipinte sotto gli occhi e le gote scure; resta solo un texel di rossore chiaro per guancia, sotto gli occhi.
- Stile: la segretaria ora è fantasy come gli altri personaggi. Veste lunga grigio ardesia, camicia chiara, gilet di cuoio aperto davanti con lo stemma d'oro della gilda, fascia rossa in vita col nodo; capelli castani a crocchia col nastro rosso. Niente diadema, gioielli o frange babilonesi. In mano ha il registro di cuoio con la pagina scritta e la penna.
- La clip `idle` è la stessa (le mani restano sotto la base del collo).
- Faccia montata per i render: `build/da-guardare/snz369/guild_secretary_con_faccia.bbmodel`.
- Prove: `verifica_modelli` dà 1997 file, nessun problema; `import` è verde.
