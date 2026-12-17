"""Le botteghe dei mestieri della città grande (SNZ-158) nello stile già approvato degli edifici di SNZ-109 (prova/genera_campioni.py):
montate coi pezzi a cella da 1 m di genera_edifici.py e genera_arredi.py, con le misure della pianta approvata (SNZ-141, revisione 2,
docs/proposte/CITTA-GRANDE-PIANTA.md §12) e gli scostamenti accettati: porta alta 4 m, larga 4 nella piccola e 5 nella grande, senza
gradino.

Scrive gli edifici gioco/livelli/edifici/citta_fabbro, citta_alchimista, citta_erborista, citta_bottega, citta_bottega_chiusa e
citta_taverna, e il luogo di prova gioco/livelli/prova/botteghe_campione.livello, che li ricopia in fila nei sei lotti. Dal rifacimento
approvato dalla persona il 17/12 le stanze hanno il soffitto d'assi a 4,125 m con le travi a vista, gli arredi del mestiere ammassati
contro i muri e la luce calda delle lanterne e dei fuochi. I pezzi nuovi sono solo quelli che agli edifici di SNZ-109 mancano: la
vetrina e l'insegna di ogni mestiere (fabbro, erborista, alchimista, taverna, la bottega generica e l'insegna vuota), la mantovana della
porta, la tettoia del dehors, la bocca dell'androne, la lanterna appesa, le botti, la merce ammassata e le giare, coi materiali e le
grane di genera_arredi.py. Col secondo giro (commento 2469) la sala si divide in tre spazi raccolti, la bottega, il retrobottega dietro
il tramezzo e la tenda, l'angolo di lavoro col palco del magazzino; e vengono la tenda del retro, il palco e la scala a pioli, gli
scaffali fino al soffitto, i vetri colorati dei lunotti con la luce del giorno, il cartello, la mappa, il trofeo, la paglia, il
rappezzo delle assi, il gatto, la pentola che fuma e i fogli.
Scrive i loro modelli e PNG in gioco/asset/modelli e le loro righe in gioco/dati/pezzi.json (dopo `lanterna_strada`). Si rilancia
uguale. Dopo: strumenti/verifica_modelli --correggi.

Un edificio si disegna in metri suoi, come in genera_campioni.py: la porta è a −Z (a nord), l'angolo dei muri in (0, 0), si cammina a
y = 0; lo sporto è la fila k = −1. Un arredo contro un muro ha il muro a +Z.

    python prova/genera_botteghe.py
"""
import hashlib
import json
import math
import os
import random

import genera_citta
from genera_citta import vuote
from genera_ambienti import CARTELLA, T, Toppa, assi, piastrelle
from genera_edifici import LEGNO, PIETRA, SCURO, mattoni, tegole, tronchi
from genera_arredi import Arredo, ferro, fiammella, legno, stoffa, tavola_insegna
from genera_campioni import GIOCO, Livello, n

assert genera_citta  # il suo caso per i ritagli, che prende i mezzi voxel


# ---- le misure della pianta (§12) -----------------------------------------------------------------------------
FONDO = 14           # il corpo, profondo 14 m; l'interno 12
ALTO = 5             # i muri: 5 celle, la gronda a 5 m (la pianta dice 5,5: le falde di SNZ-109 partono a celle intere)
PORTA_ALTA = 4       # la pianta dice 3,5: una porta larga 4 sta in un quadrato di 4 × 4 con la stanza, e LevelCheck vuole 4 m
BANCO_Z = 8.4        # il mezzo del banco (amb_bancone va da −0,4 a 0,45): la faccia a 8, a 7 m dalla porta; dietro 4,15 m

PICCOLA = {'largo': 14, 'porta': 4, 'finestre': (2, 10), 'pali': (4, 9), 'banco': 6,
           'tetto': 'tetto_ardesia', 'colmo': 'tetto_ardesia_colmo', 'aperta': True}
GRANDE = {'largo': 21, 'porta': 5, 'finestre': (2, 5, 14, 17), 'pali': (7, 13), 'banco': 9,
          'tetto': 'tetto_bruno', 'colmo': 'tetto_bruno_colmo', 'aperta': True}
CHIUSA = dict(PICCOLA, aperta=False)   # sfitta: il banco c'è, la mantovana no; e negli arredi, né merce né luci


def a_terra(m):
    """Toglie le facce di sotto dei cubi posati a terra: nessuno le vede, e sarebbero sullo stesso piano."""
    for cubo in m.cubi:
        if cubo['from'][1] == 0:
            cubo['faces']['down'] = {'texture': None, 'uv': [0, 0, 0, 0]}


def lungo_z(toppa):
    return {'lati': toppa, 'up': toppa + '_lato', 'down': toppa + '_lato'}


# ---- le vetrine -----------------------------------------------------------------------------------------------

COLORI_SEGNI = {'H': 'ferro chiaro', 'A': 'ferro', 'L': 'legno', 'G': 'erba', 'S': 'steli', 'C': 'terracotta', 'V': 'ferro chiaro',
                'P': 'pozione verde', 'W': 'cera', 'F': 'lino', 'R': 'rame', 'D': 'legno scuro', 'O': 'oro', 'Q': 'pozione viola',
                'B': 'tappeto blu', 'T': 'tenda rossa', 'E': 'tenda verde', 'N': 'pane', 'X': 'fiamma'}


def tinte(*chiavi, seme=0):
    return {f'tinta_{k}': stoffa(16, 16, T[COLORI_SEGNI[k]], seme + i) for i, k in enumerate(chiavi)}


def vetrina(nome, cosa, seme):
    """La merce dietro il vetro di amb_finestra (SNZ-109): si posa nello stesso posto e con gli stessi gradi della finestra, e sta
    sul davanzale, fra il vetro e la faccia di dentro del muro (x da −6 a 22, z da 2 a 8). Nessuna scatola: sta nel vano del muro.
    `cosa`: (chiave del colore, da, a), disegnata col mezzo del vano in x = 0 e la strada a +Z; qui si gira verso −Z."""
    m = Arredo(nome, tinte(*sorted({c for c, _, _ in cosa}), seme=seme))
    for i, (c, da, a) in enumerate(cosa):
        m.cubo(f'merce_{i + 1}', (da[0] + 8, da[1], 0.5 - a[2]), (a[0] + 8, a[1], 0.5 - da[2]), f'tinta_{c}')
    return m


def vetrina_fabbro():
    """Due spade in piedi con l'elsa d'oro, un elmo e un ferro di cavallo."""
    cosa = []
    for x in (-11, -7):
        cosa += [('H', (x, 2, -5), (x + 1, 11, -4)), ('O', (x - 1.5, 11, -5.5), (x + 2.5, 12, -3.5)), ('D', (x, 12, -5), (x + 1, 15, -4)),
                 ('A', (x - 0.5, 1, -5.5), (x + 1.5, 2, -3.5))]
    cosa += [('A', (-2, 1, -7), (4, 5, -2)), ('A', (-1, 5, -6), (3, 6, -3)), ('H', (-1.5, 3, -7.5), (3.5, 4, -6.5)),
             ('A', (7, 1, -6), (13, 2, -3)), ('A', (7, 2, -6), (8, 6, -5)), ('A', (12, 2, -6), (13, 6, -5))]
    return vetrina('amb_vetrina_fabbro', cosa, 1631)


def vetrina_erborista():
    """Tre vasi di cotto con le erbe e un mazzo legato."""
    cosa = []
    for i, x in enumerate((-12, -3, 6)):
        cosa += [('C', (x, 1, -7), (x + 5, 5, -2)), ('G', (x - 0.5, 5, -7.5), (x + 5.5, 8 + i % 2, -1.5)), ('S', (x + 2, 8, -5), (x + 3, 11, -4))]
    cosa += [('S', (12, 1, -5), (13, 7, -4)), ('E', (11, 6, -6), (14, 10, -3))]
    return vetrina('amb_vetrina_erborista', cosa, 1641)


def vetrina_alchimista():
    """Quattro ampolle di colori diversi col collo di vetro e una candela."""
    cosa = []
    for i, (x, c) in enumerate(((-13, 'Q'), (-7, 'P'), (-1, 'X'), (5, 'Q'))):
        alto = 4 + i % 2 * 2
        cosa += [(c, (x, 1, -6), (x + 4, 1 + alto, -2)), ('V', (x + 1, 1 + alto, -5), (x + 3, 4 + alto, -3)), ('D', (x + 1, 4 + alto, -5), (x + 3, 5 + alto, -3))]
    cosa += [('W', (11, 1, -5), (13, 6, -3)), ('X', (11.5, 6, -4.5), (12.5, 7, -3.5))]
    return vetrina('amb_vetrina_alchimista', cosa, 1651)


def vetrina_taverna():
    """Tre boccali di rame con la schiuma, una bottiglia e una pagnotta."""
    cosa = []
    for x in (-13, -8, -3):
        cosa += [('R', (x, 1, -6), (x + 4, 6, -2)), ('F', (x, 6, -6), (x + 4, 7, -2)), ('R', (x + 4, 2, -5), (x + 5, 5, -4))]
    cosa += [('E', (3, 1, -5), (6, 8, -2)), ('E', (4, 8, -4), (5, 11, -3)), ('D', (4, 11, -4), (5, 12, -3)), ('N', (8, 1, -7), (14, 4, -3))]
    return vetrina('amb_vetrina_taverna', cosa, 1661)


def vetrina_bottega():
    """La bottega generica: tre rotoli di stoffa coricati e un cesto. Si cambia con la vetrina di un mestiere."""
    cosa = []
    for i, (c, y) in enumerate((('T', 1), ('B', 4), ('E', 7))):
        cosa.append((c, (-13 + i, y, -6), (-3 + i, y + 3, -3)))
    cosa += [('D', (2, 1, -7), (10, 5, -2)), ('L', (2, 5, -7), (10, 6, -6)), ('L', (2, 5, -3), (10, 6, -2)), ('N', (3, 5, -6), (9, 7, -3))]
    return vetrina('amb_vetrina_bottega', cosa, 1671)


# ---- le insegne -----------------------------------------------------------------------------------------------

SEGNI = {
    'fabbro': ['.HHHH....', '.HHHH....', '...L.....', '...L.....', '...L.....', 'AAAAAAAA.', '.AAAAAA..', '...AA....', '..AAAA...'],
    'erborista': ['....G....', '...GGG...', '.G..S..G.', 'GGG.S.GGG', '.G.GSG.G.', '...GSG...', '....S....', '...CCC...', '..CCCCC..'],
    'alchimista': ['...WWW...', '....V....', '....V....', '...VVV...', '..VVVVV..', '.VPPPPPV.', '.VPPPPPV.', '.VPPPPPV.', '..VVVVV..'],
    'taverna': ['.FFFFF...', '.FFFFFF..', '.RRRRR...', '.RDRDR.RR', '.RDRDR..R', '.RDRDR..R', '.RDRDR.RR', '.RRRRRRR.', '..RRRRR..'],
    'bottega': ['....O....', '.OOOOOOO.', '.O..O..O.', 'O.O.O.O.O', 'OOO.O.OOO', '....O....', '....O....', '..OOOOO..', '.OOOOOOO.'],
    'vuota': [],
}


