"""Disegna i pezzi delle zone selvagge di «Roccia viva» (SNZ-242): ragnatele, nidi di ragno e di larva, radici a terra, frane in
tre misure e il cunicolo basso, dritto e in curva, da passare solo accovacciati.

Stessa scala, stessa tavolozza e stesso modo di stare contro una parete dei pezzi di SNZ-187 (prova/genera_temi_dungeon.py,
da cui prende attrezzi e colori): l'origine sulla linea, la roccia a +Z e il davanti a −Z. La roccia vera (frane e cunicoli) ha
la texture e lo shader della grotta. Le ragnatele sono veli di spessore zero con una texture RGBA a ritaglio: alfa 0 o 255,
mai semitrasparenza vera (ARCHITETTURA, «Texture e materiali»); dove la tela è fitta, i fili sono a retino, un texel sì e uno no.

Le misure del cunicolo: in piedi il personaggio è alto 1,8 m, accovacciato 1,45 (parametri_provvisori.json), largo 0,8 m
(BodySpace.BodyRadius). Il soffitto che ferma è a 1,625 m (26 unità) e i fianchi lasciano 1,5 m: la roccia che si vede sta
tutta fuori da queste scatole, e alle bocche ha lo stesso profilo, così due pezzi si accostano.

Scrive modelli, PNG, i colori nuovi (in COLORI di genera_temi_dungeon), le righe di pezzi.json dopo quelle di SNZ-187 e le
scene della roccia. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_temi_selvaggi.py
"""
import json
import math
import os
import random
import struct
import zlib

import genera_temi_dungeon as d
from genera_ambienti import CARTELLA, LATI, T, Toppa, piastrelle
from genera_conca import GIOCO, NIENTE, SASSO, montagna
from genera_conca_luogo import scrivi
from genera_grotta import CIMA, pietra, togli
from genera_roccia import masse, piene_di, rumore

Tema, macchia, tappeto, scosta, radici, strisce = d.Tema, d.macchia, d.tappeto, d.scosta, d.radici, d.strisce
ALTA = d.ALTA  # il soffitto delle stanze di Roccia viva: 6 m


# ---- le texture ------------------------------------------------------------------------------------------------

def scrivi_rgba(percorso, tela):
    """Come scrivi_png di genera_ambienti, ma col trasparente: un texel None ha alfa 0 (e il colore del filo, per le mipmap)."""
    fondo = T['tela di ragno'][1]

    def pezzo(tipo, dati):
        return struct.pack('>I', len(dati)) + tipo + dati + struct.pack('>I', zlib.crc32(tipo + dati))
    righe = b''.join(b'\0' + b''.join(bytes((*c, 255)) if c else bytes((*fondo, 0)) for c in riga) for riga in tela.p)
    with open(percorso, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + pezzo(b'IHDR', struct.pack('>IIBBBBB', tela.w, tela.h, 8, 6, 0, 0, 0))
                + pezzo(b'IDAT', zlib.compress(righe, 9)) + pezzo(b'IEND', b''))


class Tela(Tema):
    """Un pezzo con la texture a ritaglio: ciò che nessuna toppa dipinge resta trasparente."""

    def __init__(self, *argomenti):
        super().__init__(*argomenti)
        self.ferma = []

    def scrivi(self, cartella=CARTELLA):
        super().scrivi(cartella)
        for nome, tela, _ in self.immagini:
            scrivi_rgba(os.path.join(cartella, nome + '.png'), tela)


def linea(t, a, b, colore, dentro=None):
    (x0, y0), (x1, y1) = a, b
    n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
    for s in range(n + 1):
        x, y = round(x0 + (x1 - x0) * s / n), round(y0 + (y1 - y0) * s / n)
        if 0 <= x < t.w and 0 <= y < t.h and (dentro is None or dentro(x, y)):
            t.p[y][x] = colore


