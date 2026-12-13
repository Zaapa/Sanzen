"""Disegna i pezzi della conca (SNZ-136): pareti di roccia, vette, passaggio, cascata, laghetto, verde e fuoco da campo.

Gli attrezzi sono di genera_ambienti.py. Scrive i modelli e i PNG in gioco/asset/modelli, i colori «montagna, …» in
tavolozza.json, le righe dei pezzi in gioco/dati/pezzi.json (le scatole vengono dalle stesse misure dei cubi) e, con
genera_conca_luogo.py, le scene di ciò che si muove e il luogo di prova conca_campione. Dopo: strumenti/verifica_modelli
--correggi. Riscrive i pezzi da capo: chi ne ritocca uno in Blockbench lo toglie prima da PEZZI.

Ogni pezzo di parete guarda −Z: la roccia sta fra la linea z = 0 e z = 4 m, e niente passa la linea.

    python prova/genera_conca.py
"""
import json
import os
import random

import genera_ambienti
from genera_ambienti import CARTELLA, LATI, Modello, T, Toppa, corteccia, erba_sopra, foglie, piastrelle, terra_lato
from genera_roccia import Parete, grana, masse, piene_di, rilievo

GIOCO = os.path.join(CARTELLA, '..', '..')
COLORI = {
    'montagna, roccia calda': ['#55483f', '#69594c', '#7e6b5b', '#93806c', '#a8947e', '#bda992'],
    'montagna, roccia lontana': ['#6f6468', '#80747a', '#92868a', '#a5989a', '#b8abaa'],
    'montagna, neve': ['#c3ccd6', '#d9e0e5', '#eceff0', '#f8f6f1'],
    'montagna, pino': ['#2e3b2b', '#3b4b33', '#4b5c3b', '#5f6e45', '#78804e'],
    'montagna, acqua': ['#2c5560', '#3a6b74', '#4d8489', '#6fa5a3', '#a3cbc4', '#e2f0ea'],
    'montagna, fondale': ['#4b4a3c', '#5c5a48', '#6e6a55', '#827c64'],
    'montagna, ninfea': ['#4a6238', '#5d7844', '#758f52', '#d98fa0', '#f2c7cd'],
    'montagna, brace': ['#8f2f14', '#d4551c', '#f58a2c', '#ffc65a'],
}
T.update({nome.split(', ')[1]: [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in toni] for nome, toni in COLORI.items()})

ALTO = 160  # fin dove arrivano le scatole delle pareti, in unità: 10 m, più delle cime, così non c'è niente su cui salire
VERSI = {'north': (2, 0), 'south': (2, 1), 'west': (0, 0), 'east': (0, 1), 'down': (1, 0), 'up': (1, 1)}
NIENTE = {'texture': None, 'uv': [0, 0, 0, 0]}


# ---- toppe ----------------------------------------------------------------------------------------------------

