"""Le botteghe dei mestieri della città grande (SNZ-158) nello stile già approvato degli edifici di SNZ-109 (prova/genera_campioni.py):
montate coi pezzi a cella da 1 m di genera_edifici.py e genera_arredi.py, con le misure della pianta approvata (SNZ-141, revisione 2,
docs/proposte/CITTA-GRANDE-PIANTA.md §12) e gli scostamenti accettati: porta alta 4 m, larga 4 nella piccola e 5 nella grande, senza
gradino.

Scrive gli edifici gioco/livelli/edifici/citta_bottega_piccola, citta_bottega_grande e citta_bottega_chiusa, e il luogo di prova
gioco/livelli/prova/botteghe_campione.livello, che le mette in fila nei sei lotti coi loro mestieri. I pezzi nuovi sono solo quelli che
agli edifici di SNZ-109 mancano: la vetrina e l'insegna di ogni mestiere (fabbro, erborista, alchimista, taverna, la bottega generica e
l'insegna vuota), la tendina della porta, la tettoia del dehors e la bocca dell'androne, coi materiali e le grane di genera_arredi.py.
Scrive i loro modelli e PNG in gioco/asset/modelli e le loro righe in gioco/dati/pezzi.json (dopo `lanterna_strada`). Si rilancia
uguale. Dopo: strumenti/verifica_modelli --correggi.

Un edificio si disegna in metri suoi, come in genera_campioni.py: la porta è a −Z (a nord), l'angolo dei muri in (0, 0), si cammina a
y = 0; lo sporto è la fila k = −1. Un arredo contro un muro ha il muro a +Z.

    python prova/genera_botteghe.py
"""
import hashlib
import json
import os

import genera_citta
from genera_citta import vuote
from genera_ambienti import CARTELLA, T
from genera_edifici import PIETRA, SCURO, mattoni, tegole, tronchi
from genera_arredi import Arredo, ferro, legno, stoffa, tavola_insegna
from genera_campioni import GIOCO, Livello, n

assert genera_citta  # il suo caso per i ritagli, che prende i mezzi voxel


# ---- le misure della pianta (§12) -----------------------------------------------------------------------------
FONDO = 14           # il corpo, profondo 14 m; l'interno 12
ALTO = 5             # i muri: 5 celle, la gronda a 5 m (la pianta dice 5,5: le falde di SNZ-109 partono a celle intere)
PORTA_ALTA = 4       # la pianta dice 3,5: una porta larga 4 sta in un quadrato di 4 × 4 con la stanza, e LevelCheck vuole 4 m
BANCO_Z = 8.4        # il mezzo del banco (amb_bancone va da −0,4 a 0,45): la faccia a 8, a 7 m dalla porta; dietro 4,15 m

PICCOLA = {'nome': 'citta_bottega_piccola', 'largo': 14, 'porta': 4, 'finestre': (2, 10), 'pali': (4, 9), 'banco': 6,
           'tetto': 'tetto_ardesia', 'colmo': 'tetto_ardesia_colmo', 'lampade': (7,), 'aperta': True}
GRANDE = {'nome': 'citta_bottega_grande', 'largo': 21, 'porta': 5, 'finestre': (2, 5, 14, 17), 'pali': (7, 13), 'banco': 9,
          'tetto': 'tetto_bruno', 'colmo': 'tetto_bruno_colmo', 'lampade': (7, 14), 'aperta': True}
CHIUSA = dict(PICCOLA, nome='citta_bottega_chiusa', lampade=(), aperta=False)   # sfitta: il banco c'è, la tendina e le luci no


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
    """La tendina corta della porta senza ante chiuse, una cella di vano: il bastone sotto l'architrave a 4 m e quattro teli a
    pieghe, con le pieghe di amb_tenda, che scendono fino a 2,44 e 2,5 m: sopra la camera, che passa fino a 2,35. Si posa nel mezzo
    di ogni cella della porta, a terra."""
    pieghe = stoffa(16, 32, T['tenda rossa'], 1741)
    for x in range(0, 16, 4):
        pieghe.rett(x, 0, 1, 32, T['tenda rossa'][0])
    m = Arredo('amb_tendina_porta', {'telo': pieghe, 'orlo': stoffa(16, 16, T['ricamo'], 1742), 'legno': legno(16, 16, 1743, SCURO)})
    m.sc('bastone', -8, 62, -1.5, 16, 2, 3, 'legno')
    for i in range(4):
        basso = 39 if i % 2 == 0 else 40
        m.sc(f'telo_{i + 1}', -7.5 + 4 * i, basso + 1, -1, 3, 61 - basso, 2, 'telo')
        m.sc(f'orlo_{i + 1}', -7.5 + 4 * i, basso, -1, 3, 1, 2, 'orlo')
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
         insegna_bottega_vuota, tendina_porta, tettoia_dehors, arco_androne)
