"""Disegna i pezzi della città grande (SNZ-157): fontana, case a schiera, torre di guardia, i pezzi della Gilda, scalinata e
rampa coi loro fianchi, i cigli fra le quote, i parapetti e la lanterna di strada. Le misure sono quelle della pianta
approvata (SNZ-141, docs/proposte/CITTA-GRANDE-PIANTA.md §7).

Gli attrezzi sono di genera_ambienti.py, genera_edifici.py, genera_arredi.py e genera_roccia.py; i colori dell'acqua di
genera_conca.py. Scrive i modelli e i PNG in gioco/asset/modelli, i colori «città grande, …» in tavolozza.json, le righe dei
suoi pezzi in gioco/dati/pezzi.json (dopo `torcia_palo`) e la scena della fontana in gioco/scenes/visual/. Tocca solo le sue
righe: le altre restano dove sono. Si rilancia uguale. Dopo: strumenti/verifica_modelli --correggi.
Riscrive i pezzi da capo: chi ne ritocca uno in Blockbench lo toglie prima da PEZZI.

Una cella è 16 unità, 1 m. Chi si posa contro un muro ha il muro a +Z; case e torre hanno il fronte a +Z (a sud, a 0 gradi)
e l'origine a metà del fronte; scalinata e rampa salgono verso −Z (verso nord, a 0 gradi), con l'origine nella cella in cima
più a ovest, come amb_scala.

    python prova/genera_citta.py
"""
import json
import math
import os
import random

import genera_ambienti
from genera_ambienti import CARTELLA, LATI, T, Toppa, piastrelle, venature
import genera_conca  # noqa: F401  (mette in T i colori dell'acqua e del fondale)
from genera_edifici import FERRO, INTONACO, LEGNO, PIETRA, SCURO, mattoni, tegole, tronchi
from genera_arredi import Arredo, ferro, fiammella, legno, stoffa, tavola_insegna
from genera_roccia import grana

GIOCO = os.path.join(CARTELLA, '..', '..')
COLORI = {
    'città grande, intonaco ocra': ['#a88a5c', '#bb9c6a', '#c9ab78', '#d6ba88', '#e2c99a'],
    'città grande, intonaco rosa': ['#a8857a', '#bb978b', '#c9a699', '#d6b5a8', '#e2c4b8'],
}
T.update({nome.split(', ')[1]: [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in toni] for nome, toni in COLORI.items()})

NIENTE = {'texture': None, 'uv': [0, 0, 0, 0]}


class Caso(random.Random):
    """Il caso dei ritagli: un cubo a mezzi voxel ha le misure in virgola (3.0), che randint di Python 3.12 e seguenti non
    prende più. Con gli interi dà gli stessi numeri di random.Random."""

    def randint(self, a, b):
        return super().randint(int(a), int(b))


_nuovo = genera_ambienti.Modello.__init__


def _con_caso(self, nome, largo, alto):
    _nuovo(self, nome, largo, alto)
    self.r = Caso(nome)


genera_ambienti.Modello.__init__ = _con_caso   # solo in questo processo: gli altri generatori restano come sono
ROCCIA = T['roccia']
# I cigli: pietre grosse della roccia del campo, le fughe scure della pietra delle mura.
FUGA = PIETRA[0]


def vuote(m, *lati):
    """Toglie le facce che nessuno vede all'ultimo cubo."""
    for lato in lati:
        m.cubi[-1]['faces'][lato] = dict(NIENTE)


def mondo(m, nome, da, a, toppa, rif, vuoti=()):
    """Un cubo che prende la texture dal posto: i cubi dello stesso muro (`rif`, il suo ingombro) combaciano, e i corsi delle
    pietre stanno alla stessa altezza in tutti i pezzi."""
    (x0, y0, z0), (x1, y1, z1) = da, a
    (r0, r1) = rif

    def posto(lato):
        if lato in ('up', 'down'):
            return (toppa, x0 - r0[0], z0 - r0[2])
        u = {'south': x0 - r0[0], 'north': r1[0] - x1, 'west': z0 - r0[2], 'east': r1[2] - z1}[lato]
        return (toppa, u, r1[1] - y1)
    m.cubo(nome, da, a, {lato: (toppa, 0, 0) if lato in vuoti else posto(lato) for lato in LATI})
    vuote(m, *vuoti)


# ---- toppe ----------------------------------------------------------------------------------------------------

def blocchi(w, h, seme):
    """Pietre grosse a corsi di mezzo metro, con la grana della roccia (genera_roccia) e la luce sul filo di sopra. Ogni 16
    texel il disegno ricomincia uguale nelle fughe: le celle accostate, girate come si vuole, combaciano."""
    t = grana(w, h, ROCCIA, seme, giro=w if w % 32 == 0 else None)
    for y in range(h):
        corso = (y % 16) // 8
        for x in range(w):
            if y % 8 == 7 or (x % 16 in ((9, 15) if corso == 0 else (4,))):
                t.punto(x, y, FUGA)
            elif y % 8 == 0:
                t.punto(x, y, ROCCIA[4] if (x + y) % 3 else ROCCIA[3])
    return t


