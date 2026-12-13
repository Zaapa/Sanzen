"""Disegna il Goblin e il Goblin Veterano (SNZ-5) in gioco/asset/modelli: modelli, texture e animazioni.

Le 15 ossa di base.bbmodel con proporzioni loro: gambe corte, braccia lunghe, testa grande portata in avanti, gobba. In più
`ear_l`, `ear_r` e `weapon`, figlia di `hand_r`. Guardano −Z, la sinistra è −X. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_goblin.py            scrive i .bbmodel, i PNG e i colori nuovi della tavolozza
    python prova/genera_goblin.py --misure   controlla e stampa ingombri, limiti, passi e istanti, senza scrivere

Solo libreria standard. Chi ne ritocca uno in Blockbench lo toglie prima da GOBLIN, se no questo script lo riscrive.
"""
import argparse
import json
import math
import os
import sys

from creature import FPS, Creatura, GambaImpossibile, Passo, angolo, corda, gira, gradi, inversa, matrice, meno, metallo, misure, parte, pelle, per, vicini
from genera_ambienti import CARTELLA, T
from genera_vestiti import cuoio, fasce, insieme, orlo, stoffa


def rgb(*colori):
    return [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in colori]


# Dal più chiaro al più scuro, come in genera_vestiti.py. La pelle viene dal verde di STILE-VOXEL 4.1 (#789550).
NUOVI = {'goblin, pelle': ('#91ac62', '#789550', '#627f42', '#465f34'), 'goblin, pelle del veterano': ('#84905e', '#6b7a4c', '#55643e', '#3d4a31')}
VERDE, OLIVA = (rgb(*c) for c in NUOVI.values())


def toni(nome, *quali):
    return [T[nome][i] for i in quali]


CUOIO = toni('cuoio', 2, 1, 1, 0)
BRACHE = toni('corteccia', 2, 1, 0, 0)
ROSSO = [T['tegole'][3], T['tenda rossa'][2], T['tenda rossa'][1], T['tenda rossa'][0]]
BENDE = toni('tela', 2, 1, 0, 0)
CORDA = toni('terra', 3, 2, 1, 0)
MANICO = toni('legno', 3, 2, 1, 0)
OSSO = toni('cera', 1, 0, 0, 0)
RAME = toni('rame', 3, 2, 1, 0)
ROZZO = [*toni('ferro chiaro', 2, 1, 0), T['rame'][0]]
FERRO = toni('ferro chiaro', 3, 2, 1, 0)
BRUNITO = [T['ardesia'][4], T['ferro chiaro'][0], T['ardesia'][3], T['ardesia'][1]]
ORECCHIO = toni('terracotta', 2, 1)
GIALLI = toni('vetro acceso', 2, 1, 0)
BRACE = [T['vetro acceso'][1], T['fiamma'][1], T['fiamma'][0]]
NERO = T['soffitto'][1]
CREPA = T['ardesia'][1]
CICATRICE = T['terracotta'][3]
INTORNO = ('north', 'east', 'south', 'west')


# ---- decorazioni: (lato, toppa, colori) ---------------------------------------------------------------------------

def orbite(colonne, chiusa=()):
    """L'ombra attorno agli occhi; `chiusa` è l'occhio perso: una riga scura."""
    def decora(lato, t, c):
        if lato == 'north':
            for x in colonne:
                t.rett(x - 1, 2, 4, 4, c[3])
            for x in chiusa:
                t.rett(x - 1, 3, 4, 2, c[3])
                t.rett(x, 4, 2, 1, NERO)
    return decora


def bocca(denti):
    """Una fessura scura che gira attorno al muso, coi denti storti."""
    def decora(lato, t, c):
        if lato == 'north':
            t.rett(0, 1, t.w, 1, NERO)
            for x in denti:
                t.punto(x, 1, OSSO[0])
        elif lato == 'east':     # il davanti è a destra
            t.rett(t.w - 3, 1, 3, 1, NERO)
        elif lato == 'west':
            t.rett(0, 1, 3, 1, NERO)
    return decora


def interno(lato, t, c):
    """Dentro l'orecchio, davanti: rosato, con un bordo di pelle."""
    if lato == 'north':
        t.rett(0, 1, t.w, t.h - 1 - (t.h > 3), ORECCHIO[1])
        t.rett(0, 1, t.w, 1, ORECCHIO[0])


def dita(lato, t, c):
    for x in range(1, t.w, 2):
        if lato in INTORNO:
            t.rett(x, t.h - 2, 1, 2, c[2] if lato == 'south' else c[3])
        elif lato == 'down':
            t.rett(x, 0, 1, t.h, c[3])


def unghie(lato, t, c):
    if lato in ('north', 'up'):
        t.rett(0, 0, t.w, 1, OSSO[1])


def segno(*texel, lati=('north',), colore=CICATRICE):
    def decora(lato, t, c):
        if lato in lati:
            for x, y in texel:
                t.punto(x, y, colore)
    return decora


def rattoppo(x, y, w, h, colori, lati=('south',)):
    """Un rattoppo coi punti chiari sopra e sotto."""
    def decora(lato, t, c):
        if lato in lati:
            t.rett(x, y, w, h, colori[1])
            for i in range(x, x + w, 2):
                t.punto(i, y, BENDE[0])
                t.punto(i, y + h - 1, BENDE[0])
    return decora


def aperto(pelle_):
    """Il giubbetto aperto davanti: in mezzo si vede il petto."""
    def decora(lato, t, c):
        if lato == 'north':
            m = t.w // 2
            for y in range(t.h):
                largo = 2 if y < 2 else 1
                t.rett(m - largo, y, 2 * largo, 1, pelle_[1 if y % 3 else 2])
                t.punto(m - largo - 1, y, c[3])
                t.punto(m + largo, y, c[3])
    return decora


def sfilacciato(lato, t, c):
    """L'orlo di uno straccio: qualche filo in ombra."""
    if lato in INTORNO:
        for x in range(0, t.w, 2):
            t.rett(x, t.h - 2, 1, 2, c[3])


def borchie(lato, t, c):
    if lato in INTORNO:
        for x in range(1, t.w, 3):
            t.punto(x, t.h - 1, c[0])


# I tagli (SNZ-5): dove un arto si potrà staccare il corpo e l'arto hanno tutti e due una faccia chiusa e dipinta. Finché l'arto c'è sono nascoste.
TAGLIO = [T['fiori rossi'][2], T['fiori rossi'][1], T['cera'][0]]


def dipingi_taglio(t, x, y, w, h):
    """Rosso scuro in due toni, e un centro chiaro."""
    for j in range(h):
        for i in range(w):
            centro = (w < 3 or 0 < i < w - 1) and (h < 3 or 0 < j < h - 1) and (w > 2 or h > 2 or i + j == 0)
            t.punto(x + i, y + j, TAGLIO[2] if centro else TAGLIO[(i + j) % 2])