# I pezzi della prima revisione, che ora fanno i pezzi di SNZ-109: le loro righe si tolgono da pezzi.json.
TOLTI = ('bottega_piccola', 'bottega_grande', 'bottega_chiusa', 'finestra_bottega', 'finestra_bottega_vetro', 'bancone_bottega',
         'tavolo_taverna', 'panca_taverna', 'pavimento_bottega', 'lastrico')


# ---- pezzi.json -----------------------------------------------------------------------------------------------

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false'
RIGHE = {'amb_tendina_porta': f'{SOLO_VISTA}, "castsShadow": false', 'amb_tettoia_dehors': '', 'amb_arco_androne': ''}
for _m in SEGNI:
    RIGHE[f'amb_insegna_bottega_{_m}'] = SOLO_VISTA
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

def capriate(largo):
    return [x for x in (3.5 * c for c in range(1, 8)) if x <= largo - 3.5]


def bottega(liv, mis, ox=0):
    """Disegna una bottega nel luogo `liv`, con l'angolo dei muri in (ox, 0), come bottega_fabbro di SNZ-109: zoccolo di pietra
    chiara alto 2 m, intonaco fra i pali di legno, il giro di legno sotto il tetto, le finestre di due celle col davanzale a 1 m, il
    pavimento d'assi, le falde a quattro corsi coi timpani di legno, il colmo e le capriate a vista. La porta, nel mezzo del fronte,
    è senza gradino e alta 4 m, con le ante aperte e stese sul fronte e la tendina corta; il banco di moduli da 1 m a 7 m dalla porta. Il tetto
    non sporge di lato, perché le botteghe stanno in fila: sporge di 1 m sullo sporto e sul retro. Restituisce dove sono la porta e il banco."""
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
    liv.copia('capriata', *((ox + x, ALTO, D / 2, 90) for x in capriate(W)))
    # La porta: le ante di SNZ-109 aperte del tutto, stese sul fronte ai due lati del vano, che resta libero; la tendina in ogni
    # cella del vano, se la bottega è aperta.
    liv.copia('porta_anta', (ox + p0, 0, -0.125, 180), (ox + p0 + porta, 0, -0.125, 0))
    banco = (ox + (W - mis['banco']) / 2, ox + (W + mis['banco']) / 2)
    if mis['aperta']:
        liv.copia('tendina_porta', *((ox + p0 + d + 0.5, 0, 0.5, 0) for d in range(porta)))
    if mis['banco']:
        liv.copia('bancone', *((banco[0] + d + 0.5, 0, BANCO_Z, 0) for d in range(mis['banco'])))
    # Le lampade pendono dalle capriate sopra lo spazio davanti al banco.
    for x in mis['lampade']:
        liv.copia('lampada_soffitto', (ox + x, 3.6, 6, 25 * x))
        liv.copia('catena', (ox + x, 5.5, 6, 0))
        liv.copia('luce_lampada', (ox + x, 3.6, 6, 0), coda=' luce 1.5 14')
    liv.marca('uscita nord', ox + p0, 0, 0, f' larga {porta}')
    return p0, banco


def edificio(mis, nota):
    e = Livello('edifici', mis['nome'], 'edificio', (0, -1, mis['largo'], FONDO + 1),
                [*nota, 'Lo scrive prova/genera_botteghe.py, coi pezzi e nello stile degli edifici di SNZ-109 (prova/genera_campioni.py).'])
    bottega(e, mis)
    e.scrivi()