def insegna(mestiere, seme):
    """L'insegna di un mestiere: la tavola appesa al braccio di amb_insegna_fabbro (SNZ-109), col muro a +Z, e il segno del
    mestiere di 9 × 9 dai due lati della tavola; senza scritte. La vuota è quella della bottega chiusa. Si posa sul pilastro accanto
    alla porta, a 2,6 m: la tavola va da 2,85 a 3,9 m."""
    segno = SEGNI[mestiere]
    chiavi = sorted({c for riga in segno for c in riga if c != '.'})
    m = tavola_insegna(f'amb_insegna_bottega_{mestiere}', tinte(*chiavi, seme=seme))
    for j, riga in enumerate(segno):
        i = 0
        while i < len(riga):
            c, k = riga[i], i
            while k < len(riga) and riga[k] == c:
                k += 1
            if c != '.':
                y = 17 - j
                # Da est la tavola si legge dal muro verso la strada, da ovest al contrario: il segno non è mai allo specchio.
                m.sc(f'segno_est_{j + 1}_{i + 1}', 1.5, y, -7.5 - k, 1, 1, k - i, f'tinta_{c}')
                m.sc(f'segno_ovest_{j + 1}_{i + 1}', -2.5, y, -16.5 + i, 1, 1, k - i, f'tinta_{c}')
            i = k
    return m


def insegna_porta(mestiere, seme):
    """La tavola dell'insegna sopra la porta (§12): 3 × 0,8 m, col muro a +Z, da posare nel mezzo della porta a 4 m, sul giro di
    legno sotto il tetto. Cornice di legno scuro, fondo chiaro, due staffe di ferro e il segno del mestiere di 9 × 9 verso la strada,
    lo stesso della tavola appesa; senza scritte."""
    segno = SEGNI[mestiere]
    chiavi = sorted({c for riga in segno for c in riga if c != '.'})
    m = Arredo(f'amb_insegna_porta_{mestiere}', {'scuro': legno(64, 32, seme, SCURO), 'chiaro': legno(48, 16, seme + 1, LEGNO[1:]),
                                                   'ferro': ferro(16, 16, seme + 2), **tinte(*chiavi, seme=seme + 3)})
    m.sc('cornice', -24, 0, -2, 48, 13, 2, 'scuro')
    m.sc('fondo', -22.5, 1.5, -3, 45, 10, 1, 'chiaro')
    for i, x in enumerate((-20, 18)):
        m.sc(f'staffa_{i + 1}', x, 13, -3, 2, 2, 3, 'ferro')
    for j, riga in enumerate(segno):
        i = 0
        while i < len(riga):
            c, k = riga[i], i
            while k < len(riga) and riga[k] == c:
                k += 1
            if c != '.':
                # Da −Z la destra è −X: la prima colonna del disegno sta a +X.
                m.sc(f'segno_{j + 1}_{i + 1}', 4.5 - k, 10.5 - j, -4, k - i, 1, 1, f'tinta_{c}')
            i = k
    return m


def insegna_porta_fabbro():
    return insegna_porta('fabbro', 1811)


def insegna_porta_erborista():
    return insegna_porta('erborista', 1821)


def insegna_porta_alchimista():
    return insegna_porta('alchimista', 1831)


def insegna_porta_taverna():
    return insegna_porta('taverna', 1841)


def insegna_porta_bottega():
    return insegna_porta('bottega', 1851)


def insegna_porta_vuota():
    return insegna_porta('vuota', 1861)


def insegna_bottega_fabbro():
    return insegna('fabbro', 1681)


def insegna_bottega_erborista():
    return insegna('erborista', 1691)


def insegna_bottega_alchimista():
    return insegna('alchimista', 1701)


def insegna_bottega_taverna():
    return insegna('taverna', 1711)


def insegna_bottega_bottega():
    return insegna('bottega', 1721)


def insegna_bottega_vuota():
    return insegna('vuota', 1731)


# ---- la tendina, la tettoia e l'androne -----------------------------------------------------------------------

def tendina_porta():
    """La mantovana della porta, una cella di vano: una fascia di stoffa rossa piena sotto l'architrave, da 4 m fino a 3,375, con la
    banda ricamata e l'orlo a smerli fino a 3,31. Sta sul filo di fuori del muro (il vano va da −8 a +8 in z): da dentro si vede in fondo
    al vano, come una tenda, e non sopra la testa come un soffitto. Si posa nel mezzo di ogni cella della porta, a terra."""
    telo = stoffa(16, 16, T['tenda rossa'], 1741)
    for x in range(0, 16, 4):
        telo.rett(x, 0, 1, 16, T['tenda rossa'][0])
    m = Arredo('amb_tendina_porta', {'telo': telo, 'retro': stoffa(16, 16, T['tenda rossa'][:2], 1744), 'orlo': stoffa(16, 16, T['ricamo'], 1742),
                                     'legno': legno(16, 16, 1743, SCURO)})
    m.sc('bastone', -8, 62, -8, 16, 2, 2, 'legno')
    m.sc('telo', -8, 54, -7.5, 16, 8, 1, {'lati': 'telo', 'south': 'retro', 'up': 'retro', 'down': 'retro'})
    m.sc('banda', -8, 55, -8.5, 16, 1, 1, 'orlo')
    for i in range(4):
        m.sc(f'smerlo_{i + 1}', -7 + 4 * i, 53, -8.5, 2, 2, 1, 'orlo')
    return m


# ---- gli arredi nuovi dei mestieri (il rifacimento del 17/12: stanze piene, luce calda) ------------------------------

def lanterna_appesa():
    """Una lanterna di ferro coi vetri accesi, appesa alla catena: alta 1 m, l'origine sotto il piatto, la cima della catena a
    y = 16, che si posa sotto una trave (3,75 m) a 2,75. La luce, calda e che trema, sta in pezzi.json; non ferma."""
    m = Arredo('amb_lanterna_appesa', {'ferro': ferro(16, 16, 1881)}, {'vetro': fiammella(1882)})
    m.sc('piatto', -3, 0, -3, 6, 1, 6, 'ferro')
    m.sc('vetro', -2, 1, -2, 4, 6, 4, 'vetro')
    for i, (x, z) in enumerate(((-3, -3), (2, -3), (-3, 2), (2, 2))):
        m.sc(f'montante_{i + 1}', x, 1, z, 1, 6, 1, 'ferro')
    m.sc('tetto_1', -3.5, 7, -3.5, 7, 1, 7, 'ferro')
    m.sc('tetto_2', -2.5, 8, -2.5, 5, 1, 5, 'ferro')
    m.sc('tetto_3', -1.5, 9, -1.5, 3, 1, 3, 'ferro')
    m.sc('anello', -1, 10, -0.5, 2, 2, 1, 'ferro')
    m.sc('catena', -0.5, 12, -0.5, 1, 4, 1, 'ferro')
    return m


def botte(m, nome, cx, cy, z0, z1, anelli=(1.5, 2.5), rientro=0.5):
    """Una botte coricata, l'asse lungo Z e il fondo a −Z: due scatole in croce per farla tonda, e due cerchi di ferro."""
    m.cubo(f'{nome}_largo', (cx - 7, cy - 5, z0), (cx + 7, cy + 5, z1), {'lati': 'doghe', 'north': 'fondo', 'south': 'fondo', 'up': 'doghe_su', 'down': 'doghe_su'})
    m.cubo(f'{nome}_alto', (cx - 5, cy - 7, z0 + rientro), (cx + 5, cy + 7, z1 - rientro), {'lati': 'doghe', 'north': 'fondo', 'south': 'fondo', 'up': 'doghe_su', 'down': 'doghe_su'})
    for i, z in enumerate((z0 + anelli[0], z1 - anelli[1])):
        m.sc(f'{nome}_cerchio_{i + 1}', cx - 7.5, cy - 5.5, z, 15, 11, 1, 'ferro')
        m.sc(f'{nome}_cerchio_{i + 1}_alto', cx - 5.5, cy - 7.5, z - 0.5, 11, 15, 2, 'ferro')


def botti():
    """Tre botti coricate a piramide sul loro cavalletto, i fondi verso la sala e la spina in quelle sotto: due celle verso +X,
    il muro a +Z, alte 1,75 m. Ferma come un mobile."""
    doghe = tronchi(16, 16, LEGNO[1:], 1891)
    m = Arredo('amb_botti', {'doghe': doghe, 'doghe_su': legno(16, 16, 1892, LEGNO[1:]), 'fondo': legno(16, 16, 1893), 'ferro': ferro(16, 16, 1894),
                              'scuro': legno(32, 16, 1895, SCURO)})
    for i, z in enumerate((-2, 4)):
        m.sc(f'cavalletto_{i + 1}', -8, 0, z, 32, 3, 2, 'scuro')
    for i, cx in enumerate((0, 16)):
        botte(m, f'botte_{i + 1}', cx, 10, -4, 8)
        m.sc(f'spina_{i + 1}', cx - 0.5, 5.5, -5.5, 1, 2, 2, 'scuro')
    # Quella sopra è più corta, e coi piani in z diversi da quelli delle due sotto: così le facce non si sovrappongono.
    botte(m, 'botte_3', 8, 22, -2, 6, (2.5, 3.5), 1.5)
    m.senza_fondo('cavalletto')
    m.ferma = [(-8, 0, -6, 24, 29, 8)]
    return m


def merce_ammassata():
    """La merce di una bottega generica ammassata contro il muro (+Z), due celle verso +X: due casse una sull'altra, un sacco
    legato, tre rotoli di stoffa in piedi e un barilotto. Alta 1,15 m; ferma come un mobile."""
    m = Arredo('amb_merce_ammassata', {'cassa': assi(16, 16, LEGNO, 1901), 'cassa_scura': assi(16, 16, LEGNO[:4], 1902), 'tela': stoffa(16, 16, T['tela'], 1903),
                                        'spago': stoffa(16, 16, T['lino'], 1904), 'rosso': stoffa(16, 32, T['tenda rossa'], 1905), 'blu': stoffa(16, 32, T['tappeto blu'], 1906),
                                        'verde': stoffa(16, 32, T['tenda verde'], 1907), 'doghe': tronchi(16, 16, LEGNO[1:], 1908), 'ferro': ferro(16, 16, 1909)})
    m.sc('cassa_1', -8, 0, -5, 13, 11, 13, 'cassa')
    m.sc('cassa_2', -6, 11, -2, 9, 7, 9, 'cassa_scura')
    m.sc('sacco', 6, 0, -6, 8, 9, 8, 'tela')
    m.sc('sacco_collo', 8.5, 9, -3.5, 3, 2, 3, 'spago')
    for i, (x, z, alto, quale) in enumerate(((15, 3, 18, 'rosso'), (18.5, 2, 16, 'blu'), (16, -1, 14, 'verde'))):
        m.sc(f'rotolo_{i + 1}', x, 0, z, 3, alto, 3, quale)
    m.sc('barilotto', 18, 0, -5.5, 6, 8, 6, 'doghe')
    m.sc('barilotto_cerchio', 17.5, 5, -6, 7, 1, 7, 'ferro')
    m.senza_fondo()
    m.ferma = [(-8, 0, -6, 24, 18, 8)]
    return m