def taglio(*lati):
    def decora(lato, t, c):
        if lato in lati or (lato == ('east' if t.sinistra else 'west') and 'interno' in lati) or (lato == ('west' if t.sinistra else 'east') and 'esterno' in lati):
            dipingi_taglio(t, 0, 0, t.w, t.h)
    return decora


def taglio_orecchio(lato, t, c):
    """Sull'orecchio, dalla parte del cranio: solo in basso, dove il cranio lo copre anche quando si piega."""
    if lato == ('east' if t.sinistra else 'west'):
        dipingi_taglio(t, 0, 2, 2, 2)


def taglio_orecchie(lato, t, c):
    """Sul cranio, sotto l'attacco dell'orecchio."""
    if lato in ('east', 'west'):
        x = 5 if lato == 'west' else t.w - 6
        for y, colore in ((1, 0), (2, 2)):
            t.punto(x, y, TAGLIO[colore])


def moncone(m, osso, nome, da, a, lati, p, due=False):
    """Un pezzo di pelle col taglio in cima: quello del corpo sta dentro l'arto, quello dell'arto dentro il corpo, finché sono uniti.
    La base non si disegna: sta contro un pezzo pieno dello stesso osso."""
    base = {'up': 'down', 'down': 'up', 'esterno': 'east', 'interno': 'west'}[lati[0]]     # di un paio si scrive il sinistro
    (m.due if due else m.cubo)(osso, nome, da, a, pelle, p, decora=taglio(*lati), senza=(base,))


def tutti_i_tagli(orecchie):
    """Osso che si stacca, coi suoi figli -> la faccia sul corpo e quella sull'arto."""
    fuori = {'head': (('moncone_collo', 'up'), ('moncone_testa', 'down'))}
    for lato, dentro, verso_fuori in (('l', 'east', 'west'), ('r', 'west', 'east')):
        fuori |= {f'upper_arm_{lato}': ((f'moncone_spalla_{lato}', verso_fuori), (f'moncone_braccio_{lato}', dentro)),
                  f'forearm_{lato}': ((f'braccio_{lato}', 'down'), (f'giunto_gomito_{lato}', 'up')),
                  f'shin_{lato}': ((f'coscia_{lato}', 'down'), (f'giunto_ginocchio_{lato}', 'up'))}
        if orecchie:
            fuori[f'ear_{lato}'] = (('cranio', verso_fuori, (5 / 9, 6 / 9, 4 / 7, 6 / 7)), (f'orecchio_{lato}', dentro, (0, 1, 0, 0.5)))
    return fuori


# ---- le parti in comune ------------------------------------------------------------------------------------------------

def arti(m, p, mezzo):
    """Le braccia, dalla spalla al polso, coi giunti a filo: larghe due volte `mezzo`."""
    (x, spalla, z), gomito, polso = m.perni['upper_arm_l'], m.perni['forearm_l'][1], m.perni['hand_l'][1]
    meta = 2 if mezzo < 2 else 2.5
    cima = math.ceil(spalla) + 1

    def pezzo(osso, nome, da, a, decora=None):
        m.due(osso, nome, (x - mezzo, da, z - mezzo), (x + mezzo, a, z + mezzo), pelle, p, decora=decora)
    pezzo('upper_arm', 'braccio', gomito + meta, cima + (cima - gomito - meta) % 1, taglio('down'))
    if mezzo < 2:     # quelle grosse toccano già il petto
        m.due('torso', 'spalla', (x + mezzo, cima - 2.5, z - 1), (x + mezzo + 1, cima - 0.5, z + 1), pelle, p)
    pezzo('forearm', 'giunto_gomito', gomito - meta, gomito + meta, taglio('up'))
    pezzo('forearm', 'avambraccio', polso + 1, gomito - meta)
    pezzo('hand', 'giunto_polso', polso - 1, polso + 1)


def piedi(m, p, x):
    """Grandi e scalzi, due dita con l'unghia."""
    m.due('foot', 'piede', (x, 0, -5), (x + 5, 2, 2), pelle, p)
    for i, dx in enumerate((0, 3)):
        m.due('foot', f'dito_{i + 1}', (x + dx, 0, -7), (x + dx + 2, 1, -5), pelle, p, decora=unghie)


def a_naso(p):
    """La pelle di un tono più chiara: naso e vertebre si staccano dal resto."""
    return [p[0], p[0], p[1], p[2]]


# ---- il Goblin ------------------------------------------------------------------------------------------------------