# ---- il luogo di prova: le botteghe nei loro lotti ------------------------------------------------------------

def gira(x, z, gradi):
    g = round(gradi / 90) * 90 % 360   # come LevelPlanner: la scatola si gira al quarto più vicino
    return {0: (x, z), 90: (z, -x), 180: (-x, -z), 270: (-z, x)}[g]


def nel_luogo(box, x, z, gradi):
    a, b = gira(box[0], box[2], gradi), gira(box[3], box[5], gradi)
    return (x + min(a[0], b[0]), z + min(a[1], b[1]), x + max(a[0], b[0]), z + max(a[1], b[1]))


# Gli arredi di ogni mestiere nella piccola, nelle coordinate della bottega: due contro il muro di fondo, dietro il banco, e uno per
# fianco dalla parte di chi compra, fuori dallo spazio davanti al banco.
ARREDI = {
    'fabbro': [('rastrelliera', 2.5, 12.5, 0), ('scaffale_lingotti', 10.5, 12.5, 0), ('incudine', 2, 4.5, 90), ('manichino', 12, 4.5, 270)],
    'alchimista': [('scaffale_pozioni', 2.5, 12.5, 0), ('libreria', 10.5, 12.5, 0), ('alambicco', 1.5, 4.5, 270), ('calderone', 12, 4.5, 180)],
    'erborista': [('speziale', 2.5, 12.5, 0), ('scaffale_pozioni', 10.5, 12.5, 0), ('pianta_alta', 2, 4.5, 180), ('semenzaio', 12.5, 4, 90)],
    'bottega': [('scaffale', 2.5, 12.5, 0), ('credenza', 10.5, 12.5, 0), ('sacchi', 2, 4.5, 160), ('cassa', 12, 4.5, 165)],
}
TAVERNA = [('tavolo', 2.5, 6.5, 0), ('panca', 2.5, 5.65, 0), ('panca', 3.5, 7.35, 180), ('tavolo', 2.5, 2.4, 0), ('panca', 3.5, 3.25, 180),
           ('tavolo', 17.5, 6.5, 0), ('panca', 17.5, 5.65, 0), ('panca', 18.5, 7.35, 180), ('tavolo', 17.5, 2.4, 0), ('panca', 18.5, 3.25, 180),
           ('camino', 1.65, 10.5, 270), ('scaffale', 7.5, 12.5, 0), ('barile', 16.5, 12.4, 10), ('barile', 17.4, 12.45, 55), ('barile', 18.3, 12.4, 30)]
LOTTI = (('fabbro', PICCOLA, 'blacksmith'), ('alchimista', PICCOLA, 'alchemist'), ('erborista', PICCOLA, 'herbalist'),
         ('bottega', PICCOLA, 'general'), ('chiusa', CHIUSA, None), ('taverna', GRANDE, 'innkeeper'))


def girato(t, s, largo):
    """Copia in `s` il luogo `t` girato di 180 gradi: i fronti, che in `t` guardano a nord come negli edifici, guardano a sud,
    come vuole la prova che ci cammina (strumenti/test-botteghe). Nel campione solo i pavimenti stanno
    nelle celle e tutto il resto è copia, perché la prova allunga lo strato 0 con la strada."""
    z0, z1 = t.lati[1], t.lati[3]
    for (i, y, k), (pezzo, giro) in t.celle.items():
        i, k, giro = largo - 1 - i, z0 + z1 - 1 - k, None if giro is None else (giro + 180) % 360
        if y < 0:
            s.celle[i, y, k] = (pezzo, giro)
        else:
            s.copie.append((pezzo, i + 0.5, y, k + 0.5, giro or 0, ''))
    s.strati = ALTO + 6
    s.copie += [(pezzo, largo - x, y, z0 + z1 - z, (g + 180) % 360, coda) for pezzo, x, y, z, g, coda in t.copie]


