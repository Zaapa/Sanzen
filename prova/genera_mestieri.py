"""Disegna gli arredi amb_* dei mestieri (SNZ-109): l'erborista, la Fucina, il Laboratorio, e due mobili per la casa.

Le regole sono quelle di genera_arredi.py: il muro dalla parte di +Z, il davanti a −Z, un arredo di più celle va verso +X.

    python prova/genera_mestieri.py
"""
import math
import random

from genera_ambienti import T, assi, piastrelle
from genera_arredi import Arredo, dorsi, ferro, gambe, legno, stoffa, tappeto, tavola_insegna
from genera_edifici import CHIARO, FERRO, LEGNO, PIETRA, SCURO, ampolla, mattoni, tronchi

FOGLIE, GERMOGLI, COCCIO, RAME = T['erba fresca'], T['germogli'], T['terracotta'], T['rame']


def foglie(w, h, seme, toni=FOGLIE):
    return piastrelle(w, h, toni, seme, w * h // 7, (1, 3))


def vetro(seme):
    return piastrelle(16, 16, CHIARO[2:] + T['lino'][2:], seme, 24, (1, 3))


def liquidi(seme):
    return {'viola': piastrelle(16, 16, T['pozione viola'], seme, 34, (2, 4)), 'verde': piastrelle(16, 16, T['pozione verde'], seme + 1, 34, (2, 4)),
            'azzurra': piastrelle(16, 16, T['vortice'][2:], seme + 2, 34, (2, 4))}


def braci(w, h, seme):
    return piastrelle(w, h, [FERRO[0], FERRO[1], T['fiamma'][0], FERRO[0]], seme, w * h // 6, (1, 3))


# ---- dell'erborista -------------------------------------------------------------------------------------------

def mazzi_erbe():
    """Un bastone di due celle con sei mazzi a seccare: si appende alle travi, la cima è a y = 16."""
    m = Arredo('amb_mazzi_erbe', {'legno': legno(48, 16, 1201, SCURO), 'verdi': foglie(16, 16, 1202), 'secche': foglie(16, 16, 1203, T['foglie ocra'][1:4]), 'viola': foglie(16, 16, 1204, T['fiori viola']),
                                  'spago': stoffa(16, 16, T['tela'], 1205)})
    m.sc('bastone', -8, 13, -1, 32, 2, 2, 'legno')
    for i, x in enumerate((-5, 20)):
        m.sc(f'spago_{i + 1}', x, 15, -0.5, 1, 1, 1, 'spago')
    for i, (x, alto, quale, g) in enumerate(((-6, 9, 'verdi', 8), (-1, 7, 'viola', -10), (4, 10, 'secche', 5), (9, 8, 'verdi', -6), (14, 7, 'secche', 12), (19, 9, 'viola', -8))):
        m.sc(f'legaccio_{i + 1}', x + 0.5, 10, -1.5, 2, 3, 3, 'spago')
        m.sc(f'mazzo_{i + 1}', x - 1, 10 - alto, -2.5, 5, alto, 5, quale, (0, g, 0))
    return m


def fioriera():
    """Una cassetta di due celle per il davanzale, di fuori: il muro a +Z, l'orlo della terra a y = 6."""
    m = Arredo('amb_fioriera', {'assi': legno(32, 16, 1211), 'terra': stoffa(32, 16, T['terra'], 1212), 'foglie': foglie(16, 16, 1213), 'rossi': foglie(16, 16, 1214, T['fiori rossi']), 'bianchi': foglie(16, 16, 1215, T['fiori bianchi'])})
    m.sc('cassetta', -7, 0, 1, 30, 6, 7, {'lati': 'assi', 'up': 'terra', 'down': 'assi'})
    for i, x in enumerate((-5, 18)):
        m.sc(f'mensola_{i + 1}', x, -3, 3, 3, 3, 4, 'assi')
    for i, (x, alto) in enumerate(((-4, 5), (2, 3), (8, 6), (14, 4), (19.5, 5))):
        m.sc(f'cespo_{i + 1}', x - 2, 6, 2, 4, alto, 5, 'foglie', (0, 12 * i + 5, 0))
        m.sc(f'fiore_{i + 1}', x - 2.5, 5 + alto, 0.5 + i % 2, 3, 2, 3, 'rossi' if i % 2 else 'bianchi', (0, 12 * i + 5, 0))
    m.sc('pendente_1', -6, 1, 0, 4, 6, 1, 'foglie')
    m.sc('pendente_2', 11, 2, 0, 5, 5, 1, 'foglie')
    return m


def pianta_vaso():
    """Un cespo fiorito nel suo vaso, alto 1,1 m."""
    m = Arredo('amb_pianta_vaso', {'coccio': stoffa(16, 16, COCCIO, 1221), 'terra': stoffa(16, 16, T['terra'], 1222), 'foglie': foglie(16, 16, 1223), 'fiori': foglie(16, 16, 1224, T['fiori viola'])})
    m.sc('vaso', -4, 0, -4, 8, 6, 8, 'coccio')
    m.sc('orlo', -5, 6, -5, 10, 2, 10, {'lati': 'coccio', 'up': 'terra', 'down': 'coccio'})
    m.sc('cespo_1', -3.5, 8, -3.5, 7, 7, 7, 'foglie', (0, 10, 0))
    m.sc('cespo_2', -6, 9, -1, 12, 3, 2, 'foglie', (0, 40, 0))
    m.sc('cespo_3', -1, 10, -6, 2, 3, 12, 'foglie', (0, 30, 0))
    for i, (x, y, z) in enumerate(((-4, 14, -2), (1, 15.5, -3), (2, 14.5, 2), (-3, 13, 3))):
        m.sc(f'fiore_{i + 1}', x, y, z, 2, 2, 2, 'fiori', (0, 20 * i + 5, 0))
    return m


def pianta_alta():
    """Un alberello da serra nel suo mastello, alto 2,4 m."""
    m = Arredo('amb_pianta_alta', {'doghe': tronchi(16, 16, LEGNO[:4], 1231), 'ferro': ferro(16, 16, 1232), 'terra': stoffa(16, 16, T['terra'], 1233), 'tronco': legno(16, 32, 1234, SCURO), 'foglie': foglie(32, 32, 1235), 'chiare': foglie(16, 16, 1236, FOGLIE[2:])})
    m.sc('mastello', -5, 0, -5, 10, 9, 10, {'lati': 'doghe', 'up': 'terra', 'down': 'doghe'})
    m.sc('cerchio', -5.5, 6, -5.5, 11, 1, 11, 'ferro')
    m.sc('tronco', -1, 9, -1, 2, 14, 2, 'tronco')
    m.sc('chioma_1', -6, 20, -5.5, 12, 8, 11, 'foglie', (0, 10, 0))
    m.sc('chioma_2', -4.5, 27, -5, 9, 8, 9, 'foglie', (0, -18, 0))
    m.sc('chioma_3', -2, 34, -3, 5, 5, 5, 'chiare', (0, 30, 0))
    for i, (x, y, z, g) in enumerate(((-9, 22, -2, 20), (5, 24, -1, -25), (-2, 23, -9, 8), (-1, 21, 5, -12))):
        m.sc(f'ramo_{i + 1}', x, y, z, 4, 3, 4, 'chiare', (0, g, 0))
    return m


def cassettini(w, h, seme, lungo=7, alto=5):
    """Il davanti di un mobile da speziale: file di cassettini col pomo d'ottone, dipinti."""
    t = legno(w, h, seme)
    for y in range(0, h - alto + 1, alto):
        for x in range(0, w - lungo + 1, lungo):
            t.rett(x, y + alto - 1, lungo, 1, SCURO[0])
            t.rett(x + lungo - 1, y, 1, alto, SCURO[0])
            t.rett(x, y, lungo - 1, 1, LEGNO[3])
            t.rett(x + lungo // 2 - 1, y + 2, 2, 1, T['oro'][1])
    return t


def speziale():
    """Il mobile da speziale: due celle, dodici cassettini sotto, barattoli in vista sopra, alto 2,3 m."""
    m = Arredo('amb_speziale', {'cassetti': cassettini(32, 32, 1241), 'legno': legno(32, 48, 1242), 'scuro': legno(48, 16, 1243, SCURO), 'coccio': stoffa(16, 16, COCCIO, 1244), 'verde': foglie(16, 16, 1245),
                                'ocra': foglie(16, 16, 1246, T['foglie ocra'][1:4]), 'lino': stoffa(16, 16, T['lino'], 1247)})
    m.sc('corpo', -7, 0, -4, 30, 17, 11, 'legno')
    m.sc('cassetti', -6, 1, -5, 28, 15, 2, {'lati': 'legno', 'up': 'legno', 'down': 'legno', 'north': ('cassetti', 0, 0)})
    m.sc('piano', -8, 17, -6, 32, 2, 13, 'scuro')
    m.sc('fondo', -6, 19, 5.5, 28, 16, 1, 'scuro')
    for i, x in enumerate((-8, 22)):
        m.sc(f'fianco_{i + 1}', x, 19, 0, 2, 16, 7, 'legno')
    m.sc('ripiano', -6, 26, 0.5, 28, 1, 5, 'legno')
    m.sc('cornice', -8.5, 35, -1, 33, 2, 9, 'scuro')
    for i, (x, y, w, alto, quale) in enumerate(((-5, 19, 4, 5, 'coccio'), (0, 19, 4, 4, 'verde'), (5, 19, 3, 5, 'lino'), (9, 19, 5, 4, 'coccio'), (15, 19, 3, 5, 'ocra'), (18.5, 19, 3, 4, 'lino'),
                                                (-5, 27, 3, 5, 'ocra'), (-1, 27, 4, 4, 'lino'), (4, 27, 4, 5, 'coccio'), (9, 27, 3, 4, 'verde'), (13, 27, 4, 5, 'coccio'), (18, 27, 3, 5, 'verde'))):
        m.sc(f'barattolo_{i + 1}', x, y, 1.5, w, alto, 4, quale)
    return m


def mortaio():
    m = Arredo('amb_mortaio', {'pietra': stoffa(16, 16, PIETRA, 1251), 'legno': legno(16, 16, 1252), 'foglie': foglie(16, 16, 1253)})
    m.sc('piede', -2, 0, -2, 4, 1, 4, 'pietra')
    m.sc('coppa', -3, 1, -3, 6, 4, 6, {'lati': 'pietra', 'up': 'foglie', 'down': 'pietra'})
    m.sc('pestello', 0, 4, -0.5, 1, 6, 1, 'legno', (0, 0, -28))
    for i, (x, z) in enumerate(((5, -2), (-6, 2))):
        m.sc(f'foglia_{i + 1}', x, 0, z, 3, 1, 2, 'foglie', (0, 30 * i + 15, 0))
    return m


def bilancia():
    m = Arredo('amb_bilancia', {'oro': stoffa(16, 16, T['oro'], 1261), 'legno': legno(16, 16, 1262, SCURO), 'erbe': foglie(16, 16, 1263)})
    m.sc('base', -3, 0, -2, 6, 1, 4, 'legno')
    m.sc('asta', -0.5, 1, -0.5, 1, 9, 1, 'oro')
    m.sc('giogo', -6, 9, -0.5, 12, 1, 1, 'oro', (0, 0, 6), [0, 9.5, 0])
    for i, (x, y) in enumerate(((-5.5, 3), (5.5, 4))):
        m.sc(f'filo_{i + 1}', x - 0.5, y + 0.5, -0.5, 1, 5, 1, 'oro')
        m.sc(f'piatto_{i + 1}', x - 2, y, -2, 4, 1, 4, 'oro')
    m.sc('erbe', -7, 4, -1.5, 3, 1, 3, 'erbe')
    return m


def cesto():
    """Un cesto di vimini colmo d'erbe appena colte."""
    vimini = stoffa(16, 16, T['tela'], 1271)
    for y in range(0, 16, 2):
        for x in range(y % 4, 16, 4):
            vimini.rett(x, y, 2, 1, T['cuoio'][2])
    m = Arredo('amb_cesto', {'vimini': vimini, 'orlo': stoffa(16, 16, T['cuoio'], 1272), 'foglie': foglie(16, 16, 1273), 'fiori': foglie(16, 16, 1274, T['fiori bianchi'])})
    m.sc('cesto', -5, 0, -4, 10, 6, 8, 'vimini')
    m.sc('orlo', -5.5, 5.5, -4.5, 11, 1, 9, 'orlo')
    m.sc('erbe_1', -4, 6.5, -3, 5, 4, 6, 'foglie', (0, 14, 0))
    m.sc('erbe_2', 0.5, 6.5, -3, 4, 3, 5, 'foglie', (0, -20, 0))
    m.sc('fiori', -2, 10, -1, 3, 1, 3, 'fiori', (0, 25, 0))
    for i, z in enumerate((-4, 3)):
        m.sc(f'manico_{i + 1}', -0.5, 6.5, z, 1, 6, 1, 'orlo')
    m.sc('manico_3', -0.5, 12.5, -4, 1, 1, 8, 'orlo')
    return m


def edera():
    """Rampicante su una cella di muro alta due: il muro a +Z, sporge 3 voxel. Solo aspetto."""
    r = random.Random(1281)
    m = Arredo('amb_edera', {'foglie': foglie(16, 32, 1281), 'chiare': foglie(16, 16, 1282, FOGLIE[2:]), 'rosse': foglie(16, 16, 1283, T['foglie rosse'])})
    for i, (x, y, w, h) in enumerate(((-7, 0, 9, 10), (-3, 8, 9, 9), (-6, 15, 7, 8), (1, 16, 6, 12), (-4, 24, 6, 6))):
        m.sc(f'manto_{i + 1}', x, y, 5 + i % 3 / 2, w, h, 2, 'foglie')
    for i in range(9):
        m.sc(f'foglia_{i + 1}', r.randint(-7, 3), 3 * i + r.randint(0, 2), 4, 3, 3, 1, 'rosse' if i % 4 == 2 else 'chiare', (0, 0, r.choice((-20, 15, 30))))
    return m


def tenda():
    """Una tenda tirata da una parte, di due celle, per l'alcova: il bastone è a 3,3 m e niente scende sotto i 3, perché ci passa
    la camera."""
    pieghe = stoffa(32, 64, T['tenda verde'], 1291)
    for x in range(0, 32, 4):
        pieghe.rett(x, 0, 1, 64, T['tenda verde'][0])
    m = Arredo('amb_tenda', {'telo': pieghe, 'orlo': stoffa(32, 16, T['ricamo'], 1292), 'legno': legno(48, 16, 1293, SCURO)})
    m.sc('bastone', -8, 53, -1, 32, 2, 2, 'legno')
    for i, (x, w, z) in enumerate(((-7, 5, -1.5), (-2, 4, -2.5), (2, 4, -1.5))):
        m.sc(f'piega_{i + 1}', x, 2, z, w, 51, 3, 'telo')
        m.sc(f'orlo_{i + 1}', x, 0, z, w, 2, 3, 'orlo')
    m.sc('laccio', -7.5, 18, -3, 14, 2, 6, 'orlo')
    m.sc('balza', 6, 48, -0.5, 18, 5, 1, 'telo')
    return m


def tramezzo():
    """Una parete di assi larga una cella e alta 4 m, spessa un quarto: divide le stanze di un edificio, sul mezzo della cella."""
    m = Arredo('amb_tramezzo', {'assi': tronchi(48, 64, LEGNO, 1294), 'scuro': legno(16, 64, 1295, SCURO)})
    m.sc('parete_1', -6, 2, -1, 14, 14, 2, 'assi')
    m.sc('parete_2', -6, 18, -1, 14, 44, 2, 'assi')
    for i, (x, y) in enumerate(((-8, 0), (-6, 16), (-8, 62))):
        m.sc(f'traversa_{i + 1}', x, y, -2, 8 - x, 2, 4, 'scuro')
    m.sc('montante', -8, 2, -2, 2, 60, 4, 'scuro')
    return m


# La volta della serra, in voxel: un quarto di superellisse, quasi dritto dal muretto e poi sempre più piano, fino al muro sotto il
# colmo. Si disegna come ciò che sta contro un muro, coi vetri verso −Z e la casa a +Z; la volta va lungo X.
MURETTO, PIEDE, LARGA, ALTA, TONDA, FILE = 16, -2, 106, 84, 2.5, 8
CAMPATA = 56  # da un arco all'altro, 3,5 m: quattro per 14 m
STIPITE = 72  # dove comincia il muro di legno della facciata


def sulla_curva(t):
    return PIEDE + LARGA * (1 - math.cos(t) ** (2 / TONDA)), MURETTO + ALTA * math.sin(t) ** (2 / TONDA)


def quota(z):
    """Quanto è alta la volta a quella distanza dal fianco."""
    return MURETTO + ALTA * (1 - min(1, max(0, 1 - (z - PIEDE) / LARGA)) ** TONDA) ** (1 / TONDA)


def giunture():
    """I punti in cui si incontrano le file di lastre: più fitti dove la curva gira di più, così si legge tonda. Numeri interi: così
    anche il mezzo di ogni lastra sta sulla griglia di Blockbench."""
    punti = [sulla_curva(math.pi / 2 * i / 2000) for i in range(2001)]
    versi = [math.atan2(b[0] - a[0], b[1] - a[1]) for a, b in zip(punti, punti[1:])]
    passi = [0.0]
    for i in range(1, 2000):
        passi.append(passi[-1] + math.sqrt(max(0, versi[i] - versi[i - 1]) * math.dist(punti[i], punti[i + 1])))
    scelti = [punti[0], *(punti[next(i for i, v in enumerate(passi) if v >= passi[-1] * f / FILE)] for f in range(1, FILE)), punti[-1]]
    return [(round(z), round(y)) for z, y in scelti]


def lungo_la_curva(m, nome, x, w, sopra, spesso, materiali):
    """Una scatola per fila, larga `w` da `x`: la faccia di fuori sta `sopra` voxel oltre la curva."""
    for i, ((z0, y0), (z1, y1)) in enumerate(zip(GIUNTURE, GIUNTURE[1:])):
        verso, lunga = math.atan2(z1 - z0, y1 - y0), math.ceil(math.hypot(z1 - z0, y1 - y0))
        y, z = (y0 + y1) / 2, (z0 + z1) / 2
        m.sc(f'{nome}_{i + 1}', x, y - lunga / 2, z - sopra, w, lunga, spesso, materiali, (round(math.degrees(verso), 3), 0, 0), [x + w / 2, y, z])


GIUNTURE = giunture()


def telaio(nome):
    return Arredo(nome, {'telaio': legno(64, 64, 1302, T['fiori bianchi'][:3])})


def vetri(nome):
    """Lastre a due facce, che disegna materiali/vetro_serra.tres."""
    return Arredo(nome, {'vetro': piastrelle(64, 48, T['fiori bianchi'][2:], 1303, 60, (2, 5))})


def solo_facce(m, *tiene):
    for cubo in m.cubi:
        for lato in cubo['faces']:
            if lato not in tiene:
                cubo['faces'][lato] = {'texture': None, 'uv': [0, 0, 0, 0]}
    return m


def serra_volta():
    """Una campata della volta, l'origine nel mezzo: un listello di un voxel a ogni giuntura, e uno in piedi a metà."""
    m = telaio('amb_serra_volta')
    for i, (z, y) in enumerate(GIUNTURE[:-1]):
        prima, dopo = GIUNTURE[max(0, i - 1)], GIUNTURE[i + 1]
        verso = round(math.degrees(math.atan2(dopo[0] - prima[0], dopo[1] - prima[1])), 3)
        m.sc(f'giuntura_{i + 1}', -CAMPATA / 2, y - 0.5, z - 0.5, CAMPATA, 1, 2, 'telaio', (verso, 0, 0), [0, y, z])
    lungo_la_curva(m, 'listello', -0.5, 1, 0.5, 2, 'telaio')
    return m


def serra_volta_vetro():
    m = vetri('amb_serra_volta_vetro')
    lungo_la_curva(m, 'lastra', -CAMPATA / 2, CAMPATA, 0, 1, 'vetro')
    return solo_facce(m, 'north', 'south')


def serra_arco():
    """Un arco che regge la volta: largo 3 voxel, e 4 verso dentro."""
    m = telaio('amb_serra_arco')
    lungo_la_curva(m, 'arco', -1.5, 3, 1, 4, 'telaio')
    return m


def serra_testa():
    """Il telaio che chiude la volta sul davanti e sul retro, sotto il suo arco: due listelli e la soglia, larghi un voxel e
    spessi due, perché il vetro resti in mezzo."""
    m = telaio('amb_serra_testa')
    mezzo = STIPITE // 2
    for i in (0, 1):
        m.sc(f'soglia_{i + 1}', -1, MURETTO, i * mezzo, 2, 1, mezzo, 'telaio')
        da = i * mezzo or next(z for z in range(STIPITE) if quota(z) > 58)  # parte dalla curva
        m.sc(f'traversa_{i + 1}', -1, 58, da, 2, 1, (i + 1) * mezzo - da, 'telaio')
    m.sc('chiusura', -1, 95, STIPITE, 2, 2, LARGA + PIEDE - STIPITE, 'telaio')  # sopra il muro, dove l'arco non arriva
    for i, (giu, su) in enumerate(((MURETTO, 58), (58, math.floor(quota(mezzo)) - 1))):
        m.sc(f'listello_{i + 1}', -1, giu + 1, mezzo, 2, su - giu - 1, 1, 'telaio')
    return m


def serra_testa_vetro():
    """Il vetro di amb_serra_testa: strisce che seguono la curva, coi gradini nascosti dall'arco."""
    m = vetri('amb_serra_testa_vetro')
    # In basso la curva è ripida: strisce sdraiate; in alto è piana: strisce in piedi.
    y, n = MURETTO, 0
    taglio = next(v for v in range(0, STIPITE) if quota(v) - quota(v - 1) < 1)
    for z0 in range(-1, taglio + 1, 3):
        cima = round(min(quota(z0 + 1), quota(taglio)) if z0 + 3 <= taglio else quota(taglio))
        if cima > y:
            for a in range(z0 + 1, STIPITE, 48):
                n += 1
                m.sc(f'riga_{n}', -0.5, y, a, 1, cima - y, min(48, STIPITE - a), 'vetro')
            y = cima
    for a in range(taglio, STIPITE, 8):
        largo = min(8, STIPITE - a)
        n += 1
        m.sc(f'colonna_{n}', -0.5, y, a, 1, max(1, math.floor(quota(a + largo / 2)) - y), largo, 'vetro')
    return solo_facce(m, 'east', 'west')


def vetrata():
    """Una cella di vetrata: un montante e una traversa sottili, da una parte sola perché gli altri sono della cella accanto; l'esterno è
    a −Z. Il vetro è amb_vetrata_vetro, nello stesso posto."""
    m = Arredo('amb_vetrata', {'telaio': legno(32, 16, 1301, SCURO)})
    m.sc('montante', -8, 0, -1.5, 1, 16, 3, 'telaio')
    m.sc('traversa', -7, 0, -1.5, 15, 1, 3, 'telaio')
    return m


def vetrata_vetro():
    """Due facce sole, che disegna materiali/vetro.tres: la texture è quella di amb_finestra_vetro, della stessa misura."""
    m = Arredo('amb_vetrata_vetro', {'vetro': piastrelle(32, 32, T['vetro acceso'], 985, 40, (2, 5))})
    m.sc('vetro', -8, 0, -0.5, 16, 16, 1, {'lati': ('vetro', 0, 0), 'up': 'vetro', 'down': 'vetro'})
    return solo_facce(m, 'north', 'south')


def pergola():
    """Una cella di pergolato, da posare a 3 m da terra: i correnti, il fogliame d'autunno sopra e qualche tralcio corto."""
    m = Arredo('amb_pergola', {'legno': legno(32, 16, 1311, SCURO), 'verdi': foglie(16, 16, 1312), 'rosse': foglie(16, 16, 1313, T['foglie rosse'][1:5]), 'ocra': foglie(16, 16, 1314, T['foglie ocra'][1:5])})
    for i, x in enumerate((-6, 3)):
        m.sc(f'corrente_{i + 1}', x, 0, -8, 2, 3, 16, 'legno')
    m.sc('traverso', -8, 3, -2, 16, 2, 3, 'legno')
    for i, (x, y, z, w, h, d) in enumerate(((-7.5, 4, -8, 8, 3, 7), (-1, 5, -6, 9, 4, 8), (-7, 4, -1, 7, 4, 9), (0, 4.5, 1, 7, 3, 7))):
        m.sc(f'fronda_{i + 1}', x, y, z, w, h, d, ('verdi', 'rosse', 'verdi', 'ocra')[i])
    for i, (x, z) in enumerate(((-2, -6.5), (0.5, 2.5), (-3.5, 5))):
        m.sc(f'tralcio_{i + 1}', x, -3 - i, z, 3, 7 + i, 2, ('verdi', 'rosse', 'verdi')[i])
    return m


def insegna_erborista():
    """Un mortaio con tre foglie."""
    m = tavola_insegna('amb_insegna_erborista', {'foglie': foglie(16, 16, 1321, FOGLIE[1:]), 'pietra': stoffa(16, 16, PIETRA[2:], 1322)})
    for i, (y, z, h, d, toppa) in enumerate(((7, -15, 2, 6, 'pietra'), (9, -16.5, 4, 9, 'pietra'), (13, -18.5, 3, 4, 'foglie'), (14, -14, 5, 4, 'foglie'), (13, -9.5, 3, 4, 'foglie'))):
        m.sc(f'segno_{i + 1}', -2.5, y, z, 5, h, d, toppa)
    return m


def semenzaio():
    """Il banco dei semi: due celle di terra in cassetta, coi germogli in fila e un annaffiatoio sotto."""
    m = Arredo('amb_semenzaio', {'assi': assi(32, 16, LEGNO, 1301), 'scuro': legno(16, 16, 1302, SCURO), 'terra': stoffa(32, 16, T['terra'], 1303), 'germogli': foglie(16, 16, 1304, GERMOGLI + FOGLIE[2:]), 'foglie': foglie(16, 16, 1305), 'rame': ferro(16, 16, 1306, RAME)})
    gambe(m, -6, 22, -5, 6, 10)
    m.sc('cassetta', -7, 10, -6, 30, 5, 13, {'lati': 'assi', 'up': 'terra', 'down': 'assi'})
    m.sc('orlo_1', -8, 13, -7, 32, 3, 1, 'assi')
    m.sc('orlo_2', -8, 13, 7, 32, 3, 1, 'assi')
    m.sc('ripiano', -5, 3, -4, 26, 1, 9, 'assi')
    for i in range(10):
        alto = 2 + (i * 7) % 4
        m.sc(f'germoglio_{i + 1}', -5 + 6 * (i % 5), 15, -3.5 + 6 * (i // 5), 2, alto, 2, 'germogli' if i % 3 else 'foglie', (0, 5 + 25 * i % 80, 0))
    m.sc('annaffiatoio', 1, 4, -2, 6, 5, 5, 'rame')
    m.sc('becco', 7, 6, 0, 5, 1, 1, 'rame', (0, 0, 25))
    return m


# ---- della Fucina ---------------------------------------------------------------------------------------------

def forgia():
    """Il focolare da forgia: tre celle per due, le braci a 1 m, la cappa di ferro fino a 5 m; più su va amb_forgia_canna. Il
    fuoco e la luce li mette scenes/visual/amb_forgia.tscn."""
    m = Arredo('amb_forgia', {'pietra': mattoni(48, 32, T['roccia scura'], 1311), 'orlo': mattoni(48, 48, PIETRA, 1312), 'braci': braci(48, 32, 1313), 'cappa': ferro(48, 32, 1314), 'canna': ferro(32, 48, 1315),
                              'rame': ferro(48, 16, 1316, RAME)})
    m.sc('zoccolo', -8, 0, -18, 48, 3, 34, 'orlo')
    m.sc('corpo', -7, 3, -17, 46, 11, 32, 'pietra')
    for i, (x, z, w, p) in enumerate(((-8, -18, 48, 4), (-8, 12, 48, 4), (-8, -14, 4, 26), (36, -14, 4, 26))):
        m.sc(f'orlo_{i + 1}', x, 14, z, w, 3, p, 'orlo')
    m.sc('braci', -4, 14, -14, 40, 2, 26, 'braci')
    for i, (x, z) in enumerate(((-7, -17), (36, -17), (-7, 12), (36, 12))):
        m.sc(f'montante_{i + 1}', x, 17, z, 3, 21, 3, 'canna')
    m.sc('cappa_1', -8, 38, -18, 48, 6, 34, {'lati': 'cappa', 'up': 'orlo', 'down': 'orlo'})
    m.sc('cappa_2', -3, 44, -14, 38, 6, 26, 'cappa')
    m.sc('cappa_3', 3, 50, -10, 26, 6, 18, 'cappa')
    m.sc('canna', 8, 56, -8, 16, 24, 14, 'canna')
    for i, z in enumerate((-18.5, 15.5)):
        m.sc(f'bordo_{i + 1}', -7, 39, z, 46, 2, 1, 'rame')
    m.socket('socket_luce', (16, 24, -2))
    return m


def forgia_canna():
    """La canna di ferro di amb_forgia che continua in su per 2,25 m: si posa nello stesso posto, 5 m più in alto."""
    m = Arredo('amb_forgia_canna', {'canna': ferro(32, 48, 1561), 'rame': ferro(32, 16, 1562, RAME)})
    m.sc('canna', 8, 0, -8, 16, 36, 14, 'canna')
    m.sc('fascia', 7, 10, -9, 18, 2, 16, 'rame')
    return m


def insegna_fucina():
    """Un martello, e la fiamma sotto."""
    m = tavola_insegna('amb_insegna_fucina', {'rame': ferro(16, 16, 1563, RAME), 'fuoco': stoffa(16, 16, T['fiamma'][:3], 1564)})
    for i, (y, z, h, d, w, toppa) in enumerate(((15, -17, 4, 8, 5, 'ferro'), (9, -14, 6, 2, 6, 'scuro'), (6.5, -17, 3, 9, 5, 'fuoco'), (8.5, -10.5, 4, 3, 4, 'fuoco'), (8.5, -18.5, 3, 3, 4, 'fuoco'), (6, -15, 1, 4, 6, 'rame'))):
        m.sc(f'segno_{i + 1}', -w / 2, y, z, w, h, d, toppa)
    return m


def mantice():
    """Il mantice grande, a terra sul suo cavalletto: il becco guarda +X."""
    m = Arredo('amb_mantice', {'legno': assi(32, 16, LEGNO, 1321), 'scuro': legno(32, 16, 1322, SCURO), 'cuoio': stoffa(32, 16, T['cuoio'], 1323), 'ferro': ferro(16, 16, 1324)})
    for i, (x, z) in enumerate(((-5, -6), (-5, 3), (9, -6), (9, 3))):
        m.sc(f'gamba_{i + 1}', x, 0, z, 3, 9, 3, 'scuro')
    m.sc('asse_1', -7, 9, -7, 22, 2, 14, 'legno')
    m.sc('soffietto_1', -6, 11, -6, 20, 3, 12, 'cuoio')
    m.sc('costola', -7, 13.5, -6.5, 22, 1, 13, 'scuro')
    m.sc('soffietto_2', -5, 14.5, -5.5, 18, 3, 11, 'cuoio')
    m.sc('asse_2', -7, 17.5, -7, 22, 2, 14, 'legno')
    m.sc('becco_1', 14, 11, -3, 6, 5, 6, 'ferro')
    m.sc('becco_2', 20, 12, -1.5, 6, 3, 3, 'ferro')
    m.sc('leva', -11, 22, -1, 24, 2, 2, 'scuro', (0, 0, 12), [4, 22, 0])
    m.sc('tirante', -6.5, 19.5, -0.5, 1, 2, 1, 'ferro')
    return m


def carrello():
    """Il carrello della miniera, carico di minerale."""
    m = Arredo('amb_carrello', {'assi': assi(32, 16, LEGNO[:4], 1331), 'ferro': ferro(32, 16, 1332), 'sasso': stoffa(16, 16, T['roccia scura'], 1333), 'vena': stoffa(16, 16, T['minerale'], 1334)})
    m.sc('telaio', -9, 3, -5, 22, 2, 10, 'ferro')
    m.sc('cassone', -8, 5, -6, 20, 9, 12, 'assi')
    for i, x in enumerate((-6, 8)):
        m.sc(f'fascia_{i + 1}', x, 5.5, -6.5, 2, 9, 13, 'ferro')
        for j, z in enumerate((-7, 5)):
            m.sc(f'ruota_{i + 1}{j + 1}', x - 1.5, 0, z, 5, 6, 2, 'ferro')
    for i, (x, y, z, w, quale, g) in enumerate(((-6, 13, -4, 7, 'sasso', 12), (2, 13, -5, 6, 'sasso', -18), (-1, 14, 0, 6, 'sasso', 30), (-3, 18, -3, 4, 'vena', 20), (5, 17, 0, 4, 'vena', -10), (-7, 14, 1, 4, 'vena', 5))):
        m.sc(f'sasso_{i + 1}', x, y, z, w, w - 1, w, quale, (0, g, 0))
    m.sc('timone', 13, 4, -1, 8, 1, 2, 'ferro')
    return m


def carbone():
    """La cassa del carbone con la pala."""
    m = Arredo('amb_carbone', {'assi': assi(16, 16, LEGNO[:4], 1341), 'scuro': legno(16, 32, 1342, SCURO), 'nero': stoffa(16, 16, FERRO[:2] + T['roccia scura'][:1], 1343), 'ferro': ferro(16, 16, 1344, CHIARO)})
    m.sc('cassa', -7, 1, -6, 14, 8, 13, {'lati': 'assi', 'up': 'nero', 'down': 'assi'})
    for i, (x, z) in enumerate(((-7.5, -6.5), (5.5, -6.5), (-7.5, 5.5), (5.5, 5.5))):
        m.sc(f'spigolo_{i + 1}', x, 0, z, 2, 10, 2, 'scuro')
    for i, (x, z, w, g) in enumerate(((-5, -4, 5, 15), (0, -3, 6, -20), (-3, 1, 5, 35))):
        m.sc(f'pezzo_{i + 1}', x, 8.5, z, w, 3, w - 1, 'nero', (0, g, 0))
    m.sc('manico', 3, 9, 3, 1, 14, 1, 'scuro', (0, 0, -14))
    m.sc('pala', 1.5, 6, 2.5, 5, 5, 1, 'ferro', (0, 0, -14), [3.5, 16, 3.5])
    return m


def crogiolo():
    """Il metallo fuso nel suo treppiede."""
    m = Arredo('amb_crogiolo', {'ferro': ferro(16, 16, 1351), 'coccio': stoffa(16, 16, T['roccia scura'], 1352)}, {'fuso': piastrelle(16, 16, T['fiamma'], 1353, 40, (2, 4))})
    for i, (x, z) in enumerate(((-5, -5), (4, -5), (-5, 4), (4, 4))):
        m.sc(f'piede_{i + 1}', x, 0, z, 1, 7, 1, 'ferro')
    m.sc('anello', -5.5, 7, -5.5, 11, 1, 11, 'ferro')
    m.sc('coppa', -4, 3, -4, 8, 8, 8, 'coccio')
    m.sc('orlo', -5, 11, -5, 10, 1, 10, 'coccio')
    m.sc('fuso', -3, 11.5, -3, 6, 1, 6, 'fuso')
    m.socket('socket_luce', (0, 15, 0))
    return m


def banco_lavoro():
    """Il banco con la morsa, due celle: attrezzi sul piano, cassetti sotto."""
    m = Arredo('amb_banco_lavoro', {'piano': assi(32, 16, LEGNO, 1361), 'legno': legno(32, 16, 1362), 'scuro': legno(16, 16, 1363, SCURO), 'ferro': ferro(16, 16, 1364), 'lama': ferro(16, 16, 1365, CHIARO)})
    gambe(m, -6, 22, -5, 6, 12, 'scuro', 4)
    m.sc('ripiano', -5, 3, -4, 26, 1, 9, 'legno')
    m.sc('piano', -8, 12, -6, 32, 3, 13, {'lati': 'legno', 'up': 'piano', 'down': 'legno'})
    m.sc('cassetto', 8, 8, -5.5, 9, 4, 10, 'legno')
    m.sc('pomo', 12, 9.5, -6.5, 2, 1, 1, 'lama')
    m.sc('morsa_1', -6, 15, -7, 5, 4, 3, 'ferro')
    m.sc('morsa_2', -6, 15, -3, 5, 4, 3, 'ferro')
    m.sc('vite', -4, 16.5, -10, 1, 1, 9, 'lama')
    m.sc('leva', -6, 16, -10.5, 5, 1, 1, 'lama')
    m.sc('lima', 4, 15, -1, 9, 1, 1, 'lama', (0, 24, 0))
    m.sc('martello_1', 14, 15, -3, 1, 1, 8, 'legno', (0, -16, 0))
    m.sc('martello_2', 12.5, 15, -4, 4, 2, 2, 'ferro', (0, -16, 0), [14.5, 15, 1])
    for i, x in enumerate((-3, 3)):
        m.sc(f'cassa_{i + 1}', x, 4, -2, 5, 4, 6, 'scuro')
    return m


def scaffale_lingotti():
    """Due celle di ripiani di ferro: lingotti, minerale e barre."""
    m = Arredo('amb_scaffale_lingotti', {'ferro': ferro(32, 32, 1371), 'legno': legno(32, 16, 1372), 'chiaro': ferro(16, 16, 1373, CHIARO), 'rame': ferro(16, 16, 1374, RAME), 'oro': stoffa(16, 16, T['oro'], 1375), 'vena': stoffa(16, 16, T['minerale'], 1376)})
    for i, (x, z) in enumerate(((-8, -3), (22, -3), (-8, 5), (22, 5))):
        m.sc(f'montante_{i + 1}', x, 0, z, 2, 30, 2, 'ferro')
    for i, y in enumerate((3, 12, 21)):
        m.sc(f'ripiano_{i + 1}', -7, y, -2.5, 30, 1, 9, 'legno')
    n = 0
    for x, y, quale, file in ((-5, 4, 'chiaro', 3), (9, 4, 'chiaro', 2), (-5, 13, 'rame', 3), (10, 13, 'oro', 2), (0, 22, 'chiaro', 2)):
        for j in range(file):
            for i in range(file - j):
                n += 1
                m.sc(f'lingotto_{n}', x + 4 * i + 2 * j, y + 2 * j, -1.5 + j / 2, 3, 2, 6, quale)
    for i, (x, g) in enumerate(((10, 10), (16, -15))):
        m.sc(f'minerale_{i + 1}', x, 22, -1, 5, 4, 5, 'vena', (0, g, 0))
    return m


def branda():
    """Il giaciglio di chi resta a guardare il fuoco: due celle verso +Z, il cuscino a −Z."""
    m = Arredo('amb_branda', {'legno': legno(32, 32, 1381, SCURO), 'tela': stoffa(32, 32, T['tela'], 1382), 'coperta': stoffa(16, 32, T['tenda rossa'], 1383), 'lino': stoffa(16, 16, T['lino'], 1384)})
    for i, (x, z) in enumerate(((-7, -7), (5, -7), (-7, 21), (5, 21))):
        m.sc(f'piede_{i + 1}', x, 0, z, 2, 7, 2, 'legno')
    for i, x in enumerate((-6.5, 5.5)):
        m.sc(f'sponda_{i + 1}', x, 4, -5, 1, 2, 26, 'legno')
    m.sc('telo', -5.5, 5, -6.5, 11, 1, 29, 'tela')
    m.sc('cuscino', -4, 6, -6, 8, 2, 5, 'lino', (0, 5, 0))
    m.sc('coperta', -6, 6, 5, 12, 1, 13, 'coperta')
    m.sc('rotolo', -6, 6, 18, 12, 3, 3, 'coperta')
    return m


# ---- del Laboratorio ------------------------------------------------------------------------------------------

def alambicco():
    """Due celle: il fornello con la caldaia di rame, il collo, e la boccia che si riempie."""
    m = Arredo('amb_alambicco', {'pietra': mattoni(16, 16, PIETRA, 1391), 'rame': ferro(16, 16, 1392, RAME), 'braci': braci(16, 16, 1393), 'vetro': vetro(1394), 'travi': legno(16, 16, 1395, SCURO), 'legno': legno(16, 16, 1396)}, liquidi(1397))
    m.sc('fornello', -7, 0, -7, 14, 9, 14, 'pietra')
    m.sc('bocca', -3, 2, -7.5, 6, 4, 1, 'braci')
    m.sc('caldaia_1', -6, 9, -6, 12, 9, 12, 'rame')
    m.sc('caldaia_2', -4, 18, -4, 8, 4, 8, 'rame')
    m.sc('collo_1', -2, 22, -2, 4, 6, 4, 'rame')
    m.sc('collo_2', 1, 25.5, -1, 14, 2, 2, 'rame', (0, 0, -10), [1, 26.5, 0])
    m.sc('collo_3', 13, 15.5, -1.5, 3, 9, 3, 'rame')
    m.sc('sgabello', 9, 0, -5, 11, 7, 10, 'legno')
    ampolla(m, 'boccia', 10.5, 7, -4, 8, 7, 'azzurra')
    return m


def calderone():
    """Il paiolo che bolle, sulle braci."""
    m = Arredo('amb_calderone', {'ferro': ferro(16, 16, 1401), 'braci': braci(16, 16, 1402), 'pietra': stoffa(16, 16, T['roccia'], 1403), 'legno': legno(16, 32, 1404)}, {'brodo': piastrelle(16, 16, T['pozione verde'], 1405, 34, (2, 4))})
    for i, (x, z, g) in enumerate(((-9, -3, 10), (5, -3, -15), (-3, -9, 25), (-3, 5, -8))):
        m.sc(f'sasso_{i + 1}', x, 0, z, 5, 3, 5, 'pietra', (0, g, 0))
    m.sc('braci', -5, 0, -5, 10, 2, 10, 'braci')
    m.sc('paiolo_1', -5, 3, -5, 10, 3, 10, 'ferro')
    m.sc('paiolo_2', -7, 6, -7, 14, 7, 14, 'ferro')
    m.sc('orlo', -8, 13, -8, 16, 2, 16, 'ferro')
    m.sc('brodo', -6, 14.5, -6, 12, 1, 12, 'brodo')
    m.sc('bolla_1', -3, 15, -2, 3, 1, 3, 'brodo', (0, 20, 0))
    m.sc('bolla_2', 2, 15, 1, 2, 1, 2, 'brodo', (0, -15, 0))
    m.sc('mestolo', 3, 12, -1, 1, 13, 1, 'legno', (0, 0, -20))
    # SNZ-378: niente socket_luce. La luce verde è il pezzo luce_verde dei luoghi, e un locator fa del calderone una scena a sé invece
    # di una mesh (PieceLook): il lavoro a mano non ne prende la copia, e il mestolo e il brodo restano lì mentre si mescola.
    return m


def scaffale_pozioni():
    """Due celle di bocce accese, alto 2,2 m."""
    m = Arredo('amb_scaffale_pozioni', {'legno': legno(32, 48, 1411, SCURO), 'assi': legno(32, 32, 1412), 'vetro': vetro(1413), 'travi': stoffa(16, 16, T['cuoio'], 1414)}, liquidi(1415))
    m.sc('fondo', -7, 1, 6, 30, 32, 1, 'legno')
    for i, x in enumerate((-8, 22)):
        m.sc(f'fianco_{i + 1}', x, 0, -2, 2, 34, 10, 'legno')
    for i, y in enumerate((2, 12, 22)):
        m.sc(f'ripiano_{i + 1}', -6, y, -1.5, 28, 1, 8, 'assi')
    m.sc('cima', -8, 34, -2.5, 32, 1, 11, 'assi')
    r, colori = random.Random(1418), ('viola', 'verde', 'azzurra')
    for j, y in enumerate((3, 13, 23)):
        for i, x in enumerate((-5, 0.5, 6, 11, 16)):
            ampolla(m, f'boccia_{j + 1}{i + 1}', x, y, 0.5 + r.randint(0, 1), r.choice((3, 4, 4)), r.choice((3, 4, 5)), colori[(i + 2 * j) % 3])
    return m


def libreria():
    """Due celle di libri, alta 2,5 m, coi dorsi dipinti."""
    m = Arredo('amb_libreria', {'legno': legno(48, 48, 1421, SCURO), 'assi': legno(32, 16, 1422), 'libri_1': dorsi(32, 16, 1423), 'libri_2': dorsi(32, 16, 1424), 'oro': stoffa(16, 16, T['oro'], 1425)})
    m.sc('corpo', -7, 0.5, 3, 30, 37, 4, 'legno')
    for i, x in enumerate((-8, 22)):
        m.sc(f'fianco_{i + 1}', x, 0, -3, 2, 38, 11, 'legno')
    for i, y in enumerate((1, 10, 19, 28)):
        m.sc(f'ripiano_{i + 1}', -6, y, -2.5, 28, 1, 6, 'assi')
    m.sc('cima', -8.5, 38, -3.5, 33, 2, 12, 'legno')
    n = 0
    for y, file in ((2, ((-6, 12, 7), (7, 14, 6))), (11, ((-6, 17, 6), (14, 8, 7))), (20, ((-5, 10, 7), (9, 12, 6))), (29, ((-6, 20, 7), (16, 5, 5)))):
        for x, w, alto in file:
            n += 1
            m.sc(f'libri_{n}', x, y, -1.5, w, alto, 5, {'lati': f'libri_{1 + n % 2}', 'north': (f'libri_{1 + n % 2}', n, 0), 'up': 'assi', 'down': 'assi'})
    m.sc('sfera', 5.5, 20, -1, 3, 3, 3, 'oro')
    return m


def leggio():
    """Il libro aperto sul suo leggio, il lettore sta a −Z."""
    pagine = stoffa(16, 16, T['lino'], 1431)
    for y in range(2, 8, 2):
        pagine.rett(1, y, 5, 1, T['cuoio'][1])
        pagine.rett(8, y, 3 + y // 2, 1, T['cuoio'][1])
    m = Arredo('amb_leggio', {'legno': legno(16, 16, 1432, SCURO), 'cuoio': stoffa(16, 16, [T['libri'][0]], 1433), 'pagine': pagine})
    inclina = ((-24, 0, 0), [0, 17, 0])
    m.sc('piede', -5, 0, -4, 10, 2, 8, 'legno')
    m.sc('palo', -1.5, 2, -1.5, 3, 15, 3, 'legno')
    m.sc('piano', -8, 17, -5, 16, 1, 11, 'legno', *inclina)
    m.sc('copertina', -7.5, 18, -4, 15, 1, 10, 'cuoio', *inclina)
    m.sc('pagine', -7, 19, -3.5, 14, 1, 9, {'lati': 'pagine', 'up': ('pagine', 0, 0), 'down': 'pagine'}, *inclina)
    m.sc('fermo', -7, 18, -5, 14, 2, 1, 'legno', *inclina)
    return m


def astrolabio():
    """La sfera armillare d'ottone, alta 1,4 m."""
    m = Arredo('amb_astrolabio', {'oro': stoffa(16, 16, T['oro'], 1441), 'legno': legno(16, 16, 1442, SCURO), 'mondo': stoffa(16, 16, T['coperta'], 1443)})
    m.sc('piede', -5, 0, -5, 10, 2, 10, 'legno')
    m.sc('asta', -1, 2, -1, 2, 7, 2, 'oro')
    for j, giro in enumerate(((0, 10, 0), (0, 100, 0), (80, 0, 0))):
        for i, (x, y, w, h) in enumerate(((-4, 22, 8, 1), (-4, 9, 8, 1), (-7, 12, 1, 8), (6, 12, 1, 8))):
            m.sc(f'cerchio_{j + 1}{i + 1}', x, y, -0.5, w, h, 1, 'oro', giro, [0, 16, 0])
        for i, (x, y) in enumerate(((-6, 20), (4, 20), (-6, 10), (4, 10))):
            m.sc(f'angolo_{j + 1}{i + 1}', x, y, -0.5, 2, 2, 1, 'oro', giro, [0, 16, 0])
    m.sc('mondo', -2.5, 13.5, -2.5, 5, 5, 5, 'mondo', (0, 20, 15))
    return m


def ampolle():
    """Tre bocce da tavolo nel loro sostegno."""
    m = Arredo('amb_ampolle', {'legno': legno(16, 16, 1451), 'vetro': vetro(1452), 'travi': stoffa(16, 16, T['cuoio'], 1453)}, liquidi(1454))
    m.sc('base', -7, 0, -2, 14, 1, 5, 'legno')
    for i, (x, w, alto, quale) in enumerate(((-6, 4, 4, 'viola'), (-1, 3, 6, 'verde'), (3, 3, 3, 'azzurra'))):
        ampolla(m, f'boccia_{i + 1}', x, 1, -1, w, alto, quale)
    return m


def banco_alchimia():
    """Il piano di pietra dell'alchimista, due celle: cassettini sotto, il piano a 94 cm."""
    m = Arredo('amb_banco_alchimia', {'cassetti': cassettini(32, 16, 1461, 9, 5), 'legno': legno(32, 16, 1462), 'scuro': legno(48, 16, 1463, SCURO), 'pietra': stoffa(32, 16, T['stipite'], 1464)})
    m.sc('piede', -6, 0, -3, 28, 2, 9, 'scuro')
    m.sc('corpo', -7, 2, -5, 30, 11, 12, 'legno')
    m.sc('cassetti', -5, 2.5, -5.5, 27, 10, 2, {'lati': 'legno', 'up': 'legno', 'down': 'legno', 'north': ('cassetti', 0, 0)})
    m.sc('piano', -8, 13, -6, 32, 2, 14, 'pietra')
    return m


def insegna_laboratorio():
    """Una boccia viola col collo."""
    m = tavola_insegna('amb_insegna_laboratorio', {'viola': stoffa(16, 16, T['fiori viola'], 1571), 'vetro': vetro(1572)})
    for i, (y, z, h, d, w, toppa) in enumerate(((7, -17, 5, 10, 5, 'viola'), (6.5, -15.5, 8, 7, 4, 'viola'), (14, -13.5, 4, 3, 5, 'vetro'), (18, -14.5, 1, 5, 5, 'scuro'), (9, -15, 2, 2, 6, 'vetro'))):
        m.sc(f'segno_{i + 1}', -w / 2, y, z, w, h, d, toppa)
    return m


def banderuola():
    """Sul colmo del Laboratorio: un'asta d'ottone con la luna e la stella, alta 1,9 m."""
    m = Arredo('amb_banderuola', {'oro': stoffa(16, 32, T['oro'], 1573), 'ferro': ferro(16, 16, 1574)})
    m.sc('piede', -2.5, 0, -2.5, 5, 5, 5, 'ferro')
    m.sc('asta', -0.5, 5, -0.5, 1, 22, 1, 'oro')
    m.sc('sfera', -1.5, 9, -1.5, 3, 3, 3, 'oro')
    for i, (z, y, p, h) in enumerate(((1, 14, 6, 2), (5, 16, 3, 2), (6, 18, 3, 3), (5, 21, 3, 2), (1, 23, 6, 2))):
        m.sc(f'luna_{i + 1}', -1, y, z - 4, 2, h, p, 'oro')
    m.sc('stella_1', -1, 27, -1, 2, 4, 2, 'oro')
    m.sc('stella_2', -0.5, 28, -2.5, 1, 2, 5, 'oro')
    return m


def tappeto_viola():
    return tappeto('amb_tappeto_viola', T['fiori viola'][:3], 1575)


def carta_stelle():
    """Una carta del cielo da appendere, due celle: il dietro a +Z, l'orlo di sotto a y = 0."""
    r = random.Random(1576)
    cielo = piastrelle(32, 32, T['tappeto blu'], 1576, 60, (3, 6))
    for _ in range(16):
        cielo.rett(r.randint(1, 26), r.randint(1, 16), 1, 1, T['oro'][2])
    for a, b in (((4, 5), (9, 3)), ((9, 3), (13, 8)), ((13, 8), (20, 6)), ((20, 6), (24, 12))):
        for i in range(9):
            cielo.rett(round(a[0] + (b[0] - a[0]) * i / 8), round(a[1] + (b[1] - a[1]) * i / 8), 1, 1, T['ricamo'][0])
        cielo.rett(a[0], a[1], 2, 2, T['oro'][2])
    m = Arredo('amb_carta_stelle', {'cielo': cielo, 'legno': legno(48, 16, 1577, SCURO), 'lino': stoffa(32, 32, T['lino'], 1578)})
    for i, y in enumerate((0, 20)):
        m.sc(f'asta_{i + 1}', -8, y, 5, 32, 2, 2, 'legno')
    m.sc('carta', -6.5, 1.5, 6.5, 29, 19, 1, {'lati': 'lino', 'north': ('cielo', 0, 0)})
    return m


# ---- della casa -----------------------------------------------------------------------------------------------

def credenza():
    """Due celle: due ante sotto, i piatti in mostra sopra, alta 2,1 m."""
    m = Arredo('amb_credenza', {'ante': tronchi(16, 16, LEGNO[:4], 1471), 'legno': legno(32, 48, 1472), 'scuro': legno(48, 16, 1473, SCURO), 'piatti': stoffa(16, 16, T['lino'], 1474), 'blu': stoffa(16, 16, T['tappeto blu'], 1475), 'coccio': stoffa(16, 16, COCCIO, 1476), 'oro': stoffa(16, 16, T['oro'], 1477)})
    m.sc('corpo', -7, 0, -4, 30, 14, 11, 'legno')
    for i, x in enumerate((-6, 8)):
        m.sc(f'anta_{i + 1}', x, 1.5, -4.5, 14 if i else 13, 11, 1, 'ante')
        m.sc(f'pomo_{i + 1}', x + (2 if i else 10), 7, -5.5, 1, 2, 1, 'oro')
    m.sc('piano', -8, 14, -5.5, 32, 2, 13, 'scuro')
    m.sc('fondo', -6, 16, 5.5, 28, 16, 1, 'scuro')
    for i, x in enumerate((-8, 22)):
        m.sc(f'fianco_{i + 1}', x, 16, 1, 2, 16, 6, 'legno')
    m.sc('ripiano', -6, 24, 1.5, 28, 1, 4, 'legno')
    m.sc('cima', -8.5, 32, 0, 33, 2, 8, 'scuro')
    for i, (x, y, quale) in enumerate(((-5, 25, 'piatti'), (1.5, 25, 'blu'), (8, 25, 'piatti'), (14.5, 25, 'blu'), (-4, 16, 'blu'), (14, 16, 'piatti'))):
        m.sc(f'piatto_{i + 1}', x, y, 4, 6, 6, 1, quale)
    for i, (x, w, alto) in enumerate(((3.5, 4, 5), (8.5, 3, 4))):
        m.sc(f'brocca_{i + 1}', x, 16, 1.5, w, alto, w, 'coccio')
    return m


def attaccapanni():
    """Da appendere: l'asse coi pioli, un mantello, un cappello e una bisaccia. L'orlo del mantello è a y = 0."""
    m = Arredo('amb_attaccapanni', {'legno': legno(32, 16, 1481, SCURO), 'mantello': stoffa(16, 32, T['tappeto blu'], 1482), 'cuoio': stoffa(16, 16, T['cuoio'], 1483), 'tela': stoffa(16, 16, T['tela'], 1484), 'oro': stoffa(16, 16, T['oro'], 1485)})
    m.sc('asse', -8, 20, 7, 30, 3, 1, 'legno')
    for i, x in enumerate((-4, 7, 17)):
        m.sc(f'piolo_{i + 1}', x, 21.5, 4, 1, 1, 3, 'legno')
    m.sc('mantello_1', -7, 0, 5, 8, 20, 2, 'mantello')
    m.sc('mantello_2', -6, 18, 4.5, 6, 4, 2, 'mantello')
    m.sc('fibbia', -4, 17, 4, 2, 2, 1, 'oro')
    m.sc('falda', 3, 17, 5.5, 9, 8, 1, 'tela')
    m.sc('cupola', 5.5, 19, 2.5, 4, 4, 3, 'tela')
    m.sc('cinghia', 16.5, 12, 5, 2, 11, 1, 'cuoio')
    m.sc('bisaccia', 14, 6, 4, 7, 7, 3, 'cuoio')
    return m


def insegna_casa():
    """Una casetta col tetto rosso, e un cuore sulla porta."""
    m = tavola_insegna('amb_insegna_casa', {'muro': stoffa(16, 16, T['intonaco'][1:], 1581), 'tetto': stoffa(16, 16, T['tegole'][1:4], 1582), 'cuore': stoffa(16, 16, T['fiori rossi'][1:], 1583)})
    for i, (y, z, h, d, toppa) in enumerate(((6, -16.5, 7, 9, 'muro'), (13, -18.5, 2, 13, 'tetto'), (15, -16.5, 2, 9, 'tetto'), (17, -14.5, 2, 5, 'tetto'))):
        m.sc(f'segno_{i + 1}', -2.5, y, z, 5, h, d, toppa)
    for i, (y, z, h, d) in enumerate(((10, -14.5, 1, 2), (10, -11.5, 1, 2), (9, -14.5, 1, 5), (8, -13.5, 1, 3), (7, -12.5, 1, 1))):
        m.sc(f'cuore_{i + 1}', -3, y, z, 6, h, d, 'cuore')
    return m


def tavola_apparecchiata():
    """Sopra amb_tavolo: la tovaglia, quattro posti, la zuppiera che fuma e il pane. L'origine è quella del tavolo, il piano a
    y = 0."""
    quadri = stoffa(48, 32, T['lino'], 1591)
    for x in range(0, 48, 6):
        quadri.rett(x, 0, 2, 32, T['tenda rossa'][2])
    for y in range(0, 32, 6):
        quadri.rett(0, y, 48, 2, T['tenda rossa'][1])
    m = Arredo('amb_tavola_apparecchiata', {'tovaglia': quadri, 'piatto': stoffa(16, 16, T['fiori bianchi'][1:], 1592), 'cotto': stoffa(16, 16, COCCIO, 1593), 'zuppa': stoffa(16, 16, T['foglie ocra'][3:], 1594),
                                            'ferro': ferro(16, 16, 1595, CHIARO), 'pane': stoffa(16, 16, T['pane'], 1596)})
    m.sc('tovaglia', -7.5, -2.5, -6.5, 31, 3, 14, 'tovaglia')
    for i, (x, z) in enumerate(((-4, -5.5), (13, -5.5), (-4, 2.5), (13, 2.5))):
        m.sc(f'piatto_{i + 1}', x, 0.5, z, 5, 1, 4, 'piatto')
        m.sc(f'cibo_{i + 1}', x + 1, 1, z + 1, 3, 1, 2, 'zuppa')
        m.sc(f'posata_{i + 1}', x + 5.5, 0, z, 1, 1, 4, 'ferro')
        m.sc(f'tazza_{i + 1}', x + 6.5, 0.5, z + (2 if z < 0 else 0), 2, 3, 2, 'cotto')
    m.sc('zuppiera', 4.5, 0.5, -2.5, 6, 4, 6, {'lati': 'cotto', 'up': 'zuppa', 'down': 'cotto'})
    m.sc('mestolo', 8, 4, 0, 1, 4, 1, 'ferro', (0, 0, -25))
    m.sc('pane', -4, 0.5, -1, 5, 3, 3, 'pane', (0, 12, 0))
    return m


def pentole():
    """Da appendere in cucina, due celle: la stecca coi ganci, due padelle, il paiolo di rame e un mestolo. Il muro a +Z."""
    m = Arredo('amb_pentole', {'legno': legno(32, 16, 1601, SCURO), 'ferro': ferro(16, 16, 1602), 'rame': ferro(16, 16, 1603, RAME), 'chiaro': ferro(16, 16, 1604, CHIARO)})
    m.sc('stecca', -7, 14, 6, 30, 2, 2, 'legno')
    for i, (x, w, quale) in enumerate(((-6, 6, 'ferro'), (2, 5, 'rame'))):
        m.sc(f'padella_{i + 1}', x, 8 - w, 5.5, w, w, 2, quale)
        m.sc(f'manico_{i + 1}', x + w / 2 - 0.5, 8, 6, 1, 6, 1, quale)
    m.sc('paiolo', 9, 2, 2, 6, 6, 5, 'rame')
    m.sc('ansa_1', 9, 8, 4, 1, 6, 1, 'ferro')
    m.sc('ansa_2', 14, 8, 4, 1, 6, 1, 'ferro')
    m.sc('mestolo_1', 18.5, 4, 6, 1, 10, 1, 'chiaro')
    m.sc('mestolo_2', 17.5, 2, 4.5, 3, 2, 3, 'chiaro')
    return m


PEZZI = (mazzi_erbe, fioriera, pianta_vaso, pianta_alta, speziale, mortaio, bilancia, cesto, edera, tenda, semenzaio,
         tramezzo, serra_volta, serra_volta_vetro, serra_arco, serra_testa, serra_testa_vetro, vetrata, vetrata_vetro, pergola, insegna_erborista,
         forgia, mantice, carrello, carbone, crogiolo, banco_lavoro, scaffale_lingotti, branda,
         alambicco, calderone, scaffale_pozioni, libreria, leggio, astrolabio, ampolle, banco_alchimia, credenza, attaccapanni,
         forgia_canna, insegna_fucina, insegna_laboratorio, banderuola, tappeto_viola, carta_stelle, insegna_casa, tavola_apparecchiata, pentole)


if __name__ == '__main__':
    for pezzo in PEZZI:
        modello = pezzo()
        modello.scrivi()
        print(modello.nome, 12 * len(modello.cubi), 'triangoli')