def goblin():
    """Basso, storto e svelto: la testa in avanti sotto la gobba, orecchie larghe, sciarpa rossa, una lama seghettata legata a un bastone."""
    m = Creatura('goblin', {
        'pelvis': (0, 11, 0), 'torso': (0, 13, 0), 'head': (0, 20.5, -3), 'upper_arm': (-7, 20, -0.5), 'forearm': (-7, 15, -0.5), 'hand': (-7, 9, -0.5),
        'thigh': (-3, 11, 0), 'shin': (-3, 6.5, 0), 'foot': (-3, 2, 0), 'ear': (-5, 25.5, -5), 'weapon': (7, 6, -0.5)},
        {'ear_l': 'head', 'ear_r': 'head', 'weapon': 'hand_r'})
    p = VERDE

    m.cubo('pelvis', 'bacino', (-5, 11, -3), (5, 13, 3), stoffa, BRACHE)
    m.cubo('pelvis', 'cinta', (-5.5, 12.5, -4.5), (5.5, 14.5, 3.5), corda, CORDA)
    m.cubo('pelvis', 'fibbia', (-1.5, 12, -5.5), (1.5, 15, -4.5), metallo, ROZZO, decora=segno((1, 1), colore=NERO))
    for lato, z, g in (('davanti', -5, 4), ('dietro', 3.5, -6)):
        m.cubo('pelvis', f'straccio_{lato}', (-2.5, 9, z), (2.5, 13, z + 1), stoffa, BRACHE, gira=(g, 0, 0), perno=(0, 13, z + 0.5))
        m.cubo('pelvis', f'straccio_{lato}_punta', (-1.5, 6, z), (0.5, 9, z + 1), stoffa, BRACHE, decora=sfilacciato, gira=(g, 0, 0), perno=(0, 13, z + 0.5))
    m.due('pelvis', 'straccio_fianco', (-6, 8.5, -2), (-5, 12.5, 1), stoffa, CUOIO, decora=sfilacciato, gira=(0, 0, -10), perno=(-5.5, 12.5, -0.5))

    m.cubo('torso', 'pancia', (-4, 13, -4), (4, 17, 3), pelle, p, decora=segno((3, 1), (4, 1), colore=p[3]))
    m.cubo('torso', 'petto', (-5, 16, -4.5), (5, 21, 2.5), cuoio, CUOIO, decora=aperto(p))
    m.cubo('torso', 'gobba', (-4, 18, 0.5), (4, 23, 5.5), pelle, p, gira=(-16, 0, 0), decora=segno((2, 2), (5, 3), (3, 1), lati=('south', 'up'), colore=p[3]))
    for i, (y, z) in enumerate(((22.5, 1.5), (20.5, 5), (18.5, 5))):
        m.cubo('torso', f'vertebra_{i + 1}', (-1, y, z), (1, y + 1, z + 1), pelle, a_naso(p), gira=(-16, 0, 0), perno=(0, 20.5, 3))
    # La corda a tracolla sulla gobba, e il fagotto.
    m.cubo('torso', 'tracolla', (-0.5, 15.5, 4.5), (0.5, 24.5, 6.5), corda, CORDA, gira=(-12, 0, 42), perno=(0, 20, 5))
    m.cubo('torso', 'fagotto', (1, 14, 2), (5, 18, 6), stoffa, BENDE, decora=rattoppo(0, 1, 3, 2, ROSSO), gira=(0, 0, 8))
    m.cubo('torso', 'sciarpa', (-6, 19, -5.5), (6, 22, 1.5), stoffa, ROSSO, decora=orlo)
    m.cubo('torso', 'sciarpa_petto', (-3.5, 17, -6), (3.5, 20, -5), stoffa, ROSSO)
    m.cubo('torso', 'sciarpa_punta', (-1.5, 15, -6), (1.5, 17, -5), stoffa, ROSSO, decora=sfilacciato)
    m.cubo('torso', 'sciarpa_nodo', (-4.5, 20.5, 1), (-1.5, 22.5, 4), stoffa, ROSSO)
    m.cubo('torso', 'sciarpa_coda_1', (-5.5, 13.5, 4), (-3.5, 21.5, 5), stoffa, ROSSO, decora=sfilacciato, gira=(-10, 0, -8), perno=(-4.5, 21.5, 3.5))
    m.cubo('torso', 'sciarpa_coda_2', (-4, 16.5, 3.5), (-2, 21.5, 4.5), stoffa, ROSSO, decora=sfilacciato, gira=(-16, 0, 10), perno=(-3, 21.5, 3.5))

    m.cubo('head', 'cranio', (-5, 21, -10.5), (5, 28, -1.5), pelle, p, decora=insieme(orbite((1, 7)), taglio_orecchie, segno((4, 2), (6, 5), lati=('south', 'up'), colore=p[3])))
    m.cubo('head', 'nuca', (-4, 22, -2), (4, 27, -1), pelle, p)
    m.cubo('head', 'muso', (-4, 19.5, -12), (4, 22.5, -4), pelle, p, decora=bocca((1, 3, 6)))
    m.cubo('head', 'naso', (-1, 21.5, -15), (1, 23.5, -10), pelle, a_naso(p), gira=(-24, 0, 0), perno=(0, 23.5, -10.5))
    m.cubo('head', 'narici', (-1.5, 21.5, -12.5), (1.5, 23.5, -10.5), pelle, p)
    m.due('head', 'ciglio', (-4.5, 25, -12), (-0.5, 26, -10), pelle, [p[1], p[2], p[2], p[3]], gira=(0, 0, -14))
    m.due('head', 'zanna', (-3.5, 21, -12.5), (-2.5, 23, -11.5), stoffa, OSSO)
    m.due('head', 'guancia', (-5.5, 20.5, -9), (-4.5, 22.5, -5), pelle, p)
    for i, (x, g) in enumerate(((-2, 18), (-0.5, 4), (1, -16))):
        m.cubo('head', f'ciuffo_{i + 1}', (x, 27.5, -5), (x + 1, 30.5, -4), stoffa, BRACHE, gira=(28, 0, g), perno=(x + 0.5, 27.5, -4.5))
    for x, lato in ((-4, 'l'), (2, 'r')):
        m.acceso('head', f'occhio_{lato}', (x, 23, -11), (x + 2, 25, -10), GIALLI)

    orecchie = {'gira': (0, 22, -20), 'perno': (-5, 25.5, -5)}
    m.due('ear', 'orecchio', (-9.5, 23, -6), (-4.5, 27, -4), pelle, p, decora=insieme(interno, taglio_orecchio), **orecchie)
    m.due('ear', 'orecchio_mezzo', (-12.5, 24, -6), (-9.5, 27, -4), pelle, p, decora=interno, **orecchie)
    m.due('ear', 'orecchio_punta', (-15.5, 25, -5.5), (-12.5, 27, -4.5), pelle, p, **orecchie)
    m.cubo('ear_l', 'anello', (-10, 21.5, -6.5), (-9, 23.5, -3.5), metallo, RAME, **orecchie)

    arti(m, p, 1.5)
    m.due('upper_arm', 'spallina', (-9, 19.5, -2.5), (-6, 21.5, 1.5), cuoio, CUOIO, decora=orlo)
    m.due('forearm', 'fasciatura', (-9, 10.5, -2.5), (-5, 12.5, 1.5), fasce, BENDE)
    m.due('hand', 'mano', (-9, 4, -2.5), (-5, 8, 1.5), pelle, p, decora=dita)
    m.due('hand', 'pollice', (-6.5, 5.5, -3.5), (-4.5, 7.5, -2.5), pelle, p)

    m.due('thigh', 'coscia', (-4.5, 8, -1.5), (-1.5, 12, 1.5), stoffa, BRACHE, decora=insieme(orlo, taglio('down')))
    m.due('shin', 'giunto_ginocchio', (-4.5, 5, -1.5), (-1.5, 8, 1.5), pelle, p, decora=taglio('up'))
    m.due('shin', 'stinco', (-4.5, 2, -1.5), (-1.5, 5, 1.5), pelle, p)
    m.due('shin', 'fasciatura_gamba', (-5, 2.5, -2), (-1, 4.5, 2), fasce, BENDE)
    piedi(m, p, -5.5)

    # Povera: una lama di sega spezzata, legata a un manico con lo spago. Il taglio è in basso: alzando il braccio va in avanti.
    m.cubo('weapon', 'manico', (6.5, 5.5, -4.5), (7.5, 6.5, 4.5), cuoio, MANICO)
    m.cubo('weapon', 'spago', (6, 5, -6), (8, 7, -4), corda, CORDA)
    m.cubo('weapon', 'spago_coda', (6, 5, 3), (8, 7, 4), corda, CORDA)
    m.cubo('weapon', 'lama', (6.5, 4.5, -12.5), (7.5, 7.5, -5.5), metallo, ROZZO)
    m.cubo('weapon', 'lama_punta', (6.5, 5.5, -15.5), (7.5, 7.5, -12.5), metallo, ROZZO)
    for i, z in enumerate((-12.5, -10.5, -8.5)):
        m.cubo('weapon', f'dente_{i + 1}', (6.5, 3.5, z), (7.5, 4.5, z + 1), metallo, FERRO)

    # I monconi vengono per ultimi: le texture degli altri pezzi restano quelle di prima.
    moncone(m, 'torso', 'moncone_spalla', (-6.5, 18.5, -1.5), (-5.5, 20.5, 0.5), ('esterno',), p, due=True)
    moncone(m, 'upper_arm', 'moncone_braccio', (-5.5, 18, -1), (-3.5, 20, 1), ('interno',), p, due=True)
    moncone(m, 'torso', 'moncone_collo', (-2, 19.5, -4), (2, 22.5, -2), ('up',), p)
    moncone(m, 'head', 'moncone_testa', (-1.5, 18.5, -3), (1.5, 21.5, -1), ('down',), p)

    m.animazioni, m.tagli = animazioni_goblin(m), tutti_i_tagli(orecchie=True)
    return m