def intonaco(w, h, toni, seme):
    return piastrelle(w, h, toni[1:], seme, w * h // 11, (2, 5))


def finestra_toppa(seme):
    """La finestra chiusa, 12 × 16 nell'angolo: telaio scuro, vetri scuri a quattro luci, un riflesso."""
    a = T['ardesia']
    t = Toppa(16, 16, SCURO[0])
    t.rett(1, 1, 10, 14, a[1])
    t.rett(2, 2, 3, 4, a[2])
    t.rett(7, 9, 3, 4, a[2])
    t.rett(2, 2, 1, 2, a[4])
    t.rett(5, 1, 2, 14, SCURO[1])
    t.rett(1, 7, 10, 2, SCURO[1])
    return t


def persiana(toni, seme):
    """Le stecche di una persiana aperta, larga 4."""
    r = random.Random(seme)
    t = Toppa(16, 16, toni[1])
    for y in range(0, 16, 2):
        t.rett(0, y, 16, 1, toni[r.choice((1, 2))])
        t.rett(0, y + 1, 16, 1, toni[0])
    return t


def porta_toppa(seme):
    """Un uscio di assi in piedi con due bandelle e l'anello, 16 × 30 nell'angolo."""
    t = tronchi(16, 32, LEGNO[:4], seme)
    for y in (5, 23):
        t.rett(0, y, 12, 2, FERRO[1])
        t.rett(0, y, 12, 1, FERRO[2])
    t.rett(12, 14, 2, 3, T['oro'][1])
    t.rett(12, 14, 1, 1, T['oro'][2])
    return t


def carta(seme):
    """Gli avvisi della bacheca: carta chiara, righe d'inchiostro, un sigillo rosso."""
    r = random.Random(seme)
    t = piastrelle(32, 16, T['lino'] + T['cera'], seme, 40, (1, 3))
    for x0 in range(0, 32, 8):
        for y in range(2, 15, 2):
            t.rett(x0 + 1, y, r.randint(3, 6), 1, T['ferro'][1])
        t.rett(x0 + 5, 12, 2, 2, T['tenda rossa'][1])
    return t


def stemma(t, x, y, colore, bordo):
    """Lo stemma della Gilda, 12 × 16: uno scudo con la spada in piedi e l'elsa d'oro."""
    o, f = T['oro'], T['ferro chiaro']
    t.rett(x, y, 12, 11, bordo)
    t.rett(x + 1, y + 1, 10, 10, colore)
    for k in range(4):
        t.rett(x + 1 + k, y + 11 + k, 10 - 2 * k, 1, bordo)
        t.rett(x + 2 + k, y + 11 + k, 8 - 2 * k, 1, colore)
    t.rett(x + 5, y + 1, 2, 12, f[2])
    t.rett(x + 6, y + 1, 1, 12, f[3])
    t.rett(x + 2, y + 4, 8, 2, o[1])
    t.rett(x + 5, y, 2, 2, o[2])


# ---- scalinata, rampa e fianchi -------------------------------------------------------------------------------

ALZATE, ALZATA, PEDATA = 16, 3, 6          # scalinata_larga: 16 alzate di 3/16, pedate di 6/16 m: 26,6°
LARGA, LUNGA = 80, 96                     # 5 m per 6 m


def scalinata_larga():
    """La scalinata larga 5 m che sale di 3 m in 6 verso −Z: i gradini sono disegnati, la collisione è la rampa di pezzi.json.
    L'origine è nella cella in cima più a ovest; si posa sul piano di sotto."""
    m = Arredo('amb_scalinata_larga', {'pedata': piastrelle(80, 16, ROCCIA[2:], 1601, 140, (2, 5)),
                                        'alzata': piastrelle(80, 48, ROCCIA[:3], 1602, 420, (2, 4)),
                                        'fianco': blocchi(96, 48, 1603)})
    rif = ((-8, 0, -8), (72, 48, 88))
    for k in range(ALZATE):
        z1 = 88 - PEDATA * k
        alto = ALZATA * (k + 1)
        m.cubo(f'gradino_{k + 1}', (-8, 0, z1 - PEDATA), (72, alto, z1),
               {'north': 'alzata', 'south': ('alzata', 0, 0), 'up': 'pedata', 'down': 'pedata',
                'west': ('fianco', z1 - PEDATA + 8, 48 - alto), 'east': ('fianco', 88 - z1, 48 - alto)})
        vuote(m, 'down', *(('north',) if k < ALZATE - 1 else ()))
    m.rampa = (-8, 0, -8, 72, 48, 88)
    return m


def fianco(nome, colonne, salita, lungo, seme):
    """Il fianco di una scalinata o di una rampa: un muro di pietre grosse spesso mezzo metro, sul mezzo della sua cella in
    x, lungo come lei, che a ogni tratto supera di 1 m (`parapetto`) il piano su cui si cammina, coperto da una cimasa.
    Si posa con la stessa origine in z e alla stessa quota della scala; in x, 0,75 m a ovest dell'origine e 4,75 m a est.
    Scatole: un tratto ogni metro, alto quanto il piano più alto in quel metro, più 1 m."""
    passo = lungo // colonne
    alto_max = salita + 16
    m = Arredo(nome, {'pietra': blocchi(96, 16 * math.ceil(alto_max / 16), seme), 'cimasa': piastrelle(16, 16, PIETRA[2:], seme + 1, 30, (2, 4))})
    rif = ((-4, 0, -8), (4, 16 * math.ceil(alto_max / 16), -8 + lungo))
    for k in range(colonne):
        z1 = 88 - passo * k
        piano = salita * (k + 1) // colonne        # il piano più alto sopra questo tratto
        mondo(m, f'muro_{k + 1}', (-4, 0, z1 - passo), (4, piano + 14, z1), 'pietra', rif,
              ('down', 'up', *(('north',) if k < colonne - 1 else ())))
        m.sc(f'cimasa_{k + 1}', -5, piano + 14, z1 - passo, 10, 2, passo, 'cimasa')
    m.ferma = []
    for i in range(lungo // 16):
        z1 = 88 - 16 * i
        piano = math.ceil(salita * 16 * (i + 1) / lungo)
        m.ferma.append((-4, 0, z1 - 16, 4, piano + 16, z1))
    return m


def muro_ala():
    return fianco('amb_muro_ala', ALZATE, ALZATE * ALZATA, LUNGA, 1611)


def rampa_strada():
    """Un modulo di strada in salita: 5 × 6 m, sale di 1 m verso −Z (1:6, 9,5°). Lastricato a passi di un voxel, col cordolo
    più alto di un voxel ai due lati; tre in fila, ognuno un metro più su, fanno R1 o R2."""
    m = Arredo('amb_rampa_strada', {'lastre': piastrelle(80, 16, ROCCIA[1:4], 1621, 200, (2, 5)),
                                     'cordolo': piastrelle(16, 32, PIETRA[1:], 1622, 60, (2, 4)),
                                     'fianco': blocchi(96, 32, 1623)})
    rif = ((-8, 0, -8), (72, 32, 88))
    for k in range(16):
        z1 = 88 - 6 * k
        m.sc(f'lastra_{k + 1}', -6, 0, z1 - 6, 76, k + 1, 6, {'lati': 'lastre', 'up': 'lastre', 'down': 'lastre'})
        vuote(m, 'down', 'east', 'west', *(('north',) if k < 15 else ()))
    for i, x in enumerate((-8, 70)):
        for j in range(8):
            z1 = 88 - 12 * j
            alto = 2 * (j + 1) + 1
            m.cubo(f'cordolo_{i + 1}_{j + 1}', (x, 0, z1 - 12), (x + 2, alto, z1),
                   {'west': ('fianco', z1 - 12 + 8, 32 - alto), 'east': ('fianco', 88 - z1, 32 - alto), 'north': 'cordolo',
                    'south': 'cordolo', 'up': 'cordolo', 'down': 'cordolo'})
            vuote(m, 'down', *(('north',) if j < 7 else ()))
    m.rampa = (-8, 0, -8, 72, 16, 88)
    return m


def muro_ala_rampa():
    return fianco('amb_muro_ala_rampa', 8, 16, LUNGA, 1631)


# ---- cigli e parapetti ----------------------------------------------------------------------------------------

def contenimento(nome, cima):
    """Una cella di ciglio fra due quote, di pietre grosse: la faccia a vista è a −Z, con una risega di un voxel alla base
    di ogni corso di un metro (la scarpa). La cima ha la lastra di coronamento che sporge di 2 voxel. Ferma come una cella."""
    toppe = {'pietra': blocchi(16, 16, 1641), 'sopra': piastrelle(16, 16, ROCCIA[1:4], 1642, 30, (2, 4))}
    if cima:
        toppe['lastra'] = piastrelle(32, 32, PIETRA[2:], 1643, 90, (2, 5))
    m = Arredo(nome, toppe)
    rif = ((-8, 0, -8), (8, 16, 8))
    mondo(m, 'risega', (-8, 0, -8), (8, 4, 8), 'pietra', rif, ('down',))
    m.cubi[-1]['faces']['up'] = facce_di(m, 'sopra', 16, 16)
    alto = 13 if cima else 16
    mondo(m, 'corso', (-8, 4, -7), (8, alto, 8), 'pietra', rif, ('down',))
    if cima:
        m.sc('lastra', -8, 13, -9, 16, 3, 17, 'lastra')
    else:
        m.cubi[-1]['faces']['up'] = facce_di(m, 'sopra', 16, 15)
    return m


def facce_di(m, toppa, w, h):
    immagine, x, y, _, _ = m.toppe[toppa]
    return {'texture': immagine, 'uv': [x, y, x + w, y + h]}


def contenimento_basso():
    return contenimento('amb_contenimento', False)


def contenimento_cima():
    return contenimento('amb_contenimento_cima', True)


def parapetto_toppe(seme):
    return {'conci': mattoni(32, 16, PIETRA, seme, 7, (6, 10)), 'cimasa': piastrelle(32, 16, PIETRA[2:], seme + 1, 40, (2, 4))}


def parapetto():
    """Un metro di parapetto lungo X, alto 1 m e spesso 6 voxel (0,375 m), sul mezzo della cella: conci della pietra delle
    mura e la cimasa sporgente. Ferma chi cammina, non la camera."""
    m = Arredo('amb_parapetto', parapetto_toppe(1651))
    m.sc('conci', -8, 0, -3, 16, 14, 6, 'conci')
    vuote(m, 'down')
    m.sc('cimasa', -8, 14, -4, 16, 2, 8, 'cimasa')
    m.ferma = [(-8, 0, -4, 8, 16, 4)]
    return m


def parapetto_lungo():
    """Due metri di parapetto in un pezzo, verso +X: l'origine è nella prima cella."""
    m = Arredo('amb_parapetto_lungo', parapetto_toppe(1661))
    m.sc('conci', -8, 0, -3, 32, 14, 6, 'conci')
    vuote(m, 'down')
    m.sc('cimasa', -8, 14, -4, 32, 2, 8, 'cimasa')
    m.ferma = [(-8, 0, -4, 24, 16, 4)]
    return m


def parapetto_angolo():
    """L'angolo: un pilastrino nel mezzo della cella, un tratto che arriva da −X e uno che arriva da +Z. Girato, fa gli altri."""
    m = Arredo('amb_parapetto_angolo', parapetto_toppe(1671))
    m.sc('pilastrino', -4, 0, -4, 8, 16, 8, 'conci')
    vuote(m, 'down')
    m.sc('cappello', -5, 16, -5, 10, 2, 10, 'cimasa')
    m.sc('conci_ovest', -8, 0, -3, 4, 14, 6, 'conci')
    vuote(m, 'down', 'east')
    m.sc('cimasa_ovest', -8, 14, -4, 4, 2, 8, 'cimasa')
    m.sc('conci_sud', -3, 0, 4, 6, 14, 4, 'conci')
    vuote(m, 'down', 'north')
    m.sc('cimasa_sud', -4, 14, 4, 8, 2, 4, 'cimasa')
    m.ferma = [(-8, 0, -4, 4, 16, 4), (-4, 0, 4, 4, 16, 8)]
    return m


# ---- la lanterna di strada ------------------------------------------------------------------------------------

def lanterna_strada():
    """Un palo di ferro alto 3 m su un dado di pietra, con la lanterna a quattro vetri accesi sopra. La luce va in
    socket_luce, a 3,25 m; la forza e la portata stanno in pezzi.json."""
    m = Arredo('amb_lanterna_strada', {'ferro': ferro(16, 48, 1681, T['ferro']), 'pietra': mattoni(16, 16, PIETRA, 1682, 4, (4, 6))},
               {'vetro': fiammella(1683)})
    m.sc('dado', -3, 0, -3, 6, 4, 6, 'pietra')
    vuote(m, 'down')
    m.sc('palo', -1.5, 4, -1.5, 3, 44, 3, 'ferro')
    m.sc('collare', -2.5, 40, -2.5, 5, 2, 5, 'ferro')
    m.sc('piatto', -4, 48, -4, 8, 1, 8, 'ferro')
    m.sc('vetro', -3, 49, -3, 6, 7, 6, 'vetro')
    for i, (x, z) in enumerate(((-4, -4), (3, -4), (-4, 3), (3, 3))):
        m.sc(f'montante_{i + 1}', x, 49, z, 1, 7, 1, 'ferro')
    m.sc('tetto_1', -4.5, 56, -4.5, 9, 1, 9, 'ferro')
    m.sc('tetto_2', -3, 57, -3, 6, 2, 6, 'ferro')
    m.sc('anello', -1, 59, -1, 2, 2, 2, 'ferro')
    m.socket('socket_luce', (0, 52, 0))
    m.ferma = [(-2.4, 0, -2.4, 2.4, 48, 2.4)]
    return m


# ---- la fontana -----------------------------------------------------------------------------------------------

def fontana():
    """La vasca ottagonale di 5 × 5 m col bordo alto 10 voxel (0,625 m) e largo 8, la colonna larga 20 (1,25 m) e la tazza
    con l'orlo a 42 (2,625 m); l'acqua cade in quattro fili. Il pelo dell'acqua ha una texture sua, che la scena
    scenes/visual/amb_fontana.tscn copre con materiali/acqua_laghetto.tres, come il laghetto: si muove."""
    a, f = T['acqua'], T['fondale']
    m = Arredo('amb_fontana', {'bordo': mattoni(48, 16, PIETRA, 1701, 5, (8, 14)), 'orlo': piastrelle(48, 48, PIETRA[2:], 1702, 180, (2, 4)),
                                'fondo': piastrelle(80, 48, f[:3] + [a[0]], 1703, 300, (2, 4)),
                                'colonna': mattoni(32, 48, PIETRA, 1704, 6, (5, 8)), 'getto': piastrelle(16, 48, a[3:], 1705, 70, (1, 3))})
    # Il pelo dell'acqua: nel gioco lo copre materiali/acqua_laghetto.tres, che prende i suoi colori da amb_laghetto_acqua.
    acqua = piastrelle(80, 48, [a[0], a[1], a[2], a[4]], 1706, 300, (2, 4))
    m.immagini.append(('amb_fontana_acqua', Toppa(80, 48, None), []))
    m.toppa('acqua', acqua, 1)
    pietra = {'lati': 'bordo', 'up': 'orlo', 'down': 'orlo'}
    # Il bordo: quattro lati dritti lunghi 34 e quattro di sbieco, girati di 45°.
    for nome, da, a_ in (('bordo_nord', (-17, 0, -40), (17, 10, -32)), ('bordo_sud', (-17, 0, 32), (17, 10, 40)),
                         ('bordo_ovest', (-40, 0, -17), (-32, 10, 17)), ('bordo_est', (32, 0, -17), (40, 10, 17))):
        m.cubo(nome, da, a_, pietra)
        vuote(m, 'down')
    for i, (sx, sz) in enumerate(((1, 1), (-1, -1), (1, -1), (-1, 1))):
        c = (25.5 * sx, 25.5 * sz)
        m.cubo(f'bordo_sbieco_{i + 1}', (c[0] - 16.5, 0, c[1] - 4), (c[0] + 16.5, 10, c[1] + 4), pietra, (0, 45 * sx * sz, 0), [c[0], 5, c[1]])
        vuote(m, 'down')
    # Il fondo e il pelo dell'acqua: lo stesso ottagono in sette pezzi che non si sovrappongono.
    pezzi = [(-36, -20, 36, 20), (-20, 20, 20, 36), (-20, -36, 20, -20)]
    pezzi += [(x0, z0, x0 + 5, z0 + 5) for x0 in (-25, 20) for z0 in (-25, 20)]
    for i, (x0, z0, x1, z1) in enumerate(pezzi):
        m.cubo(f'fondo_{i + 1}', (x0, 0, z0), (x1, 1, z1), {'lati': 'fondo', 'up': 'fondo', 'down': 'fondo'})
        vuote(m, 'north', 'south', 'east', 'west', 'down')
        m.cubo(f'acqua_{i + 1}', (x0, 7, z0), (x1, 8, z1), 'acqua')
        vuote(m, 'north', 'south', 'east', 'west', 'down')
    # La colonna a croce, la tazza e la punta da cui esce l'acqua.
    m.sc('zoccolo', -12, 1, -12, 24, 6, 24, {'lati': 'colonna', 'up': 'orlo', 'down': 'orlo'})
    vuote(m, 'down')
    for nome, x, z, w, d in (('fusto_1', -10, -7, 20, 14), ('fusto_2', -7, -10, 14, 20)):
        m.sc(nome, x, 7, z, w, 27, d, 'colonna')
        vuote(m, 'up', 'down')
    m.sc('coppa_1', -9, 34, -9, 18, 3, 18, {'lati': 'colonna', 'up': 'orlo', 'down': 'orlo'})
    vuote(m, 'up')
    m.sc('coppa_2', -13, 37, -13, 26, 3, 26, {'lati': 'bordo', 'up': 'fondo', 'down': 'orlo'})
    for nome, x, z, w, d in (('orlo_nord', -16, -16, 32, 3), ('orlo_sud', -16, 13, 32, 3), ('orlo_ovest', -16, -13, 3, 26), ('orlo_est', 13, -13, 3, 26)):
        m.sc(nome, x, 37, z, w, 5, d, {'lati': 'bordo', 'up': 'orlo', 'down': 'orlo'})
    m.sc('acqua_tazza', -13, 40, -13, 26, 1, 26, 'acqua')
    vuote(m, 'north', 'south', 'east', 'west', 'down')
    m.sc('punta_1', -3, 40, -3, 6, 6, 6, 'colonna')
    vuote(m, 'down')
    m.sc('punta_2', -2, 46, -2, 4, 3, 4, {'lati': 'orlo', 'up': 'getto', 'down': 'orlo'})
    for i, (x, z, w, d) in enumerate(((-1, -17, 2, 1), (-1, 16, 2, 1), (-17, -1, 1, 2), (16, -1, 1, 2))):
        m.sc(f'filo_{i + 1}', x, 8, z, w, 34, d, 'getto')
        vuote(m, 'down')
    # Le scatole: il bordo, a gradini lungo i lati di sbieco, e la colonna con la tazza. Dentro si cammina nell'acqua.
    m.ferma = [(-17, 0, -40, 17, 10, -32), (-17, 0, 32, 17, 10, 40), (-40, 0, -17, -32, 10, 17), (32, 0, -17, 40, 10, 17)]
    for sx in (1, -1):
        for sz in (1, -1):
            for a0 in range(17, 41, 4):
                a1 = min(a0 + 4, 40)
                b0, b1 = max(17, 45 - a1), min(40, 57 - a0)
                xs, zs = sorted((sx * a0, sx * a1)), sorted((sz * b0, sz * b1))
                m.ferma.append((xs[0], 0, zs[0], xs[1], 10, zs[1]))
    m.ferma.append((-10, 0, -10, 10, 49, 10))
    return m


# ---- case a schiera e torre -----------------------------------------------------------------------------------

PROFONDA = 88        # 5,5 m: la fila sud sta in 6 m, quella nord sono due case schiena contro schiena (11 m)
ZOCCOLO, GRONDA = 8, 88


def casa(nome, posti, toni, falde, persiane, file, passo, porta, camino, seme):
    """Una casa chiusa a schiera, a due piani, col fronte a +Z e l'origine a metà del fronte: zoccolo di pietra, travi in
    piedi e di traverso a vista, intonaco, finestre chiuse con le persiane, un uscio finto; il retro ha le stesse finestre.
    Il tetto a due falde ha il colmo lungo X e i fianchi d'intonaco che fanno da timpano: accostate, le case si chiudono a
    vicenda. `posti`: i riquadri d'intonaco del fronte (da x a x), fra i montanti larghi 4."""
    largo = 2 * (posti[-1][1] + 4)
    mezzo = largo // 2
    w0 = -mezzo
    lati = [w0] + [b for _, b in posti]
    D = PROFONDA
    m = Arredo(nome, {'intonaco': intonaco(48, 48, toni, seme), 'pietra': mattoni(128, 16, PIETRA, seme + 1, 8, (8, 14)),
                      'travi': venature(16, 96, SCURO, seme + 2), 'trave': venature(128, 16, SCURO, seme + 3),
                      'tegole': tegole(128, 48, falde, seme + 4), 'sotto': venature(128, 48, SCURO, seme + 5),
                      'finestra': finestra_toppa(seme + 6), 'persiana': persiana(persiane, seme + 7), 'porta': porta_toppa(seme + 8),
                      'camino': mattoni(16, 48, PIETRA, seme + 9, 6, (4, 8)), 'pietra_lato': mattoni(16, 96, PIETRA, seme + 10, 8, (8, 14))})
    m.toppe['timpano'] = m.toppe['intonaco']
    pietra = {'lati': 'pietra', 'up': 'pietra', 'down': 'pietra'}
    # Lo zoccolo, in quattro strisce: sporge di un voxel sul fronte e sul retro.
    m.sc('zoccolo_fronte', w0, 0, -2, largo, ZOCCOLO, 3, pietra)
    vuote(m, 'down', 'north')
    m.sc('zoccolo_retro', w0, 0, -D - 1, largo, ZOCCOLO, 3, pietra)
    vuote(m, 'down', 'south')
    for i, x in enumerate((w0, mezzo - 2)):
        m.sc(f'zoccolo_fianco_{i + 1}', x, 0, -D + 2, 2, ZOCCOLO, D - 4, {'lati': 'pietra', 'up': 'pietra_lato', 'down': 'pietra_lato'})
        vuote(m, 'down', 'north', 'south', 'east' if i == 0 else 'west')
    travi = {'lati': 'travi', 'up': 'travi', 'down': 'travi'}
    trave = {'lati': 'trave', 'up': 'trave', 'down': 'trave'}
    piani = ((ZOCCOLO, 44), (48, 84))
    for retro, (zm, zf) in enumerate(((-2, 0), (-D, -D + 2))):
        verso = -1 if retro else 1
        dove = 'retro' if retro else 'fronte'
        fuori = zf if not retro else zm           # la faccia a vista
        for i, x in enumerate(lati):
            m.cubo(f'montante_{dove}_{i + 1}', (x, ZOCCOLO, min(zm, fuori + verso)), (x + 4, GRONDA, max(zf, fuori + verso)), travi)
            vuote(m, 'down', 'up', 'south' if retro else 'north')
        for j, y in enumerate((44, 84)):
            m.cubo(f'trave_{dove}_{j + 1}', (w0 + 0.5, y, min(zm, fuori + 2 * verso)), (mezzo - 0.5, y + 4, max(zf, fuori + 2 * verso)), trave)
            vuote(m, 'south' if retro else 'north')
        for i, (x0, x1) in enumerate(posti):
            c = (x0 + x1) / 2
            for j, (y0, y1) in enumerate(piani):
                m.sc(f'intonaco_{dove}_{i + 1}{j + 1}', x0, y0, zm, x1 - x0, y1 - y0, 2, 'intonaco')
                vuote(m, 'down', 'up', 'south' if retro else 'north')
                uscio = not retro and j == 0 and i == porta
                if uscio:
                    m.cubo('uscio', (c - 8, ZOCCOLO, -1), (c + 8, 40, 1), {'lati': 'travi', 'south': ('porta', 0, 0), 'north': ('porta', 0, 0), 'up': 'trave', 'down': 'trave'})
                    m.cubo('gradino', (c - 9, 0, 1), (c + 9, 4, 5), pietra)
                    vuote(m, 'down')
                    m.cubo('architrave', (c - 10, 40, -1), (c + 10, 43, 2), trave)
                    continue
                y = 20 if j == 0 else 58
                zs = sorted((fuori - verso, fuori + verso))
                m.cubo(f'finestra_{dove}_{i + 1}{j + 1}', (c - 6, y, zs[0]), (c + 6, y + 16, zs[1]),
                       {'lati': 'trave', 'south': ('finestra', 0, 0), 'north': ('finestra', 0, 0), 'up': 'trave', 'down': 'trave'})
                for k, xp in enumerate((c - 10, c + 6)):
                    m.cubo(f'persiana_{dove}_{i + 1}{j + 1}{k + 1}', (xp, y, zs[0]), (xp + 4, y + 16, zs[1]), 'persiana')
                zd = sorted((fuori - verso, fuori + 2 * verso))
                m.cubo(f'davanzale_{dove}_{i + 1}{j + 1}', (c - 7, y - 2, zd[0]), (c + 7, y, zd[1]), pietra)
    # I fianchi: intonaco e travi a filo, un montante nel mezzo; accostati a un'altra casa non si vedono.
    for i, (x0, x1) in enumerate(((w0, w0 + 2), (mezzo - 2, mezzo))):
        dove = 'ovest' if i == 0 else 'est'
        dentro = 'east' if i == 0 else 'west'
        for j, (y0, y1) in enumerate(piani):
            for k, (z0, z1) in enumerate(((-D + 2, -46), (-42, -2))):
                m.sc(f'intonaco_{dove}_{j + 1}{k + 1}', x0, y0, z0, 2, y1 - y0, z1 - z0, 'intonaco')
                vuote(m, 'down', 'up', dentro)
            m.sc(f'montante_{dove}_{j + 1}', x0, y0, -46, 2, y1 - y0, 4, travi)
            vuote(m, 'down', 'up', dentro)
        for j, y in enumerate((44, 84)):
            m.sc(f'trave_{dove}_{j + 1}', x0, y, -D + 2, 2, 4, D - 4, {'lati': 'trave', 'up': 'travi', 'down': 'travi'})
            vuote(m, dentro, 'north', 'south')
    # Il tetto: `file` corsi alti 4, ognuno `passo` più stretto, in due metà che si toccano sotto il colmo.
    for i in range(file):
        y = GRONDA + 4 * i
        for meta, (z0, z1) in enumerate(((-D / 2, 4 - i * passo), (-D - 4 + i * passo, -D / 2))):
            falda = {'lati': 'timpano', 'north': 'tegole', 'south': 'tegole', 'up': 'tegole', 'down': 'sotto'}
            m.cubo(f'falda_{i + 1}_{meta + 1}', (w0, y, z0), (mezzo, y + 4, z1), falda)
            vuote(m, 'north' if meta == 0 else 'south', *(('down',) if i else ()))
    y = GRONDA + 4 * file
    m.sc('colmo', w0, y, -D / 2 - 4, largo, 2, 8, {'lati': 'tegole', 'up': 'tegole', 'down': 'tegole'})
    vuote(m, 'down')
    cx = camino
    m.sc('camino', cx, GRONDA, -D / 2 - 15, 8, y + 10 - GRONDA, 8, 'camino')
    vuote(m, 'down')
    m.sc('camino_cappello', cx - 1, y + 10, -D / 2 - 16, 10, 2, 10, 'camino')
    m.ferma = [(w0, 0, -D, mezzo, y + 2, 0)]
    m.colmo = y + 2
    return m


def casa_schiera_6():
    return casa('amb_casa_schiera_6', ((-44, -16), (-12, 12), (16, 44)), T['intonaco ocra'], T['tegole'], T['tenda verde'], 6, 8, 1, 20, 1711)


def casa_schiera_7():
    return casa('amb_casa_schiera_7', ((-52, -20), (-16, 16), (20, 52)), T['intonaco rosa'], T['ardesia'], T['tappeto blu'], 7, 7, 1, -36, 1731)


def casa_schiera_8():
    return casa('amb_casa_schiera_8', ((-60, -33), (-29, -2), (2, 29), (33, 60)), INTONACO, T['tegole verdi'], T['tenda rossa'], 9, 5, 1, 40, 1751)


def torre_guardia():
    """La torre di guardia chiusa, 8 × 8 m, col fronte a +Z e l'origine a metà del fronte: zoccolo a scarpa, muri di pietra
    con una cornice, le feritoie, la porta finta, i beccatelli sotto la gronda e il tetto a piramide d'ardesia, col colmo
    a 10 m."""
    c = -64
    m = Arredo('amb_torre_guardia', {'muro': mattoni(64, 96, PIETRA, 1771, 8, (10, 16)), 'zoccolo': mattoni(144, 16, PIETRA, 1772, 6, (8, 14)),
                                      'beccatelli': mattoni(144, 16, T['stipite'], 1773, 8, (6, 10)), 'ardesia': tegole(144, 16, T['ardesia'], 1774),
                                      'sotto': venature(144, 16, SCURO, 1775), 'feritoia': Toppa(16, 16, SCURO[0]), 'porta': porta_toppa(1776),
                                      'trave': venature(32, 16, SCURO, 1777), 'zoccolo_lato': mattoni(16, 128, PIETRA, 1778, 6, (8, 14)),
                                      'beccatelli_lato': mattoni(16, 128, T['stipite'], 1779, 8, (6, 10)), 'ardesia_lato': tegole(16, 144, T['ardesia'], 1780),
                                      'sotto_lato': venature(16, 144, SCURO, 1781)})
    pietra = {'lati': 'zoccolo', 'up': 'zoccolo', 'down': 'zoccolo'}
    pietra_lato = {'lati': 'zoccolo', 'up': 'zoccolo_lato', 'down': 'zoccolo_lato'}
    # Lo zoccolo sporge di 2.
    m.sc('zoccolo_fronte', -66, 0, -2, 132, 12, 4, pietra)
    vuote(m, 'down', 'north')
    m.sc('zoccolo_retro', -66, 0, -130, 132, 12, 4, pietra)
    vuote(m, 'down', 'south')
    m.sc('zoccolo_ovest', -66, 0, -126, 4, 12, 124, pietra_lato)
    vuote(m, 'down', 'east', 'north', 'south')
    m.sc('zoccolo_est', 62, 0, -126, 4, 12, 124, pietra_lato)
    vuote(m, 'down', 'west', 'north', 'south')
    # I muri, a pannelli larghi 32 (fronte e retro) e 31 (fianchi), fino ai beccatelli.
    for k in range(4):
        x = -64 + 32 * k
        m.sc(f'muro_fronte_{k + 1}', x, 12, -2, 32, 92, 2, 'muro')
        vuote(m, 'down', 'up', 'north')
        m.sc(f'muro_retro_{k + 1}', x, 12, -128, 32, 92, 2, 'muro')
        vuote(m, 'down', 'up', 'south')
        z = -126 + 31 * k
        m.sc(f'muro_ovest_{k + 1}', -64, 12, z, 2, 92, 31, 'muro')
        vuote(m, 'down', 'up', 'east')
        m.sc(f'muro_est_{k + 1}', 62, 12, z, 2, 92, 31, 'muro')
        vuote(m, 'down', 'up', 'west')
    # La cornice a metà, sporgente di 1.
    m.sc('cornice_fronte', -65, 60, -1, 130, 2, 2, pietra)
    m.sc('cornice_retro', -65, 60, -129, 130, 2, 2, pietra)
    m.sc('cornice_ovest', -65, 60, -127, 2, 2, 126, pietra_lato)
    vuote(m, 'north', 'south')
    m.sc('cornice_est', 63, 60, -127, 2, 2, 126, pietra_lato)
    vuote(m, 'north', 'south')
    # Le feritoie: due per lato, una per piano.
    for lato, dentro in (('fronte', 1), ('retro', -1), ('ovest', 0), ('est', 0)):
        for j, (y, posto) in enumerate(((70, -24), (70, 24))):
            if lato in ('fronte', 'retro'):
                z0 = -1 if dentro > 0 else -129
                m.sc(f'feritoia_{lato}_{j + 1}', posto - 2, y, z0, 4, 16, 2, {'lati': 'zoccolo', 'north' if dentro < 0 else 'south': ('feritoia', 0, 0), 'up': 'zoccolo', 'down': 'zoccolo'})
            else:
                x0 = -65 if lato == 'ovest' else 63
                m.sc(f'feritoia_{lato}_{j + 1}', x0, y, c + posto - 2, 2, 16, 4, {'lati': 'zoccolo', 'west' if lato == 'ovest' else 'east': ('feritoia', 0, 0), 'up': 'zoccolo', 'down': 'zoccolo'})
    # La porta finta, con l'architrave e il gradino.
    m.cubo('porta', (-8, 12, -1), (8, 42, 1), {'lati': 'porta', 'south': ('porta', 0, 0), 'up': 'trave', 'down': 'trave', 'north': ('porta', 0, 0)})
    m.cubo('porta_arco', (-12, 42, -1), (12, 46, 2), pietra)
    m.cubo('porta_gradino', (-12, 0, 2), (12, 6, 8), pietra)
    vuote(m, 'down')
    # I beccatelli sotto la gronda: un anello sporgente di 4.
    bec = {'lati': 'beccatelli', 'up': 'beccatelli', 'down': 'beccatelli'}
    m.sc('beccatelli_fronte', -68, 104, -4, 136, 8, 8, bec)
    m.sc('beccatelli_retro', -68, 104, -132, 136, 8, 8, bec)
    bec_lato = {'lati': 'beccatelli', 'up': 'beccatelli_lato', 'down': 'beccatelli_lato'}
    m.sc('beccatelli_ovest', -68, 104, -124, 8, 8, 120, bec_lato)
    vuote(m, 'north', 'south', 'east')
    m.sc('beccatelli_est', 60, 104, -124, 8, 8, 120, bec_lato)
    vuote(m, 'north', 'south', 'west')
    # Il tetto a piramide: dodici corsi alti 4, ognuno 6 più stretto per lato, ad anello; l'ultimo è pieno.
    falda = {'lati': 'ardesia', 'up': 'ardesia', 'down': 'sotto'}
    falda_lato = {'lati': 'ardesia', 'up': 'ardesia_lato', 'down': 'sotto_lato'}
    for i in range(12):
        h, y = 72 - 6 * i, 112 + 4 * i
        if i == 11:
            m.sc('punta', -h, y, c - h, 2 * h, 4, 2 * h, falda)
            vuote(m, 'down')
            break
        basso = () if i == 0 else ('down',)
        m.sc(f'falda_{i + 1}_nord', -h, y, c - h, 2 * h, 4, 6, falda)
        vuote(m, 'south', *basso)
        m.sc(f'falda_{i + 1}_sud', -h, y, c + h - 6, 2 * h, 4, 6, falda)
        vuote(m, 'north', *basso)
        m.sc(f'falda_{i + 1}_ovest', -h, y, c - h + 6, 6, 4, 2 * h - 12, falda_lato)
        vuote(m, 'east', 'north', 'south', *basso)
        m.sc(f'falda_{i + 1}_est', h - 6, y, c - h + 6, 6, 4, 2 * h - 12, falda_lato)
        vuote(m, 'west', 'north', 'south', *basso)
    m.ferma = [(-64, 0, -128, 64, 160, 0)]
    m.colmo = 160
    return m


# ---- la Gilda -------------------------------------------------------------------------------------------------

def bacheca_incarichi():
    """La bacheca degli incarichi, 2 × 0,3125 × 2,1875 m, contro il muro a +Z: due ritti, il tavolato, il tettuccio e gli
    avvisi appuntati. Due celle verso +X, l'origine nella prima."""
    m = Arredo('amb_bacheca_incarichi', {'scuro': legno(32, 48, 1801, SCURO), 'tavolato': legno(32, 32, 1802, LEGNO[1:]), 'carta': carta(1803),
                                          'tetto': tegole(48, 16, T['tegole'], 1804)})
    for i, x in enumerate((-8, 21)):
        m.sc(f'ritto_{i + 1}', x, 0, 4, 3, 33, 4, 'scuro')
        vuote(m, 'down')
    m.sc('tavolato', -5, 9, 5, 26, 22, 2, 'tavolato')
    m.sc('traversa_bassa', -5, 7, 4, 26, 2, 4, 'scuro')
    m.sc('traversa_alta', -5, 31, 4, 26, 2, 4, 'scuro')
    m.sc('tettuccio', -8, 33, 3, 32, 2, 5, {'lati': 'tetto', 'up': 'tetto', 'down': 'scuro'})
    for i, (x, y, w, h, g) in enumerate(((-3, 22, 6, 7, 0), (4, 24, 5, 5, 0), (10, 21, 7, 8, 0), (-2, 12, 5, 7, 0), (5, 13, 7, 6, 0), (14, 11, 5, 8, 0))):
        m.sc(f'avviso_{i + 1}', x, y, 4, w, h, 1, {'lati': 'carta', 'north': ('carta', 8 * (i % 4), 0), 'up': 'carta', 'down': 'carta'})
    m.ferma = [(-8, 0, 3, 24, 35, 8)]
    return m


def insegna_gilda():
    """L'insegna della Gilda, come le altre: lo scudo rosso con la spada e due spade incrociate dietro, dai due lati."""
    m = tavola_insegna('amb_insegna_gilda', {'scudo': stoffa(16, 16, T['tenda rossa'], 1811), 'oro': stoffa(16, 16, T['oro'], 1812),
                                             'lama': piastrelle(16, 16, T['ferro chiaro'], 1813, 20, (1, 3))})
    for i, g in enumerate((40, -40)):
        m.sc(f'spada_{i + 1}', -2, 6, -12, 4, 14, 1, 'lama', (g, 0, 0), [0, 13, -11.5])
    m.sc('scudo_1', -2.5, 9, -16, 5, 8, 8, 'scudo')
    m.sc('scudo_2', -2.5, 7, -14, 5, 2, 4, 'scudo')
    m.sc('bordo', -3, 17, -16.5, 6, 1, 9, 'oro')
    m.sc('lama', -3, 8, -12.5, 6, 8, 1, 'lama')
    m.sc('elsa', -3.5, 14, -14, 7, 1, 4, 'oro')
    return m


def stendardo_gilda():
    """Uno stendardo di 1 × 4 m da appendere alla facciata, col muro a +Z: l'asta con le due staffe in cima, il drappo rosso
    con il bordo d'oro e lo stemma, la coda a due punte. L'origine è alla punta più bassa: l'altezza la dà chi lo posa."""
    t = stoffa(16, 64, T['tenda rossa'], 1821)
    for x in (0, 15):
        t.rett(x, 0, 1, 64, T['oro'][1])
    t.rett(0, 4, 16, 1, T['oro'][1])
    stemma(t, 2, 12, T['tenda rossa'][0], T['oro'][2])
    t.rett(4, 34, 8, 1, T['oro'][0])
    t.rett(6, 36, 4, 4, T['oro'][1])
    m = Arredo('amb_stendardo_gilda', {'drappo': t, 'retro': stoffa(16, 64, T['tenda rossa'], 1822), 'scuro': legno(32, 16, 1823, SCURO),
                                        'oro': stoffa(16, 16, T['oro'], 1824)})
    m.sc('drappo', -8, 4, 6, 16, 58, 1, {'lati': 'retro', 'north': ('drappo', 0, 6), 'up': 'retro', 'down': 'retro'})
    m.sc('coda_1', -8, 0, 6, 6, 4, 1, {'lati': 'retro', 'north': ('drappo', 0, 60)})
    m.sc('coda_2', 2, 0, 6, 6, 4, 1, {'lati': 'retro', 'north': ('drappo', 10, 60)})
    m.sc('asta', -10, 62, 5, 20, 2, 2, 'scuro')
    for i, x in enumerate((-12, 10)):
        m.sc(f'pomo_{i + 1}', x, 61.5, 4.5, 2, 3, 3, 'oro')
    for i, x in enumerate((-8.5, 6.5)):
        m.sc(f'staffa_{i + 1}', x, 62.5, 7, 1, 1, 1, 'scuro')
    return m


def portone_gilda():
    """Il telaio del portone della Gilda: il vano di 3 celle per 3,5 m, con due stipiti di pietra larghi 4 dentro il vano (la
    luce resta di 2,5 × 3,5 m, come amb_porta_telaio) e l'architrave che chiude la mezza cella sopra, da 3,5 a 4 m. L'origine
    è nella prima delle tre celle; le ante sono amb_portone_gilda_anta."""
    m = Arredo('amb_portone_gilda', {'conci': mattoni(48, 64, PIETRA, 1831, 8, (6, 10)), 'chiave': piastrelle(32, 32, PIETRA[2:], 1832, 80, (2, 4))})
    m.sc('stipite_1', -8, 0, -5, 4, 56, 10, 'conci')
    vuote(m, 'down')
    m.sc('stipite_2', 36, 0, -5, 4, 56, 10, 'conci')
    vuote(m, 'down')
    m.sc('architrave', -8, 56, -8, 48, 8, 16, 'conci')
    m.sc('chiave', 12, 53, -9, 8, 10, 18, 'chiave')
    return m


def portone_gilda_anta():
    """Un'anta del portone: l'origine sul cardine, l'anta va verso +X per 20 voxel. Nel telaio i cardini sono a x = −4/16 e
    36/16 m dall'origine del telaio; l'altra è girata di 180°. Aperta: 90° in più."""
    m = Arredo('amb_portone_gilda_anta', {'assi': tronchi(32, 64, LEGNO[:4], 1841), 'ferro': ferro(32, 16, 1842), 'oro': stoffa(16, 16, T['oro'], 1843)})
    m.sc('anta', 0, 0, -2, 20, 55, 4, 'assi')
    vuote(m, 'down')
    for j, y in enumerate((8, 26, 44)):
        m.sc(f'bandella_{j + 1}', 0.5, y, -2.5, 16, 3, 5, 'ferro')
    m.sc('anello', 16, 24, -3, 3, 4, 6, 'oro')
    m.ferma = [(0, 0, -2, 20, 55, 2)]
    return m


PEZZI = (fontana, casa_schiera_6, casa_schiera_7, casa_schiera_8, torre_guardia, bacheca_incarichi, insegna_gilda, stendardo_gilda,
         portone_gilda, portone_gilda_anta, scalinata_larga, muro_ala, rampa_strada, muro_ala_rampa, contenimento_basso, contenimento_cima,
         parapetto, parapetto_lungo, parapetto_angolo, lanterna_strada)


# ---- pezzi.json, la tavolozza, la scena -----------------------------------------------------------------------

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
RIGHE = {
    'amb_fontana': '',
    'amb_casa_schiera_6': '', 'amb_casa_schiera_7': '', 'amb_casa_schiera_8': '', 'amb_torre_guardia': '',
    'amb_bacheca_incarichi': '"visibleTo": 30',
    'amb_insegna_gilda': SOLO_VISTA,
    'amb_stendardo_gilda': f'{SOLO_VISTA}, "castsShadow": false',
    'amb_portone_gilda': SOLO_VISTA,
    'amb_portone_gilda_anta': '',
    'amb_scalinata_larga': '', 'amb_muro_ala': '', 'amb_rampa_strada': '', 'amb_muro_ala_rampa': '',
    'amb_contenimento': '', 'amb_contenimento_cima': '',
    'amb_parapetto': '"blocksCamera": false', 'amb_parapetto_lungo': '"blocksCamera": false', 'amb_parapetto_angolo': '"blocksCamera": false',
    # La luce della pianta (§6): calda, 1,6 e 7 m, senza ombra (l'ombra la dà la copia, e la pianta non la vuole), e il pezzo
    # si smette di disegnare a 18 m, dove la sua luce si spegne.
    'amb_lanterna_strada': '"blocksCamera": false, "light": { "at": [0, 3.25, 0], "color": "#ffbd75", "energy": 1.6, "range": 7 }, "visibleTo": 18',
}
IN_SCENA = {'amb_fontana'}
SCENE = {'amb_fontana': 'Fountain'}


def n(v):
    return f'{round(v / 16, 4) + 0:g}'


def riga_pezzo(m):
    campi = [f'"id": "{m.nome[4:]}"', f'"{"visual" if m.nome in IN_SCENA else "model"}": "{m.nome}"']
    if getattr(m, 'ferma', None):
        campi.append('"boxes": [' + ', '.join('[' + ', '.join(map(n, s)) + ']' for s in m.ferma) + ']')
    if getattr(m, 'rampa', None):
        campi.append('"ramp": [' + ', '.join(map(n, m.rampa)) + ']')
    return '    { ' + ', '.join(campi + [c for c in (RIGHE[m.nome],) if c]) + ' }'


def scrivi_pezzi(modelli):
    """Le righe dei pezzi stanno dopo `torcia_palo`, ognuna con la virgola: le altre righe non cambiano."""
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    nuove = [riga_pezzo(m) + ',' for m in modelli]
    nomi = {m.nome[4:] for m in modelli}
    righe = [r for r in righe if not any(r.startswith(f'    {{ "id": "{i}",') for i in nomi)]
    dopo = next(i for i, r in enumerate(righe) if r.startswith('    { "id": "torcia_palo",')) + 1
    righe[dopo:dopo] = nuove
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))


