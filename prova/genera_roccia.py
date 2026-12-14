"""Le masse di roccia della conca (SNZ-136): pareti, crinale e vette. Lo usa genera_conca.py.

Una parete è un solido a celle, non una pila di blocchi: quanto la roccia arretra a ogni posto e a ogni altezza viene da
strati inclinati e spezzati (Parete) e da chiazze di misura molto diversa. Le celle uguali si uniscono in cubi grandi, e
restano solo le facce che si vedono. La texture si prende dal posto, non dal cubo: passa da un cubo all'altro, e da un
modulo all'altro, senza salti.
"""
import math
import random

from genera_ambienti import LATI, Toppa

NIENTE = {'texture': None, 'uv': [0, 0, 0, 0]}
GIRO = 128  # ogni quante unità la texture della parete ricomincia


# ---- la grana -------------------------------------------------------------------------------------------------

def rumore(seme, passo_x, passo_y, giro=None):
    """Un rumore morbido, da 0 a 1, che in x ricomincia dopo `giro`."""
    valori = {}

    def punto(i, j):
        if giro:
            i %= giro // passo_x
        if (i, j) not in valori:
            valori[i, j] = random.Random(f'{seme} {i} {j}').random()
        return valori[i, j]

    def leggi(x, y):
        i, j = math.floor(x / passo_x), math.floor(y / passo_y)
        a, b = x / passo_x - i, y / passo_y - j
        a, b = a * a * (3 - 2 * a), b * b * (3 - 2 * b)
        return (punto(i, j) * (1 - a) + punto(i + 1, j) * a) * (1 - b) + (punto(i, j + 1) * (1 - a) + punto(i + 1, j + 1) * a) * b
    return leggi


def grana(w, h, toni, seme, giro=None, vene=0.0011):
    """La roccia: macchie larghe di toni vicini, coricate di traverso, la grana di due texel del personaggio, e vene oblique
    spezzate. Nessuna riga orizzontale e nessuna fuga."""
    r = random.Random(seme)
    largo, medio = rumore(seme, 32, 40, giro), rumore(seme + 1, 16, 12, giro)
    t = Toppa(w, h, toni[2])
    alto = len(toni) - 1
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            v = largo(x + y, y) * 0.52 + medio(x + y, y) * 0.32 + r.random() * 0.16
            # Il rumore sta quasi tutto nel mezzo: si allarga, così si usano anche i toni estremi.
            t.rett(x, y, 2, 2, toni[min(alto, max(0, round((v - 0.5) * 1.55 * alto + alto / 2)))])
    for _ in range(int(w * h * vene)):
        x, y, verso, scuro = r.randint(0, w - 1), r.randint(0, h - 1), r.choice((1, 1, 1, -1)), r.choice((0, 0, 1))
        for _ in range(r.randint(5, 22)):
            lungo = r.randint(1, 3)
            for k in range(lungo):
                px = (x + k * verso) % w if giro else x + k * verso
                if 0 <= px < w and 0 <= y < h:
                    t.punto(px, y, toni[scuro])
                    if y + 1 < h and r.random() < 0.35:
                        t.punto(px, y + 1, toni[alto])
            x += verso * lungo
            y -= r.randint(1, 3)
            if r.random() < 0.12:
                x, y = x + verso * r.randint(2, 6), y - r.randint(1, 4)
    return t


# ---- dalle celle ai cubi --------------------------------------------------------------------------------------

