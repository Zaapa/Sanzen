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