def tavolozza():
    """I colori «città grande, …» stanno dove erano; la prima volta vanno dopo l'ultimo «città, …»: così nessuna riga che
    c'era cambia, neanche l'ultima, che è senza virgola."""
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = json.load(f)['colors']
    citta = [i for i, v in enumerate(voci) if v['name'].startswith('città, ')]
    dove = next((i for i, v in enumerate(voci) if v['name'].startswith('città grande, ')), citta[-1] + 1)
    assert dove < len(voci)
    voci = [v for v in voci if not v['name'].startswith('città grande, ')]
    presi = {v['color'] for v in voci}
    nuove = []
    for nome, toni in COLORI.items():
        for i, c in enumerate(toni):
            assert c not in presi, f'{c} c’è già: {nome}'
            nuove.append({'color': c, 'name': f'{nome} {i + 1}'})
    voci[dove:dove] = nuove
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


def scene():
    for nome, radice in SCENE.items():
        testo = f'''[gd_scene load_steps=3 format=3]

[ext_resource type="PackedScene" path="res://asset/modelli/{nome}.bbmodel" id="1_model"]
[ext_resource type="Material" path="res://asset/materiali/acqua_laghetto.tres" id="2_water"]

[node name="{radice}" instance=ExtResource("1_model")]

[node name="Mesh" parent="." index="0"]
surface_material_override/1 = ExtResource("2_water")
'''
        with open(os.path.join(GIOCO, 'scenes', 'visual', nome + '.tscn'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(testo)


# ---- le misure della pianta -----------------------------------------------------------------------------------

def ingombro(m):
    """L'ingombro dei cubi in metri, senza rotazioni (i lati di sbieco della fontana stanno dentro i dritti)."""
    dritti = [c for c in m.cubi if not any(c['rotation'])]
    return [(min(c['from'][i] for c in dritti) / 16, max(c['to'][i] for c in dritti) / 16) for i in range(3)]


def controlla(m):
    """Le misure del §7 della pianta, con la tolleranza scritta accanto (un voxel, 1/16 m, dove la misura non è intera)."""
    (x0, x1), (y0, y1), (z0, z1) = ingombro(m)
    largo, alto, fondo = x1 - x0, y1 - y0, z1 - z0
    nome = m.nome[4:]

    def vicino(a, b, quanto, cosa):
        assert abs(a - b) <= quanto + 1e-9, f'{nome}: {cosa} {a:g} invece di {b:g} (± {quanto:g})'
        return f'{cosa} {a:g} m (pianta {b:g})'

    def almeno(a, b, cosa):
        assert a >= b - 1e-9, f'{nome}: {cosa} {a:g} invece di {b:g}'
        return f'{cosa} {a:.3g} m (pianta {b:g})'
    righe = []
    if nome == 'fontana':
        righe += [vicino(largo, 5, 0, 'vasca'), vicino(fondo, 5, 0, 'vasca'), vicino(10 / 16, 0.6, 0.0625, 'bordo alto'),
                  vicino(8 / 16, 0.5, 0, 'bordo largo'), vicino(20 / 16, 1.2, 0.0625, 'colonna Ø'), vicino(42 / 16, 2.6, 0.0625, 'tazza')]
    elif nome.startswith('casa_schiera_'):
        fronte = int(nome[-1])
        righe += [vicino(m.ferma[0][3] / 8, fronte, 0, 'fronte'), vicino(-m.ferma[0][2] / 16, 6, 0.5, 'profonda'),
                  vicino(GRONDA / 16, 5.5, 0, 'gronda'), vicino(m.colmo / 16, 7.5, 0.5, 'colmo')]
    elif nome == 'torre_guardia':
        righe += [vicino(128 / 16, 8, 0, 'lato'), vicino(m.colmo / 16, 10, 0, 'colmo')]
    elif nome == 'bacheca_incarichi':
        righe += [vicino(largo, 2, 0, 'larga'), vicino(fondo, 0.3, 0.0625, 'profonda'), vicino(alto, 2.2, 0.0625, 'alta')]
    elif nome == 'stendardo_gilda':
        righe += [vicino(16 / 16, 1, 0, 'drappo largo'), vicino(62 / 16, 4, 0.125, 'drappo alto')]
    elif nome == 'portone_gilda':
        righe += [vicino(largo, 3, 0, 'vano'), vicino(56 / 16, 3.5, 0, 'luce alta')]
    elif nome == 'scalinata_larga':
        righe += [vicino(largo, 5, 0, 'larga'), vicino(fondo, 6, 0, 'lunga'), vicino(alto, 3, 0, 'sale'),
                  vicino(math.degrees(math.atan2(ALZATA, PEDATA)), 26.6, 0.05, 'pendenza°')]
    elif nome == 'rampa_strada':
        righe += [vicino(largo, 5, 0, 'larga'), vicino(fondo, 6, 0, 'lunga'), vicino(m.rampa[4] / 16, 1, 0, 'sale'),
                  vicino(math.degrees(math.atan2(1, 6)), 9.5, 0.05, 'pendenza°')]
    elif nome in ('muro_ala', 'muro_ala_rampa'):
        sale = 3 if nome == 'muro_ala' else 1
        righe += [vicino(fondo, 6, 0, 'lungo'), vicino(8 / 16, 0.5, 0, 'spesso'), vicino(alto, sale + 1, 0, 'in cima'),
                  almeno(min(s[4] - 16 * sale * (88 - s[2]) / 96 for s in m.ferma) / 16, 1, 'sopra il piano, almeno')]
    elif nome.startswith('contenimento'):
        righe += [vicino(largo, 1, 0, 'cella'), vicino(alto, 1, 0, 'cella')]
    elif nome.startswith('parapetto'):
        righe += [vicino(alto, 1, 0.125 if nome == 'parapetto_angolo' else 0, 'alto'), vicino(6 / 16, 0.4, 0.0625, 'spesso')]
    elif nome == 'lanterna_strada':
        righe += [vicino(48 / 16, 3, 0, 'palo'), vicino((m.ferma[0][3] - m.ferma[0][0]) / 16, 0.3, 0, 'scatola del palo')]
    return righe


if __name__ == '__main__':
    tavolozza()
    modelli = [pezzo() for pezzo in PEZZI]
    for modello in modelli:
        misure = controlla(modello)
        modello.scrivi()
        ing = ingombro(modello)
        print(f"{modello.nome}: {12 * len(modello.cubi)} triangoli, {len(modello.cubi)} cubi, texture {modello.immagini[0][1].w}×{modello.immagini[0][1].h},",
              ' × '.join(f'{b - a:g}' for a, b in ing), 'm;', '; '.join(misure))
    scrivi_pezzi(modelli)
    scene()
