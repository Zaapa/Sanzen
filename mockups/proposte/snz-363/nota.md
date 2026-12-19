# SNZ-363: nota di passaggio (Level designer)

## Che cosa ho fatto
- La città è ricostruita sulla sagoma approvata a3268d1f, in `prova/genera_citta_babilonese_livello.py` (rigenera `gioco/livelli/citta/citta.livello`): mezza scavata nella montagna e mezza fuori, su piazze sospese (archi e pilastri, mensole). Niente muri laterali dritti: gli speroni scendono a balze verso il fiume.
- Le 5 correzioni delle foto: solo pezzi `bab_*` (niente pezzi vecchi bruni o grigi); il ponte è un solo `bab_ponte` senza muretto nel mezzo; i muretti sono `bab_muretto`, nel mezzo della cella del bordo, con `bab_muretto_angolo` (versione rifatta di f774d099) agli angoli; il tetto delle botteghe è `bab_soffitto` (in `genera_citta_babilonese_interni.py`); le scale sono `bab_gradini_pieno` sul pieno di conci o sulla roccia.
- Ho unito feat/snz-382 (5433e1be, f774d099, 399e85d4 approvato) e ho tolto tutti i segnaposto. Resta solo `cascata_stretta`, per la sorgente in fondo all'altare.
- I giardini sono giardini: prato (`bab_prato`), aiuole (`bab_aiuola`) con cespugli fioriti di quattro colori, `bab_cipresso`, `bab_alberello` e `bab_alberello_fiorito`, siepi sui bordi, verde che ricade dal fronte (`bab_ricadente`, `bab_ricadente_fiori`, `bab_cascata_verde`); sui tetti di taverna e alchimista ci sono piante e fiori, senza il prato.
- Le correzioni dopo le catture del 19/12:
  1. **La città più in alta.** Il luogo ha al più 32 strati, cioè 31 m calpestabili, e il fondo valle sta già a 0, quindi non si può abbassare. Ho alzato la città e ho stretto i salti fra le piazze: mercato da 10 a 16 m, gilda e biblioteca da 15 a 20, taverna da 19 a 23, altare da 25 a 27. L'altare ora è aperto sotto il cielo: la volta della grotta non ci stava più (la roccia arriva a 31, 4 m sopra l'altare). Le costanti `Q_MERCATO`, `Q_LATI`, `Q_TAVERNA` e `Q_ALTARE` stanno in testa al generatore.
  2. **La scala a zigzag.** La scalinata dritta dal fondo valle è tolta. Al suo posto c'è un contrafforte di roccia sotto il mercato (x 56-71, z 101-113), con quattro rampe di 4 m che cambiano verso su pianerottoli di 4 celle (`ZIGZAG`). Ogni rampa sta 3 m più dentro della precedente, col vuoto davanti, con muretti o parapetti sui pianerottoli e i fianchi dei gradini.
- Prove C# toccate, solo nei numeri delle coordinate (le dichiaro perché il mio ruolo non scrive C#):
  - `gioco/test/TownCheck.cs`: il portale 60 27 28.7, il marcatore 60 28 31, l'orologio a 17,55, la corsa all'altare a 27, i due mercanti a 16;
  - `gioco/test/FirstPersonCheck.cs`: la piazza a 17,05, la gilda a 21,05;
  - `gioco/test/TrainingDummyCheck.cs`: il dojo a 20;
  - `gioco/test/WedgeCheck.cs`: il percorso al molo lungo lo zigzag, e il filtro dei muretti su `bab_muretto`;
  - `core/Sanzen.Core.Tests/Levels/PlaceUseTests.cs`: `Market` a 16.

## Prove
| Prova | Prima | Dopo (185f5c3f) |
|---|---|---|
| Livelli: `dotnet test core/Sanzen.Core.Tests --filter Levels` | 433/433 verdi | 433/433 verdi |
| `test-citta` | RIUSCITO | RIUSCITO |
| `test-carico -Solo citta` | 612 chiamate | **610** chiamate (disegno 406, ombre 204) |
| `test-incastri -Luoghi citta` | 7 parti RIUSCITO | Ponti 8/8, percorso al molo 13/13 (lungo lo zigzag), spigoli e giri dei semi 1-3: tutti senza incastri né respinte. **FALLITO solo «muretti saltati: 0 prove»**: la prova scarta tutti i `bab_muretto` (vedi sotto). |

Ogni corsa ha `APPDATA` dentro il worktree (`build/prove-appdata-editor`). Per l'esportazione ho copiato lì i modelli di esportazione Windows 4.8 mono, presi in sola lettura da quelli già installati.

