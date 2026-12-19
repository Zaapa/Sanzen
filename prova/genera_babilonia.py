"""Disegna i pezzi della città babilonese (SNZ-357): pietra color sabbia, fasce e portali di mattonelle blu smaltate coi decori
d'oro, i merli a gradini, il ponte ad arco, le tende delle botteghe, i bracieri, i vasi, il verde (rampicanti, palme, felci,
cespugli fioriti) e l'acqua (ruscello e cascata che si incastrano). L'immagine della persona (SNZ-310, commento 2716) è
un'ispirazione: niente è copiato.

Con SNZ-373 disegna anche gli arredi degli interni (la gilda, la biblioteca, la taverna, il molo del pescatore, l'altare e i
negozi): tavoli, sedie e panche, banconi, scaffali di libri e di vasi, bauli e casse, botti e boccali, tappeti e cuscini, leggio e
candelabri, rastrelliera e manichino, vetrina e banco, reti, l'altare coi cristalli e la stele. Stessa texture e stesso stile.

Con SNZ-376 disegna i pavimenti (il lastricato delle strade col cordolo, consumato e con lo scolo, il mosaico blu piano e con
la fascia, la pietra levigata, le assi, il passaggio fra terrazza e strada, la scala di strada, il molo) e l'arredo urbano
(panchine di pietra, la fontana da piazza e quella a muro).

Con SNZ-382 disegna i pezzi della città sulla montagna (la sagoma di SNZ-363): la roccia del monte (la cella, le pareti di
8 × 8 m con gli angoli e la cima, le creste lontane), sulla texture sua `amb_babilonia_roccia.png`; le piazze sospese
(pilastri, arco, mensola, solette), le facciate scavate (portale, finestre, loggia), i muretti con gli angoli e la T, i capi
dei parapetti, il ponte largo, il soffitto, i gradini pieni e il pieno; e il verde nuovo dei giardini pensili (il prato, le
aiuole, due alberelli, il cipresso, la siepe, il verde che ricade dai bordi e i cespugli di quattro colori).

Lo stile delle texture è più pulito di quello dei pezzi di prima (la persona, 18/12/2026: «mi aspetto uno stile di texture
più pulito e smooth»): tinte quasi piatte con sfumature dolci a fasce, fughe leggibili e pulite, mattonelle lisce col lucido,
nessun pixel di sporco a caso.

Pochi draw call: tutti i pezzi dividono una texture sola, `amb_babilonia.png`, quindi un materiale per la pietra e uno per il
verde mosso dal vento (`materiali/babilonia_piante.tres` e `babilonia_palme.tres`, sulla stessa texture). L'acqua ha la sua,
`amb_babilonia_acqua.png`, mossa da `materiali/cascata.tres` (`babilonia_acqua.tres`); la fiamma dei bracieri
`amb_babilonia_emissivo.png`, mossa da `materiali/fiamma.tres` nella scena del braciere.

Scrive i modelli e i PNG in gioco/asset/modelli, i colori «città babilonese, …» in tavolozza.json (in fondo), le righe dei
suoi pezzi in gioco/dati/pezzi.json (dopo `lanterna_strada`), le scene in gioco/scenes/visual/ e i tre materiali. Tocca solo
le sue righe e si rilancia uguale. Dopo: strumenti/verifica_modelli --correggi, e `mipmaps/generate=true` nei .png.import nuovi.

Una cella è 16 unità, 1 m; il piano d'appoggio è y = 0 (un pavimento, o il ruscello, sta da 0 a 16, come `amb_terreno_erba`).
Chi si posa contro un muro ha il muro a +Z e il davanti a −Z. Un pezzo largo più celle ha l'origine nella prima e va verso +X;
i gradini salgono verso −Z, con l'origine nella cella in cima più a ovest, come `amb_scalinata_larga`.

    python prova/genera_babilonia.py
"""
import json
import math
import os
import random

from genera_ambienti import CARTELLA, LATI, T, Toppa
import genera_conca  # noqa: F401  (mette in T i colori dell'acqua)
from genera_conca import Pezzo as PezzoConca
from genera_roccia import masse, piene_di, rilievo

GIOCO = os.path.join(CARTELLA, '..', '..')
ATLANTE, ACQUA, FUOCO = 'amb_babilonia', 'amb_babilonia_acqua', 'amb_babilonia_emissivo'
COLORI = {
    'città babilonese, pietra': ['#9a8560', '#b09a72', '#c2ac82', '#d1bc92', '#dfcca3', '#ecdcb8'],
    'città babilonese, smalto blu': ['#1d3263', '#27468a', '#3058a6', '#4a76c2', '#8fb4e6'],
    'città babilonese, oro': ['#a87a2e', '#cf9f45', '#e9c46b', '#f7e3a4'],
    'città babilonese, foglia': ['#2b4a25', '#3a6230', '#4c7b3a', '#629548', '#82b05a'],
    'città babilonese, edera': ['#24412b', '#305636', '#3f6c42', '#538451'],
    'città babilonese, fiori': ['#a5466f', '#c96690', '#e48fb0', '#f6c2d6'],
    'città babilonese, tronco': ['#5b4732', '#715a40', '#8a7150', '#a38a65'],
    'città babilonese, terracotta': ['#8c5238', '#a86546', '#c07b58', '#d4956f'],
    'città babilonese, tenda': ['#7a2b2a', '#963835', '#b04842', '#c66455'],
    'città babilonese, legno': ['#6b4a30', '#84603f', '#9c7650'],
    'città babilonese, bronzo': ['#6e4425', '#8f5c33', '#b07a46', '#cf9c62'],
    'città babilonese, acqua': ['#2e6e86', '#3b88a0', '#55a3b8', '#7fc0cf', '#b8e0e6', '#e8f6f6'],
    # gli arredi degli interni (SNZ-373)
    'città babilonese, noce': ['#4a3322', '#5e412b', '#7a5838', '#94704a'],
    'città babilonese, ferro': ['#43474f', '#626772', '#8b919c', '#bcc1c9'],
    'città babilonese, cera': ['#d6c7a6', '#e9dcbf', '#f7efdc'],
    'città babilonese, carta': ['#cdb27c', '#e2cc98', '#f0e2bb'],
    'città babilonese, ametista': ['#3f2a63', '#5c3f8f', '#7e62b8', '#b39ae0', '#e0d4f6'],
    'città babilonese, corda': ['#7d6a48', '#9b875f', '#b8a47a'],
    'città babilonese, paglia': ['#9c7f3a', '#bc9d4e', '#d8bd6c'],
    # i pavimenti degli interni (SNZ-376): la pietra levigata di gilda e biblioteca
    'città babilonese, alabastro': ['#a99d88', '#c5bba8', '#d8d0c0', '#e8e2d6', '#f4f0e8'],
    # la montagna e il verde nuovo (SNZ-382): l'arenaria ocra del monte, il prato e quattro fiori
    'città babilonese, roccia': ['#7a5c3c', '#8f6d48', '#a37f56', '#b69166', '#c7a379', '#d6b58c'],
    'città babilonese, prato': ['#47722c', '#588a35', '#6a9e3e', '#7fb24c', '#9ac563'],
    'città babilonese, fiori gialli': ['#b8861c', '#d9a82c', '#f0c845', '#fbe58a'],
    'città babilonese, fiori bianchi': ['#b9b4c6', '#d9d5e2', '#efecf4', '#fdfcff'],
    'città babilonese, fiori rossi': ['#8f1f24', '#b8302f', '#d94a3e', '#f07a5e'],
    'città babilonese, fiori lilla': ['#5e3f8a', '#7e5bb0', '#a283d0', '#c9b2ea'],
}
T.update({'bab ' + nome.split(', ')[1]: [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in toni] for nome, toni in COLORI.items()})
PIETRA, BLU, ORO = T['bab pietra'], T['bab smalto blu'], T['bab oro']
NIENTE = {'texture': None, 'uv': [0, 0, 0, 0]}


# ---- le toppe dell'atlante: tinte piatte, sfumature a fasce, fughe pulite ------------------------------------