def ragnatela(w, h, seme, centro, raggio, dentro=None, raggi=10, passo=3.0, strappi=0.12, fitta=0.0, ancore=(), area=None):
    """Una tela tonda: i raggi dal centro, la spirale a giri e qualche filo strappato. `dentro(x, y)`: dove può stare; `fitta`:
    quanta tela a retino c'è sotto i fili; `ancore`: i punti a cui il bordo si lega; `area`: (larga, alta) della parte dipinta,
    dentro una toppa di (w, h) a multipli di 16."""
    r = random.Random(seme)
    toni = T['tela di ragno']
    t = Toppa(w, h, None)
    aw, ah = area or (w, h)

    def qui(x, y):
        return 0 <= x < aw and 0 <= y < ah and (dentro is None or dentro(x, y))
    if fitta:
        for y in range(ah):
            for x in range(aw):
                if (x + y) % 2 == 0 and qui(x, y) and r.random() < fitta:
                    t.p[y][x] = r.choice(toni[:3])
    cx, cy = centro
    angoli = sorted(2 * math.pi * i / raggi + r.uniform(-0.22, 0.22) for i in range(raggi))
    fine = []
    for a in angoli:
        lungo, limite = 0.0, raggio * r.uniform(0.75, 1.1)
        while lungo < limite and qui(round(cx + math.cos(a) * (lungo + 0.5)), round(cy + math.sin(a) * (lungo + 0.5))):
            lungo += 0.5
        fine.append(lungo)
        linea(t, (cx, cy), (cx + math.cos(a) * lungo, cy + math.sin(a) * lungo), toni[3])
    giro = passo * 0.8
    while giro < raggio:
        for i in range(raggi):
            j = (i + 1) % raggi
            if giro > fine[i] or giro > fine[j] or r.random() < strappi:
                continue
            g1, g2 = giro * r.uniform(0.94, 1.06), giro * r.uniform(0.94, 1.06)
            linea(t, (cx + math.cos(angoli[i]) * g1, cy + math.sin(angoli[i]) * g1),
                  (cx + math.cos(angoli[j]) * g2, cy + math.sin(angoli[j]) * g2), toni[r.choice((1, 2, 2, 3))], qui)
        giro += passo * r.uniform(0.85, 1.15)
    for ax, ay in ancore:
        i = min(range(raggi), key=lambda k: (cx + math.cos(angoli[k]) * fine[k] - ax) ** 2 + (cy + math.sin(angoli[k]) * fine[k] - ay) ** 2)
        linea(t, (cx + math.cos(angoli[i]) * fine[i], cy + math.sin(angoli[i]) * fine[i]), (ax, ay), toni[2])
    t.p[round(cy)][round(cx)] = toni[3]
    return t


def fili(w, h, seme):
    """Fili che pendono: ogni colonna è un filo, con qualche nodo più chiaro e qualche buco."""
    r = random.Random(seme)
    toni = T['tela di ragno']
    t = Toppa(w, h, None)
    for x in range(w):
        for y in range(h):
            if r.random() > 0.06:
                t.p[y][x] = toni[r.choice((1, 2, 2, 3))]
    return t


