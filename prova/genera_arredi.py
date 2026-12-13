"""Disegna gli arredi amb_* degli interni (SNZ-109), coi pezzi d'esterno che servono solo agli edifici grandi.

Un arredo che sta contro un muro ha il muro dalla parte di +Z e il davanti a −Z, come le torce. Uno largo più celle ha
l'origine nella prima e va verso +X. Gli attrezzi sono di genera_ambienti.py e genera_edifici.py.

    python prova/genera_arredi.py
"""
import math
import random

from genera_ambienti import T, Toppa, assi, piastrelle, venature
from genera_edifici import CHIARO, FERRO, LEGNO, PIETRA, SCURO, Pezzo, mattoni, tegole, tronchi


# Un gradino di amb_scala, in voxel: la pendenza è atan(4/5), 38,7°. genera_campioni.py ci misura la collisione.
ALZATA, PEDATA = 4, 5
# La catena di amb_capriata è rialzata: di quanti voxel sta sopra l'orlo del muro. Sotto ci passa la camera.
CATENA = 26
# Le scandole della Fucina, annerite dal fumo.
BRUNO = SCURO + T['corteccia'][2:]


class Arredo(Pezzo):
    """Un pezzo che sceglie da sé la misura della texture: la più piccola in cui le toppe stanno."""

    def __init__(self, nome, toppe, accese=None):
        misure = sorted(((16 * a, 16 * b) for a in range(1, 17) for b in range(1, 17)), key=lambda v: (v[0] * v[1], max(v)))
        for w, h in misure:
            super().__init__(nome, w, h)
            try:
                for voce, t in sorted(toppe.items(), key=lambda v: -v[1].w * v[1].h):
                    self.toppa(voce, t)
                break
            except ValueError:
                continue
        if accese:
            self.luce(16 * len(accese), 16)
            for voce, t in accese.items():
                self.toppa(voce, t, 1)


def legno(w, h, seme, toni=LEGNO):
    return venature(w, h, toni, seme)