def sfumata(w, h, toni, alte=None):
    """Una superficie liscia: fasce orizzontali dal tono chiaro in alto allo scuro in basso, senza puntini."""
    t = Toppa(w, h, toni[0])
    alte = alte or max(1, h // len(toni))
    for i, tono in enumerate(reversed(toni)):
        t.rett(0, i * alte, w, alte if i < len(toni) - 1 else h, tono)
    return t


def conci(w, h, seme, alti=8, lunghi=(14, 20)):
    """Pietre squadrate a corsi: ogni pietra una tinta quasi piatta (luce sopra, ombra sotto), la fuga di un texel."""
    r = random.Random(seme)
    p = PIETRA
    t = Toppa(w, h, p[1])
    for y in range(0, h, alti):
        x = -r.randint(0, 8)
        while x < w:
            largo = r.randint(*lunghi)
            tono = r.choice((3, 3, 3, 4))
            t.rett(x, y, largo - 1, alti - 1, p[tono])
            t.rett(x, y, largo - 1, 1, p[tono + 1])
            t.rett(x, y + alti - 2, largo - 1, 1, p[tono - 1])
            x += largo
    return t


def lastre(w, h):
    """Il lastricato: lastre quadre di mezzo metro sfalsate a file, piatte, col bordo chiaro e la fuga."""
    p = PIETRA
    t = Toppa(w, h, p[1])
    for y in range(0, h, 8):
        x = -4 * (y // 8 % 2)
        k = 0
        while x < w:
            tono = (3, 4, 3, 3)[(k + y // 8) % 4]
            t.rett(x, y, 7, 7, p[tono])
            t.rett(x, y, 7, 1, p[tono + 1])
            x += 8
            k += 1
    return t


def smalto(w, h):
    """Le mattonelle blu smaltate, lisce e lucide: quadretti di 4 texel tutti uguali, la fuga scura, il lucido in alto a
    sinistra e l'ombra in basso a destra."""
    t = Toppa(w, h, BLU[0])
    for y in range(0, h, 4):
        for x in range(0, w, 4):
            t.rett(x, y, 3, 3, BLU[2])
            t.rett(x, y, 2, 1, BLU[3])
            t.punto(x, y, BLU[4])
            t.punto(x + 2, y + 2, BLU[1])
    return t


def rosetta(t, cx, cy):
    """Una rosetta d'oro di 5 × 5 texel col centro chiaro."""
    t.rett(cx - 1, cy - 2, 3, 5, ORO[1])
    t.rett(cx - 2, cy - 1, 5, 3, ORO[1])
    t.rett(cx - 1, cy - 1, 3, 3, ORO[2])
    t.punto(cx, cy, ORO[3])


def fascia():
    """La fascia di mattonelle coi fili d'oro e una fila di rosette ogni 8 texel: le righe 4-11 sono quelle con le rosette."""
    t = smalto(64, 16)
    for y in (2, 13):
        t.rett(0, y, 64, 1, ORO[2])
    for cx in range(4, 64, 8):
        rosetta(t, cx, 7)
    return t


def oro():
    """L'oro liscio: la tinta piena, un filo chiaro ogni 8 righe e uno scuro sotto."""
    t = Toppa(64, 64, ORO[2])
    for y in range(0, 64, 8):
        t.rett(0, y, 64, 1, ORO[3])
        t.rett(0, y + 7, 64, 1, ORO[1])
    return t


def tronco_palma():
    """Il tronco della palma: anelli puliti di quattro texel, chiaro sopra e scuro sotto."""
    c = T['bab tronco']
    t = Toppa(16, 64, c[1])
    for y in range(0, 64, 4):
        t.rett(0, y, 16, 1, c[3])
        t.rett(0, y + 1, 16, 2, c[2])
        t.rett(0, y + 3, 16, 1, c[0])
    return t


def foglie(w, h, toni, fiori=None, passo=0, seme=0):
    """Foglie lisce: la nervatura scura nel mezzo di fasce di due texel, il bordo chiaro; i fiori, se ci sono, a quattro
    texel in una griglia sfalsata."""
    t = Toppa(w, h, toni[1])
    for y in range(0, h, 4):
        t.rett(0, y, w, 1, toni[-1])
        t.rett(0, y + 1, w, 2, toni[2])
        t.rett(0, y + 3, w, 1, toni[0])
    if fiori:
        r = random.Random(seme)
        for y in range(1, h - 2, passo):
            for x in range(1 + (y // passo % 2) * passo // 2, w - 2, passo):
                fx, fy = x + r.randint(-1, 1), y + r.randint(0, 1)
                t.rett(fx, fy, 2, 2, fiori[2])
                t.punto(fx, fy, fiori[3])
    return t


def tenda(righe):
    c, d = T['bab tenda'], T['bab oro']
    t = Toppa(48, 32, c[2])
    for x in range(0, 48, 6):
        if righe and x % 12 == 6:
            t.rett(x, 0, 6, 32, d[1])
            t.rett(x + 5, 0, 1, 32, d[0])
        else:
            t.rett(x + 1, 0, 3, 32, c[3])
            t.rett(x + 5, 0, 1, 32, c[1])
    t.rett(0, 30, 48, 2, c[0])
    return t


def vaso():
    c = T['bab terracotta']
    t = sfumata(32, 16, c, 4)
    t.rett(0, 5, 32, 6, BLU[2])
    t.rett(0, 6, 32, 1, BLU[3])
    t.rett(0, 5, 32, 1, ORO[2])
    t.rett(0, 10, 32, 1, ORO[2])
    for x in range(2, 32, 6):
        t.rett(x, 7, 2, 2, ORO[3])
    return t


def acqua():
    """L'acqua che scorre: strisce lunghe e lisce in quattro toni, ripetute in tondo (lo shader le fa scorrere)."""
    a = T['bab acqua']
    r = random.Random(5750)
    t = Toppa(64, 64, a[2])
    for x in range(0, 64, 4):
        y = r.randint(0, 63)
        for _ in range(3):
            lungo = r.randint(10, 22)
            tono = r.choice((1, 3, 3, 4))
            for j in range(lungo):
                t.rett(x, (y + j) % 64, 4, 1, a[tono])
            y = (y + lungo + r.randint(2, 6)) % 64
    for x in range(1, 64, 8):
        for j in range(6):
            t.punto(x, (x * 7 + j) % 64, a[5])
    return t


# ---- le toppe degli arredi (SNZ-373), nello stesso stile pulito ---------------------------------------------------

def assi_noce(w, h, seme):
    """Assi di noce a file di quattro texel: il filo chiaro sopra, la fuga scura sotto, i giunti sfalsati."""
    r = random.Random(seme)
    c = T['bab noce']
    t = Toppa(w, h, c[0])
    for y in range(0, h, 4):
        x = -r.randint(0, 16)
        while x < w:
            lungo = r.randint(16, 28)
            tono = r.choice((2, 2, 1))
            t.rett(x, y, lungo - 1, 3, c[tono])
            t.rett(x, y, lungo - 1, 1, c[tono + 1])
            x += lungo
    return t


def venatura(w, h, toni):
    """Una venatura dritta, per gambe, aste e paglia: colonne di tinta piatta, chiare e scure a passo fisso."""
    t = Toppa(w, h, toni[1])
    giro = (2, 2, 1, 2, 2, 2, 0, 2, 1, 2, 2, 1) if len(toni) > 3 else (1, 2, 2, 1, 2, 0, 1, 2)
    for x in range(w):
        t.rett(x, 0, 1, h, toni[min(giro[x % len(giro)], len(toni) - 1)])
    if len(toni) > 3:
        for x in range(3, w, 8):
            t.rett(x, 0, 1, h, toni[3])
    return t


def doghe(w, h):
    """Le doghe di una botte: strisce di quattro texel, il bordo chiaro a sinistra e la fuga scura a destra."""
    c = T['bab noce']
    t = Toppa(w, h, c[2])
    for x in range(0, w, 4):
        t.rett(x, 0, 1, h, c[3])
        t.rett(x + 3, 0, 1, h, c[0])
    return t


def libri(w, h, seme):
    """Una fila di dorsi: libri larghi due o tre texel, alti a caso, coi fili d'oro; dietro l'ombra dello scaffale."""
    r = random.Random(seme)
    colori = [T['bab tenda'][1:3], BLU[1:3], T['bab foglia'][1:3], T['bab terracotta'][0:2], T['bab ametista'][1:3],
              T['bab noce'][1:3]]
    t = Toppa(w, h, T['bab noce'][0])
    x = 0
    while x < w:
        largo = r.choice((2, 2, 3))
        alto = r.randint(11, 16)
        scuro, chiaro = r.choice(colori)
        t.rett(x, h - alto, largo, alto, scuro)
        t.rett(x, h - alto, 1, alto, chiaro)
        if r.random() < 0.6:
            t.rett(x, h - alto + 2, largo, 1, ORO[2])
            t.rett(x, h - 3, largo, 1, ORO[2])
        x += largo
    return t


def tappeto(w, h, campo, bordo):
    """Un tappeto: il bordo largo coi fili d'oro, il campo a tinta piatta, il medaglione a rombo nel mezzo e le rosette."""
    t = Toppa(w, h, campo[1])
    t.rett(0, 0, w, h, bordo[1])
    t.rett(1, 1, w - 2, h - 2, ORO[2])
    t.rett(2, 2, w - 4, h - 4, bordo[2])
    t.rett(3, 3, w - 6, h - 6, ORO[1])
    t.rett(4, 4, w - 8, h - 8, campo[1])
    cx, cy = w // 2, h // 2
    raggio = min(w, h) // 2 - 6
    for y in range(4, h - 4):
        for x in range(4, w - 4):
            d = abs(x - cx + 0.5) + abs(y - cy + 0.5)
            if d <= raggio:
                t.punto(x, y, bordo[2] if d > raggio - 2 else (ORO[2] if d < 2.5 else bordo[1]))
    for y in range(8, h - 8, 8):
        for x in (6, w - 7):
            t.punto(x, y, ORO[3])
    return t


def scritta():
    """Una pagina scritta: righe brevi di inchiostro bruno su carta chiara."""
    c = T['bab carta']
    t = Toppa(16, 16, c[2])
    r = random.Random(7303)
    for y in range(2, 15, 2):
        t.rett(2, y, r.randint(7, 12), 1, T['bab noce'][1])
    return t


def fogli():
    """I fogli della bacheca (SNZ-369, seconda revisione): la persona voleva le righe più sottili. Un texel è già il minimo (1 texel
    per unità), quindi le righe sono una ogni tre texel invece che ogni due, con più carta chiara in mezzo, e d'inchiostro più chiaro;
    storte (a metà scendono o salgono di un texel) e di lunghezze diverse, come scritte a mano."""
    c = T['bab carta']
    t = Toppa(16, 16, c[2])
    r = random.Random(7369)
    for y in range(1, 15, 3):
        x, fine = r.randint(1, 3), r.randint(8, 14)
        piega = r.randint(x + 3, fine - 2)
        salto = r.choice((-1, 1))
        t.rett(x, y, piega - x, 1, T['bab noce'][3])
        t.rett(piega, min(15, max(0, y + salto)), fine - piega, 1, T['bab noce'][3])
    return t


def corda():
    """La corda ritorta: righe oblique chiare e scure."""
    c = T['bab corda']
    t = Toppa(32, 32, c[1])
    for y in range(32):
        for x in range(32):
            if (x + y) % 4 < 2:
                t.punto(x, y, c[2])
            elif (x + y) % 4 == 3:
                t.punto(x, y, c[0])
    return t


def rete():
    """La rete ammucchiata: le maglie chiare a rombo sul fondo scuro dei fili sotto."""
    c = T['bab corda']
    t = Toppa(32, 32, T['bab noce'][1])
    for y in range(32):
        for x in range(32):
            if (x + y) % 6 == 0 or (x - y) % 6 == 0:
                t.punto(x, y, c[2])
            elif (x + y) % 6 == 1 or (x - y) % 6 == 1:
                t.punto(x, y, c[0])
    return t


def ametista():
    """Il cristallo: facce a colonne di quattro texel, la punta chiara in alto."""
    c = T['bab ametista']
    t = Toppa(16, 16, c[2])
    for x, tono in zip(range(0, 16, 4), (3, 2, 1, 2)):
        t.rett(x, 0, 4, 16, c[tono])
    t.rett(0, 0, 16, 2, c[4])
    t.rett(4, 2, 4, 3, c[4])
    return t


def pesce():
    """Il pesce: argento, il dorso blu scuro, le squame a righe."""
    f = T['bab ferro']
    t = Toppa(16, 16, f[2])
    t.rett(0, 0, 16, 4, BLU[1])
    t.rett(0, 4, 16, 1, f[3])
    for y in range(6, 14, 3):
        for x in range((y // 3) % 2, 16, 2):
            t.punto(x, y, f[1])
    t.rett(0, 14, 16, 2, f[3])
    return t


# ---- le toppe dei pavimenti (SNZ-376) -------------------------------------------------------------------------
# Ognuna è una cella, 16 × 16 texel, e si ripete in tondo: la colonna 15 continua nella 0 e la riga 15 nella 0, così due celle
# vicine con la stessa toppa non hanno giunte. Nella faccia sopra la riga 0 è il lato −Z e la colonna 0 il lato −X.

def avvolto(t, x, y, w, h, colore):
    """Un rettangolo che esce da un lato e rientra dall'altro."""
    for j in range(y, y + h):
        for i in range(x, x + w):
            t.punto(i % t.w, j % t.h, colore)


# Le file del lastricato: quattro file di setti alti 3 texel (la fuga sotto), ognuna sfalsata, coi setti lunghi 5 o 6.
FILE_SELCIATO = ((0, (6, 5, 5)), (3, (5, 5, 6)), (1, (5, 6, 5)), (4, (6, 5, 5)))


def selciato(consumato=False):
    """Il lastricato delle strade: setti chiari a file sfalsate, la luce sulla riga di sopra, la fuga morbida. Il consumato ha
    setti smussati e opachi, una buca con un ciuffo d'erba e una crepa."""
    p = PIETRA
    t = Toppa(16, 16, p[2])
    k = 0
    for fila, (x, lunghi) in enumerate(FILE_SELCIATO):
        y = 4 * fila
        for i, lungo in enumerate(lunghi):
            tono = (4, 4, 3)[(k + fila) % 3]
            if consumato and (fila, i) in ((0, 1), (2, 2), (3, 0)):
                tono = 3
            avvolto(t, x, y, lungo - 1, 3, p[tono])
            if not (consumato and (fila, i) in ((0, 1), (2, 2))):
                avvolto(t, x, y, lungo - 1, 1, p[tono + 1])
            if consumato and (fila, i) in ((1, 0), (3, 2)):
                t.punto(x % 16, y, p[2])
                t.punto((x + lungo - 2) % 16, y + 2, p[2])
            if consumato and (fila, i) == (2, 0):
                avvolto(t, x, y, lungo - 1, 3, p[1])
                avvolto(t, x, y + 2, lungo - 1, 1, p[0])
                f = T['bab foglia']
                avvolto(t, x + 1, y + 1, 2, 1, f[3])
                t.punto((x + 2) % 16, y, f[4])
            x += lungo
            k += 1
    if consumato:
        for i, (cx, cy) in enumerate(((9, 13), (10, 14), (11, 13))):
            t.punto(cx, cy, p[2] if i != 1 else p[1])
    return t


def selciato_bordo():
    """Il lastricato col cordolo a filo sul lato −Z: pietre lunghe mezzo metro, più scure, e la cunetta sotto."""
    p = PIETRA
    t = selciato()
    t.rett(0, 0, 16, 4, p[1])
    for x in (0, 8):
        t.rett(x, 0, 7, 3, p[3])
        t.rett(x, 0, 7, 1, p[4])
        t.rett(x, 2, 7, 1, p[2])
    return t


def selciato_scolo():
    """Il lastricato con lo scolo nel mezzo: la grata di bronzo a sbarre, incassata in una cornice di pietra."""
    p, b = PIETRA, T['bab bronzo']
    t = selciato()
    t.rett(3, 3, 10, 10, p[3])
    t.rett(3, 3, 10, 1, p[4])
    t.rett(4, 4, 8, 8, b[1])
    t.rett(4, 4, 8, 1, b[2])
    t.rett(5, 5, 6, 6, T['bab noce'][0])
    for x in (6, 8):
        t.rett(x, 5, 1, 6, b[2])
        t.punto(x, 5, b[3])
    t.rett(10, 5, 1, 6, b[1])
    return t


def mosaico(fascia=False):
    """Il pavimento di mattonelle blu: quadretti di 4 texel lisci col lucido, la fuga scura e un puntino d'oro ogni mezzo metro.
    Con la fascia, sul lato −Z, il fregio fra due fili d'oro con una rosetta ogni mezzo metro."""
    t = Toppa(16, 16, BLU[0])
    for y in range(0, 16, 4):
        for x in range(0, 16, 4):
            t.rett(x, y, 3, 3, BLU[2])
            t.rett(x, y, 2, 1, BLU[3])
            t.punto(x + 2, y + 2, BLU[1])
    for x, y in ((7, 7), (15, 7), (7, 15), (15, 15)):
        t.punto(x, y, ORO[2])
    if fascia:
        t.rett(0, 0, 16, 7, BLU[1])
        t.rett(0, 7, 16, 1, BLU[0])
        for y in (0, 6):
            t.rett(0, y, 16, 1, ORO[2])
        for cx in (4, 12):
            rosetta(t, cx, 3)
        for cx in (0, 8):
            t.punto(cx, 3, BLU[4])
    return t


def levigata():
    """La pietra levigata: lastre di alabastro di mezzo metro a scacchi di due toni, la fuga sottile e un lucido sull'angolo."""
    a = T['bab alabastro']
    t = Toppa(16, 16, a[1])
    for j in (0, 1):
        for i in (0, 1):
            x, y = 8 * i, 8 * j
            tono = a[3] if (i + j) % 2 == 0 else a[2]
            t.rett(x + 1, y + 1, 7, 7, tono)
            t.rett(x + 2, y + 2, 2, 1, a[4])
            t.punto(x + 2, y + 3, a[4])
    return t


def tavolato():
    """Le assi della taverna e dei negozi: file di 4 texel lungo X, la luce sopra, la fuga sotto, i giunti sfalsati coi chiodi."""
    c, f = T['bab legno'], T['bab ferro']
    t = Toppa(16, 16, c[0])
    for fila, giunto in enumerate((0, 8, 4, 12)):
        y = 4 * fila
        t.rett(0, y, 16, 3, c[1])
        t.rett(0, y, 16, 1, c[2])
        t.rett(giunto, y, 1, 3, c[0])
        t.punto((giunto + 1) % 16, y + 1, f[1])
        t.punto((giunto - 1) % 16, y + 1, f[1])
    return t


def tavole_molo():
    """Le tavole del molo, lungo Z: legno grigio di salsedine, una fessura scura fra le tavole e i giunti coi chiodi di ferro."""
    c, f = T['bab tronco'], T['bab ferro']
    t = Toppa(16, 16, c[0])
    for col, giunto in enumerate((2, 10, 6, 14)):
        x = 4 * col
        t.rett(x, 0, 3, 16, c[2])
        t.rett(x, 0, 1, 16, c[3])
        t.rett(x, giunto, 3, 1, c[0])
        t.punto(x + 1, (giunto - 1) % 16, f[0])
        t.punto(x + 1, (giunto + 1) % 16, f[0])
    return t


def toppe_pavimenti():
    return {
        'selciato': selciato(),
        'selciato_bordo': selciato_bordo(),
        'selciato_consumato': selciato(consumato=True),
        'selciato_scolo': selciato_scolo(),
        'mosaico': mosaico(),
        'mosaico_fascia': mosaico(fascia=True),
        'levigata': levigata(),
        'tavolato': tavolato(),
        'molo': tavole_molo(),
    }


# ---- le toppe della montagna e del verde nuovo (SNZ-382) ------------------------------------------------------
# Come quelle dei pavimenti: le 16 × 16 si ripetono in tondo, e due celle vicine non hanno giunte.

def prato_sopra():
    """Il prato visto dall'alto: la tinta piena, ciuffi di due texel a griglia sfalsata (la punta chiara, il piede scuro) e
    qualche macchia morbida più chiara. Niente puntini a caso."""
    g = T['bab prato']
    t = Toppa(16, 16, g[2])
    for x, y in ((2, 5), (10, 13)):
        avvolto(t, x, y, 4, 3, g[3])
    for j in range(4):
        for i in range(4):
            x, y = 4 * i + 2 * (j % 2), 4 * j + (i * 3) % 2
            t.punto(x % 16, y, g[4])
            t.punto(x % 16, (y + 1) % 16, g[1])
            t.punto((x + 1) % 16, (y + 1) % 16, g[3])
    return t


def prato_lato():
    """Il fianco di una cella di prato: tre righe d'erba con la frangia a denti che scende sulla terra, poi la terra a fasce
    morbide. Si ripete in x."""
    g, c = T['bab prato'], T['terra']
    t = Toppa(16, 16, c[1])
    t.rett(0, 10, 16, 6, c[0])
    t.rett(0, 6, 16, 4, c[2])
    t.rett(0, 0, 16, 3, g[2])
    t.rett(0, 0, 16, 1, g[3])
    for x, lungo in enumerate((2, 3, 1, 2, 4, 2, 1, 3, 2, 1, 3, 4, 2, 1, 2, 3)):
        t.rett(x, 3, 1, lungo, g[1] if lungo > 2 else g[2])
    return t


def zolla():
    """La terra di un'aiuola: la tinta piena, zolle di due texel col lato chiaro, a griglia sfalsata; qualche germoglio."""
    c, g = T['terra'], T['bab prato']
    t = Toppa(16, 16, c[1])
    for j in range(4):
        for i in range(4):
            x, y = 4 * i + 2 * (j % 2), 4 * j + 1
            avvolto(t, x, y, 2, 2, c[0])
            t.punto(x % 16, y, c[2])
    for x, y in ((5, 2), (13, 10)):
        t.punto(x, y, g[3])
        t.punto(x, y + 1, g[1])
    return t


def intonaco():
    """Il soffitto degli interni: intonaco chiaro a lacunari, un riquadro di mezzo metro col filo blu, la cornice d'ombra e
    la borchia d'oro nel mezzo."""
    a = T['bab alabastro']
    t = Toppa(16, 16, a[3])
    for j in (0, 1):
        for i in (0, 1):
            x, y = 8 * i, 8 * j
            t.rett(x, y, 8, 1, a[1])
            t.rett(x, y, 1, 8, a[1])
            t.rett(x + 2, y + 2, 5, 5, BLU[2])
            t.rett(x + 3, y + 3, 3, 3, a[4])
            t.punto(x + 4, y + 4, ORO[2])
    return t


def buio():
    """Il fondo scuro di una finestra o di una loggia: l'ombra della sala, più chiara in alto."""
    return sfumata(32, 32, [BLU[0], T['bab noce'][0], T['bab noce'][1]], 11)


def toppe_montagna():
    voci = {
        'prato': prato_sopra(),
        'prato_lato': prato_lato(),
        'zolla': zolla(),
        'intonaco': intonaco(),
        'buio': buio(),
    }
    for colore, seme in (('gialli', 8201), ('bianchi', 8202), ('rossi', 8203), ('lilla', 8204)):
        fiori = T['bab fiori ' + colore]
        voci['cespuglio_' + colore] = foglie(32, 32, T['bab foglia'], fiori, 7, seme)
        voci['fiori_' + colore] = sfumata(16, 16, fiori, 4)
    return voci


def toppe():
    p = PIETRA
    return {
        'blocchi': conci(64, 80, 5701),
        'lastre': lastre(64, 32),
        'pietra': sfumata(64, 32, p[2:6], 8),
        'cornice': sfumata(64, 16, [p[2], p[3], p[4], p[5]], 4),
        'blu': smalto(64, 64),
        'fascia': fascia(),
        'oro': oro(),
        'legno': sfumata(64, 48, T['bab legno'], 16),
        'tenda': tenda(False),
        'righe': tenda(True),
        'rame': sfumata(16, 16, T['bab bronzo'], 4),
        'braci': sfumata(16, 16, T['brace'], 4),
        'terracotta': sfumata(32, 32, T['bab terracotta'], 8),
        'vaso': vaso(),
        'terra': sfumata(16, 16, T['terra'], 4),
        'foglie': foglie(48, 48, T['bab foglia']),
        'edera': foglie(32, 48, T['bab edera']),
        'edera_fiori': foglie(32, 48, T['bab edera'], T['bab fiori'], 8, 5715),
        'cespuglio': foglie(48, 32, T['bab foglia'], T['bab fiori'], 7, 5716),
        'fiori': sfumata(16, 16, T['bab fiori'], 4),
        'tronco': tronco_palma(),
        'datteri': sfumata(16, 16, [T['bab terracotta'][0], T['bab terracotta'][1], ORO[0], ORO[1]], 4),
        'fondo': sfumata(32, 16, T['fondale'][:3], 6),
        'schiuma': sfumata(16, 16, T['bab acqua'][3:], 6),
        # gli arredi (SNZ-373)
        'assi': assi_noce(64, 48, 7301),
        'noce': venatura(32, 48, T['bab noce']),
        'ottone': venatura(32, 32, T['bab bronzo']),
        'botte': doghe(32, 32),
        'libri': libri(64, 16, 7302),
        'tappeto': tappeto(48, 32, T['bab tenda'], BLU),
        'tappeto_blu': tappeto(48, 16, BLU[1:], T['bab tenda']),
        'stoffa': sfumata(16, 16, T['bab tenda'], 4),
        'stoffa_blu': sfumata(16, 16, BLU[1:5], 4),
        'pagine': sfumata(16, 16, T['bab carta'], 5),
        'scritta': scritta(),
        'cera': sfumata(16, 16, T['bab cera'], 5),
        'ferro': sfumata(16, 16, T['bab ferro'], 4),
        'paglia': venatura(16, 32, T['bab paglia']),
        'corda': corda(),
        'rete': rete(),
        'ametista': ametista(),
        'pesce': pesce(),
        'vetro': sfumata(32, 16, T['bab acqua'][3:6], 5),
    }


class Atlante(PezzoConca):
    """La texture di tutti: la più piccola, a passi di 16, in cui le toppe stanno; poi l'acqua e la fiamma.

    Le toppe dei pavimenti (SNZ-376) vengono dopo: le toppe di prima restano dove le mette la tela più piccola per loro, e se le
    nuove non ci stanno la tela si allarga verso destra (i lati sono al più 256). Così i pezzi di prima non cambiano le UV, solo
    la misura della tela."""

    def __init__(self):
        tutte = toppe()

        def metti(voci):
            for voce, t in sorted(voci.items(), key=lambda v: (-v[1].w * v[1].h, v[0])):
                self.toppa(voce, t)

        for w, h in sorted(((16 * a, 16 * b) for a in range(1, 17) for b in range(1, 17)), key=lambda v: (v[0] * v[1], max(v))):
            super().__init__(ATLANTE, w, h)
            try:
                metti(tutte)
                break
            except ValueError:
                continue
        # Ogni giro di toppe nuove (i pavimenti di SNZ-376, poi la montagna e il verde di SNZ-382) lascia le altre dov'erano.
        for nuove in (toppe_pavimenti(), toppe_montagna()):
            posti = dict(self.toppe)
            for larga in range(w, 256 + 1, 16):
                super().__init__(ATLANTE, larga, h)
                _, tela, occupati = self.immagini[0]
                for voce, (_, x, y, tw, th) in posti.items():
                    occupati.append((x, y, tw, th))
                    for j in range(th):
                        tela.p[y + j][x:x + tw] = tutte[voce].p[j]
                    self.toppe[voce] = (0, x, y, tw, th)
                try:
                    metti(nuove)
                    break
                except ValueError:
                    continue
            else:
                raise ValueError('le toppe nuove non stanno in 256 texel')
            w = larga
            tutte.update(nuove)
        # La scrittura sottile della bacheca (SNZ-369) viene dopo tutte, nel primo posto libero: le altre toppe non si spostano.
        self.toppa('fogli', fogli())
        self.toppa('acqua', acqua(), self.immagine(ACQUA, 64, 64))
        toni = T['fiamma']
        t = Toppa(16, 16, toni[1])
        for a in range(16):
            for b in range(16):
                t.punto(a, b, toni[(0, 1, 1, 2, 2, 3, 2, 3, 1, 1, 2, 2, 1, 0, 1, 0)[(b + (a * 5 % 3)) % 16]])
        self.toppa('fiamma', t, self.immagine(FUOCO, 16, 16))


ATLAS = Atlante()


class Pezzo(PezzoConca):
    """Un pezzo sull'atlante comune. `acqua` e `fuoco` aggiungono la seconda texture."""

    def __init__(self, nome, acqua=False, fuoco=False):
        super().__init__(nome, ATLAS.largo, ATLAS.alto)
        self.immagini = [ATLAS.immagini[0]]
        posti = {voce: posto for voce, posto in ATLAS.toppe.items() if posto[0] == 0}
        for voce, quale, serve in (('acqua', 1, acqua), ('fiamma', 2, fuoco)):
            if serve:
                self.immagini.append(ATLAS.immagini[quale])
                posti[voce] = (len(self.immagini) - 1, *ATLAS.toppe[voce][1:])
        self.toppe = posti
        self.ferma = []

    def sc(self, nome, x, y, z, w, h, d, materiali, gradi=(0, 0, 0), perno=None):
        self.cubo(nome, (x, y, z), (x + w, y + h, z + d), materiali, gradi, perno)

    def vuote(self, *lati):
        for lato in lati:
            self.cubi[-1]['faces'][lato] = dict(NIENTE)

    def muro(self, nome, x, y, z, w, h, d, sopra='lastre', toppa='blocchi'):
        """Un blocco di pietre a corsi: le facce in piedi prendono i corsi contando dalla cima del blocco, così i corsi di due
        pezzi con la cima alla stessa quota combaciano."""
        larga, alta = self.toppe[toppa][3], self.toppe[toppa][4]
        materiali = {lato: (toppa, self.r.randint(0, larga - (w if lato in ('north', 'south') else d)), max(0, alta - h))
                     for lato in LATI[:4]}
        materiali.update({'up': sopra, 'down': sopra})
        self.sc(nome, x, y, z, w, h, d, materiali)

    def uv(self, toppa, u, v, w, h):
        immagine, x, y, _, _ = self.toppe[toppa]
        return {'texture': immagine, 'uv': [x + u, y + v, x + u + w, y + v + h]}


def toppa_fascia(m):
    """Le righe della fascia con le rosette (4-11), per le facce alte 8."""
    return ('fascia', m.r.choice((0, 8, 16, 24, 32, 40, 48)), 4)


CORNICE = {'lati': 'cornice', 'up': 'lastre', 'down': 'pietra'}


# ---- muri, terrazze, merli ------------------------------------------------------------------------------------

def muro():
    """Una cella di muro alta 3 m, una quota: pietre squadrate a corsi di mezzo metro. Ferma come una colonna di celle."""
    m = Pezzo('amb_bab_muro')
    m.muro('muro', -8, 0, -8, 16, 48, 16)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -8, 8, 48, 8)]
    return m


def muro_fascia():
    """La stessa cella col davanti (−Z) decorato: la fascia di mattonelle blu con le rosette d'oro a 2,1-2,6 m e la cornice
    chiara che sporge di un voxel in cima."""
    m = Pezzo('amb_bab_muro_fascia')
    m.muro('anima', -8, 0, -7, 16, 46, 15)
    m.muro('pelle_sotto', -8, 0, -8, 16, 34, 1)
    m.sc('fascia', -8, 34, -8, 16, 8, 1, {'lati': toppa_fascia(m), 'up': 'blu', 'down': 'blu'})
    m.muro('pelle_sopra', -8, 42, -8, 16, 4, 1)
    m.sc('cornice', -8, 46, -9, 16, 2, 17, CORNICE)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -9, 8, 48, 8)]
    return m


def muro_basso():
    """Un metro di muro: il ciglio fra due quote vicine, o il riempimento sotto una terrazza."""
    m = Pezzo('amb_bab_muro_basso')
    m.muro('muro', -8, 0, -8, 16, 16, 16)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -8, 8, 16, 8)]
    return m


def terrazza():
    """Una cella di pavimento di terrazza: il lastricato sopra, pietre ai lati. Si cammina sopra, come sul terreno."""
    m = Pezzo('amb_bab_terrazza')
    m.muro('terrazza', -8, 0, -8, 16, 16, 16)
    m.cubi[-1]['faces']['up'] = m.uv('lastre', 0, 0, 16, 16)
    m.pulisci(fondo=0)
    return m


def terrazza_bordo(nome, ovest):
    """Il bordo della terrazza verso il vuoto, a −Z (e a −X, per l'angolo): sotto il lastricato la fascia blu con le rosette
    e la cornice che sporge di un voxel."""
    m = Pezzo(nome)
    x0 = -7 if ovest else -8
    m.muro('anima', x0, 0, -7, 8 - x0, 16, 15)
    m.cubi[-1]['faces']['up'] = m.uv('lastre', 0, 0, 8 - x0, 15)
    m.muro('pelle_sud', x0, 0, -8, 8 - x0, 6, 1)
    m.sc('fascia_sud', x0, 6, -8, 8 - x0, 8, 1, {'lati': toppa_fascia(m), 'up': 'blu', 'down': 'blu'})
    m.sc('cornice_sud', -8, 14, -9, 16, 2, 2, CORNICE)
    if ovest:
        m.muro('pelle_ovest', -8, 0, -7, 1, 6, 15)
        m.sc('fascia_ovest', -8, 6, -7, 1, 8, 15, {'lati': toppa_fascia(m), 'up': 'blu', 'down': 'blu'})
        m.sc('cornice_ovest', -9, 14, -7, 2, 2, 15, CORNICE)
        m.sc('cornice_spigolo', -9, 14, -9, 1, 2, 2, CORNICE)
    m.pulisci(fondo=0)
    return m


def terrazza_bordo_dritto():
    return terrazza_bordo('amb_bab_terrazza_bordo', False)


def terrazza_bordo_angolo():
    return terrazza_bordo('amb_bab_terrazza_angolo', True)


def merli():
    """I merli a gradini sulla cima di un muro o di una terrazza: un merlo per cella, sul mezzo, con lo zoccolo continuo."""
    m = Pezzo('amb_bab_merli')
    m.sc('zoccolo', -8, 0, -3, 16, 4, 6, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    for i, (x, w) in enumerate(((-6, 12), (-4, 8), (-2, 4))):
        m.muro(f'gradino_{i + 1}', x, 4 + 4 * i, -3, w, 4, 6, sopra='pietra')
    m.sc('borchia', -1, 9, -4, 2, 2, 1, 'oro')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -3, 8, 16, 3)]
    return m


# ---- gradini e parapetti --------------------------------------------------------------------------------------

ALZATE, ALZATA, PEDATA = 4, 4, 8       # un metro in due: 26,6°, come la scalinata della città grande


def gradini():
    """Gradini larghi 3 m che salgono di 1 m in 2 verso −Z: 4 alzate di 4 voxel, pedate di 8. Tre in fila, ognuno 1 m più su,
    fanno una quota. La collisione è la rampa."""
    m = Pezzo('amb_bab_gradini')
    for k in range(ALZATE):
        z1 = 24 - PEDATA * k
        alto = ALZATA * (k + 1)
        m.sc(f'gradino_{k + 1}', -8, 0, z1 - PEDATA, 48, alto, PEDATA,
             {'north': ('cornice', 0, 16 - alto), 'south': ('cornice', 0, 16 - alto), 'up': 'lastre', 'down': 'lastre',
              'west': ('blocchi', z1 - PEDATA + 8, 80 - alto), 'east': ('blocchi', 24 - z1, 80 - alto)})
    m.pulisci(fondo=0)
    m.rampa = (-8, 0, -8, 40, 16, 24)
    return m


def gradini_fianco():
    """Il fianco dei gradini: un muretto spesso mezzo metro sul mezzo della sua cella, che supera di 10 voxel ogni gradino,
    con la cimasa di mattonelle blu. Si posa accanto ai gradini, alla stessa quota e con la stessa origine in z."""
    m = Pezzo('amb_bab_gradini_fianco')
    for k in range(ALZATE):
        z1 = 24 - PEDATA * k
        alto = ALZATA * (k + 1) + 10
        m.muro(f'muro_{k + 1}', -4, 0, z1 - PEDATA, 8, alto, PEDATA)
        m.sc(f'cimasa_{k + 1}', -5, alto, z1 - PEDATA, 10, 2, PEDATA, 'blu')
        m.ferma.append((-4, 0, z1 - PEDATA, 4, alto + 2, z1))
    m.pulisci(fondo=0)
    return m


def parapetto():
    """Un metro di parapetto lungo X, alto 1 m e spesso 6 voxel, sul mezzo della cella: pietre, la fascia blu con le rosette
    dai due lati e la cimasa chiara. Ferma chi cammina, non la camera."""
    m = Pezzo('amb_bab_parapetto')
    m.muro('pietre', -8, 0, -3, 16, 9, 6, sopra='pietra')
    m.sc('fascia', -8, 9, -3, 16, 5, 6, {'lati': ('fascia', 8, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('cimasa', -8, 14, -4, 16, 2, 8, 'cornice')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -4, 8, 16, 4)]
    return m


def parapetto_angolo():
    """L'angolo: un pilastrino col pomo d'oro nel mezzo della cella, un tratto da −X e uno da +Z. Girato, fa gli altri."""
    m = Pezzo('amb_bab_parapetto_angolo')
    m.muro('pilastrino', -4, 0, -4, 8, 16, 8, sopra='pietra')
    m.sc('cappello', -5, 16, -5, 10, 2, 10, 'cornice')
    m.sc('pomo', -2, 18, -2, 4, 2, 4, 'oro')
    m.muro('pietre_ovest', -8, 0, -3, 4, 9, 6, sopra='pietra')
    m.sc('fascia_ovest', -8, 9, -3, 4, 5, 6, {'lati': ('fascia', 8, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('cimasa_ovest', -8, 14, -4, 4, 2, 8, 'cornice')
    m.muro('pietre_sud', -3, 0, 4, 6, 9, 4, sopra='pietra')
    m.sc('fascia_sud', -3, 9, 4, 6, 5, 4, {'lati': ('fascia', 8, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('cimasa_sud', -4, 14, 4, 8, 2, 4, 'cornice')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -4, 4, 20, 4), (-4, 0, 4, 4, 16, 8)]
    return m


# ---- colonna e portali ----------------------------------------------------------------------------------------

def colonna():
    """Una colonna alta 3 m: base a due gradini, fusto di pietra con due anelli di mattonelle blu, collarino d'oro, capitello
    con la fascia di rosette e la lastra che regge la trave."""
    m = Pezzo('amb_bab_colonna')
    m.sc('base_1', -6, 0, -6, 12, 2, 12, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.sc('base_2', -5, 2, -5, 10, 2, 10, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.muro('fusto', -4, 4, -4, 8, 34, 8, sopra='pietra')
    for i, y in enumerate((12, 28)):
        m.sc(f'anello_{i + 1}', -4.5, y, -4.5, 9, 3, 9, 'blu')
    m.sc('collarino', -5, 38, -5, 10, 2, 10, 'oro')
    m.sc('capitello', -6, 40, -6, 12, 5, 12, {'lati': ('fascia', 16, 5), 'up': 'pietra', 'down': 'pietra'})
    m.sc('abaco', -8, 45, -8, 16, 3, 16, CORNICE)
    m.pulisci(fondo=0)
    m.ferma = [(-6, 0, -6, 6, 48, 6)]
    return m


def riquadro(m, nome, x, y, w, h):
    """Un riquadro di mattonelle davanti al muro, z da −7 a −6, col bordo d'oro nello stesso piano."""
    m.sc(nome, x, y, -7, w, h, 1, 'blu')
    m.sc(f'{nome}_oro_sotto', x - 1, y - 1, -7, w + 2, 1, 1, 'oro')
    m.sc(f'{nome}_oro_sopra', x - 1, y + h, -7, w + 2, 1, 1, 'oro')
    m.sc(f'{nome}_oro_ovest', x - 1, y, -7, 1, h, 1, 'oro')
    m.sc(f'{nome}_oro_est', x + w, y, -7, 1, h, 1, 'oro')


def simbolo_alato(m, cx, y):
    """Il disco alato d'oro, ispirato e non copiato: il disco con la borchia, tre file di penne per ala che si accorciano
    scendendo e la coda a ventaglio. Davanti al riquadro, da z −8 a −7. `cx` è il mezzo, `y` la base della coda."""
    m.sc('disco', cx - 3, y + 4, -8, 6, 8, 1, 'oro')
    m.sc('borchia_disco', cx - 1, y + 12, -8, 2, 2, 1, 'oro')
    for i, (lungo, alto) in enumerate(((10, 9), (8, 7), (6, 5))):
        m.sc(f'ala_ovest_{i + 1}', cx - 3 - lungo, y + alto, -8, lungo, 2, 1, 'oro')
        m.sc(f'ala_est_{i + 1}', cx + 3, y + alto, -8, lungo, 2, 1, 'oro')
    m.sc('coda', cx - 2, y, -8, 4, 4, 1, 'oro')
    m.sc('coda_ovest', cx - 4, y, -8, 2, 2, 1, 'oro')
    m.sc('coda_est', cx + 2, y, -8, 2, 2, 1, 'oro')


def merlatura(m, x0, celle, y):
    for c in range(celle):
        xc = x0 + 16 * c + 8
        for i, w in enumerate((12, 8, 4)):
            m.muro(f'merlo_{c + 1}_{i + 1}', xc - w // 2, y + 4 * i, -3, w, 4, 6, sopra='pietra')


def portale():
    """Il portale grande, il muro a +Z: 4 celle per 5,5 m, il vano di 2 × 3 m nel mezzo. Due piloni coi riquadri di
    mattonelle blu e le rosette d'oro, l'architrave col riquadro e il disco alato, la cornice e i merli a gradini.
    L'origine è nella prima cella, verso +X. Il vano è aperto: dietro ci va l'interno."""
    m = Pezzo('amb_bab_portale')
    for lato, x in (('ovest', -8), ('est', 40)):
        m.muro(f'pilone_{lato}', x, 0, -6, 16, 72, 14)
        m.muro(f'zoccolo_{lato}', x - 1 if lato == 'ovest' else x, 0, -8, 17, 8, 2, sopra='pietra')
        riquadro(m, f'riquadro_{lato}', x + 3, 10, 10, 56)
        for i, y in enumerate((16, 27, 38, 49, 60)):
            m.sc(f'rosetta_{lato}_{i + 1}', x + 7, y, -8, 2, 2, 1, 'oro')
    m.muro('architrave', 8, 48, -6, 32, 24, 14)
    m.sc('soglia_oro', 8, 46, -7, 32, 2, 1, 'oro')
    riquadro(m, 'riquadro_alto', 10, 51, 28, 18)
    simbolo_alato(m, 24, 53)
    m.sc('cornice_ovest', -9, 72, -9, 33, 4, 17, CORNICE)
    m.sc('cornice_est', 24, 72, -9, 33, 4, 17, CORNICE)
    merlatura(m, -8, 4, 76)
    m.pulisci(fondo=0)
    m.ferma = [(-9, 0, -9, 8, 88, 8), (40, 0, -9, 57, 88, 8), (8, 46, -9, 40, 88, 8)]
    return m


def porta():
    """La porta di una bottega, il muro a +Z: 3 celle per 3,75 m, il vano di 1,5 × 2,5 m nel mezzo. Stipiti di pietra con
    lo spigolo di mattonelle, l'architrave con la fascia di rosette fra due fili d'oro e la cornice che sporge. L'origine è
    nella prima cella."""
    m = Pezzo('amb_bab_porta')
    m.muro('stipite_ovest', -8, 0, -6, 12, 56, 14)
    m.muro('stipite_est', 28, 0, -6, 12, 56, 14)
    m.muro('architrave', 4, 40, -6, 24, 16, 14)
    m.sc('fascia', -2, 44, -7, 36, 8, 1, {'lati': toppa_fascia(m), 'up': 'blu', 'down': 'blu'})
    m.sc('filo_sotto', -3, 43, -8, 38, 1, 2, 'oro')
    m.sc('filo_sopra', -3, 52, -8, 38, 1, 2, 'oro')
    for lato, x in (('ovest', 0), ('est', 28)):
        m.sc(f'spigolo_{lato}', x, 0, -7, 4, 40, 1, 'blu')
    m.sc('cornice', -9, 56, -9, 50, 4, 17, CORNICE)
    m.pulisci(fondo=0)
    m.ferma = [(-9, 0, -9, 4, 60, 8), (28, 0, -9, 41, 60, 8), (4, 40, -9, 28, 60, 8)]
    return m


# ---- il ponte ad arco -----------------------------------------------------------------------------------------

def ponte():
    """Il ponte ad arco: 5 m lungo X (l'origine nella prima cella), largo 2, il piano a 3 m, una quota sopra il ruscello.
    Due spalle di un metro, l'arco di 3 m a scalini di 4 voxel (2,1 m sotto la chiave), la fascia blu sul bordo del piano e
    i parapetti con la cimasa. Sotto l'arco si passa."""
    m = Pezzo('amb_bab_ponte')
    for lato, x in (('ovest', -8), ('est', 56)):
        m.muro(f'spalla_{lato}', x, 0, -8, 16, 40, 32, sopra='pietra')
    for i, x in enumerate(range(8, 56, 4)):
        sotto = math.ceil(8 + math.sqrt(26 ** 2 - (x + 2 - 32) ** 2))
        m.muro(f'arco_{i + 1}', x, sotto, -8, 4, 40 - sotto, 32, sopra='lastre')
    for c in range(5):
        x = -8 + 16 * c
        m.sc(f'piano_{c + 1}', x, 40, -8, 16, 8, 32, {'north': toppa_fascia(m), 'south': toppa_fascia(m), 'east': 'blu', 'west': 'blu',
                                                      'up': ('lastre', 0, 0), 'down': 'lastre'})
        for lato, z in (('nord', -8), ('sud', 21)):
            m.muro(f'parapetto_{lato}_{c + 1}', x, 48, z, 16, 10, 3, sopra='pietra')
            m.sc(f'cimasa_{lato}_{c + 1}', x, 58, z - 1, 16, 2, 5, 'cornice')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -8, 8, 48, 24), (56, 0, -8, 72, 48, 24), (8, 34, -8, 56, 48, 24), (-8, 48, -9, 72, 60, -4), (-8, 48, 20, 72, 60, 25)]
    return m


# ---- tende, bracieri, vasi ------------------------------------------------------------------------------------

def tenda_bottega(nome, toppa):
    """La tenda di una bottega, il muro a +Z: 3 celle di larghezza, sporge 2 m. Il telo scende a gradini da 2,75 m contro il
    muro a 2,25 m davanti, con la balza; due pali di legno davanti e due dietro, sotto il listello, perché nel mercato sta
    anche da sola, senza muro (SNZ-396). Origine nella prima cella. Ferma solo coi pali, e mai la camera."""
    m = Pezzo(nome)
    m.sc('listello', -8, 44, 6, 48, 2, 2, 'legno')
    for i in range(4):
        z1 = 8 - 8 * i
        m.sc(f'telo_{i + 1}', -8, 42 - 2 * i, z1 - 8, 48, 2, 8, toppa)
    m.sc('balza', -8, 32, -25, 48, 4, 1, toppa)
    for lato, x in (('ovest', -7), ('est', 37)):
        m.sc(f'palo_{lato}', x, 0, -23, 2, 36, 2, 'legno')
        m.sc(f'pomo_{lato}', x - 0.5, 36, -23.5, 3, 2, 3, 'oro')
        m.sc(f'palo_{lato}_dietro', x, 0, 6, 2, 42, 2, 'legno')
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -23, -5, 36, -21), (37, 0, -23, 39, 36, -21), (-7, 0, 6, -5, 42, 8), (37, 0, 6, 39, 42, 8)]
    return m


def tenda_rossa():
    return tenda_bottega('amb_bab_tenda', 'tenda')


def tenda_righe():
    return tenda_bottega('amb_bab_tenda_righe', 'righe')


def fiamme(m, y, cx=0, cz=0):
    """La fiamma a blocchi delle torce (fuoco() di genera_ambienti.py): ogni blocco ha le sue colonne di texel, che
    materiali/fiamma.tres riconosce."""
    for x, b, k, w, alto, u in ((-2, 0, -2, 4, 4, 0), (-1, 3, -1, 2, 4, 5), (-0.5, 6, -0.5, 1, 3, 8),
                                (-2.5, 1, -0.5, 2, 5, 10), (0.5, 1, -2.5, 2, 4, 13)):
        quante = sum(c['name'].startswith('fiamma_') for c in m.cubi)
        m.cubo(f'fiamma_{quante + 1}', (cx + x, y + b, cz + k), (cx + x + w, y + b + alto, cz + k + w), ('fiamma', u, 0))


def braciere():
    """Il braciere su un pilastrino: zoccolo, pilastro con l'anello blu, la coppa di bronzo piena di braci e la fiamma da
    1,19 m. La luce sta in pezzi.json."""
    m = Pezzo('amb_bab_braciere', fuoco=True)
    m.sc('zoccolo', -5, 0, -5, 10, 2, 10, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.muro('pilastro', -3, 2, -3, 6, 8, 6, sopra='pietra')
    m.sc('anello', -3.5, 10, -3.5, 7, 2, 7, 'blu')
    m.sc('collo', -2, 12, -2, 4, 2, 4, 'rame')
    m.sc('coppa', -4, 14, -4, 8, 2, 8, 'rame')
    m.sc('orlo', -6, 16, -6, 12, 3, 12, {'lati': 'rame', 'up': 'braci', 'down': 'rame'})
    fiamme(m, 19)
    m.pulisci(fondo=0)
    m.ferma = [(-5, 0, -5, 5, 19, 5)]
    m.piede = 19
    return m


def braciere_grande():
    """Il braciere grande, come quelli ai lati di un portale: un dado di pietra con la fascia di rosette, la vasca di bronzo
    larga una cella e tre fiamme."""
    m = Pezzo('amb_bab_braciere_grande', fuoco=True)
    m.muro('dado', -7, 0, -7, 14, 10, 14, sopra='pietra')
    m.sc('fascia', -7.5, 3, -7.5, 15, 5, 15, {'lati': ('fascia', 8, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('lastra', -8, 10, -8, 16, 2, 16, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.sc('vasca', -6, 12, -6, 12, 2, 12, 'rame')
    m.sc('orlo', -8, 14, -8, 16, 3, 16, {'lati': 'rame', 'up': 'braci', 'down': 'rame'})
    for cx, cz in ((-3, -2), (3, -1), (0, 3)):
        fiamme(m, 17, cx, cz)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -8, 8, 17, 8)]
    m.piede = 17
    return m


def anfora():
    """L'anfora di terracotta alta 1,25 m, con la fascia blu e i punti d'oro: piede, pancia a gradini, collo, bocca e anse."""
    m = Pezzo('amb_bab_anfora')
    for i, (lato, y, alto) in enumerate(((4, 0, 2), (8, 2, 3), (10, 5, 4), (9, 9, 2))):
        m.sc(f'pancia_{i + 1}', -lato / 2, y, -lato / 2, lato, alto, lato, 'terracotta')
    m.sc('fascia', -4.5, 11, -4.5, 9, 3, 9, ('vaso', 0, 6))
    m.sc('spalla', -3.5, 14, -3.5, 7, 1, 7, 'terracotta')
    m.sc('collo', -2, 15, -2, 4, 4, 4, 'terracotta')
    m.sc('bocca', -3, 19, -3, 6, 1, 6, 'terracotta')
    for lato, x in (('ovest', -4), ('est', 3)):
        m.sc(f'ansa_{lato}', x, 15, -0.5, 1, 4, 1, 'terracotta')
    m.pulisci(fondo=0)
    m.ferma = [(-5, 0, -5, 5, 15, 5)]
    return m


def vasi():
    """Tre vasi bassi di terracotta, uno con la fascia blu, raccolti in una cella."""
    m = Pezzo('amb_bab_vasi')
    for i, (x, z, lato, alto, fascia_blu) in enumerate(((-6, -5, 6, 7, True), (1, -3, 5, 5, False), (-3, 2, 5, 9, False))):
        m.sc(f'vaso_{i + 1}', x, 0, z, lato, alto, lato, {'lati': ('vaso', 0, 3) if fascia_blu else 'terracotta', 'up': 'terra', 'down': 'terracotta'})
        m.sc(f'bocca_{i + 1}', x + 0.5, alto, z + 0.5, lato - 1, 1, lato - 1, {'lati': 'terracotta', 'up': 'terra', 'down': 'terracotta'})
    m.pulisci(fondo=0)
    m.ferma = [(-6, 0, -5, 6, 9, 7)]
    return m


def vaso_fiori():
    """Il vaso largo di terracotta con la fascia blu e un cespuglio di fiori rosa sopra."""
    m = Pezzo('amb_bab_vaso_fiori')
    m.sc('vaso', -5, 0, -5, 10, 7, 10, {'lati': ('vaso', 0, 4), 'up': 'terra', 'down': 'terracotta'})
    m.sc('orlo', -6, 7, -6, 12, 2, 12, {'lati': 'terracotta', 'up': 'terra', 'down': 'terracotta'})
    cespo(m, 9, 9, 8, 5713)
    m.pulisci(fondo=0)
    m.ferma = [(-6, 0, -6, 6, 9, 6)]
    return m


# ---- il verde -------------------------------------------------------------------------------------------------

def mezzo(v):
    return round(v * 2) / 2


def fronda(m, nome, p, gradi, tratti, toppa='foglie'):
    """Una fronda: tratti di foglia in fila, ognuno lungo `lungo` verso +Z, girato di `gradi` attorno a Y e piegato di
    `piega` (in giù se positivo). Ogni tratto comincia dove finisce quello prima."""
    x, y, z = p
    th = math.radians(gradi)
    for i, (lungo, piega, w) in enumerate(tratti):
        x, y, z = mezzo(x), mezzo(y), mezzo(z)
        m.cubo(f'{nome}_{i + 1}', (x - w / 2, y - 0.5, z), (x + w / 2, y + 0.5, z + lungo), toppa, (piega, gradi, 0), [x, y, z])
        f = math.radians(piega)
        x += lungo * math.cos(f) * math.sin(th)
        y -= lungo * math.sin(f)
        z += lungo * math.cos(f) * math.cos(th)


def palma(nome, segmenti, piega, fronde, seme, lungo=1.0):
    """Una palma: il tronco ad anelli che si piega piano verso +X, la chioma di fronde che si alzano e ricadono, i datteri
    sotto la chioma. `segmenti` tratti di tronco alti 8 voxel."""
    m = Pezzo(nome)
    r = random.Random(seme)
    x = 0.0
    m.sc('piede', -3, 0, -3, 6, 2, 6, 'tronco')
    y = 2
    for k in range(segmenti):
        lato = 4 if k < segmenti * 2 // 3 else 3
        m.sc(f'tronco_{k + 1}', mezzo(x) - lato / 2, y, -lato / 2, lato, 8, lato,
             {'lati': ('tronco', 0, 8 * (k % 7)), 'up': 'tronco', 'down': 'tronco'})
        y += 8
        x += piega * (k + 1) / segmenti / segmenti * 2
    cx = mezzo(x)
    m.sc('cuore', cx - 2.5, y - 1, -2.5, 5, 3, 5, 'foglie', (0, 45, 0), [cx, y, 0])
    for i in range(fronde):
        gradi = 360 * i / fronde + r.randint(-12, 12)
        a, b, c = (round(v * lungo) for v in (r.randint(8, 10), r.randint(8, 10), r.randint(6, 8)))
        fronda(m, f'fronda_{i + 1}', (cx, y + 1, 0), gradi, ((a, -25, 5), (b, 20, 4), (c, 55, 3)))
    for i in range(3):
        fronda(m, f'germoglio_{i + 1}', (cx, y + 1, 0), 120 * i + 40, ((5, -60, 3), (4, -20, 2)))
    for i, (dx, dz) in enumerate(((-2, -3), (1.5, -2), (-0.5, 1.5))):
        m.sc(f'datteri_{i + 1}', cx + dx - 1, y - 5, dz - 1, 2, 4, 2, 'datteri', (0, 25 + 20 * i, 0), [cx + dx, y - 5, dz])
    m.ferma = [(-3, 0, -3, 3, 32, 3)]
    return m


def palma_media():
    """La palma, 4,6 m."""
    return palma('amb_bab_palma', 7, 4, 9, 5801)


def palma_alta():
    """La palma alta, 6,8 m, più piegata e con la chioma più larga."""
    return palma('amb_bab_palma_alta', 11, 9, 11, 5802, 1.2)


def palma_bassa():
    """La palma nana: un ciuffo di fronde lunghe che escono da un ceppo basso."""
    m = Pezzo('amb_bab_palma_bassa')
    r = random.Random(5803)
    m.sc('ceppo', -3, 0, -3, 6, 6, 6, {'lati': ('tronco', 0, 0), 'up': 'foglie', 'down': 'tronco'})
    for i in range(10):
        gradi = 36 * i + r.randint(-10, 10)
        fronda(m, f'fronda_{i + 1}', (0, 6, 0), gradi, ((r.randint(7, 9), -55, 4), (r.randint(6, 8), -15, 4), (r.randint(5, 7), 35, 3)))
    m.ferma = [(-3, 0, -3, 3, 6, 3)]
    return m


def felce(nome, fronde, scala, seme):
    """Una felce: fronde strette che salgono dal centro e si piegano in fuori."""
    m = Pezzo(nome)
    r = random.Random(seme)
    m.sc('cuore', -2, 0, -2, 4, 2, 4, 'foglie')
    for i in range(fronde):
        gradi = 360 * i / fronde + r.randint(-15, 15)
        a, b, c = (max(2, round(v * scala)) for v in (r.randint(4, 5), r.randint(4, 5), r.randint(3, 4)))
        fronda(m, f'fronda_{i + 1}', (0, 1.5, 0), gradi, ((a, -55, 3), (b, -15, 3), (c, 35, 2)))
    return m


def felce_piccola():
    return felce('amb_bab_felce', 7, 1.0, 5811)


def felce_grande():
    return felce('amb_bab_felce_grande', 9, 1.7, 5812)


def cespo(m, larga, y, alto, seme, toppa='cespuglio', fiori=True, fiore='fiori'):
    """Un cespo di masse di foglie girate di qualche grado, coi fiori rosa a cubetti sopra."""
    r = random.Random(seme)
    masse = [(0, 0, larga, alto)] + [(r.choice((-1, 1)) * r.randint(2, max(2, larga // 3)), r.choice((-1, 1)) * r.randint(2, max(2, larga // 3)),
                                     max(3, larga - r.randint(3, 5)), max(3, alto - r.randint(1, 3))) for _ in range(3)]
    for i, (dx, dz, w, h) in enumerate(masse):
        m.sc(f'massa_{i + 1}', dx - w / 2, y, dz - w / 2, w, h, w, toppa, (0, 7 + 23 * i, 0), [dx, y, dz])
    if fiori:
        for i in range(max(4, larga // 2)):
            a = math.radians(r.randint(0, 359))
            d = r.uniform(0.15, 0.4) * larga
            fx, fz = mezzo(d * math.cos(a)), mezzo(d * math.sin(a))
            fy = y + alto - r.randint(0, 2)
            m.sc(f'fiore_{i + 1}', fx - 1, fy, fz - 1, 2, 2, 2, fiore, (0, r.randint(5, 80), 0), [fx, fy, fz])


def cespuglio(nome, larga, alto, seme, fiori=True):
    m = Pezzo(nome)
    cespo(m, larga, 0, alto, seme, 'cespuglio' if fiori else 'foglie', fiori)
    return m


def cespuglio_fiori():
    """Un cespuglio fiorito alto 0,9 m, largo quasi una cella."""
    return cespuglio('amb_bab_cespuglio_fiori', 14, 14, 5821)


def cespuglio_fiori_basso():
    """Il cespuglio fiorito basso, 0,6 m: per i bordi delle terrazze e i piedi dei muri."""
    return cespuglio('amb_bab_cespuglio_fiori_basso', 10, 8, 5822)


def cespuglio_verde():
    """Un cespuglio senza fiori, alto 0,75 m: in mezzo ai fioriti perché il verde non sia tutto uguale."""
    return cespuglio('amb_bab_cespuglio_verde', 13, 12, 5823, False)


def rampicante(nome, larga, lunghi, seme, toppa='edera'):
    """Un rampicante che pende da un muro alto 3 m, il muro a +Z: la massa sul ciglio e i tralci che scendono, ognuno
    lungo quanto dice `lunghi` (in voxel), con le foglie a ciuffi. Sporge di 4,5 voxel. Solo aspetto."""
    m = Pezzo(nome)
    r = random.Random(seme)
    m.sc('ciglio', -8, 44, 3.5, larga, 5, 4, toppa)
    x = -7
    for i, lungo in enumerate(lunghi):
        w = r.choice((2, 3, 3))
        if x + w > larga - 8:
            break
        z = 5.5 if i % 2 else 6
        m.sc(f'tralcio_{i + 1}', x, 44 - lungo, z, w, lungo, 1, toppa, (0, 0, r.choice((-3, 2, 4))), [x + w / 2, 44, z])
        for j in range(lungo // 7):
            fy = 44 - 4 - 7 * j - r.randint(0, 3)
            m.sc(f'foglie_{i + 1}_{j + 1}', x - 1, fy, z - 1, w + 2, 3, 2, toppa, (0, r.choice((-12, 10, 18)), r.choice((-15, 12))), [x + w / 2, fy, z])
        x += w + r.randint(0, 2)
    return m


def rampicante_lungo():
    """Una cella di muro coperta: tralci fino a 2,5 m."""
    return rampicante('amb_bab_rampicante', 16, (38, 26, 40, 30, 20), 5831)


def rampicante_corto():
    """Solo sul ciglio: tralci fino a 1,4 m."""
    return rampicante('amb_bab_rampicante_corto', 16, (14, 22, 10, 18, 12), 5832)


def rampicante_fiori():
    """Due celle di rampicante coi fiori rosa, tralci fino a 2,6 m: l'origine nella prima cella, verso +X."""
    return rampicante('amb_bab_rampicante_fiori', 32, (30, 42, 22, 36, 26, 40, 18, 34, 28), 5833, 'edera_fiori')


# ---- l'acqua --------------------------------------------------------------------------------------------------

PELO, SPONDA = 13, 16   # il pelo del ruscello e la cima delle sponde, in voxel: 3/16 m sotto il terreno


def alveo(m, z0, z1):
    """Il fondo e il pelo del ruscello fra z0 e z1: del fondo restano i lati, del pelo solo la faccia di sopra."""
    m.sc(f'fondo_{z0 + 8}', -4, 0, z0, 24, PELO - 1, z1 - z0, 'fondo')
    m.vuote('up', 'down')
    m.sc(f'pelo_{z0 + 8}', -4, PELO - 1, z0, 24, 1, z1 - z0, 'acqua')
    m.vuote('north', 'east', 'south', 'west', 'down')


def senza_testate(m):
    """Le sponde e il fondo combaciano col pezzo dopo: le facce a ±Z non si vedono."""
    for c in m.cubi:
        if c['name'].startswith(('sponda_', 'fondo_')):
            c['faces']['north'] = dict(NIENTE)
            c['faces']['south'] = dict(NIENTE)


def ruscello():
    """Un metro di ruscello largo 2 m (due celle, l'origine nella prima, verso +X) che scorre verso −Z: sponde di pietra
    larghe 4 voxel e il pelo 3 voxel sotto la cima. Prende il posto di due celle di pavimento; in fila fa il ruscello, e in
    cima a una cascata, una quota più su, la nutre."""
    m = Pezzo('amb_bab_ruscello', acqua=True)
    for lato, x in (('ovest', -8), ('est', 20)):
        m.muro(f'sponda_{lato}', x, 0, -8, 4, SPONDA, 16, sopra='cornice')
    alveo(m, -8, 8)
    m.pulisci(fondo=0)
    senza_testate(m)
    m.ferma = [(-8, 0, -8, -4, SPONDA, 8), (20, 0, -8, 24, SPONDA, 8), (-4, 0, -8, 20, 24, 8)]
    return m


def cascata():
    """La cascata di una quota (3 m), larga come il ruscello: l'acqua arriva da +Z 3 m più su, cade in tre veli davanti alla
    parete di pietra e finisce, con la schiuma, nel ruscello di sotto, che continua verso −Z. Una cella di profondità, due di
    larghezza; le sponde salgono fino alla quota di sopra. Si posa al posto del pavimento di sotto: il ruscello di sopra va
    nella cella a +Z, 3 strati più su."""
    m = Pezzo('amb_bab_cascata', acqua=True)
    alto = SPONDA + 48
    for lato, x in (('ovest', -8), ('est', 20)):
        m.muro(f'sponda_{lato}', x, 0, -8, 4, alto, 16, sopra='cornice')
    m.muro('parete', -4, 0, 2, 24, alto - 4, 6, sopra='fondo')
    m.sc('pelo_alto', -4, alto - 4, 2, 24, 1, 6, 'acqua')
    m.vuote('north', 'east', 'south', 'west', 'down')
    for i, (x0, x1, dz) in enumerate(((-4, 6, 0), (6, 13, -1), (13, 20, 0))):
        m.sc(f'salto_{i + 1}', x0, PELO, dz, x1 - x0, alto - 3 - PELO, 2, 'acqua')
        m.vuote('south', 'down')
    alveo(m, -8, 0)
    r = random.Random(5841)
    for i, x in enumerate(range(-3, 18, 4)):
        w = r.randint(2, 4)
        m.sc(f'schiuma_{i + 1}', x + 0.5, PELO - 1, -r.randint(3, 5) + 0.5, w, r.randint(2, 4), r.randint(2, 3), 'schiuma',
             (0, r.choice((-17, -9, 8, 15)), 0))
    m.pulisci(fondo=0)
    senza_testate(m)
    m.ferma = [(-8, 0, -8, -4, alto, 8), (20, 0, -8, 24, alto, 8), (-4, 0, 0, 20, alto, 8), (-4, 0, -8, 20, 24, 0)]
    return m


# ---- gli arredi degli interni (SNZ-373) ----------------------------------------------------------------------
# Stessa scala dei pezzi di fuori: il pavimento finisce a y = 0, una cella è 16 voxel. Un arredo contro un muro ha il muro a +Z;
# uno largo più celle ha l'origine nella prima e va verso +X. Le misure sono quelle degli arredi di genera_arredi.py: il piano
# dei tavoli a 0,75 m, la seduta a 0,45 m, i banconi a 0,875 m, gli scaffali a 2,4 m. Come vuole verifica_modelli, ogni lato
# è un numero intero di voxel e ogni posizione un multiplo di mezzo voxel, e due cubi non hanno facce sullo stesso piano.

def gambe(m, nome, x0, z0, x1, z1, alto, lato=2, toppa='noce', y=0):
    """Quattro gambe agli angoli del rettangolo (x0, z0)-(x1, z1), dentro."""
    for i, (x, z) in enumerate(((x0, z0), (x1 - lato, z0), (x0, z1 - lato), (x1 - lato, z1 - lato))):
        m.sc(f'{nome}_{i + 1}', x, y, z, lato, alto, lato, toppa)


PIANO = {'lati': 'oro', 'up': 'assi', 'down': 'noce'}


def tavolo(nome, x1):
    """Un tavolo di noce: le gambe coi piedi di bronzo, il fregio di mattonelle blu sotto il piano, il piano d'assi orlato
    d'oro a 0,75 m."""
    m = Pezzo(nome)
    gambe(m, 'gamba', -6, -6, x1 - 1, 6, 9)
    gambe(m, 'piede', -6.5, -6.5, x1 - 0.5, 6.5, 1, 3, 'ottone')
    m.sc('fregio', -6, 9, -6, x1 + 5, 2, 12, {'lati': 'blu', 'up': 'noce', 'down': 'noce'})
    m.sc('piano', -7, 11, -7, x1 + 7, 1, 14, PIANO)
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -7, x1, 12, 7)]
    return m


def tavolo_piccolo():
    """Il tavolo quadro di una cella."""
    return tavolo('amb_bab_tavolo', 7)


def tavolo_lungo():
    """Il tavolo lungo due celle, verso +X."""
    return tavolo('amb_bab_tavolo_lungo', 23)


def sedia():
    """La sedia: seduta a 0,45 m col cuscino rosso, lo schienale verso +Z col riquadro blu e la cimasa d'oro (1,2 m)."""
    m = Pezzo('amb_bab_sedia')
    gambe(m, 'gamba', -4, -4, 4, 4, 6)
    m.sc('seduta', -4.5, 6, -4.5, 9, 1, 9, {'lati': 'noce', 'up': 'assi', 'down': 'noce'})
    m.sc('cuscino', -4, 7, -4, 8, 1, 7, 'stoffa')
    for lato, x in (('ovest', -4.5), ('est', 2.5)):
        m.sc(f'montante_{lato}', x, 7, 3, 2, 11, 2, 'noce')
    m.sc('schienale', -3, 10, 3.5, 6, 5, 1, 'blu')
    m.sc('cimasa', -5, 18, 2.5, 10, 1, 3, 'oro')
    m.pulisci(fondo=0)
    m.ferma = [(-4.5, 0, -4.5, 4.5, 19, 5.5)]
    return m


def sgabello():
    """Lo sgabello basso col cuscino blu, 0,5 m."""
    m = Pezzo('amb_bab_sgabello')
    gambe(m, 'gamba', -3, -3, 3, 3, 6)
    m.sc('seduta', -3.5, 6, -3.5, 7, 1, 7, {'lati': 'noce', 'up': 'assi', 'down': 'noce'})
    m.sc('cuscino', -3, 7, -3, 6, 1, 6, 'stoffa_blu')
    m.pulisci(fondo=0)
    m.ferma = [(-3.5, 0, -3.5, 3.5, 8, 3.5)]
    return m


def panca():
    """La panca lunga due celle, verso +X: due fianchi pieni, la traversa e la seduta d'assi a 0,56 m."""
    m = Pezzo('amb_bab_panca')
    for lato, x in (('ovest', -6), ('est', 20)):
        m.sc(f'fianco_{lato}', x, 0, -3, 2, 7, 6, 'noce')
    m.sc('traversa', -4, 2, -1, 24, 2, 2, 'noce')
    m.sc('seduta', -7, 7, -3.5, 30, 2, 7, {'lati': 'noce', 'up': 'assi', 'down': 'noce'})
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -3.5, 23, 9, 3.5)]
    return m


def bancone():
    """Il bancone di pietra delle segretarie e della bibliotecaria, tre celle verso +X, il davanti a −Z: lo zoccolo, le
    pietre, la fascia di rosette sul davanti, il filo d'oro e il piano d'assi a 0,875 m."""
    m = Pezzo('amb_bab_bancone')
    m.sc('zoccolo', -8, 0, -5, 48, 2, 10, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.muro('corpo', -7, 2, -4, 46, 10, 8, sopra='pietra')
    m.sc('fascia', -7, 5, -5, 46, 5, 1, {'lati': ('fascia', 0, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('filo', -7, 11, -5, 46, 1, 1, 'oro')
    m.sc('piano', -8.5, 12, -6, 49, 2, 12, 'assi')
    m.pulisci(fondo=0)
    m.ferma = [(-8.5, 0, -6, 40.5, 14, 6)]
    return m


def bancone_legno():
    """Il bancone dell'oste, di legno, tre celle verso +X: assi, le paraste di noce, lo zoccolo e il piano a 0,875 m."""
    m = Pezzo('amb_bab_bancone_legno')
    m.sc('zoccolo', -7.5, 0, -4.5, 47, 2, 9, 'legno')
    m.sc('corpo', -7, 2, -4, 46, 10, 8, 'assi')
    for i, x in enumerate((-6, 7, 23, 36)):
        m.sc(f'parasta_{i + 1}', x, 2, -5, 2, 9, 1, 'noce')
    m.sc('filo', -7, 11, -5.5, 46, 1, 1, 'oro')
    m.sc('piano', -8.5, 12, -6, 49, 2, 12, 'assi')
    m.pulisci(fondo=0)
    m.ferma = [(-8.5, 0, -6, 40.5, 14, 6)]
    return m


RIPIANI = (0, 12, 24)


def scaffale(nome, cosa, seme):
    """Lo scaffale di noce contro il muro (+Z), due celle verso +X e 2,4 m: i fianchi, il fondo d'assi, tre ripiani e il
    cappello col filo d'oro. `cosa`: vuoto, libri o vasi."""
    m = Pezzo(nome)
    r = random.Random(seme)
    for lato, x in (('ovest', -8), ('est', 22)):
        m.sc(f'fianco_{lato}', x, 0, 1, 2, 36, 7, 'noce')
    m.sc('fondo', -6, 0, 7, 28, 36, 1, 'assi')
    for i, y in enumerate(RIPIANI):
        m.sc(f'ripiano_{i + 1}', -6, y, 1, 28, 1, 6, 'assi')
    m.sc('cappello', -9, 36, 0.5, 34, 2, 8, 'assi')
    m.sc('filo', -9, 35, 0, 34, 1, 1, 'oro')
    for i, y in enumerate(RIPIANI):
        y0 = y + 1
        x, k = -6, 0
        while cosa == 'libri' and x < 20:
            w = min(r.randint(5, 10), 22 - x)
            h = r.randint(8, 10)
            k += 1
            m.sc(f'libri_{i + 1}_{k}', x, y0, 2.5, w, h, 4,
                 {'lati': ('libri', r.randint(0, 64 - w), 16 - h), 'up': 'pagine', 'down': 'pagine'})
            x += w + r.choice((0, 0, 1, 2))
        while cosa == 'vasi' and x < 19:
            k += 1
            w = r.choice((3, 4, 4, 5))
            h = r.randint(4, 7)
            blu = r.random() < 0.5
            m.sc(f'vaso_{i + 1}_{k}', x, y0, 2, w, h, w,
                 {'lati': ('vaso', 0, 3) if blu else 'terracotta', 'up': 'terra', 'down': 'terracotta'})
            m.sc(f'bocca_{i + 1}_{k}', x + 1, y0 + h, 3, w - 2, 1, w - 2, 'terracotta')
            x += w + r.randint(1, 3)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, 1, 24, 38, 8)]
    return m


def scaffale_vuoto():
    return scaffale('amb_bab_scaffale', 'vuoto', 7311)


def scaffale_libri():
    return scaffale('amb_bab_scaffale_libri', 'libri', 7312)


def scaffale_vasi():
    return scaffale('amb_bab_scaffale_vasi', 'vasi', 7313)


def pila_libri():
    """Una pila di quattro libri e uno aperto accanto: per i tavoli della biblioteca e della gilda. Solo aspetto."""
    m = Pezzo('amb_bab_libri')
    y = 0
    for i, (w, d, h, copertina, gradi) in enumerate(((8, 6, 2, 'stoffa', 0), (7, 5, 1, 'stoffa_blu', 12),
                                                     (7, 5, 2, 'noce', -8), (6, 4, 1, 'stoffa', 20))):
        m.sc(f'libro_{i + 1}', -6, y, -5, w, h, d, {'lati': 'pagine', 'up': copertina, 'down': copertina}, (0, gradi, 0),
             [-6 + w / 2, y, -5 + d / 2])
        y += h
    for lato, x, gradi in (('sinistra', 1, -6), ('destra', 5, 6)):
        m.sc(f'aperto_{lato}', x, 0, 0, 4, 1, 6, {'lati': 'pagine', 'up': 'scritta', 'down': 'stoffa_blu'}, (0, 0, gradi), [5, 0, 3])
    m.pulisci(fondo=0)
    return m


def pergamene():
    """Una giara di terracotta piena di rotoli di pergamena legati col nastro rosso."""
    m = Pezzo('amb_bab_pergamene')
    m.sc('giara', -4, 0, -4, 8, 7, 8, {'lati': ('vaso', 0, 4), 'up': 'terra', 'down': 'terracotta'})
    m.sc('orlo', -4.5, 7, -4.5, 9, 1, 9, {'lati': 'terracotta', 'up': 'terra', 'down': 'terracotta'})
    for i, (x, z, alto, rx, rz) in enumerate(((-2, -2, 11, -8, 6), (1, -1.5, 12, 5, -10), (-1, 1.5, 10, 10, 4),
                                              (2, 1.5, 11, 6, -14), (-2.5, 0.5, 9, -4, 15))):
        m.sc(f'rotolo_{i + 1}', x - 1, 3, z - 1, 2, alto, 2, 'pagine', (rx, 0, rz), [x, 3, z])
        m.sc(f'nastro_{i + 1}', x - 1.5, 8, z - 1.5, 3, 1, 3, 'stoffa', (rx, 0, rz), [x, 3, z])
    m.pulisci(fondo=0)
    m.ferma = [(-4.5, 0, -4.5, 4.5, 8, 4.5)]
    return m


def bacheca():
    """La bacheca della gilda, appesa al muro (+Z), due celle verso +X, fra 0,7 e 2,75 m (SNZ-369): le assi di noce scure nel
    telaio, la testata di mattonelle con le rosette e il medaglione d'oro, la tettoia blu col filo d'oro. Otto fogli chiari e
    grandi (fino a 0,5 × 0,6 m), fermati da chiodi d'oro, che sul legno scuro si leggono da lontano; due coi sigilli rossi delle
    taglie, due col nastro blu. Solo aspetto."""
    m = Pezzo('amb_bab_bacheca')
    m.sc('tavola', -7, 12, 7, 30, 22, 1, 'assi')
    m.sc('mensola', -8, 11, 4, 32, 1, 4, {'lati': 'noce', 'up': 'assi', 'down': 'noce'})
    for lato, x in (('ovest', -8), ('est', 23)):
        m.sc(f'telaio_{lato}', x, 12, 6, 1, 22, 2, 'noce')
    m.sc('testata', -9, 34, 5, 34, 8, 3, {'lati': ('fascia', 0, 4), 'up': 'oro', 'down': 'blu'})
    for lato, x in (('ovest', -10), ('est', 25)):
        m.sc(f'beccatello_{lato}', x, 36, 3, 1, 6, 5, 'noce')
    m.sc('tettoia', -10, 42, 2, 36, 1, 6, 'blu')
    m.sc('filo_tettoia', -10, 41, 2, 36, 1, 1, 'oro')
    # Il medaglione della gilda, a rombo sulla testata.
    m.sc('medaglione', 5.5, 35.5, 4, 5, 5, 1, 'oro', (0, 0, 45), [8, 38, 4.5])
    m.sc('medaglione_cuore', 6.5, 36.5, 3.5, 3, 3, 1, 'blu', (0, 0, 45), [8, 38, 4])
    fogli = ((-6, 24, 7, 9, -3, 'nastro'), (2, 25, 6, 8, 4, ''), (9, 23, 8, 10, -2, 'sigillo'), (18, 25, 4, 8, 5, ''),
             (-5, 14, 6, 8, 3, 'sigillo'), (2.5, 13, 8, 9, -2, ''), (12, 14, 5, 7, 4, 'nastro'), (18.5, 13, 4, 9, -4, ''))
    for i, (x, y, w, h, gradi, segno) in enumerate(fogli):
        perno, giro = [x + w / 2, y + h, 6.5], (0, 0, gradi)
        m.sc(f'foglio_{i + 1}', x, y, 6, w, h, 1, {'lati': 'pagine', 'north': 'fogli'}, giro, perno)
        m.sc(f'chiodo_{i + 1}', x + w / 2 - 0.5, y + h - 1.5, 5.5, 1, 1, 1, 'oro', giro, perno)
        if segno == 'sigillo':
            m.sc(f'sigillo_{i + 1}', x + w / 2 - 1, y + 1, 5.5, 2, 2, 1, 'stoffa', giro, perno)
        elif segno == 'nastro':
            m.sc(f'nastro_{i + 1}', x, y + h - 3, 5.5, w, 1, 1, 'stoffa_blu', giro, perno)
    m.pulisci(fondo=0)
    return m


def baule(nome, x0, z0, alto, coperchio, pannelli, cinghie):
    """Un baule di noce col davanti a −Z: il corpo d'assi, i riquadri di rosette, gli angolari e le cinghie di bronzo, la
    serratura d'oro. Il coperchio sono i cubi `coperchio_*`, da `alto` in su, incernierato al bordo di dietro (+Z): chi lo
    vuole aprire li gira attorno a quel bordo. Si apre come il baule dei luoghi: col marcatore `baule` nella sua cella."""
    m = Pezzo(nome)
    m.sc('corpo', x0, 0, z0, -2 * x0, alto, -2 * z0, 'assi')
    for i, (x, w) in enumerate(pannelli):
        m.sc(f'riquadro_{i + 1}', x, 2, z0 - 1, w, min(6, alto - 4), 1, {'lati': ('fascia', 0, 5), 'up': 'blu', 'down': 'blu'})
    for i, (x, z) in enumerate(((x0 - 1, z0 - 1), (-x0 - 1, z0 - 1), (x0 - 1, -z0 - 1), (-x0 - 1, -z0 - 1))):
        m.sc(f'angolare_{i + 1}', x, 0, z, 2, alto, 2, 'ottone')
    m.sc('coperchio_1', x0 - 0.5, alto, z0 - 0.5, -2 * x0 + 1, coperchio, -2 * z0 + 1, {'lati': 'assi', 'up': 'assi', 'down': 'noce'})
    m.sc('coperchio_2', x0 + 0.5, alto + coperchio, z0 + 0.5, -2 * x0 - 1, 1, -2 * z0 - 1, 'assi')
    for i, x in enumerate(cinghie):
        m.sc(f'coperchio_cinghia_{i + 1}', x, alto - 0.5, z0 - 1.5, 2, coperchio + 2, -2 * z0 + 3, 'ottone')
    m.sc('serratura', -1.5, alto - 2, z0 - 2, 3, 4, 1, 'oro')
    m.pulisci(fondo=0)
    m.ferma = [(x0 - 1, 0, z0 - 2, -x0 + 1, alto + coperchio + 1.5, -z0 + 1.5)]
    return m


def baule_piccolo():
    """Il baule, largo 0,9 m e alto 0,85: le misure del baule dei luoghi (amb_baule)."""
    return baule('amb_bab_baule', -7, -6, 9, 3, ((-5, 10),), (-5, 3))


def baule_grande():
    """Il baule grande del deposito, 1,5 × 1 m e alto 1,1: le misure della grande cassa del gruppo."""
    return baule('amb_bab_baule_grande', -12, -8, 12, 4, ((-9, 7), (2, 7)), (-7, 5))


def cassa():
    """La cassa d'assi del deposito e del molo, 0,8 m, con gli spigoli e i listelli di noce."""
    m = Pezzo('amb_bab_cassa')
    m.sc('corpo', -6, 0, -6, 12, 12, 12, 'assi')
    for i, (x, z) in enumerate(((-7, -7), (5, -7), (-7, 5), (5, 5))):
        m.sc(f'spigolo_{i + 1}', x, 0, z, 2, 13, 2, 'noce')
    for y in (0, 11):
        for lato, z in (('nord', -7), ('sud', 5)):
            m.sc(f'listello_{lato}_{y}', -5, y, z, 10, 2, 2, 'noce')
        for lato, x in (('ovest', -7), ('est', 5)):
            m.sc(f'listello_{lato}_{y}', x, y, -5, 2, 2, 10, 'noce')
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -7, 7, 13, 7)]
    return m


def pesce_su(m, nome, x, y, z, gradi):
    m.sc(nome, x - 3, y, z - 1, 6, 1, 2, 'pesce', (0, gradi, 0), [x, y, z])
    m.sc(f'{nome}_coda', x + 3, y, z - 1.5, 1, 1, 3, 'pesce', (0, gradi, 0), [x, y, z])


def casse_pesce():
    """Due cassette del pescatore piene di pesci, una più piccola sopra l'altra, e qualche pesce argento dal dorso blu sopra."""
    m = Pezzo('amb_bab_casse_pesce')
    m.sc('cassetta_1', -7, 0, -6, 14, 5, 12, {'lati': 'assi', 'up': 'pesce', 'down': 'assi'})
    m.sc('cassetta_2', 0, 5, -1, 7, 4, 7, {'lati': 'assi', 'up': 'pesce', 'down': 'assi'})
    for i, (x, z, gradi) in enumerate(((-4, -3.5, 10), (3.5, -4, -10), (-4, 3, 25))):
        pesce_su(m, f'pesce_{i + 1}', x, 5, z, gradi)
    for i, (x, z, gradi) in enumerate(((3, 1, 15), (3, 4.5, -10))):
        pesce_su(m, f'pesce_sopra_{i + 1}', x, 9, z, gradi)
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -6, 7, 10, 6)]
    return m


def botte_cubi(m, nome, cx, cy, cz, gradi=(0, 0, 0)):
    """Una botte alta 14 voxel e larga 12, col centro in (cx, cy, cz): diritta, o girata attorno al centro."""
    for parte, lato, y0, alto in (('fondo', 10, -7, 2), ('pancia', 12, -5, 10), ('cima', 10, 5, 2)):
        m.sc(f'{nome}_{parte}', cx - lato / 2, cy + y0, cz - lato / 2, lato, alto, lato,
             {'lati': 'botte', 'up': 'assi', 'down': 'assi'}, gradi, [cx, cy, cz])
    for i, y0 in enumerate((-4, 3)):
        m.sc(f'{nome}_cerchio_{i + 1}', cx - 6.5, cy + y0, cz - 6.5, 13, 1, 13, 'ottone', gradi, [cx, cy, cz])


def botte():
    """La botte in piedi, 0,9 m, coi due cerchi di bronzo."""
    m = Pezzo('amb_bab_botte')
    botte_cubi(m, 'botte', 0, 7, 0)
    m.pulisci(fondo=0)
    m.ferma = [(-6.5, 0, -6.5, 6.5, 14, 6.5)]
    return m


def botti():
    """Le botti dell'oste: due coricate su una culla, due celle verso +X, e una terza sopra; le due sotto hanno la spina di
    bronzo sul davanti (−Z)."""
    m = Pezzo('amb_bab_botti')
    for lato, z in (('nord', -6), ('sud', 4)):
        m.sc(f'culla_{lato}', -8, 0, z, 32, 3, 2, 'noce')
    for i, (cx, cy) in enumerate(((0, 9), (16, 9), (8, 19))):
        botte_cubi(m, f'botte_{i + 1}', cx, cy, 0, (90, 0, 0))
        if cy == 9:
            m.sc(f'spina_{i + 1}', cx - 0.5, cy - 3.5, -8.5, 1, 2, 2, 'ottone')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -7, 24, 25, 7)]
    return m


def boccali():
    """Tre boccali di terracotta con la schiuma e la brocca, su un vassoio di bronzo: per i tavoli e il bancone della
    taverna. Solo aspetto."""
    m = Pezzo('amb_bab_boccali')
    m.sc('vassoio', -5, 0, -4, 10, 1, 8, 'ottone')
    for i, (x, z) in enumerate(((-3.5, -3), (0, -3.5), (-0.5, 0.5))):
        m.sc(f'boccale_{i + 1}', x, 1, z, 2, 3, 2, 'terracotta')
        m.sc(f'schiuma_{i + 1}', x, 4, z, 2, 1, 2, 'cera')
        m.sc(f'ansa_{i + 1}', x + 2, 2, z + 0.5, 1, 2, 1, 'ottone')
    m.sc('brocca', -4.5, 1, 0.5, 3, 4, 3, {'lati': ('vaso', 0, 5), 'up': 'terra', 'down': 'terracotta'})
    m.sc('collo', -4, 5, 1, 2, 2, 2, 'terracotta')
    m.pulisci(fondo=0)
    return m


def tappeto_grande():
    """Il tappeto rosso col bordo blu e il medaglione, quasi 3 × 2 m: dalla prima cella verso +X e verso +Z. Si cammina
    sopra."""
    m = Pezzo('amb_bab_tappeto')
    m.sc('tappeto', -7, 0, -7, 46, 1, 30, {'lati': 'blu', 'up': ('tappeto', 1, 1), 'down': 'blu'})
    m.pulisci(fondo=0)
    return m


def tappeto_corsia():
    """La corsia blu col bordo rosso, quasi 3 m verso +X e larga 0,6: per i corridoi della biblioteca e davanti ai banconi."""
    m = Pezzo('amb_bab_tappeto_blu')
    m.sc('tappeto', -7, 0, -5, 46, 1, 10, {'lati': 'blu', 'up': ('tappeto_blu', 1, 3), 'down': 'blu'})
    m.pulisci(fondo=0)
    return m


def cuscini():
    """Due cuscini da terra, rosso con le nappe d'oro e blu, per la taverna e l'altare. Si cammina sopra."""
    m = Pezzo('amb_bab_cuscini')
    m.sc('cuscino_rosso', -7, 0, -7, 7, 3, 7, 'stoffa')
    for i, (x, z) in enumerate(((-7.5, -7.5), (-0.5, -7.5), (-7.5, -0.5), (-0.5, -0.5))):
        m.sc(f'nappa_{i + 1}', x, 1, z, 1, 1, 1, 'oro')
    m.sc('cuscino_blu', 1.5, 0, 1, 6, 3, 6, 'stoffa_blu', (0, 15, 0), [4.5, 0, 4])
    m.pulisci(fondo=0)
    return m


def leggio():
    """Il leggio della biblioteca: il piede, la colonnina col capitello d'oro e il piano inclinato verso chi legge (−Z),
    col libro aperto. 1,3 m."""
    m = Pezzo('amb_bab_leggio')
    m.sc('piede', -4, 0, -3, 8, 2, 6, 'noce')
    m.sc('colonna', -1, 2, -1, 2, 15, 2, 'noce')
    m.sc('capitello', -2, 17, -2, 4, 1, 4, 'oro')
    perno = [0, 18.5, 0]
    m.sc('piano', -5, 18, -3.5, 10, 1, 7, {'lati': 'noce', 'up': 'assi', 'down': 'noce'}, (-20, 0, 0), perno)
    m.sc('fermo', -5, 18, -4.5, 10, 2, 1, 'oro', (-20, 0, 0), perno)
    for lato, x, gradi in (('sinistra', -4.5, -4), ('destra', 0.5, 4)):
        m.sc(f'pagine_{lato}', x, 19, -3, 4, 1, 6, {'lati': 'pagine', 'up': 'scritta', 'down': 'stoffa'}, (-20, 0, gradi), perno)
    m.pulisci(fondo=0)
    m.ferma = [(-4, 0, -3, 4, 20, 3)]
    return m


def fiammella(m, y, cx, cz):
    """La fiamma di una candela: un blocco fermo (le colonne 0-1 della texture) e la punta che sale (10-11), come nel
    braciere: materiali/fiamma.tres li riconosce dalle colonne."""
    quante = sum(c['name'].startswith('fiamma_') for c in m.cubi)
    m.cubo(f'fiamma_{quante + 1}', (cx - 0.5, y, cz - 0.5), (cx + 0.5, y + 2, cz + 0.5), ('fiamma', 0, 0))
    m.cubo(f'fiamma_{quante + 2}', (cx - 0.5, y + 2, cz - 0.5), (cx + 0.5, y + 3, cz + 0.5), ('fiamma', 10, 0))


def candelabro():
    """Il candelabro di bronzo da terra, 1,85 m: il piede a gradini, il fusto col nodo d'oro, il braccio con tre coppe e
    tre candele accese. La luce sta in pezzi.json."""
    m = Pezzo('amb_bab_candelabro', fuoco=True)
    m.sc('piede_1', -3, 0, -3, 6, 1, 6, 'ottone')
    m.sc('piede_2', -2, 1, -2, 4, 2, 4, 'ottone')
    m.sc('fusto', -0.5, 3, -0.5, 1, 19, 1, 'ottone')
    m.sc('nodo', -1, 12, -1, 2, 2, 2, 'oro')
    m.sc('braccio', -4.5, 22, -0.5, 9, 1, 1, 'ottone')
    for i, cx in enumerate((-4, 0, 4)):
        m.sc(f'coppa_{i + 1}', cx - 1, 23, -1, 2, 1, 2, 'ottone')
        m.sc(f'candela_{i + 1}', cx - 0.5, 24, -0.5, 1, 3, 1, 'cera')
        fiammella(m, 27, cx, 0)
    m.pulisci(fondo=0)
    m.ferma = [(-3, 0, -3, 3, 23, 3)]
    m.piede = 27
    return m


def candele():
    """Tre candele di cera accese su un piattino di bronzo, per i tavoli, l'altare e il leggio. Solo aspetto e luce."""
    m = Pezzo('amb_bab_candele', fuoco=True)
    m.sc('piattino', -4, 0, -3, 8, 1, 6, 'ottone')
    for i, (x, z, alto) in enumerate(((-2, -0.5, 5), (1.5, -1, 4), (0, 1.5, 3))):
        m.sc(f'candela_{i + 1}', x - 1, 1, z - 1, 2, alto, 2, 'cera')
        fiammella(m, 1 + alto, x, z)
    m.pulisci(fondo=0)
    m.piede = 4
    return m


def rastrelliera():
    """La rastrelliera del dojo contro il muro (+Z), due celle verso +X: due montanti, le traverse, la vaschetta in basso;
    tre lance con la punta di ferro e due spade appese con l'elsa d'oro. 2,1 m."""
    m = Pezzo('amb_bab_rastrelliera')
    for lato, x in (('ovest', -7), ('est', 21)):
        m.sc(f'montante_{lato}', x, 0, 4, 2, 30, 3, 'noce')
    for nome, y in (('bassa', 8), ('alta', 24)):
        m.sc(f'traversa_{nome}', -5, y, 4.5, 26, 2, 2, 'noce')
    m.sc('vaschetta', -5, 0, 1, 14, 2, 3, 'noce')
    for i, x in enumerate((-4, 0, 4)):
        m.sc(f'asta_{i + 1}', x - 0.5, 1, 2, 1, 28, 1, 'noce')
        m.sc(f'ghiera_{i + 1}', x - 1, 28, 1.5, 2, 1, 2, 'oro')
        m.sc(f'punta_{i + 1}', x - 1, 29, 2, 2, 3, 1, 'ferro')
        m.sc(f'cima_{i + 1}', x - 0.5, 32, 2, 1, 2, 1, 'ferro')
    for i, x in enumerate((12, 17)):
        m.sc(f'lama_{i + 1}', x - 1, 11, 3.5, 2, 11, 1, 'ferro')
        m.sc(f'guardia_{i + 1}', x - 2, 22, 3, 4, 1, 2, 'oro')
        m.sc(f'impugnatura_{i + 1}', x - 0.5, 23, 3.5, 1, 3, 1, 'noce')
        m.sc(f'pomo_{i + 1}', x - 1, 26, 3, 2, 1, 2, 'oro')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, 1, 24, 30, 8)]
    return m


def manichino():
    """Il manichino del dojo: la base di pietra, il palo, il corpo di paglia legato con la corda, le braccia di legno e la
    testa con la benda rossa. 1,9 m."""
    m = Pezzo('amb_bab_manichino')
    m.sc('base', -5, 0, -5, 10, 2, 10, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.sc('palo', -1, 2, -1, 2, 12, 2, 'noce')
    m.sc('corpo', -4, 12, -2.5, 8, 11, 5, 'paglia')
    for i, y in enumerate((14, 20)):
        m.sc(f'legaccio_{i + 1}', -4.5, y, -3, 9, 1, 6, 'corda')
    m.sc('braccia', -9, 18, -1, 18, 2, 2, 'noce')
    m.sc('collo', -1, 23, -1, 2, 1, 2, 'noce')
    m.sc('testa', -3, 24, -3, 6, 6, 6, 'paglia')
    m.sc('benda', -3.5, 27, -3.5, 7, 1, 7, 'stoffa')
    m.sc('coda_benda', -0.5, 24.5, 3, 1, 3, 1, 'stoffa', (12, 0, 0), [0, 27.5, 3.5])
    m.pulisci(fondo=0)
    m.ferma = [(-5, 0, -5, 5, 30, 5)]
    return m


def cristallo(m, nome, cx, y, cz):
    """Un grappolo di cristalli d'ametista su una base, col centro in (cx, cz): la guglia di mezzo con la punta e quattro
    storte."""
    m.sc(f'{nome}_base', cx - 3, y, cz - 3, 6, 2, 6, 'ametista')
    for i, (dx, dz, w, h, rx, rz) in enumerate(((0, 0, 3, 9, 0, 0), (-2, 1, 2, 6, 10, 22), (2, -1, 2, 6, -12, -20),
                                                (1, 2, 1, 4, 25, -10), (-1.5, -1.5, 1, 5, -20, 15))):
        x, z = cx + dx, cz + dz
        m.sc(f'{nome}_{i + 1}', x - w / 2, y, z - w / 2, w, h, w, 'ametista', (rx, 0, rz), [x, y, z])
    m.sc(f'{nome}_punta', cx - 1, y + 9, cz - 1, 2, 2, 2, 'ametista')


def vetrina():
    """La vetrina di una bottega, due celle verso +X: il mobile d'assi coi riquadri di rosette sul davanti (−Z), il piano,
    i montanti di bronzo e il vetro sopra la merce: anelli d'oro su un cuscinetto, due cristalli, un vasetto, un pugnale."""
    m = Pezzo('amb_bab_vetrina')
    m.sc('mobile', -7, 0, -6, 30, 10, 12, {'lati': 'assi', 'up': 'noce', 'down': 'noce'})
    for i, x in enumerate((-5, 8)):
        m.sc(f'riquadro_{i + 1}', x, 2, -7, 11, 6, 1, {'lati': ('fascia', 0, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('piano', -7.5, 10, -6.5, 31, 1, 13, PIANO)
    for i, (x, z) in enumerate(((-7, -6), (22, -6), (-7, 5), (22, 5))):
        m.sc(f'montante_{i + 1}', x, 11, z, 1, 8, 1, 'ottone')
    m.sc('vetro', -7.5, 19, -6.5, 31, 1, 13, {'lati': 'oro', 'up': 'vetro', 'down': 'vetro'})
    m.sc('cuscinetto', -4, 11, -3, 8, 1, 6, 'stoffa_blu')
    for i, (x, z) in enumerate(((-3, -2), (-0.5, -1.5), (1.5, 0.5))):
        m.sc(f'anello_{i + 1}', x, 12, z, 1, 1, 1, 'oro')
    m.sc('cristallo_1', 7, 11, -1, 2, 4, 2, 'ametista')
    m.sc('cristallo_2', 9, 11, 0, 1, 3, 1, 'ametista', (0, 0, -20), [9.5, 11, 0.5])
    m.sc('vasetto', 13, 11, -2, 3, 4, 3, {'lati': ('vaso', 0, 5), 'up': 'terra', 'down': 'terracotta'})
    m.sc('pugnale', 17, 11, -2, 1, 1, 6, 'ferro', (0, 20, 0), [17.5, 11, 1])
    m.sc('elsa_pugnale', 16, 11, 4, 3, 2, 1, 'oro', (0, 20, 0), [17.5, 11, 1])
    m.pulisci(fondo=0)
    m.ferma = [(-7.5, 0, -7, 23.5, 20, 6.5)]
    return m


def banco_negozio():
    """Il banco di un negozio, due celle verso +X: pietre con la fascia di rosette sul davanti (−Z), il piano d'assi a
    0,875 m con la bilancia di bronzo, un rotolo di stoffa blu e due vasetti."""
    m = Pezzo('amb_bab_banco_negozio')
    m.muro('corpo', -6, 0, -4, 28, 12, 8, sopra='pietra')
    m.sc('fascia', -6, 5, -5, 28, 5, 1, {'lati': ('fascia', 0, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('piano', -7, 12, -5.5, 30, 2, 11, 'assi')
    m.sc('piede_bilancia', -4.5, 14, -1.5, 3, 1, 3, 'ottone')
    m.sc('colonna_bilancia', -3.5, 15, -0.5, 1, 6, 1, 'ottone')
    m.sc('giogo', -7.5, 21, -1, 8, 1, 1, 'ottone')
    for lato, cx in (('ovest', -6.5), ('est', -0.5)):
        m.sc(f'piatto_{lato}', cx - 1.5, 16, -2, 3, 1, 3, 'ottone')
        m.sc(f'filo_{lato}', cx - 0.5, 17, -1, 1, 4, 1, 'ottone')
    m.sc('rotolo', 6, 14, -3, 7, 3, 3, {'lati': 'stoffa_blu', 'east': 'stoffa', 'west': 'stoffa'})
    for i, (x, alto) in enumerate(((15, 4), (19, 3))):
        m.sc(f'vasetto_{i + 1}', x, 14, -2, 3, alto, 3, {'lati': ('vaso', 0, 5), 'up': 'terra', 'down': 'terracotta'})
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -5.5, 23, 14, 5.5)]
    return m


def rete_appesa():
    """La rete del pescatore appesa al muro (+Z) a tre pioli, due celle verso +X, fra 0,75 e 2,5 m: le maglie di corda (ci si
    vede attraverso) e i galleggianti in basso. Solo aspetto."""
    m = Pezzo('amb_bab_rete')
    for i, x in enumerate(range(-6, 23, 4)):
        m.sc(f'filo_{i + 1}', x, 14, 6, 1, 26, 1, 'corda')
    for j, y in enumerate(range(16, 40, 4)):
        m.sc(f'maglia_{j + 1}', -6.5, y, 6.5, 29, 1, 1, 'corda')
    for i, x in enumerate((-6, 10, 22)):
        m.sc(f'piolo_{i + 1}', x, 40, 5.5, 1, 1, 2, 'ottone')
    for i, (x, toppa) in enumerate(((-6, 'stoffa'), (2, 'terracotta'), (10, 'stoffa'), (18, 'terracotta'))):
        m.sc(f'galleggiante_{i + 1}', x - 0.5, 12, 5.5, 2, 2, 2, toppa)
    m.pulisci(fondo=0)
    return m


def rete_mucchio():
    """Una rete ammucchiata a terra, coi galleggianti e un rotolo di corda: per il molo. Si cammina sopra."""
    m = Pezzo('amb_bab_rete_mucchio')
    for i, (x, y, z, w, h, d, gradi) in enumerate(((-6, 0, -5, 11, 3, 9, 10), (-3, 2.5, -3, 7, 2, 6, -15), (1, 0, -1, 6, 2, 6, 30))):
        m.sc(f'mucchio_{i + 1}', x, y, z, w, h, d, 'rete', (0, gradi, 0), [x + w / 2, y, z + d / 2])
    for i, (x, z) in enumerate(((-5, -6), (5, 0), (-1, 5))):
        m.sc(f'galleggiante_{i + 1}', x - 1, 0, z - 1, 2, 2, 2, 'terracotta')
    for i, (x, z, w, d) in enumerate(((2, -7.5, 5, 1), (2, -3.5, 5, 1), (2, -6.5, 1, 3), (6, -6.5, 1, 3))):
        m.sc(f'corda_{i + 1}', x, 0, z, w, 1, d, 'corda')
    m.pulisci(fondo=0)
    return m


def altare():
    """L'altare mistico, due celle verso +X: il gradino lastricato, il blocco di pietra col riquadro blu fra due fili d'oro e
    tre rosette sul davanti (−Z), la mensa e sopra il grappolo d'ametista fra due coppe di bronzo. La luce, viola, sta in
    pezzi.json."""
    m = Pezzo('amb_bab_altare')
    m.sc('gradino', -8, 0, -7, 32, 2, 14, {'lati': 'cornice', 'up': 'lastre', 'down': 'pietra'})
    m.muro('blocco', -6, 2, -5, 28, 11, 10, sopra='pietra')
    m.sc('riquadro', -4, 4, -6, 24, 6, 1, 'blu')
    for nome, y in (('sotto', 3), ('sopra', 10)):
        m.sc(f'filo_{nome}', -5, y, -6.5, 26, 1, 1, 'oro')
    for i, x in enumerate((1, 7, 13)):
        m.sc(f'rosetta_{i + 1}', x, 6, -6.5, 2, 2, 1, 'oro')
    m.sc('mensa', -7, 13, -6, 30, 2, 12, {'lati': 'cornice', 'up': 'lastre', 'down': 'pietra'})
    cristallo(m, 'cristallo', 8, 15, 0)
    for i, x in enumerate((0, 16)):
        m.sc(f'coppa_{i + 1}', x - 1.5, 16, -1.5, 3, 1, 3, 'ottone')
        m.sc(f'piede_coppa_{i + 1}', x - 0.5, 15, -0.5, 1, 1, 1, 'ottone')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -7, 24, 15, 7)]
    return m


def cristalli():
    """Il piedistallo dei cristalli: la base, il fusto di pietra con l'anello blu, la coppa di pietra e il grappolo
    d'ametista. La luce, viola, sta in pezzi.json."""
    m = Pezzo('amb_bab_cristalli')
    m.sc('base', -5, 0, -5, 10, 2, 10, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.muro('fusto', -3, 2, -3, 6, 10, 6, sopra='pietra')
    m.sc('anello', -3.5, 7, -3.5, 7, 2, 7, 'blu')
    m.sc('coppa', -5, 12, -5, 10, 2, 10, CORNICE)
    cristallo(m, 'cristallo', 0, 14, 0)
    m.pulisci(fondo=0)
    m.ferma = [(-5, 0, -5, 5, 14, 5)]
    return m


def stele():
    """La stele dell'altare, 2,5 m: la base, la lastra di pietra col riquadro blu orlato d'oro, la stella d'oro a otto
    punte, tre righe d'iscrizione d'oro e la cimasa."""
    m = Pezzo('amb_bab_stele')
    m.sc('base', -7, 0, -3, 14, 2, 6, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.muro('lastra', -6, 2, -2, 12, 36, 4, sopra='pietra')
    m.sc('riquadro', -4, 14, -3, 8, 18, 1, 'blu')
    for nome, (x, y, w, h) in (('sotto', (-5, 13, 10, 1)), ('sopra', (-5, 32, 10, 1)), ('ovest', (-5, 14, 1, 18)),
                               ('est', (4, 14, 1, 18))):
        m.sc(f'orlo_{nome}', x, y, -3, w, h, 1, 'oro')
    m.sc('stella_1', -3, 24, -4, 6, 2, 1, 'oro')
    m.sc('stella_2', -1, 22, -4.5, 2, 6, 1, 'oro')
    m.sc('stella_3', -2, 23, -3.5, 4, 4, 1, 'oro', (0, 0, 45), [0, 25, -3])
    for i, y in enumerate((16, 18, 20)):
        m.sc(f'riga_{i + 1}', -3 + i % 2, y, -3.5, 6 - 2 * (i % 2), 1, 1, 'oro')
    m.sc('cimasa', -6.5, 38, -2.5, 13, 2, 5, CORNICE)
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -4.5, 7, 40, 3)]
    return m


# ---- i pavimenti e l'arredo urbano (SNZ-376) ------------------------------------------------------------------
# Un pavimento è una cella piena come `amb_bab_terrazza`, da 0 a 16, coi fianchi di pietre a corsi uguali ai suoi: si posa al suo
# posto, nello stesso strato, e si calpesta alla stessa quota. La faccia sopra prende la toppa intera, sempre dallo stesso
# angolo: le toppe si ripetono in tondo, quindi due celle vicine non hanno giunte. Panchine e fontane si posano sopra, come gli
# arredi: il pavimento finisce a y = 0.

def blocco(m, nome, x0, z0, x1, z1, sopra, u=16):
    """Un tratto di cella piena fra x0..x1 e z0..z1: i fianchi prendono i corsi dallo stesso punto della toppa per tutti i
    tratti del pezzo (come nei gradini), così le pietre continuano da un tratto all'altro."""
    m.sc(nome, x0, 0, z0, x1 - x0, 16, z1 - z0,
         {'north': ('blocchi', u + 8 - x1, 64), 'south': ('blocchi', u + x0 + 8, 64),
          'west': ('blocchi', u + z0 + 8, 64), 'east': ('blocchi', u + 8 - z1, 64), 'up': sopra, 'down': 'lastre'})


def pavimento(nome, toppa):
    m = Pezzo(nome)
    blocco(m, 'pavimento', -8, -8, 8, 8, (toppa, 0, 0))
    m.pulisci(fondo=0)
    return m


def lastricato():
    """Il lastricato delle strade: setti chiari a file sfalsate."""
    return pavimento('amb_bab_lastricato', 'selciato')


def lastricato_bordo():
    """Il lastricato col cordolo a filo sul lato −Z (girato, fa gli altri lati): pietre lunghe, più scure, e la cunetta."""
    return pavimento('amb_bab_lastricato_bordo', 'selciato_bordo')


def lastricato_consumato():
    """Il lastricato consumato: setti opachi e smussati, una buca col ciuffo d'erba, una crepa."""
    return pavimento('amb_bab_lastricato_consumato', 'selciato_consumato')


def lastricato_scolo():
    """Il lastricato con lo scolo: la grata di bronzo nel mezzo della cella."""
    return pavimento('amb_bab_lastricato_scolo', 'selciato_scolo')


def mosaico_piano():
    """Il mosaico di mattonelle blu di piazze e altare."""
    return pavimento('amb_bab_mosaico', 'mosaico')


def mosaico_fregio():
    """Il mosaico con la fascia decorata sul lato −Z: le rosette d'oro fra due fili, per orlare una piazza."""
    return pavimento('amb_bab_mosaico_fascia', 'mosaico_fascia')


def pietra_levigata():
    """La pietra levigata di gilda e biblioteca: alabastro a scacchi di mezzo metro."""
    return pavimento('amb_bab_pietra_levigata', 'levigata')


def assi():
    """Le assi di legno di taverna e negozi, lungo X."""
    return pavimento('amb_bab_assi', 'tavolato')


def passaggio():
    """Il passaggio dalla terrazza (a −Z) alla strada (a +Z), alla stessa quota: il lastricato della terrazza, la soglia di
    pietre lunghe del cordolo e il selciato della strada, ognuno al punto giusto della sua toppa, così continua il pezzo vicino."""
    m = Pezzo('amb_bab_passaggio')
    u = m.r.randint(0, 32)
    blocco(m, 'terrazza', -8, -8, 8, -2, ('lastre', 0, 0), u)
    blocco(m, 'soglia', -8, -2, 8, 1, ('selciato_bordo', 0, 0), u)
    blocco(m, 'strada', -8, 1, 8, 8, ('selciato', 0, 9), u)
    m.pulisci(fondo=0)
    return m


def gradini_strada():
    """La scala di una strada, larga una cella, coi gradini dei pezzi di prima: sale di 1 m in 2 verso −Z, 4 alzate di 4 voxel
    e pedate di 8 di lastricato. L'origine è nella cella in cima, come `amb_bab_gradini`; tre in fila fanno una quota. La
    collisione è la rampa."""
    m = Pezzo('amb_bab_gradini_strada')
    for k in range(ALZATE):
        z1 = 24 - PEDATA * k
        alto = ALZATA * (k + 1)
        m.sc(f'gradino_{k + 1}', -8, 0, z1 - PEDATA, 16, alto, PEDATA,
             {'north': ('cornice', 0, 16 - alto), 'south': ('cornice', 0, 16 - alto), 'up': ('selciato', 0, 8 * (k % 2)),
              'down': 'lastre', 'west': ('blocchi', z1 - PEDATA + 8, 80 - alto), 'east': ('blocchi', 24 - z1, 80 - alto)})
    m.pulisci(fondo=0)
    m.rampa = (-8, 0, -8, 8, 16, 24)
    return m


def molo():
    """Una cella del molo: l'impavimentato di tavole da 0,75 a 1 m, si calpesta alla quota delle terrazze; sotto, due travi di
    noce lungo X e un palo per trave che scende un metro sotto la base, nell'acqua."""
    m = Pezzo('amb_bab_molo')
    m.sc('tavolato', -8, 12, -8, 16, 4, 16, {'lati': 'legno', 'up': ('molo', 0, 0), 'down': 'legno'})
    for lato, z in (('nord', -6), ('sud', 3)):
        m.sc(f'trave_{lato}', -8, 8, z, 16, 4, 3, 'noce')
        m.sc(f'palo_{lato}', -1.5, -16, z, 3, 24, 3, 'noce')
    m.pulisci(fondo=-16)
    m.ferma = [(-8, 12, -8, 8, 16, 8)]
    return m


def panchina(nome, schienale):
    """La panchina di pietra lunga due celle, verso +X: due piedi con la fascia di rosette, la seduta di lastra a 0,5 m. Quella
    con lo schienale lo ha verso +Z (contro un muro o un'aiuola), con la fascia blu davanti e la cimasa chiara."""
    m = Pezzo(nome)
    for lato, x in (('ovest', -5), ('est', 17)):
        m.sc(f'piede_{lato}', x, 0, -3, 4, 6, 6, {'lati': toppa_fascia(m), 'up': 'pietra', 'down': 'pietra'})
    z1 = 6 if schienale else 4
    m.sc('seduta', -7, 6, -4, 30, 2, 4 + z1, {'lati': 'cornice', 'up': 'lastre', 'down': 'pietra'})
    if schienale:
        m.sc('schienale', -7, 8, 3, 30, 10, 3, {'north': ('fascia', 0, 3), 'south': 'cornice', 'west': 'cornice', 'east': 'cornice',
                                                 'up': 'pietra', 'down': 'pietra'})
        m.sc('cimasa', -8, 18, 2, 32, 2, 5, CORNICE)
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -4, 23, 8, z1)] + ([(-8, 8, 2, 24, 20, 7)] if schienale else [])
    return m


def panchina_semplice():
    return panchina('amb_bab_panchina', False)


def panchina_schienale():
    return panchina('amb_bab_panchina_schienale', True)


ORLO = {'lati': 'cornice', 'up': 'blocchi', 'down': 'blocchi'}


def vasca(m, x0, z0, x1, z1, alto, muro=3, fondo=2):
    """Una vasca a pianta rettangolare: le sponde di pietra con la fascia blu e la cimasa, il fondo di mattonelle e il pelo
    dell'acqua 2 voxel sotto la cimasa (del pelo si vede solo la faccia di sopra)."""
    fascia = alto - 7
    for nome, a, b, c, d in (('nord', x0, z0, x1, z0 + muro), ('sud', x0, z1 - muro, x1, z1),
                             ('ovest', x0, z0 + muro, x0 + muro, z1 - muro), ('est', x1 - muro, z0 + muro, x1, z1 - muro)):
        m.muro(f'sponda_{nome}', a, 0, b, c - a, fascia, d - b, sopra='blu')
        m.sc(f'fascia_{nome}', a, fascia, b, c - a, 5, d - b, {'lati': ('fascia', 8, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('cimasa_nord', x0 - 1, fascia + 5, z0 - 1, x1 - x0 + 2, 2, muro + 1, ORLO)
    m.sc('cimasa_sud', x0 - 1, fascia + 5, z1 - muro, x1 - x0 + 2, 2, muro + 1, ORLO)
    m.sc('cimasa_ovest', x0 - 1, fascia + 5, z0 + muro, muro + 1, 2, z1 - z0 - 2 * muro, ORLO)
    m.sc('cimasa_est', x1 - muro, fascia + 5, z0 + muro, muro + 1, 2, z1 - z0 - 2 * muro, ORLO)
    m.sc('fondo', x0 + muro, 0, z0 + muro, x1 - x0 - 2 * muro, fondo, z1 - z0 - 2 * muro, 'blu')
    m.sc('pelo', x0 + muro, alto - 3, z0 + muro, x1 - x0 - 2 * muro, 1, z1 - z0 - 2 * muro, 'acqua')
    m.vuote('north', 'east', 'south', 'west', 'down')


def fontana():
    """La fontana grande da piazza, 3 × 3 celle (l'origine nella prima, verso +X e +Z; il centro è a 1 m da lei su X e su Z):
    la vasca alta 0,75 m con la fascia blu e la cimasa, il fusto di pietra con l'anello blu, la tazza di mattonelle orlata
    d'oro a 1,5 m che trabocca in quattro veli, e il getto che sale fino a 2,6 m. L'acqua è quella del ruscello."""
    m = Pezzo('amb_bab_fontana', acqua=True)
    vasca(m, -8, -8, 40, 40, 12)
    m.muro('fusto', 13, 2, 13, 6, 18, 6, sopra='pietra')
    m.sc('anello', 12.5, 10, 12.5, 7, 2, 7, 'blu')
    m.sc('tazza', 9, 20, 9, 14, 3, 14, {'lati': 'blu', 'up': 'blu', 'down': 'pietra'})
    m.sc('orlo', 8, 23, 8, 16, 1, 16, 'oro')
    m.sc('pelo_tazza', 9, 24, 9, 14, 1, 14, 'acqua')
    m.vuote('north', 'east', 'south', 'west', 'down')
    m.sc('bocca', 15, 25, 15, 2, 4, 2, 'oro')
    m.sc('getto', 15.5, 29, 15.5, 1, 11, 1, 'acqua')
    m.vuote('down')
    m.sc('ricaduta', 14.5, 40, 14.5, 3, 2, 3, 'schiuma')
    for nome, x, z, w, d in (('nord', 10, 7, 12, 1), ('sud', 10, 24, 12, 1), ('ovest', 7, 10, 1, 12), ('est', 24, 10, 1, 12)):
        m.sc(f'velo_{nome}', x, 10, z, w, 13, d, 'acqua')
        m.vuote('up', 'down')
    m.pulisci(fondo=0)
    m.ferma = [(-9, 0, -9, 41, 14, 41), (8, 14, 8, 24, 30, 24)]
    return m


def fontana_muro():
    """La fontana piccola a muro, una cella, il muro a +Z: la lastra con il riquadro di mattonelle blu orlato d'oro e la
    fascia di rosette, la bocca d'oro a 1,4 m da cui scende il filo d'acqua nella vaschetta alta 0,5 m."""
    m = Pezzo('amb_bab_fontana_muro', acqua=True)
    m.muro('lastra', -7, 0, 5, 14, 34, 3, sopra='pietra')
    m.sc('riquadro', -5, 10, 4, 10, 14, 1, 'blu')
    m.sc('cornice_riquadro', -6, 24, 3, 12, 1, 2, 'oro')
    m.sc('fascia', -7, 27, 4, 14, 5, 1, {'lati': ('fascia', 8, 5), 'up': 'blu', 'down': 'blu'})
    m.sc('cimasa', -8, 34, 3, 16, 2, 5, CORNICE)
    m.sc('bocca', -1, 20, -1, 2, 2, 5, 'oro')
    m.sc('filo', -0.5, 6, -0.5, 1, 14, 1, 'acqua')
    m.vuote('up', 'down')
    vasca(m, -6, -4, 6, 4, 8, muro=2)
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -5, 7, 8, 4), (-8, 0, 4, 8, 36, 8)]
    return m


# ---- la montagna: roccia, creste (SNZ-382) --------------------------------------------------------------------
# La città sulla montagna approvata il 18/12/2026 (sagoma di SNZ-363). La roccia del monte è arenaria ocra, morbida e
# pulita come la pietra della città, e sta in pochi pezzi grandi: una parete di 8 × 8 m è un modello solo. Ha la sua
# texture, `amb_babilonia_roccia.png`, perché la grana del monte va da un cubo all'altro su facce di 8 m che nell'atlante
# comune non ci stanno; ogni pezzo di roccia è comunque una superficie sola. Le celle sono quelle di genera_roccia.py: la
# roccia arretra dalla linea a strati e a chiazze, e le celle uguali si uniscono in cubi grandi.

ROCCIA = 'amb_babilonia_roccia'
ALTA_ROCCIA = 240          # la riga della texture da cui si conta l'altezza: la parete ricomincia ogni 128 righe
PASSO_ROCCIA = (8, 8, 4)


def rumore_tondo(seme, px, py, gx, gy):
    """Un rumore morbido, da 0 a 1, che ricomincia dopo `gx` in x e dopo `gy` in y."""
    valori = {}

    def punto(i, j):
        chiave = (i % (gx // px), j % (gy // py))
        if chiave not in valori:
            valori[chiave] = random.Random(f'{seme} {chiave}').random()
        return valori[chiave]

    def leggi(x, y):
        i, j = math.floor(x / px), math.floor(y / py)
        a, b = x / px - i, y / py - j
        a, b = a * a * (3 - 2 * a), b * b * (3 - 2 * b)
        return (punto(i, j) * (1 - a) + punto(i + 1, j) * a) * (1 - b) + (punto(i, j + 1) * (1 - a) + punto(i + 1, j + 1) * a) * b
    return leggi


def arenaria(w, h, toni, seme, giro_y=128, strati=True):
    """L'arenaria del monte: macchie larghe e morbide di toni vicini, coricate lungo gli strati, a quadretti di due texel,
    senza puntini a caso; ogni tanto il filo chiaro sul ciglio di uno strato e l'ombra sotto. Ricomincia dopo `w` in x e
    dopo `giro_y` in y, così una parete sopra l'altra non ha giunte."""
    largo, medio = rumore_tondo(seme, 32, 16, w, giro_y), rumore_tondo(seme + 1, 16, 8, w, giro_y)
    t = Toppa(w, h, toni[2])
    alto = len(toni) - 1
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            v = largo(x, y % giro_y) * 0.62 + medio(x, y % giro_y) * 0.38
            t.rett(x, y, 2, 2, toni[min(alto, max(0, round((v - 0.5) * 1.9 * alto + alto / 2)))])
    if strati:
        r = random.Random(seme + 2)
        for y0 in range(10, giro_y, 22):
            x = r.randint(0, w - 1)
            for _ in range(r.randint(3, 5)):
                lungo, quota = r.randint(14, 40), y0 + r.randint(-3, 3)
                for k in range(lungo):
                    for y in range(quota, h, giro_y):
                        t.punto((x + k) % w, y, toni[alto])
                        if y + 1 < h:
                            t.punto((x + k) % w, y + 1, toni[1])
                x += lungo + r.randint(6, 20)
    return t


def ciuffi(w, h, seme):
    """L'erba sulle cenge del monte: il prato morbido a macchie, coi ciuffi chiari."""
    g = T['bab prato']
    gr = rumore_tondo(seme, 16, 16, w, h)
    t = Toppa(w, h, g[2])
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            t.rett(x, y, 2, 2, g[1 + min(2, int(gr(x, y) * 3))])
    for j in range(0, h, 4):
        for i in range(0, w, 4):
            x = (i + 2 * (j // 4 % 2)) % w
            t.punto(x, j, g[4])
            t.punto(x, j + 1, g[3])
    return t


TOPPE_ROCCIA = {}


def pezzo_roccia(nome):
    """Un pezzo sulla texture della roccia: la parete (128 × 240), il sopra, il sotto e l'erba delle cenge."""
    if not TOPPE_ROCCIA:
        c = T['bab roccia']
        TOPPE_ROCCIA.update({'parete': arenaria(128, ALTA_ROCCIA, c, 8211), 'sopra': arenaria(64, 64, c[2:], 8212, 64, False),
                             'sotto': arenaria(64, 64, c[:4], 8213, 64, False), 'erba': ciuffi(64, 64, 8214)})
    m = PezzoConca(nome, 256, 256, ROCCIA)
    for voce, t in TOPPE_ROCCIA.items():
        m.toppa(voce, t)
    return m


def onda(u, u0, u1, k, ampia):
    """Una linea che ondeggia fra u0 e u1 e torna a zero ai due capi: due pezzi vicini si toccano alla stessa quota."""
    return ampia * math.sin(math.pi * k * (u - u0) / (u1 - u0))


def campana(u, u0, u1):
    """Da 0 ai capi a 1 nel mezzo, morbida."""
    a = min(1.0, max(0.0, (u - u0) / (u1 - u0)))
    return math.sin(math.pi * a) ** 0.7


# Le quote degli strati della parete e quanto arretra ognuno: a piede e in cima arretra uguale, così una parete sopra
# l'altra combacia; lo strato di mezzo più indietro fa la cengia sotto e lo sbalzo sopra.
STRATI_ROCCIA, ARRETRA_ROCCIA = (34, 70, 104), (6, 15, 9, 6)


class Profilo:
    """Quanto la faccia di una parete di roccia sta dietro la sua linea, lungo u da u0 a u1 e in altezza da 0 a 128. Ai capi e
    in cima e a piede il profilo è lo stesso per tutte le varianti: le pareti si accostano e si impilano senza giunte."""

    def __init__(self, seme, u0, u1, onde=(1, 2, 3)):
        r = random.Random(seme)
        self.u0, self.u1 = u0, u1
        self.linee = [(q, r.choice(onde) * r.choice((1, -1)), r.randint(6, 12)) for q in STRATI_ROCCIA]
        self.chiazze = []
        y = 6
        while y < 124:
            u = u0 + r.randint(4, 18)
            while u < u1:
                self.chiazze.append((u, y + r.randint(-6, 6), r.choice((-5, -3, 0, 3, 6, 9))))
                u += r.choice((14, 22, 30))
            y += r.choice((14, 20, 26))

    def arretra(self, u, y):
        strato = sum(y > q + onda(u, self.u0, self.u1, k, a) for q, k, a in self.linee)
        vicina = min(self.chiazze, key=lambda c: ((u - c[0]) + 0.5 * (y - c[1])) ** 2 * 0.5 + (y - c[1]) ** 2)
        scarto = vicina[2] * campana(u, self.u0, self.u1) * campana(y, 0, 128)
        return min(30, max(2, ARRETRA_ROCCIA[strato] + scarto))


def sopra_roccia(seme):
    """Sulle cenge fonde almeno mezzo metro, a tratti, l'erba; sul resto la roccia."""
    def quale(x, y, z, fonda):
        return 'erba' if fonda >= 8 and random.Random(f'{seme} {x // 24} {y}').random() < 0.55 else 'sopra'
    return quale


def roccia():
    """Una cella di roccia da legenda, 1 m, al posto di `contenimento`: la cella piena con tre balze sui fianchi (−Z e −X;
    girata, fa gli altri lati). Ferma come una cella piena."""
    m = pezzo_roccia('amb_bab_roccia')

    def fianchi(x0, y0, z0, x1, y1, z1):
        return {'north': ('parete', (64 - x1) % 128, 112 - y1), 'south': ('parete', (64 + x0) % 128, 112 - y1),
                'west': ('parete', (64 + z0) % 128, 112 - y1), 'east': ('parete', (64 - z1) % 128, 112 - y1),
                'up': ('sopra', (x0 + 10) % 40, (z0 + 10) % 40), 'down': ('sotto', (x0 + 10) % 40, (z0 + 10) % 40)}
    m.cubo('cella', (-8, 0, -8), (8, 16, 8), fianchi(-8, 0, -8, 8, 16, 8))
    for nome, da, a in (('balza_nord', (-6, 3, -10), (3, 9, -8)), ('balza_nord_alta', (0, 10, -9), (7, 15, -8)),
                        ('balza_ovest', (-10, 7, -3), (-8, 13, 6))):
        m.cubo(nome, da, a, fianchi(*da, *a))
    m.pulisci(fondo=0)
    return m


def parete_roccia(nome, seme, onde):
    """Una parete di roccia, 8 m per 8 m, profonda 4: la faccia a −Z, che arretra dalla linea (z = 0) a strati e a chiazze,
    con le cenge erbose e gli sbalzi. La scatola è [-4, 0, 0, 4, 8, 4]. Il retro non si disegna: sta contro il monte."""
    m = pezzo_roccia(nome)
    p = Profilo(seme, -64, 64, onde)
    celle = piene_di(lambda x, y, z: z > p.arretra(x, y), (-64, 64), (0, 128), (0, 64), PASSO_ROCCIA)
    masse(m, 'massa', celle, PASSO_ROCCIA, sopra_roccia(seme), ALTA_ROCCIA, senza=('south',))
    m.ferma = [(-64, 0, 0, 64, 128, 64)]
    return m


def roccia_parete():
    return parete_roccia('amb_bab_roccia_parete', 8221, (1, 2))


def roccia_parete_b():
    return parete_roccia('amb_bab_roccia_parete_b', 8222, (2, 3))


def roccia_parete_c():
    return parete_roccia('amb_bab_roccia_parete_c', 8223, (1, 3))


def roccia_angolo_fuori():
    """Lo spigolo del monte, 4 × 8 × 4 m: la roccia nel quadrato x da −2 a 2 m e z da 0 a 4, con le facce a −Z e a −X e lo
    spigolo smussato. A est continua una parete con la linea a z = 0, a nord una girata con la linea a x = −2 m."""
    m = pezzo_roccia('amb_bab_roccia_angolo_fuori')
    sud, ovest = Profilo(8231, -96, 32), Profilo(8232, 0, 128)

    def roccia_qui(x, y, z):
        return z > sud.arretra(x, y) and x + 32 > ovest.arretra(64 - z, y) and (x + 32) + z > 14 + 6 * math.sin(y / 20)
    celle = piene_di(roccia_qui, (-32, 32), (0, 128), (0, 64), PASSO_ROCCIA)
    masse(m, 'massa', celle, PASSO_ROCCIA, sopra_roccia(8231), ALTA_ROCCIA)
    m.ferma = [(-32, 0, 0, 32, 128, 64)]
    return m


def roccia_angolo_dentro():
    """L'angolo rientrante, 4 × 8 × 4 m: la roccia nel quadrato x da −2 a 2 m e z da 0 a 4 con la faccia a −Z, che a est
    continua in una parete; a ovest, dove la linea gira verso −Z (la roccia a x < −2 m), la piega è riempita di roccia
    arrotondata, fino a un metro e mezzo davanti alla linea."""
    m = pezzo_roccia('amb_bab_roccia_angolo_dentro')
    sud = Profilo(8233, -96, 32)

    def roccia_qui(x, y, z):
        if z >= 0:
            return z > sud.arretra(x, y)
        return (x + 32) + (-z) * 1.2 < 18 + 6 * math.sin(y / 17)
    celle = piene_di(roccia_qui, (-32, 32), (0, 128), (-24, 64), PASSO_ROCCIA)
    masse(m, 'massa', celle, PASSO_ROCCIA, sopra_roccia(8233), ALTA_ROCCIA)
    m.ferma = [(-32, 0, 0, 32, 128, 64), (-32, 0, -8, -24, 128, 0)]
    return m


def roccia_cima():
    """La chiusura irregolare in cima a una parete, 8 × 3 × 4 m: a piede la faccia è quella delle pareti, poi la roccia
    sale a punte e a gobbe fra 1 e 3 m e si ritira salendo. Da sola, è una cresta bassa sul bordo. Ferma, metro per metro,
    fino alla cima più bassa di quel metro."""
    m = pezzo_roccia('amb_bab_roccia_cima')
    p = Profilo(8241, -64, 64, (1, 2))
    gobbe = rumore_tondo(8242, 32, 16, 256, 256)

    def cima(x, z):
        return 20 + 28 * gobbe(x + 64, z) * campana(x, -80, 80) ** 0.4 - max(0, z - 40) * 0.3

    def roccia_qui(x, y, z):
        return z > p.arretra(x, y) + y * 0.25 and y < cima(x, z)
    celle = piene_di(roccia_qui, (-64, 64), (0, 48), (0, 64), PASSO_ROCCIA)
    masse(m, 'massa', celle, PASSO_ROCCIA, sopra_roccia(8241), ALTA_ROCCIA)
    for i in range(8):
        colonne = [(a, k) for a in (2 * i - 8, 2 * i - 7) for k in range(4, 16)]
        alto = min(8 * (1 + max((j for (a, j, k) in celle if (a, k) == c), default=-1)) for c in colonne)
        if alto > 0:
            m.ferma.append((-64 + 16 * i, 0, 0, -48 + 16 * i, alto, 64))
    return m


def cresta(nome, seme, cime):
    """Una cresta di roccia nuda dietro la città, sopra i 31 m: niente bosco né neve, l'erba solo sulle balze basse. Larga
    40 m, alta 30-45, da 4 m dietro la linea. Un'unità vale 25 cm, come crinale e vette, perché materiali/vetta.tres la
    disegna quattro volte più grande; non ferma niente e non fa ombra."""
    m = pezzo_roccia(nome)
    rilievo(m, cime, 160, 64, 16, 8, seme, lambda x, y, z, fonda: 'erba' if fonda >= 16 and y < 48 else 'sopra', 14)
    return m


def cresta_a():
    return cresta('amb_bab_cresta_a', 8251, ((-30, 40, 176, 1.7, 1.9), (30, 34, 140, 1.4, 1.6), (2, 20, 104, 1.1, 1.3)))


def cresta_b():
    return cresta('amb_bab_cresta_b', 8252, ((24, 44, 168, 1.8, 1.7), (-34, 36, 124, 1.3, 1.5), (-2, 22, 96, 1.0, 1.2)))


# ---- le piazze sospese: pilastri, archi, mensole, solette (SNZ-382) ----------------------------------------------
# Un pilastro da 10-15 m è la base (1 m), due o tre pilastri (5 m l'uno) e il capitello (0,5 m): la cima del capitello è a
# mezza cella, e lì comincia l'arco, alto 2,5 m, che finisce a filo con la base della cella della piazza.

def fetta(m, nome, x, y, z, w, h, d, cima, sopra='lastre'):
    """Un tratto di muratura i cui corsi continuano da un tratto all'altro: le facce in piedi prendono la toppa dal posto
    (x, z) e contano l'altezza da `cima`."""
    u, v = (x % 64 if x % 64 + w <= 64 else 0), cima - y - h
    s = z % 64 if z % 64 + d <= 64 else 0
    m.sc(nome, x, y, z, w, h, d, {'north': ('blocchi', u, v), 'south': ('blocchi', u, v), 'west': ('blocchi', s, v),
                                 'east': ('blocchi', s, v), 'up': sopra, 'down': sopra})


def pilastro():
    """Il fusto del pilastro, 1 × 5 × 1 m: pietre a corsi, un anello di mattonelle a metà. Si impila senza giunte."""
    m = Pezzo('amb_bab_pilastro')
    m.muro('fusto', -7, 0, -7, 14, 80, 14, sopra='pietra')
    m.sc('anello', -7.5, 38, -7.5, 15, 4, 15, 'blu')
    m.pulisci(fondo=0)
    m.ferma = [(-7, 0, -7, 7, 80, 7)]
    return m


def pilastro_base():
    """Il plinto, 1,5 × 1 × 1,5 m: lo zoccolo, il dado e il filo di mattonelle sotto il fusto."""
    m = Pezzo('amb_bab_pilastro_base')
    m.sc('zoccolo', -12, 0, -12, 24, 8, 24, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
    m.muro('dado', -10, 8, -10, 20, 5, 20, sopra='pietra')
    m.sc('filo', -10.5, 13, -10.5, 21, 3, 21, {'lati': 'blu', 'up': 'pietra', 'down': 'blu'})
    m.pulisci(fondo=0)
    m.ferma = [(-12, 0, -12, 12, 16, 12)]
    return m


def pilastro_capitello():
    """Il capitello, 1,5 × 0,5 × 1,5 m: il collarino d'oro, la fascia di rosette e l'abaco su cui posa l'arco."""
    m = Pezzo('amb_bab_pilastro_capitello')
    m.sc('collarino', -8, 0, -8, 16, 2, 16, 'oro')
    m.sc('fascia', -10, 2, -10, 20, 4, 20, {'lati': ('fascia', 8, 6), 'up': 'blu', 'down': 'blu'})
    m.sc('abaco', -12, 6, -12, 24, 2, 24, CORNICE)
    m.pulisci()
    m.ferma = [(-12, 0, -12, 12, 8, 12)]
    return m


def arco():
    """L'arco fra due pilastri, sotto la lastra della piazza: interasse 6 m (la luce è di 5), alto 2,5 m, profondo 1.
    L'origine è sull'asse del pilastro di sinistra e l'arco va verso +X; comincia a mezzo metro (la cima del capitello) e
    finisce a 3 m, a filo con la base della cella sopra. L'intradosso è un arco ribassato a fette di 4 voxel, con la ghiera
    di mattonelle davanti e dietro; in cima la fascia di rosette. Fermano solo i rinfianchi."""
    m = Pezzo('amb_bab_arco')
    raggio = (40 ** 2 + 28 ** 2) / (2 * 28)
    for i, x in enumerate(range(0, 96, 4)):
        luce = 8 <= x < 88
        sotto = math.ceil(36 - raggio + math.sqrt(raggio ** 2 - (x + 2 - 48) ** 2)) if luce else 8
        fetta(m, f'arco_{i + 1}', x, sotto, -8, 4, 48 - sotto, 16, 48)
        if luce:
            for lato, z in (('nord', -9), ('sud', 8)):
                m.sc(f'ghiera_{lato}_{i + 1}', x, sotto, z, 4, 3, 1, 'blu')
    for lato, z in (('nord', -9), ('sud', 8)):
        for k in range(2):
            m.sc(f'fascia_{lato}_{k + 1}', 48 * k, 40, z, 48, 8, 1, {'lati': ('fascia', 0, 4), 'up': 'blu', 'down': 'blu'})
    m.pulisci()
    m.ferma = [(0, 8, -8, 12, 48, 8), (84, 8, -8, 96, 48, 8)]
    return m


def mensola():
    """La mensola che regge lo sbalzo, contro la parete (a +Z): una costola a gradini larga 1 m, alta 3, che sporge 4 m verso
    −Z; la cima, una lastra con la cornice, a filo con la base della cella sopra. In punta il pendente d'oro."""
    m = Pezzo('amb_bab_mensola')
    scatole = []
    for k in range(8):
        z0 = -56 + 8 * k
        alto = round(44 * (k + 1) / 8)
        m.sc(f'costola_{k + 1}', -6, 44 - alto, z0, 12, alto, 8,
             {'north': ('blocchi', 26, 44 - alto), 'south': ('blocchi', 26, 44 - alto), 'west': ('blocchi', z0 + 56, 44 - alto),
              'east': ('blocchi', -z0, 44 - alto), 'up': 'pietra', 'down': 'pietra'})
        scatole.append((-6, 44 - alto, z0, 6, 44, z0 + 8))
    for lato, x in (('ovest', -7), ('est', 6)):
        m.sc(f'filo_{lato}', x, 38, -56, 1, 2, 64, 'blu')
    for k in range(2):
        m.sc(f'cima_{k + 1}', -8, 44, -56 + 32 * k, 16, 4, 32, {'lati': 'cornice', 'up': 'lastre', 'down': 'pietra'})
    m.sc('pendente', -2, 35, -57, 4, 4, 4, 'oro')
    m.sc('borchia', -1, 33, -56.5, 2, 2, 2, 'oro')
    m.pulisci()
    m.ferma = [(-8, 44, -56, 8, 48, 8)] + scatole
    return m


def soletta(nome, toppa):
    """Una cella della piazza a sbalzo: sopra come il lastricato (o il mosaico), i fianchi di pietre a corsi e il sotto
    rifinito a conci, perché dal basso si vede."""
    m = Pezzo(nome)
    m.sc('soletta', -8, 0, -8, 16, 16, 16,
         {'north': ('blocchi', 8, 64), 'south': ('blocchi', 24, 64), 'west': ('blocchi', 8, 64), 'east': ('blocchi', 24, 64),
          'up': (toppa, 0, 0), 'down': ('blocchi', 40, 40)})
    m.pulisci()
    return m


def soletta_piana():
    return soletta('amb_bab_soletta', 'selciato')


def soletta_mosaico():
    return soletta('amb_bab_soletta_mosaico', 'mosaico')


def soletta_bordo():
    """Il bordo della piazza verso il vuoto, a −Z, come bab_terrazza_bordo: sotto il lastricato la fascia blu con le rosette,
    la cornice che sporge e, sotto, il gocciolatoio col filo d'oro, che si vede dalla valle."""
    m = Pezzo('amb_bab_soletta_bordo')
    m.sc('anima', -8, 0, -7, 16, 16, 15, {'north': ('blocchi', 8, 64), 'south': ('blocchi', 24, 64), 'west': ('blocchi', 8, 64),
                                          'east': ('blocchi', 24, 64), 'up': ('selciato', 0, 1), 'down': ('blocchi', 40, 40)})
    m.muro('pelle', -8, 0, -8, 16, 6, 1)
    m.sc('fascia', -8, 6, -8, 16, 8, 1, {'lati': toppa_fascia(m), 'up': 'blu', 'down': 'blu'})
    m.sc('cornice', -8, 14, -9, 16, 2, 2, CORNICE)
    m.sc('gocciolatoio', -8, -2, -9, 16, 2, 3, CORNICE)
    m.sc('filo_oro', -8, 0, -9, 16, 1, 1, 'oro')
    m.pulisci()
    return m


# ---- la città scavata nella roccia: facciate (SNZ-382) -----------------------------------------------------------
# Le facciate sono murature nel fianco del monte: la roccia (le pareti) a +Z e ai lati, il davanti a −Z. L'origine è nella
# prima cella e vanno verso +X, come portale e porta.

def cornice_alta(m, x0, larga, y):
    """La cornice che sporge in cima, in tratti di al più 33 voxel."""
    pezzi = math.ceil(larga / 33)
    for k in range(pezzi):
        a, b = x0 + larga * k // pezzi, x0 + larga * (k + 1) // pezzi
        m.sc(f'cornice_{k + 1}', a, y, -9, b - a, 4, 17, CORNICE)


def facciata_portale():
    """La facciata con il portale, 4 × 6 m, spessa 1: il vano di 2 × 3,5 m nel mezzo, attraversabile, con gli stipiti e
    l'architrave di mattonelle blu orlati d'oro; sopra il riquadro con le rosette e la cornice. Ferma come bab_porta."""
    m = Pezzo('amb_bab_facciata_portale')
    for lato, x in (('ovest', -8), ('est', 40)):
        for k, (y, h) in enumerate(((0, 48), (48, 44))):
            m.muro(f'pilone_{lato}_{k + 1}', x, y, -6, 16, h, 14)
    m.muro('sopra_vano', 8, 56, -6, 32, 36, 14)
    for lato, x in (('ovest', 4), ('est', 40)):
        m.sc(f'stipite_{lato}', x, 0, -7, 4, 60, 1, 'blu')
        m.sc(f'filo_{lato}', x - 1 if lato == 'ovest' else x + 4, 0, -7, 1, 61, 1, 'oro')
    m.sc('architrave', 8, 56, -7, 32, 4, 1, 'blu')
    m.sc('filo_sopra', 4, 60, -7, 40, 1, 1, 'oro')
    riquadro(m, 'riquadro', 12, 67, 24, 18)
    for i, x in enumerate((17, 23, 29)):
        m.sc(f'rosetta_{i + 1}', x, 75, -8, 2, 2, 1, 'oro')
    cornice_alta(m, -9, 66, 92)
    m.pulisci(fondo=0)
    m.ferma = [(-9, 0, -9, 8, 96, 8), (40, 0, -9, 57, 96, 8), (8, 56, -9, 40, 96, 8)]
    return m


def facciata_finestre():
    """La facciata con due finestre, 4 × 3 m, spessa 1: le finestre di 1 × 1,5 m col fondo d'ombra, la cornice di mattonelle
    e il davanzale che sporge; sopra una rosetta, in cima la cornice. Ferma come un muro, anche la camera."""
    m = Pezzo('amb_bab_facciata_finestre')
    m.muro('zoccolo', -8, 0, -6, 64, 12, 14)
    m.muro('fascia_alta', -8, 36, -6, 64, 8, 14)
    for i, (x, w) in enumerate(((-8, 8), (16, 16), (48, 8))):
        m.muro(f'pila_{i + 1}', x, 12, -6, w, 24, 14)
    for i, x in enumerate((0, 32)):
        m.sc(f'ombra_{i + 1}', x, 12, 2, 16, 24, 6, 'buio')
        m.sc(f'davanzale_{i + 1}', x - 1, 11, -9, 18, 2, 5, {'lati': 'cornice', 'up': 'pietra', 'down': 'pietra'})
        m.sc(f'stipite_ovest_{i + 1}', x - 2, 12, -7, 2, 26, 1, 'blu')
        m.sc(f'stipite_est_{i + 1}', x + 16, 12, -7, 2, 26, 1, 'blu')
        m.sc(f'architrave_{i + 1}', x, 36, -7, 16, 2, 1, 'blu')
        m.sc(f'rosetta_{i + 1}', x + 7, 39, -7, 2, 2, 1, 'oro')
    cornice_alta(m, -9, 66, 44)
    m.pulisci(fondo=0)
    m.ferma = [(-9, 0, -9, 57, 48, 8)]
    return m


def facciata_loggia():
    """La loggia di una sala che si affaccia sul vuoto, 6 × 4 m, spessa 1: tre aperture ad arco a tutto sesto su due colonne
    coi capitelli d'oro, la ghiera di mattonelle, il parapetto di 1 m in ogni apertura, la fascia di rosette e la cornice.
    Fermano i piloni, le colonne, la fascia sopra gli archi e i parapetti; la camera passa dalle aperture."""
    m = Pezzo('amb_bab_facciata_loggia')
    aperture = (0, 29, 58)
    m.muro('pilone_ovest', -8, 0, -6, 8, 52, 14)
    m.muro('pilone_est', 80, 0, -6, 8, 52, 14)
    for i, x in enumerate((22, 51)):
        m.muro(f'colonna_{i + 1}', x, 0, -4, 7, 38, 8, sopra='pietra')
        m.sc(f'capitello_{i + 1}', x - 0.5, 38, -4.5, 8, 2, 9, 'oro')
        m.muro(f'imposta_{i + 1}', x, 40, -6, 7, 12, 14)
    for i, a in enumerate(aperture):
        for k, x in enumerate(range(a, a + 22, 2)):
            sotto = math.ceil(40 + math.sqrt(max(0.0, 11 ** 2 - (x + 1 - a - 11) ** 2)))
            if sotto < 52:
                fetta(m, f'arco_{i + 1}_{k + 1}', x, sotto, -6, 2, 52 - sotto, 14, 64)
                m.sc(f'ghiera_{i + 1}_{k + 1}', x, sotto, -7, 2, 2, 1, 'blu')
        m.muro(f'parapetto_{i + 1}', a, 0, -4, 22, 14, 6, sopra='pietra')
        m.sc(f'cimasa_{i + 1}', a, 14, -5, 22, 2, 8, 'cornice')
    for k in range(2):
        m.muro(f'fascia_alta_{k + 1}', -8 + 48 * k, 52, -6, 48, 10, 14)
        m.sc(f'fascia_{k + 1}', -8 + 48 * k, 53, -7, 48, 8, 1, {'lati': ('fascia', 0, 4), 'up': 'blu', 'down': 'blu'})
        m.sc(f'cornice_{k + 1}', -9 + 49 * k, 62, -9, 49, 2, 17, CORNICE)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -9, 0, 64, 8), (80, 0, -9, 88, 64, 8), (22, 0, -6, 29, 64, 8), (51, 0, -6, 58, 64, 8), (-8, 40, -9, 88, 64, 8)]
    m.ferma += [(a, 0, -5, a + 22, 16, 3) for a in aperture]
    return m


# ---- i muretti con gli angoli, i capi dei parapetti (SNZ-382) ----------------------------------------------------
# Il muretto è alto 0,625 m e spesso 0,5, sul mezzo della cella: si salta e ferma la camera. Gli angoli e la T hanno i
# bracci a −X e a −Z, a filo del dritto: i pezzi si chiudono senza sovrapporsi e senza buchi. Tutti hanno la stessa sezione
# del dritto, senza dadi né gradini: le pietre, il filo blu e la cimasa girano l'angolo uguali. Il filo e la cimasa hanno il
# ritaglio fisso, e ogni faccia comincia su un multiplo di 4 voxel: le mattonelle del filo (4 texel) e le fasce della
# cimasa combaciano da un pezzo all'altro e sullo spigolo (commento 2803 della persona).

MURETTO = 10  # l'altezza, in voxel: le pietre fino a 6, il filo blu fino a 8, la cimasa fino a 10
FILO = ('blu', 0, 0)
CIMASA = {'lati': ('cornice', 0, 0), 'up': 'pietra', 'down': 'pietra'}


def braccio(m, nome, x0, z0, x1, z1, cx0, cz0, cx1, cz1):
    """Un tratto di muretto: le pietre, il filo di mattonelle e la cimasa chiara, che sporge di un voxel sui fianchi lunghi
    (cx, cz)."""
    m.muro(f'pietre_{nome}', x0, 0, z0, x1 - x0, 6, z1 - z0, sopra='pietra')
    m.sc(f'filo_{nome}', x0, 6, z0, x1 - x0, 2, z1 - z0, FILO)
    m.sc(f'cimasa_{nome}', cx0, 8, cz0, cx1 - cx0, 2, cz1 - cz0, CIMASA)


def muretto():
    """Un metro di muretto dritto, lungo X."""
    m = Pezzo('amb_bab_muretto')
    braccio(m, 'dritto', -8, -4, 8, 4, -8, -5, 8, 5)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -4, 8, MURETTO, 4)]
    return m


def muretto_angolo(nome):
    """L'angolo a L di due dritti: il braccio da −X arriva fino al fianco del braccio da −Z, e la cimasa sporge di un voxel
    anche sui due lati esterni dello spigolo."""
    m = Pezzo(nome)
    braccio(m, 'ovest', -8, -4, 4, 4, -8, -5, 5, 5)
    braccio(m, 'nord', -4, -8, 4, -4, -5, -8, 5, -5)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -4, 4, MURETTO, 4), (-4, 0, -8, 4, MURETTO, -4)]
    return m


def muretto_angolo_fuori():
    """L'angolo: un braccio da −X e uno da −Z che si incontrano nel mezzo della cella."""
    return muretto_angolo('amb_bab_muretto_angolo')


def muretto_angolo_dentro():
    """L'angolo rientrante: il muretto sta sul mezzo della cella, quindi è lo stesso angolo a L, col suo nome per il livello."""
    return muretto_angolo('amb_bab_muretto_angolo_dentro')


def muretto_fine():
    """La testata: il muretto arriva da −X e finisce a 4 voxel oltre il mezzo della cella, dove finirebbe il lato di un
    angolo; la cimasa gira anche sulla testa."""
    m = Pezzo('amb_bab_muretto_fine')
    braccio(m, 'ovest', -8, -4, 4, 4, -8, -5, 5, 5)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -4, 4, MURETTO, 4)]
    return m


def muretto_t():
    """L'incrocio a T: il dritto lungo X e il braccio da −Z."""
    m = Pezzo('amb_bab_muretto_t')
    braccio(m, 'dritto', -8, -4, 8, 4, -8, -5, 8, 5)
    braccio(m, 'nord', -4, -8, 4, -4, -5, -8, 5, -5)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -4, 8, MURETTO, 4), (-4, 0, -8, 4, MURETTO, -4)]
    return m