def giare():
    """Tre giare di cotto con le erbe che spuntano, contro il muro (+Z), una cella: la grande dietro, due piccole davanti. Alte
    0,95 m con le erbe; ferma come un mobile."""
    m = Arredo('amb_giare', {'cotto': stoffa(16, 16, T['terracotta'], 1911), 'orlo': stoffa(16, 16, T['terracotta'][2:], 1912), 'verdi': stoffa(16, 16, T['erba fresca'], 1913),
                              'secche': stoffa(16, 16, T['steli'], 1914), 'viola': stoffa(16, 16, T['fiori viola'], 1915)})
    for i, (x, z, w, alto, erba) in enumerate(((-6, 0, 7, 10, 'verdi'), (1.5, -1, 5, 8, 'secche'), (-3, -6.5, 5, 6, 'viola'))):
        m.sc(f'giara_{i + 1}', x, 0, z, w, alto, w, 'cotto')
        m.sc(f'orlo_{i + 1}', x + 1, alto, z + 1, w - 2, 1, w - 2, 'orlo')
        m.sc(f'erbe_{i + 1}', x + 1.5, alto + 1, z + 1.5, w - 3, 4 if i == 0 else 3, w - 3, erba)
    m.senza_fondo()
    m.ferma = [(-7, 0, -7, 7, 15, 8)]
    return m

# ---- il secondo giro del 17/12 (commento 2469): spazi divisi, finestre, muri carichi, pavimento vivo, vita ----------------

def tenda_retro():
    """La tenda del retrobottega, per un vano di quattro celle in un tramezzo (lungo X, l'origine nella prima cella): il bastone a
    3,75 m, una balza sopra i 3,25 e i due teli raccolti ai lati coi lacci, da 0,19 m fino al bastone. In mezzo restano 3 m per
    passare; non ferma."""
    pieghe = stoffa(64, 64, T['tappeto'], 1921)
    for x in range(0, 64, 4):
        pieghe.rett(x, 0, 1, 64, T['tappeto'][0])
    m = Arredo('amb_tenda_retro', {'telo': pieghe, 'orlo': stoffa(16, 16, T['ricamo'], 1922), 'legno': legno(64, 16, 1923, SCURO)})
    m.sc('bastone', -8, 60, -1, 64, 2, 2, 'legno')
    m.sc('balza', -8, 52, -0.5, 64, 8, 1, 'telo')
    for i, (x0, laccio) in enumerate(((-8, -7), (48, 47))):
        m.sc(f'telo_{i + 1}', x0, 3, -1.5, 8, 49, 3, 'telo')
        m.sc(f'laccio_{i + 1}', laccio, 20, -2, 8, 2, 4, 'orlo')
    return m


def palchetto():
    """Il soppalco del magazzino: un palco d'assi appeso al soffitto con due tiranti di ferro e due mensole al muro (+Z), profondo
    1,25 m e lungo due celle verso +X, col piano a 3,125 m se si posa a 3; sopra casse, un sacco e un barilotto fino a 3,625, sotto la
    trave maestra. Ci si sale con amb_scala_pioli; non ferma (sta sopra la testa di chi salta)."""
    m = Arredo('amb_palchetto', {'assi': assi(32, 32, LEGNO, 1931), 'legno': legno(32, 16, 1932, LEGNO[1:]), 'scuro': legno(32, 16, 1933, SCURO),
                                 'ferro': ferro(16, 32, 1934), 'cassa': assi(16, 16, LEGNO[:4], 1935), 'tela': stoffa(16, 16, T['tela'], 1936),
                                 'doghe': tronchi(16, 16, LEGNO[1:], 1937)})
    m.sc('piano', -8, 0, -12, 32, 2, 20, {'lati': 'legno', 'up': 'assi', 'down': 'assi'})
    m.sc('sponda', -8, 2, -12, 32, 2, 1, 'scuro')
    for i, x in enumerate((-6, 21)):
        m.sc(f'tirante_{i + 1}', x, 2, -10.5, 1, 16, 1, 'ferro')
        m.sc(f'mensola_{i + 1}', x - 0.5, -6, 3, 2, 6, 5, 'scuro')
    m.sc('cassa_1', -7, 2, -6, 9, 8, 9, 'cassa')
    m.sc('cassa_2', 3, 2, -2, 7, 6, 7, 'cassa')
    m.sc('sacco', 11, 2, -8, 7, 7, 7, 'tela')
    m.sc('barilotto', 19, 2, -5, 4, 7, 4, 'doghe')
    return m


def scala_pioli():
    """Una scala a pioli dritta contro il muro (+Z), alta 3,125 m: sale al piano di amb_palchetto. Non ferma."""
    m = Arredo('amb_scala_pioli', {'legno': legno(16, 64, 1941, SCURO), 'piolo': legno(16, 16, 1942)})
    for i, x in enumerate((-6, 5)):
        m.sc(f'staggio_{i + 1}', x, 0, 5, 1, 50, 2, 'legno')
    for i, y in enumerate(range(5, 50, 6)):
        m.sc(f'piolo_{i + 1}', -5, y, 5.5, 10, 1, 1, 'piolo')
    return m


# Gli scaffali fino al soffitto: cosa c'è sopra, per mestiere (chiave della tinta, larghezze, altezze).
MERCE_ALTA = {
    'ferri': (('ferro chiaro', 'ferro', 'legno scuro', 'rame', 'cuoio'), 1951),
    'vasi': (('terracotta', 'erba fresca', 'steli', 'fiori viola', 'cera', 'terracotta'), 1961),
    'libri': (('libri', 'pozione viola', 'pozione verde', 'libri', 'cera', 'oro'), 1971),
    'merce': (('tenda rossa', 'tappeto blu', 'tela', 'terracotta', 'lino', 'tenda verde', 'legno'), 1981),
    'dispensa': (('terracotta', 'pane', 'cera', 'rame', 'tela', 'lino'), 1991),
}


def scaffale_alto(quale):
    """Uno scaffale di due celle verso +X, contro il muro (+Z), profondo 0,5 m e alto fino al soffitto (4,125 m): sei ripiani pieni
    della merce del mestiere, in file serrate. Ferma come un mobile."""
    tinte_merce, seme = MERCE_ALTA[quale]
    r = random.Random(seme)
    toppe = {'legno': legno(16, 80, seme + 1, LEGNO[1:]), 'ripiano': legno(32, 16, seme + 2, LEGNO), 'fondo': legno(32, 80, seme + 3, SCURO)}
    for i, k in enumerate(tinte_merce):
        toppe[f'merce_{i}'] = stoffa(16, 16, T[k], seme + 10 + i)
    m = Arredo(f'amb_scaffale_alto_{quale}', toppe)
    m.sc('fianco_1', -8, 0, 0, 2, 66, 8, 'legno')
    m.sc('fianco_2', 22, 0, 0, 2, 66, 8, 'legno')
    m.sc('fondo', -6, 0, 7, 28, 66, 1, 'fondo')
    piani = (0, 13, 26, 39, 52, 62)
    for j, y in enumerate(piani):
        m.sc(f'ripiano_{j + 1}', -6, y, 0, 28, 2, 7, 'ripiano')
        if j == len(piani) - 1:
            break
        alto_max = piani[j + 1] - y - 3
        x = -5
        n = 0
        while True:
            w = r.randint(2, 5)
            if x + w > 21:
                break
            h = r.randint(max(3, alto_max - 5), alto_max)
            d = r.randint(3, 6)
            n += 1
            m.sc(f'merce_{j + 1}_{n}', x, y + 2, 6 - d, w, h, d, f'merce_{r.randrange(len(tinte_merce))}')
            x += w + 1
    m.ferma = [(-8, 0, 0, 24, 66, 8)]
    return m


def scaffale_alto_ferri():
    return scaffale_alto('ferri')


def scaffale_alto_vasi():
    return scaffale_alto('vasi')


def scaffale_alto_libri():
    return scaffale_alto('libri')


def scaffale_alto_merce():
    return scaffale_alto('merce')


def scaffale_alto_dispensa():
    return scaffale_alto('dispensa')


def vetrata(nome, toni, seme):
    """I vetri colorati del lunotto di una finestra di due celle (amb_finestra, la traversa a 0,875 m dal davanzale): si posa
    sull'origine della finestra, come amb_finestra_vetro, e sta appena dentro il vetro, fra le spalle e sotto l'architrave. Tessere
    accese a piombo; la luce del giorno che passa, calda, è in pezzi.json."""
    vetri = Toppa(16, 16, toni[0])
    rr = random.Random(seme)
    for y in range(0, 16, 3):
        for x in range(0, 16, 4):
            vetri.rett(x, y, 4, 3, toni[rr.randrange(len(toni))])
    m = Arredo(f'amb_vetrata_{nome}', {'piombo': ferro(32, 16, seme + 1)}, {'vetri': vetri})
    m.sc('vetri_1', -6, 15, 2.5, 14, 3, 1, 'vetri')
    m.sc('vetri_2', 8, 15, 2.5, 14, 3, 1, 'vetri')
    m.sc('piombo_sotto', -6, 14, 2.5, 28, 1, 1, 'piombo')
    for i, x in enumerate((-1.5, 3.5, 12, 16.5)):
        m.sc(f'piombo_{i + 1}', x, 15, 3.5, 1, 3, 1, 'piombo')
    m.sc('piombo_mezzo', 7.5, 15, 3.5, 1, 3, 1, 'piombo')
    return m


def vetrata_ambra():
    return vetrata('ambra', T['vetro acceso'] + T['fiamma'][:2] + T['fiori rossi'][2:], 2001)


def vetrata_verde():
    return vetrata('verde', T['pozione verde'] + T['germogli'] + T['vetro acceso'][:1], 2011)


def vetrata_viola():
    return vetrata('viola', T['pozione viola'] + T['minerale'][:3], 2021)


def cartello():
    """Una lavagnetta dei prezzi appesa al muro (+Z), una cella: cornice di legno, l'ardesia coi segni di gesso (niente scritte).
    L'orlo di sotto a y = 0. Non ferma."""
    t = Toppa(16, 16, T['ardesia'][0])
    rr = random.Random(2031)
    for y in range(2, 14, 3):
        x = 1 + rr.randint(0, 2)
        t.rett(x, y, rr.randint(5, 9), 1, T['lino'][2])
        t.rett(12, y, 2, 1, T['lino'][1])
    m = Arredo('amb_cartello', {'ardesia': t, 'cornice': legno(16, 16, 2032, LEGNO)})
    m.sc('cornice', -6, 0, 6, 12, 10, 2, 'cornice')
    m.sc('ardesia', -5, 1, 5, 10, 8, 1, {'lati': 'cornice', 'north': ('ardesia', 3, 4)})
    m.sc('chiodo', -0.5, 10, 7, 1, 2, 1, 'cornice')
    return m


