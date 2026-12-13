"""Disegna gli interni scavati nella montagna (SNZ-136): pareti, angoli, pavimento, soffitto, arco con le travi, fenditura,
puntello, la bocca che dà fuori, il giunto con una casa e la sorgente calda; e le scintille del fuoco da campo.

La roccia è quella di genera_conca.py: stessa grana, stessa texture, amb_montagna.png. Dentro, però, la posa lo shader
materiali/roccia_interna.tres dal posto nel mondo: passa da un pezzo all'altro e da una cella all'altra, e le giunte non si
vedono. Le UV dei modelli servono solo a chi li apre in Blockbench.

Scrive modelli, PNG, i colori «grotta, …», le righe di pezzi.json, le scene e, con genera_grotta_luogo.py, il luogo di prova
grotta_campione. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_grotta.py
"""
import json
import os
import random

import genera_ambienti
from genera_ambienti import CARTELLA, LATI, T, Toppa, piastrelle
from genera_conca import ALTO, CIMA, GIOCO, NIENTE, PASSO, SASSO, Pezzo, copre, massi, montagna, verde
from genera_conca_luogo import scrivi
from genera_roccia import Parete, masse, piene_di, rumore

COLORI = {
    'grotta, acqua calda': ['#3d7d79', '#57a098', '#7bbcb0', '#b4dfd2'],
    'grotta, vapore': ['#dfe6e4', '#ebf0ee', '#f5f8f6'],
}
T.update({nome.split(', ')[1]: [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in toni] for nome, toni in COLORI.items()})

# Le misure di un interno, in unità: il soffitto è a 4 m, la roccia sopra finisce a 5; un vano è di 2 × 3 m.
SOFFITTO, TETTO = 64, 80
MEZZO_VANO, VANO = 16, 48
SPESSA = 8  # quanto è profonda da vedere una parete: in un muro di 1 m ce ne stanno due, schiena a schiena
FINE = (4, 4, 2)


# ---- la faccia della roccia -----------------------------------------------------------------------------------

def comune(y):
    """Quanto arretra la roccia dove due pezzi si toccano: uguale in tutti, a ogni altezza."""
    return 0 if y < 8 else 2 if y < 24 else 4 if y < 44 else 2 if y < 58 else 0