def tratto_parapetto(m, nome, x0, z0, x1, z1, cx0, cz0, cx1, cz1):
    """Un tratto di bab_parapetto: pietre, la fascia di rosette, la cimasa."""
    m.muro(f'pietre_{nome}', x0, 0, z0, x1 - x0, 9, z1 - z0, sopra='pietra')
    m.sc(f'fascia_{nome}', x0, 9, z0, x1 - x0, 5, z1 - z0, {'lati': ('fascia', 8, 5), 'up': 'blu', 'down': 'blu'})
    m.sc(f'cimasa_{nome}', cx0, 14, cz0, cx1 - cx0, 2, cz1 - cz0, 'cornice')


def parapetto_angolo_dentro():
    """L'angolo rientrante del parapetto, coi bracci di bab_parapetto_angolo (da −X e da +Z) ma senza pilastrino."""
    m = Pezzo('amb_bab_parapetto_angolo_dentro')
    tratto_parapetto(m, 'ovest', -8, -3, 3, 3, -8, -4, 4, 4)
    tratto_parapetto(m, 'sud', -3, 3, 3, 8, -4, 4, 4, 8)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -4, 4, 16, 4), (-4, 0, 4, 4, 16, 8)]
    return m


def parapetto_fine():
    """Il capo del parapetto: il tratto da −X che finisce nel pilastrino col pomo d'oro, come quello dell'angolo."""
    m = Pezzo('amb_bab_parapetto_fine')
    m.muro('pilastrino', -4, 0, -4, 8, 16, 8, sopra='pietra')
    m.sc('cappello', -5, 16, -5, 10, 2, 10, 'cornice')
    m.sc('pomo', -2, 18, -2, 4, 2, 4, 'oro')
    tratto_parapetto(m, 'ovest', -8, -3, -4, 3, -8, -4, -4, 4)
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -4, 4, 20, 4)]
    return m


