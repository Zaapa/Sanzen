# SNZ-351 — nota di consegna (passaggio)

Ramo feat/snz-351, worktree E:\Documents\Sanzen-wt\snz-351. Unito pre-dev-lavoro (2243260a: il pre-dev locale era fermo a b472fd41 e non
aveva SNZ-379, 346/347 e 380), poi il commit della configurazione della classe. Niente push.

## Che cosa c'è

- **Albero e configurazione nella stessa schermata** (scenes/ui/class_tree_screen.tscn, UI/ClassTreeScreen): sotto l'albero la striscia
  «Posti della run», con un riquadro per posto (icona dell'abilità e tasto: R F T G, o LB+X/Y/A/B col controller, dal dispositivo usato per
  ultimo), accanto le abilità sbloccate della classe della scheda e «Svuota». Si sceglie un posto (clic o A), poi un'abilità: va lì, e se era in
  un altro posto si scambiano. Indietro da un'abilità torna al posto. Stile Forgia (riusa ClassNodeUnlocked/Available/Locked; misure nuove
  slot_width, slot_height, ability_width in tema.tres), testi it/en.
- **Regole** (Core, Rules/Characters/ClassLoadouts): sbloccate = le abilità della classe più quelle dei nodi sbloccati del suo albero; senza
  scelta i posti sono le abilità della classe in ordine (il gioco di prima); un'abilità che non è più sbloccata lascia il posto vuoto. La scelta
  sta in ClassStanding.Slots, quindi è per classe e passa per sblocchi e punti.
- **I 4 posti nei dati**: combat.abilitySlots = 4 in parametri.json (1…4, PARAMETRI.md); i comandi ability_3 (T, LB+A) e ability_4 (G, LB+B)
  in project.godot, coi testi dei comandi. ClassDef.AbilitySlotCount passa da 2 a 4 (quanti comandi esistono). In attesa della conferma di E1
  (SNZ-381).
- **Salvataggio 22**: classes[].slots: [abilityId|null] o null, migrazione dalla 21, campione campaign.v22.json. settings.json non cambia
  (resta alla 6). ARCHITETTURA §7.5 e §8.2 aggiornate.
- **HUD**: le icone sopra la vita seguono i posti scelti (fino a 4; i vuoti non si vedono); PlayerCombatants.Refresh rimette i posti a ogni
  passo, quindi un cambio alla gilda vale subito. AbilityKeys condivide i tasti fra HUD e schermata.
- **Chi decide**: MatchClasses.RequestSlot cambia e salva da soli o sull'ospite. Un client riceve il no «In gruppo i posti li sceglie per ora solo
  chi ospita»: la richiesta all'ospite è della rete (proposta qui sotto).

## Prove

- Rosse prima, con gli stub: ClassLoadoutsTests 10 rosse, ClassLoadoutSaveTests 2 rosse (12 rosse su 227 nel filtro); i test dei parametri
  combat.abilitySlots sul codice di prima non compilano (il campo non c'era).
- test-core: 4070/4070.
- test-game -Solo albero: rossa con `SlotRequested` scollegato in Main («scelti l'ultimo posto e whirlwind, il posto ha …», «la partita salvata
  ha i posti []»), verde dopo.
- test-interfaccia -Catture: codice 0 (AbilityHudCheck adattata ai quattro posti: R F T G, LB+X/Y/A/B).
- format 0; build del gioco -warnaserror 0; importazione headless senza errori.
- Tutte le corse del gioco e dell'editor con APPDATA in build/appdata-isolato del worktree.
- test-game completa: si ferma prima della fine su un difetto che c'era già in pre-dev-lavoro e che questa card non tocca:
  ClassOutfitCheck.TheCharacterWearsIt_CreatedAndReopened (gioco/test/ClassOutfitCheck.cs, riga 187) cerca il pulsante della classe con
  l'indice fra tutte le classi, ma dalla SNZ-346 la creazione mostra solo le classi base: con berserker l'indice esce dall'elenco
  (ArgumentOutOfRangeException) e la corsa resta ferma (chiusa da me per PID). Da farne una card bug. Al suo posto ho fatto girare le prove
  -Solo che toccano le abilità: tiro, balzo, effetti-abilita, punti-di-classe, inventario e albero, tutte RIUSCITE.
- Build Windows in build/windows-albero-2 (esportazione e avvio di controllo riusciti), coi modelli d'esportazione raggiunti da una giunzione
  temporanea nell'APPDATA isolato, poi tolta (test -e: non c'è più).

## Catture

mockups/proposte/snz-351/configurazione-guerriero.png, configurazione-arciere.png (albero + posti, con un posto scelto alla gilda),
hud-quattro-posti-controller.png.

## Che cosa resta

1. **Il marcatore nella gilda**: la gilda della città (prova/genera_citta_babilonese_interni.py e citta_gilda.livello) esiste solo in
   feat/snz-363, non in pre-dev-lavoro, quindi qui non c'è. La riga da aggiungere in `gilda()` di quello script, fra i marcatori `m`, accanto
   al bancone (est del bancone, davanti al candelabro):
   `m.append('albero_classe 20 1 4  // l\'albero e la configurazione della classe, accanto al bancone')`
   Finché non c'è, la schermata si apre col comando di prova `albero`.
2. **L'equipaggiamento della classe** (aggiunta della persona del 19/12): non fatto, allunga troppo la card. Proposta di card a parte: per
   classe un CharacterEquipment (gli 8 posti di SNZ-209) in ClassStanding e nel salvataggio (si può stare nella stessa versione 22 se entra
   prima del treno), spostamenti zaino ↔ equipaggiamento della classe con ItemRules.Equip, da soli e sull'ospite, e la sezione nella schermata
   della gilda che riusa InventoryFigure; l'uso all'altare e all'uscita resta di SNZ-350.
3. **Rete** (Developer rete): la richiesta di un client all'ospite per i posti, e la scelta dentro NetClassStanding, così anche in gruppo
   l'HUD e l'ospite usano i posti scelti. Oggi in gruppo valgono le abilità della classe (coerenti fra client e ospite).
4. **Conflitto con SNZ-348**: anche feat/snz-348 porta il salvataggio a 22 (CampaignV21ToV22) e cambia AbilitySlots e PlayerCombatants.
   Chi entra per secondo rinumera la sua migrazione a 23; AbilitySlots qui ha già la forma di 348 (`_slots`, `SlotAt`). Con 348 le abilità
   della classe aspetteranno il loro nodo: basta cambiare ClassLoadouts.IsAvailable.
5. Il pannello è alto 960 px a 1080p: sopra la striscia resta spazio vuoto sotto l'albero.
