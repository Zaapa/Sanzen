# Le abilità di classe: collaudo e prima taratura (SNZ-304)

Per la persona. Le quattro abilità di `docs/ABILITA_CLASSE.md` ci sono tutte (SNZ-297…302): qui c'è che cosa provare,
che cosa guardare e quali numeri cambierei dopo la prova. **Nessun numero è ancora cambiato**: i dati sono quelli della
proposta approvata il 18/12, con le eccezioni scritte in §1.

## 1. I dati di oggi rispetto alla proposta

Tutti in `gioco/dati/`. Uguali alla proposta (§8 di `ABILITA_CLASSE.md`): costi, ricariche, portate, durate degli
stati, il gruppo `status` di `parametri.json`, le frecce di `proiettili.json`. `specie.json` non ha ancora né `rank`
né `statusResist`: nessuna specie resiste agli stati e non c'è un boss (come previsto).

Le differenze, tutte decise da chi ha scritto il codice e che tengo:

| File, campo | Proposta | Nei dati | Perché la tengo |
|---|---|---|---|
| `abilita.json`, `whirlwind.pulses` | 0,35 e 0,8 s | 0,23 e 0,6 s | I colpi cadono quando la spada della clip `whirlwind` passa davvero (SNZ-303): si vede il colpo quando arriva il numero |
| `abilita.json`, `whirlwind` knockback `seconds` | — | 0,2 | La spinta di 1 m dura 0,2 s invece di essere un salto: è un campo nuovo del codice |
| `abilita.json`, `guardian_leap` | `leapSeconds` 0,5 | `durationSeconds` 0,5, `pulses` [0,5], `arcHeight` 1,2 | Stesso volo di mezzo secondo, scritto nella forma comune delle abilità a colpi; l'arco sale 1,2 m |
| `classi.json`, `warrior.abilities` | Balzo su R (LB+X), Turbine su F (LB+Y) | **Turbine su R, Balzo su F** | Vedi la domanda qui sotto |

**Domanda (per la persona).** Sul guerriero il Turbine è sul primo tasto (R / LB+X) e il Balzo sul secondo (F / LB+Y),
al contrario della proposta. Proposta di risposta: **lasciarlo così**. Il Turbine si usa più spesso (ricarica 10 s
contro 16) e da soli; il tasto più comodo va a lui. Per invertirli basta scambiare i due nomi in `classi.json`, ma due
prove del gioco aspettano il Balzo nel secondo posto: è una card del Developer, non solo un dato.

## 2. Lista di collaudo (breve)