# ---- il Veterano ------------------------------------------------------------------------------------------------------

def veterano():
    """Più grosso e dritto, la pelle spenta e segnata, un occhio e mezzo orecchio persi: elmo col pennacchio, spallaccio, piastra e gambale
    presi ai caduti, un mantello a brandelli e un'ascia vera."""
    m = Creatura('goblin_veteran', {
        'pelvis': (0, 13, 0), 'torso': (0, 15, 0), 'head': (0, 23.5, -2.5), 'upper_arm': (-8, 22.5, -0.5), 'forearm': (-8, 16.5, -0.5), 'hand': (-8, 10, -0.5),
        'thigh': (-3.5, 13, 0), 'shin': (-3.5, 7, 0), 'foot': (-3.5, 2, 0), 'ear': (-5, 27.5, -4.5), 'weapon': (8, 7, -0.5)},
        {'ear_l': 'head', 'ear_r': 'head', 'weapon': 'hand_r'})
    p = OLIVA

    m.cubo('pelvis', 'bacino', (-6, 13, -2.5), (6, 15, 2.5), stoffa, BRACHE)
    m.cubo('pelvis', 'cintura', (-6.5, 14.5, -4.5), (6.5, 16.5, 3.5), cuoio, CUOIO, decora=borchie)
    m.cubo('pelvis', 'fibbia', (-2, 14, -5.5), (2, 17, -4.5), metallo, FERRO, decora=segno((1, 1), (2, 1), colore=NERO))
    for lato, z, g in (('davanti', -5, 4), ('dietro', 3.5, -6)):
        m.cubo('pelvis', f'falda_{lato}', (-2.5, 9, z), (2.5, 15, z + 1), cuoio, CUOIO, decora=borchie, gira=(g, 0, 0), perno=(0, 15, z + 0.5))
    m.due('pelvis', 'scarsella', (-7.5, 10, -2.5), (-6.5, 15, 1.5), cuoio, CUOIO, decora=borchie, gira=(0, 0, -10), perno=(-6.5, 15, -0.5))
    m.cubo('pelvis', 'teschio', (3.5, 12, -6), (6.5, 15, -4), stoffa, OSSO, decora=segno((0, 1), (2, 1), (1, 2), colore=NERO), gira=(0, -20, 6))

    m.cubo('torso', 'pancia', (-5, 15, -4), (5, 19, 2), pelle, p, decora=segno((1, 2), (2, 2), (3, 1), (4, 1)))
    m.cubo('torso', 'petto', (-6, 18.5, -5), (6, 24.5, 3), cuoio, CUOIO, decora=aperto(p))
    m.cubo('torso', 'gobba', (-4, 21, 1), (4, 25, 5), pelle, p, gira=(-12, 0, 0))
    m.cubo('torso', 'piastra', (-4.5, 19, -6), (2.5, 24, -5), metallo, BRUNITO, decora=insieme(borchie, segno((5, 1), (4, 2), (4, 3), colore=CREPA)), gira=(0, 0, 5))
    m.cubo('torso', 'cinghia_piastra', (3, 18, -5.5), (5, 25, -4.5), cuoio, CUOIO, gira=(0, 0, -14))
    m.cubo('torso', 'collare', (-6.5, 23.5, -5.5), (6.5, 25.5, 2.5), corda, BRUNITO)
    # Di spalle: il mantello rosso a brandelli, di tre lunghezze, appeso storto.
    for i, (x, largo, alto, gx, gz) in enumerate(((-6.5, 4, 14, -13, -3), (-2.5, 4, 11, -11, 1), (1.5, 3, 8, -9, 5))):
        m.cubo('torso', f'mantello_{i + 1}', (x, 24.5 - alto, 4.5), (x + largo, 24.5, 5.5), stoffa, ROSSO,
               decora=insieme(sfilacciato, rattoppo(0, 4, 3, 3, CUOIO)) if i == 1 else sfilacciato, gira=(gx, 0, gz), perno=(0, 24.5, 4.5))
    m.cubo('torso', 'mantello_collo', (-6.5, 23, 2), (5.5, 25, 6), stoffa, ROSSO, gira=(-8, 0, 5))

    m.cubo('head', 'cranio', (-5, 23, -9.5), (5, 30, -0.5), pelle, p, decora=insieme(orbite((7,), (1,)), segno((2, 1), (1, 2), (2, 3), (1, 5), (0, 6))))
    m.cubo('head', 'muso', (-4.5, 22, -11), (4.5, 25, -3), pelle, p, decora=insieme(bocca((2, 4, 7)), segno((0, 0), (1, 2))))
    m.cubo('head', 'naso', (-1, 23.5, -13), (1, 25.5, -9), pelle, a_naso(p), gira=(-20, 0, 0), perno=(0, 25.5, -9.5))
    m.due('head', 'guancia', (-5.5, 24, -8), (-4.5, 26, -4), pelle, p)
    m.cubo('head', 'zanna_l', (-4, 23.5, -11.5), (-3, 26.5, -10.5), stoffa, OSSO)
    m.cubo('head', 'zanna_r', (2.5, 23.5, -11.5), (3.5, 24.5, -10.5), stoffa, OSSO)
    m.cubo('head', 'elmo', (-5.5, 28, -10), (5.5, 31, 0), metallo, BRUNITO, decora=insieme(
        segno((7, 0), (7, 1), (8, 1), (6, 2), colore=CREPA), segno((2, 0), (3, 1), (2, 2), lati=('south',), colore=CREPA)))
    m.cubo('head', 'elmo_cima', (-4.5, 31, -9), (4.5, 32, -1), metallo, BRUNITO)
    m.cubo('head', 'elmo_nuca', (-5.5, 24, -1), (5.5, 28, 1), metallo, BRUNITO, decora=borchie)
    m.cubo('head', 'elmo_tesa', (-6, 27.5, -11), (6, 28.5, -9), metallo, FERRO, gira=(0, 0, -3))
    m.cubo('head', 'elmo_naso', (-0.5, 25.5, -11), (0.5, 28.5, -10), metallo, FERRO)
    # Il pennacchio rosso: di un altro, un tempo.
    for i, (z, alto) in enumerate(((-9.5, 3), (-6.5, 4), (-3.5, 3))):
        m.cubo('head', f'pennacchio_{i + 1}', (-1, 31.5, z), (1, 31.5 + alto, z + 3), stoffa, ROSSO)
    m.cubo('head', 'pennacchio_coda', (-1, 26, 0.5), (1, 33, 2.5), stoffa, ROSSO, decora=sfilacciato, gira=(-14, 0, 0), perno=(0, 33, 0.5))
    m.acceso('head', 'occhio_l', (-4, 25, -10), (-2, 27, -9), BRACE)

    orecchie = {'gira': (0, 26, -8), 'perno': (-5, 27.5, -4.5)}
    m.due('ear', 'orecchio', (-9.5, 24, -5.5), (-4.5, 28, -3.5), pelle, p, decora=interno, **orecchie)
    m.cubo('ear_l', 'orecchio_mezzo_l', (-12.5, 25, -5.5), (-9.5, 28, -3.5), pelle, p, decora=interno, **orecchie)
    m.cubo('ear_l', 'orecchio_punta_l', (-15.5, 26, -5), (-12.5, 28, -4), pelle, p, **orecchie)
    for i, x in enumerate((-12, -10)):
        m.cubo('ear_l', f'anello_{i + 1}', (x, 23.5 - i * 0.5, -6), (x + 1, 25.5 - i * 0.5, -3), metallo, RAME, **orecchie)
    # Il destro è mozzo: resta il bordo strappato.
    m.cubo('ear_r', 'orecchio_strappo', (9.5, 26, -5), (10.5, 28, -4), pelle, [CICATRICE, CICATRICE, p[2], p[3]], gira=(0, -26, 8), perno=(5, 27.5, -4.5))

    arti(m, p, 2)
    m.cubo('upper_arm_l', 'spallaccio', (-11.5, 23, -4), (-4.5, 26, 3), metallo, BRUNITO, decora=borchie, gira=(0, 0, 10), perno=(-8, 23, -0.5))
    m.cubo('upper_arm_l', 'spallaccio_lama', (-11, 20.5, -3.5), (-5, 23.5, 2.5), metallo, [*FERRO[1:], FERRO[3]], decora=borchie, gira=(0, 0, 10), perno=(-8, 23, -0.5))
    for i, z in enumerate((-2.5, 0.5)):
        m.cubo('upper_arm_l', f'spuntone_{i + 1}', (-10, 25.5, z), (-9, 28.5, z + 1), stoffa, OSSO, gira=(0, 0, 24), perno=(-9.5, 25.5, z + 0.5))
    m.cubo('upper_arm_r', 'bracciale_cuoio', (5.5, 20, -3), (10.5, 22, 2), cuoio, CUOIO, decora=borchie)
    m.cubo('forearm_l', 'fasciatura_l', (-10.5, 11.5, -3), (-5.5, 13.5, 2), fasce, BENDE)
    m.cubo('forearm_r', 'bracciale_ferro', (5.5, 11.5, -3), (10.5, 13.5, 2), metallo, BRUNITO, decora=borchie)
    m.due('hand', 'mano', (-10.5, 5, -3), (-5.5, 9, 2), pelle, p, decora=dita)
    m.due('hand', 'pollice', (-7.5, 6.5, -4), (-5.5, 8.5, -3), pelle, p)

    m.due('thigh', 'coscia', (-5.5, 9, -2), (-1.5, 14, 2), stoffa, BRACHE, decora=insieme(orlo, taglio('down')))
    m.due('shin', 'giunto_ginocchio', (-5.5, 5, -2), (-1.5, 9, 2), pelle, p, decora=taglio('up'))
    m.due('shin', 'stinco', (-5.5, 2, -2), (-1.5, 5, 2), pelle, p)
    m.cubo('shin_l', 'gambale', (-6, 2.5, -3.5), (-1, 6.5, 2.5), metallo, BRUNITO, decora=borchie)
    m.cubo('shin_l', 'ginocchiera', (-5, 5.5, -4.5), (-2, 8.5, -3.5), metallo, FERRO)
    m.cubo('shin_r', 'fasciatura_gamba', (1, 2.5, -2.5), (6, 4.5, 2.5), fasce, BENDE)
    piedi(m, p, -6)

    # Un'ascia da guerra vera, presa a un soldato: il filo è in basso, dietro ha la penna.
    m.cubo('weapon', 'manico', (7.5, 6.5, -14.5), (8.5, 7.5, 5.5), cuoio, MANICO)
    m.cubo('weapon', 'pomo', (7, 6, 4), (9, 8, 6), metallo, FERRO)
    m.cubo('weapon', 'collo_ascia', (7, 5.5, -13.5), (9, 8.5, -9.5), metallo, BRUNITO)
    m.cubo('weapon', 'lama', (7.5, 2.5, -14), (8.5, 5.5, -9), metallo, FERRO)
    m.cubo('weapon', 'taglio', (7.5, 1.5, -15.5), (8.5, 2.5, -7.5), stoffa, [FERRO[0]] * 4)
    m.cubo('weapon', 'penna', (7.5, 8.5, -12.5), (8.5, 11.5, -10.5), metallo, FERRO)

    moncone(m, 'torso', 'moncone_spalla', (-7, 21.5, -1.5), (-5, 23.5, 0.5), ('esterno',), p, due=True)
    moncone(m, 'upper_arm', 'moncone_braccio', (-6.5, 20.5, -2), (-3.5, 22.5, 0), ('interno',), p, due=True)
    moncone(m, 'torso', 'moncone_collo', (-2, 22, -4.5), (2, 26, -1.5), ('up',), p)
    moncone(m, 'head', 'moncone_testa', (-1.5, 21, -3), (1.5, 24, 0), ('down',), p)

    m.animazioni, m.tagli = animazioni_veterano(m), tutti_i_tagli(orecchie=False)
    return m