# ---- il ponte largo, il soffitto, i gradini pieni, il pieno (SNZ-382) --------------------------------------------

def ponte_largo():
    """Il ponte ad arco largo 4 m: lungo 5 m verso +X come bab_ponte (spalle di 1 m, arco di 3), largo 4 verso +Z, il piano a
    3 m e i parapetti solo sui due lati lunghi. Al posto di due bab_ponte affiancati, che avevano un muretto nel mezzo."""
    m = Pezzo('amb_bab_ponte_largo')
    for h, z in enumerate((-8, 24)):
        for lato, x in (('ovest', -8), ('est', 56)):
            m.muro(f'spalla_{lato}_{h + 1}', x, 0, z, 16, 40, 32, sopra='pietra')
        for i, x in enumerate(range(8, 56, 4)):
            sotto = math.ceil(8 + math.sqrt(26 ** 2 - (x + 2 - 32) ** 2))
            m.muro(f'arco_{h + 1}_{i + 1}', x, sotto, z, 4, 40 - sotto, 32, sopra='lastre')
        for c in range(5):
            x = -8 + 16 * c
            m.sc(f'piano_{h + 1}_{c + 1}', x, 40, z, 16, 8, 32, {'north': toppa_fascia(m), 'south': toppa_fascia(m), 'east': 'blu',
                                                                'west': 'blu', 'up': ('lastre', 0, 0), 'down': 'lastre'})
    for c in range(5):
        x = -8 + 16 * c
        for lato, z in (('nord', -8), ('sud', 53)):
            m.muro(f'parapetto_{lato}_{c + 1}', x, 48, z, 16, 10, 3, sopra='pietra')
            m.sc(f'cimasa_{lato}_{c + 1}', x, 58, z - 1, 16, 2, 5, 'cornice')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -8, 8, 48, 56), (56, 0, -8, 72, 48, 56), (8, 34, -8, 56, 48, 56), (-8, 48, -9, 72, 60, -4), (-8, 48, 52, 72, 60, 57)]
    return m