## Build
- `build/windows-citta-3/Sanzen.exe`: lo stato prima delle due correzioni, con i pezzi approvati.
- `build/windows-citta-4/Sanzen.exe`: la città alta e la scala a zigzag (185f5c3f).

## Catture
`mockups/proposte/snz-363/`: `citta-dal-fondo.png`, `citta-dal-molo.png`, `citta-dall-alto.png`, `citta-dalla-piazza.png` (dal bordo della piazza della gilda, sul vuoto e sulla scala a zigzag). Sono vedute schematiche di `prova/vedute_livello.py`, non catture del motore.

## Che cosa resta
- WedgeCheck `TheLowWallsAreJumped` non prova nessun muretto. I `bab_muretto` stanno nel mezzo della cella del bordo (ELENCO), e la prova li scarta tutti prima di saltare. Dai miei conti di Furnished, 43 muretti avrebbero il posto libero, quindi a scartarli è forse `HasRoom` sul punto d'arrivo a 1,2 m dal mezzo (0,7 m oltre il bordo). È una proposta di card per il Developer Godot: adattare la prova ai muretti nel mezzo della cella, oppure dire dove vanno.
- Il margine sulle chiamate di disegno è stretto: 610 su 612.

## Lista di collaudo (per la persona, con windows-citta-4)
1. Esci dalla galleria al fondo valle e guarda la città: le piazze devono stare alte sul fondo, con lo strapiombo sotto, e il mercato a 16 m sui pilastri.
2. Sali dalla valle al mercato per la scala a zigzag a est del ruscello: quattro rampe che cambiano verso, il vuoto da un lato, i muretti sui pianerottoli. Non devi restare fermo e non devi cadere.
3. Gira i bordi delle piazze: i muretti chiusi agli angoli, i parapetti sopra i salti alti.
4. Attraversa i ponti sul ruscello: nessun muretto nel mezzo.
5. Entra in una bottega: il soffitto è chiuso.
6. Guarda i giardini (mercato, piazze della gilda e della biblioteca, taverna, altare): prato, aiuole, piante alte, fiori misti, verde che ricade dai bordi.
7. Sali all'altare, ora sotto il cielo: il portale del dungeon contro la roccia.

## Proposte
- Una card per il Developer Godot, su WedgeCheck e i muretti nel mezzo della cella (vedi sopra).
- Domanda: se si vuole la città ancora più alta, bisogna alzare il limite di 32 strati del formato `.livello` (`LevelReader.MaxLayers`). È una card di codice.
- Non sono del mio ruolo, li riporto: la bacheca degli incarichi nella gilda, la schermata dell'albero delle abilità e la configurazione della classe alla gilda.

## Quinta tornata: le correzioni di windows-citta-4 e la gilda (windows-citta-5)
Unito: feat/snz-368 (8792bbda) senza conflitti; feat/snz-369 (5211e551) con due conflitti:
- `prova/genera_babilonia.py`: ho tenuto il giro delle toppe di SNZ-376/382 (HEAD) e, dopo, la toppa `fogli` di SNZ-369;
- `gioco/asset/modelli/amb_babilonia.png`: l'ho rigenerato col generatore unito. Sono cambiati solo l'atlante (256 × 256) e le UV di `amb_bab_bacheca.bbmodel`; gli altri modelli escono uguali.

