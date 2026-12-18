# Scheda — Il viandante, il mercante del giorno

> **Proposta del Character designer, 18/12/2026, card SNZ-309, da approvare** (`NPC-CITTA.md`, NC-1, NC-6).
> Umano, taglia media, sul corpo base. **Una sagoma base e quattro varianti**: ogni giorno arriva un viandante
> diverso, ma da lontano si riconosce sempre che è «il mercante del giorno». Davanti **−z**, sinistro **−x**; misure in
> voxel a 1/16 m.

## 1. Chi è e che ruolo ha nel gioco

I **viandanti** sono mercanti che salgono la strada della montagna con la bottega sulla schiena: un armadio di legno
a cassetti, con un tettuccio colorato, che si apre in un banco. Arrivano all'alba, si fermano un giorno al belvedere,
dormono alla locanda e ripartono. Ognuno vende cose sue.

- **Che cosa fa**: dopo la MVP vende **un po' di tutto, a caso, diverso ogni giorno** (DIR-02): ciò che vende lo dice
  la variante del giorno, e dentro la variante la scelta cambia ogni volta. Compra poco, e solo ciò che la sua merce
  chiede.
- **Dove si incontra**: di giorno al belvedere, con la bottega aperta; di notte alla locanda.
- **Che cosa deve far capire**: che vale la pena passare dalla città ogni giorno: oggi potrebbe esserci qualcosa che
  domani non c'è.
- **Carattere**: comune a tutti, il viandante è allegro, curioso e un po' furbo; ognuno ha poi il suo (§1.1).

### 1.1 Le quattro varianti

Si danno il turno: ogni alba arriva uno dei quattro, **mai lo stesso due giorni di fila** (NC-6).

| Variante | Chi è | Che cosa vende | Tettoia | Copricapo | Capelli e pelle | Vestiti |
|---|---|---|---|---|---|---|
| **Tsumugi**, la tessitrice | giovane, svelta di lingua, misura tutti con gli occhi | stoffe e **tinte** nuove per i vestiti | blu indaco | fazzoletto annodato | `hair_black`, chignon · `skin_light` | casacca e pantaloni |
| **Shiro**, l'ortolano | vecchio, lento, parla alle piante | semi e piantine, per il campo dell'hub (DIR-03) | verde | cappello di paglia a cono | `hair_grey`, corti, barba corta · `skin_amber` | tunica e calzoncini, sandali |
| **Koto**, la cercatrice | giovane, mappe in testa, racconta storie che forse sono vere | curiosità: mappe dei piani, bussole, oggetti rari | viola | berretto a punta | `hair_red`, ricci · `skin_brown` | farsetto e pantaloni a sbuffo, stivali |
| **Ame**, il mercante di tè | di mezza età, calmo, offre sempre un tè prima di vendere | tè e spezie, per i pasti dello chef | rosso | cappello piatto a falda larga | `hair_chestnut`, coda · `skin_dark` | camicia e grembiule, scarpe basse |

Capelli, vestiti e scarpe sono quelli del gioco (quelli che sceglie un giocatore alla creazione): una variante è il
corpo base vestito, più lo zaino-bottega e il copricapo.

## 2. La sagoma

**Un umano col corpo base e, sulla schiena, una torre di legno più alta di lui di 8: un armadio a cassetti con un
tettuccio colorato in cima. Un bastone da viaggio nella destra.**

| Prova | Che cosa deve dire |
|---|---|
| Di fronte, a un colore | il corpo base e, dietro le spalle, il rettangolo dello zaino che sale oltre la testa fino a 44, col tettuccio più largo |
| Di spalle | l'armadio coi cassetti, le maniglie, il tettuccio |
| Di fianco | lo zaino profondo 6 dietro la schiena, il bastone |
| Accanto a Banri | Banri è largo e ha le corna; il viandante è stretto e la sua altezza è di legno |
| Fra le varianti | la sagoma resta la stessa (lo zaino); cambiano il colore del tettuccio, il copricapo e la merce appesa |