def soffitto():
    """Il tetto piano di un edificio: sopra come bab_terrazza, sotto l'intonaco chiaro a lacunari col filo blu e la borchia
    d'oro, che dall'interno si vede (bab_terrazza da sotto non ha la faccia)."""
    m = Pezzo('amb_bab_soffitto')
    m.muro('soffitto', -8, 0, -8, 16, 16, 16)
    m.cubi[-1]['faces']['up'] = m.uv('lastre', 0, 0, 16, 16)
    m.cubi[-1]['faces']['down'] = m.uv('intonaco', 0, 0, 16, 16)
    m.pulisci()
    return m


def gradini_pieno():
    """Come bab_gradini (larghi 3 m, salgono di 1 m in 2 verso −Z), ma pieni: i fianchi e il retro a conci e il sotto chiuso,
    così su bab_roccia o bab_pieno, o lungo una parete, non resta niente di vuoto né di sospeso."""
    m = Pezzo('amb_bab_gradini_pieno')
    for k in range(ALZATE):
        z1 = 24 - PEDATA * k
        alto = ALZATA * (k + 1)
        m.sc(f'gradino_{k + 1}', -8, 0, z1 - PEDATA, 48, alto, PEDATA,
             {'north': ('cornice', 0, 16 - alto), 'south': ('blocchi', 0, 80 - alto), 'up': 'lastre', 'down': ('blocchi', 0, 40),
              'west': ('blocchi', z1, 80 - alto), 'east': ('blocchi', 24 - z1, 80 - alto)})
    m.pulisci()
    m.rampa = (-8, 0, -8, 40, 16, 24)
    return m