def mappa():
    """Una mappa delle terre attorno, di pergamena, appesa al muro (+Z) fra due bastoni: larga 1,5 m, alta 1; l'orlo di sotto a y = 0.
    Non ferma."""
    t = Toppa(32, 16, T['lino'][1])
    rr = random.Random(2041)
    for x in range(32):
        costa = 6 + int(3 * math.sin(x / 4)) + rr.choice((0, 0, 1))
        t.rett(x, costa, 1, 16 - costa, T['coperta'][2])
        t.rett(x, costa, 1, 1, T['coperta'][0])
    for cx, cy in ((7, 3), (19, 2), (25, 4)):
        t.rett(cx, cy, 2, 2, T['terra'][1])
    t.rett(13, 3, 1, 1, T['fiori rossi'][2])
    m = Arredo('amb_mappa', {'carta': t, 'legno': legno(32, 16, 2042, SCURO)})
    m.sc('carta', -12, 1, 7, 24, 14, 1, {'lati': 'legno', 'north': ('carta', 4, 1)})
    for i, y in enumerate((0, 15)):
        m.sc(f'bastone_{i + 1}', -13, y, 6, 26, 1, 2, 'legno')
    return m


def trofeo():
    """Un trofeo di caccia, al muro (+Z): la tavola scura, la testa di cervo e le corna ramificate. L'origine sotto la tavola. Non ferma."""
    m = Arredo('amb_trofeo', {'tavola': legno(16, 16, 2051, SCURO), 'pelo': stoffa(16, 16, T['pelliccia'], 2052), 'corno': stoffa(16, 16, T['cera'], 2053),
                              'naso': stoffa(16, 16, T['ferro'], 2054)})
    m.sc('tavola', -4, 0, 7, 8, 10, 1, 'tavola')
    m.sc('collo', -2, 2, 3, 4, 5, 4, 'pelo')
    m.sc('muso', -1.5, 2, -1, 3, 3, 4, 'pelo')
    m.sc('naso', -1, 3, -2, 2, 2, 1, 'naso')
    for i, s in enumerate((-1, 1)):
        x = -3 if s < 0 else 2
        m.sc(f'corno_{i + 1}', x, 7, 4, 1, 4, 1, 'corno')
        m.sc(f'ramo_{i + 1}', x + (-2 if s < 0 else 1), 11, 4, 2, 1, 1, 'corno')
        m.sc(f'punta_{i + 1}', x + (-3 if s < 0 else 3), 12, 4, 1, 3, 1, 'corno')
        m.sc(f'orecchio_{i + 1}', -3.5 if s < 0 else 2.5, 6, 4.5, 1, 1, 2, 'pelo')
    return m


def paglia():
    """Paglia sparsa sulle assi, due celle per due (l'origine nella prima, verso +X e +Z), ciuffi bassi un voxel che non si
    toccano, a 0,125 m dagli orli. Non ferma."""
    m = Arredo('amb_paglia', {'paglia': stoffa(16, 16, T['steli'], 2061), 'secca': stoffa(16, 16, T['foglie ocra'][2:], 2062)})
    rr = random.Random(2063)
    presi = []
    n = 0
    for _ in range(60):
        w, d = rr.randint(3, 8), rr.randint(2, 6)
        x, z = rr.randint(-6, 22 - w), rr.randint(-6, 22 - d)
        if any(x < a + c + 1 and a < x + w + 1 and z < b + e + 1 and b < z + d + 1 for a, b, c, e in presi):
            continue
        presi.append((x, z, w, d))
        n += 1
        m.sc(f'ciuffo_{n}', x, 0, z, w, 1, d, 'paglia' if n % 3 else 'secca')
        if n == 14:
            break
    m.senza_fondo()
    return m


def assi_rappezzo():
    """Un rappezzo del pavimento: tre assi nuove di un altro colore, due celle verso +X, alte un voxel sopra le vecchie. Non ferma."""
    m = Arredo('amb_assi_rappezzo', {'chiare': legno(32, 16, 2071, LEGNO[2:]), 'scure': legno(32, 16, 2072, SCURO)})
    for i, (x, w) in enumerate(((-7, 30), (-8, 28), (-6, 29))):
        m.sc(f'asse_{i + 1}', x, 0, -7 + 5 * i, w, 1, 4, 'chiare' if i != 1 else 'scure')
    m.senza_fondo()
    return m


def gatto():
    """Un gatto rosso che dorme acciambellato, lungo 0,6 m: la testa sulle zampe a −X, la coda attorno a +Z. Non ferma."""
    m = Arredo('amb_gatto', {'pelo': stoffa(16, 16, T['foglie arancio'][1:5], 2081), 'chiaro': stoffa(16, 16, T['foglie arancio'][3:], 2082),
                             'scuro': stoffa(16, 16, T['foglie arancio'][:2], 2083)})
    m.sc('corpo', -2, 0, -3, 6, 3, 6, 'pelo')
    m.sc('dorso', -1, 3, -2, 4, 1, 4, 'scuro')
    m.sc('testa', -5, 0, -2, 3, 3, 3, 'pelo')
    m.sc('muso', -6, 0, -1.5, 1, 2, 2, 'chiaro')
    for i, z in enumerate((-2, 0)):
        m.sc(f'orecchio_{i + 1}', -4, 3, z, 1, 1, 1, 'scuro')
    m.sc('coda_1', 4, 0, 1, 1, 1, 3, 'scuro')
    m.sc('coda_2', -1, 0, 3, 5, 1, 1, 'scuro')
    return m


def pentola_fumante():
    """Una pentola di rame che fuma su un fornelletto di braci, da posare su un piano: il vapore sono tre sbuffi di lino fermi sopra
    il coperchio. Alta 0,6 m. Non ferma."""
    m = Arredo('amb_pentola_fumante', {'rame': stoffa(16, 16, T['rame'], 2091), 'ferro': ferro(16, 16, 2092), 'vapore': stoffa(16, 16, T['lino'][1:], 2093)},
               {'braci': piastrelle(16, 16, T['fiamma'], 2094, 30, (1, 3))})
    m.sc('fornello', -3, 0, -3, 6, 2, 6, 'ferro')
    m.sc('braci', -2, 2, -2, 4, 1, 4, 'braci')
    m.sc('pentola', -2.5, 3, -2.5, 5, 4, 5, 'rame')
    m.sc('coperchio', -1.5, 7, -1.5, 3, 1, 3, 'rame')
    for i, (x, y, z, w) in enumerate(((-1, 8, -1, 2), (-2, 10, -1.5, 3), (-0.5, 13, -1, 2))):
        m.sc(f'vapore_{i + 1}', x, y, z, w, 2, w, 'vapore')
    return m


def fogli():
    """Fogli sparsi su un banco, una penna e il calamaio. Bassi due voxel. Non ferma."""
    m = Arredo('amb_fogli', {'carta': stoffa(16, 16, T['lino'][1:], 2101), 'nero': stoffa(16, 16, T['ferro'], 2102), 'penna': stoffa(16, 16, T['lino'], 2103)})
    m.sc('foglio_1', -4, 0, -3, 5, 1, 4, 'carta')
    m.sc('foglio_2', 1, 0, 0, 4, 1, 5, 'carta')
    m.sc('foglio_3', -2, 1, -1, 4, 1, 4, 'carta')
    m.sc('calamaio', 3, 0, -4, 2, 2, 2, 'nero')
    m.sc('penna', 3.5, 2, -3.5, 1, 3, 1, 'penna')
    m.senza_fondo()
    return m



def tettoia_dehors():
    """La tettoia dei tavoli fuori della taverna, 5 × 6 m, coi pali di amb_pilastro_legno, il legno scuro di amb_trave e le tegole
    di amb_tetto_rosso: quattro pali, due correnti e la falda, bassa a −X (libera fino a 3,25 m) e alta a +X, dove sta la taverna.
    L'origine è nel mezzo, a terra; fermano solo i pali."""
    m = Arredo('amb_tettoia_dehors', {'pali': tronchi(32, 64, SCURO, 1771), 'trave': legno(96, 16, 1772, SCURO), 'trave_lato': legno(16, 96, 1773, SCURO),
                                       'tegole': tegole(32, 96, T['tegole'], 1774), 'fianco': tronchi(96, 16, SCURO, 1775), 'sotto': legno(32, 96, 1776)})
    for i, (x, z) in enumerate(((-38, -46), (32, -46), (-38, 40), (32, 40))):
        m.sc(f'palo_{i + 1}', x, 0, z, 6, 52 if x < 0 else 60, 6, 'pali')
    for i, (x, y) in enumerate(((-38, 52), (32, 60))):
        m.sc(f'corrente_{i + 1}', x, y, -47, 6, 4, 94, lungo_z('trave'))
    for k in range(4):
        m.cubo(f'falda_{k + 1}', (-40 + 20 * k, 56, -48), (-20 + 20 * k, 60 + 4 * k, 48),
               {'lati': 'tegole', 'east': 'fianco', 'west': 'fianco', 'up': 'tegole', 'down': 'sotto'})
        if k < 3:
            vuote(m, 'east')
    a_terra(m)
    m.ferma = [(x, 0, z, x + 6, 52 if x < 0 else 60, z + 6) for x, z in ((-38, -46), (32, -46), (-38, 40), (32, 40))]
    return m


def arco_androne():
    """Una bocca dell'androne (§3): il vano di 5 × 4 m in un muro di pietra chiara (come amb_muro_pietra_chiara) spesso 1 m, largo
    7 e alto 6 (dal piano dell'androne, +6, al Belvedere, +12), con gli stipiti di legno e l'architrave di trave scura, come le porte
    di SNZ-109. La faccia a vista è a −Z, come amb_contenimento; l'origine è nel mezzo del vano, a terra, a metà del muro. Fermano i
    due piedritti e il muro sopra il vano, da 4 m in su."""
    m = Arredo('amb_arco_androne', {'pietra': mattoni(64, 96, PIETRA, 1801, 8, (5, 9)), 'stipite': tronchi(32, 64, SCURO, 1803),
                                     'trave': legno(96, 32, 1802, SCURO), 'ferro': ferro(16, 16, 1804)})
    for i, x in enumerate((-56, 40)):
        m.sc(f'piedritto_{i + 1}', x, 0, -8, 16, 96, 16, 'pietra')
        vuote(m, 'east' if i == 0 else 'west')
    for i, x in enumerate((-40, -8, 24)):
        m.sc(f'sopra_{i + 1}', x, 72, -8, min(32, 40 - x), 24, 16, 'pietra')
        vuote(m, 'down')
    # Gli stipiti e l'architrave sporgono di un voxel dalle due facce senza stringere il vano; due chiodature sulla trave.
    for i, x in enumerate((-44, 40)):
        m.sc(f'stipite_{i + 1}', x, 0, -9, 4, 64, 18, 'stipite')
    m.sc('architrave', -46, 64, -9, 92, 8, 18, 'trave')
    for i, x in enumerate((-30, 28)):
        m.sc(f'chiodo_{i + 1}', x, 67, -10, 2, 2, 1, 'ferro')
    a_terra(m)
    m.ferma = [(-56, 0, -8, -40, 96, 8), (40, 0, -8, 56, 96, 8), (-40, 64, -8, 40, 96, 8)]
    return m


PEZZI = (vetrina_fabbro, vetrina_erborista, vetrina_alchimista, vetrina_taverna, vetrina_bottega,
         insegna_bottega_fabbro, insegna_bottega_erborista, insegna_bottega_alchimista, insegna_bottega_taverna, insegna_bottega_bottega,
         insegna_bottega_vuota, insegna_porta_fabbro, insegna_porta_erborista, insegna_porta_alchimista, insegna_porta_taverna,
         insegna_porta_bottega, insegna_porta_vuota, tendina_porta, tettoia_dehors, arco_androne, lanterna_appesa, botti, merce_ammassata,
         giare, tenda_retro, palchetto, scala_pioli, scaffale_alto_ferri, scaffale_alto_vasi, scaffale_alto_libri, scaffale_alto_merce,
         scaffale_alto_dispensa, vetrata_ambra, vetrata_verde, vetrata_viola, cartello, mappa, trofeo, paglia, assi_rappezzo, gatto,
         pentola_fumante, fogli)
