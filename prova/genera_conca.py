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

GIOCO = os.path.join(CARTELLA, '..', '..')
COLORI = {
    'montagna, roccia calda': ['#55483f', '#69594c', '#7e6b5b', '#93806c', '#a8947e', '#bda992'],
    'montagna, roccia lontana': ['#6f6468', '#80747a', '#92868a', '#a5989a', '#b8abaa'],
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

def strati(w, h, toni, seme, passo=13):
    """Parete di roccia: facce larghe di toni vicini, qualche piastrella, e le fenditure quasi orizzontali col filo di luce sotto."""
    r = random.Random(seme)
    t = Toppa(w, h, toni[2])
    for _ in range(w * h // 70):
        t.rett(r.randint(-4, w - 2), r.randint(-3, h - 2), r.randint(6, 16), r.randint(4, 10), toni[r.choice((1, 2, 2, 3))])
    for _ in range(w * h // 40):
        t.rett(r.randint(-1, w - 1), r.randint(-1, h - 1), r.randint(2, 4), r.randint(1, 3), toni[r.choice((1, 2, 3, 3))])
    for y in range(passo // 2, h, passo):
        x = -r.randint(0, 10)
        while x < w:
            lungo, qui = r.randint(7, 20), y + r.randint(-2, 2)
            t.rett(x, qui, lungo, 1, toni[0])
            t.rett(x + 1, qui + 1, lungo - 2, 1, toni[4])
            if r.random() < 0.5:
                t.rett(x + lungo, qui - r.randint(4, 9), 1, r.randint(5, 9), toni[0])
            x += lungo + r.randint(3, 12)
    return t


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


ROCCIA = {'lati': 'media', 'up': 'sopra', 'down': 'scura'}
BASE = {'lati': 'scura', 'up': 'sopra', 'down': 'scura'}
VETTA = {'lati': 'chiara', 'up': 'sopra', 'down': 'media'}
ERBA = {'lati': 'ciglio', 'up': 'prato', 'down': 'prato'}


def montagna(nome):
    """Un pezzo di parete: tutti con la stessa texture, amb_montagna.png."""
    m = Pezzo(nome, 256, 256, 'amb_montagna')
    c = T['roccia calda']
    m.toppa('media', strati(96, 96, c[:5], 301))
    m.toppa('scura', strati(80, 96, [c[0], c[0], c[1], c[2], c[3]], 302, 11))
    m.toppa('chiara', strati(80, 96, c[1:], 303, 15))
    m.toppa('sopra', piastrelle(80, 80, c[3:], 304, 620, (3, 7)))
    m.toppa('prato', prato(80, 80, 305))
    m.toppa('ciglio', piastrelle(80, 16, T['erba'][:4], 306, 160, (2, 4)))
    m.toppa('pino', foglie(48, 48, 'pino', (0, 1, 2, 3, 4), 307))
    m.toppa('arancio', foglie(32, 32, 'foglie arancio', (1, 2, 3, 4, 5), 308))
    m.toppa('ocra', foglie(32, 32, 'foglie ocra', (1, 2, 3, 4, 5), 309))
    m.toppa('corteccia', corteccia(16, 32, 310))
    return m


def dritto(u0, u1, w0, w1):
    return (u0, w0), (u1, w1)


def traverso(u0, u1, w0, w1):
    """La parete a est, che guarda −X: la stessa, coi due assi scambiati."""
    return (w0, u0), (w1, u1)


def pianta(m, nome, x, y, z, alto):
    """Un pino piccolo da gradone: tronco e quattro palchi sfalsati."""
    passo = alto // 4
    m.cubo(f'{nome}_tronco', (x - 1, y, z - 1), (x + 1, y + passo + 1, z + 1), 'corteccia')
    for i, (largo, dx, dz) in enumerate(((alto // 5 + 2, 0, 0), (alto // 7 + 2, 1, -1), (alto // 10 + 1, 0, 0), (2, 0, 0))):
        da = y + passo // 2 + passo * i
        m.cubo(f'{nome}_palco_{i + 1}', (x + dx - largo, da, z + dz - largo), (x + dx + largo, da + passo + 2 - i % 2, z + dz + largo), 'pino')


def macchia(m, nome, x, y, z, colore):
    """Un cespuglio basso: tre masse di foglie."""
    m.cubo(f'{nome}_a', (x - 6, y, z - 4), (x + 5, y + 7, z + 5), colore)
    m.cubo(f'{nome}_b', (x - 2, y, z - 6), (x + 9, y + 5, z + 2), colore)
    m.cubo(f'{nome}_c', (x - 4, y + 3, z - 2), (x + 2, y + 10, z + 3), colore)


def tratto(m, nome, r, u0, u1, larghe, verso=dritto, alte=(112, 150), verde=0.75):
    """Una fila di colonne di roccia da u0 a u1. Ogni colonna sale a gradini, ognuno più indietro: il piede, il fianco fin
    sotto il gradone, la parete, la cima e un dente. Due colonne vicine non hanno mai la stessa altezza né lo stesso filo.
    Restituisce, per ogni colonna, il mezzo del suo gradone d'erba, o None."""
    tagli = [u0]
    for largo in larghe:
        tagli.append(tagli[-1] + largo)
    assert tagli[-1] == u1 and min(larghe) >= 20, f'{m.nome}/{nome}: {tagli}'

    def massa(parte, a, b, y0, y1, w0, w1, materiali):
        (x0, z0), (x1, z1) = verso(a, b, w0, w1)
        m.cubo(f'{nome}_{i + 1}_{parte}', (x0, y0, z0), (x1, y1, z1), materiali)
    posti, prima = [], None
    for i, (a, b) in enumerate(zip(tagli, tagli[1:])):
        while True:
            f, h1, h2, h4 = r.randint(6, 14), r.randint(20, 44), r.randint(60, 92), r.randrange(*alte)
            if h2 - h1 >= 26 and h4 - h2 >= 40 and (prima is None or all(abs(v - p) >= d for v, p, d in zip((f, h1, h2, h4), prima, (3, 6, 10, 9)))):
                break
        prima = (f, h1, h2, h4)
        f2 = f + r.randint(2, 4)
        f3 = f2 + r.randint(11, 18)
        f4 = f3 + r.randint(4, 12)
        h3 = h2 + (h4 - h2) * r.randint(45, 62) // 100
        massa('piede', a, b, -8, h1, f, 64, BASE)
        massa('fianco', a, b, h1, h2, f2, 64, ROCCIA)
        massa('parete', a, b, h2, h3, f3, 64, ROCCIA)
        # La cima è più stretta della colonna, da una parte o dall'altra: il profilo è irregolare.
        s, d = r.choice(((0, 5), (4, 0), (3, 4), (0, 8), (7, 0)))
        massa('cima', a + s, b - d, h3, h4, f4, 64, VETTA)
        massa('dente', a + s + r.randint(2, 3), b - d - r.randint(2, 4), h4, h4 + r.randint(5, 13), f4 + r.randint(5, 10), 64, VETTA)
        # Una scaglia sporge dal fianco e una dalla parete.
        x, su = r.randint(a + 2, b - 14), r.randint(h1 + 4, h2 - 18)
        massa('scaglia_1', x, x + r.randint(9, 12), su, su + r.randint(8, 13), f2 - 2, f2 + 6, VETTA)
        x, su = r.randint(a + 1, b - 13), r.randint(h2 + 5, h3 - 8)
        massa('scaglia_2', x, x + r.randint(8, 12), su, su + r.randint(5, 7), f3 - 3, f3 + 4, VETTA)
        posti.append(None)
        if r.random() < verde:
            massa('prato', a, b, h2, h2 + 2, f2 - 1, f3, ERBA)
            x = r.randint(a + 1, b - 9)
            massa('ciuffo', x, x + r.randint(4, 8), h2 - r.randint(3, 5), h2, f2 - 1, f2 + 1, ERBA)
            posti[-1] = ((a + b) // 2, h2 + 2, (f2 + f3) // 2)
        # Il masso al piede, sempre dietro la linea, con un sasso accanto.
        if r.random() < 0.8:
            largo, alto = r.randint(11, 16), r.randint(9, 19)
            x, filo = r.randint(a + 1, b - largo - 1), max(2, f - r.randint(4, 7))
            massa('masso', x, x + largo, -8, alto, filo, f + 3, ROCCIA)
            x = x - 5 if x - 5 > a else x + largo - 2
            if x + 7 < b:
                massa('sasso', x, x + 7, -8, alto // 2, filo - 1, f + 2, VETTA)
    # La collisione è a celle intere, dalla linea: la faccia irregolare non la sente nessuno, e non c'è niente in cui incastrarsi.
    (x0, z0), (x1, z1) = verso(u0, u1, 0, 64)
    m.ferma.append((x0, 0, z0, x1, ALTO, z1))
    return posti


def parete(nome, seme, larghe, piante=()):
    m = montagna(nome)
    mezzo = sum(larghe) // 2
    posti = tratto(m, 'colonna', random.Random(seme), -mezzo, mezzo, larghe)
    for i, (dove, che) in enumerate(piante):
        if posti[dove]:
            x, y, z = posti[dove]
            if isinstance(che, int):
                pianta(m, f'pino_{i + 1}', x, y, z + 1, che)
            else:
                macchia(m, f'macchia_{i + 1}', x, y, z, che)
    m.pulisci(fondo=-8)
    return m


# ---- le pareti ------------------------------------------------------------------------------------------------

def parete_a():
    return parete('amb_montagna_a', 1361, (28, 22, 30, 24, 24), ((0, 'arancio'), (1, 34), (2, 'ocra'), (3, 'arancio')))


def parete_b():
    return parete('amb_montagna_b', 1380, (24, 34, 20, 26, 24), ((0, 42), (1, 'ocra'), (2, 'arancio'), (3, 'ocra'), (4, 30)))


def parete_c():
    return parete('amb_montagna_c', 1363, (34, 24, 38, 32), ((0, 'ocra'), (1, 'arancio'), (2, 36), (3, 'arancio')))


def parete_corta():
    return parete('amb_montagna_corta', 1364, (36, 28), ((0, 'arancio'), (1, 'ocra')))


def angolo_dentro():
    """L'angolo della conca, a sud-est: le due linee si incontrano nell'origine e la roccia sta a +Z e a +X. Tre gradoni lo
    arrotondano: qui la roccia esce dalla linea di 2,6 m."""
    m = montagna('amb_montagna_angolo_dentro')
    r = random.Random(1365)
    tratto(m, 'sud', r, -64, 0, (34, 30))
    tratto(m, 'est', r, -64, 0, (30, 34), traverso)
    m.cubo('spigolo', (0, -8, 0), (64, 86, 64), ROCCIA)
    m.cubo('spigolo_alto', (10, 86, 12), (64, 146, 64), VETTA)
    m.cubo('spigolo_dente', (24, 146, 20), (64, 160, 64), VETTA)
    for i, (a, b, y0, y1, che) in enumerate(((-31, -30, -8, 27, BASE), (-25, -27, 27, 55, ROCCIA), (-12, -10, 55, 83, ROCCIA))):
        m.cubo(f'gradone_{i + 1}', (a, y0, b), (36, y1, 36), che)
        m.cubo(f'gradone_{i + 1}_prato', (a - 1, y1, b - 1), (37, y1 + 2, 37), ERBA)
    m.cubo('masso_1', (-41, -8, -15), (-30, 13, 4), VETTA)
    m.cubo('masso_2', (-18, -8, -38), (-4, 17, -28), ROCCIA)
    macchia(m, 'macchia_1', -27, 29, -19, 'arancio')
    pianta(m, 'pino_1', -17, 57, -16, 40)
    macchia(m, 'macchia_2', 0, 85, -2, 'ocra')
    m.ferma += [(0, 0, 0, 64, ALTO, 64), (-48, 0, -16, 0, ALTO, 0), (-32, 0, -32, 0, ALTO, -16), (-32, 0, -48, 0, ALTO, -32)]
    m.pulisci(fondo=-8)
    return m


def angolo_fuori():
    """Lo sperone: la roccia è un quadrato di 4 m a +X e +Z dell'origine, e si vede da −Z e da −X."""
    m = montagna('amb_montagna_angolo_fuori')
    m.cubo('piede', (10, -8, 8), (64, 34, 64), BASE)
    m.cubo('fianco', (13, 34, 12), (64, 70, 64), ROCCIA)
    m.cubo('fianco_prato', (12, 70, 11), (64, 72, 64), ERBA)
    m.cubo('contrafforte', (6, -8, 34), (14, 48, 60), ROCCIA)
    m.cubo('contrafforte_2', (36, -8, 4), (60, 56, 13), ROCCIA)
    m.cubo('contrafforte_2_prato', (35, 56, 3), (61, 58, 13), ERBA)
    m.cubo('torre', (27, 72, 25), (64, 112, 64), ROCCIA)
    m.cubo('torre_alta', (33, 112, 36), (64, 138, 64), VETTA)
    m.cubo('torre_bassa', (40, 72, 18), (64, 98, 25), VETTA)
    m.cubo('torre_lato', (19, 72, 42), (27, 92, 64), VETTA)
    m.cubo('dente', (42, 138, 44), (64, 149, 64), VETTA)
    m.cubo('scaglia', (16, 44, 10), (28, 56, 14), VETTA)
    m.cubo('masso_1', (2, -8, 3), (19, 17, 18), VETTA)
    m.cubo('masso_2', (20, -8, 1), (31, 10, 9), ROCCIA)
    m.cubo('masso_3', (3, -8, 20), (11, 11, 31), ROCCIA)
    pianta(m, 'pino_1', 22, 72, 21, 44)
    macchia(m, 'macchia_1', 48, 58, 8, 'ocra')
    m.ferma += [(0, 0, 0, 64, ALTO, 64)]
    m.pulisci(fondo=-8)
    return m


def passaggio():
    """L'arco nella roccia verso la città: due moduli, 16 m. Il vano è largo 6 m e alto 4,5; la volta scende ai lati."""
    m = montagna('amb_montagna_passaggio')
    r = random.Random(1367)
    tratto(m, 'ovest', r, -128, -48, (28, 24, 28))
    tratto(m, 'est', r, 48, 128, (26, 30, 24))
    # La volta: tre conci grossi, ognuno col suo filo; ai lati le mensole che la reggono.
    for nome, x0, x1, y0, y1, z in (('volta_1', -48, -16, 74, 106, 11), ('volta_2', -16, 14, 79, 114, 6), ('volta_3', 14, 48, 72, 102, 9)):
        m.cubo(nome, (x0, y0, z), (x1, y1, 64), ROCCIA)
        m.cubo(nome + '_prato', (x0, y1, z - 1), (x1, y1 + 2, 34), ERBA)
    for nome, x0, x1, y0, y1, z0, z1 in (('mensola_1', -48, -40, 58, 74, 14, 60), ('mensola_2', 39, 48, 55, 72, 12, 58), ('mensola_3', -40, -32, 66, 74, 18, 56)):
        m.cubo(nome, (x0, y0, z0), (x1, y1, z1), ROCCIA)
    m.ferma += [(-48, 72, 0, 48, ALTO, 64), (-48, 52, 0, -32, 72, 64), (32, 52, 0, 48, 72, 64)]
    for nome, x0, x1, y0, y1, z in (('cresta_1', -44, -16, 106, 128, 28), ('cresta_2', -12, 20, 113, 141, 22), ('cresta_3', 20, 46, 102, 124, 30), ('cresta_4', -2, 14, 141, 150, 32)):
        m.cubo(nome, (x0, y0, z), (x1, y1, 63), VETTA)
    for i, (x, lungo) in enumerate(((-44, 13), (-24, 8), (-9, 15), (5, 7), (25, 12), (38, 9))):
        z, cima = (10, 106) if x < -16 else (5, 114) if x < 14 else (8, 102)
        m.cubo(f'edera_{i + 1}', (x, cima - lungo, z), (x + 5, cima, z + 2), ERBA)
    macchia(m, 'macchia_1', -32, 108, 20, 'arancio')
    macchia(m, 'macchia_2', 30, 104, 18, 'ocra')
    pianta(m, 'pino_1', 2, 116, 15, 36)
    m.pulisci(fondo=-8)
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


def vetta(nome, torri, boschi):
    """Una montagna da sfondo, solo masse grandi: si vede da lontano, sopra la parete, mai da sotto né da dietro. Si posa
    sulla stessa linea delle pareti: comincia a 3 m da terra e a più di 4 m oltre la linea, dietro la roccia."""
    m = Pezzo(nome, 256, 256, 'amb_vetta')
    c = T['roccia lontana']
    m.toppa('fianco', strati(128, 112, c, 381, 19))
    m.toppa('cima', piastrelle(128, 112, c[2:], 382, 900, (4, 10)))
    m.toppa('arancio', foglie(128, 64, 'foglie arancio', (1, 2, 3, 3, 4), 383))
    m.toppa('ocra', foglie(64, 64, 'foglie ocra', (1, 2, 3, 3, 4), 384))
    m.toppa('pino', foglie(64, 64, 'pino', (0, 1, 2, 2, 3), 385))
    for t, (x, z, piani) in enumerate(torri):
        y, z = 48, z + 152
        for p, (largo, alto, dx) in enumerate(piani):
            fondo = min(largo, 112) // 2
            m.cubo(f'torre_{t + 1}_{p + 1}', (x + dx - largo // 2, y, z - fondo + 3 * p), (x + dx + largo // 2, y + alto, z + fondo + 3 * p), {'lati': 'fianco', 'up': 'cima', 'down': 'fianco'})
            y += alto
    for i, (x, y, z, largo, alto, colore) in enumerate(boschi):
        m.cubo(f'bosco_{i + 1}', (x, y, z + 152), (x + largo, y + alto, z + 200), colore)
    m.pulisci(senza=('down', 'south'))
    return m


def vetta_alta():
    return vetta('amb_vetta_alta', (
        (0, 0, ((126, 62, 0), (110, 54, 6), (92, 46, -2), (70, 46, 8), (50, 42, 2), (30, 34, 6), (14, 18, 4))),
        (-92, -10, ((100, 56, 0), (78, 42, 6), (54, 34, -4), (28, 24, 4))),
        (90, 6, ((112, 48, 0), (84, 40, -6), (58, 28, 4), (30, 20, -2)))), (
        (-128, 48, -72, 60, 44, 'ocra'), (-76, 48, -78, 62, 34, 'arancio'), (-22, 48, -74, 54, 40, 'pino'), (30, 48, -80, 64, 30, 'ocra'), (88, 48, -70, 56, 42, 'arancio'), (-104, 92, -62, 34, 18, 'pino')))


def vetta_larga():
    return vetta('amb_vetta_larga', (
        (-84, 0, ((124, 50, 0), (100, 40, -6), (74, 36, 4), (46, 30, -4), (22, 18, 2))),
        (24, -6, ((120, 60, 0), (98, 44, 8), (76, 38, -2), (50, 30, 6), (26, 22, 0))),
        (124, 8, ((104, 42, 0), (76, 34, -8), (44, 24, 2)))), (
        (-150, 48, -72, 64, 34, 'arancio'), (-92, 48, -76, 60, 42, 'pino'), (-37, 48, -78, 64, 32, 'ocra'), (25, 48, -80, 60, 44, 'arancio'), (81, 48, -72, 62, 32, 'pino'), (136, 48, -66, 44, 26, 'ocra')))


# ---- la cascata -----------------------------------------------------------------------------------------------

PELO = -2     # il pelo dell'acqua del laghetto, in unità sotto il terreno
FONDALE = -7  # il fondo: restano 5 unità d'acqua, 31 cm


def cascata():
    """Due moduli, 16 m: la roccia attorno al canale e tre balze, da cui scende l'acqua (amb_cascata_acqua)."""
    return gola('amb_cascata', 1372, (30, 28, 26), (28, 32, 24))


def cascata_stretta():
    """La stessa in un modulo solo, 8 m: accanto ci stanno un passaggio o una fenditura."""
    return gola('amb_cascata_stretta', 1374, (20,), (20,))


def gola(nome_pezzo, seme, a_ovest, a_est):
    m = montagna(nome_pezzo)
    r = random.Random(seme)
    tratto(m, 'ovest', r, -44 - sum(a_ovest), -44, a_ovest, alte=(124, 148))
    tratto(m, 'est', r, 44, 44 + sum(a_est), a_est, alte=(124, 148))
    for nome, da, a, che in (
            ('gola_1', (-44, 100, 26), (0, 150, 64), ROCCIA), ('gola_2', (0, 100, 26), (44, 150, 64), ROCCIA),
            ('riva_alta_1', (-44, 150, 30), (-21, 167, 64), VETTA), ('riva_alta_2', (18, 150, 28), (44, 162, 64), VETTA),
            ('balza_alta', (-36, 50, 14), (38, 106, 63), ROCCIA), ('balza_alta_lato_1', (-44, 50, 20), (-36, 88, 62), ROCCIA),
            ('balza_alta_lato_2', (38, 50, 18), (44, 76, 62), ROCCIA), ('balza_bassa_1', (-44, -8, 6), (4, 50, 61), BASE), ('balza_bassa_2', (4, -8, 6), (44, 50, 61), BASE),
            ('masso_1', (-43, -8, 1), (-29, 16, 8), VETTA), ('masso_2', (29, -8, 2), (43, 23, 8), VETTA), ('masso_3', (-34, 50, 8), (-27, 59, 16), VETTA),
            ('masso_4', (28, 50, 9), (36, 62, 16), VETTA), ('masso_5', (22, 106, 15), (36, 116, 28), VETTA), ('masso_6', (-35, 106, 17), (-25, 113, 28), VETTA)):
        m.cubo(nome, da, a, che)
    for nome, da, a in (('prato_1', (-44, 88, 19), (-36, 90, 26)), ('prato_2', (-44, 167, 29), (-21, 169, 64)), ('prato_3', (18, 162, 27), (44, 164, 64))):
        m.cubo(nome, da, a, ERBA)
    pianta(m, 'pino_1', -33, 169, 40, 44)
    pianta(m, 'pino_2', 32, 164, 42, 34)
    m.ferma.append((-44, 0, 0, 44, ALTO, 64))
    m.pulisci(fondo=-8)
    return m


def cascata_acqua():
    """Le strisce d'acqua e la schiuma, mosse da materiali/cascata.tres e materiali/schiuma.tres."""
    m = Pezzo('amb_cascata_acqua', 64, 64)
    m.toppa('acqua', scroscio())
    s = m.immagine('amb_cascata_acqua_schiuma', 64, 16)
    a = T['acqua']
    m.toppa('schiuma', piastrelle(64, 16, [a[4], a[5], a[5]], 391, 90, (1, 3)), s)
    # Di ogni salto: da che quota a che quota, il filo, e le strisce (x0, x1, di quanto sta più avanti o più indietro).
    salti = ((152, 106, 22, ((-17, 13, 0), (-21, -14, 1), (10, 18, 1), (-8, 4, -1))),
             (109, 50, 10, ((-22, 8, 0), (5, 19, 1), (-25, -19, 2), (-12, 0, -1))),
             (53, PELO - 4, 2, ((-14, 20, 0), (-25, -11, 1), (17, 27, 1), (-4, 12, -1))))
    for i, (alto, basso, z, strisce) in enumerate(salti):
        for j, (x0, x1, dz) in enumerate(strisce):
            m.cubo(f'salto_{i + 1}_{j + 1}', (x0, basso, z + dz), (x1, alto - dz, z + dz + 2), 'acqua')
    # L'acqua in piano: sopra la gola e sulle due balze.
    m.cubo('piano_1', (-20.5, 148.5, 23.5), (17.5, 150.5, 63.5), 'acqua')
    m.cubo('piano_2', (-24.5, 104.5, 11.5), (19.5, 106.5, 24.5), 'acqua')
    m.cubo('piano_3', (-25.5, 48.5, 3.5), (26.5, 50.5, 12.5), 'acqua')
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

def pino():
    """Un pino alto 5,5 m, per i gradoni, dietro la cresta o nella conca."""
    m = Pezzo('amb_pino', 160, 64)
    m.toppa('corteccia', corteccia(16, 48, 441))
    m.toppa('medio', foglie(64, 48, 'pino', (0, 1, 2, 2, 3), 442))
    m.toppa('chiaro', foglie(64, 48, 'pino', (1, 2, 3, 3, 4), 443))
    m.cubo('tronco', (-3, 0, -3), (3, 30, 3), 'corteccia')
    m.cubo('radice_1', (3, 0, -2), (6, 4, 1), 'corteccia')
    m.cubo('radice_2', (-2, 0, 3), (1, 3, 6), 'corteccia')
    chioma = {'lati': 'medio', 'up': 'chiaro', 'down': 'medio'}
    for i, (largo, fondo, y0, y1, dx, dz) in enumerate(((38, 34, 18, 29, 0, 1), (30, 34, 27, 38, 1, -1), (28, 26, 36, 48, -1, 0), (20, 22, 46, 58, 1, 1), (16, 14, 56, 67, 0, -1), (10, 10, 65, 77, 1, 0), (4, 4, 75, 88, 0, 0))):
        m.cubo(f'palco_{i + 1}', (dx - largo // 2, y0, dz - fondo // 2), (dx + largo // 2, y1, dz + fondo // 2), chioma)
    for i, (x, y, z, w, h, p) in enumerate(((-23, 19, -8, 9, 7, 12), (14, 21, -2, 9, 6, 13), (-6, 25, -22, 12, 7, 9), (-10, 30, 11, 13, 6, 9), (10, 39, -9, 8, 7, 11), (-17, 40, -3, 7, 6, 10))):
        m.cubo(f'ramo_{i + 1}', (x, y, z), (x + w, y + h, z + p), chioma)
    m.ferma.append((-5, 0, -5, 5, 26, 5))
    m.pulisci(fondo=0)
    return m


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


PEZZI = (parete_a, parete_b, parete_c, parete_corta, angolo_dentro, angolo_fuori, passaggio, passaggio_porta, vetta_alta, vetta_larga, cascata, cascata_stretta, cascata_acqua,
         laghetto, laghetto_riva, laghetto_riva_sassi, laghetto_angolo, laghetto_punta, pontile, sassi_laghetto, canne, ninfee, pino, cespuglio, fuoco_campo)

# ---- pezzi.json e la tavolozza --------------------------------------------------------------------------------

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
# Come il terreno: regge chi ci cammina e ferma la camera, non il passo.
DI_TERRA = '"blocksWalk": false, "castsShadow": false'
# Che cosa dice la riga oltre al modello e alle scatole. amb_cascata_acqua non è un pezzo: sta nella scena della cascata.
RIGHE = {
    'amb_montagna_a': '', 'amb_montagna_b': '', 'amb_montagna_c': '', 'amb_montagna_corta': '', 'amb_montagna_angolo_dentro': '', 'amb_montagna_angolo_fuori': '',
    'amb_montagna_passaggio': '', 'amb_montagna_porta': '', 'amb_vetta_alta': f'{SOLO_VISTA}, "castsShadow": false', 'amb_vetta_larga': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_cascata': '', 'amb_cascata_stretta': '', 'amb_laghetto': '"blocksCamera": false, "castsShadow": false, "turns": true', 'amb_pontile': '"blocksWalk": false', 'amb_laghetto_riva': DI_TERRA, 'amb_laghetto_riva_sassi': DI_TERRA, 'amb_laghetto_angolo': DI_TERRA,
    'amb_laghetto_punta': DI_TERRA, 'amb_sassi_laghetto': '', 'amb_canne': f'{SOLO_VISTA}, "castsShadow": false', 'amb_ninfee': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 60',
    'amb_pino': '"hides": 1', 'amb_cespuglio': SOLO_VISTA, 'amb_fuoco_campo': '"blocksCamera": false',
}
IN_SCENA = {'amb_cascata', 'amb_cascata_stretta', 'amb_laghetto', 'amb_laghetto_riva', 'amb_laghetto_riva_sassi', 'amb_laghetto_angolo', 'amb_laghetto_punta', 'amb_canne', 'amb_fuoco_campo'}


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


def controlla(m):
    """Ciò che si può dire coi numeri delle pareti: la roccia sta nelle scatole, e le scatole arrivano da terra a 10 m."""
    if not m.nome.startswith(('amb_montagna_', 'amb_cascata')) or m.nome in ('amb_montagna_porta', 'amb_cascata_acqua'):
        return
    for c in m.cubi:
        (x0, y0, z0), (x1, y1, z1) = c['from'], c['to']
        if any(p in c['name'] for p in ('macchia', 'pino', 'prato', 'edera', 'ciuffo')):
            continue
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
    genera_conca_luogo.luogo({m.nome[4:]: m.triangoli() for m in modelli})