class Faccia:
    """Quanto arretra la parete di una stanza, da u0 a u1: strati inclinati e chiazze, come fuori, ma entro 6 unità, perché la
    collisione è il piano della linea. Al piede torna sulla linea, e sotto il soffitto la passa di due unità."""

    def __init__(self, seme, u0, u1):
        r = random.Random(seme)
        self.u0, self.u1 = u0, u1
        self.strati = [(q + r.randint(-5, 5), r.uniform(-0.28, 0.28)) for q in (12, 30, 50)]
        self.chiazze = [(r.uniform(u0, u1), r.uniform(0, 70), r.choice((-3, -2, 0, 0, 2, 3, 4))) for _ in range(max(3, (u1 - u0) // 5))]

    def arretra(self, u, y):
        if y < 4:
            return 0
        if u < self.u0 + 4 or u > self.u1 - 4:
            return comune(y)
        strato = sum(y > q + s * (u - (self.u0 + self.u1) / 2) for q, s in self.strati)
        scarto = min(self.chiazze, key=lambda c: (u - c[0] + 0.4 * (y - c[1])) ** 2 * 0.6 + (y - c[1]) ** 2)[2]
        # Sopra i 3,75 m non arretra più: lì comincia la lastra del soffitto, e resterebbe una fessura.
        return min(6 if y < 60 else 0, max(0 if y < 56 else -2, (1, 4, 3, 0)[strato] + scarto))


def togli(m, *piani):
    """Via le facce della roccia che stanno su questi piani, contro il pezzo accanto: (lato, quota)."""
    for c in m.cubi:
        for lato, quota in piani:
            asse = {'west': 0, 'east': 0, 'down': 1, 'up': 1, 'north': 2, 'south': 2}[lato]
            if c['to' if lato in ('east', 'up', 'south') else 'from'][asse] == quota and c['name'].startswith('massa'):
                c['faces'][lato] = dict(NIENTE)


def solo(m, nome, da, a, lato, toppa):
    """Un cubo di cui resta una faccia."""
    m.cubo(nome, da, a, toppa)
    for altro in LATI:
        if altro != lato:
            m.cubi[-1]['faces'][altro] = dict(NIENTE)


def mezzi(m, nome, da, a, materiali, rotazione=(0, 0, 0), perno=None):
    """Un cubo che sta anche sulle mezze unità; le sue misure sono intere, e la toppa si ritaglia da un angolo."""
    def voce(t):
        return (t, 0, 0) if isinstance(t, str) else t
    assert all((q - p) % 1 == 0 for p, q in zip(da, a)), f'{m.nome}/{nome}: una misura non è intera'
    m.cubo(nome, da, a, {lato: voce(t) for lato, t in (materiali if isinstance(materiali, dict) else {'lati': materiali, 'up': materiali, 'down': materiali}).items()}, rotazione, perno)


def pietra(x, y, z, fonda):
    return 'sopra'


# ---- pareti, angoli, pavimento e soffitto ---------------------------------------------------------------------

def parete(nome, seme, mezzo):
    """Una parete dritta di una stanza. L'origine è sulla linea, nel mezzo, e la roccia sta a +Z, come le pareti di fuori. Sotto
    terra la roccia arriva fino alla linea: dove la faccia arretra, il pavimento continua."""
    m = montagna(nome)
    f = Faccia(seme, -mezzo, mezzo)
    celle = piene_di(lambda x, y, z: z > f.arretra(x, y), (-mezzo, mezzo), (-4, TETTO), (-4, SPESSA), FINE)
    masse(m, 'massa', celle, FINE, pietra, CIMA, senza=('south',))
    togli(m, ('west', -mezzo), ('east', mezzo))
    # Il dietro non lo vede nessuno, ma ferma il sole.
    solo(m, 'dietro', (-mezzo, -4, SPESSA - 1), (mezzo, TETTO, SPESSA), 'south', ('parete', 0, 0))
    m.ferma.append((-mezzo, 0, 0, mezzo, TETTO, 16))
    return m


def parete_a():
    return parete('amb_grotta_parete_a', 1501, 32)


def parete_b():
    return parete('amb_grotta_parete_b', 1502, 32)


def parete_media():
    return parete('amb_grotta_parete_media', 1503, 16)


def parete_corta():
    return parete('amb_grotta_parete_corta', 1504, 8)


def angolo_dentro():
    """Riempie l'angolo fra due pareti e lo smussa. L'origine è dove le linee si incontrano, e le pareti ci arrivano tutte e due."""
    m = montagna('amb_grotta_angolo_dentro')
    onda = rumore(1505, 8, 10)

    def roccia(x, y, z):
        smusso = 5 + 7 * onda(x - z + 40, y + 8) + (3 if y < 8 or y > 54 else 0)
        return (x > 0 and z > 0) or (x + z > -min(12, smusso) and x < 4 and z < 4)
    celle = piene_di(roccia, (-12, SPESSA), (-8, TETTO), (-12, SPESSA), (2, 8, 2))
    masse(m, 'massa', celle, (2, 8, 2), pietra, CIMA)
    m.ferma.append((-6, 0, -6, 0, TETTO, 0))
    return m


def angolo_fuori():
    """Lo spigolo fra due pareti che si voltano: la roccia sta a +X e +Z, come lo sperone di fuori. La collisione è delle pareti."""
    m = montagna('amb_grotta_angolo_fuori')
    celle = piene_di(lambda x, y, z: x + z > max(2, comune(y)), (0, SPESSA), (-4, TETTO), (0, SPESSA), (1, 4, 1))
    masse(m, 'massa', celle, (1, 4, 1), pietra, CIMA, senza=('east', 'south'))
    return m


def pavimento():
    """Una cella di roccia spianata: si vede solo sopra."""
    m = montagna('amb_grotta_pavimento')
    solo(m, 'lastra', (-8, 0, -8), (8, 16, 8), 'up', ('sopra', 0, 0))
    return m


def soffitto():
    """Una lastra di 4 × 4 m a 4 m da terra, che sale fino a 4,4. Due si possono sovrapporre: dove le facce coincidono, coincide anche la texture."""
    m = montagna('amb_grotta_soffitto')
    grosso, fine = rumore(1507, 20, 16), rumore(1508, 9, 8)

    def sale(x, z):
        if max(abs(x), abs(z)) > 28:
            return 2
        return min(6, max(0, round(((grosso(x + 90, z) - 0.5) * 11 + (fine(x + 90, z) - 0.5) * 6 + 3) / 2) * 2))
    celle = piene_di(lambda x, y, z: y > SOFFITTO + sale(x, z), (-32, 32), (SOFFITTO, TETTO), (-32, 32), (4, 2, 4))
    masse(m, 'massa', celle, (4, 2, 4), pietra, CIMA, senza=('up',))
    # La faccia di sotto della fila più bassa: masse() la toglie, perché fuori sta contro terra.
    for c in m.cubi:
        if c['from'][1] == SOFFITTO:
            (x0, _, z0), (x1, _, z1) = c['from'], c['to']
            _, u, v, _, _ = m.toppe['sotto']
            c['faces']['down'] = {'texture': 0, 'uv': [u + x0 % 64, v + z0 % 64, u + x0 % 64 + x1 - x0, v + z0 % 64 + z1 - z0]}
    # I fianchi restano: dove due lastre si sovrappongono, l'orlo di una sta nel mezzo dell'altra. Il sopra non lo vede nessuno, ma ferma il sole.
    solo(m, 'sopra', (-32, TETTO - 1, -32), (32, TETTO, 32), 'up', ('sopra', 0, 0))
    m.ferma.append((-32, SOFFITTO, -32, 32, TETTO, 32))
    return m


# ---- il legno -------------------------------------------------------------------------------------------------

def legno(m):
    """Le travi squadrate delle stanze nella roccia, nella texture loro."""
    qui = m.immagine('amb_grotta_legno', 128, 96)
    toni = T['legno scuro'] + T['legno'][:2]
    lungo = genera_ambienti.venature(96, 16, toni, 1521)
    m.toppa('sdraiato', lungo, qui)
    diritto = Toppa(16, 64, toni[0])
    diritto.p = [[lungo.p[x][y] for x in range(16)] for y in range(64)]
    m.toppa('in_piedi', diritto, qui)
    m.toppa('testa', piastrelle(16, 16, T['legno'][1:4], 1522, 26, (1, 3)), qui)
    m.toppa('ferro', piastrelle(16, 16, T['ferro'], 1523, 24, (2, 4)), qui)


PALO = {'lati': 'in_piedi', 'up': 'testa', 'down': 'testa'}
LUNGO_X = {'lati': 'sdraiato', 'up': 'sdraiato', 'down': 'sdraiato', 'east': 'testa', 'west': 'testa'}
LUNGO_Z = {'lati': 'sdraiato', 'up': 'in_piedi', 'down': 'in_piedi', 'north': 'testa', 'south': 'testa'}


def arco():
    """Il passaggio fra due stanze, 2 × 3 m nel filo delle travi, in 4 m di parete spessa 1: le travi guardano −Z, e dietro c'è
    un'altra faccia. Attorno al vano la roccia torna sulla linea da tutte e due le parti, così dietro ci si posa un altro arco,
    per un passaggio di 2 m, o il muro di una casa."""
    m = montagna('amb_grotta_arco')
    legno(m)
    davanti, dietro = Faccia(1511, -32, 32), Faccia(1512, -32, 32)
    scheggia = rumore(1513, 7, 6)

    def roccia(x, y, z):
        if abs(x) < MEZZO_VANO and y < VANO:
            return False
        bordo = abs(x) < 24 and y < 56
        if abs(x) < 20 and 4 < y < 52 and 6 < z < 13 and scheggia(x * 3 + z + 200, y) > 0.55:
            return False  # dentro il vano manca qualche scheggia
        a, b = (0, 0) if bordo else (davanti.arretra(x, y), dietro.arretra(x, y))
        return z > a and 16 - z > b
    masse(m, 'massa', piene_di(roccia, (-32, 32), (-4, TETTO), (-4, 20), FINE), FINE, pietra, CIMA)
    togli(m, ('west', -32), ('east', 32))
    for i, x in enumerate((-19.5, 15.5)):
        mezzi(m, f'ritto_{i + 1}', (x, -0.5, -1), (x + 4, VANO - 0.5, 5), PALO)
        mezzi(m, f'fascia_{i + 1}', (x - 0.5, VANO - 5, -1.5), (x + 4.5, VANO - 3, 5.5), 'ferro')
    mezzi(m, 'architrave', (-23.5, VANO - 0.5, -1.5), (23.5, VANO + 5.5, 5.5), LUNGO_X)
    mezzi(m, 'soglia', (-15.5, -0.5, -1), (15.5, 0.5, 4), LUNGO_X)
    for i, (x, giro) in enumerate(((-16, -45), (16, 45))):  # i due saettoni, a più di 2,3 m da terra
        mezzi(m, f'saettone_{i + 1}', (x - 1.5, VANO - 10, 1), (x + 1.5, VANO + 2, 4), 'in_piedi', (0, 0, giro), [x, VANO - 10, 2.5])
    m.ferma += [(-32, 0, 0, -MEZZO_VANO, TETTO, 16), (MEZZO_VANO, 0, 0, 32, TETTO, 16), (-MEZZO_VANO, VANO, 0, MEZZO_VANO, TETTO, 16)]
    return m


def fenditura():
    """Chiude il vano di un arco con la roccia, e ci lascia una spaccatura storta da cui entra la luce: ci si vede, non ci si
    passa. Sta nello stesso posto dell'arco e con gli stessi gradi."""
    m = montagna('amb_grotta_fenditura')
    bordo = rumore(1515, 9, 7)

    def roccia(x, y, z):
        if not 12 < y < 45:
            return z > 2 or y < 4
        mezzo = 2.5 + 4 * min(1, (y - 12) / 9, (45 - y) / 7) + (bordo(y, z) - 0.5) * 3 + (2 if z < 6 else 0)
        return abs(x - (y - 28) * 0.28 - (bordo(y, z + 40) - 0.5) * 3) > mezzo and z > (0 if y < 24 else 2) + (2 if x > 4 else 0)
    celle = piene_di(roccia, (-MEZZO_VANO, MEZZO_VANO), (0, VANO), (0, 16), (2, 4, 2))
    masse(m, 'massa', celle, (2, 4, 2), pietra, CIMA)
    togli(m, ('west', -MEZZO_VANO), ('east', MEZZO_VANO), ('up', VANO))
    m.ferma.append((-MEZZO_VANO, 0, 0, MEZZO_VANO, VANO, 16))
    return m


def puntello():
    """Un palo contro la parete, con la mensola e il saettone che tengono il soffitto: l'origine è sulla linea della parete. Esce
    di 12 cm, e la mensola sta sopra i 2,6 m: non ferma nessuno."""
    m = montagna('amb_grotta_puntello')
    legno(m)
    m.cubo('palo', (-3, 0, -2), (3, 56, 4), PALO)
    m.cubo('mensola', (-2, 56, -18), (2, 60, 4), LUNGO_Z)
    m.cubo('cuscino', (-8, 60, -3), (8, SOFFITTO + 1, 4), LUNGO_X)
    mezzi(m, 'saettone', (-1.5, 42, -2), (1.5, 60, 1), 'in_piedi', (-45, 0, 0), [0, 42, -0.5])
    for i, y in enumerate((38, 52)):
        mezzi(m, f'fascia_{i + 1}', (-3.5, y, -2.5), (3.5, y + 2, 4.5), 'ferro')
    m.cubo('zeppa_1', (-6, -1, -2), (-2, 4, 3), SASSO, (0, 8, 0), [-4, 0, 0])
    m.cubo('zeppa_2', (2, -1, -2), (6, 3, 2), SASSO, (0, -14, 0), [4, 0, 0])
    m.pulisci(fondo=0)
    return m


def trave():
    """Una trave di 4 m sotto il soffitto, a 3,5 m da terra: fra due puntelli di fronte attraversa una stanza larga 6 m; in fila, una più larga."""
    m = Pezzo('amb_grotta_trave', 128, 96)
    solo_legno = Pezzo('amb_grotta_trave', 16, 16)
    legno(solo_legno)
    m.immagini, m.toppe = [solo_legno.immagini[1]], {nome: (0, *posto[1:]) for nome, posto in solo_legno.toppe.items()}
    mezzi(m, 'trave', (-32, 55.5, -3), (32, 61.5, 3), LUNGO_X)
    for i, x in enumerate((-22, 18)):
        mezzi(m, f'fascia_{i + 1}', (x, 55, -3.5), (x + 3, 62, 3.5), 'ferro')
    return m


def sassi():
    """Sassi caduti al piede di una parete: bassi, si posano sulla linea e non fermano."""
    m = montagna('amb_grotta_sassi')
    r = random.Random(1516)
    for i, (x, z, w, h, p) in enumerate(((-13, 0, 6, 4, 5), (-8, -2, 3, 2, 3), (-3, 1, 5, 5, 5), (2, -3, 2, 2, 3), (6, 0, 7, 3, 5), (11, -2, 4, 3, 3), (14, 1, 5, 5, 4))):
        mezzi(m, f'sasso_{i + 1}', (x - w / 2, -1, z - p / 2), (x + w / 2, h, z + p / 2), SASSO, (0, r.randint(-35, 35), 0), [x, 0, z])
    m.senza_fondo()
    return m


# ---- da dentro a fuori ----------------------------------------------------------------------------------------

def sbocco():
    """Un modulo della prima fascia, 8 m, con due vani di 2 × 3 m a ±2 m dal mezzo: uno è un'uscita, nell'altro ci sta la
    fenditura. Sotto i 5 m è profondo 2: dietro ci si posano gli archi della stanza, che ne fanno un terzo."""
    m = montagna('amb_montagna_sbocco')
    p = Parete(1531, -64, 64)

    def roccia(x, y, z):
        al_vano = abs(abs(x) - 32)
        if (al_vano < MEZZO_VANO and y < VANO) or (z > 32 and y < TETTO):
            return False
        a = p.arretra(x, y)
        if a is None:
            return False
        if y < TETTO + 8 and abs(x) < 56:
            a = min(a, 22)
        if al_vano < 26 and y < 62 and abs(x) < 56:
            a = min(a, 3 + (y > 40 + x * 0.3) * 4 + (abs(x) > 44) * 4)
        return z > a
    celle = piene_di(roccia, (-64, 64), (-8, CIMA), (0, 64), PASSO)
    masse(m, 'massa', celle, PASSO, copre(1531), CIMA)
    verde(m, {c for c in celle if c[1] >= 9}, 1531, (74,), ('arancio', 'ocra'))
    massi(m, 1531, ((0, 8, 13, 13, 12), (-57, 10, 11, 8, 10), (57, 9, 10, 17, 11)))
    m.ferma += [(-64, 0, 0, -48, VANO, 32), (-16, 0, 0, 16, VANO, 32), (48, 0, 0, 64, VANO, 32), (-64, VANO, 0, 64, TETTO, 32), (-64, TETTO, 0, 64, ALTO, 64)]
    return m


def giunto():
    """Dove il fianco di una casa entra nella montagna: un costone di 2 m che abbraccia lo spigolo. L'origine è sulla linea delle
    pareti, a mezzo metro dal fianco della casa; va bene da tutte e due le parti."""
    m = montagna('amb_montagna_giunto')
    p = Parete(1532, -16, 16, (False, False), (130, 170))
    onda = rumore(1533, 10, 14)

    def roccia(x, y, z):
        a = p.arretra(x, y)
        if a is None:
            return False
        davanti = -30 + y * 0.2 + abs(x) * 0.25 + (onda(x + 40, y) - 0.5) * 12 + (y > 62) * 12 + (y > 88) * 14
        return z > min(a, davanti)
    celle = piene_di(roccia, (-16, 16), (-8, CIMA), (-32, 32), (4, 8, 4))
    masse(m, 'massa', celle, (4, 8, 4), copre(1532), CIMA)
    massi(m, 1532, ((9, -25, 10, 9, 9), (-3, -29, 7, 5, 6)))
    m.ferma += [(-16, 0, -22, 16, TETTO, 0), (-16, 0, 0, 16, ALTO, 32)]
    return m


# ---- la sorgente calda ----------------------------------------------------------------------------------------

ACQUA_X, ACQUA_Z = 40, 27  # mezzo specchio: 5 × 3,4 m
FONDO_VASCA = -7           # come il laghetto: sotto il mezzo metro il controllo dei luoghi non ci vede più un pavimento
PELO_VASCA = -1.5


def sorgente():
    """La vasca, 6 × 4 celle al posto del pavimento: scalini irregolari nella roccia e acqua calda in cui si entra. Il vapore sono
    cubi del modello, che materiali/vapore.tres fa salire."""
    m = montagna('amb_grotta_sorgente')
    orlo = rumore(1541, 12, 12)

    def quota(x, z):
        dentro = min(ACQUA_X - abs(x), ACQUA_Z - abs(z)) + (orlo(x + 100, z + 100) - 0.5) * 7
        dentro = min(dentro, (ACQUA_X + ACQUA_Z - 12 - abs(x) - abs(z)) * 0.7)  # gli angoli sono tondi
        return 0 if dentro < 0 or abs(x) > 44 or abs(z) > 28 else -3 if dentro < 5 else -5 if dentro < 10 else FONDO_VASCA
    celle = piene_di(lambda x, y, z: y < quota(x, z), (-48, 48), (-16, 0), (-32, 32), (4, 1, 4))
    masse(m, 'massa', celle, (4, 1, 4), pietra, CIMA - 16)
    togli(m, ('west', -48), ('east', 48), ('north', -32), ('south', 32))
    r = random.Random(1542)
    for i, (x, z, w, h, p) in enumerate(((-41, -25, 10, 5, 8), (-33, -29, 6, 3, 5), (41, -26, 9, 7, 9), (43, -15, 6, 3, 6), (42, 25, 8, 4, 7), (-43, 22, 7, 3, 8), (10, -29, 8, 4, 5), (1, -30, 5, 2, 4))):
        mezzi(m, f'sasso_{i + 1}', (x - w / 2, -8, z - p / 2), (x + w / 2, h, z + p / 2), SASSO, (0, r.randint(-30, 30), 0), [x, 0, z])
    m.senza_fondo('sasso')
    acqua = m.immagine('amb_grotta_acqua', 16, 16)
    toni = Toppa(16, 16, T['acqua calda'][1])
    for i in range(4):  # quattro colonne di tono, come quelle del laghetto
        toni.rett(4 * i, 0, 4, 16, T['acqua calda'][i])
    m.toppa('acqua', toni, acqua)
    for i, x in enumerate(range(-44, 44, 16)):
        for j, z in enumerate(range(-28, 28, 16)):
            solo(m, f'acqua_{i + 1}_{j + 1}', (x, PELO_VASCA - 1, z), (min(x + 16, 44), PELO_VASCA, min(z + 16, 28)), 'up', ('acqua', 0, 0))
    fumo = m.immagine('amb_grotta_vapore', 64, 32)
    m.toppa('vapore', piastrelle(64, 32, T['vapore'], 1543, 160, (2, 4)), fumo)
    for i in range(32):  # ognuno ha il suo quadretto di otto texel, da cui lo shader lo riconosce; partono da sotto il fondo
        x, z = -33 + i % 8 * 9 + r.randint(-3, 3), -20 + i // 8 * 12 + r.randint(-3, 3)
        m.cubo(f'vapore_{i + 1}', (x, -14, z), (x + r.randint(3, 6), -14 + r.randint(2, 4), z + r.randint(3, 6)), ('vapore', i % 8 * 8 + 1, i // 8 * 8 + 1))
    # Il fondo, e una cornice a ogni unità di quota: scalini di un'unità, larghi due, che il corpo sale da solo.
    m.ferma.append((-48, -16, -32, 48, FONDO_VASCA, 32))
    for i in range(-FONDO_VASCA):
        x, z = ACQUA_X - 2 * i, ACQUA_Z - 2 * i
        m.ferma += [(-48, -i - 1, -32, 48, -i, -z), (-48, -i - 1, z, 48, -i, 32), (-48, -i - 1, -z, -x, -i, z), (x, -i - 1, -z, 48, -i, z)]
    return m


# ---- le scintille del fuoco da campo --------------------------------------------------------------------------

def scintille():
    """Le scintille di un fuoco grande: cubetti mossi da materiali/scintille.tres. Le particelle fatte allo stesso modo, nella
    cascata, si vedevano nere."""
    m = Pezzo('amb_scintille', 64, 16, 'amb_scintille_emissivo')
    t = Toppa(64, 16, T['fiamma'][1])
    for i in range(16):
        t.rett(4 * i, 0, 4, 16, T['fiamma'][(1, 2, 3, 2)[i % 4]])
    m.toppa('scintilla', t)
    r = random.Random(1551)
    for i in range(16):
        x, z = -5 + i % 4 * 3 + r.randint(0, 1), -5 + i // 4 * 3 + r.randint(0, 1)
        m.cubo(f'scintilla_{i + 1}', (x, 1, z), (x + 1, 2, z + 1), ('scintilla', 4 * i + 1, 4))
    return m


PEZZI = (parete_a, parete_b, parete_media, parete_corta, angolo_dentro, angolo_fuori, pavimento, soffitto, arco, fenditura, puntello, trave, sassi,
         sbocco, giunto, sorgente, scintille)

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
RIGHE = {
    'amb_grotta_parete_a': '', 'amb_grotta_parete_b': '', 'amb_grotta_parete_media': '', 'amb_grotta_parete_corta': '', 'amb_grotta_angolo_dentro': '',
    'amb_grotta_angolo_fuori': SOLO_VISTA, 'amb_grotta_pavimento': '"blocksWalk": false, "castsShadow": false', 'amb_grotta_soffitto': '"blocksWalk": false', 'amb_grotta_arco': '',
    'amb_grotta_fenditura': '"seeThrough": true, "light": { "at": [0.1, 1.9, -0.4], "color": "#d3e2ea", "energy": 1.8, "range": 8 }',
    'amb_grotta_puntello': SOLO_VISTA, 'amb_grotta_trave': SOLO_VISTA, 'amb_grotta_sassi': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30',
    'amb_montagna_sbocco': '', 'amb_montagna_giunto': '', 'amb_grotta_sorgente': '"blocksWalk": false, "castsShadow": false',
}
# Senza lo shader: la roccia all'aperto, che è quella dei moduli accanto, e ciò che è solo di legno.
SOLO_MODELLO = {'amb_montagna_sbocco', 'amb_montagna_giunto', 'amb_grotta_trave'}


# ---- pezzi.json, la tavolozza, le scene -----------------------------------------------------------------------

def riga_pezzo(m):
    def n(v):
        return f'{round(v / 16, 4) + 0:g}'
    campi = [f'"id": "{m.nome[4:]}"', f'"{"model" if m.nome in SOLO_MODELLO else "visual"}": "{m.nome}"']
    if m.ferma:
        campi.append('"boxes": [' + ', '.join('[' + ', '.join(map(n, s)) + ']' for s in m.ferma) + ']')
    return '    { ' + ', '.join(campi + [c for c in (RIGHE[m.nome],) if c]) + ' }'


def scrivi_pezzi(modelli):
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    nuove = {m.nome[4:]: riga_pezzo(m) for m in modelli if m.nome in RIGHE}
    righe = [r for r in righe if not any(r.startswith(f'    {{ "id": "{i}",') for i in nuove)]
    dopo = next(i for i, r in enumerate(righe) if '"id": "laghetto_basso"' in r) + 1
    righe[dopo:dopo] = [r + ',' for r in nuove.values()]
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))


def tavolozza():
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = [v for v in json.load(f)['colors'] if not v['name'].startswith('grotta, ')]
    presi = {v['color'] for v in voci}
    for nome, toni in COLORI.items():
        for i, c in enumerate(toni):
            assert c not in presi, f'{c} c’è già: {nome}'
            voci.append({'color': c, 'name': f'{nome} {i + 1}'})
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


def scene():
    """Ogni pezzo di roccia di un interno prende lo shader sulla prima superficie; il legno resta com'è importato."""
    for nome in sorted(set(RIGHE) - SOLO_MODELLO - {'amb_grotta_sorgente'}):
        radice = ''.join(p.capitalize() for p in nome[4:].split('_'))
        scrivi(nome, f'''[gd_scene load_steps=3 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/{nome}.bbmodel" id="1_model"]
[ext_resource type="Material" path="res://asset/materiali/roccia_interna.tres" id="2_rock"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
surface_material_override/0 = ExtResource("2_rock")
''')
    scrivi('amb_grotta_sorgente', '''[gd_scene load_steps=9 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_grotta_sorgente.bbmodel" id="1_model"]
[ext_resource type="Material" path="res://asset/materiali/roccia_interna.tres" id="2_rock"]
[ext_resource type="Shader" path="res://asset/materiali/acqua_calda.tres" id="3_water"]
[ext_resource type="Texture2D" path="res://asset/modelli/amb_grotta_acqua.png" id="4_water_colors"]
[ext_resource type="Shader" path="res://asset/materiali/vapore.tres" id="5_steam"]
[ext_resource type="Texture2D" path="res://asset/modelli/amb_grotta_vapore.png" id="6_steam_colors"]

[sub_resource type="ShaderMaterial" id="ShaderMaterial_water"]
shader = ExtResource("3_water")
shader_parameter/colori = ExtResource("4_water_colors")

[sub_resource type="ShaderMaterial" id="ShaderMaterial_steam"]
render_priority = 1
shader = ExtResource("5_steam")
shader_parameter/colori = ExtResource("6_steam_colors")

[node name="HotSpring" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
extra_cull_margin = 2.0
surface_material_override/0 = ExtResource("2_rock")
surface_material_override/1 = SubResource("ShaderMaterial_water")
surface_material_override/2 = SubResource("ShaderMaterial_steam")
''')
    scrivi('amb_scintille', '''[gd_scene load_steps=5 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/amb_scintille.bbmodel" id="1_model"]
[ext_resource type="Shader" path="res://asset/materiali/scintille.tres" id="2_sparks"]
[ext_resource type="Texture2D" path="res://asset/modelli/amb_scintille_emissivo.png" id="3_colors"]

[sub_resource type="ShaderMaterial" id="ShaderMaterial_sparks"]
shader = ExtResource("2_sparks")
shader_parameter/colori = ExtResource("3_colors")

[node name="SparkCubes" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
cast_shadow = 0
extra_cull_margin = 2.0
surface_material_override/0 = SubResource("ShaderMaterial_sparks")
''')


def controlla(m):
    """Ciò che dicono i numeri: fino a 2,5 m da terra la roccia e le travi escono dalla linea di 2 unità al più (un angolo smussato, di quanto
    esce la sua scatola e altrettanto), e nessuna entra nel vano di 2 m di un arco."""
    if not m.nome.startswith('amb_grotta_') or m.nome in ('amb_grotta_sassi', 'amb_grotta_trave', 'amb_grotta_sorgente', 'amb_grotta_pavimento'):
        return
    quanto = 12 if m.nome.endswith('angolo_dentro') else 2.5 if m.nome.endswith('puntello') else 2
    for c in m.cubi:
        if any(c['rotation']) or c['from'][1] >= 40:
            continue
        assert c['from'][2] >= -quanto, f"{m.nome}/{c['name']}: esce di {-c['from'][2]}"
        if m.nome == 'amb_grotta_arco' and c['to'][1] > 1:
            assert c['to'][0] <= -15.25 or c['from'][0] >= 15.25, f"{m.nome}/{c['name']}: stringe il vano"


if __name__ == '__main__':
    import genera_conca_luogo
    import genera_grotta_luogo
    tavolozza()
    modelli = [pezzo() for pezzo in PEZZI]
    for modello in modelli:
        controlla(modello)
        modello.scrivi()
        misure = [(min(c['from'][i] for c in modello.cubi), max(c['to'][i] for c in modello.cubi)) for i in range(3)]
        print(f"{modello.nome}: {modello.triangoli()} triangoli, {len(modello.cubi)} cubi,", ' × '.join(f'{(b - a) / 16:.2f}' for a, b in misure), 'm,', len(modello.ferma), 'scatole')
    scrivi_pezzi(modelli)
    scene()
    genera_conca_luogo.fuoco_campo()
    genera_grotta_luogo.luogo({m.nome[4:]: m.triangoli() for m in modelli})