# ---- animazioni: le pose ------------------------------------------------------------------------------------------------

def con(base, **altro):
    return {**base, **altro}


# Bacino: x, y, z dal riposo e tre gradi. Il davanti è −Z: −x nei gradi piega in avanti, +y gira a sinistra, +x alza braccio e gomito.
# Piede: x dal riposo, quanto è alta la suola, z dal riposo, e quanto gira in x (meno di zero: sulla punta) e in y.
FERMO_G = {
    'bacino': (0, -1.4, 0, -12, 0, 0), 'busto': (-8, 0, 0), 'testa': (21, 0, 0),
    'braccio_l': (24, 0, -14), 'gomito_l': (38, 0, 0), 'mano_l': (0, 0, 0), 'braccio_r': (26, 0, 14), 'gomito_r': (46, 0, 0), 'mano_r': (-6, 0, 0),
    'piede_l': (-0.8, 0, -1.4, 0, 14), 'piede_r': (0.8, 0, 1.4, 0, -14), 'orecchio_l': (0, 0, 0), 'orecchio_r': (0, 0, 0)}

FERMO_V = {
    'bacino': (0, -1.5, 0, -5, -16, 0), 'busto': (-6, -6, 0), 'testa': (10, 22, 0),
    'braccio_l': (34, 0, -16), 'gomito_l': (56, 0, 0), 'mano_l': (0, 0, 0), 'braccio_r': (14, -33, 5), 'gomito_r': (82, 0, 0), 'mano_r': (8, 0, 0),
    'piede_l': (-1.0, 0, -3.2, 0, 6), 'piede_r': (1.4, 0, 2.8, 0, -34), 'orecchio_l': (0, 0, 0), 'orecchio_r': (0, 0, 0)}