# I pezzi della prima revisione, che ora fanno i pezzi di SNZ-109: le loro righe si tolgono da pezzi.json.
TOLTI = ('bottega_piccola', 'bottega_grande', 'bottega_chiusa', 'finestra_bottega', 'finestra_bottega_vetro', 'bancone_bottega',
         'tavolo_taverna', 'panca_taverna', 'pavimento_bottega', 'lastrico')


# ---- pezzi.json -----------------------------------------------------------------------------------------------

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
RIGHE = {'amb_tendina_porta': f'{SOLO_VISTA}, "castsShadow": false', 'amb_tettoia_dehors': '', 'amb_arco_androne': '',
         # La lanterna: calda e che trema, senza ombra (l'ombra di una bottega è del suo fuoco); si spegne a 14 m, come una lampada.
         'amb_lanterna_appesa': f'{SOLO_VISTA}, "castsShadow": false, "light": {{ "at": [0, 0.25, 0], "color": "#ffb066", "energy": 1.4, "range": 6.5, '
                                '"flickers": true }, "visibleTo": 14',
         'amb_botti': '"visibleTo": 30', 'amb_merce_ammassata': '"visibleTo": 30', 'amb_giare': '"visibleTo": 30',
         # Il secondo giro: ciò che pende, sta al muro o a terra non ferma; gli scaffali alti fermano come un mobile.
         'amb_tenda_retro': f'{SOLO_VISTA}, "castsShadow": false', 'amb_palchetto': f'{SOLO_VISTA}, "visibleTo": 30',
         'amb_scala_pioli': f'{SOLO_VISTA}, "visibleTo": 30', 'amb_cartello': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22',
         'amb_mappa': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22', 'amb_trofeo': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22',
         'amb_paglia': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22', 'amb_assi_rappezzo': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22',
         'amb_gatto': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22', 'amb_pentola_fumante': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22',
         'amb_fogli': f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 22'}
for _m in ('ferri', 'vasi', 'libri', 'merce', 'dispensa'):
    RIGHE[f'amb_scaffale_alto_{_m}'] = '"visibleTo": 30'
for _m in ('ambra', 'verde', 'viola'):
    # La luce del giorno che passa dal lunotto, calda, a un metro e mezzo dentro: segue il sole, e di notte è spenta.
    RIGHE[f'amb_vetrata_{_m}'] = (f'{SOLO_VISTA}, "castsShadow": false, "light": {{ "at": [0.5, 1, 1.5], "color": "#ffcf8a", "energy": 1.5, '
                                  '"range": 6, "daylight": true }, "visibleTo": 14')

for _m in SEGNI:
    RIGHE[f'amb_insegna_bottega_{_m}'] = RIGHE[f'amb_insegna_porta_{_m}'] = SOLO_VISTA
for _m in ('fabbro', 'erborista', 'alchimista', 'taverna', 'bottega'):
    RIGHE[f'amb_vetrina_{_m}'] = f'{SOLO_VISTA}, "castsShadow": false, "visibleTo": 30'


def riga_pezzo(m):
    campi = [f'"id": "{m.nome[4:]}"', f'"model": "{m.nome}"']
    if getattr(m, 'ferma', None):
        campi.append('"boxes": [' + ', '.join('[' + ', '.join((n(v / 16) for v in s)) + ']' for s in m.ferma) + ']')
    return '    { ' + ', '.join(campi + [c for c in (RIGHE[m.nome],) if c]) + ' }'


def scrivi_pezzi(modelli):
    """Le righe dei pezzi stanno dopo `lanterna_strada`, l'ultima di genera_citta.py, ognuna con la virgola."""
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    nomi = {m.nome[4:] for m in modelli}
    righe = [r for r in righe if not any(r.startswith(f'    {{ "id": "{i}",') for i in nomi | set(TOLTI))]
    dopo = next(i for i, r in enumerate(righe) if r.startswith('    { "id": "lanterna_strada",')) + 1
    righe[dopo:dopo] = [riga_pezzo(m) + ',' for m in modelli]
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))



# ---- gli edifici: coi pezzi di SNZ-109 ------------------------------------------------------------------------

SOFFITTO_Y = 3.5     # amb_soppalco: le assi da 4,375, i travetti sotto fino a 4,125; il soffitto fermo sta a 4,125 m (LevelCheck vuole 4)
TRAVE_Y = 3.125      # amb_trave: la trave va da 3,75 a 4,125, contro i travetti; sopra il pavimento restano più di 3 m liberi (§7.5)
TRAVI_Z = (2.5, 5.5, 8.5, 11.5)   # le travi maestre lungo X, una ogni 3 m: quelle a 5,5 e 8,5 poggiano sui pali dei fianchi
APPESO_Y = 3.75 - 1  # ciò che pende da una trave ed è alto 1 m (amb_mazzi_erbe): l'origine a 2,75 m
LANTERNA_Y = 2.95    # la lanterna, più su: la catena finisce dentro la trave, e chi salta (la testa a 2,9 m) non la tocca


def bottega(liv, mis, ox=0):
    """Disegna una bottega nel luogo `liv`, con l'angolo dei muri in (ox, 0), come bottega_fabbro di SNZ-109: zoccolo di pietra
    chiara alto 2 m, intonaco fra i pali di legno, il giro di legno sotto il tetto, le finestre di due celle col davanzale a 1 m, il
    pavimento d'assi, le falde a quattro corsi coi timpani di legno e il colmo. Dentro (il rifacimento del 17/12) la stanza è chiusa da
    un soffitto d'assi a 4,125 m, coi travetti e quattro travi maestre a vista: l'intonaco arriva fino alle travi, e il tetto non si
    vede più. La porta, nel mezzo del fronte, è senza gradino e alta 4 m, con le ante aperte e stese sul fronte e la mantovana; il banco
    di moduli da 1 m a 7 m dalla porta. Il tetto non sporge di lato, perché le botteghe stanno in fila: sporge di 1 m sullo sporto e sul
    retro. Restituisce dove sono la porta e il banco."""
    W, D, porta = mis['largo'], FONDO, mis['porta']
    p0 = (W - porta) // 2
    porte = set(range(p0, p0 + porta))
    vani = set()
    for primo in mis['finestre']:
        vani |= {(primo + d, y) for d in (0, 1) for y in (1, 2)}
        liv.cella('finestra', ox + primo, 1, 0, 0)
        liv.copia('finestra_vetro', (ox + primo + 0.5, 1, 0.5, 0))
    for i in range(W):
        liv.cella('sentiero', ox + i, -1, -1)
        for k in range(D):
            bordo = i in (0, W - 1) or k in (0, D - 1)
            vano = k == 0 and i in porte
            liv.cella('muro_pietra_chiara' if bordo and not vano else 'solaio_legno', ox + i, -1, k)
            if not bordo:
                continue
            angolo = i in (0, W - 1) and k in (0, D - 1)
            for y in range(PORTA_ALTA if vano else 0, ALTO):
                if k == 0 and (i, y) in vani:
                    continue
                palo = angolo or y == ALTO - 1 or k in (0, D - 1) and i in mis['pali'] or i in (0, W - 1) and k in (5, 8)
                liv.cella('muro_pietra_chiara' if y < 2 or angolo and y < 3 else 'muro_legno' if palo else 'muro_intonaco', ox + i, y, k)
    # Il tetto: quattro falde di 2 m per parte, coi timpani che chiudono fra muro e falda, e i muri di testa di legno.
    for i in range(W):
        for j in range(4):
            for k, giro in ((2 * j - 1, 0), (D - 2 * j, 180)):
                liv.cella(mis['tetto'], ox + i, ALTO + j, k, giro)
                if i in (0, W - 1) or j == 0:
                    liv.copia('timpano_legno', (ox + i + 0.5, ALTO + j, k + 0.5, giro))
        liv.copia(mis['colmo'], (ox + i + 0.5, ALTO + 4, D / 2, 0))
    for i in (0, W - 1):
        for j in range(4):
            for k in range(2 * j + 1, D - 1 - 2 * j):
                liv.cella('muro_legno', ox + i, ALTO + j, k)
    # Il soffitto: una cella di soppalco su ogni cella dell'interno, coi travetti lungo Z; sotto, le travi maestre lungo X.
    liv.copia('soppalco', *((ox + i + 0.5, SOFFITTO_Y, k + 0.5, 90) for k in range(1, D - 1) for i in range(1, W - 1)))
    liv.copia('trave', *((ox + i + 0.5, TRAVE_Y, z, 0) for z in TRAVI_Z for i in range(1, W - 1)))
    # La porta: le ante di SNZ-109 aperte del tutto, stese sul fronte ai due lati del vano, che resta libero; la mantovana in ogni
    # cella del vano, se la bottega è aperta.
    liv.copia('porta_anta', (ox + p0, 0, -0.125, 180), (ox + p0 + porta, 0, -0.125, 0))
    banco = (ox + (W - mis['banco']) / 2, ox + (W + mis['banco']) / 2)
    if mis['aperta']:
        liv.copia('tendina_porta', *((ox + p0 + d + 0.5, 0, 0.5, 0) for d in range(porta)))
    if mis['banco']:
        liv.copia('bancone', *((banco[0] + d + 0.5, 0, BANCO_Z, 0) for d in range(mis['banco'])))
    liv.marca('uscita nord', ox + p0, 0, 0, f' larga {porta}')
    return p0, banco


# ---- i mestieri: un edificio per bottega -------------------------------------------------------------------------

_SCATOLE = {}


def scatola(pezzo):
    """La scatola che ferma di un pezzo, in metri e senza giri, da pezzi.json (già scritto); chi non ferma vale una cella."""
    if not _SCATOLE:
        with open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8') as f:
            for v in json.load(f)['entries']:
                scatole = v.get('boxes') if v.get('blocksWalk', True) else None
                scatole = scatole or [[-0.5, 0, -0.5, 0.5, 1, 0.5]]
                _SCATOLE[v['id']] = tuple(min(s[i] for s in scatole) for i in range(3)) + tuple(max(s[i] for s in scatole) for i in range(3, 6))
    return _SCATOLE[pezzo]


MURI = {'fondo': 0, 'destra': 90, 'davanti': 180, 'sinistra': 270}


def contro(W, pezzo, muro, da, y=0.0, piu=0, scosta=0.0):
    """Un pezzo contro un muro dell'interno, girato col muro a +Z: `da` è dove comincia lungo il muro (x sul fondo e sul davanti,
    z sui fianchi), `scosta` quanto ne sta lontano. `piu`: gradi in più, meno di un quarto, che non cambiano la scatola."""
    g = MURI[muro]
    b = scatola(pezzo)
    a, c = gira(b[0], b[2], g), gira(b[3], b[5], g)
    x0, z0, x1, z1 = min(a[0], c[0]), min(a[1], c[1]), max(a[0], c[0]), max(a[1], c[1])
    if muro == 'fondo':
        x, z = da - x0, FONDO - 1 - scosta - z1
    elif muro == 'davanti':
        x, z = da - x0, 1 + scosta - z0
    elif muro == 'sinistra':
        x, z = 1 + scosta - x0, da - z0
    else:
        x, z = W - 1 - scosta - x1, da - z0
    return (pezzo, round(x, 4), y, round(z, 4), (g + piu) % 360)