def pieno():
    """Una cella piena di conci d'arenaria, per il pieno sotto scale e piazze dove non c'è roccia. I corsi continuano da una
    cella all'altra; si vede da ogni lato, anche da sotto."""
    m = Pezzo('amb_bab_pieno')
    blocco(m, 'pieno', -8, -8, 8, 8, 'lastre')
    m.pulisci()
    return m


# ---- il verde nuovo: prato, aiuole, alberelli, cipresso, siepe, ricadenti, cespugli (SNZ-382) --------------------
# La persona, 18/12/2026: «sistemiamo anche la texture dell'erba, i giardini pensili fatti così sono soltanto tanti vasi
# sui tetti, mancano di piante alte prato varietà».

def prato_cella():
    """Una cella di prato, al posto di terreno_erba: il prato pulito sopra, che si ripete senza giunte, e sui fianchi la
    frangia d'erba sulla terra."""
    m = Pezzo('amb_bab_prato')
    m.sc('prato', -8, 0, -8, 16, 16, 16, {'lati': ('prato_lato', 0, 0), 'up': ('prato', 0, 0), 'down': ('zolla', 0, 0)})
    m.pulisci(fondo=0)
    return m


def aiuola(nome, nord, ovest):
    """La terra di un'aiuola, una cella al posto del pavimento; col bordo, il cordolo di pietra col filo blu che sale di un
    ottavo di metro sul lato −Z (e −X, per l'angolo). Le piante si posano sopra."""
    m = Pezzo(nome)
    x0, z0 = (-5 if ovest else -8), (-5 if nord else -8)
    m.sc('terra', x0, 0, z0, 8 - x0, 16, 8 - z0, {'lati': 'blocchi', 'up': ('zolla', x0 + 8, z0 + 8), 'down': 'lastre'})
    if nord:
        m.muro('cordolo_nord', -8, 0, -8, 16, 16, 3, sopra='pietra')
        m.sc('filo_nord', -8, 16, -8, 16, 2, 3, 'blu')
    if ovest:
        m.muro('cordolo_ovest', -8, 0, z0, 3, 16, 8 - z0, sopra='pietra')
        m.sc('filo_ovest', -8, 16, z0, 3, 2, 8 - z0, 'blu')
    m.pulisci(fondo=0)
    return m