Le correzioni, coi numeri della persona:
1. **La scala della gilda.** Il primo gradino delle scale dal mercato alle piazze dei lati stava su un pilastro a sé, fuori dal mercato. Sopra un pieno alto che non è terrapieno di una scala, il gioco mette una guardia (`LevelGuards`), e la guardia chiudeva l'attacco della scala. Ora le due scale partono dentro il mercato. Ho tolto anche il giardino e le rastrelliere che chiudevano la via dalla cima della scala alla porta. Nuove prove di percorso in WedgeCheck (`vie di citta`): dal mercato alle porte di gilda, biblioteca, taverna e alchimista, oltre al molo.
2. **Gli NPC di spalle al bancone: non si risolve nei livelli.** La figura del mercante (`MerchantInteraction.Create`) nasce senza rotazione, con la faccia verso −Z del mondo (verso nord), qualunque sia il giro della bottega. Nelle botteghe girate di 180° (fabbro, bottega, erborista) dà le spalle al banco. Serve una card per il Developer Godot: la figura prenda il giro dell'edificio, o un giro dal marcatore `mercante`. La segretaria invece è un pezzo con giro (sotto), e guarda la porta.
3. e 4. **Le entrate verso il ruscello.** La taverna ha giro 270, con l'entrata a est, in z 54-58; l'alchimista ha giro 90, con l'entrata a ovest, in z 54-57. Sono una davanti all'altra.
5. **Il ponte in linea con le entrate.** Il ponte della piazza della taverna sta in z 54-57, fra le due entrate.
6. **Città più stretta.** Le piazze sono meno profonde: il mercato finisce a z 90 invece di 100, la gilda e la biblioteca a 86-89 invece di 96-99, e gilda e biblioteca sono scavate più dentro il monte. La larghezza resta quella degli edifici: gilda 14 m, mercato con due botteghe da 14 m e il ruscello, biblioteca 14 m. Stringerla ancora vuol dire cambiare gli edifici: è una domanda per la persona.
7. **Niente mosaici blu a terra** (`MOSAICI = []`). Restano sulle facciate e sui fregi.
8. **Le tende dei mercatini.** Sono `bab_tenda_righe` e `bab_tenda`, poggiate sul lastricato alla quota della piazza. Se il lato davanti non ha i piedi, è il modello: va al voxel artist, con i nomi `amb_bab_tenda_righe` e `amb_bab_tenda`.
9. **Il verde nel fabbro.** Il verde che ricade dal fronte di una piazza non si mette più dove sotto c'è un edificio. I giardini sui tetti non hanno più il verde che ricade.
10. **La sorgente** (`cascata_stretta`, ancora segnaposto) è girata di 180°, verso la città.
11. **Il pilastro davanti alla prima cascata.** Era roccia alzata a sponda attorno all'altare, nella colonna del ruscello. Ora la sponda salta il ruscello.
12. **Ponti larghi**: `bab_ponte_largo` (4 m) al posto di `bab_ponte`.
13. **Il fiume vicino.** Il fiume è a z 110 invece di 132: la valle è più corta di 22 m e il livello è 96 × 128. **L'uscita verso il campo base l'ho lasciata**, accorciata con la valle (`uscita ovest 0 1 104`): toglierla rompe il collegamento dei luoghi (`PlaceMapTests`, l'arrivo dal campo base) e le prove della città. Per toglierla serve una card di codice e la decisione della persona.

**La gilda.**
- La bacheca: i due `bab_bacheca` col modello nuovo e il marcatore `bacheca` di SNZ-368. In windows-citta-4 mancava perché quella build non aveva SNZ-368 e SNZ-369.
- La segretaria: il pezzo nuovo `bab_segretaria` in `gioco/dati/pezzi.json`, con `visual` `guild_secretary` (la scena ha `idle` in autoplay) e una scatola di 0,6 × 1,7 m. Sta in (14,5, 0, 2,7), 0,8 m dietro l'asse del bancone di mezzo, giro 180, rivolta verso la porta. E la apre il marcatore `bancone 15 1 4 guild_clerk`, che c'era già.

Altre prove C# toccate in questa tornata (numeri e percorsi):
- `TownCheck`: l'orologio in z 80-84, l'arrivo 79 1 107, la galleria in z 104-105.6;
- `PlaceUseTests`: l'orologio in z 80-84;
- `FirstPersonCheck`, `TrainingDummyCheck`: le nuove posizioni;
- `WedgeCheck`: i cinque percorsi; i ponti larghi (corsia nel mezzo, a 1,5 m); per il salto del muretto, il punto d'arrivo a 1,7 m dal suo asse, cioè 1,2 m oltre il bordo della cella. Con 1,2 m dall'asse la prova li scartava tutti: 0 prove.

| Prova (windows-citta-5) | Esito |
|---|---|
| Livelli (`dotnet test --filter Levels`) | 436/436 verdi |
| test-carico, città | 521 chiamate di disegno (prima 610) |
| test-game -Solo bacheca | RIUSCITO |
| test-citta | RIUSCITO |
| test-incastri, città | RIUSCITO: vie (ponti 8, muretti 12, percorsi al molo, alla gilda, alla biblioteca, alla taverna, all'alchimista) senza fermi; spigoli e giri dei semi 1-3 senza incastri né respinte |

**Da collaudare con windows-citta-5:**
1. Dal mercato sali alla gilda: la scala parte dal mercato, e su per la piazza arrivi alla porta.
2. Nella gilda: guarda la bacheca e premi E, poi la segretaria dietro il bancone e premi E per parlarle. Guarda che abbia la faccia e respiri.
3. Taverna e alchimista: le entrate si guardano attraverso il ruscello, col ponte largo in mezzo.
4. Guarda che a terra non ci siano più mosaici blu, che nel fabbro non scenda il verde dal soffitto, che la sorgente guardi la città e che davanti alla prima cascata non ci sia il pilastro.
5. Il fiume e il molo, più vicini alla città.

In questa tornata ho anche riempito le buche larghe una cella negli speroni, dove la prova degli spigoli restava incastrata, e ho spostato i bracieri grandi dell'altare fuori dalla corsa verso il portale. Build: `build/windows-citta-5/Sanzen.exe` (33e0a61c).