def masse(m, nome, piene, passo, sopra, cima, senza=()):
    """Scrive in `m` i cubi di un insieme di celle (i, j, k) di misura `passo`. Le facce in piedi prendono la toppa «parete»,
    alta fino a `cima`, dal posto; quelle di sopra la toppa che dice `sopra(x, y, z, fonda)`. `senza`: i lati che non si
    vedono mai."""
    px, py, pz = passo
    restano, scatole = set(piene), []
    sotto = min(c[1] for c in piene)

    def intera(i0, i1, j0, j1, k0, k1):
        return all((i, j, k) in restano for i in range(i0, i1) for j in range(j0, j1) for k in range(k0, k1))
    for i, j, k in sorted(piene, key=lambda c: (c[1], c[0], c[2])):
        if (i, j, k) not in restano:
            continue
        i1, j1, k1 = i + 1, j + 1, k + 1
        # Non si passa mai un multiplo di 64 unità: lì la texture ricomincia.
        while k1 * pz % 64 and (i, j, k1) in restano:
            k1 += 1
        while i1 * px % 64 and intera(i1, i1 + 1, j, j1, k, k1):
            i1 += 1
        while intera(i, i1, j1, j1 + 1, k, k1):
            j1 += 1
        restano -= {(a, b, c) for a in range(i, i1) for b in range(j, j1) for c in range(k, k1)}
        scatole.append((i, i1, j, j1, k, k1))
    for n, (i0, i1, j0, j1, k0, k1) in enumerate(scatole):
        x0, x1, y0, y1, z0, z1 = i0 * px, i1 * px, j0 * py, j1 * py, k0 * pz, k1 * pz
        fuori = {
            'north': any((i, j, k0 - 1) not in piene for i in range(i0, i1) for j in range(j0, j1)),
            'south': any((i, j, k1) not in piene for i in range(i0, i1) for j in range(j0, j1)),
            'west': any((i0 - 1, j, k) not in piene for j in range(j0, j1) for k in range(k0, k1)),
            'east': any((i1, j, k) not in piene for j in range(j0, j1) for k in range(k0, k1)),
            'down': j0 > sotto and any((i, j0 - 1, k) not in piene for i in range(i0, i1) for k in range(k0, k1)),
            'up': any((i, j1, k) not in piene for i in range(i0, i1) for k in range(k0, k1))}
        if not any(v and lato not in senza for lato, v in fuori.items()):
            continue
        fonda = pz * max(sum((i, j1, k) not in piene for k in range(k0, k1)) for i in range(i0, i1))
        alto = cima - y1
        facce = {'north': ('parete', (64 - x1) % GIRO, alto), 'south': ('parete', (64 + x0) % GIRO, alto),
                 'west': ('parete', (64 + z0) % GIRO, alto), 'east': ('parete', (64 - z1) % GIRO, alto),
                 'up': (sopra((x0 + x1) / 2, y1, (z0 + z1) / 2, fonda), x0 % 64, z0 % 64), 'down': ('sotto', x0 % 64, z0 % 64)}
        m.cubo(f'{nome}_{n + 1}', (x0, y0, z0), (x1, y1, z1), facce)
        for lato in LATI:
            if not fuori[lato] or lato in senza:
                m.cubi[-1]['faces'][lato] = dict(NIENTE)