def aiuola_terra():
    return aiuola('amb_bab_aiuola', False, False)


def aiuola_bordo():
    return aiuola('amb_bab_aiuola_bordo', True, False)


def aiuola_angolo():
    return aiuola('amb_bab_aiuola_angolo', True, True)


def chioma(m, nome, masse_foglie, toppa='foglie'):
    """Masse di foglie girate di qualche grado: (x, y, z, largo, alto, gradi)."""
    for i, (x, y, z, w, h, gradi) in enumerate(masse_foglie):
        m.sc(f'{nome}_{i + 1}', x - w / 2, y, z - w / 2, w, h, w, toppa, (0, gradi, 0), [x, y, z])


def frutti(m, seme, quanti, centro, raggio, y0, y1, toppa):
    """Frutti o fiori a cubetti attorno alla chioma."""
    r = random.Random(seme)
    for i in range(quanti):
        a = math.radians(360 * i / quanti + r.randint(-15, 15))
        fx, fz = mezzo(centro[0] + raggio * math.cos(a)), mezzo(centro[1] + raggio * math.sin(a))
        fy = r.randint(y0, y1)
        m.sc(f'frutto_{i + 1}', fx - 1, fy, fz - 1, 2, 2, 2, toppa, (0, r.randint(10, 70), 0), [fx, fy, fz])


def alberello_melograno():
    """L'alberello del giardino, 2,6 m: il fusto di noce che si apre in tre rami, la chioma tonda a masse e i frutti rossi."""
    m = Pezzo('amb_bab_alberello')
    m.sc('fusto', -1.5, 0, -1.5, 3, 18, 3, 'noce')
    for i, (gradi, piega) in enumerate(((20, 28), (140, 24), (260, 30))):
        m.sc(f'ramo_{i + 1}', -1, 16, -1, 2, 10, 2, 'noce', (piega, gradi, 0), [0, 16, 0])
    chioma(m, 'chioma', ((0, 22, 0, 18, 14, 10), (-5, 28, 3, 13, 12, 35), (5, 27, -3, 13, 12, 60), (1, 33, 1, 11, 8, 20),
                         (-3, 20, -5, 10, 8, 50)))
    frutti(m, 8301, 7, (0, 0), 8.5, 22, 32, 'fiori_rossi')
    m.ferma = [(-2, 0, -2, 2, 20, 2)]
    return m