## 3. Le proporzioni in voxel

**Taglia media**: il corpo base, 36; **44** in cima al tettuccio dello zaino; 2,06 m in scena.

| Punto | Pivot (x, y, z) |
|---|---|
| ossa del corpo | quelle del corpo base: `pelvis` (0, 17, 0), `torso` (0, 19, 0), `head` (0, 28, 0), spalle (±6,5, 25,5, 0), gomiti (±6,5, 22, 0), polsi (±6,5, 17, 0), anche (±2,5, 17, 0), ginocchia (±2,5, 10, 0), caviglie (±2,5, 2, 0) |
| zaino (`pack`), figlio del busto | (0, 22, +3) |
| anta sinistra e destra (`door_l`, `door_r`), figlie dello zaino | (∓6, 22, +9) e (±6, 22, +9), i cardini sui due spigoli di dietro |
| attrezzo (il bastone), figlio della mano destra | (6,5, 15, 0) |

| Parte | Misura (l × a × p) | Note |
|---|---|---|
| Corpo, viso | quelli del corpo base | coi capelli e i vestiti della variante |
| Zaino-bottega | 12 × 26 × 6 | da 16 a 42 dietro la schiena (z da +3 a +9); a cassetti, quattro file di due, ognuno 5 × 5 con una maniglia 1 × 1 |
| Tettuccio | 14 × 2 × 8, a due spioventi | in cima allo zaino, da 42 a 44; il colore della variante |
| Ante | due, 6 × 26 × 1 | coprono i cassetti dietro; si aprono a libro quando lavora |
| Spallacci | due, 2 × 8 × 7 | dalle spalle alla cinta, sopra i vestiti |
| Merce appesa | tre pezzi, al più 3 × 4 × 2 ciascuno | ai fianchi dello zaino: rotoli di stoffa (Tsumugi), vasetti coi germogli (Shiro), rotoli di mappe e un campanello (Koto), sacchetti e una teiera (Ame) |
| Copricapi | fazzoletto 9 × 2 × 9 · cono di paglia 14 × 4 × 14 · berretto a punta 8 × 5 × 8 · falda piatta 16 × 1 × 16 con la coppa 8 × 2 × 8 | sopra i capelli |
| Bastone da viaggio | 1 × 30 × 1, con un nodo 2 × 2 × 2 in cima | nella destra |

## 4. La tavolozza

Il colore di riconoscimento è **il tettuccio**, uno per variante; i copricapi di stoffa lo ripetono. Lo zaino è legno
bruno, uguale per tutti.

| Parte | Colori | Nella tavolozza |
|---|---|---|
| Zaino: telaio e ante | #8a5c39 · #664229 · #5a4436 | campo base, legno 2 · 1 · `cloth_brown` |
| Zaino: cassetti | #b18051 · #9f6e45 | campo base, legno 4 · 3 |
| Maniglie | #c27a48 · #a05c34 | città, rame 3 · 2 |
| Spallacci | #7d5033 · #653f28 | casa, cuoio 3 · 2 |
| Bastone | #9f6e45 · #8a5c39 | campo base, legno 3 · 2 |
| Tettuccio e fazzoletto di **Tsumugi** | #435a82 · #34476a · #27364f | casa, tappeto blu 3 · 2 · 1 |
| Rotoli di stoffa di Tsumugi | #a33b48 · #678550 · #d5b55c | un tono di `cloth_red`, `cloth_green`, `cloth_ochre` |
| Tettuccio di **Shiro** | #678550 · #527042 · #3f5a34 | `cloth_green` |
| Cappello di paglia di Shiro | #d5b55c · #c19d45 · #aa8737 | campo base, foglie ocra |
| Vasetti e germogli di Shiro | #ad6c4b · #95593e · #79c765 | città, terracotta 3 · 2 · pozione verde 2 |
| Tettuccio e berretto di **Koto** | #8a6f99 · #745a84 · #5f476f | città, tegole viola 5 · 4 · 3 |
| Mappe e campanello di Koto | #ece2c2 · #d8cba6 · #dcab48 | casa, cera · città, oro 2 |
| Tettuccio di **Ame** | #a2443d · #8a3634 · #6e2a2a | città, tenda rossa 3 · 2 · 1 |
| Cappello di Ame | #bba67f · #a68f69 · #8f7a58 | casa, tela |
| Sacchetti e teiera di Ame | #cdb99a · #b09a7d · #5b606b | `cloth_linen` · città, ferro chiaro 1 |
| Pelle, capelli, vestiti | le tinte del gioco della variante (§1.1) | `skin_*`, `hair_*`, `cloth_*` |