def scossa(fase, quando, lunga=0.09):
    """Un colpetto breve dentro un ciclo: 0, 1, 0."""
    d = abs((fase - quando + 0.5) % 1 - 0.5) / lunga
    return (1 - d) ** 2 * (1 + 2 * d) if d < 1 else 0.0


def fermo(m, base, campioni, respiro, sguardo):
    """Respira, si guarda attorno, e le orecchie scattano una per volta."""
    def posa(i):
        f = i / campioni
        giu, lento = 0.5 - 0.5 * math.cos(math.tau * f), math.sin(math.tau * f)
        c = {k: list(v) for k, v in base.items()}
        c['bacino'][1] -= respiro * giu
        c['busto'][0] -= 2 * giu
        c['testa'][0] += 1.5 * giu
        c['testa'][1] += sguardo * lento
        for lato, v in (('l', -1), ('r', 1)):
            c[f'braccio_{lato}'][2] += 2.5 * giu * v
            c[f'gomito_{lato}'][0] += 4 * giu
        c['orecchio_l'] = (0, 0, 12 * scossa(f, 0.36) - 3 * giu)
        c['orecchio_r'] = (0, 0, -12 * scossa(f, 0.72) + 3 * giu)
        return m.ossa({k: tuple(v) for k, v in c.items()})
    return [posa(i) for i in range(campioni + 1)]


def cammina(m, campioni, passo, larghi, posa):
    """`posa(onda, su)`: i comandi senza i piedi; onda vale 1 quando il piede sinistro arriva a terra, su due volte per ciclo, a metà appoggio."""
    fuori = []
    for i in range(campioni + 1):
        f = i / campioni
        c = posa(math.cos(math.tau * f), math.cos(2 * math.tau * (f - passo.appoggio / 2)))
        for lato, fase, x in (('l', f, -larghi), ('r', f + 0.5, larghi)):
            y, z, g = passo.piede(fase)
            c[f'piede_{lato}'] = x, y, z, g, 0
        while True:
            try:
                fuori.append(m.ossa(c))
                break
            except GambaImpossibile as e:
                # Sotto l'anca il piede in aria passa radente e più piatto: il ginocchio non si chiude di più.
                lato = str(e).split('gamba ')[1][0]
                x, y, z, g, _ = c[f'piede_{lato}']
                if not e.corta or (y < 0.15 and abs(g) < 1):
                    raise
                c[f'piede_{lato}'] = x, max(0.1, y - 0.05), z, g * 0.93, 0
    return fuori


# ---- animazioni: il Goblin --------------------------------------------------------------------------------------------------

def animazioni_goblin(m):
    b = FERMO_G
    passo = Passo(27.0, 0.42, -4.0, -30.0, 1.3)

    def saltella(onda, su):
        return {'bacino': (0, -1.45 - 0.3 * su, 0, -20, -8 * onda, 0), 'busto': (-9, -7 * onda, 3 * onda), 'testa': (25, 11 * onda, 0),
                'braccio_l': (30 - 34 * onda, 0, -16), 'gomito_l': (52 - 12 * onda, 0, 0), 'mano_l': (0, 0, 0),
                'braccio_r': (30 + 26 * onda, 0, 20), 'gomito_r': (50 + 8 * onda, 0, 0), 'mano_r': (-4, 0, 0),
                'orecchio_l': (0, 10, 7 * su), 'orecchio_r': (0, -10, -7 * su)}

    # L'attacco. Mezzo secondo raccolto, con la lama alta dietro la testa; poi salta avanti e cala.
    carica = con(b, bacino=(0.6, -1.9, 2.0, 2, -24, 0), busto=(7, -11, 0), testa=(-4, 28, 0), braccio_r=(78, -30, 0), gomito_r=(44, 0, 0), mano_r=(-10, 0, 0),
                 braccio_l=(58, 0, -10), gomito_l=(24, 0, 0), piede_r=(1.2, 0, 3.4, 0, -20), orecchio_l=(0, 24, 14), orecchio_r=(0, -24, -14))
    tiene = con(carica, bacino=(0.6, -2.0, 2.6, 4, -28, 0), busto=(8, -12, 0), testa=(-6, 28, 0), gomito_r=(52, 0, 0), mano_r=(-6, 0, 0))
    colpo = con(b, bacino=(-0.4, -1.3, -4.6, -22, 16, 0), busto=(-10, 10, 0), testa=(24, -16, 0), braccio_r=(66, 0, -8), gomito_r=(12, 0, 0), mano_r=(-16, 0, 0),
                braccio_l=(-22, 0, -30), gomito_l=(44, 0, 0), piede_l=(-0.8, 0, -0.4, -12, 14), piede_r=(0.8, 0, -8.6, 0, -4),
                orecchio_l=(0, 30, 4), orecchio_r=(0, -30, -4))
    fondo = con(colpo, bacino=(-0.5, -2.2, -5.0, -27, 20, 0), busto=(-10, 10, 0), testa=(26, -14, 0), braccio_r=(59, 0, -12), gomito_r=(10, 0, 0), mano_r=(-14, 0, 0),
                orecchio_l=(0, 6, -10), orecchio_r=(0, -6, 10))
    attacca = m.film([(0, '', b), (8, 'arriva', carica), (14, 'dolce', tiene), (17, 'parte', colpo), (19, 'arriva', fondo), (22, 'dolce', con(fondo, braccio_r=(57, 0, -12))), (30, 'dolce', b)])

    # Muore: il colpo lo alza sui talloni, cade di schiena con le gambe all'aria, e la lama gli scappa di mano.
    colpito = con(b, bacino=(0, -1.6, 1.2, 10, 6, 0), busto=(10, 4, 0), testa=(-20, 0, 0), spalla_l=(1, 0, 0), spalla_r=(-1, 0, 0), braccio_l=(64, 0, -34), gomito_l=(30, 0, 0), braccio_r=(60, 0, 34), gomito_r=(30, 0, 0),
                  orecchio_l=(0, -30, 20), orecchio_r=(0, 30, -20))
    cade = con(colpito, bacino=(0, 0, 5, 46, 8, 0), gamba_l=(34, 0, -6, -50, 0, 0, 8, 0, 0), gamba_r=(18, 0, 8, -38, 0, 0, 10, 0, 0), a_terra=(0.0,), busto=(6, 2, 0), testa=(16, 0, 0),
                spalla_l=(1.5, 0, 0), spalla_r=(-1.5, 0, 0), braccio_r=(60, 0, 30))
    del cade['piede_l'], cade['piede_r']
    # Da steso la testa, che sta in avanti, scivola giù verso terra: il collo è sotto la sciarpa. Le spalle si afflosciano dentro il petto.
    tonfo = con(cade, collo=(0, 0.5, 2.5), bacino=(0, 0, 9, 78, 8, 2), gamba_l=(66, 0, -10, -44, 0, 0, 20, 0, 0), gamba_r=(52, 0, 14, -30, 0, 0, 20, 0, 0), busto=(6, 2, 0), testa=(22, 4, 0),
                spalla_l=(1.1, 0, 0), spalla_r=(-1.1, 0, 0), braccio_l=(50, 0, -38), gomito_l=(16, 0, 0), braccio_r=(40, -20, 40), gomito_r=(12, 0, 0), orecchio_l=(0, -40, 10), orecchio_r=(0, 40, -10))
    rimbalzo = con(tonfo, a_terra=(0.8,), collo=(0, 0.8, 4), spalla_l=(1.5, 0, 0), spalla_r=(-1.5, 0, 0), gamba_l=(44, -4, -14, -44, 0, 0, 0, 5, 0), gamba_r=(24, 4, 15, -16, 0, 0, 0, -6, 0), braccio_l=(14, 8, -42), braccio_r=(6, -24, 42))
    # Ogni pezzo è per terra: gli angoli vengono da una ricerca sulle quote, e `steso` in creature.py li ricontrolla. Chi cambia un cubo li rifà.
    steso = con(tonfo, collo=(0, 0.5, 6.2), bacino=(0, 0, 9.4, 80, 8, 3), busto=(3, 4, 0), testa=(20, 14, 6), spalla_l=(1.5, 0, 0), spalla_r=(-1.5, 0, 0), gamba_l=(5.2, -11, -19.7, -46.5, 0, 0, -30.7, 13.8, 0),
                gamba_r=(-15.7, 10.1, 14.8, -2, 0, 0, -21.9, -17.4, 0), braccio_l=(-32.3, 18.8, -50.5), gomito_l=(29.7, 0, 0), mano_l=(6, 0, 0.3),
                braccio_r=(-35, -29.6, 40.6), gomito_r=(14.8, 0, 0), mano_r=(2, 0, 1.1), orecchio_l=(9.3, -35.7, 0), orecchio_r=(5, -40, -15))
    muore = m.film([(0, '', b), (4, 'arriva', colpito), (12, 'parte', cade), (18, 'parte', tonfo), (22, 'arriva', rimbalzo), (28, 'parte', steso), (36, 'dolce', steso)])
    lascia(m, muore, 10, 25, (17.0, -2.0))
    return [('idle', fermo(m, b, 48, 0.45, 7), 'loop'), ('walk', cammina(m, 18, passo, 0.3, saltella), 'loop'), ('attack', attacca, 'once'), ('death', muore, 'hold')]