def ferro(w, h, seme, toni=FERRO):
    return piastrelle(w, h, toni, seme, w * h // 12, (1, 4))


def stoffa(w, h, toni, seme):
    return piastrelle(w, h, toni, seme, w * h // 10, (2, 4))


def fiammella(seme):
    return piastrelle(16, 16, T['vetro acceso'], seme, 30, (1, 3))


def gambe(m, x0, x1, z0, z1, alto, toppa='scuro', lato=3):
    for i, (x, z) in enumerate(((x0, z0), (x1 - lato, z0), (x0, z1 - lato), (x1 - lato, z1 - lato))):
        m.sc(f'gamba_{i + 1}', x, 0, z, lato, alto, lato, toppa)


# ---- mobili ---------------------------------------------------------------------------------------------------

def tavolo():
    m = Arredo('amb_tavolo', {'piano': assi(32, 16, LEGNO, 601), 'legno': legno(32, 16, 602), 'scuro': legno(16, 16, 603, SCURO)})
    gambe(m, -5, 21, -4, 5, 10)
    m.sc('fascia', -4, 7.5, -3, 24, 3, 7, 'legno')
    m.sc('piano', -7, 10, -6, 30, 2, 13, {'lati': 'legno', 'up': 'piano', 'down': 'legno'})
    return m


def comodino():
    m = Arredo('amb_comodino', {'legno': legno(16, 16, 611), 'scuro': legno(16, 16, 612, SCURO), 'oro': stoffa(16, 16, T['oro'], 613)})
    gambe(m, -4.5, 4.5, -2.5, 6.5, 3)
    m.sc('cassa', -5, 2, -3, 10, 8, 10, 'legno')
    m.sc('piano', -6, 10, -4, 12, 1, 12, 'scuro')
    m.sc('cassetto', -4, 6, -3.5, 8, 3, 1, 'scuro')
    m.sc('pomo', -1, 7, -4.5, 2, 1, 1, 'oro')
    return m


def sedia():
    """Lo schienale a +Z."""
    m = Arredo('amb_sedia', {'legno': legno(16, 16, 621), 'scuro': legno(16, 16, 622, SCURO)})
    gambe(m, -4, 4, -4, 4, 7, 'scuro', 2)
    m.sc('sedile', -5, 7, -5, 10, 2, 10, 'legno')
    for i, x in enumerate((-4.5, 2.5)):
        m.sc(f'montante_{i + 1}', x, 9, 2.5, 2, 12, 2, 'scuro')
    for i, y in enumerate((12, 17)):
        m.sc(f'stecca_{i + 1}', -3.5, y, 3, 7, 3, 1, 'legno')
    return m


def sgabello():
    m = Arredo('amb_sgabello', {'legno': legno(16, 16, 631), 'scuro': legno(16, 16, 632, SCURO)})
    gambe(m, -3, 3, -3, 3, 6, 'scuro', 2)
    m.sc('sedile', -4, 6, -4, 8, 2, 8, 'legno')
    return m


def panca():
    m = Arredo('amb_panca', {'legno': legno(32, 16, 641), 'scuro': legno(16, 16, 642, SCURO)})
    for i, x in enumerate((-4, 17)):
        m.sc(f'piede_{i + 1}', x, 0, -3, 3, 6, 6, 'scuro')
    m.sc('traversa', -1, 2, -1, 18, 2, 2, 'legno')
    m.sc('sedile', -7, 6, -4, 30, 2, 8, 'legno')
    return m


def dorsi(w, h, seme):
    """Libri in piedi visti di costa."""
    r = random.Random(seme)
    t = Toppa(w, h, T['libri'][0])
    x = 0
    while x < w:
        largo, tono = r.choice((2, 2, 3)), r.choice(T['libri'])
        t.rett(x, 0, largo, h, tono)
        t.rett(x, r.choice((1, 2)), largo, 1, T['ricamo'][0])
        x += largo
    return t


def scaffale():
    """Due celle, alto 2,1 m, pieno di roba messa come viene."""
    m = Arredo('amb_scaffale', {
        'legno': legno(32, 48, 651), 'scuro': legno(32, 32, 652, SCURO), 'ferro': ferro(16, 16, 653, CHIARO), 'coccio': stoffa(16, 16, T['terracotta'], 654),
        'tela': stoffa(16, 16, T['tela'], 655), 'cuoio': stoffa(16, 16, T['cuoio'], 656), 'libri': dorsi(16, 16, 657)})
    m.sc('fondo', -7, 1, 6, 30, 32, 1, 'scuro')
    for i, x in enumerate((-8, 22)):
        m.sc(f'fianco_{i + 1}', x, 0, -2, 2, 34, 10, 'legno')
    for i, y in enumerate((2, 10, 18, 26)):
        m.sc(f'ripiano_{i + 1}', -6, y, -1.5, 28, 1, 8, 'legno')
    m.sc('cima', -8.5, 34, -2.5, 31, 1, 11, 'legno')
    for i, (x, y, z, w, h, d, quale) in enumerate((
            (-5, 3, 0, 9, 5, 5, 'legno'), (6, 3, -0.5, 6, 6, 6, 'tela'), (14, 3, 0.5, 7, 4, 5, 'ferro'),
            (-4.5, 11, 0, 4, 5, 4, 'coccio'), (1, 11, 1, 3, 4, 3, 'coccio'), (6, 11, -0.5, 9, 2, 5, 'cuoio'), (7, 13, 0, 7, 2, 4, 'tela'), (17, 11, 0.5, 4, 6, 4, 'coccio'),
            (-5, 19, 0, 7, 3, 5, 'ferro'), (4, 19, -0.5, 8, 5, 6, 'libri'), (14, 19, 1, 3, 4, 3, 'coccio'), (18.5, 19, 0, 3, 5, 3, 'ferro'),
            (-3.5, 27, 0, 11, 4, 5, 'legno'), (10, 27, 0.5, 5, 5, 5, 'tela'), (17, 27, 0, 4, 3, 4, 'cuoio'),
            (-6, 35, -1, 8, 4, 7, 'tela'), (5.5, 35, 0, 5, 5, 5, 'coccio'))):
        m.sc(f'roba_{i + 1}', x, y, z, w, h, d, quale)
    return m


def armadio():
    m = Arredo('amb_armadio', {'ante': tronchi(32, 32, LEGNO[:4], 661), 'legno': legno(32, 48, 662), 'scuro': legno(32, 16, 663, SCURO), 'oro': stoffa(16, 16, T['oro'], 664)})
    m.sc('piede', -6, 0, -2, 28, 2, 9, 'scuro')
    m.sc('cassa', -7, 2, -3, 30, 34, 11, 'legno')
    m.sc('cornice', -8, 36, -4, 32, 2, 12, 'scuro')
    for i, x in enumerate((-5.5, 8.5)):
        m.sc(f'anta_{i + 1}', x, 4, -3.5, 13, 30, 1, 'ante')
        m.sc(f'pomo_{i + 1}', x + (10 if i == 0 else 1), 18, -4.5, 2, 3, 1, 'oro')
    return m


def bancone():
    """Una cella di bancone: il cliente sta a −Z. Si affiancano."""
    m = Arredo('amb_bancone', {'assi': tronchi(16, 16, LEGNO[:4], 671), 'piano': legno(16, 16, 672, LEGNO[1:]), 'scuro': legno(16, 16, 673, SCURO)})
    m.sc('corpo', -8, 0, -4, 16, 13, 10, 'assi')
    m.sc('piano', -8, 13, -6, 16, 2, 13, 'piano')
    m.sc('zoccolo', -8, 0.5, -5, 16, 2, 1, 'scuro')
    m.sc('listello', -8, 9.5, -5, 16, 1, 1, 'scuro')
    return m


# ---- tessuti --------------------------------------------------------------------------------------------------

def motivo(w, h, toni, seme):
    """Il disegno di un tappeto: bordo ricamato, rombi in mezzo."""
    t = stoffa(w, h, toni, seme)
    for k, colore in ((2, T['ricamo'][0]), (4, toni[0])):
        t.rett(k, k, w - 2 * k, 1, colore)
        t.rett(k, h - k - 1, w - 2 * k, 1, colore)
        t.rett(k, k, 1, h - 2 * k, colore)
        t.rett(w - k - 1, k, 1, h - 2 * k, colore)
    for cx in range(12, w - 6, 12):
        for a in range(-5, 6):
            for b in range(-5, 6):
                if abs(a) + abs(b) in (2, 5):
                    t.punto(cx + a, h // 2 + b, T['ricamo'][(a + b) % 2])
    return t


def tappeto(nome, toni, seme):
    """Tre celle per due, alto un voxel."""
    m = Arredo(nome, {'sopra': motivo(48, 32, toni, seme), 'orlo': stoffa(48, 16, toni[:2], seme + 1), 'frangia': stoffa(32, 32, T['lino'], seme + 2)})
    m.sc('tappeto', -6, 0, -7, 44, 1, 30, {'lati': 'orlo', 'up': ('sopra', 2, 1), 'down': ('sopra', 2, 1)})
    for i, x in enumerate((-8, 38)):
        m.sc(f'frangia_{i + 1}', x, 0, -6, 2, 1, 28, 'frangia')
    return m


def tappeto_rosso():
    return tappeto('amb_tappeto_rosso', T['tappeto'], 681)


def tappeto_blu():
    return tappeto('amb_tappeto_blu', T['tappeto blu'], 684)


def pelle():
    """Una pelliccia stesa."""
    m = Arredo('amb_pelle', {'pelo': stoffa(32, 32, T['pelliccia'], 691), 'scuro': stoffa(16, 16, T['pelliccia'][:2], 692)})
    m.sc('corpo', -7, 0, -10, 14, 1, 20, 'pelo')
    for i, (x, z, g) in enumerate(((-12, -10, 25), (5, -10, -25), (-12, 6, -25), (5, 6, 25))):
        m.sc(f'zampa_{i + 1}', x, 0, z, 7, 1, 4, 'pelo', (0, g, 0))
    m.sc('testa', -3, 0.5, -15, 6, 2, 6, 'scuro')
    return m


def arazzo():
    """Un drappo largo una cella, con l'incudine ricamata. Sta a un metro da terra: lo alza chi lo appende."""
    t = stoffa(16, 32, T['tappeto'], 701)
    for x in (1, 14):
        t.rett(x, 0, 1, 32, T['ricamo'][0])
    for x, y, w, h in ((3, 9, 10, 3), (6, 12, 4, 3), (4, 15, 8, 2)):
        t.rett(x, y, w, h, T['ricamo'][1])
    m = Arredo('amb_arazzo', {'drappo': t, 'scuro': legno(16, 16, 702, SCURO), 'retro': stoffa(16, 32, T['tappeto'], 703)})
    m.sc('asta', -8, 28, 6, 16, 1, 1, 'scuro')
    m.sc('drappo', -7, 2, 6.5, 14, 26, 1, {'lati': 'retro', 'north': ('drappo', 1, 0), 'up': 'retro', 'down': 'retro'})
    for i, x in enumerate((-7, -2, 3)):
        m.sc(f'lembo_{i + 1}', x, 0, 6.5, 4, 2, 1, 'retro')
    return m


def quadro():
    """Colline d'autunno; l'altezza da terra la dà chi lo appende."""
    r = random.Random(711)
    t = piastrelle(16, 16, T['coperta'], 712, 20, (2, 5))
    for x in range(16):
        y = 7 + r.choice((0, 0, 1))
        t.rett(x, y - (3 if 3 < x < 9 else 1), 1, 16, T['foglie ocra'][2])
        t.rett(x, y + 2, 1, 16, T['foglie arancio'][1 + x % 2])
    t.rett(11, 2, 3, 2, T['oro'][2])
    m = Arredo('amb_quadro', {'tela': t, 'cornice': stoffa(16, 16, T['oro'][:2], 713)})
    m.sc('cornice', -8, 0, 6, 16, 12, 2, 'cornice')
    m.sc('tela', -6.5, 1.5, 5.5, 13, 9, 1, {'lati': 'cornice', 'north': ('tela', 1, 1)})
    return m


# ---- luci -----------------------------------------------------------------------------------------------------

def lampada_tavolo():
    m = Arredo('amb_lampada_tavolo', {'ferro': ferro(16, 16, 721)}, {'fiamma': fiammella(722)})
    m.sc('base', -3, 0, -3, 6, 1, 6, 'ferro')
    m.sc('vetro', -2, 1, -2, 4, 6, 4, 'fiamma')
    for i, (x, z) in enumerate(((-3, -3), (2, -3), (-3, 2), (2, 2))):
        m.sc(f'asta_{i + 1}', x, 1, z, 1, 6, 1, 'ferro')
    m.sc('tetto', -3, 7, -3, 6, 1, 6, 'ferro')
    m.sc('cima', -1.5, 8, -1.5, 3, 1, 3, 'ferro')
    m.sc('manico', -0.5, 9, -0.5, 1, 2, 1, 'ferro')
    m.socket('socket_luce', (0, 5, 0))
    return m


def lampada_soffitto():
    """Due travi in croce con quattro candele, appese: la catena arriva a 2 m sopra l'origine."""
    m = Arredo('amb_lampada_soffitto', {'ferro': ferro(16, 16, 731), 'legno': legno(32, 32, 732, SCURO), 'cera': stoffa(16, 16, T['cera'], 733)}, {'fiamma': fiammella(734)})
    for i in range(5):
        x, z = (-1, -0.5) if i % 2 else (-0.5, -1)
        m.sc(f'anello_{i + 1}', x, 12 + 4 * i, z, 2 if i % 2 else 1, 4, 1 if i % 2 else 2, 'ferro')
    m.sc('mozzo', -2, 7.5, -2, 4, 5, 4, 'ferro')
    m.sc('braccio_1', -13, 8.5, -1, 26, 2, 2, 'legno')
    m.sc('braccio_2', -1, 8, -13, 2, 2, 26, 'legno')
    for i, (x, y, z) in enumerate(((-12, 10.5, 0), (12, 10.5, 0), (0, 10, -12), (0, 10, 12))):
        m.sc(f'piatto_{i + 1}', x - 2, y, z - 2, 4, 1, 4, 'ferro')
        m.sc(f'cera_{i + 1}', x - 1, y + 1, z - 1, 2, 3, 2, 'cera')
        m.sc(f'fiamma_{i + 1}', x - 0.5, y + 4, z - 0.5, 1, 2, 1, 'fiamma')
    m.socket('socket_luce', (0, 6, 0))
    return m


def candela():
    m = Arredo('amb_candela', {'ferro': ferro(16, 16, 741), 'cera': stoffa(16, 16, T['cera'], 742)}, {'fiamma': fiammella(743)})
    m.sc('piatto', -2, 0, -2, 4, 1, 4, 'ferro')
    m.sc('cera', -1, 1, -1, 2, 3, 2, 'cera')
    m.sc('fiamma', -0.5, 4, -0.5, 1, 2, 1, 'fiamma')
    return m


def camino():
    """Tre celle, con la cappa che arriva a 5 m. Il fuoco e la luce li mette scenes/visual/amb_camino.tscn."""
    m = Arredo('amb_camino', {'pietra': mattoni(48, 32, PIETRA, 751), 'cappa': mattoni(48, 48, PIETRA, 752), 'scura': mattoni(32, 32, T['roccia scura'], 753), 'trave': legno(48, 16, 754, SCURO),
                              'corteccia': tronchi(32, 16, T['corteccia'], 755), 'cenere': piastrelle(32, 16, [FERRO[0], FERRO[1], T['fiamma'][0], FERRO[0]], 756, 70, (1, 3))})
    m.sc('base', -8, 0, -10, 48, 2, 18, 'pietra')
    m.sc('fondo', 2, 2, 5, 28, 22, 3, 'scura')
    for i, x in enumerate((-7, 30)):
        m.sc(f'spalla_{i + 1}', x, 2, -6, 9, 22, 14, 'pietra')
    m.sc('mensola', -8, 24, -8, 48, 3, 16, 'trave')
    m.sc('cappa_1', -4, 27, -5, 40, 9, 13, 'cappa')
    m.sc('cappa_2', 1, 36, -3, 30, 44, 11, 'cappa')
    m.sc('cenere', 4, 2, -4, 24, 1, 8, 'cenere')
    for i, (x, y, z, w, g) in enumerate(((7, 3, -3, 18, 6), (8, 3, 0.5, 17, -8), (9, 5, -1.5, 14, 14))):
        m.sc(f'ceppo_{i + 1}', x, y, z, w, 3, 3, 'corteccia', (0, g, 0))
    m.socket('socket_luce', (16, 12, -6))
    return m


# ---- piccoli oggetti ------------------------------------------------------------------------------------------

def tazza():
    m = Arredo('amb_tazza', {'coccio': stoffa(16, 16, T['terracotta'], 761), 'birra': stoffa(16, 16, T['oro'], 762)})
    m.sc('tazza', -1.5, 0, -1.5, 3, 3, 3, 'coccio')
    m.sc('birra', -1, 2.5, -1, 2, 1, 2, 'birra')
    m.sc('manico', 1.5, 1, -0.5, 1, 2, 1, 'coccio')
    return m


def libri():
    """Tre libri uno sull'altro e uno aperto accanto."""
    toni = T['libri']
    m = Arredo('amb_libri', {'rosso': stoffa(16, 16, [toni[0]], 771), 'verde': stoffa(16, 16, [toni[1]], 772), 'blu': stoffa(16, 16, [toni[2]], 773), 'carta': stoffa(16, 16, T['lino'], 774)})
    for i, (colore, x, z, g) in enumerate((('rosso', -6, -3, 8), ('blu', -5.5, -3, -14), ('verde', -5.5, -2.5, 20))):
        m.sc(f'libro_{i + 1}', x, 1.5 * i, z, 5, 1, 6, {'lati': 'carta', 'west': colore, 'up': colore, 'down': colore}, (0, g, 0))
    m.sc('copertina', 1, 0, -3, 7, 1, 6, 'rosso', (0, -12, 0))
    m.sc('pagine', 1.5, 0.5, -2.5, 6, 1, 5, 'carta', (0, -12, 0), [4.5, 0.5, 0])
    return m


def pane():
    m = Arredo('amb_pane', {'legno': legno(16, 16, 781), 'pane': stoffa(16, 16, T['pane'], 782), 'cacio': stoffa(16, 16, T['cera'], 783), 'lama': ferro(16, 16, 784, CHIARO)})
    m.sc('tagliere', -6, 0, -4, 12, 1, 8, 'legno')
    m.sc('pane_1', -5, 1, -3, 7, 3, 4, 'pane')
    m.sc('pane_2', -4, 3.5, -2.5, 5, 1, 3, 'pane')
    m.sc('fetta', 2.5, 1, -2.5, 1, 3, 4, 'pane', (0, 12, 0))
    m.sc('cacio', -1, 1, 1.5, 3, 2, 2, 'cacio')
    m.sc('lama', 3, 1, 1.5, 5, 1, 1, 'lama', (0, 30, 0))
    return m


def sacchi():
    m = Arredo('amb_sacchi', {'tela': stoffa(32, 16, T['tela'], 791), 'legaccio': stoffa(16, 16, T['cuoio'], 792)})
    for i, (x, z, w, alto, g) in enumerate(((-8, -1, 8, 10, 8), (0.5, 0, 7, 8, -12), (-3, -8, 8, 7, 24))):
        perno = [x + w / 2, 0, z + w / 2]
        m.sc(f'sacco_{i + 1}', x, 0, z, w, alto, w, 'tela', (0, g, 0), perno)
        m.sc(f'collo_{i + 1}', x + w / 2 - 1.5, alto, z + w / 2 - 1.5, 3, 1, 3, 'legaccio', (0, g, 0), perno)
        m.sc(f'ciuffo_{i + 1}', x + w / 2 - 2, alto + 1, z + w / 2 - 2, 4, 2, 4, 'tela', (0, g, 0), perno)
    return m


def secchio():
    m = Arredo('amb_secchio', {'doghe': tronchi(16, 16, LEGNO[:4], 801), 'ferro': ferro(16, 16, 802), 'acqua': stoffa(16, 16, T['coperta'], 803)})
    m.sc('doghe', -4, 0, -4, 8, 8, 8, 'doghe')
    m.sc('cerchio', -4.5, 5, -4.5, 9, 1, 9, 'ferro')
    m.sc('acqua', -3, 7.5, -3, 6, 1, 6, 'acqua')
    for i, x in enumerate((-5, 4)):
        m.sc(f'manico_{i + 1}', x, 6, -0.5, 1, 5, 1, 'ferro')
    m.sc('manico_3', -4, 10, -0.5, 8, 1, 1, 'ferro')
    return m


def legna():
    """Ceppi accatastati contro il muro."""
    m = Arredo('amb_legna', {'corteccia': tronchi(16, 16, T['corteccia'], 811), 'taglio': piastrelle(16, 16, LEGNO[1:], 812, 30, (1, 3))})
    d = {'lati': 'corteccia', 'north': 'taglio', 'south': 'taglio'}
    for i, (x, y, z) in enumerate(((-8, 0, -3), (-3, 0, -4), (2, 0, -2.5), (-6, 4, -3.5), (-1, 4, -2), (3.5, 4, -3), (-4, 8, -3), (1, 8, -3.5), (-2, 12, -2.5))):
        m.sc(f'ceppo_{i + 1}', x, y, z, 4, 4, 10, d)
    return m


# ---- del fabbro -----------------------------------------------------------------------------------------------

def incudine():
    m = Arredo('amb_incudine', {'ceppo': tronchi(16, 16, SCURO, 821), 'ferro': ferro(16, 16, 822), 'lama': ferro(16, 16, 823, CHIARO), 'legno': legno(16, 16, 824)})
    m.sc('ceppo', -5, 0, -5, 10, 7, 10, 'ceppo')
    m.sc('cerchio', -5.5, 4, -5.5, 11, 1, 11, 'ferro')
    m.sc('piede', -4, 7, -3.5, 8, 2, 7, 'ferro')
    m.sc('collo', -3, 9, -2.5, 6, 2, 5, 'ferro')
    m.sc('testa', -6, 11, -3, 12, 4, 6, 'lama')
    m.sc('corno', -10, 12, -2, 4, 2, 4, 'lama')
    m.sc('manico', 0, 15, -1, 6, 1, 1, 'legno', (0, 25, 0))
    m.sc('martello', -3, 15, -1.5, 3, 2, 4, 'ferro', (0, 25, 0), [3, 15.5, -0.5])
    return m


def mola():
    """La ruota per affilare, con la manovella a +X."""
    m = Arredo('amb_mola', {'pietra': ferro(16, 16, 831, PIETRA), 'lungo': legno(32, 32, 835), 'legno': legno(32, 16, 832), 'ferro': ferro(16, 16, 833), 'acqua': stoffa(16, 16, T['coperta'], 834)})
    for i, (x, z) in enumerate(((-6, -9), (3, -9), (-6, 6), (3, 6))):
        m.sc(f'gamba_{i + 1}', x, 0, z, 3, 10, 3, 'legno')
    for i, x in enumerate((-6.5, 3.5)):
        m.sc(f'longherone_{i + 1}', x, 9, -10, 3, 2, 20, 'lungo')
    m.sc('ruota_1', -1.5, 4, -5, 3, 14, 10, 'pietra')
    m.sc('ruota_2', -1, 6, -7, 2, 10, 14, 'pietra')
    m.sc('perno', -4, 10.5, -0.5, 12, 1, 1, 'ferro')
    m.sc('manovella', 8, 6.5, -1, 1, 5, 2, 'ferro')
    m.sc('pomo', 9, 6.5, -0.5, 3, 1, 1, 'legno')
    m.sc('vaschetta', -3, 2, -8, 6, 3, 16, 'ferro')
    return m


def vasca():
    """L'acqua per la tempra, due celle."""
    m = Arredo('amb_vasca', {'assi': assi(32, 16, LEGNO[:4], 841, 5), 'ferro': ferro(32, 16, 842), 'acqua': stoffa(32, 16, T['coperta'], 843), 'lama': ferro(16, 16, 844, CHIARO)})
    m.sc('fondo', -7, 0, -6, 30, 4, 12, 'assi')
    for i, z in enumerate((-6, 4)):
        m.sc(f'sponda_{i + 1}', -7, 4, z, 30, 6, 2, 'assi')
    for i, x in enumerate((-7, 21)):
        m.sc(f'testa_{i + 1}', x, 4, -4, 2, 6, 8, 'assi')
    for i, x in enumerate((-3, 17)):
        m.sc(f'fascia_{i + 1}a', x, 0.5, -6.5, 2, 9, 1, 'ferro')
        m.sc(f'fascia_{i + 1}b', x, 0.5, 5.5, 2, 9, 1, 'ferro')
    m.sc('acqua', -5, 4, -4, 26, 4, 8, 'acqua')
    m.sc('spada', 5, 5, -1, 2, 12, 1, 'lama', (0, 0, -24))
    m.sc('guardia', 3, 17, -1.5, 6, 1, 2, 'ferro', (0, 0, -24), [6, 11, -0.5])
    return m


def rastrelliera():
    """Due celle di armi in piedi contro il muro: spade, un'ascia, una mazza, una lancia."""
    m = Arredo('amb_rastrelliera', {'scuro': legno(32, 16, 851, SCURO), 'legno': legno(16, 48, 852), 'lama': ferro(16, 32, 853, CHIARO), 'ferro': ferro(16, 16, 854), 'oro': stoffa(16, 16, T['oro'], 855)})
    for i, x in enumerate((-8, 21)):
        m.sc(f'montante_{i + 1}', x, 0, 3, 3, 16, 4, 'legno')
    m.sc('base', -5, 1, -1, 26, 3, 8, 'scuro')
    m.sc('traversa', -5, 13, 4.5, 26, 2, 2, 'scuro')
    for i, (x, alto, g) in enumerate(((-3, 18, 3), (2, 21, -2), (17, 17, 4))):
        perno = [x + 1, 4, 3]
        m.sc(f'lama_{i + 1}', x, 4, 2.5, 2, alto, 1, 'lama', (4, 0, g), perno)
        m.sc(f'guardia_{i + 1}', x - 2, 4 + alto, 2, 6, 1, 2, 'oro' if i == 1 else 'ferro', (4, 0, g), perno)
        m.sc(f'impugnatura_{i + 1}', x + 0.5, 5 + alto, 2.5, 1, 4, 1, 'scuro', (4, 0, g), perno)
    m.sc('asta_ascia', 7, 4, 2.5, 1, 26, 1, 'legno', (4, 0, -3), [7.5, 4, 3])
    m.sc('ascia', 6, 24, 2, 6, 6, 2, 'lama', (4, 0, -3), [7.5, 4, 3])
    m.sc('asta_mazza', 13, 4, 2.5, 1, 18, 1, 'legno', (4, 0, 2), [13.5, 4, 3])
    m.sc('mazza', 11.5, 21, 1, 4, 5, 4, 'ferro', (4, 0, 2), [13.5, 4, 3])
    m.sc('asta_lancia', 20, 4, 1, 1, 40, 1, 'legno', (5, 0, 5), [20.5, 4, 1.5])
    m.sc('punta_lancia', 19.5, 44, 0.5, 2, 6, 2, 'lama', (5, 0, 5), [20.5, 4, 1.5])
    return m


def scudo():
    """Uno scudo tondo con due spade incrociate dietro, da appendere."""
    m = Arredo('amb_scudo', {'campo': stoffa(16, 16, T['tenda rossa'], 861), 'lama': ferro(16, 32, 862, CHIARO), 'ferro': ferro(16, 16, 863), 'oro': stoffa(16, 16, T['oro'], 864)})
    for i, g in enumerate((45, -45)):
        z = 6.5 + i / 2
        m.sc(f'lama_{i + 1}', -1, -5, z, 2, 18, 1, 'lama', (0, 0, g), [0, 6, 7])
        m.sc(f'guardia_{i + 1}', -3, -6, z - 0.5, 6, 1, 2, 'oro', (0, 0, g), [0, 6, 7])
        m.sc(f'elsa_{i + 1}', -0.5, -10, z, 1, 4, 1, 'ferro', (0, 0, g), [0, 6, 7])
    m.sc('scudo_1', -6, 2, 5, 12, 8, 1, 'campo')
    m.sc('scudo_2', -4, 0, 4.5, 8, 12, 1, 'campo')
    m.sc('umbone', -2, 4, 3.5, 4, 4, 1, 'oro')
    return m


def manichino():
    """Un'armatura sul suo sostegno."""
    m = Arredo('amb_manichino', {'legno': legno(16, 32, 871, SCURO), 'lama': ferro(16, 16, 872, CHIARO), 'ferro': ferro(16, 16, 873), 'oro': stoffa(16, 16, T['oro'], 874), 'panno': stoffa(16, 16, T['tenda rossa'], 875)})
    m.sc('piede_1', -6, 0, -1, 12, 2, 2, 'legno')
    m.sc('piede_2', -1, 0.5, -6, 2, 2, 12, 'legno')
    m.sc('palo', -1, 2.5, -1, 2, 24, 2, 'legno')
    m.sc('gonna', -4.5, 10, -3, 9, 4, 6, 'panno')
    m.sc('vita', -4, 13, -2.5, 8, 3, 5, 'ferro')
    m.sc('petto', -5, 16, -3, 10, 7, 6, 'lama')
    m.sc('fregio', -1, 17, -3.5, 2, 5, 1, 'oro')
    for i, x in enumerate((-9, 5)):
        m.sc(f'spalla_{i + 1}', x, 20, -3.5, 4, 4, 7, 'lama')
        m.sc(f'braccio_{i + 1}', x + 0.5, 14, -2, 3, 6, 4, 'ferro')
    m.sc('elmo', -3.5, 25, -3.5, 7, 7, 7, 'lama')
    m.sc('fessura', -2.5, 28, -4, 5, 1, 1, 'ferro')
    m.sc('cresta', -0.5, 31.5, -3, 1, 3, 7, 'panno')
    return m


def botte_lance():
    """Un barile aperto pieno di lance e bastoni."""
    m = Arredo('amb_botte_lance', {'doghe': tronchi(16, 16, LEGNO[:4], 881), 'ferro': ferro(16, 16, 882), 'dentro': legno(16, 16, 883, SCURO), 'asta': legno(16, 48, 884), 'lama': ferro(16, 16, 885, CHIARO)})
    m.sc('doghe', -5, 0, -5, 10, 13, 10, {'lati': 'doghe', 'up': 'dentro', 'down': 'doghe'})
    for i, y in enumerate((2, 10)):
        m.sc(f'cerchio_{i + 1}', -5.5, y, -5.5, 11, 1, 11, 'ferro')
    for i, (x, z, alto, gx, gz) in enumerate(((-3, -2, 34, 5, 7), (1, 1, 38, -4, -5), (2, -3, 30, 7, -9), (-2, 2, 26, -8, 4))):
        perno = [x + 0.5, 6, z + 0.5]
        m.sc(f'asta_{i + 1}', x, 6, z, 1, alto, 1, 'asta', (gx, 0, gz), perno)
        if i < 3:
            m.sc(f'punta_{i + 1}', x - 0.5, 6 + alto, z - 0.5, 2, 5, 2, 'lama', (gx, 0, gz), perno)
    return m


def attrezzi():
    """La tavola degli attrezzi, da appendere: martelli, tenaglie, una lima."""
    m = Arredo('amb_attrezzi', {'tavola': legno(32, 16, 891, SCURO), 'legno': legno(16, 16, 892), 'ferro': ferro(16, 16, 893), 'lama': ferro(16, 16, 894, CHIARO)})
    m.sc('tavola', -7, 0, 7, 30, 14, 1, 'tavola')
    for i, (x, y, alto) in enumerate(((-4, 2, 8), (2, 3, 7))):
        m.sc(f'manico_{i + 1}', x, y, 6, 1, alto, 1, 'legno')
        m.sc(f'martello_{i + 1}', x - 1.5, y + alto, 5.5, 4, 2, 2, 'ferro')
    for i, (x, g) in enumerate(((9, 8), (11, -8))):
        m.sc(f'tenaglia_{i + 1}', x, 2, 6, 1, 10, 1, 'ferro', (0, 0, g))
    m.sc('lima', 15, 4, 6, 2, 8, 1, 'lama')
    m.sc('lima_manico', 15.5, 1, 6, 1, 3, 1, 'legno')
    m.sc('sega', 18, 8, 6, 4, 3, 1, 'lama')
    m.sc('sega_manico', 18.5, 11, 5.5, 2, 2, 2, 'legno')
    return m


def lingotti():
    m = Arredo('amb_lingotti', {'ferro': ferro(16, 16, 901, CHIARO), 'rame': stoffa(16, 16, T['rame'], 902), 'legno': legno(16, 16, 903)})
    m.sc('asse', -7, 0, -5, 14, 1, 11, 'legno')
    for i, (x, y, z, g, quale) in enumerate(((-6, 1, -4, 0, 'ferro'), (-1.5, 1, -4, 0, 'ferro'), (3, 1, -3.5, 6, 'rame'), (-4, 3, -3.5, 0, 'ferro'), (0.5, 3, -4, -5, 'rame'))):
        m.sc(f'lingotto_{i + 1}', x, y, z, 4, 2, 8, quale, (0, g, 0))
    return m


def elmo():
    m = Arredo('amb_elmo', {'lama': ferro(16, 16, 911, CHIARO), 'ferro': ferro(16, 16, 912), 'oro': stoffa(16, 16, T['oro'], 913)})
    m.sc('elmo', -3.5, 0, -3.5, 7, 6, 7, 'lama')
    m.sc('cupola', -2.5, 6, -2.5, 5, 1, 5, 'lama')
    m.sc('fessura', -2.5, 3, -4, 5, 1, 1, 'ferro')
    m.sc('naso', -0.5, 1, -4.5, 1, 5, 1, 'oro')
    return m


def spada():
    """Una spada posata su un piano, la punta a +X."""
    m = Arredo('amb_spada', {'lama': ferro(16, 16, 921, CHIARO), 'cuoio': stoffa(16, 16, T['cuoio'], 922), 'oro': stoffa(16, 16, T['oro'], 923)})
    m.sc('lama', -3, 0, -1, 14, 1, 2, 'lama')
    m.sc('guardia', -4, 0, -3, 1, 2, 6, 'oro')
    m.sc('impugnatura', -8, 0.5, -0.5, 4, 1, 1, 'cuoio')
    m.sc('pomo', -9, 0, -1, 1, 2, 2, 'oro')
    return m


# ---- soppalco -------------------------------------------------------------------------------------------------

def soppalco():
    """Una cella di solaio sottile: si cammina sulla faccia di sopra (y = 1 m), i travetti vanno lungo X."""
    m = Arredo('amb_soppalco', {'assi': assi(16, 16, LEGNO, 1001), 'legno': legno(16, 16, 1002), 'scuro': legno(16, 16, 1003, SCURO)})
    m.sc('assi', -8, 14, -8, 16, 2, 16, {'lati': 'legno', 'up': 'assi', 'down': 'legno'})
    m.sc('travetto', -8, 10, -2, 16, 4, 4, 'scuro')
    return m


def scala():
    """Una scala intera fino a un soppalco a 4,5 m: 18 gradini larghi due celle, che salgono verso −Z. L'origine è nella cella in
    cima, quella con la x più piccola; il corrimano è dalla parte di +X, l'altro fianco sta contro il muro. La rampa su cui si
    cammina e il parapetto sono in pezzi.json, con le stesse misure."""
    gradini = 18
    m = Arredo('amb_scala', {'assi': assi(48, 16, LEGNO, 1011), 'legno': legno(48, 16, 1012), 'scuro': legno(16, 32, 1013, SCURO)})
    lungo = round(math.hypot(2 * ALZATA, 2 * PEDATA) + 1)
    for i in range(gradini):
        alto, dietro = ALZATA * i, -8 + PEDATA * (gradini - 1 - i)
        m.sc(f'gradino_{i + 1}', -8, alto - ALZATA, dietro, 32, 2 * ALZATA, PEDATA, {'lati': 'legno', 'up': 'assi', 'down': 'legno'})
        if i % 2 == 0:
            m.sc(f'colonnina_{i // 2 + 1}', 21.5, alto + ALZATA, dietro + 1.5, 2, 15, 2, 'scuro')
            mezzo = [22.5, alto + 15 + 2 * ALZATA, dietro]
            m.sc(f'corrimano_{i // 2 + 1}', 21, mezzo[1] - 1, round(2 * (dietro - lungo / 2)) / 2, 3, 2, lungo, 'scuro', (round(math.degrees(math.atan2(ALZATA, PEDATA)), 3), 0, 0), mezzo)
    return m


def ringhiera():
    """Una cella di ringhiera alta 1 m, lungo X, sull'orlo del soppalco: la fascia in basso copre le teste dei travetti."""
    m = Arredo('amb_ringhiera', {'legno': legno(16, 16, 1021), 'scuro': legno(16, 16, 1022, SCURO)})
    m.sc('fascia', -8, -6.5, -1, 16, 8, 2, 'scuro')
    for i, x in enumerate((-7, 1)):
        m.sc(f'colonnina_{i + 1}', x, 1.5, -1.5, 2, 12, 3, 'scuro')
    m.sc('corrente', -8, 7, -0.5, 16, 1, 1, 'legno')
    m.sc('corrimano', -8, 13.5, -2, 16, 2, 4, 'legno')
    return m


def colonna():
    """Regge l'orlo del soppalco: un palo alto fino ai travetti, con lo zoccolo di pietra e le due saette."""
    m = Arredo('amb_colonna', {'palo': legno(32, 64, 1071, SCURO), 'legno': legno(48, 16, 1072, SCURO), 'pietra': mattoni(48, 16, PIETRA, 1073)})
    m.sc('zoccolo', -4.5, 0, -4.5, 9, 6, 9, 'pietra')
    m.sc('palo', -3, 6, -3, 6, 56, 6, 'palo')
    m.sc('mensola', -16, 62, -3.5, 32, 4, 7, 'legno')
    for i, x in enumerate((-7, 7)):
        m.sc(f'saetta_{i + 1}', x - 8, 53, -2, 16, 3, 4, 'legno', (0, 0, -45 if x < 0 else 45), [x, 54.5, 0])
    return m


def letto_grande():
    """Un letto vero, a due cuscini: largo 1,6 m, la testata a −Z, i piedi a z = 26."""
    m = Arredo('amb_letto_grande', {'assi': tronchi(32, 32, LEGNO[:4], 1031), 'legno': legno(48, 48, 1032), 'lino': stoffa(32, 32, T['lino'], 1033), 'coperta': stoffa(48, 32, T['tenda rossa'], 1034),
                                    'orlo': stoffa(32, 16, T['ricamo'], 1035), 'pelo': stoffa(32, 16, T['pelliccia'], 1036)})
    for i, (x, z, alto) in enumerate(((-14, -8, 24), (11, -8, 24), (-14, 23, 13), (11, 23, 13))):
        m.sc(f'palo_{i + 1}', x, 0, z, 3, alto, 3, 'legno')
    m.sc('testata', -11, 3, -7.5, 22, 18, 2, 'assi')
    m.sc('pediera', -11, 3, 23.5, 22, 8, 2, 'assi')
    for i, x in enumerate((-13.5, 11.5)):
        m.sc(f'sponda_{i + 1}', x, 3, -5, 2, 4, 28, 'legno')
    m.sc('materasso', -11, 4, -5.5, 22, 5, 29, 'lino')
    for i, (x, g) in enumerate(((-10, 4), (1, -6))):
        m.sc(f'cuscino_{i + 1}', x, 9, -4.5, 9, 3, 6, 'lino', (0, g, 0))
    m.sc('coperta', -12, 6.5, 5, 24, 4, 17, 'coperta')
    m.sc('orlo', -12.5, 7, 3.5, 25, 4, 3, 'orlo')
    m.sc('pelliccia', -12.5, 7.5, 14.5, 25, 4, 7, 'pelo')
    return m


def specchio():
    """Uno specchio in piedi, alto 1,8 m: il dietro a +Z."""
    t = piastrelle(16, 32, T['ferro chiaro'][1:], 1041, 20, (2, 4))
    for k in range(9):
        t.rett(1 + k, 14 - k, 2, 1, T['lino'][-1])
        t.rett(3 + k, 24 - k, 1, 1, T['lino'][-1])
    m = Arredo('amb_specchio', {'vetro': t, 'legno': legno(16, 32, 1042, SCURO), 'oro': stoffa(16, 16, T['oro'], 1043)})
    for i, x in enumerate((-7, 5)):
        m.sc(f'piede_{i + 1}', x, 0, -3, 2, 2, 8, 'legno')
        m.sc(f'montante_{i + 1}', x, 2, 0, 2, 26, 2, 'legno')
    m.sc('fondo', -5, 3, 0.5, 10, 24, 1, 'legno')
    m.sc('vetro', -5, 3, -0.5, 10, 24, 1, {'lati': 'legno', 'north': ('vetro', 2, 2)})
    m.sc('cima', -6, 28, -0.5, 12, 2, 3, 'oro')
    return m


def canna():
    """La cappa di amb_camino che continua in su, per 1,4 m: si posa nello stesso posto, più in alto."""
    m = Arredo('amb_camino_canna', {'cappa': mattoni(48, 32, PIETRA, 1051)})
    m.sc('cappa', 1, 0, -3, 30, 22, 11, 'cappa')
    return m


def catena():
    """1,1 m di catena, per appendere più in basso amb_lampada_soffitto."""
    m = Arredo('amb_catena', {'ferro': ferro(16, 16, 1061)})
    for i in range(6):
        x, z = (-1, -0.5) if i % 2 else (-0.5, -1)
        m.sc(f'anello_{i + 1}', x, 3 * i, z, 2 if i % 2 else 1, 3, 1 if i % 2 else 2, 'ferro')
    return m


# ---- esterno --------------------------------------------------------------------------------------------------

def falda(nome, toni, seme):
    """Una falda bassa: una cella per due, sale di 1 m in 2 m verso +Z; l'origine è nella cella più bassa. È sottile: da
    dentro si vedono le assi, che salgono con lei. Fra il muro e la falda sta amb_timpano_legno."""
    m = Arredo(nome, {'tegole': tegole(32, 16, toni, seme), 'fianco': tronchi(32, 16, SCURO, 932), 'sotto': legno(16, 16, 933)})
    for i in range(4):
        m.sc(f'fila_{i + 1}', -8, 4 * i - 4, -8 + 8 * i, 16, 8, 8, {'lati': 'fianco', 'north': 'tegole', 'up': 'tegole', 'down': 'sotto'})
    return m


def tetto_ardesia():
    return falda('amb_tetto_ardesia', T['ardesia'], 931)


def tetto_verde():
    return falda('amb_tetto_verde', T['tegole verdi'], 1101)


def falda_ripida(nome, toni, seme):
    """Una falda a 45°: una cella per due, sale di 2 m in 2 m verso +Z; l'origine è nella cella più bassa. È piena quanto basta a
    chiudere da sé contro i muri di testa, senza timpano; da dentro si vedono le assi."""
    m = Arredo(nome, {'tegole': tegole(32, 32, toni, seme), 'fianco': tronchi(32, 16, SCURO, seme + 1), 'sotto': legno(16, 16, seme + 2)})
    for i in range(4):
        m.sc(f'fila_{i + 1}', -8, 8 * i - 8, -9 + 8 * i, 16, 16, 8, {'lati': 'fianco', 'north': 'tegole', 'up': 'tegole', 'down': 'sotto'})
    return m


def tetto_rosso():
    return falda_ripida('amb_tetto_rosso', T['tegole'], 1501)


def tetto_viola():
    return falda_ripida('amb_tetto_viola', T['tegole viola'], 1511)


def tetto_bruno():
    return falda('amb_tetto_bruno', BRUNO, 1521)


def timpano():
    """Chiude lo spazio fra il muro e la falda di amb_tetto_ardesia: si posa negli stessi posti."""
    m = Arredo('amb_timpano_legno', {'assi': tronchi(32, 16, SCURO, 934), 'sotto': legno(16, 16, 935, SCURO)})
    for i in range(1, 4):
        m.sc(f'gradino_{i}', -8, 0, -8 + 8 * i, 16, 4 * i, 8, {'lati': 'assi', 'up': 'sotto', 'down': 'sotto'})
    return m


def capriata():
    """Regge il tetto a vista: 12 m fra i due muri, lungo X, con la catena rialzata, che lascia libero ciò che sta sotto. I
    puntoni poggiano su due mensole. L'origine è a metà, sull'orlo del muro."""
    m = Arredo('amb_capriata', {'lungo': legno(112, 16, 938, SCURO), 'testa': legno(16, 64, 939, SCURO)})
    m.sc('catena', -55, CATENA, -2, 110, 5, 4, 'lungo')
    m.sc('monaco', -3, CATENA + 5, -2, 6, 47 - CATENA, 4, 'testa')
    for i, x in enumerate((-48, 48)):
        m.sc(f'mensola_{i + 1}a', -96 if x < 0 else 84, 0, -3, 12, 5, 6, 'testa')
        m.sc(f'mensola_{i + 1}b', -96 if x < 0 else 90, -6, -2, 6, 6, 4, 'testa')
        m.sc(f'puntone_{i + 1}', x - 53.5, 29.5, -2.5, 107, 5, 5, 'lungo', (0, 0, 26.565 if x < 0 else -26.565), [x, 32, 0])
        m.sc(f'saetta_{i + 1}', -16.5 if x < 0 else 4.5, 36, -1.5, 12, 3, 3, 'testa', (0, 0, -45 if x < 0 else 45), [-10.5 if x < 0 else 10.5, 37.5, 0])
    return m


def mezza_capriata():
    """Metà di amb_capriata, per la falda che finisce contro il muro sotto il colmo: dal muro (−X) fin lì, lunga 6 m."""
    m = Arredo('amb_mezza_capriata', {'lungo': legno(112, 16, 938, SCURO), 'testa': legno(16, 64, 939, SCURO)})
    m.sc('catena', -55, CATENA, -2, 39, 5, 4, 'lungo')
    m.sc('mensola_1', -96, 0, -3, 12, 5, 6, 'testa')
    m.sc('mensola_2', -96, -6, -2, 6, 6, 4, 'testa')
    m.sc('puntone', -101.5, 29.5, -2.5, 102, 5, 5, 'lungo', (0, 0, 26.565), [-48, 32, 0])
    m.sc('saetta', -36.5, 33, -1.5, 14, 3, 3, 'testa', (0, 0, 45), [-30.5, 34.5, 0])
    return m


def finestra(nome, basso):
    """Un'apertura vera larga due celle, in un muro alto due: il vano comincia `basso` voxel sopra l'origine, è alto 1,1 m e ci
    si vede attraverso. L'esterno è a −Z. Il vetro è un pezzo a parte, amb_finestra_vetro, `basso` voxel più su."""
    m = Arredo(nome, {'muro': piastrelle(48, 32, T['intonaco'][1:], 981, 110, (2, 5)), 'legno': legno(48, 32, 982, SCURO)})
    if basso:
        m.sc('muro_sotto', -8, 0, -8, 32, basso, 16, 'muro')
    m.sc('muro_sopra', -8, basso + 20, -8, 32, 12 - basso, 16, 'muro')
    m.sc('davanzale', -8, basso, -9, 32, 1, 18, 'legno')
    m.sc('architrave', -8, basso + 18, -8.5, 32, 2, 17, 'legno')
    for i, x in enumerate((-8, 22)):
        m.sc(f'spalla_{i + 1}', x, basso + 1, -8.5, 2, 17, 17, 'legno')
    m.sc('montante', 7.5, basso + 1, -1, 1, 17, 2, 'legno')
    m.sc('traversa', -6, basso + 13.5, -0.5, 28, 1, 1, 'legno')
    return m


def finestra_bassa():
    return finestra('amb_finestra', 0)


def finestra_alta():
    return finestra('amb_finestra_alta', 8)


def vetro():
    """Il vetro di amb_finestra: due facce sole. Lo disegna materiali/vetro.tres: vicino non si vede, lontano è giallo caldo."""
    m = Arredo('amb_finestra_vetro', {'vetro': piastrelle(32, 32, T['vetro acceso'], 985, 40, (2, 5))})
    m.sc('vetro', -6, 1, 1, 28, 17, 1, {'lati': ('vetro', 0, 0), 'up': ('vetro', 0, 0), 'down': ('vetro', 0, 0)})
    for lato in ('east', 'west', 'up', 'down'):
        m.cubi[0]['faces'][lato] = {'texture': None, 'uv': [0, 0, 0, 0]}
    return m


def colmo_ardesia():
    return colmo('amb_tetto_ardesia_colmo', T['ardesia'], 936)


def colmo_verde():
    return colmo('amb_tetto_verde_colmo', T['tegole verdi'], 1102)


def colmo_viola():
    return colmo('amb_tetto_viola_colmo', T['tegole viola'], 1512)


def colmo_bruno():
    return colmo('amb_tetto_bruno_colmo', BRUNO, 1522)


def colmo(nome, toni, seme):
    m = Arredo(nome, {'tegole': tegole(16, 16, toni, seme), 'sotto': legno(16, 16, 937, SCURO)})
    m.sc('colmo_1', -8, 0, -5, 16, 2, 10, {'lati': 'tegole', 'up': 'tegole', 'down': 'sotto'})
    m.sc('colmo_2', -8, 2, -3, 16, 2, 6, {'lati': 'tegole', 'up': 'tegole', 'down': 'sotto'})
    return m


def comignolo():
    """Il camino fuori dal tetto, alto 2 m; sotto si continua con amb_muro_pietra_chiara."""
    m = Arredo('amb_comignolo', {'pietra': mattoni(32, 32, PIETRA, 941), 'scura': mattoni(32, 16, T['roccia scura'], 942)})
    m.sc('canna', -7, 0, -7, 14, 25, 14, 'pietra')
    m.sc('orlo', -8, 23, -8, 16, 3, 16, 'pietra')
    for i, (x, z) in enumerate(((-6.5, -6.5), (3.5, -6.5), (-6.5, 3.5), (3.5, 3.5))):
        m.sc(f'piedino_{i + 1}', x, 26, z, 3, 4, 3, 'scura')
    m.sc('cappello', -8, 30, -8, 16, 2, 16, 'pietra')
    return m


def camino_grande():
    """Il camino della Fucina: due celle per due, alto 4,5 m, l'origine nel mezzo. Si infila nel colmo, sopra la forgia."""
    m = Arredo('amb_camino_grande', {'pietra': mattoni(48, 64, PIETRA, 1531), 'scura': mattoni(48, 32, T['roccia scura'], 1532)})
    m.sc('canna_1', -15, 0, -15, 30, 31, 30, 'pietra')
    m.sc('risega', -16, 30, -16, 32, 4, 32, 'scura')
    m.sc('canna_2', -12, 34, -12, 24, 22, 24, 'pietra')
    m.sc('orlo', -14, 54, -14, 28, 4, 28, 'scura')
    for i, (x, z) in enumerate(((-12, -12), (7, -12), (-12, 7), (7, 7))):
        m.sc(f'piedino_{i + 1}', x, 58, z, 5, 8, 5, 'pietra')
    m.sc('cappello_1', -14, 66, -14, 28, 3, 28, 'scura')
    m.sc('cappello_2', -9, 69, -9, 18, 3, 18, 'pietra')
    return m


def pilastro():
    """Una cella di palo di legno, per tettoie e portici."""
    m = Arredo('amb_pilastro_legno', {'palo': tronchi(32, 16, SCURO, 951)})
    m.sc('palo', -3, 0, -3, 6, 16, 6, 'palo')
    return m


def trave():
    """Una cella di trave a vista, in alto nella cella; va lungo X."""
    m = Arredo('amb_trave', {'legno': legno(16, 16, 961, SCURO)})
    m.sc('trave', -8, 10, -3, 16, 6, 6, 'legno')
    return m


def tavola_insegna(nome, altre):
    """Appesa a un braccio che esce dal muro a +Z; il disegno, che ci mette chi la chiama, si vede dai due lati. Niente testo."""
    m = Arredo(nome, {'scuro': legno(32, 32, 971, SCURO), 'chiaro': legno(32, 32, 972, LEGNO[1:]), 'ferro': ferro(32, 16, 973), **altre})
    m.sc('braccio', -1, 27, -24, 2, 2, 32, 'scuro')
    m.sc('puntone', -1, 18, 6, 2, 9, 2, 'scuro')
    for i, z in enumerate((-19, -5)):
        m.sc(f'catena_{i + 1}', -0.5, 22, z, 1, 5, 1, 'ferro')
    m.sc('cornice', -1, 4, -22, 2, 18, 20, 'scuro')
    m.sc('fondo', -1.5, 5.5, -20.5, 3, 15, 17, 'chiaro')
    return m


def insegna_fabbro():
    """Un'incudine."""
    m = tavola_insegna('amb_insegna_fabbro', {})
    for i, (y, z, h, d) in enumerate(((7, -16, 2, 8), (9, -14, 4, 4), (13, -18.5, 4, 12))):
        m.sc(f'segno_{i + 1}', -2.5, y, z, 5, h, d, 'ferro')
    return m


PEZZI = (tavolo, comodino, sedia, sgabello, panca, scaffale, armadio, bancone, tappeto_rosso, tappeto_blu, pelle, arazzo, quadro,
         lampada_tavolo, lampada_soffitto, candela, camino, tazza, libri, pane, sacchi, secchio, legna,
         incudine, mola, vasca, rastrelliera, scudo, manichino, botte_lance, attrezzi, lingotti, elmo, spada,
         soppalco, scala, ringhiera, colonna, letto_grande, specchio, canna, catena,
         finestra_bassa, finestra_alta, vetro, timpano, capriata, mezza_capriata, tetto_ardesia, colmo_ardesia, tetto_verde, colmo_verde,
         tetto_rosso, tetto_viola, colmo_viola, tetto_bruno, colmo_bruno, comignolo, camino_grande, pilastro, trave, insegna_fabbro)


if __name__ == '__main__':
    for pezzo in PEZZI:
        modello = pezzo()
        modello.scrivi()
        print(modello.nome, 12 * len(modello.cubi), 'triangoli')