## 5. Le espressioni

Quelle del viso del personaggio: è il corpo base, e fa tutte le espressioni del gioco. Quelle che usa:

| Espressione | Quando |
|---|---|
| `happy` | quando un giocatore si avvicina, e a ogni affare |
| `neutral` | al banco, nessuno intorno |
| `suspicious` | quando contratta |
| `surprised` | quando gli si vende qualcosa di raro |
| `tired` | la sera, alla locanda |
| `asleep` | di notte |

## 6. Le pose e le animazioni

| Animazione | Durata | Che cosa si muove |
|---|---|---|
| **fermo** | 2,4 s in ciclo | quella del corpo base, col bastone piantato; lo zaino segue il busto; il tettuccio non si muove da solo |
| **parla** | 2,2 s in ciclo | apre le braccia a mostrare la merce (spalle ±40° in fuori, il bastone segue), poi un inchino corto (busto avanti di 15°, testa di 10°) |
| **lavora** | 4,0 s, una volta, poi tiene l'ultima posa | apre la bottega: lo zaino scende dalla schiena a terra accanto a lui, a destra (il pivot dello zaino si sposta di 10 a destra e di 16 in giù, girando di 180° perché i cassetti guardino avanti; 1,2 s); le due ante si aprono a libro di 110° (0,6 s); poi lui sistema la merce, il braccio destro avanti e indietro all'altezza dei cassetti (spalla −70° ↔ −40°) |
| **chiude** | 3,0 s, una volta | il contrario di **lavora**: ante chiuse, zaino in spalla |
| **cammina** | 0,6 s in ciclo | quella del corpo base; lo zaino ondeggia di ±3° in avanti e indietro col passo |

## 7. In città: giorno e notte

- **Giorno**: al belvedere, la bottega aperta accanto a sé (l'ultima posa di **lavora**); quando un giocatore si
  avvicina fa **parla**.
- **Notte**: al tramonto fa **chiude** e va alla locanda; ci dorme (`asleep`) seduto sulla panca, lo zaino chiuso
  accanto. All'alba se ne va, e al belvedere arriva il viandante del giorno nuovo.

## 8. Che cosa offre

Dopo la MVP: ogni variante ha la sua lista, e ogni giorno ne mostra una parte a caso. Tsumugi le tinte dei vestiti,
Shiro semi e piantine, Koto mappe e curiosità, Ame tè e spezie. Nella MVP il viandante non c'è (PA-42).

## 9. Come parla

Ognuno a modo suo; tutti salutano con «Solo per oggi!».

- Tsumugi: «Solo per oggi! Questo indaco ti sta d'incanto. No, non è una frase che dico a tutti.»
- Shiro: «Solo per oggi. Questo seme è lento, ma quando parte non si ferma. Come me.»
- Koto: «Solo per oggi! Questa mappa è del dodicesimo piano. Che non esiste. Ancora.»
- Ame: «Solo per oggi. Prima un tè, poi parliamo di prezzi. Dopo il tè i prezzi sono più dolci.»