# ---- animazioni: il Veterano --------------------------------------------------------------------------------------------------

def animazioni_veterano(m):
    b = FERMO_V
    passo = Passo(24.0, 0.56, -5.6, -26.0, 1.6)

    def marcia(onda, su):
        return {'bacino': (0, -1.5 + 0.3 * su, 0, -8, -7 * onda, 3 * onda), 'busto': (-5, 5 * onda, -3 * onda), 'testa': (11, 2 * onda, 0),
                'braccio_l': (18 - 26 * onda, 0, -16), 'gomito_l': (40 - 8 * onda, 0, 0), 'mano_l': (0, 0, 0),
                'braccio_r': (14 + 5 * onda, -22, 8), 'gomito_r': (82, 0, 0), 'mano_r': (8, 0, 0), 'orecchio_l': (0, 4, 4 * su), 'orecchio_r': (0, -4, -4 * su)}

    # L'attacco. Passo indietro, l'ascia sale lenta sopra la spalla e ci resta; poi cala in diagonale e si pianta a terra.
    sale = con(b, bacino=(1.0, -1.6, 1.6, 2, -34, 0), busto=(6, -10, 0), testa=(0, 28, 0), braccio_r=(56, -24, 0), gomito_r=(70, 0, 0), mano_r=(0, 0, 0),
               braccio_l=(64, 20, 0), gomito_l=(30, 0, 0), orecchio_l=(0, 14, 8), orecchio_r=(0, -14, -8))
    alto = con(sale, bacino=(1.4, -1.2, 2.4, 7, -40, 0), busto=(9, -11, 0), testa=(-4, 28, 0), braccio_r=(80, -32, 0), gomito_r=(56, 0, 0), mano_r=(-8, 0, 0))
    tiene = con(alto, bacino=(1.4, -1.6, 2.7, 9, -43, 0), gomito_r=(62, 0, 0), mano_r=(-2, 0, 0))
    colpo = con(b, bacino=(-0.4, -2.6, -4.4, -24, 20, 0), busto=(-10, 10, 0), testa=(22, -18, 0), braccio_r=(72, 0, -14), gomito_r=(14, 0, 0), mano_r=(-18, 0, 0),
                braccio_l=(-24, 0, -28), gomito_l=(50, 0, 0), piede_l=(-1.2, 0, -7.8, 0, 4), piede_r=(1.4, 0, 1.0, -24, -20), orecchio_l=(0, 26, 4), orecchio_r=(0, -26, -4))
    fondo = con(colpo, bacino=(-0.5, -2.7, -4.8, -28, 24, 0), busto=(-10, 9, 0), testa=(25, -15, 0), braccio_r=(61, 0, -5), gomito_r=(12, 0, 0), mano_r=(-22, 0, 0))
    tira = con(fondo, bacino=(-0.3, -2.4, -4.0, -24, 20, 0), braccio_r=(54, 0, -6), gomito_r=(24, 0, 0), mano_r=(-28, 0, 0), braccio_l=(10, 0, -24))
    attacca = m.film([(0, '', b), (9, 'dolce', sale), (16, 'arriva', alto), (22, 'dolce', tiene), (25, 'parte', colpo), (27, 'arriva', fondo), (32, 'dritta', fondo), (36, 'dolce', tira), (45, 'dolce', b)])

    # Muore: regge il colpo, cede sulle ginocchia, resta su un istante, e crolla in avanti, lungo disteso.
    colpito = con(b, bacino=(0.4, -1.8, 1.4, 6, -10, 0), busto=(9, -4, 0), testa=(-10, 16, 8), braccio_l=(50, 16, -14), gomito_l=(50, 0, 0), braccio_r=(26, 0, 26), gomito_r=(50, 0, 0),
                  orecchio_l=(0, -16, 12), orecchio_r=(0, 16, -12))
    ginocchia = con(colpito, bacino=(0, 0, 1.0, -8, -6, 0), a_terra=(0.0,), gamba_l=(8, 0, -6, -82, 0, 0, -30, 0, 0), gamba_r=(8, 0, 6, -82, 0, 0, -30, 0, 0), busto=(-10, 0, 0), testa=(-14, 6, 0),
                    braccio_l=(30, 0, -14), gomito_l=(26, 0, 0), braccio_r=(26, 0, 14), gomito_r=(24, 0, 0), mano_r=(0, 0, 0), orecchio_l=(0, 8, -20), orecchio_r=(0, -8, 20))
    del ginocchia['piede_l'], ginocchia['piede_r']
    vacilla = con(ginocchia, bacino=(0, 0, 1.0, -2, -6, 10), busto=(-6, 0, 8), testa=(-8, 4, 8))
    # Cade attorno alle ginocchia: il bacino va avanti, gli stinchi restano dove sono.
    steso = con(vacilla, collo=(0, 2, 5.9), bacino=(0, 0, -5, -94, -6, -4), busto=(3, 4, 0), testa=(12, 16, 6), gamba_l=(37, 40, -9.1, -19.9, 0, 0, -63.9, 0.3, 0),
                gamba_r=(53.2, 36.6, 20.4, -63, 0, 0, -42.3, -0.1, 0), spalla_l=(1.5, 0, 0), braccio_l=(1.1, -42.7, -42), gomito_l=(34.2, 0, 0), mano_l=(-0.2, 0, 1.3),
                spalla_r=(-1.5, 0, 0), braccio_r=(1, 45.1, 36), gomito_r=(9.9, 0, 0), mano_r=(1.4, 0, -14.2), orecchio_l=(8, -62, 20), orecchio_r=(5, 40, 0))
    tonfo = con(steso, collo=(0, 1, 3.5), busto=(8, 3, 0), testa=(20, 10, 4), braccio_l=(-20, -20, -38), braccio_r=(-24, 30, 40), gomito_l=(20, 0, 0), gomito_r=(8, 0, 0))
    rimbalzo = con(tonfo, a_terra=(0.5,), collo=(0, 1.5, 4.5), testa=(16, 13, 5), braccio_l=(-10, -30, -44), braccio_r=(-12, 38, 38))
    muore = m.film([(0, '', b), (5, 'arriva', colpito), (14, 'parte', ginocchia), (22, 'dolce', vacilla), (31, 'parte', tonfo), (34, 'arriva', rimbalzo), (39, 'parte', steso), (48, 'dolce', steso)])
    lascia(m, muore, 21, 31, (24.0, 0.0))
    return [('idle', fermo(m, b, 60, 0.4, 4), 'loop'), ('walk', cammina(m, 24, passo, -0.4, marcia), 'loop'), ('attack', attacca, 'once'), ('death', muore, 'hold')]


