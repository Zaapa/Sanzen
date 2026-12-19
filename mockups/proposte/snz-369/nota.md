# SNZ-369 — nota di consegna (voxel-artist-2)

**Fatto**
- `amb_bab_bacheca` rifatta con lo stesso nome e lo stesso ingombro sul muro (due celle, muro a +Z; la riga di `pezzi.json` non cambia): assi di noce scure, testata di rosette col medaglione d'oro, tettoia blu, mensola; otto fogli chiari e grandi (fino a 0,5 × 0,6 m) coi chiodi d'oro, due coi sigilli rossi (le taglie), due col nastro blu. 348 triangoli. Generatore: `prova/genera_babilonia.py`, `bacheca()`.
- La segretaria `guild_secretary` (+ `guild_secretary.png`, scena `gioco/scenes/visual/guild_secretary.tscn`, faccia `mod_faccia_segretaria`): veste di smalto blu con l'orlo d'oro, fascia rossa, capelli neri a crocchia col diadema; `idle` di 6 s: incide la tavoletta d'argilla posata sul bancone e a 3,2-5,5 s alza la testa verso chi arriva. 794 triangoli. Generatori: `prova/genera_segretaria.py` (nuovo) e `prova/genera_facce.py` (il volto in più; gli altri moduli escono identici).
- `ELENCO.md` aggiornato (bacheca, segretaria, faccia).

**Prove**: `strumenti/verifica_modelli` prima 1989 file e dopo 1993 file, nessun problema. `strumenti/import` (APPDATA isolato in build/prove-appdata) verde prima e dopo. Nota: la prima import in un worktree nuovo fallisce coi font (`tema.tres`); la seconda passa.

**Render** (Blockbench headless, in questa cartella): `bacheca_*.png`, `segretaria_scrive|davanti|fianco|dietro|alza_testa.png`, `segretaria_facce.png` (le espressioni).

**Per Q-7 (level designer)**: la segretaria va con l'origine **0,7 m dietro l'asse di `amb_bab_bancone`**, girata verso il bancone (−Z): così i piedi non entrano nella pietra e la tavoletta (0,86-0,90 m) poggia sul piano (0,875 m).

**Da collaudare (la persona)**: la bacheca si legge da 10-20 m nella gilda? I fogli si distinguono dal legno? La segretaria: colori e acconciatura; il pugno destro sta davanti al petto mentre scrive (si può abbassare se non piace); il gesto di alzare la testa.

**Resta**: approvazione dei render; la segretaria non ha `mercanti.json`/dialoghi (codice o dati, non del voxel artist). Il canale BroTeam non rispondeva: proposta di design non pubblicata.