def piene_di(regola, x, y, z, passo):
    """Le celle il cui mezzo sta nella roccia: `regola(x, y, z)`."""
    px, py, pz = passo
    return {(i, j, k) for i in range(x[0] // px, x[1] // px) for j in range(y[0] // py, y[1] // py) for k in range(z[0] // pz, z[1] // pz)
            if regola((i + 0.5) * px, (j + 0.5) * py, (k + 0.5) * pz)}


# ---- le pareti ------------------------------------------------------------------------------------------------

# Dove due pezzi si toccano hanno tutti questo profilo: le quote degli strati, la cima e le chiazze attorno al giunto.
GIUNTO_STRATI, GIUNTO_CIMA = (44, 98, 150), 178
GIUNTO_CHIAZZE = (
    (-9, 14, 6), (12, 34, -2), (-14, 58, 2), (7, 72, 9), (-5, 96, -3), (16, 112, 4), (-12, 128, 8), (5, 146, 0), (-8, 168, 5), (12, 186, 10))
ARRETRA = (5, 17, 30, 43)  # quanto sta indietro ogni strato, dal piede alla cima


class Parete:
    """Quanto arretra la roccia lungo una linea, da u0 a u1. `giunti`: se ai due capi comincia un altro pezzo."""

    def __init__(self, seme, u0, u1, giunti=(True, True), alta=(128, 204)):
        r = random.Random(seme)
        self.u0, self.u1, self.giunti = u0, u1, giunti
        self.strati = [self.spezzata(quota, 26, r) for quota in GIUNTO_STRATI]
        self.cima = self.spezzata(GIUNTO_CIMA, 0, r, alta)
        self.chiazze, self.comuni = [], []
        for capo, quale in zip((u0, u1), giunti):
            if quale:
                self.comuni += [(capo + u, y, o) for u, y, o in GIUNTO_CHIAZZE]
        da, a = u0 + (28 if giunti[0] else 0), u1 - (28 if giunti[1] else 0)
        y = 0
        while y < 216:
            u = da + r.randint(-6, 16)
            while u < a:
                self.chiazze.append((u, y + r.randint(-14, 14), r.choice((-6, -3, 0, 0, 2, 5, 8, 12, 15))))
                u += r.choice((14, 20, 30, 44))  # chiazze strette e chiazze larghe
            y += r.choice((16, 24, 36))
        self.chiazze += self.comuni

    def spezzata(self, quota, scarto, r, fra=None):
        """Una linea inclinata che ogni tanto si spezza: (u, quota prima, quota dopo)."""
        def capo(giunto):
            return quota if giunto else quota + r.randint(-20, 20)
        primo = capo(self.giunti[0])
        nodi = [(self.u0, primo, primo)]
        u = self.u0 + r.randint(18, 34)
        while u < self.u1 - 16:
            prima = r.randint(*fra) if fra else quota + r.randint(-scarto, scarto)
            dopo = prima + r.choice((-28, -18, 0, 14, 24))
            nodi.append((u, prima, min(max(dopo, fra[0]), fra[1]) if fra else dopo))
            u += r.randint(20, 44)
        ultimo = capo(self.giunti[1])
        return nodi + [(self.u1, ultimo, ultimo)]

    @staticmethod
    def leggi(nodi, u):
        for (a, _, va), (b, vb, _) in zip(nodi, nodi[1:]):
            if a <= u <= b:
                return va + (vb - va) * (u - a) / (b - a)
        return nodi[0][2] if u < nodi[0][0] else nodi[-1][1]

    def arretra(self, u, y):
        """Di quante unità la roccia sta dietro la linea, o None sopra la cima."""
        if y > self.leggi(self.cima, u):
            return None
        strato = sum(y > self.leggi(linea, u) for linea in self.strati)
        al_giunto = (self.giunti[0] and u < self.u0 + 8) or (self.giunti[1] and u > self.u1 - 8)

        def lontano(c):  # chiazze coricate di traverso
            a, b = u - c[0], y - c[1]
            return (a + 0.45 * b) ** 2 * 0.55 + (b - 0.25 * a) ** 2
        scarto = min(self.comuni if al_giunto else self.chiazze, key=lontano)[2]
        return min(54, max(2, ARRETRA[strato] + scarto + y * 0.02))


# ---- crinale e vette ------------------------------------------------------------------------------------------

def rilievo(m, cime, largo, fondo, davanti, passo, seme, sopra, ruvido):
    """Una montagna lontana: per ogni casella l'altezza che le danno le cime (x, z, alta, quanto scende per unità in x e in z)
    e il rumore."""
    grosso, fine = rumore(seme, 40, 34), rumore(seme + 1, 14, 12)
    celle = set()
    meta = largo // 2
    for i in range(-meta // passo, meta // passo):
        for k in range(0, fondo // passo):
            x, z = (i + 0.5) * passo, (k + 0.5) * passo
            alto = max(a - abs(x - cx) * sx - abs(z - cz) * sz for cx, cz, a, sx, sz in cime)
            alto += (grosso(x + 300, z) - 0.5) * ruvido * 2 + (fine(x + 300, z) - 0.5) * ruvido
            alto = min(alto, 232)
            celle |= {(i, j, k + davanti // passo) for j in range(0, max(1, round(alto / passo)))}
    masse(m, 'massa', celle, (passo, passo, passo), sopra, 240, senza=('south', 'down'))