def libero(pezzo, x, z, g=0, y=0.0):
    return (pezzo, x, y, z, g % 360)


def lanterne(*posti):
    """Le lanterne appese alle travi maestre: (x, z della trave)."""
    return [libero('lanterna_appesa', x, z, 0, LANTERNA_Y) for x, z in posti]


def erbe(*posti):
    """I mazzi d'erbe a seccare appesi alle travi maestre, due celle verso +X da `x`."""
    return [libero('mazzi_erbe', x, z, 0, APPESO_Y) for x, z in posti]


SUL_BANCO = 0.9375   # il piano di amb_bancone
SUL_TAVOLO = 0.75    # il piano di amb_tavolo
SUL_TOVAGLIA = SUL_TAVOLO + 1 / 32   # la tovaglia di amb_tavola_apparecchiata, posata sul tavolo
SUL_LAVORO = 0.9375  # il piano di amb_banco_lavoro
SULLA_CASSA = 0.875  # i montanti di amb_cassa

# Il secondo giro (commento 2469): la sala di 12 × 12 si legge come tre spazi raccolti. Un tramezzo a 11 m dal fronte chiude il
# retrobottega, profondo 1,875 m, con la tenda nel vano di 4 m dietro il mercante; dietro il banco restano 2,025 m per passare.
TRAMEZZO_Z = 11.0                    # il mezzo del tramezzo: va da 10,875 a 11,125
SUL_TRAMEZZO = TRAMEZZO_Z - 0.625    # ciò che si appende alla faccia verso il banco (girato di 0, il muro a +Z)
SPALLETTA_Z = 4.0                    # il tramezzo corto che chiude l'angolo di lavoro davanti a sinistra
DENTRO_SPALLETTA = SPALLETTA_Z - 0.625   # appeso alla sua faccia verso il fronte (girato di 0)
FUORI_SPALLETTA = SPALLETTA_Z + 0.625    # appeso alla sua faccia verso la sala (girato di 180)


def tramezzi(*celle, z=TRAMEZZO_Z):
    return [libero('tramezzo', i + 0.5, z) for i in celle]


def scaffali(W, *posti):
    """Gli scaffali alti fino al soffitto, contro il fondo: (da x, merce)."""
    return [contro(W, f'scaffale_alto_{merce}', 'fondo', x) for x, merce in posti]


def soppalco_destro(W, z=3.0):
    """Il palco del magazzino sul fianco destro, da z a z + 2 (fra due travi), a 3 m; la scala a pioli subito dopo."""
    return [libero('palchetto', W - 1.5, z + 1.5, 90, 3.0), libero('scala_pioli', W - 1.5, z + 2.5, 90)]


def vetrate(tinta, *primi):
    """I vetri colorati nel lunotto delle finestre che cominciano in `primi`, posati come amb_finestra_vetro."""
    return [libero(f'vetrata_{tinta}', primo + 0.5, 0.5, 0, 1.0) for primo in primi]


