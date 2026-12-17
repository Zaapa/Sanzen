"""Disegna i pezzi dei due temi del primo dungeon (SNZ-187): «Roccia viva» ai piani 1-5 e «Cera» ai piani 6-10.

Le gallerie sono quelle della grotta (genera_grotta.py): questi pezzi ci si posano sopra, con la stessa scala e lo stesso
modo di stare contro una parete (l'origine sulla linea, la roccia a +Z, il davanti a −Z). La roccia vera (le stalagmiti, la
parete incrostata) ha la texture e lo shader della grotta; il resto ha texture sua, coi toni più scuri degli hub.
Ciò che fa luce (i cappelli dei funghi, le fiamme) è in una texture `_emissivo`, e la luce è in pezzi.json.

Scrive modelli, PNG, i colori «roccia viva, …» e «tema cera, …», le righe di pezzi.json e le scene di chi ha lo shader.
Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_temi_dungeon.py
"""
import json
import os
import random
import re

from genera_ambienti import CARTELLA, LATI, T, Toppa, piastrelle
from genera_arredi import Arredo
from genera_conca import GIOCO, NIENTE, SASSO, Pezzo, montagna
from genera_conca_luogo import scrivi
from genera_grotta import CIMA, FINE, LUNGO_X, MEZZO_VANO, PALO, SPESSA, VANO, Faccia, comune, legno, mezzi, pietra, solo, togli
from genera_roccia import masse, piene_di, rumore

COLORI = {
    'roccia viva, muschio': ['#1c2e22', '#25392a', '#2f4733', '#3a573d', '#476a47'],
    'roccia viva, radici': ['#241a15', '#30231b', '#3d2e23', '#4b3a2d'],
    'roccia viva, gambo': ['#5d6461', '#79817c', '#99a29a'],
    'roccia viva, lume': ['#2b7f8c', '#45aeb5', '#7fd9d2', '#c6f7ee'],
    'roccia viva, acqua': ['#111c22', '#16252c', '#1d3038', '#2c4950', '#46676b'],
    # SNZ-242 (prova/genera_temi_selvaggi.py): ragnatele, nidi e gusci.
    'roccia viva, tela': ['#7c7f7a', '#9a9d96', '#b8bab2', '#d3d4cb'],
    'roccia viva, uova': ['#8f8a6c', '#aea788', '#c9c2a2', '#e0dabd'],
    'roccia viva, terra smossa': ['#0e0b09', '#1f1712', '#2a2019', '#362a20', '#45362a', '#55442f'],
    'roccia viva, guscio': ['#3a3422', '#58502f', '#776c3f', '#998b55'],
    'tema cera, cera': ['#6e604a', '#8a7b5f', '#a69676', '#c0b08c', '#d6c8a3'],
    'tema cera, stoppino': ['#1a1613'],
}
CHIAVI = {'muschio': 'muschio vivo', 'radici': 'radici', 'gambo': 'gambo', 'lume': 'lume', 'acqua': 'acqua ferma', 'cera': 'cera vecchia', 'stoppino': 'stoppino',
          'tela': 'tela di ragno', 'uova': 'uova di ragno', 'terra smossa': 'terra smossa', 'guscio': 'guscio di larva'}
for _nome, _toni in COLORI.items():
    T[CHIAVI[_nome.split(', ')[1]]] = [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in _toni]

ROCCIA = 'roccia_interna'  # i pezzi di roccia vera prendono lo shader della grotta


class Tema(Arredo):
    """Un arredo che toglie da sé le facce coperte (come i pezzi della conca) e conta i suoi triangoli."""
    pulisci = Pezzo.pulisci
    coperta = staticmethod(Pezzo.coperta)
    triangoli = Pezzo.triangoli


# ---- toppe ----------------------------------------------------------------------------------------------------