def lascia(m, pose, via, terra, dove):
    """L'arma scappa di mano al campione `via` e cade di piatto al campione `terra`, col pivot sopra `dove` (x, z). Da lì non si muove più,
    anche se la mano sì. Il giro che la mette di piatto è quello più vicino alla mano: un osso non gira più di 90°."""
    nel_mondo = [m.mondo(p) for p in pose]
    partenza_p = nel_mondo[via]['weapon'][1]
    piatti = [per(matrice((0, y, 0)), matrice((0, 0, z))) for y in range(0, 360, 5) for z in (90, -90)]
    mani = [nel_mondo[i]['hand_r'][0] for i in range(terra, len(pose))]
    piatto = min(piatti, key=lambda w: max(angolo(gradi(per(inversa(r), w))) for r in mani))
    suoi = [meno(v, m.perni['weapon']) for _, _, otto in m.vertici({}, lambda o: o == 'weapon') for v in otto]
    quota = -min(gira(piatto, v)[1] for v in suoi)
    arrivo = (dove[0], quota, dove[1])
    posata = per(inversa(nel_mondo[terra]['hand_r'][0]), piatto)
    for i in range(via + 1, len(pose)):
        t = min(1.0, (i - via) / (terra - via))
        rm, pm = nel_mondo[i]['hand_r']
        giro = parte(posata, t) if t < 1 else per(inversa(rm), piatto)     # dalla presa, un po' per volta
        x, _, z = (a + (b - a) * t for a, b in zip(partenza_p, arrivo))
        y = partenza_p[1] + (arrivo[1] - partenza_p[1]) * t * t + 3.5 * math.sin(math.pi * t)
        # Girando, una punta può toccare prima del resto: allora striscia, e non affonda.
        w = per(rm, giro)
        p = x, max(y, -min(gira(w, v)[1] for v in suoi)), z
        pose[i]['weapon'] = {'rotation': vicini(gradi(giro), pose[i - 1]['weapon']['rotation']), 'position': meno(gira(inversa(rm), meno(p, pm)), meno(m.perni['weapon'], m.perni['hand_r']))}


# ---- le misure ------------------------------------------------------------------------------------------------------------------

# Il campione del colpo: quando la lama arriva davanti.
COLPO = {'goblin': 17, 'goblin_veteran': 25}


def controlla(m):
    guai, metri, colpo = misure(m), 0.75 / 16, COLPO[m.nome]
    film = {n: p for n, p, _ in m.animazioni}
    for nome in ('attack', 'death'):
        for quando, posa in (('comincia', film[nome][0]), ('finisce', film['attack'][-1])):
            if max(math.dist(posa[o].get('rotation', (0, 0, 0)), film['idle'][0][o].get('rotation', (0, 0, 0))) for o in m.padri) > 0.01:
                guai.append(f'{nome}: non {quando} nella posa di idle')
    for i in sorted({*range(0, len(film['attack']), 4), colpo, colpo + 2}):
        punte = [v for _, n, otto in m.vertici(film['attack'][i], lambda o: o == 'weapon') if n in ('lama_punta', 'taglio') for v in otto]
        x, y, z = zip(*punte)
        print(f'     attack {i} ({i / FPS:.2f} s): lama alta {min(y) * metri:.2f}…{max(y) * metri:.2f}, avanti {-min(z) * metri:.2f}, di lato {sum(x) / len(x) * metri:.2f} m' + ('   <- colpo' if i == colpo else ''))
    for lato in 'lr':
        print(f'     walk, suola {lato}:', *(f'{m.basso(p, lambda o: o == "foot_" + lato):.1f}' for p in film['walk']))
    return guai


def tavolozza():
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = json.load(f)['colors']
    ci_sono = {v['color'] for v in voci}
    for nome, colori in NUOVI.items():
        voci += [{'color': c, 'name': f'{nome} {i + 1}'} for i, c in enumerate(colori) if c not in ci_sono]
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


GOBLIN = (goblin, veterano)

if __name__ == '__main__':
    leggi = argparse.ArgumentParser(description='Disegna il Goblin e il Goblin Veterano.')
    leggi.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    solo_misure, guai = leggi.parse_args().misure, []
    for fai in GOBLIN:
        modello = fai()
        if solo_misure:
            guai += [f'{modello.nome}, {g}' for g in controlla(modello)]
        else:
            modello.scrivi()
            print(modello.nome, 'scritto')
    if not solo_misure:
        tavolozza()
    print(*guai, sep='\n')
    sys.exit(bool(guai))