def arredi(mestiere, W):
    """Gli arredi di ogni mestiere, nelle coordinate della bottega: (pezzo, x, y, z, gradi). Il rifacimento del 17/12 (stanze piene,
    ogni mestiere coi suoi oggetti, luce calda) e il secondo giro (commento 2469): tre spazi raccolti, cioè la bottega davanti al
    banco, il retrobottega dietro il tramezzo e la tenda, e un angolo di lavoro (la spalletta a sinistra, o la forgia del fabbro) col
    palco del magazzino e la sua scala; i vetri colorati nei lunotti, che lasciano passare la luce calda del giorno; i muri carichi
    fino al soffitto; il pavimento vivo; e i segni di chi ci sta, il gatto che dorme, la pentola che fuma, i fogli sul banco, la
    sedia girata.
    Ciò che ferma sta contro i muri: sui fianchi al più 0,9 m, così fra il muro e il banco restano 2 m per andare dal mercante. Fra
    due cose che ferma restano almeno 1,2 m, o meno di 0,7 (§7.5). Davanti al banco solo ciò che non ferma."""
    c = lambda *a, **k: contro(W, *a, **k)
    T_ = SUL_TRAMEZZO
    if mestiere == 'fabbro':
        return [
            # L'officina dietro il banco: la forgia accesa nel mezzo, il mantice e la vasca a destra, l'incudine davanti.
            libero('forgia', 6.0, 13 - 1.05), libero('forgia_canna', 6.0, 13 - 1.05, y=5),
            c('mantice', 'fondo', 8.6), c('vasca', 'fondo', 10.95), libero('incudine', 9.4, 11.2, 0),
            c('attrezzi', 'fondo', 9.0, y=1.4), c('scudo', 'fondo', 11.4, y=2.3), libero('secchio', 12.4, 11.6, 30),
            # A sinistra il deposito, dietro la spalletta: il carbone, la legna e il crogiolo sotto gli scaffali dei ferri.
            *tramezzi(1, 2, 3),
            *scaffali(W, (1, 'ferri'), (3, 'ferri')),
            libero('carbone', 1.5, 12.0), libero('legna', 2.6, 12.0), libero('legna', 3.7, 12.0), libero('crogiolo', 4.7, 12.05),
            libero('attrezzi', 1.45, T_, 0, 1.4), libero('cartello', 3.4, T_, 0, 1.6),
            # Le armi alle pareti: due rastrelliere e la botte delle lance a sinistra; lingotti, armatura e scudi a destra, sotto il
            # palco dei lingotti.
            c('rastrelliera', 'sinistra', 3.2), c('rastrelliera', 'sinistra', 5.6), c('botte_lance', 'sinistra', 8.1),
            c('scudo', 'sinistra', 8.8, y=2.3), c('scudo', 'sinistra', 9.6, y=2.2), libero('trofeo', 1.0 + 0.5, 4.4, 270, 2.6),
            *soppalco_destro(W),
            c('scaffale_lingotti', 'destra', 2.9), c('manichino', 'destra', 6.2), c('scudo', 'destra', 7.4, y=2.3), c('attrezzi', 'destra', 9.4, y=1.4),
            # Gli angoli davanti: la mola, la legna, i sacchi; i vetri color ambra.
            libero('mola', 12.0, 2.0), c('legna', 'davanti', 10.2), c('sacchi', 'davanti', 1.05, piu=10), libero('lingotti', 3.0, 1.6, 70),
            *vetrate('ambra', 2, 10),
            # Sul banco la merce e gli ordini: spade, elmo, lingotti, fogli. A terra la segatura davanti alla forgia.
            libero('spada', 5.2, 8.35, 100, SUL_BANCO), libero('elmo', 8.9, 8.4, 200, SUL_BANCO), libero('lingotti', 6.4, 8.5, 15, SUL_BANCO),
            libero('fogli', 7.6, 8.45, 20, SUL_BANCO),
            libero('pelle', 7, 5.6, 5), libero('paglia', 9.0, 9.4), libero('assi_rappezzo', 3.5, 6.6),
            *lanterne((7, 8.5), (2.5, 5.5)),
        ]
    # Le botteghe col retrobottega: il tramezzo in due tratti, la tenda nel vano dietro il mercante, gli scaffali fino al soffitto
    # contro il fondo; davanti a sinistra la spalletta dell'angolo di lavoro, col banco, la sedia girata e gli attrezzi.
    retro = [*tramezzi(1, 2, 3, 4, 9, 10, 11, 12), libero('tenda_retro', 5.5, TRAMEZZO_Z)]
    angolo = [*tramezzi(1, 2, z=SPALLETTA_Z), c('banco_lavoro', 'sinistra', 1.2), libero('attrezzi', 1.45, DENTRO_SPALLETTA, 0, 1.5)]
    if mestiere == 'erborista':
        return retro + angolo + [
            *scaffali(W, (1, 'vasi'), (3, 'dispensa'), (5, 'vasi'), (7, 'libri'), (9, 'vasi'), (11, 'dispensa')),
            libero('giare', 4.4, 12.0, 0), libero('giare', 9.6, 12.0, 0), libero('cesto', 7.0, 12.1, 160),
            libero('cartello', 2.0, T_, 0, 1.6), libero('quadro', 3.6, T_, 0, 1.7), libero('mappa', 11.0, T_, 0, 1.5),
            # L'angolo dei decotti: la pentola che fuma sul banco, le ricette, la sedia girata.
            libero('pentola_fumante', 1.45, 2.98, 270, SUL_LAVORO), libero('sedia', 2.5, 1.95, 160),
            libero('cartello', 2.0, FUORI_SPALLETTA, 180, 1.6),
            # I fianchi: piante, giare e lo speziale a sinistra; le bocce sotto il palco a destra, piante e giare.
            c('pianta_alta', 'sinistra', 4.5), c('giare', 'sinistra', 5.4), c('pianta_vaso', 'sinistra', 6.6), c('speziale', 'sinistra', 7.6),
            c('giare', 'sinistra', 9.9),
            *soppalco_destro(W),
            c('scaffale_pozioni', 'destra', 2.2), c('pianta_vaso', 'destra', 6.5), c('pianta_alta', 'destra', 8.8), c('giare', 'destra', 9.9),
            c('giare', 'davanti', 11.2), c('pianta_vaso', 'davanti', 12.2),
            *vetrate('verde', 2, 10),
            # Sul banco: mortaio, bilancia, un cesto d'erbe appena colte, una candela e le ricette.
            libero('mortaio', 5.0, 8.45, 40, SUL_BANCO), libero('bilancia', 8.9, 8.4, 170, SUL_BANCO), libero('cesto', 6.2, 8.4, 10, SUL_BANCO),
            libero('candela', 9.75, 8.6, 0, SUL_BANCO), libero('fogli', 7.4, 8.45, 350, SUL_BANCO),
            libero('tappeto_rosso', 6.0, 5.5), libero('gatto', 7.5, 6.6, 200, 0.0625), libero('assi_rappezzo', 3.5, 7.0),
            # Le erbe a seccare sulle travi, fuori dal vano della porta, dal palco e dalla scala; le lanterne fra i mazzi.
            *erbe((1.5, 2.5), (3.5, 2.5), (9.5, 2.5), (11.5, 2.5), (1.5, 5.5), (1.5, 8.5), (11.5, 8.5),
                  (1.5, 11.5), (3.5, 11.5), (5.5, 11.5), (7.5, 11.5), (9.5, 11.5), (11.5, 11.5), (4.5, 8.5), (8.5, 8.5)),
            *lanterne((7, 8.5), (7, 5.5)),
        ]
    if mestiere == 'alchimista':
        return retro + angolo[:1] + angolo[2:] + [
            # Il laboratorio dietro la tenda: il piano di pietra con le bocce, l'alambicco, i libri fino al soffitto.
            *scaffali(W, (1, 'libri'), (3, 'vasi'), (5, 'libri'), (7, 'libri'), (9, 'vasi'), (11, 'libri')),
            libero('banco_alchimia', 5.9, 12.0), libero('ampolle', 5.9, 12.1, 10, SUL_BANCO), libero('libri', 6.9, 12.05, 200, SUL_BANCO),
            libero('alambicco', 9.95, 12.05),
            libero('carta_stelle', 2.0, T_, 0, 1.3), libero('mappa', 11.0, T_, 0, 1.5),
            # L'angolo del calderone che bolle, con la sua luce verde, e la sedia girata fra il calderone e la spalletta.
            libero('calderone', 2.6, 2.0, 15), libero('luce_verde', 2.6, 2.0, 0, 1.35), libero('sedia', 2.5, 3.25, 200),
            libero('cartello', 2.0, FUORI_SPALLETTA, 180, 1.6),
            # I fianchi: pozioni, il baule, il leggio col libro aperto; l'astrolabio sotto il palco, una libreria e un baule.
            c('scaffale_pozioni', 'sinistra', 4.3), c('baule', 'sinistra', 6.8, piu=5), c('leggio', 'sinistra', 8.0),
            *soppalco_destro(W),
            c('astrolabio', 'destra', 2.9), c('libreria', 'destra', 6.0), c('baule', 'destra', 8.4, piu=-5), c('carta_stelle', 'destra', 9.1, y=1.2),
            c('baule', 'davanti', 10.3), libero('libri', 11.7, 1.5, 300),
            *vetrate('viola', 2, 10),
            # Sul banco: bocce, libri, candele e fogli.
            libero('ampolle', 5.0, 8.4, 190, SUL_BANCO), libero('libri', 6.3, 8.45, 10, SUL_BANCO), libero('candela', 8.0, 8.6, 0, SUL_BANCO),
            libero('candela', 9.75, 8.5, 0, SUL_BANCO), libero('bilancia', 9.0, 8.35, 160, SUL_BANCO), libero('fogli', 7.25, 8.4, 15, SUL_BANCO),
            libero('tappeto_viola', 6.0, 5.5), libero('assi_rappezzo', 9.5, 3.5),
            *erbe((1.5, 11.5), (11.5, 11.5)),
            *lanterne((7, 8.5), (7, 5.5)),
        ]
    if mestiere == 'bottega':
        return retro + angolo + [
            # Il magazzino dietro la tenda: le botti, la merce ammassata, una cassa e i sacchi, davanti agli scaffali pieni.
            *scaffali(W, (1, 'merce'), (3, 'dispensa'), (5, 'merce'), (7, 'dispensa'), (9, 'merce'), (11, 'ferri')),
            libero('botti', 5.9, 12.0), libero('merce_ammassata', 11.5, 12.0), libero('cassa', 1.65, 12.05, 6), libero('sacchi', 3.0, 12.0),
            libero('cartello', 2.0, T_, 0, 1.6), libero('quadro', 3.6, T_, 0, 1.7), libero('mappa', 11.0, T_, 0, 1.5),
            # L'angolo dei conti: il banco con la candela e la tazza, la sedia girata.
            libero('candela', 1.6, 2.95, 0, SUL_LAVORO), libero('tazza', 1.25, 3.0, 40, SUL_LAVORO), libero('sedia', 2.5, 1.95, 160),
            libero('cartello', 2.0, FUORI_SPALLETTA, 180, 1.6),
            # I fianchi: merce ammassata, una cassa col gatto che dorme, un barile e i sacchi a sinistra; lo scaffale sotto il palco,
            # le botti e un barile a destra.
            c('merce_ammassata', 'sinistra', 4.3), c('cassa', 'sinistra', 6.6), libero('gatto', 1.45, 7.05, 90, SULLA_CASSA),
            c('barile', 'sinistra', 7.9), c('sacchi', 'sinistra', 9.3), c('quadro', 'sinistra', 4.8, y=2.2), c('attaccapanni', 'sinistra', 8.9, y=0.8),
            *soppalco_destro(W),
            c('scaffale', 'destra', 1.9), c('botti', 'destra', 6.0), c('barile', 'destra', 8.4),
            libero('cesto', 12.4, 10.5, 30),
            c('cassa', 'davanti', 11.2, piu=12), c('barile', 'davanti', 12.2),
            *vetrate('ambra', 2, 10),
            # Sul banco: la bilancia, il registro, una candela, il pane, i fogli.
            libero('bilancia', 5.1, 8.4, 20, SUL_BANCO), libero('libri', 6.4, 8.45, 80, SUL_BANCO), libero('candela', 8.2, 8.6, 0, SUL_BANCO),
            libero('pane', 9.3, 8.4, 30, SUL_BANCO), libero('fogli', 7.4, 8.4, 10, SUL_BANCO),
            libero('tappeto_blu', 6.0, 5.5), libero('assi_rappezzo', 3.5, 7.0),
            *lanterne((7, 8.5), (7, 5.5)),
        ]
    if mestiere == 'taverna':
        tavoli = []
        # Quattro tavoli apparecchiati con le panche, due per fianco, contro i muri; sopra, le lanterne.
        for x in (1.5, W - 2.5):
            for z in (2.4, 6.0):
                tavoli += [libero('tavolo', x, z), libero('tavola_apparecchiata', x, z, 0, SUL_TAVOLO), libero('panca', x, z - 0.85),
                           libero('panca', x + 1, z + 0.85, 180), libero('candela', x + 0.9, z + 0.03, 0, SUL_TOVAGLIA)]
        return tavoli + [
            # La cucina e la dispensa dietro il tramezzo: la tenda nel vano dietro l'oste, il tavolo con la pentola che fuma, le botti
            # e gli scaffali pieni fino al soffitto.
            *tramezzi(*range(1, 8), *range(12, 20)), libero('tenda_retro', 8.5, TRAMEZZO_Z),
            *scaffali(W, (1, 'dispensa'), (3, 'merce'), (5, 'dispensa'), (8, 'dispensa'), (10, 'merce'), (12, 'dispensa'), (14, 'merce'),
                      (16, 'dispensa'), (18, 'merce')),
            libero('tavolo', 9.0, 12.05), libero('pentola_fumante', 9.3, 12.1, 0, SUL_TAVOLO), libero('tagliere', 10.3, 12.05, 10, SUL_TAVOLO),
            libero('botti', 5.5, 12.0), libero('barile', 7.6, 11.6), libero('barile', 12.6, 11.6), libero('botti', 16.5, 12.0),
            # Il banco dell'oste: le stoviglie, il trofeo, il cartello del giorno appesi al tramezzo.
            libero('mensola_stoviglie', 3.5, SUL_TRAMEZZO, 0, 1.6), libero('trofeo', 6.5, SUL_TRAMEZZO, 0, 2.0),
            libero('cartello', 13.0, SUL_TRAMEZZO, 0, 1.6), libero('mensola_stoviglie', 15.0, SUL_TRAMEZZO, 0, 1.6),
            libero('quadro', 18.0, SUL_TRAMEZZO, 0, 1.8),
            # Il focolare a sinistra, col gatto che dorme e la sedia girata; il palco del magazzino a destra, fra le travi.
            c('camino', 'sinistra', 7.5), libero('gatto', 3.0, 9.0, 90), libero('sedia', 2.9, 7.8, 200),
            libero('palchetto', W - 1.5, 7.5, 90, 3.0), libero('scala_pioli', W - 1.5, 8.5, 90),
            c('barile', 'destra', 9.0, piu=20), c('barile', 'destra', 9.9, piu=55),
            c('quadro', 'destra', 4.2, y=2.0), c('arazzo', 'destra', 9.8, y=1.1),
            *vetrate('ambra', 5, 14),
            # Sul banco: boccali, il pane, una candela, un'altra pentola che fuma.
            libero('tazza', 7.0, 8.4, 30, SUL_BANCO), libero('tazza', 7.6, 8.5, 200, SUL_BANCO), libero('tazza', 12.4, 8.45, 80, SUL_BANCO),
            libero('pane', 9.0, 8.4, 20, SUL_BANCO), libero('candela', 11.0, 8.6, 0, SUL_BANCO), libero('tazza', 13.9, 8.4, 150, SUL_BANCO),
            libero('tappeto_rosso', 9.5, 5.5), libero('paglia', 6.5, 3.0), libero('assi_rappezzo', 13.5, 3.5),
            *lanterne((2.5, 5.5), (W - 2.5, 5.5), (10.5, 8.5)),
        ]
    # La chiusa è sfitta: il banco vuoto, niente merce né luci; restano due casse vuote, un barile, la legna e la paglia.
    return [c('cassa', 'fondo', 1.2, piu=8), c('cassa', 'fondo', 2.2, piu=-5), c('barile', 'sinistra', 11.0), c('legna', 'destra', 11.6),
            libero('paglia', 6.0, 10.0)]


# I mestieri, nell'ordine del campione: l'edificio, il mestiere delle sue copie, la misura, il mercante e se mercanti.json lo conosce
# già (gli altri restano in commento finché non c'è: un id che manca è un errore del luogo).
MESTIERI = (('citta_fabbro', 'fabbro', PICCOLA, 'blacksmith', True), ('citta_alchimista', 'alchimista', PICCOLA, 'alchemist', False),
            ('citta_erborista', 'erborista', PICCOLA, 'herbalist', True), ('citta_bottega', 'bottega', PICCOLA, 'general', False),
            ('citta_bottega_chiusa', 'chiusa', CHIUSA, None, False), ('citta_taverna', 'taverna', GRANDE, 'innkeeper', False))
MERCANTE_Z = 9       # la cella dietro il banco, sull'asse della porta
INSEGNA_Y = 3 - 4 / 16   # la tavola appesa comincia 4 voxel sopra l'origine: il bordo basso a 3 m