def tela_fitta(w, h, seme):
    """La tela fitta del nido, opaca: il bianco sporco delle uova con i fili sopra."""
    u, f = T['uova di ragno'], T['tela di ragno']
    t = piastrelle(w, h, u[1:4], seme, w * h // 8, (1, 3))
    r = random.Random(seme + 1)
    for _ in range(w * h // 12):
        x, y = r.randint(0, w - 1), r.randint(0, h - 1)
        linea(t, (x, y), (x + r.randint(-4, 4), y + r.randint(-4, 4)), f[r.choice((2, 3))])
    return t


def uova(w, h, seme):
    u = T['uova di ragno']
    t = piastrelle(w, h, u[1:], seme, w * h // 7, (1, 3))
    r = random.Random(seme + 1)
    for _ in range(w * h // 20):
        t.punto(r.randint(0, w - 1), r.randint(0, h - 1), u[0])
    return t


def terra(w, h, seme, toni):
    """La terra smossa: zolle di toni vicini e qualche sassolino."""
    t = piastrelle(w, h, toni, seme, w * h // 6, (1, 3))
    r = random.Random(seme + 1)
    for _ in range(w * h // 40):
        t.punto(r.randint(0, w - 1), r.randint(0, h - 1), T['gambo'][0])
    return t


def chitina(w, h, seme, toni):
    """Il guscio: placche di toni vicini e lucidi radi."""
    g = T['guscio di larva']
    t = piastrelle(w, h, toni, seme, w * h // 6, (2, 4))
    r = random.Random(seme + 1)
    for _ in range(w * h // 30):
        t.punto(r.randint(0, w - 1), r.randint(0, h - 1), g[3])
    return t


# ---- attrezzi --------------------------------------------------------------------------------------------------

def velo(m, nome, da, a, toppa, rotazione=(0, 0, 0), perno=None):
    """Un velo: `da` e `a` uguali su un asse, che il velo prende spesso un'unità (il lettore non vuole cubi piatti). Mostra la toppa,
    a (u, v) dati, dalle due facce larghe; i bordi non si disegnano."""
    piatto = next(i for i in range(3) if da[i] == a[i])
    a = tuple(v + (1 if i == piatto else 0) for i, v in enumerate(a))
    m.cubo(nome, da, a, {lato: toppa for lato in LATI}, rotazione, perno)
    resta = {0: ('east', 'west'), 1: ('up', 'down'), 2: ('north', 'south')}[piatto]
    for lato in LATI:
        if lato not in resta:
            m.cubi[-1]['faces'][lato] = dict(NIENTE)


def mezzo(v):
    return round(v * 2) / 2


def girato(m, nome, centro, misure, toppa, giro, y0=0, asse=1):
    """Un cubo girato attorno al suo mezzo in pianta: (x, z) del mezzo, (largo, alto, fondo)."""
    x, z = mezzo(centro[0]), mezzo(centro[1])
    w, h, p = misure
    rot = [0, 0, 0]
    rot[asse] = giro
    m.cubo(nome, (x - w / 2, y0, z - p / 2), (x + w / 2, y0 + h, z + p / 2), toppa, tuple(rot), [x, y0, z])


def scatole(celle, passo, y0, y1):
    """Le celle (i, k) di `passo` unità in scatole (x0, y0, z0, x1, y1, z1): righe lungo x, unite fra file uguali."""
    righe = {}
    for i0, i1, k in strisce(celle):
        righe.setdefault((i0, i1), []).append(k)
    fuori = []
    for (i0, i1), ks in sorted(righe.items()):
        ks.sort()
        k0 = ks[0]
        for a, b in zip(ks, ks[1:] + [None]):
            if b != a + 1:
                fuori.append((i0 * passo, y0, k0 * passo, i1 * passo, y1, (a + 1) * passo))
                k0 = b
    return fuori


# ---- le ragnatele ----------------------------------------------------------------------------------------------

def ragnatela_parete():
    """Una tela su 2 m di parete, da 1 a 3 m: tonda, con gli strappi e i fili legati alla roccia, e un ciuffo di tela fitta
    più in basso, un poco più avanti. Il velo sta nell'unità davanti alla linea. Non ferma."""
    tela = ragnatela(32, 32, 2101, (15, 14), 15, lambda x, y: ((x - 15) / 15.5) ** 2 + ((y - 14) / 14.5) ** 2 < 1, 11, 2.6,
                     ancore=((0, 2), (31, 4), (2, 30), (30, 29)))
    ciuffo = ragnatela(16, 16, 2102, (6, 5), 7, lambda x, y: ((x - 6) / 6.5) ** 2 + ((y - 5) / 5.5) ** 2 < 1, 7, 2.2, fitta=0.6, area=(13, 11))
    m = Tela('amb_ragnatela_parete', {'tela': tela, 'ciuffo': ciuffo})
    velo(m, 'tela', (-16, 16, -1), (16, 48, -1), ('tela', 0, 0))
    velo(m, 'ciuffo', (-10, 10, -2.5), (3, 21, -2.5), ('ciuffo', 0, 0))
    return m


def ragnatela_angolo():
    """La tela nell'angolo fra due pareti, sotto il soffitto di 6 m: una falda stesa sotto la lastra, a gradini in pianta, e
    un velo di traverso da parete a parete che pende in mezzo, più un velo piccolo più giù, nel fondo dell'angolo. L'origine è
    dove le linee si incontrano, come amb_grotta_angolo_dentro: la roccia a +X e +Z. Per un soffitto più basso si abbassa la y."""
    diag = ragnatela(32, 32, 2111, (12, 5), 16, lambda x, y: y < 14 + 9 * (1 - (2 * x / 24 - 1) ** 2), 12, 2.4,
                     ancore=((0, 18), (23, 18)), area=(24, 24))
    piccola = ragnatela(16, 16, 2112, (5, 3), 8, lambda x, y: y < 5 + 4 * (1 - (2 * x / 10 - 1) ** 2), 8, 2.0, fitta=0.35, area=(10, 10))
    falda = ragnatela(32, 32, 2113, (2, 2), 22, None, 9, 2.6, fitta=0.25, area=(20, 20))
    m = Tela('amb_ragnatela_angolo', {'diag': diag, 'piccola': piccola, 'falda': falda})
    velo(m, 'diag', (-20.5, ALTA - 26, -8.5), (3.5, ALTA - 2, -8.5), ('diag', 0, 0), (0, 45, 0), [-8.5, ALTA - 13, -8.5])
    velo(m, 'piccola', (-8.5, ALTA - 22, -3.5), (1.5, ALTA - 12, -3.5), ('piccola', 0, 0), (0, 45, 0), [-3.5, ALTA - 17, -3.5])
    # La falda: un triangolo in pianta, a strisce di 4 unità lungo il muro a +Z.
    for n in range(5):
        z0, largo = -4 * (n + 1), 20 - 4 * n
        velo(m, f'falda_{n + 1}', (-largo, ALTA - 1.5, z0), (0, ALTA - 1.5, z0 + 4), ('falda', 20 - largo, 16 - 4 * n))
    return m


def ragnatela_soffitto():
    """La tela sotto il soffitto di 6 m: tre falde stese a gradini che pendono nel mezzo, fili corti che scendono e,
    in fondo a due, una preda avvolta. Il mezzo è nell'origine; per un soffitto più basso si abbassa la y. Non ferma."""
    grande = ragnatela(48, 32, 2121, (20, 16), 20, lambda x, y: ((x - 20) / 20) ** 2 + ((y - 16) / 15.5) ** 2 < 1, 13, 2.8, area=(40, 32))
    media = ragnatela(32, 32, 2122, (12, 10), 12, lambda x, y: ((x - 12) / 12) ** 2 + ((y - 10) / 10) ** 2 < 1, 10, 2.4, fitta=0.3, area=(24, 20))
    piccola = ragnatela(16, 16, 2123, (6, 5), 6, lambda x, y: ((x - 6) / 6) ** 2 + ((y - 5) / 5) ** 2 < 1, 8, 2.0, fitta=0.6, area=(12, 10))
    m = Tela('amb_ragnatela_soffitto', {'grande': grande, 'media': media, 'piccola': piccola, 'fili': fili(16, 32, 2124), 'preda': uova(16, 16, 2125)})
    velo(m, 'falda_1', (-20, ALTA - 2, -16), (20, ALTA - 2, 16), ('grande', 0, 0))
    velo(m, 'falda_2', (-13, ALTA - 4, -9), (11, ALTA - 4, 11), ('media', 0, 0))
    velo(m, 'falda_3', (-7, ALTA - 6, -4), (5, ALTA - 6, 6), ('piccola', 0, 0))
    for n, (x, z, lungo) in enumerate(((-9.5, 4.5, 6), (6.5, -6.5, 13), (-2.5, -9.5, 4), (12.5, 3.5, 10), (1.5, 7.5, 7))):
        cima = ALTA - (2 if abs(x) > 12 or abs(z) > 8 else 4)
        m.cubo(f'filo_{n + 1}', (x - 0.5, cima - lungo, z - 0.5), (x + 0.5, cima, z + 0.5), ('fili', n, 0))
        if n in (1, 3):  # la preda avvolta in fondo al filo
            m.cubo(f'preda_{n + 1}', (x - 1.5, cima - lungo - 3, z - 1.5), (x + 1.5, cima - lungo + 1, z + 1.5), 'preda')
            m.cubo(f'preda_{n + 1}_capo', (x - 1, cima - lungo - 4, z - 1), (x + 1, cima - lungo - 3, z + 1), 'preda')
    return m


def ragnatela_tesa():
    """Una tela tesa fra due pareti, attraverso un passaggio di 2 m (come il vano di un arco): da 1,25 a 2,9 m, tonda nel mezzo
    e legata alle due pareti e in alto; ai lati entra due unità nella roccia. Si passa attraverso: non ferma."""
    tela = ragnatela(48, 32, 2131, (18, 11), 12, None, 14, 2.4, strappi=0.18,
                     ancore=((0, 1), (0, 13), (0, 25), (35, 2), (35, 15), (35, 24), (12, 0), (25, 0)), area=(36, 26))
    m = Tela('amb_ragnatela_tesa', {'tela': tela})
    velo(m, 'tela', (-18, 20, -0.5), (18, 46, -0.5), ('tela', 0, 0))
    return m


# ---- i nidi ----------------------------------------------------------------------------------------------------

# Le sacche delle uova: (x, z, dove poggiano, larghe, alte). Le ultime due stanno appese alla parete.
SACCHE = ((-5, -6, 1, 6, 7), (1.5, -5.5, 1, 5, 6), (-1.5, -10.5, 1, 4, 5), (5.5, -8.5, 1, 4, 5), (-3, -6, 8, 4, 5), (2.5, -4.5, 7, 3, 4),
          (-9.5, -3.5, 1, 3, 4), (-12.5, -2.5, 22, 4, 6), (9.5, -2.5, 28, 3, 5))


def nido_ragno():
    """Un nido di ragni contro la parete: un tappeto di tela fitta, un mucchio di sacche di uova avvolte (due più su, appese alla
    roccia) e due falde di tela fitta, ai lati, che salgono di sbieco dal pavimento alla parete, fino a 2,5 m. Ferma il mucchio (0,9 m);
    i punti di nascita li mette il level designer."""
    falde = {f'falda_{n + 1}': ragnatela(16, 48, 2141 + n, (7, 30), 30, None, 9, 2.4, fitta=0.3, strappi=0.25, area=(14, 44)) for n in range(2)}
    m = Tela('amb_nido_ragno', {'uova': uova(32, 16, 2145), 'matassa': tela_fitta(48, 32, 2146), **falde})
    tappeto(m, 'matassa', {c for c in macchia(2147, 0, -9, 18, 10, 2) if c[1] < -1}, 2, 0, 1, 'matassa')
    for n, (x, z, y, largo, alto) in enumerate(SACCHE):
        g = largo / 2
        m.cubo(f'sacca_{n + 1}', (x - g, y + 1, z - g), (x + g, y + alto - 1, z + g), 'uova')
        m.cubo(f'sacca_{n + 1}_sotto', (x - g + 1, y, z - g + 1), (x + g - 1, y + 1, z + g - 1), 'uova')
        m.cubo(f'sacca_{n + 1}_sopra', (x - g + 1, y + alto - 1, z - g + 1), (x + g - 1, y + alto, z + g - 1), 'uova')
        if y > 10:  # appesa: la tela che la lega alla roccia
            m.cubo(f'sacca_{n + 1}_legaccio', (x - 1, y + alto, z - 0.5), (x + 1, y + alto + 4, z + 2.5), 'matassa')
    scosta(m, 'sacca')
    # Le falde di sbieco: piani in piedi girati attorno a x, col piede sul pavimento davanti e la cima contro la parete.
    for n, (x0, x1, z, lungo, giro) in enumerate(((-18, -4, -19, 44, 25), (4, 18, -20.5, 44, 27))):
        velo(m, f'falda_{n + 1}', (x0, 0, z), (x1, lungo, z), (f'falda_{n + 1}', 0, 0), (giro, 0, 0), [(x0 + x1) / 2, 0, z])
    m.pulisci(fondo=0)
    m.ferma.append((-8, 0, -13, 8, 14, -1))
    return m


def nido_larva():
    """Il nido di una larva: una buca scura nel mezzo, la terra smossa tutto attorno a un orlo alto fino a 30 cm, zolle girate
    e i gusci rotti, uno grande aperto sull'orlo. Il pavimento non si scava: la buca è il fondo più scuro. Non ferma."""
    st = T['terra smossa']
    g = T['guscio di larva']
    m = Tema('amb_nido_larva', {'buca': terra(32, 32, 2151, st[0:2]), 'terra': terra(64, 16, 2152, st[1:4]), 'zolle': terra(32, 16, 2153, st[3:6]),
                                'sopra': terra(64, 32, 2154, st[2:5]), 'guscio': chitina(32, 16, 2155, g[1:4]), 'dentro': chitina(16, 16, 2156, g[0:2])})
    lati = {'lati': 'terra', 'up': 'sopra', 'down': 'terra'}
    buca = macchia(2157, 0, 0, 10, 9, 2)
    pendio = macchia(2158, 0, 0, 14, 12, 2) - buca
    orlo = macchia(2159, 0, 0, 20, 17, 2) - buca - pendio
    sparsa = macchia(2160, 1, -1, 25, 22, 2, 0.9) - buca - pendio - orlo
    tappeto(m, 'buca', buca, 2, 0, 1, 'buca')
    tappeto(m, 'pendio', pendio, 2, 0, 2, lati)
    tappeto(m, 'orlo', orlo, 2, 0, 3, lati)
    tappeto(m, 'colmo', macchia(2161, 2, 1, 18, 15, 2, 0.9) & orlo, 2, 3, 2, {'lati': 'zolle', 'up': 'zolle', 'down': 'zolle'})
    tappeto(m, 'sparsa', sparsa, 2, 0, 1, {'lati': 'zolle', 'up': 'sopra', 'down': 'zolle'})
    r = random.Random(2162)
    for n in range(9):
        a = r.uniform(0, 2 * math.pi)
        dist = r.uniform(15, 21)
        lato = r.choice((2, 3, 3))
        girato(m, f'zolla_{n + 1}', (math.cos(a) * dist, math.sin(a) * dist * 0.85), (lato, lato - 1, lato), 'zolle', r.randint(-40, 40), 3)
    # I gusci rotti: una placca curva, coi due bordi rialzati; girati, sparsi nella buca e sull'orlo.
    for n, (x, z, y, largo, fondo, giro) in enumerate(((-3, 2, 1, 4, 3, 20), (4, -2, 1, 3, 3, -35), (-12, -9, 3, 4, 3, 60), (13, 7, 3, 3, 2, -10),
                                                       (6, 12, 3, 4, 3, 45))):
        girato(m, f'guscio_{n + 1}', (x, z), (largo, 1, fondo), {'lati': 'guscio', 'up': 'dentro', 'down': 'guscio'}, giro, y)
        for k, dx in enumerate((-largo / 2 - 0.5, largo / 2 + 0.5)):
            c, s = math.cos(math.radians(giro)), math.sin(math.radians(giro))
            girato(m, f'guscio_{n + 1}_bordo_{k + 1}', (x + dx * c, z - dx * s), (1, 2, fondo), 'guscio', giro, y)
    # Il guscio grande, aperto verso la buca: il fondo, due fianchi e il dorso, alti 6 unità.
    r0 = (-14, 6)
    for nome, (dx, dz, w, h, p) in (('fondo', (0, 0, 8, 1, 6)), ('fianco_1', (-3.5, 0, 1, 5, 6)), ('fianco_2', (3.5, 0, 1, 5, 6)),
                                    ('dorso', (0, 2.5, 6, 6, 1)), ('punta', (0, 1.5, 4, 1, 2))):
        y0 = 3 if nome == 'fondo' else 9 if nome == 'punta' else 4
        girato(m, f'guscio_grande_{nome}', (r0[0] + dx, r0[1] + dz), (w, h, p), {'lati': 'guscio', 'up': 'dentro', 'down': 'guscio'}, 0, y0)
        m.cubi[-1]['rotation'] = [0, 30, 0]
        m.cubi[-1]['origin'] = [r0[0], y0, r0[1]]
    m.pulisci(fondo=0)
    return m


# ---- radici a terra --------------------------------------------------------------------------------------------

def radici_terra():
    """Radici che corrono sul pavimento, 3 × 2,5 m: quattro grosse che si torcono e si assottigliano, coi rami sottili, e un
    tratto che esce da terra ad arco. Non fermano."""
    m = Tema('amb_radici_terra', {'radici': radici(32, 32, 2171), 'testa': radici(32, 16, 2172)})
    lati = {'lati': 'radici', 'up': 'testa', 'down': 'testa'}
    r = random.Random(2173)
    n = 0

    def corri(x, z, verso, largo, tratti, ramo=True):
        nonlocal n
        for t in range(tratti):
            lungo = r.randint(5, 7)
            cx, cz = x + math.cos(verso) * lungo / 2, z + math.sin(verso) * lungo / 2
            n += 1
            alto = max(1, largo - (1 if largo > 2 else 0))
            y0 = 1 if (largo >= 3 and t == 2) else 0  # l'arco: un tratto staccato da terra
            giro = -math.degrees(verso)
            giro = (giro + 90) % 180 - 90
            girato(m, f'radice_{n}', (cx, cz), (lungo + 1, alto, largo), lati, round(giro * 2) / 2, y0)
            if y0:
                girato(m, f'radice_{n}_piede', (x, z), (2, 1, largo), lati, round(giro * 2) / 2, 0)
            x, z = x + math.cos(verso) * lungo, z + math.sin(verso) * lungo
            verso += r.uniform(-0.45, 0.45)
            if ramo and largo >= 2 and r.random() < 0.45:
                corri(x, z, verso + r.choice((-1, 1)) * r.uniform(0.7, 1.2), 1, r.randint(1, 2), False)
            if t >= tratti // 2 and largo > 1:
                largo -= 1
    for x, z, verso, largo, tratti in ((-22, -12, 0.35, 3, 6), (-24, 6, -0.15, 3, 7), (-20, 16, -0.5, 2, 5), (-6, -18, 1.2, 2, 4)):
        corri(x, z, verso, largo, tratti)
    m.pulisci(fondo=0)
    return m


# ---- frane e massi ---------------------------------------------------------------------------------------------

def masso(m, nome, x, z, w, h, p, giro, y0=-1):
    m.cubo(nome, (x - w / 2, y0, z - p / 2), (x + w / 2, h, z + p / 2), SASSO, (0, giro, 0), [x, 0, z])


# I massi sparsi della frana piccola: (x, z, largo, alto, fondo, giro).
SPARSI = ((-5, 2, 9, 8, 8, 15), (4, -3, 7, 6, 6, -30), (6, 5, 5, 4, 5, 40), (-2, -6, 5, 3, 4, 10), (-9, -4, 4, 3, 3, -20), (1, 7, 3, 2, 3, 25),
          (9, -7, 3, 2, 3, 5), (-7, 7, 3, 2, 2, -35), (11, 1, 2, 1, 2, 30), (-11, 3, 2, 2, 2, 15))


def frana_piccola():
    """Una frana piccola, 1,5 × 1,5 m: dieci massi della roccia della grotta, girati, il più alto mezzo metro. Fermano i due
    grandi; i sassi si attraversano."""
    m = montagna('amb_frana_piccola')
    for n, s in enumerate(SPARSI):
        masso(m, f'masso_{n + 1}', *s)
    m.senza_fondo()
    m.ferma += [(-8, 0, -1, -2, 8, 5), (2, 0, -5, 6, 6, -1)]
    return m


def mucchio(seme, alto, rx, rz, cx=0, cz=0, muro=False):
    """L'altezza di un mucchio di roccia in (x, z): una cupola schiacciata, mossa dal rumore. Con `muro` sta contro la parete a
    +Z: oltre la linea resta quella della linea."""
    onda = rumore(seme, 10, 10)

    def h(x, z):
        if muro:
            z = min(z, 0)
        q = ((x - cx) / rx) ** 2 + ((z - cz) / rz) ** 2
        return alto * (1 - q) + 6 * (onda(x + 80, z + 80) - 0.5) if q < 1 else 0
    return h


def frana_media():
    """Una frana media, 3,2 × 2,5 m, alta 1,2 m: un mucchio di roccia a gradini e, al piede, massi girati mezzi sepolti. Ferma
    fino a 1 m dove il mucchio è alto."""
    m = montagna('amb_frana_media')
    h = mucchio(2181, 17, 26, 20)
    masse(m, 'massa', piene_di(lambda x, y, z: h(x, z) >= 2 and y < h(x, z), (-28, 28), (-2, 22), (-24, 24), (4, 2, 4)), (4, 2, 4), pietra, CIMA)
    r = random.Random(2182)
    for n in range(8):
        a = 2 * math.pi * n / 8 + r.uniform(-0.3, 0.3)
        w = r.randint(4, 9)
        masso(m, f'masso_{n + 1}', round(math.cos(a) * 22), round(math.sin(a) * 17), w, r.randint(3, w), r.randint(4, w), r.randint(-40, 40))
    m.senza_fondo('masso')
    celle = {(i, k) for i in range(-7, 7) for k in range(-6, 6) if min(h(x, z) for x in (i * 4, i * 4 + 4) for z in (k * 4, k * 4 + 4)) >= 12}
    m.ferma += scatole(celle, 4, 0, 16)
    return m


def frana_grande():
    """Una frana grande contro la parete, 4 × 3 m: la roccia crollata sale dal pavimento fino a 3,2 m contro la linea, a gradini,
    coi massi grandi girati sul pendio e i piccoli al piede. Dove il mucchio passa 1,6 m ferma come una parete (fino a 7 m); più
    in basso, fino a 1 m."""
    m = montagna('amb_frana_grande')
    h = mucchio(2191, 52, 30, 46, muro=True)
    masse(m, 'massa', piene_di(lambda x, y, z: h(x, z) >= 4 and y < h(x, z), (-32, 32), (-4, 56), (-48, 8), (4, 4, 4)), (4, 4, 4), pietra, CIMA)
    r = random.Random(2192)
    for n, (x, z) in enumerate(((-14, -14), (10, -18), (-4, -26), (18, -8), (-22, -6), (2, -10))):
        w = r.randint(8, 13)
        y = max(0, round(h(x, z)) - w // 2)
        masso(m, f'masso_{n + 1}', x, z, w, y + r.randint(w // 2, w), r.randint(7, w), r.randint(-35, 35), y)
    for n in range(7):
        x, z = r.randint(-26, 26), r.randint(-44, -36)
        w = r.randint(3, 6)
        masso(m, f'sasso_{n + 1}', x, z, w, r.randint(2, w), r.randint(3, w), r.randint(-40, 40))
    m.senza_fondo('masso', 'sasso')

    def basso(i, k):
        return min(h(x, z) for x in (i * 4, i * 4 + 4) for z in (k * 4, k * 4 + 4))
    alte = {(i, k) for i in range(-8, 8) for k in range(-12, 0) if basso(i, k) >= 26}
    medie = {(i, k) for i in range(-8, 8) for k in range(-12, 0) if 12 <= basso(i, k) < 26}
    m.ferma += scatole(alte, 4, 0, ALTA + 16) + scatole(medie, 4, 0, 16)
    return m


# ---- il cunicolo -----------------------------------------------------------------------------------------------

CIELO, MEZZO_CUNICOLO, TETTO = 26, 12, ALTA + 16  # il soffitto che ferma, metà della larghezza libera, la cima della roccia


def cunicolo(nome, seme, curva):
    """Un blocco di roccia di 4 × 4 m, alto fino alla cima della lastra delle stanze di 6 m, forato da un cunicolo largo 1,5 m e
    alto 1,625 m: dritto da −Z a +Z, o in curva da +Z (sud) a +X (est), attorno all'angolo (2, 2) m. Dentro, i fianchi e il
    soffitto sono roccia mossa che sta sempre fuori dalle scatole; alle bocche il profilo è lo stesso, e i pezzi si accostano.
    Le facce di fuori arretrano fino a 4 unità, come le pareti, e dai 5,5 m tornano sulla linea; sotto il pavimento la roccia c'è
    solo dove c'è sopra."""
    m = montagna(nome)
    fianco, cielo, fuori = rumore(seme, 6, 6), rumore(seme + 1, 8, 8), rumore(seme + 2, 6, 8)

    def asse(x, z):
        """Quanto dista dall'asse del cunicolo e quanto avanti è lungo l'asse, in unità."""
        if not curva:
            return abs(x), z
        r = math.hypot(x - 32, z - 32)
        return abs(r - 32), math.atan2(32 - z, 32 - x) * 32

    def bocca(x, z):
        if not curva:
            return abs(z) > 26
        return z > 26 or x > 26

    def roccia(x, y, z):
        dist, lungo = asse(x, z)
        if y < 0:
            return dist >= MEZZO_CUNICOLO
        alla_bocca = bocca(x, z)
        w = 0 if y < 4 or alla_bocca else 2 * round(2 * fianco(lungo // 6 * 6 + 50, y // 6 * 6))
        c = 0 if alla_bocca else 2 * round(2 * cielo(x // 6 * 6 + 40, z // 6 * 6 + 40))
        if dist < MEZZO_CUNICOLO + w and y < CIELO + c:
            return False
        # Le facce di fuori: arretrano, ma non attorno alle bocche.
        for lato, quanto, lungo_faccia in (('ovest', x + 32, z), ('est', 32 - x, z), ('nord', z + 32, x), ('sud', 32 - z, x)):
            aperta = lato in (('est', 'sud') if curva else ('nord', 'sud'))
            if y < 4 or y > ALTA - 8 or (aperta and dist < MEZZO_CUNICOLO + 6 and y < CIELO + 8):
                continue
            if quanto < 2 * round(2 * fuori(lungo_faccia // 8 * 8 + 100 * len(lato), y // 8 * 8)):
                return False
        return True
    masse(m, 'massa', piene_di(roccia, (-32, 32), (-4, TETTO), (-32, 32), (2, 2, 2)), (2, 2, 2), pietra, CIMA)
    if not curva:
        m.ferma += [(-32, 0, -32, -MEZZO_CUNICOLO, CIELO, 32), (MEZZO_CUNICOLO, 0, -32, 32, CIELO, 32)]
    else:
        def piena(i, k):
            return all(abs(math.hypot(x - 32, z - 32) - 32) >= MEZZO_CUNICOLO for x in (i * 2, i * 2 + 2) for z in (k * 2, k * 2 + 2))
        m.ferma += scatole({(i, k) for i in range(-16, 16) for k in range(-16, 16) if piena(i, k)}, 2, 0, CIELO)
    m.ferma.append((-32, CIELO, -32, 32, TETTO, 32))
    return m


def cunicolo_dritto():
    return cunicolo('amb_cunicolo_dritto', 2201, False)


def cunicolo_curva():
    return cunicolo('amb_cunicolo_curva', 2211, True)


PEZZI = (ragnatela_parete, ragnatela_angolo, ragnatela_soffitto, ragnatela_tesa, nido_ragno, nido_larva, radici_terra,
         frana_piccola, frana_media, frana_grande, cunicolo_dritto, cunicolo_curva)

SOLO_VISTA = d.SOLO_VISTA
RIGHE = {
    'amb_ragnatela_parete': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22',
    'amb_ragnatela_angolo': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22',
    'amb_ragnatela_soffitto': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22',
    'amb_ragnatela_tesa': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22',
    'amb_nido_ragno': '"blocksCamera": false, "castsShadow": false, "visibleTo": 30',
    'amb_nido_larva': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_radici_terra': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_frana_piccola': '"blocksCamera": false, "visibleTo": 30',
    'amb_frana_media': '"blocksCamera": false',
    'amb_frana_grande': '"blocksCamera": false',
    'amb_cunicolo_dritto': '',
    'amb_cunicolo_curva': '',
}
CON_SCENA = {'amb_frana_piccola', 'amb_frana_media', 'amb_frana_grande', 'amb_cunicolo_dritto', 'amb_cunicolo_curva'}


def riga_pezzo(m):
    def n(v):
        return f'{round(v / 16, 4) + 0:g}'
    campi = [f'"id": "{m.nome[4:]}"', f'"{"visual" if m.nome in CON_SCENA else "model"}": "{m.nome}"']
    if getattr(m, 'ferma', None):
        campi.append('"boxes": [' + ', '.join('[' + ', '.join(map(n, s)) + ']' for s in m.ferma) + ']')
    return '    { ' + ', '.join(campi + [c for c in (RIGHE[m.nome],) if c]) + ' }'


def scrivi_pezzi(modelli):
    """Le righe vanno dopo quelle di SNZ-187 (l'ultima è la discesa); quelle di prima di questi pezzi si tolgono."""
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    nuove = {m.nome[4:]: riga_pezzo(m) for m in modelli}
    righe = [r for r in righe if not any(r.startswith(f'    {{ "id": "{i}",') for i in nuove)]
    dopo = next(i for i, r in enumerate(righe) if '"id": "grotta_discesa"' in r) + 1
    righe[dopo:dopo] = [r + ',' for r in nuove.values()]
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))


def scene():
    """La roccia prende lo shader della grotta, come le stalagmiti e le pareti."""
    for nome in sorted(CON_SCENA):
        radice = ''.join(p.capitalize() for p in nome[4:].split('_'))
        scrivi(nome, f'''[gd_scene load_steps=3 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/{nome}.bbmodel" id="1_model"]
[ext_resource type="Material" path="res://asset/materiali/{d.ROCCIA}.tres" id="2_rock"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
surface_material_override/0 = ExtResource("2_rock")
''')


if __name__ == '__main__':
    d.tavolozza()
    modelli = [pezzo() for pezzo in PEZZI]
    for modello in modelli:
        modello.scrivi()
        misure = [(min(c['from'][i] for c in modello.cubi), max(c['to'][i] for c in modello.cubi)) for i in range(3)]
        print(f"{modello.nome}: {modello.triangoli()} triangoli, {len(modello.cubi)} cubi, {len(getattr(modello, 'ferma', []))} scatole,",
              ' × '.join(f'{(b - a) / 16:.2f}' for a, b in misure), 'm')
    scrivi_pezzi(modelli)
    scene()