def prato(w, h, seme):
    e = T['erba']
    r = random.Random(seme)
    t = piastrelle(w, h, e[1:4], seme, w * h // 8)
    for _ in range(w * h // 45):
        x, y = r.randint(1, w - 2), r.randint(1, h - 3)
        t.punto(x, y, e[4])
        t.punto(x, y + 1, e[0])
    genera_ambienti.foglie_cadute(t, w * h // 160, r)
    return t


def scroscio():
    """L'acqua che cade: strisce lunghe due texel. Si ripete in tondo, perché lo shader la fa scorrere."""
    a = T['acqua']
    r = random.Random(361)
    t = Toppa(64, 64, a[3])
    for x in range(0, 64, 2):
        y = 0
        while y < 64:
            lungo = min(r.randint(5, 18), 64 - y)
            t.rett(x, y, 2, lungo, a[r.choice((2, 3, 3, 4, 4, 5))])
            y += lungo
    for _ in range(26):
        t.rett(r.randint(0, 63), r.randint(0, 50), 1, r.randint(4, 12), a[5])
    return t


# ---- attrezzi -------------------------------------------------------------------------------------------------

class Pezzo(Modello):
    """Un modello che può dividere la texture con altri, toglie da sé le facce coperte e ricorda che cosa ferma."""

    def __init__(self, nome, largo, alto, immagine=None):
        super().__init__(nome, largo, alto)
        if immagine:
            self.immagini[0] = (immagine, *self.immagini[0][1:])
        self.ferma = []  # scatole in unità: x0, y0, z0, x1, y1, z1

    def immagine(self, nome, largo, alto):
        self.immagini.append((nome, Toppa(largo, alto, None), []))
        return len(self.immagini) - 1

    def pulisci(self, senza=(), fondo=None):
        """Toglie le facce tutte coperte da altri cubi, quelle di sotto fino a `fondo`, e i lati di `senza`."""
        dritti = [c for c in self.cubi if not any(c['rotation'])]
        for c in self.cubi:
            for lato in LATI:
                if lato in senza or lato == 'down' and fondo is not None and c['from'][1] <= fondo or not any(c['rotation']) and self.coperta(c, *VERSI[lato], dritti):
                    c['faces'][lato] = dict(NIENTE)
        # Due facce sullo stesso piano sfarfallano: quella tutta dentro l'altra si toglie.
        for lato in LATI:
            asse, verso = VERSI[lato]
            a, b = (i for i in range(3) if i != asse)
            for c in dritti:
                for o in dritti:
                    if o is not c and o['faces'][lato]['texture'] is not None and o['to' if verso else 'from'][asse] == c['to' if verso else 'from'][asse] \
                            and all(o['from'][i] <= c['from'][i] and c['to'][i] <= o['to'][i] for i in (a, b)):
                        c['faces'][lato] = dict(NIENTE)

    @staticmethod
    def coperta(c, asse, verso, altri):
        piano = c['to'][asse] + 0.25 if verso else c['from'][asse] - 0.25
        a, b = (i for i in range(3) if i != asse)
        vicini = [o for o in altri if o is not c and o['from'][asse] < piano < o['to'][asse] and all(o['from'][i] < c['to'][i] and o['to'][i] > c['from'][i] for i in (a, b))]
        # I bordi dei vicini tagliano la faccia in rettangoli: ognuno dev'essere dentro uno di loro.
        ta, tb = (sorted({c['from'][i], c['to'][i], *(min(max(o[k][i], c['from'][i]), c['to'][i]) for o in vicini for k in ('from', 'to'))}) for i in (a, b))
        return bool(vicini) and all(any(o['from'][a] < (p + q) / 2 < o['to'][a] and o['from'][b] < (s + t) / 2 < o['to'][b] for o in vicini)
                                    for p, q in zip(ta, ta[1:]) for s, t in zip(tb, tb[1:]))

    def triangoli(self):
        return 2 * sum(f['texture'] is not None for c in self.cubi for f in c['faces'].values())


CIMA = 216  # l'altezza in cui la texture della parete comincia: 13,5 m
PASSO = (8, 8, 4)


def montagna(nome):
    """Un pezzo di parete: tutti con la stessa texture, amb_montagna.png."""
    m = Pezzo(nome, 256, 256, 'amb_montagna')
    c = T['roccia calda']
    m.toppa('parete', grana(128, CIMA + 8, c[:5], 301, giro=128))
    m.toppa('sopra', grana(64, 64, c[2:], 304, vene=0.0004))
    m.toppa('prato', prato(64, 64, 305))
    m.toppa('sotto', grana(64, 64, c[:4], 302, vene=0.0004))
    m.toppa('masso', grana(64, 48, c[1:], 303, vene=0.0008))
    m.toppa('ago', foglie(64, 32, 'pino', (0, 1, 2, 3, 4), 307))
    m.toppa('arancio', foglie(32, 32, 'foglie arancio', (1, 2, 3, 4, 5), 308))
    m.toppa('ocra', foglie(32, 32, 'foglie ocra', (1, 2, 3, 4, 5), 309))
    m.toppa('fusto', corteccia(16, 112, 310))
    return m


def copre(seme):
    """Che cosa c'è sopra una roccia: erba sui gradoni bassi e profondi, a tratti, pietra sul resto."""
    def quale(x, y, z, fonda):
        return 'prato' if fonda >= 8 and y < 150 and random.Random(f'{seme} {x // 40} {y // 24}').random() < 0.75 else 'sopra'
    return quale


SASSO = {'lati': 'masso', 'up': 'sopra', 'down': 'sotto'}


def massi(m, seme, posti):
    """I massi al piede, di misure molto diverse e girati: (x, z, largo, alto, fondo). I grandi hanno una spalla più bassa."""
    r = random.Random(seme)
    for i, (x, z, w, h, p) in enumerate(posti):
        giro = r.randint(-34, 34)
        m.cubo(f'masso_{i + 1}', (x - w // 2, -8, z - p // 2), (x - w // 2 + w, h, z - p // 2 + p), SASSO, (0, giro, 0), [x, 0, z])
        if w >= 12:
            a, b, c = w * 2 // 3, h * 3 // 5, p * 2 // 3
            dx = r.choice((-1, 1)) * (w // 2)
            m.cubo(f'masso_{i + 1}_spalla', (x + dx - a // 2, -8, z - c // 2 - 2), (x + dx - a // 2 + a, b, z - c // 2 - 2 + c), SASSO,
                   (0, giro + r.randint(15, 40), 0), [x + dx, 0, z])


def gradoni(celle, quanto, y0=40, y1=150):
    """I posti in piano, fondi almeno `quanto` unità: (x, y, z) del mezzo, dal più fondo."""
    px, py, pz = PASSO
    posti = {}
    for i, j, k in celle:
        if (i, j + 1, k) not in celle and y0 <= (j + 1) * py <= y1:
            posti.setdefault((i, j + 1), []).append(k)
    piani = [(len(k) * pz, (i + 0.5) * px, j * py, (min(k) + max(k) + 1) / 2 * pz) for (i, j), k in posti.items() if len(k) * pz >= quanto]
    return [(x, y, z) for _, x, y, z in sorted(piani, reverse=True)]


def verde(m, celle, seme, pini=(), macchie=()):
    """Alberi e cespugli sui gradoni, lontani fra loro. `pini`: le altezze; `macchie`: i colori."""
    r, presi = random.Random(seme), []

    def posto(quanto):
        liberi = [p for p in gradoni(celle, quanto) if all(abs(p[0] - q[0]) + abs(p[1] - q[1]) / 2 > 22 for q in presi)]
        if not liberi:
            return None
        presi.append(r.choice(liberi[:6]))
        return presi[-1]
    for i, alto in enumerate(pini):
        qui = posto(12)
        if qui:
            conifera(m, f'pino_{i + 1}', r, *qui, alto, 6)
    for i, colore in enumerate(macchie):
        qui = posto(8)
        if qui:
            macchia(m, f'macchia_{i + 1}', *map(int, qui), colore)


def conifera(m, nome, r, x, y, z, alto, palchi):
    """Un pino snello e irregolare: il fusto si vede fra un palco e l'altro, e i palchi sono girati, fuori asse e di misure diverse."""
    x, y, z = int(x), int(y), int(z)
    g = 1 if alto < 130 else 2
    m.cubo(f'{nome}_fusto', (x - g, y - 2, z - g), (x + g, y + alto * 4 // 5, z + g), 'fusto')
    da = alto * (0.16 + 0.05 * r.random())
    passo = (alto - da) / palchi
    for i in range(palchi):
        quanto = 1 - i / palchi
        raggio = max(2, round(alto * 0.165 * quanto ** 0.85 * r.choice((0.78, 0.95, 1, 1.08))))
        corto = max(2, round(raggio * r.uniform(0.7, 1)))
        base = round(y + da + passo * i)
        dx, dz = (0, 0) if i == palchi - 1 else (r.randint(-g, g), r.randint(-g, g))
        giro = r.choice((0, 18, 35, 52, 70)) + r.randint(-6, 6)
        perno = [x + dx, base, z + dz]
        spesso = max(3, round(passo * 0.6))
        m.cubo(f'{nome}_palco_{i + 1}', (x + dx - raggio, base, z + dz - corto), (x + dx + raggio, base + spesso, z + dz + corto), 'ago', (0, giro, 0), perno)
        # La parte di sopra, più stretta: il palco scende verso la punta dei rami.
        sopra = max(1, round(raggio * 0.6))
        m.cubo(f'{nome}_palco_{i + 1}_alto', (x + dx - sopra, base + spesso, z + dz - sopra), (x + dx + sopra, base + max(spesso + 1, round(passo) + 2), z + dz + sopra),
               'ago', (0, giro + 30, 0), perno)


def macchia(m, nome, x, y, z, colore):
    """Un cespuglio basso: tre masse di foglie. Sta a mezza unità dalla griglia della roccia: nessuna faccia è sullo stesso piano."""
    x, z = x + 0.5, z + 0.5
    m.cubo(f'{nome}_a', (x - 6, y, z - 4), (x + 5, y + 7, z + 5), colore)
    m.cubo(f'{nome}_b', (x - 2, y, z - 6), (x + 9, y + 5, z + 2), colore)
    m.cubo(f'{nome}_c', (x - 4, y + 3, z - 2), (x + 2, y + 10, z + 3), colore)
    m.senza_fondo(nome)


def parete(nome, seme, mezzo, pini=(), macchie=(), sassi=()):
    """Un modulo dritto. La collisione è a celle intere, dalla linea: la faccia irregolare non la sente nessuno, e non c'è
    niente in cui incastrarsi."""
    m = montagna(nome)
    p = Parete(seme, -mezzo, mezzo)
    celle = piene_di(lambda x, y, z: (a := p.arretra(x, y)) is not None and z > a, (-mezzo, mezzo), (-8, CIMA), (0, 64), PASSO)
    masse(m, 'massa', celle, PASSO, copre(seme), CIMA)
    verde(m, celle, seme, pini, macchie)
    massi(m, seme, sassi)
    m.ferma.append((-mezzo, 0, 0, mezzo, ALTO, 64))
    return m


# ---- le pareti ------------------------------------------------------------------------------------------------

def parete_a():
    return parete('amb_montagna_a', 1361, 64, (84,), ('arancio', 'ocra'), ((-34, 15, 22, 17, 16), (-14, 9, 9, 6, 8), (30, 12, 13, 9, 12)))


def parete_b():
    return parete('amb_montagna_b', 1362, 64, (70, 52), ('ocra',), ((18, 14, 18, 26, 14), (38, 9, 11, 7, 9), (-42, 11, 14, 8, 13)))


def parete_c():
    return parete('amb_montagna_c', 1367, 64, (), ('arancio', 'ocra', 'arancio'), ((-20, 13, 15, 12, 15), (44, 8, 8, 5, 8)))


def parete_corta():
    return parete('amb_montagna_corta', 1364, 32, (), ('ocra',), ((4, 12, 14, 11, 12),))


def angolo_dentro():
    """L'angolo della conca, a sud-est: le due linee si incontrano nell'origine e la roccia sta a +Z e a +X. Nel mezzo esce
    dalla linea in diagonale, e si arrotonda salendo."""
    m = montagna('amb_montagna_angolo_dentro')
    sud, est = Parete(1365, -64, 0, (True, False)), Parete(1366, 0, 64, (False, True))
    mezzo = Parete(1368, -48, 48, (False, False), (150, 190))

    def roccia(x, y, z):
        a, b = sud.arretra(min(x, 0), y), est.arretra(max(-z, 0), y)
        if (a is not None and z > a) or (b is not None and x > b):
            return True
        c = mezzo.arretra((x - z) / 2, y)  # la diagonale
        return c is not None and x + z > c * 1.9 - 46 + y * 0.12
    celle = piene_di(roccia, (-64, 64), (-8, CIMA), (-64, 64), (8, 8, 8))
    masse(m, 'massa', celle, (8, 8, 8), copre(1365), CIMA)
    massi(m, 1365, ((-26, -13, 13, 20, 11), (-12, -27, 11, 9, 9)))
    for i, (x, z, alto) in enumerate(((-4, -4, 92), (20, 12, 60))):
        conifera(m, f'pino_{i + 1}', random.Random(1365 + i), x, 8 * (1 + max(c[1] for c in celle if (c[0], c[2]) == (x // 8, z // 8))), z, alto, 6)
    m.ferma += [(0, 0, 0, 64, ALTO, 64), (-64, 0, 0, 0, ALTO, 64), (0, 0, -64, 64, ALTO, 0), (-48, 0, -16, 0, ALTO, 0), (-32, 0, -32, 0, ALTO, -16), (-32, 0, -48, 0, ALTO, -32)]
    return m


def angolo_fuori():
    """Lo sperone: la roccia è un quadrato di 4 m a +X e +Z dell'origine, e si vede da −Z e da −X."""
    m = montagna('amb_montagna_angolo_fuori')
    nord, ovest = Parete(1370, 0, 64, (False, True), (120, 190)), Parete(1371, -64, 0, (True, False), (120, 190))

    def roccia(x, y, z):
        a, b = nord.arretra(x, y), ovest.arretra(-z, y)
        return a is not None and b is not None and z > a and x > b and x + z > 10 + y * 0.16
    celle = piene_di(roccia, (0, 64), (-8, CIMA), (0, 64), PASSO)
    masse(m, 'massa', celle, PASSO, copre(1370), CIMA)
    verde(m, celle, 1370, (), ('ocra',))
    massi(m, 1370, ((12, 14, 11, 15, 11),))
    m.ferma += [(0, 0, 0, 64, ALTO, 64)]
    return m


def passaggio():
    """L'arco nella roccia verso la città: due moduli, 16 m. Il vano è largo 6 m e alto 4,5; la volta scende ai lati."""
    m = montagna('amb_montagna_passaggio')
    p = Parete(1373, -128, 128, alta=(140, 204))

    def roccia(x, y, z):
        if abs(x) < 48 and y < (72 if abs(x + 3) < 30 else 56):  # la volta non è a specchio
            return False
        a = p.arretra(x, y)
        if abs(x) < 56 and y < 136:  # sopra il vano la roccia sporge: lastre spezzate
            a = min(a if a is not None else 54, 8 + (y > 100 + x * 0.35) * 12 + (x > 18) * 4)
        return a is not None and z > a
    celle = piene_di(roccia, (-128, 128), (-8, CIMA), (0, 64), PASSO)
    masse(m, 'massa', celle, PASSO, copre(1367), CIMA)
    verde(m, celle, 1373, (78, 60), ('arancio', 'ocra', 'ocra'))
    massi(m, 1373, ((-68, 13, 20, 24, 16), (-96, 10, 10, 7, 10), (66, 12, 14, 12, 14), (104, 11, 12, 18, 12)))
    m.ferma += [(-128, 0, 0, -48, ALTO, 64), (48, 0, 0, 128, ALTO, 64), (-48, 72, 0, 48, ALTO, 64), (-48, 52, 0, -32, 72, 64), (32, 52, 0, 48, 72, 64)]
    return m


def passaggio_porta():
    """Il portone che chiude il passaggio finché non si viaggia: due ante di tronchi, alte 5 m, dietro la volta."""
    m = Pezzo('amb_montagna_porta', 128, 96)
    legno = T['legno']
    m.toppa('tronco', corteccia(64, 80, 371))
    m.toppa('asse', genera_ambienti.venature(64, 16, legno[:4], 372))
    m.toppa('ferro', piastrelle(16, 16, T['ferro'], 373, 24, (2, 4)))
    for i in range(12):
        x = -48 + 8 * i
        m.cubo(f'tronco_{i + 1}', (x, 0, 60 - i % 2), (x + 8, 80 - (i * 5 % 4), 63), 'tronco')
    for anta, x in (('ovest', -46), ('est', 2)):
        for n, y in enumerate((12, 54)):
            m.cubo(f'traversa_{anta}_{n + 1}', (x, y, 56), (x + 44, y + 6, 60), 'asse')
            lato = x + 1 if x < 0 else x + 35
            m.cubo(f'cerniera_{anta}_{n + 1}', (lato, y + 1, 55), (lato + 8, y + 5, 57), 'ferro')
    m.cubo('chiavistello', (-12, 33, 55), (12, 38, 60), 'asse')
    for i, x in enumerate((-9, 6)):
        m.cubo(f'staffa_{i + 1}', (x, 31, 54), (x + 3, 40, 60), 'ferro')
    m.ferma.append((-48, 0, 55, 48, 80, 63))
    m.pulisci(fondo=0)
    return m


def lontana(nome, neve):
    """Crinale e vette: un'unità vale 25 cm, perché materiali/vetta.tres le disegna quattro volte più grandi. Non fermano
    niente e non fanno ombra. Si posano sulla linea delle pareti, e stanno dietro."""
    m = Pezzo(nome, 256, 256, 'amb_vetta' if neve else 'amb_crinale')
    c, bianco = T['roccia lontana'], T['neve']
    muro = grana(128, 240, c, 381, giro=128)
    r = random.Random(386)
    if neve:
        # La neve si posa dall'alto: fitta in cima, a colate più giù.
        for x in range(0, 128, 2):
            filo = 70 + 5 * abs((x // 2 * 7) % 13 - 6) + r.randint(0, 14)
            for y in range(0, filo, 2):
                if r.random() < (filo - y) / 40:
                    muro.rett(x, y, 2, 2, bianco[r.choice((1, 2, 2, 3))])
    else:
        # Il bosco d'autunno sale sul crinale, a macchie.
        for _ in range(420):
            x, y = r.randint(0, 63) * 2, 240 - int(r.triangular(0, 130, 10))
            toni = T[r.choice(('foglie arancio', 'foglie ocra', 'pino', 'pino', 'foglie ocra'))]
            w, h = r.choice((4, 6, 8)), r.choice((4, 6))
            muro.rett(x, y, w, h, toni[2])
            muro.rett(x, y, w, 2, toni[3])
            muro.rett(x, y + h, w, 2, toni[1])
    m.toppa('parete', muro)
    m.toppa('sopra', grana(64, 64, c[1:], 382, vene=0))
    m.toppa('sotto', grana(64, 64, c[:3], 383, vene=0))
    if neve:
        m.toppa('neve', piastrelle(64, 64, bianco[1:], 384, 300, (3, 8)))
    else:
        bosco = foglie(64, 64, 'foglie ocra', (1, 2, 2, 3, 4), 385)
        for _ in range(90):
            x, y, toni = r.randint(0, 58), r.randint(0, 58), T[r.choice(('foglie arancio', 'pino', 'pino'))]
            bosco.rett(x, y, r.randint(3, 6), r.randint(3, 6), toni[2])
            bosco.rett(x, y, 3, 2, toni[3])
        m.toppa('bosco', bosco)
    return m


def vetta(nome, seme, cime):
    """Alta fino a 58 m, larga 56, comincia 24 m dietro la linea. Le cime sono bianche sopra i 36 m circa."""
    m = lontana(nome, True)
    rilievo(m, cime, 224, 112, 96, 8, seme, lambda x, y, z, fonda: 'neve' if y > 144 else 'sopra', 26)
    return m


def vetta_alta():
    return vetta('amb_vetta_alta', 1381, ((8, 60, 236, 2.3, 2.1), (-46, 52, 168, 2.0, 1.9), (60, 44, 142, 1.9, 1.7), (-84, 64, 108, 1.6, 1.5), (30, 24, 120, 1.8, 2.0)))


def vetta_larga():
    return vetta('amb_vetta_larga', 1382, ((-40, 56, 188, 2.1, 1.8), (34, 64, 176, 1.9, 1.7), (-4, 40, 140, 1.6, 1.9), (82, 50, 112, 1.7, 1.6), (-88, 44, 104, 1.8, 1.6)))


def crinale(nome, seme, cime):
    """La seconda fascia: alta 25-33 m, larga 36, da 5 m dietro la linea: due vicini, ogni 32 m, si sovrappongono."""
    m = lontana(nome, False)
    rilievo(m, cime, 144, 64, 24, 8, seme, lambda x, y, z, fonda: 'bosco' if y < 112 else 'sopra', 16)
    return m


def crinale_a():
    return crinale('amb_crinale_a', 1391, ((-22, 44, 132, 1.3, 1.5), (30, 36, 104, 1.1, 1.4), (4, 20, 74, 0.9, 1.1)))


def crinale_b():
    return crinale('amb_crinale_b', 1392, ((24, 48, 118, 1.0, 1.4), (-30, 40, 96, 1.2, 1.3), (-2, 18, 66, 0.8, 1.2)))


# ---- la cascata -----------------------------------------------------------------------------------------------

PELO = -2     # il pelo dell'acqua del laghetto, in unità sotto il terreno
FONDALE = -7  # il fondo: restano 5 unità d'acqua, 31 cm


def cascata():
    """Due moduli, 16 m: la roccia attorno al canale e tre balze, da cui scende l'acqua (amb_cascata_acqua)."""
    return gola('amb_cascata', 1372, 128, (88, 66, 76))


def cascata_stretta():
    """La stessa in un modulo solo, 8 m: accanto ci stanno un passaggio o una fenditura."""
    return gola('amb_cascata_stretta', 1374, 64, (64,))


def gola(nome_pezzo, seme, mezzo, pini):
    m = montagna(nome_pezzo)
    p = Parete(seme, -mezzo, mezzo, alta=(156, 208))

    def roccia(x, y, z):
        a = p.arretra(x, y)
        if abs(x) < 32:  # il canale: tre balze, dove le vuole cascata_acqua()
            if y > 144:
                return False
            a = 8 if y < 48 else 16 if y < 104 else 28
        elif a is None and y < 160 and abs(x) < 48:
            a = 40
        return a is not None and z > a
    celle = piene_di(roccia, (-mezzo, mezzo), (-8, CIMA), (0, 64), PASSO)
    masse(m, 'massa', celle, PASSO, copre(seme), CIMA)
    verde(m, {c for c in celle if abs(c[0] + 0.5) * 8 > 34}, seme, pini, ('arancio', 'ocra'))
    massi(m, seme, tuple(s for s in (
        (-38, 12, 15, 20, 13), (37, 11, 12, 12, 12), (48, 14, 20, 27, 14), (-84, 12, 18, 14, 15), (94, 10, 10, 7, 10), (-54, 10, 9, 7, 9)) if abs(s[0]) < mezzo - 12))
    # Le rocce che spezzano il salto.
    for i, (x, y, z, w, h, f) in enumerate(((-29, 48, 12, 11, 12, 9), (31, 48, 13, 12, 15, 10), (28, 104, 20, 14, 11, 10), (-30, 104, 22, 9, 8, 8))):
        m.cubo(f'scoglio_{i + 1}', (x - w // 2, y - 2, z - f // 2), (x - w // 2 + w, y + h, z - f // 2 + f), SASSO, (0, 20 + 23 * i, 0), [x, y, z])
    m.ferma.append((-mezzo, 0, 0, mezzo, ALTO, 64))
    return m


def cascata_acqua():
    """Le strisce d'acqua e la schiuma, mosse da materiali/cascata.tres e materiali/schiuma.tres."""
    m = Pezzo('amb_cascata_acqua', 64, 64)
    m.toppa('acqua', scroscio())
    s = m.immagine('amb_cascata_acqua_schiuma', 64, 16)
    a = T['acqua']
    m.toppa('schiuma', piastrelle(64, 16, [a[5], T['neve'][2], T['neve'][2], T['neve'][3]], 391, 90, (1, 3)), s)
    # Di ogni salto: da che quota a che quota, il filo, e le strisce (x0, x1, di quanto sta più avanti o più indietro).
    salti = ((147, 105, 22, ((-17, 13, 0), (-21, -14, 1), (10, 18, 1), (-8, 4, -1))),
             (108, 49, 10, ((-22, 8, 0), (5, 19, 1), (-25, -19, 2), (-12, 0, -1))),
             (52, PELO - 4, 2, ((-14, 20, 0), (-25, -11, 1), (17, 27, 1), (-4, 12, -1))))
    for i, (alto, basso, z, strisce) in enumerate(salti):
        for j, (x0, x1, dz) in enumerate(strisce):
            m.cubo(f'salto_{i + 1}_{j + 1}', (x0, basso, z + dz), (x1, alto - dz, z + dz + 2), 'acqua')
    # L'acqua in piano: sopra la gola e sulle due balze.
    m.cubo('piano_1', (-20.5, 143.5, 23.5), (17.5, 145.5, 63.5), 'acqua')
    m.cubo('piano_2', (-24.5, 104.5, 11.5), (19.5, 106.5, 29.5), 'acqua')
    m.cubo('piano_3', (-25.5, 48.5, 3.5), (26.5, 50.5, 17.5), 'acqua')
    r = random.Random(392)
    # La schiuma: ogni cubo prende una striscia di 8 texel, e lo shader lo riconosce da lì e lo muove intero. In fondo è più
    # fitta contro la roccia, e si abbassa andando verso il largo; sulle balze pochi cubi.
    posti = [(x, PELO - 1, r.randint(-4, 0), r.randint(3, 6)) for x in range(-29, 29, 5)]
    posti += [(x, PELO - 1, r.randint(-12, -7), r.randint(2, 4)) for x in range(-25, 24, 7)]
    posti += [(x, PELO - 1, r.randint(-21, -15), 2) for x in range(-18, 20, 11)]
    posti += [(x, 105, 8, r.randint(4, 6)) for x in (-18, -6, 5, 13)] + [(x, 49, 0, r.randint(4, 6)) for x in (-21, -9, 3, 17)]
    for i, (x, y, z, alto) in enumerate(posti):
        w, p = r.randint(3, 6), r.randint(3, 5)
        x, y, z = x + 0.5, y + 0.5, z + 0.5  # l'acqua sta sulle unità intere: così nessuna faccia è sullo stesso piano
        m.cubo(f'schiuma_{i + 1}', (x, y, z), (x + w, y + alto, z + p), ('schiuma', 8 * (i % 8) + 1, 1))
    # Gli spruzzi: cubetti che lo shader lancia da sotto il pelo e fa ricadere. Ognuno ha il suo quadretto di quattro texel.
    for i in range(32):
        lato = 2 if i % 3 == 0 else 1
        x, z = -25.5 + i % 8 * 6 + r.randint(0, 3), -12.5 + i // 8 * 3 + r.randint(0, 1) * 0.5
        m.cubo(f'spruzzo_{i + 1}', (x, PELO - 6, z), (x + lato, PELO - 6 + lato, z + lato), ('schiuma', i % 16 * 4 + 1, 9 + i // 16 * 4))
    m.pulisci(senza=('south', 'down'))
    return m


# ---- il laghetto ----------------------------------------------------------------------------------------------

# La cella del laghetto prende il posto di quella del terreno: il suo prato sta a 16, il pelo dell'acqua a 14, il fondo a 9.
FONDO = 16 + FONDALE
# I gradini della riva, dal prato al fondo: quanto è lungo, quanto è alto, di che cosa è fatto.
RIVA = ((5, 16, 'prato'), (3, 15, 'terra'), (4, 12, 'bagnata'), (4, 10, 'bagnata'))


def laghetto_base(nome):
    m = Pezzo(nome, 64, 32, 'amb_laghetto')
    f = T['fondale']
    fondo = piastrelle(16, 16, f[:3], 401, 34)
    r = random.Random(402)
    for _ in range(5):
        x, y, w = r.randint(1, 11), r.randint(1, 12), r.randint(2, 4)
        fondo.rett(x, y + 1, w, 2, f[0])
        fondo.rett(x, y, w, 2, f[3])
    m.toppa('fondo', fondo)
    m.toppa('prato', erba_sopra(403))
    m.toppa('terra', piastrelle(16, 16, T['terra'][1:], 404, 34))
    m.toppa('bagnata', piastrelle(16, 16, [T['terra'][0], T['terra'][1], f[2]], 405, 34))
    m.toppa('sponda', terra_lato(406, T['erba'], (1, 3)))
    m.toppa('sasso', piastrelle(16, 16, T['roccia'][1:4], 407, 34))
    m.toppa('sasso_sopra', piastrelle(16, 16, T['roccia'][2:], 408, 34))
    acqua = m.immagine('amb_laghetto_acqua', 16, 16)
    toni = Toppa(16, 16, T['acqua'][1])
    for i, tono in enumerate((0, 1, 2, 4)):  # quattro colonne di tono, per materiali/acqua_laghetto.tres
        toni.rett(4 * i, 0, 4, 16, T['acqua'][tono])
    m.toppa('acqua', toni, acqua)
    m.cubo('fondo', (-8, 0, -8), (8, FONDO, 8), {'lati': 'bagnata', 'up': ('fondo', 0, 0), 'down': 'bagnata'})
    m.ferma.append((-8, 0, -8, 8, FONDO, 8))
    return m


def gradino(m, nome, x0, x1, z0, z1, alto, sopra):
    materiali = {lato: ('sponda', (x0 if lato in ('north', 'south') else z0) + 8, 0) for lato in LATI[:4]} if sopra == 'prato' else {'lati': sopra}
    m.cubo(nome, (x0, 8, z0), (x1, alto, z1), {**materiali, 'up': sopra, 'down': 'terra'})


def sasso(m, nome, x, z, w, p, y0, y1):
    m.cubo(nome, (x, y0, z), (x + w, y1, z + p), {'lati': 'sasso', 'up': 'sasso_sopra', 'down': 'sasso'})


def chiudi(m):
    """Il pelo dell'acqua, solo la faccia di sopra; e via ciò che sta contro le altre celle, perché i gradini combaciano."""
    m.pulisci(fondo=FONDO)
    for c in m.cubi:
        for lato in LATI[:4]:
            asse, verso = VERSI[lato]
            if c['to' if verso else 'from'][asse] == (8 if verso else -8):
                c['faces'][lato] = dict(NIENTE)
    m.cubo('acqua', (-8, 16 + PELO - 1, -8), (8, 16 + PELO, 8), 'acqua')
    for lato in LATI:
        if lato != 'up':
            m.cubi[-1]['faces'][lato] = dict(NIENTE)
    return m


def laghetto():
    """Il largo: una cella che ferma chi cammina, e basta, fino a mezzo metro sopra il terreno: i colpi e la camera ci passano."""
    m = chiudi(laghetto_base('amb_laghetto'))
    m.ferma = [(-8, 0, -8, 8, 24, 8)]
    return m


def riva(nome, sassi):
    """La terra è a −Z: prato, un filo di terra, due gradini sott'acqua. In mezzo alla cella il filo ondeggia, ai lati no:
    combacia con la vicina."""
    m = laghetto_base(nome)
    z = -8
    for i, (lungo, alto, sopra) in enumerate(RIVA):
        gradino(m, f'gradino_{i + 1}', -8, 8, z, z + lungo, alto, sopra)
        z += lungo
    gradino(m, 'lingua_prato', -4, 1, -3, -2, 16, 'prato')
    gradino(m, 'lingua_terra', 0, 5, 0, 1, 15, 'terra')
    gradino(m, 'lingua_bagnata', -6, -1, 4, 5, 12, 'bagnata')
    for i, posto in enumerate(sassi):
        sasso(m, f'sasso_{i + 1}', *posto)
    return chiudi(m)


def laghetto_riva():
    return riva('amb_laghetto_riva', ((4, -1, 3, 3, 14, 17),))


def laghetto_riva_sassi():
    return riva('amb_laghetto_riva_sassi', ((-7, -2, 5, 5, 11, 18), (-3, 2, 4, 4, 11, 16), (2, -2, 4, 4, 13, 17), (4, 3, 3, 3, 9, 15)))


def a_scalini(m, quali):
    """Le scatole di un angolo, a scalini di un'unità: il corpo li sale da solo. `quali` dà i rettangoli fin dove arriva il filo
    della terra a quella quota, con la stessa pendenza della rampa delle rive dritte."""
    for alto in range(FONDO + 1, 17):
        for x0, z0, x1, z1 in quali(round(8 - 16 * (alto - 0.5 - FONDO) / (16 - FONDO), 2)):
            m.ferma.append((x0, alto - 1, z0, x1, alto, z1))


def laghetto_angolo():
    """L'angolo di un laghetto: la terra è a −Z e a −X."""
    m = laghetto_base('amb_laghetto_angolo')
    z = -8
    for i, (lungo, alto, sopra) in enumerate(RIVA):
        gradino(m, f'gradino_{i + 1}_nord', z, 8, z, z + lungo, alto, sopra)
        if z + lungo < 8:
            gradino(m, f'gradino_{i + 1}_ovest', z, z + lungo, z + lungo, 8, alto, sopra)
        z += lungo
    # L'angolo si smussa: un quadretto di prato e uno di terra in mezzo alla curva.
    gradino(m, 'curva_prato', -3, -1, -3, -1, 16, 'prato')
    gradino(m, 'curva_terra', 0, 3, 0, 3, 15, 'terra')
    sasso(m, 'sasso_1', 1, -2, 5, 4, 13, 18)
    a_scalini(m, lambda f: ((-8, -8, 8, f), (-8, f, f, 8)))
    return chiudi(m)


def laghetto_punta():
    """Dove la riva gira attorno alla terra: solo lo spigolo a −Z −X è terra. Serve a un laghetto a L."""
    m = laghetto_base('amb_laghetto_punta')
    z = -8
    for i, (lungo, alto, sopra) in enumerate(RIVA):
        if i:
            gradino(m, f'gradino_{i + 1}_nord', z, z + lungo, -8, z + lungo, alto, sopra)
            gradino(m, f'gradino_{i + 1}_ovest', -8, z, z, z + lungo, alto, sopra)
        else:
            gradino(m, 'gradino_1', -8, z + lungo, -8, z + lungo, alto, sopra)
        z += lungo
    sasso(m, 'sasso_1', -5, -2, 4, 4, 13, 17)
    a_scalini(m, lambda f: ((-8, -8, f, f),))
    return chiudi(m)


def pontile():
    """Un pontile di 3 × 4 m, piano: si cammina alla quota del terreno. L'origine è a metà del lato a terra, e va verso +Z."""
    m = Pezzo('amb_pontile', 128, 96)
    legno = T['legno']
    for i in range(4):
        m.toppa(f'asse_{i + 1}', genera_ambienti.venature(48, 16, legno[:4] if i % 2 else legno[1:5], 411 + i))
    m.toppa('trave', genera_ambienti.venature(64, 16, legno[:3], 415))
    m.toppa('palo', corteccia(16, 64, 416))
    m.toppa('testa', piastrelle(16, 16, legno[2:5], 417, 24, (1, 3)))
    z = 0
    for i, largo in enumerate((7, 6, 7, 6, 6, 7, 6, 7, 6, 6)):
        corta = (i * 5) % 3
        m.cubo(f'asse_{i + 1}', (-24 + corta, -1.5, z), (24 - (i * 7) % 3, 0.5, z + largo - 1), f'asse_{i % 4 + 1}')
        if i < 9:  # fra un'asse e l'altra c'è il legno, non il vuoto: da sopra si vedrebbe ciò che il gioco disegna a terra
            m.cubo(f'fuga_{i + 1}', (-22, -1, z + largo - 1), (22, 0, z + largo), 'trave')
        z += largo
    for i, x in enumerate((-19, 15)):
        m.cubo(f'trave_{i + 1}', (x, -4, 1), (x + 4, -1, 62), {'lati': 'trave', 'up': 'palo', 'down': 'palo'})
    for i, (x, z, alto) in enumerate(((-26, 22, 5), (23, 24, 4), (-26, 60, 11), (23, 60, 9))):
        m.cubo(f'palo_{i + 1}', (x, -8, z), (x + 3, alto, z + 4), {'lati': 'palo', 'up': 'testa', 'down': 'palo'})
    m.ferma.append((-24, -4, 0, 24, 0, 64))
    m.pulisci(fondo=-8)
    return m


def sassi_laghetto():
    """Massi che escono dall'acqua o stanno sulla riva: si posano a quota 0, e la base va giù fino al fondo."""
    m = Pezzo('amb_sassi_laghetto', 64, 48)
    r = T['roccia']
    m.toppa('lato', piastrelle(32, 32, r[0:4], 411, 90, (2, 6)))
    m.toppa('sopra', piastrelle(32, 32, r[2:], 412, 80, (2, 6)))
    m.toppa('muschio', piastrelle(32, 16, T['erba'][:4], 413, 50, (2, 4)))
    masso = {'lati': 'lato', 'up': 'sopra', 'down': 'lato'}
    for i, (da, a) in enumerate((((-10, -8, -6), (3, 5, 6)), ((-6, 2, -4), (2, 9, 4)), ((3, -8, -3), (11, 1, 5)), ((-4, -8, 6), (4, -1, 10)), ((5, -8, -9), (9, 0, -3)))):
        m.cubo(f'masso_{i + 1}', da, a, masso)
    m.cubo('muschio_1', (-9, 5, -5), (-6, 6, 3), 'muschio')
    m.cubo('muschio_2', (4, 1, -1), (9, 2, 4), 'muschio')
    m.ferma.append((-10, -8, -6, 11, 7, 6))
    m.pulisci(fondo=-8)
    return m


def canne():
    """Un ciuffo di canne con le spighe, alto 1,6 m: si posa a quota 0, in acqua o sulla riva. Lo muove il vento dell'erba."""
    m = Pezzo('amb_canne', 48, 48)
    e = T['steli']
    stelo = Toppa(16, 48, e[2])
    for x in range(16):
        for y in range(48):
            stelo.punto(x, y, e[4] if y < 6 + x % 3 else e[3] if y < 18 + (x * 5) % 4 else e[2] if y < 34 else e[1] if y < 42 else e[0])
    m.toppa('stelo', stelo)
    m.toppa('spiga', piastrelle(16, 16, T['corteccia'][:3], 421, 30, (1, 2)))
    r = random.Random(422)
    for i, (x, z, alto, spiga) in enumerate(((-6, -2, 26, 1), (-3, 3, 31, 0), (-2, -5, 22, 0), (0, 0, 33, 1), (2, 4, 25, 1), (3, -3, 29, 0), (5, 1, 23, 0), (-5, 5, 19, 0), (6, -5, 20, 1))):
        gradi = (-z + r.randint(-2, 2), 0, -x + r.randint(-2, 2))
        piede = [x + 0.5, -8, z + 0.5]
        m.cubo(f'canna_{i + 1}', (x, -8, z), (x + 1, alto - 8, z + 1), ('stelo', i % 15, 48 - alto), gradi, piede)
        if spiga:
            m.cubo(f'spiga_{i + 1}', (x - 0.5, alto - 13, z - 0.5), (x + 1.5, alto - 8, z + 1.5), 'spiga', gradi, piede)
        else:
            m.cubo(f'foglia_{i + 1}', (x + 1, alto // 2 - 12, z), (x + 2, alto // 2 + 2, z + 1), ('stelo', i % 15, 4), (gradi[0], 0, gradi[2] - 14), piede)
    m.senza_fondo()
    return m


def ninfee():
    """Foglie sul pelo dell'acqua e un fiore: si posano a quota 0."""
    m = Pezzo('amb_ninfee', 48, 16)
    v = T['ninfea']
    m.toppa('foglia', piastrelle(16, 16, v[:3], 431, 30, (2, 4)))
    m.toppa('fiore', piastrelle(16, 16, v[3:], 432, 40, (1, 2)))
    m.toppa('cuore', piastrelle(16, 16, T['filo di lana'] + T['foglie ocra'][3:5], 433, 60, (1, 2)))
    for i, (x, z, w) in enumerate(((-8, -6, 7), (1, -8, 5), (-3, 2, 6), (4, 0, 4))):
        # Una foglia tonda: due rettangoli incrociati, il secondo mezza unità più su.
        m.cubo(f'foglia_{i + 1}a', (x, PELO, z + 1), (x + w, PELO + 1, z + w - 1), 'foglia')
        m.cubo(f'foglia_{i + 1}b', (x + 1, PELO + 0.5, z), (x + w - 1, PELO + 1.5, z + w), 'foglia')
    m.cubo('petali_a', (-1.5, PELO + 1, 4), (1.5, PELO + 3, 6), 'fiore')
    m.cubo('petali_b', (-1, PELO + 2, 3), (1, PELO + 4, 7), 'fiore')
    m.cubo('cuore', (-0.5, PELO + 3.5, 4.5), (0.5, PELO + 4.5, 5.5), 'cuore')
    m.senza_fondo()
    return m


# ---- il verde e il fuoco --------------------------------------------------------------------------------------

def albero(nome, seme, alto, palchi):
    m = Pezzo(nome, 112, 208)
    m.toppa('fusto', corteccia(16, 208, seme))
    m.toppa('ago', foglie(96, 80, 'pino', (0, 1, 2, 3, 4), seme + 1))
    r = random.Random(seme)
    conifera(m, 'pino', r, 0, 0, 0, alto, palchi)
    # Le radici, e qualche ramo secco sotto la chioma.
    for i in range(3):
        m.cubo(f'radice_{i + 1}', (0, -2, -1), (4 + alto // 40, 2, 1), 'fusto', (0, 40 + 120 * i + r.randint(-20, 20), 0), [0, 0, 0])
    for i in range(2):
        su = round(alto * (0.09 + 0.05 * i))
        m.cubo(f'ramo_{i + 1}', (0, su, -0.5), (6 + alto // 30, su + 1, 0.5), 'fusto', (0, 80 + 170 * i, 0), [0, su, 0])
    g = 3 + alto // 60
    m.ferma.append((-g, 0, -g, g, min(alto // 2, 80), g))
    return m


def pino():
    return albero('amb_pino', 1401, 96, 7)


def pino_medio():
    return albero('amb_pino_medio', 1402, 160, 9)


def pino_alto():
    return albero('amb_pino_alto', 1403, 224, 11)


def cespuglio():
    m = Pezzo('amb_cespuglio', 64, 64)
    m.toppa('arancio', foglie(32, 32, 'foglie arancio', (1, 2, 3, 4, 5), 451))
    m.toppa('rosse', foglie(32, 32, 'foglie rosse', (0, 1, 2, 3, 4), 452))
    m.toppa('ocra', foglie(32, 32, 'foglie ocra', (1, 2, 3, 4, 5), 453))
    for i, (da, a, c) in enumerate((((-10, 0, -8), (7, 11, 8), 'arancio'), ((-3, 0, -11), (12, 8, 3), 'rosse'), ((-6, 7, -5), (5, 16, 6), 'arancio'),
                                    ((-13, 0, -3), (-4, 9, 10), 'ocra'), ((2, 5, -2), (11, 12, 10), 'rosse'), ((-2, 14, -2), (4, 19, 3), 'ocra'))):
        m.cubo(f'massa_{i + 1}', da, a, c)
    m.pulisci(fondo=0)
    return m


def fuoco_campo():
    """Il fuoco da campo: un cerchio di sassi, la cenere, i ceppi appoggiati al centro e le braci accese. La fiamma è nella scena."""
    m = Pezzo('amb_fuoco_campo', 64, 48)
    m.toppa('sasso', piastrelle(16, 16, T['roccia'][:4], 461, 34))
    m.toppa('sasso_sopra', piastrelle(16, 16, T['roccia'][2:], 462, 34))
    m.toppa('cenere', piastrelle(32, 32, [T['ferro'][2], T['roccia calda'][0], T['roccia'][0], T['roccia'][1]], 463, 120, (1, 4)))
    m.toppa('ceppo', corteccia(16, 16, 464))
    m.toppa('taglio', piastrelle(16, 16, T['legno'][2:], 465, 30, (1, 3)))
    m.toppa('carbone', piastrelle(16, 16, T['ferro'], 466, 30, (2, 3)))
    b = m.immagine('amb_fuoco_campo_emissivo', 16, 16)
    m.toppa('brace', piastrelle(16, 16, T['brace'], 467, 60, (1, 2)), b)
    m.cubo('cenere', (-11, 0, -11), (11, 1, 11), 'cenere')
    r = random.Random(468)
    for i in range(11):
        w, h = r.randint(5, 7), r.randint(3, 6)
        m.cubo(f'sasso_{i + 1}', (-(w // 2), 0, 11), (w - w // 2, h, 11 + r.randint(4, 5)), {'lati': 'sasso', 'up': 'sasso_sopra', 'down': 'sasso'}, (0, round(360 * i / 11), 0), [0, 0, 0])
    for i, (giro, lungo, piega) in enumerate(((10, 14, 24), (82, 12, 20), (155, 14, 27), (228, 13, 22), (300, 13, 25))):
        # Il ceppo scende dal centro verso i sassi: la punta bruciata in mezzo, il taglio chiaro di fuori.
        su = i % 2
        perno = [0, 6.5 + su, 0]
        m.cubo(f'ceppo_{i + 1}', (-1.5, 5 + su, 2), (1.5, 8 + su, lungo), {'lati': 'ceppo', 'up': 'ceppo', 'down': 'ceppo', 'south': 'taglio'}, (piega, giro, 0), perno)
        m.cubo(f'punta_{i + 1}', (-1, 5.5 + su, -1), (1, 7.5 + su, 2), 'carbone', (piega, giro, 0), perno)
    for i, (x, z, w, p, h) in enumerate(((-5, -3, 4, 3, 2), (1, 2, 4, 3, 2), (-2, -2, 4, 4, 3), (3, -5, 3, 3, 2), (-6, 3, 3, 3, 2))):
        m.cubo(f'brace_{i + 1}', (x, 1, z), (x + w, 1 + h, z + p), 'brace')
    m.ferma.append((-13, 0, -13, 13, 12, 13))
    m.senza_fondo('cenere', 'sasso', 'brace')
    return m


PEZZI = (parete_a, parete_b, parete_c, parete_corta, angolo_dentro, angolo_fuori, passaggio, passaggio_porta, crinale_a, crinale_b, vetta_alta, vetta_larga, cascata, cascata_stretta, cascata_acqua,
         laghetto, laghetto_riva, laghetto_riva_sassi, laghetto_angolo, laghetto_punta, pontile, sassi_laghetto, canne, ninfee, pino, pino_medio, pino_alto, cespuglio, fuoco_campo)

# ---- pezzi.json e la tavolozza --------------------------------------------------------------------------------

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
# Come il terreno: regge chi ci cammina e ferma la camera, non il passo.
DI_TERRA = '"blocksWalk": false, "castsShadow": false'
# Che cosa dice la riga oltre al modello e alle scatole. amb_cascata_acqua non è un pezzo: sta nella scena della cascata.
RIGHE = {
    'amb_montagna_a': '', 'amb_montagna_b': '', 'amb_montagna_c': '', 'amb_montagna_corta': '', 'amb_montagna_angolo_dentro': '', 'amb_montagna_angolo_fuori': '',
    'amb_montagna_passaggio': '', 'amb_montagna_porta': '', **{nome: f'{SOLO_VISTA}, "castsShadow": false' for nome in ('amb_crinale_a', 'amb_crinale_b', 'amb_vetta_alta', 'amb_vetta_larga')},
    'amb_cascata': '', 'amb_cascata_stretta': '', 'amb_laghetto': '"blocksCamera": false, "castsShadow": false, "turns": true', 'amb_pontile': '"blocksWalk": false', 'amb_laghetto_riva': DI_TERRA, 'amb_laghetto_riva_sassi': DI_TERRA, 'amb_laghetto_angolo': DI_TERRA,
    'amb_laghetto_punta': DI_TERRA, 'amb_sassi_laghetto': '', 'amb_canne': f'{SOLO_VISTA}, "castsShadow": false', 'amb_ninfee': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 60',
    'amb_pino': '"hides": 1', 'amb_pino_medio': '"hides": 2', 'amb_pino_alto': '"hides": 2', 'amb_cespuglio': SOLO_VISTA, 'amb_fuoco_campo': '"blocksCamera": false',
}
IN_SCENA = {'amb_crinale_a', 'amb_crinale_b', 'amb_vetta_alta', 'amb_vetta_larga', 'amb_cascata', 'amb_cascata_stretta', 'amb_laghetto', 'amb_laghetto_riva', 'amb_laghetto_riva_sassi', 'amb_laghetto_angolo', 'amb_laghetto_punta', 'amb_canne', 'amb_fuoco_campo'}


def riga_pezzo(m):
    def n(v):
        return f'{round(v / 16, 4) + 0:g}'
    campi = [f'"id": "{m.nome[4:]}"', f'"{"visual" if m.nome in IN_SCENA else "model"}": "{m.nome}"']
    if m.ferma:
        campi.append('"boxes": [' + ', '.join('[' + ', '.join(map(n, s)) + ']' for s in m.ferma) + ']')
    if m.nome in ('amb_laghetto_riva', 'amb_laghetto_riva_sassi'):
        campi.append(f'"ramp": [-0.5, {n(FONDO)}, -0.5, 0.5, 1, 0.5]')
    return '    { ' + ', '.join(campi + [c for c in (RIGHE[m.nome],) if c]) + ' }'


def scrivi_pezzi(modelli):
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    nuove = {m.nome[4:]: riga_pezzo(m) for m in modelli if m.nome in RIGHE}
    # Lo stesso aspetto del largo, ma si cammina sul fondo: sta sotto il pontile, o dove si vuole un guado.
    nuove['laghetto_basso'] = f'    {{ "id": "laghetto_basso", "visual": "amb_laghetto", "boxes": [[-0.5, 0, -0.5, 0.5, {FONDO / 16}, 0.5]], {DI_TERRA}, "turns": true }}'
    righe = [r for r in righe if not any(r.startswith(f'    {{ "id": "{i}",') for i in nuove)]
    dopo = next(i for i, r in enumerate(righe) if '"id": "roccia"' in r) + 1
    righe[dopo:dopo] = [r + ',' for r in nuove.values()]
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))


def tavolozza():
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = [v for v in json.load(f)['colors'] if not v['name'].startswith('montagna, ')]
    presi = {v['color'] for v in voci}
    for nome, toni in COLORI.items():
        for i, c in enumerate(toni):
            assert c not in presi, f'{c} c’è già: {nome}'
            voci.append({'color': c, 'name': f'{nome} {i + 1}'})
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


def controlla_schiuma(m):
    """Le particelle nel gioco si vedevano nere, e senza finestra non si misura: la schiuma e gli spruzzi sono cubi del modello, coi colori
    della texture, tutti chiari, e in nessuna scena della cascata c'è un nodo di particelle."""
    _, tela, _ = m.immagini[1]
    assert min(sum(c) / 3 for riga in tela.p for c in riga if c) > 215, 'la schiuma ha un colore scuro'
    assert sum(c['name'].startswith('spruzzo_') for c in m.cubi) >= 24, 'gli spruzzi non sono cubi del modello'
    for nome in ('amb_cascata', 'amb_cascata_stretta', 'amb_cascata_acqua'):
        with open(os.path.join(GIOCO, 'scenes', 'visual', nome + '.tscn'), encoding='utf-8') as f:
            testo = f.read()
        assert 'Particles3D' not in testo and 'spruzzi.tscn' not in testo, f'{nome}: particelle'


def controlla(m):
    """Ciò che si può dire coi numeri delle pareti: la roccia sta nelle scatole, e le scatole arrivano da terra a 10 m."""
    if not m.nome.startswith(('amb_montagna_', 'amb_cascata')) or m.nome in ('amb_montagna_porta', 'amb_cascata_acqua'):
        return
    for c in m.cubi:
        (x0, y0, z0), (x1, y1, z1) = c['from'], c['to']
        if c['name'].startswith('massa_'):
            for x in (x0 + 0.1, x1 - 0.1):
                for z in (z0 + 0.1, z1 - 0.1):
                    assert any(s[0] <= x <= s[3] and s[2] <= z <= s[5] and s[4] >= min(y1, ALTO) for s in m.ferma), f"{m.nome}/{c['name']}: {x} {z} è fuori dalle scatole"
    alte = [s for s in m.ferma if s[1] == 0]
    assert alte and all(s[4] == ALTO for s in alte), m.nome


if __name__ == '__main__':
    import genera_conca_luogo
    tavolozza()
    modelli = [pezzo() for pezzo in PEZZI]
    for modello in modelli:
        controlla(modello)
        modello.scrivi()
        misure = [(min(c['from'][i] for c in modello.cubi), max(c['to'][i] for c in modello.cubi)) for i in range(3)]
        print(f"{modello.nome}: {modello.triangoli()} triangoli, {len(modello.cubi)} cubi,", ' × '.join(f'{(b - a) / 16:.2f}' for a, b in misure), 'm,', len(modello.ferma), 'scatole')
    scrivi_pezzi(modelli)
    genera_conca_luogo.scene()
    controlla_schiuma(next(m for m in modelli if m.nome == 'amb_cascata_acqua'))
    genera_conca_luogo.luogo({m.nome[4:]: m.triangoli() for m in modelli})