def mestiere(liv, nome, mis, chi, conosciuto):
    """Una bottega col suo mestiere: il guscio, le due insegne (la tavola sopra la porta e quella appesa al pilastro a est), le
    vetrine nelle finestre, gli arredi e il mercante. Restituisce ciò che serve per le prove delle misure."""
    p0, banco = bottega(liv, mis)
    segno = 'vuota' if nome == 'chiusa' else nome
    W, porta = mis['largo'], mis['porta']
    liv.copia(f'insegna_porta_{segno}', (p0 + porta / 2, PORTA_ALTA, 0, 0))
    liv.copia(f'insegna_bottega_{segno}', (p0 + porta + 0.5, INSEGNA_Y, -0.5, 0))
    if nome != 'chiusa':
        liv.copia(f'vetrina_{nome}', *((primo + 0.5, 1, 0.5, 0) for primo in mis['finestre']))
    posati = arredi(nome, W)
    for p, x, y, z, g in posati:
        liv.copia(p, (x, y, z, g))
    mercante = (W // 2, MERCANTE_Z)
    if chi and conosciuto:
        liv.marca('mercante', mercante[0], 0, mercante[1], f' {chi}')
    elif chi:
        liv.marcatori.append(f'// mercante {mercante[0]} 1 {mercante[1] - liv.lati[1]} {chi}   (quando mercanti.json lo conosce, diventa un marcatore)')
    return [(p, x, z, g) for p, x, y, z, g in posati if y == 0], banco, mercante, (1, W - 1), mis


def edificio(nome, segno, mis, chi, conosciuto):
    righe = {'fabbro': 'del fabbro', 'alchimista': "dell'alchimista", 'erborista': "dell'erborista", 'bottega': 'generica, per i negozi ancora da fare',
             'taverna': 'della taverna', 'chiusa': 'chiusa dei lotti liberi: sfitta, col banco ma senza merce, senza mantovana e senza luci'}
    misura = (f'{mis["largo"]} × {FONDO} m, l\'interno di {mis["largo"] - 2} × {FONDO - 2} col soffitto a 4,125 m, la porta di {mis["porta"]} m senza gradino, '
              f'il banco di {mis["banco"]} m a 7 m dalla porta.')
    e = Livello('edifici', nome, 'edificio', (0, -1, mis['largo'], FONDO + 1),
                [f'La bottega {righe[segno]} della città grande (SNZ-158): {misura}',
                 'Si cambia la bottega di un lotto cambiando il nome nella sua riga di edifici.',
                 'Lo scrive prova/genera_botteghe.py, coi pezzi e nello stile degli edifici di SNZ-109 (prova/genera_campioni.py).'])
    posato = mestiere(e, segno, mis, chi, conosciuto)
    e.scrivi()
    return posato


# ---- il luogo di prova: le botteghe nei loro lotti ------------------------------------------------------------

def gira(x, z, gradi):
    g = round(gradi / 90) * 90 % 360   # come LevelPlanner: la scatola si gira al quarto più vicino
    return {0: (x, z), 90: (z, -x), 180: (-x, -z), 270: (-z, x)}[g]


def nel_luogo(box, x, z, gradi):
    a, b = gira(box[0], box[2], gradi), gira(box[3], box[5], gradi)
    return (x + min(a[0], b[0]), z + min(a[1], b[1]), x + max(a[0], b[0]), z + max(a[1], b[1]))


def campione():
    """Le sei botteghe in fila coi fronti a sud, come vuole la prova che ci cammina (strumenti/test-botteghe): ognuna è il suo edificio
    di gioco/livelli/edifici/, girato di 180 gradi e ricopiato cella per cella e copia per copia. Non sono righe di edifici perché il
    campione è un edificio, e un edificio non ne contiene altri (ARCHITETTURA §7.5): da edificio, il campione si controlla dalle porte
    in dentro, e la prova lo allunga con la strada davanti allo sporto. Solo i pavimenti stanno nelle celle, e tutto il resto è
    copia, perché la prova allunga lo strato 0. I mercanti sono in commento, anche quelli che negli edifici sono marcatori: la prova va
    al loro posto, e un mercante vero ce la spingerebbe via."""
    largo = sum(mis['largo'] for _, _, mis, _, _ in MESTIERI)
    s = Livello('prova', 'botteghe_campione', 'edificio', (0, -1, largo, FONDO + 1), [
        'Le botteghe dei mestieri (SNZ-158) nello stile degli edifici di SNZ-109, in fila nei lotti della pianta di SNZ-141 (§11-§13), coi',
        'fronti a sud: da ovest la taverna, la chiusa, la bottega generica, l\'erborista, l\'alchimista e il fabbro. Ogni lotto è il suo',
        'edificio (gioco/livelli/edifici/citta_*), girato e ricopiato qui: un edificio non ne contiene altri. In città è una riga di',
        'edifici, e per cambiare la bottega si cambia il nome. Lo scrive prova/genera_botteghe.py.'])
    s.strati = ALTO + 6
    ultima = FONDO - 1           # z0 + z1 − 1, per girare una cella
    ox = 0
    for nome, segno, mis, chi, conosciuto in reversed(MESTIERI):
        W, porta = mis['largo'], mis['porta']
        t = Livello('edifici', nome, 'edificio', (0, -1, W, FONDO + 1), [])
        mestiere(t, segno, mis, chi, conosciuto)
        for (i, y, k), (pezzo, giro) in t.celle.items():
            i, k, giro = ox + W - 1 - i, ultima - k, None if giro is None else (giro + 180) % 360
            if y < 0:
                s.celle[i, y, k] = (pezzo, giro)
            else:
                s.copie.append((pezzo, i + 0.5, y, k + 0.5, giro or 0, ''))
        s.copie += [(pezzo, ox + W - x, y, ultima + 1 - z, (g + 180) % 360, coda) for pezzo, x, y, z, g, coda in t.copie]
        p0 = (W - porta) // 2
        s.marca('uscita sud', ox + W - p0 - porta, 0, ultima, f' larga {porta}')
        mx, mz = ox + W - 1 - W // 2, ultima - MERCANTE_Z
        if chi:
            s.marcatori.append(f'// mercante {mx} 1 {mz + 1} {chi}   (dietro il banco)')
        ox += W
    s.scrivi()


def controlla_lotti(posati, librerie):
    """Le misure del §12: il banco a 7 m dalla porta e lungo 6 (9) m, 3 (5) m liberi ai lati, la cella del mercante e 8 × 4 (10 × 4)
    m davanti al banco liberi, gli arredi dentro l'interno e a 2 m dal banco; fa eccezione la forgia del fabbro, contro il fondo
    dietro il mercante, a 1,95 m (è profonda 2,2 e dietro il banco ce ne sono 4,15). Fra il banco e i fianchi restano 2 m: di lì si
    va dal mercante."""
    righe = []
    for nome, (arredi, (bx0, bx1), (mx, mz), (i0, i1), mis) in posati.items():
        cx = (i0 + i1) / 2
        mezzo = 4 if mis['largo'] == PICCOLA['largo'] else 5
        davanti = (cx - mezzo, 4, cx + mezzo, BANCO_Z - 0.4)
        for p, x, z, g in arredi:
            for b in librerie.get(p, []):
                x0, z0, x1, z1 = nel_luogo(b, x, z, g)
                assert i0 - 1e-6 <= x0 and x1 <= i1 + 1e-6 and 1 - 1e-6 <= z0 and z1 <= FONDO - 1 + 1e-6, f'{nome}: {p} fuori dall\'interno'
                assert not (x0 < mx + 1 and x1 > mx and z0 < mz + 1 and z1 > mz), f'{nome}: {p} nella cella del mercante'
                assert not (x0 < davanti[2] and x1 > davanti[0] and z0 < davanti[3] and z1 > davanti[1]), f'{nome}: {p} davanti al banco'
                dx, dz = max(0, x0 - bx1, bx0 - x1), max(0, z0 - (BANCO_Z + 0.45), BANCO_Z - 0.4 - z1)
                assert (dx * dx + dz * dz) ** 0.5 >= (1.95 if p == 'forgia' else 2) - 1e-6, f'{nome}: {p} a meno di 2 m dal banco'
                assert not (z0 < BANCO_Z + 1.6 and z1 > BANCO_Z - 1.4 and (bx0 - 2 < x1 <= bx0 or bx1 <= x0 < bx1 + 2)), f'{nome}: {p} chiude il passaggio di fianco al banco'
        righe.append(f'{nome}: banco {bx1 - bx0:g} × 1 m, faccia a {BANCO_Z - 0.4 - 1:g} m dalla porta; ai lati {min(bx0 - i0, i1 - bx1):g} m; '
                     f'mercante nella cella {mx} {mz}; davanti {davanti[2] - davanti[0]:g} × {davanti[3] - davanti[1]:g} m liberi; {len(arredi)} arredi')
    return righe


# ---- le misure dei pezzi --------------------------------------------------------------------------------------

def controlla(m):
    nome = m.nome[4:]
    righe = []

    def vicino(a, b, cosa, quanto=0.0):
        assert abs(a - b) <= quanto + 1e-9, f'{nome}: {cosa} {a:g} invece di {b:g}'
        righe.append(f'{cosa} {a:g} m')
    if nome.startswith('insegna_porta_'):
        vicino(48 / 16, 3, 'tavola')
        vicino(13 / 16, 0.8, 'alta', 0.02)
        vicino(PORTA_ALTA, 4, 'bordo basso')
    elif nome.startswith('insegna_bottega_'):
        vicino(INSEGNA_Y + 4 / 16, 3, 'tavola da')
        vicino(9 / 16, 0.5625, 'segno')
    elif nome == 'tendina_porta':
        vicino(53 / 16, 3.3125, 'da')
        vicino(64 / 16, 4, 'fino a')
        vicino(-8 / 16, -0.5, 'sul filo di fuori del muro')
    elif nome == 'lanterna_appesa':
        vicino(LANTERNA_Y, 2.95, 'da')
        vicino(LANTERNA_Y + 1, 3.95, 'fino a, dentro la trave')
    elif nome == 'arco_androne':
        vicino(80 / 16, 5, 'vano largo')
        vicino(64 / 16, 4, 'vano alto')
        vicino(16 / 16, 1, 'spesso')
    return righe


# ---- i .import (Godot li riscrive uguali con strumenti/import: qui ci sono quelli che mancano) -------------------

UID = 'abcdefghijklmnopqrstuvwxy012345678'


def uid(percorso):
    """Un uid di Godot (base 34, come ResourceUID::id_to_text) dal percorso: lo stesso a ogni giro."""
    v = int(hashlib.md5(('sanzen/' + percorso).encode()).hexdigest()[:15], 16) & ((1 << 62) - 1)
    testo = ''
    while True:
        testo = UID[v % 34] + testo
        v //= 34
        if not v:
            return 'uid://' + testo


def importazioni(modelli):
    with open(os.path.join(CARTELLA, 'amb_lanterna_strada.png.import'), encoding='utf-8') as f:
        png = f.read()
    with open(os.path.join(CARTELLA, 'amb_lanterna_strada.bbmodel.import'), encoding='utf-8') as f:
        bb = f.read()
    for m in modelli:
        for nome, modello in [(m.nome + '.bbmodel', bb)] + [(i[0] + '.png', png) for i in m.immagini]:
            dove = os.path.join(CARTELLA, nome + '.import')
            if os.path.exists(dove):
                continue
            vecchio = 'amb_lanterna_strada' + nome[nome.index('.'):]
            res = 'res://asset/modelli/'
            testo = modello.replace(hashlib.md5((res + vecchio).encode()).hexdigest(), hashlib.md5((res + nome).encode()).hexdigest())
            testo = testo.replace(vecchio, nome)
            testo = '\n'.join(f'uid="{uid(res + nome)}"' if r.startswith('uid=') else r for r in testo.split('\n'))
            with open(dove, 'w', encoding='utf-8', newline='\n') as f:
                f.write(testo)

if __name__ == '__main__':
    modelli = [pezzo() for pezzo in PEZZI]
    for modello in modelli:
        misure = controlla(modello)
        modello.scrivi()
        print(f"{modello.nome}: {12 * len(modello.cubi)} triangoli, {len(modello.cubi)} cubi, texture {modello.immagini[0][1].w}×{modello.immagini[0][1].h};",
              '; '.join(misure))
    scrivi_pezzi(modelli)
    importazioni(modelli)
    posati = {segno: edificio(nome, segno, mis, chi, conosciuto) for nome, segno, mis, chi, conosciuto in MESTIERI}
    campione()
    with open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8') as f:
        voci = json.load(f)['entries']
    librerie = {v['id']: (v.get('boxes') or [[-0.5, 0, -0.5, 0.5, 1, 0.5]]) for v in voci if v.get('blocksWalk', True)}
    for riga in controlla_lotti(posati, librerie):
        print(riga)