Prima: una partita coi comandi di prova accesi (dall'editor, o col parametro `--debug-commands` dopo `--`). La console
si apre col tasto sotto Esc (**\\** sulla tastiera italiana); `nemico goblin 3` fa nascere tre goblin davanti a te,
`vita piena` ti rende tutta la vita, `aiuto` elenca i comandi. Le abilità ci sono dal livello 1.

### Guerriero

| Prova | Che cosa guardare | Difetto se |
|---|---|---|
| 1. Tre goblin attorno: R (o LB tenuto + X) | Due giri di spada, due numeri su ogni goblin, il secondo giro li spinge un po' indietro; l'icona scurisce e conta 10 s | Un goblin vicino (entro 3 m) senza numero; i numeri arrivano prima o dopo la spada |
| 2. Subito dopo, R di nuovo | Non parte: l'icona è ancora in ricarica | Parte una seconda volta |
| 3. Da solo, F (o LB + Y) | Balzo in avanti di circa 6 m; i goblin attorno si girano su di te con lo scudo rosso sopra; lo scudo si alza da solo per 4 s | Non succede niente ma la stamina scende |
| 4. In due: il compagno a circa 10 m con dei goblin addosso, F | Voli vicino a lui, fra lui e i goblin; filo dorato fra voi; i goblin vanno su di te | Atterri dietro di lui, o i goblin continuano a colpirlo |
| 5. Durante i 4 s un goblin colpisce il compagno | Sul compagno la parola «Protetto», su di te un danno piccolo; la tua stamina non scende | Il compagno perde vita, o la tua stamina scende |
| 6. Stamina a zero (tieni l'attacco), poi R o F | Le icone sono grigie e non parte niente; l'attacco base va solo più piano | Un'abilità parte con la stamina finita |
| 7. Col controller: tocca LB da solo; poi LB + X | Il tocco cambia spalla; LB + X usa l'abilità senza cambiare spalla | Cambia spalla anche con l'abilità, o apre un baule |

### Arciere

| Prova | Che cosa guardare | Difetto se |
|---|---|---|
| 8. R, poi mira e tira a un goblin | L'icona si accende d'arancio; la freccia brucia; sul goblin 5 numeri arancioni piccoli, uno al secondo, e la fiamma sopra di lui | La bruciatura dura più di 5 s, o due bruciature insieme |
| 9. F, tira a un goblin che sta per colpirti | Il colpo non parte; il goblin resta fermo e azzurro 3 s, poi il ghiaccio va in pezzi | Il goblin si muove o colpisce da congelato |
| 10. Appena scongelato, un'altra freccia di ghiaccio | Solo rallentato, col fiocco grigio | Di nuovo fermo del tutto |
| 11. Goblin congelato, poi freccia di fuoco | Si scongela e brucia | Resta congelato e brucia insieme |
| 12. R, poi di nuovo R senza tirare | Torna la freccia normale, senza costo | La stamina scende o parte la ricarica |

### La sensazione (la parte che conta per la taratura)

Un combattimento vero contro 5 goblin, una volta col guerriero e una con l'arciere, poi in due. Dimmi per ognuna delle
quattro: **la usavi?**, **arrivava in tempo** (ricarica), **ti lasciava senza fiato** (stamina), **era troppo forte**
(si vinceva solo con quella). E se incontri un goblin veterano: il Turbine
si sente?

## 3. La prima taratura proposta

Calcoli al livello 1 (danno 5, stamina 100 che torna di 20 al secondo). Goblin: 30 di vita. Veterano: 60, con 2 di
armatura che toglie 2 a ogni colpo, ma non alla bruciatura.

| Abilità | Che cosa rende oggi | Che cosa cambierei, e quando |
|---|---|---|
| Turbine | 2 colpi da 5 = **10** a ogni goblin attorno (un terzo di vita), 40 di stamina | Se contro i veterani non si sente (2 colpi da 3 = **6** su 60): `whirlwind` damage `scale` **0,9 → 1,1** (colpi da 6, 8 sul veterano). Se invece in mezzo ai goblin si vince solo a turbini: `cooldownSeconds` **10 → 12** |
| Balzo del protettore | Provoca 5 s (circa 3 colpi di goblin su di te), protegge 4 s, ricarica 16 s | Se sveglia nemici lontani che dormivano e ne tira addosso troppi: provocazione `radius` **8 → 6**. Se in due il compagno finisce comunque a terra: protezione `seconds` **4 → 5**. Da solo è il punto debole (solo lo scudo e la provocazione): se non lo usi mai giocando da solo, è una card di design, non un numero |
| Freccia di fuoco | 5 all'impatto + 2 al secondo per 5 s = **15** (metà goblin; 13 sul veterano), 35 di stamina, ogni 8 s | È la più conveniente: tre volte il danno della freccia normale per 10 di stamina in più. Se si tira solo quella: `cooldownSeconds` **8 → 10**. Se invece la bruciatura non si nota: `scalePerTick` **0,4 → 0,5** (3 al secondo) |
| Freccia di ghiaccio | Ferma un nemico **3 s** ogni 12 s (un quarto del tempo), 4 all'impatto, 40 di stamina | Se in due tiene fermo il goblin più pericoloso troppo poco per servire: `freeze.seconds` **3 → 4**. Se un arciere da solo «gioca a statue» con un nemico solo: `status.temperedSeconds` **6 → 8** |
| Stamina | Turbine + Balzo = 70 su 100; dopo, circa 3,5 s per tornare piena | Se dopo un'abilità si resta sempre senza fiato per gli attacchi base, abbasserei prima i costi delle abilità (Turbine **40 → 35**) che toccare la stamina di tutti |

I numeri del boss (`status.chill…`, `bossFreezeSeconds`, `bossTemperedSeconds`, `bossTauntShare`) restano così: non
c'è ancora un boss su cui provarli (`rank: boss` in `specie.json`).

Ogni cambio, dopo la prova, sta in una card del Game designer con la tabella di prima e dopo.