def muschio(w, h, seme):
    m = T['muschio vivo']
    t = piastrelle(w, h, m[1:4], seme, w * h // 7, (1, 3))
    r = random.Random(seme + 1)
    for _ in range(w * h // 24):
        x, y = r.randint(0, w - 2), r.randint(0, h - 2)
        t.punto(x, y, m[4])
        t.punto(x, y + 1, m[0])
    return t


def radici(w, h, seme):
    """Fibre in lungo, di toni vicini."""
    c = T['radici']
    r = random.Random(seme)
    t = Toppa(w, h, c[1])
    for x in range(w):
        y = -r.randint(0, 6)
        while y < h:
            alto = r.randint(2, 7)
            t.rett(x, y, 1, alto, c[r.choice((0, 1, 1, 2, 2, 3))])
            y += alto
    return t


def colata(w, h, seme, toni=None):
    """La cera: chiazze morbide e righe in giù più chiare, dove è colata."""
    c = toni or T['cera vecchia']
    t = piastrelle(w, h, c[1:4], seme, w * h // 8, (2, 4))
    r = random.Random(seme + 2)
    for _ in range(w // 2):
        x, y = r.randint(0, w - 1), r.randint(0, h - 4)
        t.rett(x, y, 1, r.randint(3, 8), c[r.choice((3, 4))])
    return t


def lume(seme):
    c = T['lume']
    t = piastrelle(16, 16, c[1:3], seme, 30, (1, 3))
    r = random.Random(seme + 1)
    for _ in range(10):
        t.punto(r.randint(0, 15), r.randint(0, 15), c[3])
    return t


def fiammella(seme):
    return piastrelle(16, 16, T['fiamma'][1:], seme, 30, (1, 3))


# ---- attrezzi -------------------------------------------------------------------------------------------------

def strisce(celle):
    """Un insieme di celle (i, j) in righe di rettangoli che non si toccano di faccia: (i0, i1, j)."""
    righe = []
    for j in sorted({c[1] for c in celle}):
        fila = sorted(i for i, jj in celle if jj == j)
        i0 = fila[0]
        for a, b in zip(fila, fila[1:] + [None]):
            if b != a + 1:
                righe.append((i0, a + 1, j))
                i0 = b
    return righe


def tappeto(m, nome, celle, passo, y0, alto, toppa):
    """Uno strato piatto fatto di celle di `passo` × `passo` in pianta: (i, k), in file lungo x. Senza il sotto."""
    for n, (i0, i1, k) in enumerate(strisce(celle)):
        m.cubo(f'{nome}_{n + 1}', (i0 * passo, y0, k * passo), (i1 * passo, y0 + alto, (k + 1) * passo), toppa)
        m.cubi[-1]['faces']['down'] = dict(NIENTE)


def macchia(seme, cx, cz, rx, rz, passo, forza=0.55):
    """Le celle di una macchia tonda e frastagliata attorno a (cx, cz), in unità."""
    onda = rumore(seme, 6, 6)
    celle = set()
    for i in range(int((cx - rx) // passo) - 1, int((cx + rx) // passo) + 2):
        for k in range(int((cz - rz) // passo) - 1, int((cz + rz) // passo) + 2):
            x, z = (i + 0.5) * passo, (k + 0.5) * passo
            d = ((x - cx) / rx) ** 2 + ((z - cz) / rz) ** 2
            if d < 1 - forza * (onda(x + 60, z + 60) - 0.5) * 2 * 0.6:
                celle.add((i, k))
    return celle


ASSI = {'west': (0, 0), 'east': (0, 1), 'down': (1, 0), 'up': (1, 1), 'north': (2, 0), 'south': (2, 1)}
SCARTI = ((0, 0, 0), (0, 0.5, 0), (0, -0.5, 0)) + tuple((x, 0, z) for d in (0.5, 1, 1.5) for x in (0, d, -d) for z in (0, d, -d) if x or z)


def sfarfallano(a, b):
    """Come verifica_modelli: due cubi dritti con due facce disegnate sullo stesso piano, dallo stesso verso, sovrapposte."""
    if any(a['rotation']) or any(b['rotation']):
        return False
    for lato, (asse, verso) in ASSI.items():
        k = 'to' if verso else 'from'
        if a['faces'][lato]['texture'] is None or b['faces'][lato]['texture'] is None or a[k][asse] != b[k][asse]:
            continue
        if all(min(a['to'][i], b['to'][i]) > max(a['from'][i], b['from'][i]) for i in range(3) if i != asse):
            return True
    return False


def scosta(m, *prefissi):
    """Sposta di mezza unità le cose (una candela, un fungo, una radice: i cubi col nome che comincia per un prefisso e lo
    stesso primo numero) che hanno una faccia sullo stesso piano di un altro cubo, finché non ne hanno più."""
    gruppi = {}
    for c in m.cubi:
        if c['name'].startswith(prefissi):
            gruppi.setdefault(re.search(r'_(\d+)', c['name']).group(1), []).append(c)
    for cubi in gruppi.values():
        altri = [c for c in m.cubi if not any(c is d for d in cubi)]
        fatto = (0, 0, 0)
        for scarto in SCARTI:
            mossa = [a - b for a, b in zip(scarto, fatto)]
            for c in cubi:
                for k in ('from', 'to', 'origin'):
                    c[k] = [v + d for v, d in zip(c[k], mossa)]
            fatto = scarto
            if not any(sfarfallano(c, o) for c in cubi for o in altri):
                break
        else:
            raise AssertionError(f'{m.nome}: {cubi[0]["name"]} sfarfalla comunque')


# ---- le pareti alte (SNZ-38) -----------------------------------------------------------------------------------

SOFFITTO = 64  # il fondo della lastra del soffitto di una stanza di 4 m; la lastra finisce 16 unità sopra
ALTA, ARENA = 96, 160  # le stanze di 6 m e l'arena di 10 m


def piega(y, soffitto):
    """L'altezza `y` di una parete col soffitto a `soffitto` portata su quella di 4 m: il corpo si stira, gli ultimi 8 unità
    sotto la lastra restano come sono. Con 64 non cambia niente; con la stessa altezza, i pezzi si raccordano fra loro."""
    return y * SOFFITTO / soffitto if y < soffitto - 8 else y - (soffitto - SOFFITTO)


class FacciaAlta(Faccia):
    """La faccia di Faccia, stirata su una parete più alta (piega)."""

    def __init__(self, seme, u0, u1, soffitto):
        super().__init__(seme, u0, u1)
        self.soffitto = soffitto

    def arretra(self, u, y):
        return super().arretra(u, piega(y, self.soffitto))


def parete_alta(nome, seme, mezzo, soffitto):
    """La parete dritta della grotta (genera_grotta.parete), alta fino alla cima della lastra del soffitto: 5 m con 64, 7 m con
    ALTA, 11 m con ARENA. Stessa roccia, stesso modo di stare sulla linea; sotto la lastra la faccia esce di 2 unità."""
    m = montagna(nome)
    f = FacciaAlta(seme, -mezzo, mezzo, soffitto)
    tetto = soffitto + 16
    celle = piene_di(lambda x, y, z: z > f.arretra(x, y), (-mezzo, mezzo), (-4, tetto), (-4, SPESSA), FINE)
    masse(m, 'massa', celle, FINE, pietra, CIMA, senza=('south',))
    togli(m, ('west', -mezzo), ('east', mezzo))
    solo(m, 'dietro', (-mezzo, -4, SPESSA - 1), (mezzo, tetto, SPESSA), 'south', ('parete', 0, 0))
    m.ferma.append((-mezzo, 0, 0, mezzo, tetto, 16))
    return m


def angolo_dentro_alto(nome, soffitto):
    """L'angolo dentro della grotta (genera_grotta.angolo_dentro), alto come le pareti di `soffitto`."""
    m = montagna(nome)
    onda = rumore(1505, 8, 10)

    def roccia(x, y, z):
        y = piega(y, soffitto)
        smusso = 5 + 7 * onda(x - z + 40, y + 8) + (3 if y < 8 or y > 54 else 0)
        return (x > 0 and z > 0) or (x + z > -min(12, smusso) and x < 4 and z < 4)
    celle = piene_di(roccia, (-12, SPESSA), (-8, soffitto + 16), (-12, SPESSA), (2, 8, 2))
    masse(m, 'massa', celle, (2, 8, 2), pietra, CIMA)
    m.ferma.append((-6, 0, -6, 0, soffitto + 16, 0))
    return m


def angolo_fuori_alto(nome, soffitto):
    """Lo spigolo fra due pareti (genera_grotta.angolo_fuori), alto come le pareti di `soffitto`. Non ferma."""
    m = montagna(nome)
    celle = piene_di(lambda x, y, z: x + z > max(2, comune(piega(y, soffitto))), (0, SPESSA), (-4, soffitto + 16), (0, SPESSA), (1, 4, 1))
    masse(m, 'massa', celle, (1, 4, 1), pietra, CIMA, senza=('east', 'south'))
    return m


def arco_alto(nome, soffitto):
    """L'arco della grotta (genera_grotta.arco: il vano di 2 × 3 m nelle travi) con la roccia sopra fino alla cima della lastra."""
    m = montagna(nome)
    legno(m)
    davanti, dietro = FacciaAlta(1511, -32, 32, soffitto), FacciaAlta(1512, -32, 32, soffitto)
    scheggia = rumore(1513, 7, 6)
    tetto = soffitto + 16

    def roccia(x, y, z):
        if abs(x) < MEZZO_VANO and y < VANO:
            return False
        bordo = abs(x) < 24 and y < 56
        if abs(x) < 20 and 4 < y < 52 and 6 < z < 13 and scheggia(x * 3 + z + 200, y) > 0.55:
            return False
        a, b = (0, 0) if bordo else (davanti.arretra(x, y), dietro.arretra(x, y))
        return z > a and 16 - z > b
    masse(m, 'massa', piene_di(roccia, (-32, 32), (-4, tetto), (-4, 20), FINE), FINE, pietra, CIMA)
    togli(m, ('west', -32), ('east', 32))
    for i, x in enumerate((-19.5, 15.5)):
        mezzi(m, f'ritto_{i + 1}', (x, -0.5, -1), (x + 4, VANO - 0.5, 5), PALO)
        mezzi(m, f'fascia_{i + 1}', (x - 0.5, VANO - 5, -1.5), (x + 4.5, VANO - 3, 5.5), 'ferro')
    mezzi(m, 'architrave', (-23.5, VANO - 0.5, -1.5), (23.5, VANO + 5.5, 5.5), LUNGO_X)
    mezzi(m, 'soglia', (-15.5, -0.5, -1), (15.5, 0.5, 4), LUNGO_X)
    for i, (x, giro) in enumerate(((-16, -45), (16, 45))):
        mezzi(m, f'saettone_{i + 1}', (x - 1.5, VANO - 10, 1), (x + 1.5, VANO + 2, 4), 'in_piedi', (0, 0, giro), [x, VANO - 10, 2.5])
    m.ferma += [(-32, 0, 0, -MEZZO_VANO, tetto, 16), (MEZZO_VANO, 0, 0, 32, tetto, 16), (-MEZZO_VANO, VANO, 0, MEZZO_VANO, tetto, 16)]
    return m


def discesa():
    """La discesa al piano dopo, 4 × 4 m al posto del pavimento: un pozzo largo 2 m con dieci gradini nella roccia, che scende
    di 2,5 m verso +Z e finisce in un ripiano sotto un architrave di roccia (da z 1,5 a 1,75 m), dove è buio. Fuori dal
    pozzo la roccia è a filo del pavimento. Si cammina: la rampa dei gradini, il ripiano e le pareti del pozzo sono in pezzi.json."""
    m = montagna('amb_grotta_discesa')

    def gradino(z):
        return -4 * ((z + 24) // 4 + 1)

    def roccia(x, y, z):
        if abs(x) < 16 and -24 < z < 16 and y > gradino(z):
            return False
        if abs(x) < 16 and 16 < z < 24 and -40 < y:  # sotto il ripiano e fino al pavimento: la testa passa
            return False
        if abs(x) < 16 and 24 < z < 28 and -40 < y < -8:  # l'architrave, da z 1,5 m come in pezzi.json
            return False
        return True
    celle = piene_di(roccia, (-32, 32), (-64, 0), (-32, 32), (4, 4, 4))
    masse(m, 'massa', celle, (4, 4, 4), pietra, CIMA - 64, senza=('down',))
    togli(m, ('west', -32), ('east', 32), ('north', -32), ('south', 32))
    m.ferma += [(-32, -64, -32, -16, 0, 32), (16, -64, -32, 32, 0, 32), (-16, -64, -32, 16, 0, -24), (-16, -64, 28, 16, 0, 32),
                (-16, -64, 16, 16, -40, 28), (-16, -8, 24, 16, 0, 28)]
    return m


# Le stalattiti lunghe, per il soffitto di 6 m: la più lunga arriva a 2,9 m da terra.
STALATTITI_LUNGHE = ((-3, 1, ((12, 10, 8), (9, 8, 11), (6, 6, 11), (4, 4, 9), (2, 2, 7), (1, 1, 4))),
                     (7, -3, ((9, 8, 6), (6, 6, 9), (4, 4, 8), (2, 2, 6), (1, 1, 3))),
                     (-10, -5, ((6, 6, 5), (4, 4, 6), (2, 2, 5), (1, 1, 2))), (9, 7, ((5, 5, 4), (3, 3, 5), (1, 1, 3))))


# ---- Roccia viva ----------------------------------------------------------------------------------------------

def muschio_parete():
    """Muschio a cuscini su 2 m di parete, più folto in basso, con la frangia che scende a terra e si allarga sul pavimento.
    Il dietro arriva a 6 unità nella roccia: dove la parete arretra, il cuscino riempie l'incavo."""
    m = Tema('amb_muschio_parete', {'muschio': muschio(32, 32, 1871), 'sopra': muschio(32, 16, 1872)})
    onda, fine = rumore(1873, 10, 9), rumore(1874, 4, 4)
    celle = {}
    for i in range(-4, 4):
        for j in range(0, 11):
            x, y = (i + 0.5) * 4, (j + 0.5) * 4
            folto = 0.95 - y / 52 + (onda(x + 40, y) - 0.5) * 0.9 - abs(x) / 40
            if folto > 0.25:
                celle[i, j] = -1 - (folto > 0.55) - (fine(x + 40, y) > 0.6)
    for n, (i0, i1, j) in enumerate(r for f in (-1, -2, -3) for r in strisce({c for c, z in celle.items() if z == f})):
        z0 = celle[i0, j]
        m.cubo(f'cuscino_{n + 1}', (i0 * 4, j * 4, z0), (i1 * 4, j * 4 + 4, 6), {'lati': 'muschio', 'up': 'sopra', 'down': 'muschio'})
    tappeto(m, 'tappeto', macchia(1875, 0, -5, 15, 7, 2) - {(i, k) for i in range(-8, 8) for k in range(0, 3)}, 2, 0, 1, {'lati': 'muschio', 'up': 'sopra', 'down': 'sopra'})
    m.pulisci(fondo=0)
    return m


# I funghi del grappolo: (x, z, gambo alto, gambo largo, cappello largo, cappello alto).
FUNGHI = ((-2, 1, 9, 2, 6, 2), (3, -2, 6, 2, 5, 2), (-5, -3, 4, 1, 3, 1), (5, 3, 3, 1, 3, 1), (0, -5, 2, 1, 2, 1), (-6, 3, 2, 1, 2, 1),
          (1, 4, 5, 1, 4, 2), (7, -4, 2, 1, 2, 1))


def funghi_grappolo():
    """Un grappolo di funghi su un cuscino di muschio: due grandi a cappello largo, gli altri piccoli. I cappelli fanno luce."""
    m = Tema('amb_funghi_grappolo', {'gambo': piastrelle(16, 16, T['gambo'], 1881, 30, (1, 3)), 'muschio': muschio(32, 16, 1882)}, {'lume': lume(1883)})
    tappeto(m, 'muschio', macchia(1884, 0, 0, 10, 9, 2), 2, 0, 1, 'muschio')
    for n, (x, z, alto, largo, cappello, spesso) in enumerate(FUNGHI):
        g = largo / 2
        m.cubo(f'gambo_{n + 1}', (x - g, 0, z - g), (x + g, alto, z + g), 'gambo')
        c = cappello / 2
        m.cubo(f'cappello_{n + 1}', (x - c, alto, z - c), (x + c, alto + spesso, z + c), 'lume')
        if cappello >= 5:  # la cupola sopra il cappello largo
            m.cubo(f'cupola_{n + 1}', (x - c + 1, alto + spesso, z - c + 1), (x + c - 1, alto + spesso + 1, z + c - 1), 'lume')
    scosta(m, 'gambo', 'cappello', 'cupola')
    m.pulisci(fondo=0)
    return m


# Le radici che pendono: (x, z, da dove scendono, fin dove, seme). Le prime due larghe 2, le altre 1.
RADICI = ((-11, -2, 60, 26, 1), (6, -2, 63, 32, 2), (-3, -1, 60, 40, 3), (12, -1, 63, 44, 4), (-15, -1, 60, 46, 5), (1, -2, 60, 48, 6))


def radici_pendenti():
    """Radici che escono dalla roccia sotto il soffitto, corrono lungo la parete e pendono fino a metà, come grovigli. L'origine è
    sulla linea della parete; non fermano."""
    m = Tema('amb_radici_pendenti', {'radici': radici(32, 32, 1891), 'testa': radici(32, 16, 1892)})
    # Il groviglio che esce dalla roccia: tre fasci lungo la parete, a quote diverse.
    for n, (x0, x1, y, z0) in enumerate(((-18, 2, 58, -3), (-6, 16, 61, -2), (-16, -4, 54, -2))):
        m.cubo(f'fascio_{n + 1}', (x0, y, z0), (x1, y + 3, 4), {'lati': 'radici', 'up': 'testa', 'down': 'testa'})
    for n, (x, z, y0, y1, seme) in enumerate(RADICI):
        r = random.Random(1893 + seme)
        largo = 2 if n < 2 else 1
        y = y0
        pezzo = 0
        while y > y1:
            lungo = min(y - y1, r.randint(4, 8))
            pezzo += 1
            m.cubo(f'radice_{n + 1}_{pezzo}', (x, y - lungo, z), (x + largo, y, z + largo), {'lati': 'radici', 'up': 'testa', 'down': 'testa'})
            y -= lungo
            if largo == 2 and y - y1 > 6:
                x += r.choice((-1, 1))
            if largo == 2 and y - y1 <= 6:
                largo = 1  # la punta si fa sottile
        # Un ciuffo di barbe alla punta.
        m.cubo(f'barba_{n + 1}', (x - 1, y - 2, z), (x + 2, y, z + 1), {'lati': 'radici', 'up': 'testa', 'down': 'testa'})
    scosta(m, 'radice', 'barba')
    m.pulisci()
    return m


# Le stalagmiti: (x, z, piani dal basso: largo, profondo, alto).
STALAGMITI = ((-2, 1, ((10, 9, 8), (7, 7, 9), (5, 4, 9), (3, 3, 7), (1, 1, 4))), (6, -4, ((6, 6, 5), (4, 4, 6), (2, 2, 5))),
              (-7, -5, ((5, 5, 4), (3, 3, 4), (1, 1, 3))))


def stalagmiti():
    """Tre stalagmiti della roccia della grotta, a piani che si stringono: la più alta arriva a 2,6 m. Hanno lo shader della
    grotta, come le pareti: la roccia è la stessa."""
    m = montagna('amb_stalagmiti')
    for s, (x, z, piani) in enumerate(STALAGMITI):
        r = random.Random(1901 + s)
        y, dx, dz = -1, 0, 0
        for p, (w, d, h) in enumerate(piani):
            a, b = x + dx - w / 2, z + dz - d / 2
            m.cubo(f'stalagmite_{s + 1}_{p + 1}', (a, y, b), (a + w, y + h + (1 if p == 0 else 0), b + d), SASSO)
            y += h + (1 if p == 0 else 0)
            dx, dz = dx + r.choice((-0.5, 0, 0.5)), dz + r.choice((-0.5, 0, 0.5))
    scosta(m, 'stalagmite')
    m.pulisci(fondo=0)
    m.ferma.append((-7, 0, -3.5, 3, 16, 5.5))  # al più 1 m: una scatola più alta fa un pavimento sopra di sé
    return m


# ---- Cera -----------------------------------------------------------------------------------------------------

def cera_colata_parete(nome='amb_cera_colata_parete', soffitto=SOFFITTO):
    """Una colata di cera su 2 m di parete: una fascia spessa sotto il soffitto, lingue che scendono a lunghezze diverse con la
    goccia in fondo, e la pozza che si allarga sul pavimento. Il dietro entra nella roccia fino a 6 unità. `soffitto`: a che
    altezza è, in unità (4 m di norma; 6 m per amb_cera_colata_parete_alta, dove le lingue si allungano di conseguenza)."""
    d = soffitto - SOFFITTO
    m = Tema(nome, {'colata': colata(32, 64 + -(-d // 16) * 16, 1911), 'sopra': colata(32, 16, 1912)})
    lati = {'lati': 'colata', 'up': 'sopra', 'down': 'sopra'}
    r = random.Random(1913)
    m.cubo('fascia', (-14, 48 + d, -3), (14, 58 + d, 6), lati)
    for n, (x0, x1) in enumerate(((-12, -6), (-4, 2), (5, 12))):
        m.cubo(f'colmo_{n + 1}', (x0, 58 + d, -2), (x1, 62 + d, 6), lati)
    for n, x in enumerate(range(-13, 13, 3)):
        fine = round(r.choice((3, 10, 16, 22, 28, 34, 40)) * (48 + d) / 48)
        z0 = r.choice((-2, -1))
        m.cubo(f'lingua_{n + 1}', (x, fine + 2, z0), (x + 2, 48 + d, 6), lati)
        m.cubo(f'goccia_{n + 1}', (x, fine, z0 - 1), (x + 2, fine + 2, 6), lati)
    # Dove le lingue lunghe toccano terra, la cera si ammucchia e scorre avanti.
    m.cubo('piede', (-12, 0, -3), (11, 3, 6), lati)
    tappeto(m, 'pozza', macchia(1914, 0, -6, 15, 6, 2) - {(i, k) for i in range(-8, 8) for k in range(0, 3)}, 2, 0, 1, lati)
    m.pulisci(fondo=0)
    return m


# Le candele grandi: (x, z, larga, alta). La prima è la più alta, 1,4 m.
CANDELE = ((-3.5, 2.5, 5, 22), (2, 3, 4, 16), (5, -3, 4, 11), (-3.5, -4.5, 3, 8), (-8.5, -1.5, 3, 13), (8.5, 4.5, 3, 6))


def candela_grande(m, n, x, z, largo, alto, r, accesa=True, piede=0, sopra='sopra'):
    """Il fusto, le colature dall'orlo, lo stoppino e, se è accesa, la fiamma. Tutto sta sulla griglia del fusto: così, se una
    faccia cade sul piano di un'altra, scosta() sposta la candela intera di mezza unità. `piede`: dove poggia, in unità."""
    g = largo / 2
    lx, lz = x - g + g // 1, z - g + g // 1  # il texel di mezzo, o il primo dopo il mezzo
    m.cubo(f'fusto_{n}', (x - g, piede, z - g), (x + g, piede + alto, z + g), {'lati': 'cera', 'up': sopra, 'down': sopra})
    alto += piede
    for c, lato in enumerate(r.sample(('west', 'east', 'north', 'south'), 2)):
        lungo = r.randint(3, max(4, (alto - piede) // 2))
        a = {'west': (x - g - 1, lz), 'east': (x + g, lz), 'north': (lx, z - g - 1), 'south': (lx, z + g)}[lato]
        m.cubo(f'colatura_{n}_{c + 1}', (a[0], alto - lungo + 0.5, a[1]), (a[0] + 1, alto + 0.5, a[1] + 1), 'cera')
    m.cubo(f'stoppino_{n}', (lx, alto, lz), (lx + 1, alto + 1, lz + 1), 'stoppino')
    if accesa:
        if largo >= 4:
            f0 = (lx - 1, lz - 1) if largo % 2 == 0 else (lx - 0.5 + 0.5, lz)
            m.cubo(f'fiamma_{n}', (f0[0], alto + 1, f0[1]), (f0[0] + 2, alto + 4, f0[1] + 2), 'fiamma')
        else:
            m.cubo(f'fiamma_{n}', (lx, alto + 1, lz), (lx + 1, alto + 3, lz + 1), 'fiamma')


def candele_gruppo():
    """Sei candele grandi di altezze diverse in una pozza della loro cera, con le colature dall'orlo. Le fiamme fanno luce."""
    m = Tema('amb_candele_gruppo', {'cera': colata(32, 32, 1921), 'sopra': colata(32, 16, 1922), 'stoppino': Toppa(16, 16, T['stoppino'][0])},
             {'fiamma': fiammella(1923)})
    r = random.Random(1924)
    tappeto(m, 'pozza', macchia(1925, 0, 0, 13, 10, 2), 2, 0, 1, {'lati': 'cera', 'up': 'sopra', 'down': 'sopra'})
    tappeto(m, 'ammasso', macchia(1926, -1, 0, 9, 7, 2), 2, 1, 1, {'lati': 'cera', 'up': 'sopra', 'down': 'sopra'})
    for n, (x, z, largo, alto) in enumerate(CANDELE):
        candela_grande(m, n + 1, x, z, largo, alto, r)
    scosta(m, 'fusto', 'colatura', 'stoppino', 'fiamma')
    m.pulisci(fondo=0)
    return m


def cera_mucchio():
    """Un mucchio di cera sciolta a strati, con tre mozziconi spenti: uno caduto di fianco."""
    m = Tema('amb_cera_mucchio', {'cera': colata(32, 32, 1931), 'sopra': colata(32, 16, 1932), 'stoppino': Toppa(16, 16, T['stoppino'][0])})
    lati = {'lati': 'cera', 'up': 'sopra', 'down': 'sopra'}
    for strato, (rx, rz, alto) in enumerate(((12, 10, 1), (9, 7, 2), (6, 5, 2), (3, 3, 1))):
        tappeto(m, f'strato_{strato + 1}', macchia(1933 + strato, 1 - strato, -strato, rx, rz, 2), 2, (0, 1, 3, 5)[strato], alto, lati)
    r = random.Random(1937)
    for n, (x, z, largo, alto) in enumerate(((-6.5, 4.5, 3, 7), (6.5, -3.5, 3, 6), (-1.5, -1.5, 3, 11))):
        candela_grande(m, n + 1, x, z, largo, alto, r, accesa=False)
    # Il mozzicone caduto: steso verso est, sul primo strato.
    m.cubo('caduto', (5, 1, 4), (11, 4, 7), lati, (0, 20, 0), [8, 1, 5.5])
    scosta(m, 'fusto', 'colatura', 'stoppino', 'fiamma')
    m.pulisci(fondo=0)
    return m


def grotta_parete_cera(nome='amb_grotta_parete_cera', soffitto=SOFFITTO):
    """La parete di 4 m della grotta (la stessa roccia di amb_grotta_parete_a) incrostata di cera: la crosta segue la faccia della
    roccia cella per cella, fuori di due unità, folta sotto il soffitto e a lingue verso terra, con la pozza al piede."""
    m = parete_alta(nome, 1501, 32, soffitto)
    cera = m.immagine(nome, 64, 64)
    m.toppa('cera', colata(64, 48, 1941), cera)
    m.toppa('cera_sopra', colata(64, 16, 1942), cera)
    lati = {'lati': 'cera', 'up': 'cera_sopra', 'down': 'cera_sopra'}
    f = FacciaAlta(1501, -32, 32, soffitto)

    def davanti(i, j):
        """Dove comincia la roccia nella cella (i, j) di 4 × 4 unità, come la scrive parete(): celle di z di 2 unità."""
        a = f.arretra((i + 0.5) * 4, (j + 0.5) * 4)
        return next(k * 2 for k in range(-2, 5) if (k + 0.5) * 2 > a)
    r = random.Random(1943)
    def scala(j):
        return round(j * (soffitto - 8) / (SOFFITTO - 8))
    fondo = {i: scala(r.choice((2, 4, 6, 8, 10, 12, 13, 13))) for i in range(-7, 7)}
    celle = {(i, j) for i in range(-7, 7) for j in range(2, soffitto // 4 - 1) if j >= fondo[i] or (j >= 1 and fondo[i] <= scala(4) and abs(i) < 5)}
    for n, (i0, i1, j) in enumerate(r for f0 in sorted({davanti(*c) for c in celle}) for r in strisce({c for c in celle if davanti(*c) == f0})):
        z = davanti(i0, j)
        m.cubo(f'crosta_{n + 1}', (i0 * 4, j * 4, z - 2), (i1 * 4, j * 4 + 4, z), lati)
        m.cubi[-1]['faces']['south'] = dict(NIENTE)
    pozza = macchia(1944, -2, -6, 22, 6, 2) - {(i, k) for i in range(-16, 16) for k in range(0, 3)}
    tappeto(m, 'pozza', pozza, 2, 0, 1, lati)
    return m


# ---- seconda parte: i pezzi che mancano ai criteri ------------------------------------------------------------

def acqua(w, h, seme):
    """L'acqua ferma di una pozza: scura, con qualche riflesso."""
    a = T['acqua ferma']
    t = piastrelle(w, h, a[0:3], seme, w * h // 10, (2, 5))
    r = random.Random(seme + 1)
    for _ in range(w * h // 40):
        x, y = r.randint(0, w - 3), r.randint(0, h - 1)
        t.rett(x, y, r.randint(1, 3), 1, a[r.choice((3, 3, 4))])
    return t


def muschio_terra():
    """Una macchia di muschio a terra, 2,5 × 2 m: un tappeto basso e, nel mezzo, cuscini più alti a due piani."""
    m = Tema('amb_muschio_terra', {'muschio': muschio(64, 16, 1951), 'sopra': muschio(64, 16, 1952)})
    lati = {'lati': 'muschio', 'up': 'sopra', 'down': 'sopra'}
    base = macchia(1953, 0, 0, 20, 15, 2)
    cuscini = macchia(1954, -3, 1, 12, 9, 2, 0.8) & base
    tappeto(m, 'tappeto', base, 2, 0, 1, lati)
    tappeto(m, 'cuscino', cuscini, 2, 1, 1, lati)
    tappeto(m, 'ciuffo', macchia(1955, 4, -2, 6, 5, 2) & cuscini, 2, 2, 1, lati)
    m.pulisci(fondo=0)
    return m


# I funghi piccoli: (x, z, gambo alto, gambo largo, cappello largo, cappello alto).
FUNGHI_PICCOLI = ((-4, 2, 3, 1, 3, 1), (3, -1, 2, 1, 2, 1), (0, 4, 4, 1, 3, 1), (5, 4, 2, 1, 2, 1), (-2, -3, 2, 1, 2, 1), (-6, -2, 3, 1, 2, 1))


def funghi_piccoli():
    """Sei funghi piccoli su due ciuffi di muschio: i cappelli fanno luce da sé, ma il pezzo non ha una luce sua (i punti bui)."""
    m = Tema('amb_funghi_piccoli', {'gambo': piastrelle(16, 16, T['gambo'], 1961, 30, (1, 3)), 'muschio': muschio(32, 16, 1962)}, {'lume': lume(1963)})
    tappeto(m, 'muschio', macchia(1964, -2, 0, 7, 6, 2) | macchia(1965, 4, 3, 4, 3, 2), 2, 0, 1, 'muschio')
    for n, (x, z, alto, largo, cappello, spesso) in enumerate(FUNGHI_PICCOLI):
        g, c = largo / 2, cappello / 2
        m.cubo(f'gambo_{n + 1}', (x - g, 0, z - g), (x + g, alto, z + g), 'gambo')
        m.cubo(f'cappello_{n + 1}', (x - c, alto, z - c), (x + c, alto + spesso, z + c), 'lume')
    scosta(m, 'gambo', 'cappello')
    m.pulisci(fondo=0)
    return m


def pozza():
    """Una pozza d'acqua ferma, 2,5 × 2 m: l'acqua a un'unità da terra, chiusa da un orlo di muschio a due altezze e da qualche
    ciottolo. Non ferma."""
    m = Tema('amb_pozza', {'acqua': acqua(64, 16, 1971), 'riva': muschio(64, 16, 1972), 'sopra': muschio(64, 16, 1973),
                           'ciottolo': piastrelle(16, 16, T['gambo'][:2] + T['radici'][2:3], 1974, 20, (1, 3))})
    lati = {'lati': 'riva', 'up': 'sopra', 'down': 'sopra'}
    acqua_celle = macchia(1975, 0, 0, 16, 11, 2)
    dentro = macchia(1976, 0, 0, 19, 14, 2) - acqua_celle
    fuori = macchia(1977, 0, 0, 22, 17, 2) - dentro - acqua_celle
    tappeto(m, 'acqua', acqua_celle, 2, 0, 1, {'lati': 'acqua', 'up': 'acqua', 'down': 'acqua'})
    tappeto(m, 'orlo', dentro, 2, 0, 2, lati)
    tappeto(m, 'riva', fuori, 2, 0, 1, lati)
    r = random.Random(1978)
    orlo = sorted(dentro)
    for n, (i, k) in enumerate(r.sample(orlo, 5)):
        m.cubo(f'ciottolo_{n + 1}', (i * 2, 2, k * 2), (i * 2 + 2, 2 + r.choice((1, 2)), k * 2 + 2), 'ciottolo')
    scosta(m, 'ciottolo')
    m.pulisci(fondo=0)
    return m


# I massi: (x, z, largo, alto, profondo, giro); il primo ha una spalla sopra. Il più alto arriva a 1 m.
MASSI = ((-4, 1, 14, 11, 11, 18), (7, -3, 9, 9, 8, -25), (3, 7, 6, 6, 5, 40))


def massi():
    """Tre massi caduti, della roccia della grotta: il grande, con la spalla, arriva a 1 m. Fermano chi cammina, non la camera."""
    m = montagna('amb_massi')
    for n, (x, z, w, h, p, giro) in enumerate(MASSI):
        m.cubo(f'masso_{n + 1}', (x - w / 2, -1, z - p / 2), (x + w / 2, h, z + p / 2), SASSO, (0, giro, 0), [x, 0, z])
    m.cubo('masso_1_spalla', (-8, 10, -2), (1, 16, 5), SASSO, (0, 18 + 22.5, 0), [-3.5, 10, 1.5])
    m.senza_fondo()
    m.ferma += [(-11, 0, -5, 3, 16, 7), (2, 0, -7, 12, 9, 1)]
    return m


# Le stalattiti: (x, z, piani dall'alto: largo, profondo, lungo).
STALATTITI = ((-3, 1, ((9, 8, 5), (6, 6, 6), (4, 4, 6), (2, 2, 5), (1, 1, 2))), (5, -2, ((7, 6, 5), (4, 4, 6), (2, 2, 4), (1, 1, 2))),
              (-8, -5, ((5, 5, 4), (3, 3, 5), (1, 1, 3))), (8, 6, ((4, 4, 3), (2, 2, 4), (1, 1, 2))))


def stalattiti(nome='amb_stalattiti', cima=72, piani_di=STALATTITI):
    """Quattro stalattiti che pendono dal soffitto di 4 m: escono dalla lastra a 4,4 m e la più lunga arriva a 2,6 m da terra,
    sopra la testa: la più lunga arriva a 2,5 m da terra. Roccia della grotta, con lo shader; non fermano."""
    m = montagna(nome)
    for s, (x, z, piani) in enumerate(piani_di):
        r = random.Random(1981 + s)
        y, dx, dz = cima, 0, 0
        for p, (w, d, h) in enumerate(piani):
            a, b = x + dx - w / 2, z + dz - d / 2
            alto = h + (8 if p == 0 else 0)
            m.cubo(f'stalattite_{s + 1}_{p + 1}', (a, y - alto, b), (a + w, y, b + d), SASSO)
            y -= alto
            dx, dz = dx + r.choice((-0.5, 0, 0.5)), dz + r.choice((-0.5, 0, 0.5))
    scosta(m, 'stalattite')
    m.pulisci(senza=('up',))
    return m


# Le radici che escono dalla roccia: (x, a che altezza escono, fin dove sporgono, fin dove corrono a terra, larghe).
RADICI_ROCCIA = ((-12, 22, -4, -13, 2), (-5, 34, -3, -9, 2), (4, 16, -5, -15, 2), (10, 28, -2, -7, 1), (-9, 10, -3, -8, 1), (14, 12, -2, -10, 1))


def radici_roccia():
    """Radici che escono dalla parete con un nodo, piegano a terra e corrono sul pavimento, con qualche barba di lato. L'origine
    è sulla linea della parete; non fermano."""
    m = Tema('amb_radici_roccia', {'radici': radici(32, 48, 1991), 'testa': radici(32, 16, 1992)})
    lati = {'lati': 'radici', 'up': 'testa', 'down': 'testa'}
    r = random.Random(1993)
    for n, (x, y, fuori, terra, l) in enumerate(RADICI_ROCCIA):
        m.cubo(f'nodo_{n + 1}', (x - 1, y - 1, -1), (x + l + 1, y + l + 1, 6), lati)
        m.cubo(f'radice_{n + 1}_1', (x, y, fuori), (x + l, y + l, -1), lati)
        m.cubo(f'radice_{n + 1}_2', (x, 0, fuori), (x + l, y, fuori + l), lati)
        m.cubo(f'radice_{n + 1}_3', (x, 0, terra), (x + l, l, fuori), lati)
        lato = r.choice((-1, 1))
        lungo = r.randint(3, 5)
        a = x - lungo if lato < 0 else x + l
        m.cubo(f'radice_{n + 1}_4', (a, 0, terra + 1), (a + lungo, 1, terra + 2), lati)
    scosta(m, 'radice', 'nodo')
    m.pulisci(fondo=0)
    return m


def cera_gocce():
    """Per il piano 5, le prime cere: tre gocce rapprese a terra e tre mozziconi, uno solo acceso. Non ferma."""
    m = Tema('amb_cera_gocce', {'cera': colata(32, 16, 2001), 'sopra': colata(32, 16, 2002), 'stoppino': Toppa(16, 16, T['stoppino'][0])},
             {'fiamma': fiammella(2003)})
    lati = {'lati': 'cera', 'up': 'sopra', 'down': 'sopra'}
    for n, (x, z, rx, rz) in enumerate(((-3, 2, 5, 4), (6, -4, 3, 3), (-7, -5, 2, 2))):
        tappeto(m, f'goccia_{n + 1}', macchia(2004 + n, x, z, rx, rz, 1), 1, 0, 1, lati)
    r = random.Random(2008)
    for n, (x, z, largo, alto, accesa) in enumerate(((-3.5, 1.5, 3, 5, True), (6, -4, 2, 3, False), (-1, 5, 2, 2, False))):
        candela_grande(m, n + 1, x, z, largo, alto, r, accesa)
    scosta(m, 'fusto', 'colatura', 'stoppino', 'fiamma')
    m.pulisci(fondo=0)
    return m


def cera_colata_terra():
    """La cera colata sul pavimento, 2,5 × 2 m: una pozza a lobi, gli strati rappresi a due piani e tre rivoli che scorrono via."""
    m = Tema('amb_cera_colata_terra', {'cera': colata(64, 16, 2011), 'sopra': colata(64, 32, 2012)})
    lati = {'lati': 'cera', 'up': 'sopra', 'down': 'sopra'}
    pozza = macchia(2013, -2, 0, 16, 12, 2) | macchia(2014, 9, 5, 8, 6, 2)
    tappeto(m, 'pozza', pozza, 2, 0, 1, lati)
    strato = (macchia(2015, -4, -1, 9, 7, 2, 0.8) | macchia(2016, 8, 5, 4, 3, 2)) & pozza
    tappeto(m, 'strato', strato, 2, 1, 1, lati)
    tappeto(m, 'colmo', macchia(2017, -5, -2, 4, 3, 2) & strato, 2, 2, 1, lati)
    rivoli = set()
    for i0, k0, di, dk, lungo in ((7, -3, 1, -1, 6), (-10, 2, -1, 0, 5), (-3, 6, 0, 1, 5)):
        rivoli |= {(i0 + di * t, k0 + dk * t + (t // 3 if di and not dk else 0)) for t in range(lungo)}
    tappeto(m, 'rivolo', rivoli - pozza, 2, 0, 1, lati)
    m.pulisci(fondo=0)
    return m


def candela_grande_sola():
    """Una candela grande, sola: 1,9 m di cera larga 6 unità, con le colature, la gonna di cera al piede e la sua pozza."""
    m = Tema('amb_candela_grande', {'cera': colata(32, 32, 2021), 'sopra': colata(32, 16, 2022), 'stoppino': Toppa(16, 16, T['stoppino'][0])},
             {'fiamma': fiammella(2023)})
    lati = {'lati': 'cera', 'up': 'sopra', 'down': 'sopra'}
    tappeto(m, 'pozza', macchia(2024, 0, 0, 9, 8, 2), 2, 0, 1, lati)
    m.cubo('gonna', (-4, 1, -4), (4, 4, 4), lati)
    m.cubo('gonna_2', (-5, 1, -1), (5, 2, 2), lati)
    candela_grande(m, 1, 0, 0, 6, 30, random.Random(2025))
    m.pulisci(fondo=0)
    return m


def candelabro_cera():
    """Un candelabro tutto di cera: un fusto di candele fuse alto 1,6 m, due bracci in croce a 1 e 1,3 m con una candela per
    capo, e la candela in cima. Accese quelle in cima e su un braccio: tre fiamme, una luce."""
    m = Tema('amb_candelabro_cera', {'cera': colata(32, 32, 2031), 'sopra': colata(32, 16, 2032), 'stoppino': Toppa(16, 16, T['stoppino'][0])},
             {'fiamma': fiammella(2033)})
    lati = {'lati': 'cera', 'up': 'sopra', 'down': 'sopra'}
    tappeto(m, 'piede', macchia(2034, 0, 0, 8, 7, 2), 2, 0, 1, lati)
    m.cubo('zoccolo', (-4, 1, -4), (4, 6, 4), lati)
    m.cubo('colonna', (-2, 6, -2), (2, 26, 2), lati)
    for n, (x, z, alto) in enumerate(((-4, 2, 9), (4, -2, 7), (2, 4, 5))):  # le candele fuse al fusto, in basso: sulle mezze unità
        m.cubo(f'fusa_{n + 11}', (x - 1.5, 0, z - 1.5), (x + 1.5, 6 + alto, z + 1.5), lati)
    m.cubo('braccio_1', (-10, 16, -1), (10, 18, 1), lati)
    m.cubo('braccio_2', (-1, 21, -8), (1, 23, 8), lati)
    r = random.Random(2035)
    capi = ((-9, 0, 18, True), (9, 0, 18, False), (0, -7, 23, False), (0, 7, 23, True))
    for n, (x, z, piede, accesa) in enumerate(capi):
        candela_grande(m, n + 1, x, z, 2, 4, r, accesa, piede=piede)
        m.cubo(f'goccia_{n + 1}', (x - 0.5, piede - 6, z - 0.5), (x + 0.5, piede - 2, z + 0.5), lati)  # la cera colata sotto il braccio
    candela_grande(m, 5, 0, 0, 2, 5, r, True, piede=26)
    scosta(m, 'fusa', 'fusto', 'colatura', 'stoppino', 'fiamma', 'goccia')
    m.pulisci(fondo=0)
    return m


# Le nicchie: (x da, x a, y da, y a), sulla griglia di 4 unità della roccia; sono fonde fino a 6 unità nella roccia.
NICCHIE = ((-20, -8, 16, 28), (8, 20, 24, 36))


def grotta_parete_nicchie(nome='amb_grotta_parete_nicchie', soffitto=SOFFITTO):
    """La parete di 4 m della grotta (la roccia di amb_grotta_parete_b) con due nicchie scavate, a 1 e 1,5 m da terra: dentro
    candele di cera e la cera colata dal bordo. Attorno alle nicchie la faccia torna sulla linea, così sono fonde 6 unità.
    Ferma come le pareti."""
    m = montagna(nome)
    f = FacciaAlta(1502, -32, 32, soffitto)
    tetto = soffitto + 16

    def vicino(x, y):
        return any(x0 - 4 < x < x1 + 4 and y0 - 4 < y < y1 + 4 for x0, x1, y0, y1 in NICCHIE)

    def roccia(x, y, z):
        if any(x0 < x < x1 and y0 < y < y1 for x0, x1, y0, y1 in NICCHIE):
            return z > 6
        return z > (0 if vicino(x, y) else f.arretra(x, y))
    masse(m, 'massa', piene_di(roccia, (-32, 32), (-4, tetto), (-4, SPESSA), FINE), FINE, pietra, CIMA, senza=('south',))
    togli(m, ('west', -32), ('east', 32))
    solo(m, 'dietro', (-32, -4, SPESSA - 1), (32, tetto, SPESSA), 'south', ('parete', 0, 0))
    m.ferma.append((-32, 0, 0, 32, tetto, 16))
    cera = m.immagine(nome, 32, 32)
    m.toppa('cera', colata(32, 16, 2041), cera)
    m.toppa('cera_sopra', colata(16, 16, 2042), cera)
    m.toppa('stoppino', Toppa(16, 16, T['stoppino'][0]), cera)
    m.immagini.append((m.nome + '_emissivo', Toppa(16, 16, None), []))
    m.toppa('fiamma', fiammella(2043), 2)
    lati = {'lati': 'cera', 'up': 'cera_sopra', 'down': 'cera_sopra'}
    r = random.Random(2044)
    candele = (((-17.5, 3.5, 3, 6), (-13, 2, 2, 4), (-10.5, 3.5, 3, 7)), ((11, 3, 2, 6), (15.5, 2.5, 3, 4)))
    n = 0
    for v, ((x0, x1, y0, _), dentro) in enumerate(zip(NICCHIE, candele)):
        m.cubo(f'velo_{v + 1}', (x0, y0, 0), (x1, y0 + 1, 6), lati)
        m.cubi[-1]['faces']['down'] = dict(NIENTE)
        for x, z, largo, alto in dentro:
            n += 1
            candela_grande(m, n, x, z, largo, alto, r, n in (1, 3, 5), piede=y0 + 1, sopra='cera_sopra')
        for k, (x, lungo) in enumerate(((x0 + 3, 7), (x1 - 4, 4))):  # la cera che cola dal bordo
            m.cubo(f'colata_{v + 1}_{k + 1}', (x, y0 - lungo, -1), (x + 2, y0 + 1, 0), lati)
    scosta(m, 'fusto', 'colatura', 'stoppino', 'fiamma')
    return m


PEZZI = (muschio_parete, funghi_grappolo, radici_pendenti, stalagmiti, cera_colata_parete, candele_gruppo, cera_mucchio, grotta_parete_cera,
         muschio_terra, funghi_piccoli, pozza, massi, stalattiti, radici_roccia, cera_gocce,
         cera_colata_terra, candela_grande_sola, candelabro_cera, grotta_parete_nicchie) + tuple(
    (lambda f=f, a=a: f(*a)) for f, a in (
        (parete_alta, ('amb_grotta_parete_alta_a', 1501, 32, ALTA)), (parete_alta, ('amb_grotta_parete_alta_b', 1502, 32, ALTA)),
        (parete_alta, ('amb_grotta_parete_alta_media', 1503, 16, ALTA)), (parete_alta, ('amb_grotta_parete_alta_corta', 1504, 8, ALTA)),
        (angolo_dentro_alto, ('amb_grotta_angolo_dentro_alto', ALTA)), (angolo_fuori_alto, ('amb_grotta_angolo_fuori_alto', ALTA)),
        (arco_alto, ('amb_grotta_arco_alto', ALTA)),
        (parete_alta, ('amb_grotta_parete_arena_a', 1501, 32, ARENA)), (parete_alta, ('amb_grotta_parete_arena_b', 1502, 32, ARENA)),
        (parete_alta, ('amb_grotta_parete_arena_media', 1503, 16, ARENA)), (parete_alta, ('amb_grotta_parete_arena_corta', 1504, 8, ARENA)),
        (angolo_dentro_alto, ('amb_grotta_angolo_dentro_arena', ARENA)), (angolo_fuori_alto, ('amb_grotta_angolo_fuori_arena', ARENA)),
        (arco_alto, ('amb_grotta_arco_arena', ARENA)),
        (grotta_parete_cera, ('amb_grotta_parete_cera_alta', ALTA)), (grotta_parete_nicchie, ('amb_grotta_parete_nicchie_alta', ALTA)),
        (stalattiti, ('amb_stalattiti_lunghe', 104, STALATTITI_LUNGHE)), (cera_colata_parete, ('amb_cera_colata_parete_alta', ALTA)),
        (discesa, ())))

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
RIGHE = {
    'amb_muschio_parete': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_funghi_grappolo': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 18, "light": {{ "at": [0, 0.5, 0], "color": "#7fd9d2", "energy": 0.9, "range": 4.5 }}',
    'amb_radici_pendenti': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_stalagmiti': '"blocksCamera": false',
    'amb_cera_colata_parete': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_candele_gruppo': '"blocksCamera": false, "boxes": [[-0.625, 0, -0.375, 0.625, 1.375, 0.375]], "visibleTo": 22, "light": { "at": [-0.2, 1.55, 0.15], "color": "#ffb46a", "energy": 1.4, "range": 6, "flickers": true }',
    'amb_cera_mucchio': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_grotta_parete_cera': '',
    'amb_muschio_terra': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_funghi_piccoli': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 18',
    'amb_pozza': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_massi': '"blocksCamera": false',
    'amb_stalattiti': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_radici_roccia': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_cera_gocce': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22, "light": {{ "at": [-0.22, 0.45, 0.09], "color": "#ffb46a", "energy": 0.5, "range": 3, "flickers": true }}',
    'amb_cera_colata_terra': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_candela_grande': '"blocksCamera": false, "boxes": [[-0.1875, 0, -0.1875, 0.1875, 1, 0.1875]], "visibleTo": 22, "light": { "at": [0, 2.05, 0], "color": "#ffb46a", "energy": 0.8, "range": 4.5, "flickers": true }',
    'amb_candelabro_cera': '"blocksCamera": false, "boxes": [[-0.25, 0, -0.25, 0.25, 1, 0.25]], "visibleTo": 22, "light": { "at": [0, 2.05, 0], "color": "#ffb46a", "energy": 1, "range": 5, "flickers": true }',
    'amb_grotta_parete_nicchie': '"light": { "at": [-0.875, 1.45, -0.15], "color": "#ffb46a", "energy": 0.7, "range": 4, "flickers": true }',
}
# Le pareti alte delle stanze di 6 m e dell'arena di 10 m (SNZ-38): fermano e si vedono come quelle della grotta.
for _a in ('alta', 'arena'):
    for _p in ('a', 'b', 'media', 'corta'):
        RIGHE[f'amb_grotta_parete_{_a}_{_p}'] = ''
    RIGHE[f'amb_grotta_angolo_dentro_{"alto" if _a == "alta" else _a}'] = ''
    RIGHE[f'amb_grotta_angolo_fuori_{"alto" if _a == "alta" else _a}'] = SOLO_VISTA
    RIGHE[f'amb_grotta_arco_{"alto" if _a == "alta" else _a}'] = ''
RIGHE.update({
    'amb_grotta_parete_cera_alta': '',
    'amb_grotta_parete_nicchie_alta': RIGHE['amb_grotta_parete_nicchie'],
    'amb_stalattiti_lunghe': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_cera_colata_parete_alta': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_grotta_discesa': '"ramp": [-1, -2.5, -1.5, 1, 0, 1], "castsShadow": false',
})
CON_SCENA = {'amb_stalagmiti', 'amb_grotta_parete_cera', 'amb_massi', 'amb_stalattiti', 'amb_grotta_parete_nicchie'} | {
    n for n in RIGHE if n.startswith('amb_grotta_') and n not in ('amb_grotta_parete_cera', 'amb_grotta_parete_nicchie')} | {'amb_stalattiti_lunghe'}


def riga_pezzo(m):
    def n(v):
        return f'{round(v / 16, 4) + 0:g}'
    campi = [f'"id": "{m.nome[4:]}"', f'"{"visual" if m.nome in CON_SCENA else "model"}": "{m.nome}"']
    if m.nome == 'amb_grotta_discesa':  # la discesa al piano dopo (SNZ-38, ARCHITETTURA 8.1)
        campi.insert(1, '"descent": true')
    if getattr(m, 'ferma', None):
        campi.append('"boxes": [' + ', '.join('[' + ', '.join(map(n, s)) + ']' for s in m.ferma) + ']')
    return '    { ' + ', '.join(campi + [c for c in (RIGHE[m.nome],) if c]) + ' }'


def scrivi_pezzi(modelli):
    """Le righe vanno dopo quelle della grotta; quelle di prima di questi pezzi si tolgono."""
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    nuove = {m.nome[4:]: riga_pezzo(m) for m in modelli}
    righe = [r for r in righe if not any(r.startswith(f'    {{ "id": "{i}",') for i in nuove)]
    dopo = next(i for i, r in enumerate(righe) if '"id": "grotta_sorgente"' in r) + 1
    righe[dopo:dopo] = [r + ',' for r in nuove.values()]
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))


def tavolozza():
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = [v for v in json.load(f)['colors'] if not v['name'].startswith(('roccia viva, ', 'tema cera, '))]
    presi = {v['color'] for v in voci}
    for nome, toni in COLORI.items():
        for i, c in enumerate(toni):
            assert c not in presi, f'{c} c’è già: {nome}'
            presi.add(c)
            voci.append({'color': c, 'name': f'{nome} {i + 1}'})
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


def scene():
    """La roccia prende lo shader della grotta sulla prima superficie; la cera, sulla seconda, resta com'è importata."""
    for nome in sorted(CON_SCENA):
        radice = ''.join(p.capitalize() for p in nome[4:].split('_'))
        scrivi(nome, f'''[gd_scene load_steps=3 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/{nome}.bbmodel" id="1_model"]
[ext_resource type="Material" path="res://asset/materiali/{ROCCIA}.tres" id="2_rock"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
surface_material_override/0 = ExtResource("2_rock")
''')


if __name__ == '__main__':
    tavolozza()
    modelli = [pezzo() for pezzo in PEZZI]
    for modello in modelli:
        modello.scrivi()
        misure = [(min(c['from'][i] for c in modello.cubi), max(c['to'][i] for c in modello.cubi)) for i in range(3)]
        print(f"{modello.nome}: {modello.triangoli()} triangoli, {len(modello.cubi)} cubi,", ' × '.join(f'{(b - a) / 16:.2f}' for a, b in misure), 'm')
    scrivi_pezzi(modelli)
    scene()