def campione():
    largo = sum(mis['largo'] for _, mis, _ in LOTTI)
    t = Livello('prova', 'botteghe_campione', 'edificio', (0, -1, largo, FONDO + 1), [])
    s = Livello('prova', 'botteghe_campione', 'edificio', (0, -1, largo, FONDO + 1), [
        'Le botteghe dei mestieri (SNZ-158) nello stile degli edifici di SNZ-109, in fila nei lotti della pianta di SNZ-141 (§11-§13), coi',
        'fronti a sud (gli edifici, girati di 180 gradi): fabbro, alchimista, erborista, la bottega generica e la chiusa (citta_bottega_piccola e _chiusa, 14 × 16 m col',
        'tetto), la taverna (citta_bottega_grande, 21 × 16). In città ogni lotto è il suo edificio, con le copie del mestiere qui sotto: la',
        'vetrina nelle finestre, l\'insegna sul pilastro a est della porta e gli arredi. I mercanti li mette chi fa la città: qui, in',
        'commento, i loro posti. Lo scrive prova/genera_botteghe.py.'])
    ox, posati = 0, {}
    for nome, mis, chi in LOTTI:
        W = mis['largo']
        p0, banco = bottega(t, mis, ox)
        t.copia(f'insegna_bottega_{"vuota" if nome == "chiusa" else nome}', (ox + p0 + mis['porta'] + 0.5, 2.6, -0.5, 0))
        arredi = []
        if nome != 'chiusa':
            t.copia(f'vetrina_{nome}', *((ox + primo + 0.5, 1, 0.5, 0) for primo in mis['finestre']))
            arredi = [(p, ox + x, z, g) for p, x, z, g in (TAVERNA if nome == 'taverna' else ARREDI[nome])]
            for p, x, z, g in arredi:
                t.copia(p, (x, 0, z, g))
        mercante = (ox + W // 2, 9)
        # Nel luogo girato: la porta e il mercante dall'altra parte.
        s.marca('uscita sud', largo - ox - p0 - mis['porta'], 0, FONDO - 1, f' larga {mis["porta"]}')
        if chi:
            s.marcatori.append(f'// mercante {largo - 1 - mercante[0]} 1 {FONDO - 1 - mercante[1] + 1} {chi}   (dietro il banco, quando chi fa la città ce lo mette)')
        posati[nome] = (arredi, banco, mercante, (ox + 1, ox + W - 1), mis)
        ox += W
    girato(t, s, largo)
    s.scrivi()
    return posati


def controlla_lotti(posati, librerie):
    """Le misure del §12: il banco a 7 m dalla porta e lungo 6 (9) m, 3 (5) m liberi ai lati, la cella del mercante e 8 × 4 (10 × 4)
    m davanti al banco liberi, gli arredi dentro l'interno e a 2 m dal banco."""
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
                assert (dx * dx + dz * dz) ** 0.5 >= 2 - 1e-6, f'{nome}: {p} a meno di 2 m dal banco'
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
    if nome.startswith('insegna_bottega_'):
        vicino((2.6 * 16 + 4) / 16, 2.85, 'tavola da')
        vicino(9 / 16, 0.5625, 'segno')
    elif nome == 'tendina_porta':
        vicino(39 / 16, 2.4375, 'da')
        vicino(64 / 16, 4, 'fino a')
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
    edificio(PICCOLA, ['La bottega piccola della città grande (SNZ-158): 14 × 14 m, l\'interno di 12 × 12, la porta di 4 m senza gradino, due finestre',
                       'e il banco di 6 m a 7 m dalla porta. Vetrina, insegna e arredi sono del mestiere, e li mette il lotto.'])
    edificio(GRANDE, ['La bottega grande della città grande (SNZ-158), per la taverna: 21 × 14 m, l\'interno di 19 × 12, la porta di 5 m senza',
                      'gradino, quattro finestre e il banco di 9 m a 7 m dalla porta. Vetrina, insegna e arredi li mette il lotto.'])
    edificio(CHIUSA, ['La bottega chiusa dei lotti liberi della città grande (SNZ-158): la piccola sfitta, col banco ma senza merce, senza',
                      'tendina e senza luci; l\'insegna vuota la mette il lotto.'])
    posati = campione()
    with open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8') as f:
        voci = json.load(f)['entries']
    librerie = {v['id']: (v.get('boxes') or [[-0.5, 0, -0.5, 0.5, 1, 0.5]]) for v in voci if v.get('blocksWalk', True)}
    for riga in controlla_lotti(posati, librerie):
        print(riga)