def alberello_fiorito():
    """Il secondo alberello, 3 m, a ombrello: il fusto alto e piegato, la chioma larga e bassa coi fiori bianchi."""
    m = Pezzo('amb_bab_alberello_fiorito')
    m.sc('fusto_1', -1.5, 0, -1.5, 3, 16, 3, 'noce')
    m.sc('fusto_2', -1, 15, -1, 2, 14, 2, 'noce', (0, 0, -12), [0, 15, 0])
    for i, gradi in enumerate((0, 120, 240)):
        m.sc(f'ramo_{i + 1}', 1, 27, -1, 2, 2, 12, 'noce', (-10, gradi, 0), [2, 27, 0])
    chioma(m, 'chioma', ((3, 30, 0, 24, 8, 12), (-4, 33, 5, 16, 7, 40), (8, 34, -4, 15, 6, 70), (3, 38, 1, 14, 5, 25)), 'cespuglio_bianchi')
    frutti(m, 8302, 9, (3, 0), 10.5, 31, 40, 'fiori_bianchi')
    m.ferma = [(-2, 0, -2, 2, 28, 2)]
    return m


def cipresso():
    """Il cipresso, 5 m: una colonna stretta di foglie scure a palchi che si stringono verso la punta, appena girati."""
    m = Pezzo('amb_bab_cipresso')
    m.sc('piede', -1.5, 0, -1.5, 3, 6, 3, 'noce')
    y = 4
    for i, (w, h) in enumerate(((9, 10), (11, 12), (11, 12), (10, 12), (9, 10), (7, 10), (5, 8), (3, 6), (2, 4))):
        m.sc(f'palco_{i + 1}', -w / 2, y, -w / 2, w, h, w, 'edera', (0, (i % 3) * 15, 0), [0, y, 0])
        y += h - 2
    m.ferma = [(-3, 0, -3, 3, 80, 3)]
    return m


def siepe():
    """Un metro di siepe potata, alta 0,9 m e spessa 0,6, sul mezzo della cella: si affianca lungo X senza giunte."""
    m = Pezzo('amb_bab_siepe')
    m.sc('siepe', -8, 0, -5, 16, 14, 10, 'foglie')
    m.sc('ciuffo_1', -6, 14, -4, 6, 1, 6, 'foglie')
    m.sc('ciuffo_2', 1, 14, -2, 5, 1, 6, 'foglie')
    m.pulisci(fondo=0)
    m.ferma = [(-8, 0, -5, 8, 15, 5)]
    return m


def ricadente(nome, larga, lunghi, seme, toppa='edera'):
    """Il verde che ricade dal bordo di una terrazza o di una piazza: si posa sulla cella del bordo (il vuoto a −Z, il
    pavimento a y = 0) e copre la cornice; i tralci scendono lungo la faccia, ognuno lungo `lunghi` voxel, coi ciuffi di
    foglie. Solo aspetto."""
    m = Pezzo(nome)
    r = random.Random(seme)
    m.sc('cuscino', -8, 0, -10, larga, 3, 6, toppa)
    m.sc('cuscino_alto', -6, 2, -7, larga - 5, 2, 4, toppa)
    x = -8
    for i, lungo in enumerate(lunghi):
        w = r.choice((2, 3, 3, 4))
        if x + w > larga - 8:
            break
        z = -11.5 if i % 2 else -11
        m.sc(f'tralcio_{i + 1}', x, 2 - lungo, z, w, lungo, 1, toppa, (0, 0, r.choice((-3, 2, 4))), [x + w / 2, 2, z])
        for j in range(lungo // 6):
            fy = -3 - 6 * j - r.randint(0, 2)
            m.sc(f'foglie_{i + 1}_{j + 1}', x - 1, fy, z - 1, w + 2, 3, 2, toppa, (0, r.choice((-12, 10, 18)), r.choice((-15, 12))),
                 [x + w / 2, fy, z])
        x += w + r.randint(0, 1)
    return m


def ricadente_verde():
    """Una cella: tralci fino a 2,5 m."""
    return ricadente('amb_bab_ricadente', 16, (34, 22, 40, 28, 16, 36), 8311)


def ricadente_fiori():
    """Due celle coi fiori rosa, tralci fino a 2,6 m: l'origine nella prima, verso +X."""
    return ricadente('amb_bab_ricadente_fiori', 32, (30, 42, 20, 36, 26, 40, 18, 34, 28, 38), 8312, 'edera_fiori')


def cascata_verde():
    """La cascata di verde, due celle: una tenda fitta di foglie chiare che scende fino a 3 m, per i bordi alti sul vuoto."""
    return ricadente('amb_bab_cascata_verde', 32, (46, 38, 48, 30, 44, 36, 48, 40, 32, 46, 42), 8313, 'foglie')


def cespuglio_colore(nome, colore, larga, alto, seme):
    m = Pezzo(f'amb_bab_cespuglio_{nome}')
    cespo(m, larga, 0, alto, seme, f'cespuglio_{colore}', True, f'fiori_{colore}')
    return m


def cespuglio_giallo():
    """Il cespuglio coi fiori gialli, 0,8 m."""
    return cespuglio_colore('giallo', 'gialli', 13, 13, 8321)


def cespuglio_bianco():
    """Il cespuglio coi fiori bianchi, 0,7 m."""
    return cespuglio_colore('bianco', 'bianchi', 12, 11, 8322)


def cespuglio_rosso():
    """Il cespuglio coi fiori rossi, 0,9 m."""
    return cespuglio_colore('rosso', 'rossi', 14, 14, 8323)


def cespuglio_lilla():
    """Il cespuglio coi fiori lilla, 0,6 m: basso, per i bordi."""
    return cespuglio_colore('lilla', 'lilla', 10, 9, 8324)


MONTAGNA = (roccia, roccia_parete, roccia_parete_b, roccia_parete_c, roccia_angolo_fuori, roccia_angolo_dentro, roccia_cima,
            cresta_a, cresta_b, pilastro, pilastro_base, pilastro_capitello, arco, mensola, soletta_piana, soletta_mosaico,
            soletta_bordo, facciata_portale, facciata_finestre, facciata_loggia, muretto, muretto_angolo_fuori,
            muretto_angolo_dentro, muretto_fine, muretto_t, parapetto_angolo_dentro, parapetto_fine, ponte_largo, soffitto,
            gradini_pieno, pieno)


GIARDINI = (prato_cella, aiuola_terra, aiuola_bordo, aiuola_angolo, alberello_melograno, alberello_fiorito, cipresso, siepe,
            ricadente_verde, ricadente_fiori, cascata_verde, cespuglio_giallo, cespuglio_bianco, cespuglio_rosso, cespuglio_lilla)


PAVIMENTI = (lastricato, lastricato_bordo, lastricato_consumato, lastricato_scolo, mosaico_piano, mosaico_fregio, pietra_levigata,
             assi, passaggio, gradini_strada, molo, panchina_semplice, panchina_schienale, fontana, fontana_muro)


ARREDI = (tavolo_piccolo, tavolo_lungo, sedia, sgabello, panca, bancone, bancone_legno, scaffale_vuoto, scaffale_libri,
          scaffale_vasi, pila_libri, pergamene, bacheca, baule_piccolo, baule_grande, cassa, casse_pesce, botte, botti, boccali,
          tappeto_grande, tappeto_corsia, cuscini, leggio, candelabro, candele, rastrelliera, manichino, vetrina, banco_negozio,
          rete_appesa, rete_mucchio, altare, cristalli, stele)


PEZZI = (muro, muro_fascia, muro_basso, terrazza, terrazza_bordo_dritto, terrazza_bordo_angolo, merli, gradini, gradini_fianco,
         parapetto, parapetto_angolo, colonna, portale, porta, ponte, tenda_rossa, tenda_righe, braciere, braciere_grande,
         anfora, vasi, vaso_fiori, rampicante_lungo, rampicante_corto, rampicante_fiori, palma_media, palma_alta, palma_bassa,
         felce_piccola, felce_grande, cespuglio_fiori, cespuglio_fiori_basso, cespuglio_verde, ruscello, cascata) + ARREDI + PAVIMENTI \
    + MONTAGNA + GIARDINI


# ---- pezzi.json, la tavolozza, le scene, i materiali ----------------------------------------------------------

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
VERDE = f'{SOLO_VISTA}, "castsShadow": false, "turns": true'
LUCE = '"light": { "at": [0, %s, 0], "color": "#ffa85c", "energy": %s, "range": %s, "flickers": true }'
RIGHE = {
    'amb_bab_terrazza': '"blocksWalk": false, "castsShadow": false',
    'amb_bab_terrazza_bordo': '"blocksWalk": false', 'amb_bab_terrazza_angolo': '"blocksWalk": false',
    'amb_bab_merli': '"blocksCamera": false',
    'amb_bab_parapetto': '"blocksCamera": false', 'amb_bab_parapetto_angolo': '"blocksCamera": false',
    'amb_bab_gradini_fianco': '"blocksCamera": false',
    'amb_bab_colonna': '"blocksCamera": false',
    'amb_bab_tenda': '"blocksCamera": false', 'amb_bab_tenda_righe': '"blocksCamera": false',
    'amb_bab_braciere': '"blocksCamera": false, ' + LUCE % (1.6, 2.2, 8),
    'amb_bab_braciere_grande': '"blocksCamera": false, ' + LUCE % (1.5, 2.6, 9),
    'amb_bab_anfora': '"blocksCamera": false, "visibleTo": 40', 'amb_bab_vasi': '"blocksCamera": false, "visibleTo": 40',
    'amb_bab_vaso_fiori': '"blocksCamera": false, "visibleTo": 40',
    'amb_bab_rampicante': f'{SOLO_VISTA}, "castsShadow": false', 'amb_bab_rampicante_corto': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_bab_rampicante_fiori': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_bab_palma': '"blocksCamera": false, "turns": true, "hides": 1.4',
    'amb_bab_palma_alta': '"blocksCamera": false, "turns": true, "hides": 1.8',
    'amb_bab_palma_bassa': '"blocksCamera": false, "turns": true',
    'amb_bab_felce': f'{VERDE}, "lowShare": 0.5', 'amb_bab_felce_grande': VERDE,
    'amb_bab_cespuglio_fiori': VERDE, 'amb_bab_cespuglio_fiori_basso': f'{VERDE}, "lowShare": 0.5', 'amb_bab_cespuglio_verde': VERDE,
    'amb_bab_ruscello': '"blocksCamera": false, "castsShadow": false',
}
# Gli arredi (SNZ-373): come quelli di genera_arredi.py, si vedono fino a 30 m; i pezzi alti contro il muro fermano anche la
# camera, gli altri no; le cose minute si vedono fino a 22 m, non fermano e non fanno ombra.
MOBILE = '"blocksCamera": false, "visibleTo": 30'
MINUTO = f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22'
CERA = '"light": { "at": [0, %s, 0], "color": "#ffb46a", "energy": %s, "range": %s, "flickers": true }'
MISTICA = '"light": { "at": [%s, %s, 0], "color": "#a98ae6", "energy": %s, "range": %s }'
for _nome in ('tavolo', 'tavolo_lungo', 'sedia', 'sgabello', 'panca', 'bancone', 'bancone_legno', 'pergamene', 'baule', 'baule_grande',
              'cassa', 'casse_pesce', 'botte', 'botti', 'leggio', 'manichino', 'vetrina', 'banco_negozio'):
    RIGHE['amb_bab_' + _nome] = MOBILE
for _nome in ('scaffale', 'scaffale_libri', 'scaffale_vasi', 'rastrelliera', 'stele'):
    RIGHE['amb_bab_' + _nome] = '"visibleTo": 30'
for _nome in ('libri', 'boccali', 'cuscini', 'rete_mucchio'):
    RIGHE['amb_bab_' + _nome] = MINUTO
RIGHE.update({
    'amb_bab_bacheca': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_bab_rete': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_bab_tappeto': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_bab_tappeto_blu': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_bab_candelabro': f'{MOBILE}, ' + CERA % (1.8, 1.2, 6),
    'amb_bab_candele': f'{MINUTO}, ' + CERA % (0.45, 0.8, 4.5),
    'amb_bab_altare': f'{MOBILE}, ' + MISTICA % (0.5, 1.4, 1.2, 5),
    'amb_bab_cristalli': f'{MOBILE}, ' + MISTICA % (0, 1.3, 1, 4.5),
})
# I pavimenti (SNZ-376) sono celle piene come la terrazza: si calpestano in cima e non fanno ombra. Il molo ferma solo con le
# tavole; panchine e fontane come gli arredi, e le fontane si istanziano dalla scena, con l'acqua mossa come quella del ruscello.
for _nome in ('lastricato', 'lastricato_bordo', 'lastricato_consumato', 'lastricato_scolo', 'mosaico', 'mosaico_fascia',
              'pietra_levigata', 'assi', 'passaggio'):
    RIGHE['amb_bab_' + _nome] = RIGHE['amb_bab_terrazza']
RIGHE.update({
    'amb_bab_molo': '"blocksWalk": false, "castsShadow": false',
    'amb_bab_panchina': MOBILE, 'amb_bab_panchina_schienale': MOBILE,
    'amb_bab_fontana': '"blocksCamera": false', 'amb_bab_fontana_muro': MOBILE,
})
# La montagna e il verde nuovo (SNZ-382). Le pareti di roccia fermano tutto, come celle piene; le creste sono solo da vedere.
# Pilastri, archi e mensole non fermano la camera, come la colonna; solette, aiuole, prato e soffitto si calpestano in cima
# come la terrazza. I muretti fermano anche la camera, e si saltano.
RIGHE.update({
    'amb_bab_cresta_a': f'{SOLO_VISTA}, "castsShadow": false', 'amb_bab_cresta_b': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_bab_pilastro': '"blocksCamera": false', 'amb_bab_pilastro_base': '"blocksCamera": false',
    'amb_bab_pilastro_capitello': '"blocksCamera": false', 'amb_bab_arco': '"blocksCamera": false', 'amb_bab_mensola': '"blocksCamera": false',
    'amb_bab_soletta': '"blocksWalk": false', 'amb_bab_soletta_mosaico': '"blocksWalk": false', 'amb_bab_soletta_bordo': '"blocksWalk": false',
    'amb_bab_facciata_loggia': '"blocksCamera": false',
    'amb_bab_parapetto_angolo_dentro': '"blocksCamera": false', 'amb_bab_parapetto_fine': '"blocksCamera": false',
    'amb_bab_ponte': '"blocksWalk": false',  # come in SNZ-363: si cammina sul piano, non sulle scatole
    'amb_bab_ponte_largo': '"blocksWalk": false',
    'amb_bab_soffitto': RIGHE['amb_bab_terrazza'],
    'amb_bab_prato': RIGHE['amb_bab_terrazza'], 'amb_bab_aiuola': RIGHE['amb_bab_terrazza'],
    'amb_bab_aiuola_bordo': RIGHE['amb_bab_terrazza'], 'amb_bab_aiuola_angolo': RIGHE['amb_bab_terrazza'],
    'amb_bab_alberello': '"blocksCamera": false, "turns": true', 'amb_bab_alberello_fiorito': '"blocksCamera": false, "turns": true',
    'amb_bab_cipresso': '"blocksCamera": false, "turns": true', 'amb_bab_siepe': '"blocksCamera": false',
    'amb_bab_ricadente': f'{SOLO_VISTA}, "castsShadow": false', 'amb_bab_ricadente_fiori': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_bab_cascata_verde': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_bab_cespuglio_giallo': VERDE, 'amb_bab_cespuglio_bianco': VERDE, 'amb_bab_cespuglio_rosso': VERDE,
    'amb_bab_cespuglio_lilla': f'{VERDE}, "lowShare": 0.5',
})
PIANTE = {'amb_bab_felce', 'amb_bab_felce_grande', 'amb_bab_cespuglio_fiori', 'amb_bab_cespuglio_fiori_basso', 'amb_bab_cespuglio_verde',
          'amb_bab_palma_bassa', 'amb_bab_vaso_fiori', 'amb_bab_cespuglio_giallo', 'amb_bab_cespuglio_bianco', 'amb_bab_cespuglio_rosso',
          'amb_bab_cespuglio_lilla'}
PALME = {'amb_bab_palma', 'amb_bab_palma_alta', 'amb_bab_alberello', 'amb_bab_alberello_fiorito', 'amb_bab_cipresso'}
CRESTE = {'amb_bab_cresta_a', 'amb_bab_cresta_b'}
ACQUE = {'amb_bab_ruscello', 'amb_bab_cascata', 'amb_bab_fontana', 'amb_bab_fontana_muro'}
FUOCHI = {'amb_bab_braciere', 'amb_bab_braciere_grande', 'amb_bab_candelabro', 'amb_bab_candele'}
IN_SCENA = PIANTE | PALME | ACQUE | FUOCHI | CRESTE


def n(v):
    return f'{round(v / 16, 4) + 0:g}'


def riga_pezzo(m):
    campi = [f'"id": "{m.nome[4:]}"', f'"{"visual" if m.nome in IN_SCENA else "model"}": "{m.nome}"']
    if m.ferma:
        campi.append('"boxes": [' + ', '.join('[' + ', '.join(map(n, s)) + ']' for s in m.ferma) + ']')
    if getattr(m, 'rampa', None):
        campi.append('"ramp": [' + ', '.join(map(n, m.rampa)) + ']')
    return '    { ' + ', '.join(campi + [c for c in (RIGHE.get(m.nome, ''),) if c]) + ' }'


# Le righe `bab_` di pezzi.json che non vengono da un modello di questo file: si riscrivono uguali (SNZ-397), così una rigenerazione
# non le toglie. La segretaria della gilda (SNZ-363) è la scena guild_secretary di prova/genera_segretaria.py, posata dietro il bancone.
PEZZI_FISSI = [
    '    { "id": "bab_segretaria", "visual": "guild_secretary", "boxes": [[-0.3, 0, -0.3, 0.3, 1.7, 0.3]], "blocksCamera": false }',
]


def scrivi_pezzi(modelli):
    """Le righe stanno dopo `lanterna_strada` (l'ultima della città grande), ognuna con la virgola."""
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    righe = [r for r in righe if not r.startswith('    { "id": "bab_')]
    dopo = next(i for i, r in enumerate(righe) if r.startswith('    { "id": "lanterna_strada",')) + 1
    righe[dopo:dopo] = [riga_pezzo(m) + ',' for m in modelli] + [r + ',' for r in PEZZI_FISSI]
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))


def tavolozza():
    """I colori «città babilonese, …» stanno in fondo."""
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = [v for v in json.load(f)['colors'] if not v['name'].startswith('città babilonese, ')]
    presi = {v['color'] for v in voci}
    for nome, toni in COLORI.items():
        for i, c in enumerate(toni):
            assert c not in presi, f'{c} c’è già: {nome}'
            voci.append({'color': c, 'name': f'{nome} {i + 1}'})
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


MATERIALI = {
    'babilonia_piante': ('stelo_vento', ATLANTE, {'altezza': 1.0, 'ampiezza': 0.1}),
    'babilonia_palme': ('stelo_vento', ATLANTE, {'altezza': 6.0, 'ampiezza': 0.3}),
    'babilonia_acqua': ('cascata', ACQUA, {}),
}


def materiali():
    """Un materiale per tutto il verde basso e uno per le palme, sull'atlante, e uno per l'acqua: così si disegnano insieme."""
    for nome, (shader, texture, valori) in MATERIALI.items():
        testo = f'''[gd_resource type="ShaderMaterial" load_steps=3 format=3]

[ext_resource type="Shader" path="res://asset/materiali/{shader}.tres" id="1_shader"]
[ext_resource type="Texture2D" path="res://asset/modelli/{texture}.png" id="2_colors"]

[resource]
shader = ExtResource("1_shader")
shader_parameter/colori = ExtResource("2_colors")
''' + ''.join(f'shader_parameter/{k} = {v}\n' for k, v in valori.items())
        with open(os.path.join(GIOCO, 'asset', 'materiali', nome + '.tres'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(testo)


RADICI = {
    'amb_bab_felce': 'Fern', 'amb_bab_felce_grande': 'BigFern', 'amb_bab_cespuglio_fiori': 'FlowerBush',
    'amb_bab_cespuglio_fiori_basso': 'LowFlowerBush', 'amb_bab_cespuglio_verde': 'GreenBush', 'amb_bab_palma_bassa': 'DwarfPalm',
    'amb_bab_vaso_fiori': 'FlowerPot', 'amb_bab_palma': 'Palm', 'amb_bab_palma_alta': 'TallPalm',
    'amb_bab_ruscello': 'Stream', 'amb_bab_cascata': 'StreamFall', 'amb_bab_braciere': 'Brazier', 'amb_bab_braciere_grande': 'BigBrazier',
    'amb_bab_candelabro': 'Candelabrum', 'amb_bab_candele': 'Candles',
    'amb_bab_fontana': 'Fountain', 'amb_bab_fontana_muro': 'WallFountain',
    'amb_bab_cespuglio_giallo': 'YellowFlowerBush', 'amb_bab_cespuglio_bianco': 'WhiteFlowerBush',
    'amb_bab_cespuglio_rosso': 'RedFlowerBush', 'amb_bab_cespuglio_lilla': 'LilacFlowerBush',
    'amb_bab_alberello': 'SmallTree', 'amb_bab_alberello_fiorito': 'FloweringTree', 'amb_bab_cipresso': 'Cypress',
    'amb_bab_cresta_a': 'CrestA', 'amb_bab_cresta_b': 'CrestB',
}


def scene(modelli):
    for m in modelli:
        if m.nome not in IN_SCENA:
            continue
        radice = RADICI[m.nome]
        modello = f'[ext_resource type="PackedScene" path="res://asset/modelli/{m.nome}.bbmodel" id="1_model"]\n'
        if m.nome in PIANTE or m.nome in PALME:
            mat = 'babilonia_palme' if m.nome in PALME else 'babilonia_piante'
            testo = f'''[gd_scene load_steps=3 format=3]

{modello}[ext_resource type="Material" path="res://asset/materiali/{mat}.tres" id="2_wind"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
material_override = ExtResource("2_wind")
extra_cull_margin = {0.5 if m.nome in PALME else 0.3}
'''
        elif m.nome in CRESTE:
            testo = f'''[gd_scene load_steps=5 format=3]

{modello}[ext_resource type="Shader" path="res://asset/materiali/vetta.tres" id="2_far"]
[ext_resource type="Texture2D" path="res://asset/modelli/{ROCCIA}.png" id="3_colors"]

[sub_resource type="ShaderMaterial" id="ShaderMaterial_far"]
shader = ExtResource("2_far")
shader_parameter/colori = ExtResource("3_colors")

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
material_override = SubResource("ShaderMaterial_far")
cast_shadow = 0
extra_cull_margin = 100.0
'''
        elif m.nome in ACQUE:
            testo = f'''[gd_scene load_steps=3 format=3]

{modello}[ext_resource type="Material" path="res://asset/materiali/babilonia_acqua.tres" id="2_water"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
surface_material_override/1 = ExtResource("2_water")
'''
        else:
            testo = f'''[gd_scene load_steps=5 format=3]

{modello}[ext_resource type="Shader" path="res://asset/materiali/fiamma.tres" id="2_flame"]
[ext_resource type="Texture2D" path="res://asset/modelli/{FUOCO}.png" id="3_colors"]

[sub_resource type="ShaderMaterial" id="ShaderMaterial_flame"]
shader = ExtResource("2_flame")
shader_parameter/colori = ExtResource("3_colors")
shader_parameter/piede = {m.piede / 16:g}

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
extra_cull_margin = 0.2
surface_material_override/1 = SubResource("ShaderMaterial_flame")
'''
        with open(os.path.join(GIOCO, 'scenes', 'visual', m.nome + '.tscn'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(testo)


def ingombro(m):
    return [(min(c['from'][i] for c in m.cubi) / 16, max(c['to'][i] for c in m.cubi) / 16) for i in range(3)]


if __name__ == '__main__':
    tavolozza()
    modelli = [pezzo() for pezzo in PEZZI]
    assert len({m.nome for m in modelli}) == len(modelli)
    for modello in modelli:
        nomi_cubi = [c['name'] for c in modello.cubi]
        assert len(set(nomi_cubi)) == len(nomi_cubi), modello.nome
        modello.scrivi()
        ing = ingombro(modello)
        print(f"{modello.nome}: {12 * len(modello.cubi)} triangoli, {len(modello.cubi)} cubi,", ' × '.join(f'{b - a:g}' for a, b in ing), 'm')
    print(f'{ATLANTE}.png {ATLAS.largo}×{ATLAS.alto}')
    scrivi_pezzi(modelli)
    materiali()
    scene(modelli)
