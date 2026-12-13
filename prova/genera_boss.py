"""Disegna le due proposte di boss (SNZ-5): la figura e due pose, fermo e «sta per colpire».

Il capo dei goblin: stessa pelle a macchie, occhi accesi e roba rubata del goblin approvato, altra sagoma. Le 15 ossa di base.bbmodel, e in più
`ear_l`, `ear_r`, `weapon` e, nel secondo, `crown` e `cloak`. Guardano −Z, la sinistra è −X.

  - boss_a, il Campanaro: massiccio e lento. Porta la campana della città appesa a una trave, e una mezza botte sulla spalla.
      Rintocco: alza la campana sopra la testa, con la bocca in avanti, e la cala a terra.
      Carica della botte: abbassa la testa dietro la spalla sinistra, raschia il piede, e parte dritto.
  - boss_b, il Re dei Lumi: lungo, curvo e teatrale. Una corona di candele accese, un mantello di tende e un lampione per scettro.
      Falciata: porta il lampione dietro di sé, indica chi sta per colpire, e spazza in largo.
      Editto: pianta il lampione, apre la mano sinistra in alto e le candele divampano; poi cade il fuoco, o arrivano i goblin.

La persona ha scelto il Re dei Lumi: prova/genera_re.py ne prende la figura, la anima e la scrive in gioco/. Il Campanaro resta qui, fuori dal gioco: una
proposta pronta da completare per un altro dungeon; i suoi colori non sono in tavolozza.json.

    python prova/genera_boss.py CARTELLA     scrive boss_a, boss_b e boss_confronto, coi PNG
    python prova/genera_boss.py --misure     controlla e stampa le misure, senza scrivere
"""
import argparse
import base64
import copy
import json
import math
import os
import shutil
import sys
import uuid

import compenetrati
from creature import CARTELLA, ZERO, Creatura, angolo, gira, gradi, inversa, matrice, meno, metallo, misure, parte, pelle, per, vicini
from foglio_vestiti import Modello
from genera_ambienti import T
from genera_goblin import BENDE, BRACHE, BRUNITO, CREPA, CUOIO, FERRO, GIALLI, INTORNO, MANICO, NERO, OSSO, ROSSO, a_naso, bocca, borchie, con, interno, rattoppo, rgb, segno, sfilacciato, toni, unghie
from genera_mercanti import con_mano
from genera_vestiti import cuoio, fasce, insieme, orlo, pieghe, stoffa

NUOVI = {'goblin, pelle del campanaro': ('#7d9a55', '#648044', '#4f6837', '#394d2a'), 'goblin, pelle del re': ('#a8b272', '#8f9a5c', '#747f49', '#586238')}
MUSCO, PALLIDA = (rgb(*c) for c in NUOVI.values())

BRONZO = [T['oro'][1], T['oro'][0], T['rame'][1], T['rame'][0]]
BUIO = [T['soffitto'][2], T['soffitto'][1], T['soffitto'][0], T['soffitto'][0]]
DOGHE = toni('legno', 2, 1, 0, 0)
CATENA = [T['ferro chiaro'][0], T['ferro'][2], T['ferro'][1], T['ferro'][0]]
VELLUTO = [T['tappeto'][2], T['tappeto'][1], T['tappeto'][0], T['fiori rossi'][0]]
BLU = [T['tappeto blu'][2], T['tappeto blu'][1], T['tappeto blu'][0], T['tappeto blu'][0]]
PELO = toni('pelliccia', 3, 2, 1, 0)
ORO = [T['oro'][2], T['oro'][1], T['oro'][0], T['oro'][0]]
GALLONE = [T['ricamo'][1], T['ricamo'][0]]
CERA = [T['fiori bianchi'][3], T['cera'][1], T['cera'][0], T['cera'][0]]
GHISA = [T['ferro'][2], T['ferro'][1], T['ferro'][0], T['ferro'][0]]
CAMICIA = toni('lino', 1, 0, 0, 0)
FIAMMA = [T['fiamma'][3], T['fiamma'][2], T['fiamma'][0]]
VETRO = [T['vetro acceso'][2], T['vetro acceso'][1], T['vetro acceso'][0]]
TENDA = toni('tenda verde', 2, 1, 0, 0)


# ---- superfici e decorazioni -----------------------------------------------------------------------------------------

def doghe(w, h, r, c):
    """Assi in piedi, di due o tre texel, con la fessura in ombra."""
    t = stoffa(w, h, r, [c[1]] * 4)
    x = 0
    while x < w:
        largo = r.choice((2, 3, 3))
        t.rett(x, 0, largo, h, c[r.choice((0, 1, 1))])
        t.rett(x + largo - 1, 0, 1, h, c[2])
        x += largo
    return t


def fuso(w, h, r, c):
    """Bronzo: un riflesso in piedi a un terzo, e macchie larghe."""
    t = stoffa(w, h, r, [c[1]] * 4)
    for _ in range(max(1, w * h // 12)):
        t.rett(r.randint(-1, w - 1), r.randint(-1, h - 1), r.randint(2, 3), r.randint(1, 2), c[2])
    t.rett(w // 3, 0, max(1, w // 8), h, c[0])
    t.rett(0, h - 1, w, 1, c[2])
    return t


def pelo(w, h, r, c):
    t = stoffa(w, h, r, [c[1]] * 4)
    for x in range(w):
        t.rett(x, r.randint(0, 2), 1, 2, c[0])
        t.rett(x, h - 1 - r.randint(0, 1), 1, 2, c[2])
    return t


def bordo(colori, alto=2):
    """Un gallone in fondo al telo."""
    def decora(lato, t, c):
        if lato in INTORNO and t.h > alto + 2:
            t.rett(0, t.h - alto - 1, t.w, alto, colori[1])
            for x in range(0, t.w, 3):
                t.punto(x, t.h - alto - 1, colori[0])
    return decora


def bottoni(lato, t, c):
    if lato == 'north':
        t.rett(t.w // 2, 0, 1, t.h, c[2])
        for y in range(1, t.h, 3):
            t.punto(t.w // 2 - 1, y, ORO[0])


def orbita(*quali):
    """L'ombra attorno agli occhi: (x, y, larga, alta)."""
    def decora(lato, t, c):
        if lato == 'north':
            for v in quali:
                t.rett(*v, c[3])
    return decora


def giro_chiaro(y, colori):
    def decora(lato, t, c):
        if lato in INTORNO:
            t.rett(0, y, t.w, 1, colori[1])
            t.punto(t.w // 3, y, colori[0])
    return decora


def nocche(lato, t, c):
    if lato in INTORNO:
        t.rett(0, t.h - 1, t.w, 1, c[3])
        t.rett(0, 1, t.w, 1, c[0])


def colature(lato, t, c):
    if lato in INTORNO:
        for x in range(0, t.w, 2):
            t.rett(x, 0, 1, 2 + x % 3, c[0])


def artiglio(lato, t, c):
    if lato in INTORNO or lato == 'down':
        t.rett(0, t.h - 2, t.w, 2, OSSO[1])


def arto(m, p, mezzo, sotto, gomito, spalla, polso):
    """Un braccio: il pezzo di sopra e il giunto a filo, l'avambraccio che li avvolge, il giunto del polso."""
    (x, _, z), g, h = m.perni['upper_arm_l'], m.perni['forearm_l'][1], m.perni['hand_l'][1]
    for osso, nome, largo, da, a in (('upper_arm', 'braccio', mezzo, g + gomito, spalla), ('forearm', 'giunto_gomito', mezzo, g - gomito, g + gomito),
                                     ('forearm', 'avambraccio', sotto, h + polso, g - gomito + 1), ('hand', 'giunto_polso', mezzo, h - polso, h + polso)):
        m.due(osso, nome, (x - largo, da, z - largo), (x + largo, a, z + largo), pelle, p)


# ---- A: il Campanaro ---------------------------------------------------------------------------------------------------

def campanaro():
    """Una montagna: petto e gobba enormi, testa piccola e bassa fra le spalle, braccia fino a terra, gambe corte."""
    m = Creatura('boss_a', {
        'pelvis': (0, 20, 0), 'torso': (0, 24, 0), 'head': (0, 46, -8), 'upper_arm': (-19, 45, -1), 'forearm': (-19, 32, -1), 'hand': (-19, 18, -1),
        'thigh': (-7.5, 20, 0), 'shin': (-7.5, 12, 0), 'foot': (-7.5, 4, 0), 'ear': (-6.5, 53, -12), 'weapon': (19, 12, -1)},
        {'ear_l': 'head', 'ear_r': 'head', 'weapon': 'hand_r'}, lato=256)
    p = MUSCO

    m.cubo('pelvis', 'bacino', (-11, 18, -6), (11, 24, 6), stoffa, BRACHE)
    m.cubo('pelvis', 'cinta', (-12.5, 22, -9.5), (12.5, 26, 9.5), cuoio, CUOIO, decora=borchie)
    m.cubo('pelvis', 'fibbia', (-3.5, 21.5, -11.5), (3.5, 26.5, -9.5), metallo, FERRO, decora=segno((2, 2), (3, 2), (4, 2), colore=NERO))
    # Lo stendardo della città, fatto a pezzi e messo a perizoma.
    for lato, z, g in (('davanti', -9, 3), ('dietro', 7, -5)):
        m.cubo('pelvis', f'stendardo_{lato}', (-5, 9, z), (5, 24, z + 2), stoffa, ROSSO,
               decora=insieme(bordo(ORO), rattoppo(1, 5, 4, 4, CUOIO, lati=('north', 'south'))), gira=(g, 0, 0), perno=(0, 24, z + 1))
    for i, (x, y) in enumerate(((-4.5, 6), (-1, 5), (2.5, 7))):
        m.cubo('pelvis', f'stendardo_lembo_{i + 1}', (x, y, -8.5), (x + 2, 9, -7.5), stoffa, ROSSO, decora=sfilacciato, gira=(3, 0, 0), perno=(0, 24, -8))

    m.cubo('torso', 'pancia', (-11.5, 24.5, -11), (11.5, 36.5, 8), pelle, p, decora=segno((11, 6), (12, 6), (11, 7), colore=p[3]))
    m.cubo('torso', 'petto', (-15, 35, -10), (15, 49, 9), pelle, p, decora=segno((20, 9), (21, 8), (22, 7), (23, 6), (21, 10), (22, 9), (23, 8), (24, 7)))
    m.cubo('torso', 'gobba', (-11, 40, 0), (11, 54, 13), pelle, p, gira=(-12, 0, 0), perno=(0, 46, 6), decora=segno((5, 4), (6, 5), (15, 7), (16, 6), lati=('south', 'up'), colore=p[3]))
    for i, (y, z) in enumerate(((53, 2), (53, 7.5), (47.5, 12), (42, 12))):
        m.cubo('torso', f'vertebra_{i + 1}', (-1.5, y, z), (1.5, y + 3, z + 3), pelle, a_naso(p), gira=(-12, 0, 0), perno=(0, 46, 6))
    m.cubo('torso', 'collo', (-6, 43, -13), (6, 50, -7), pelle, p)
    # La cinghia della botte, di traverso sul petto, e la toppa di ferro che la ferma.
    m.cubo('torso', 'cinghia', (-2, 23.5, -11.5), (2, 52.5, -9.5), cuoio, CUOIO, decora=orlo, gira=(0, 0, 40), perno=(0, 39, -10.5))
    m.cubo('torso', 'piastra', (-3.5, 35.5, -13), (3.5, 42.5, -11), metallo, BRUNITO, decora=insieme(borchie, segno((3, 2), (2, 3), (4, 3), (3, 4), colore=CREPA)), gira=(0, 0, 3))

    m.cubo('head', 'cranio', (-6.5, 46, -19), (6.5, 56, -8), pelle, p, decora=insieme(orbita((1, 3, 4, 4), (8, 3, 4, 4)), segno((3, 1), (4, 2), (4, 3), (5, 4))))
    m.cubo('head', 'mandibola', (-7.5, 42, -21.5), (7.5, 49, -10.5), pelle, p, decora=bocca((2, 5, 9, 12)))
    m.cubo('head', 'naso', (-2, 47.5, -23), (2, 51.5, -18), pelle, a_naso(p), gira=(-8, 0, 0))
    m.cubo('head', 'ciglio', (-7, 52.5, -20.5), (7, 54.5, -17.5), pelle, [p[1], p[2], p[2], p[3]])
    m.cubo('head', 'zanna_l', (-7, 45.5, -23), (-5, 52.5, -21), stoffa, OSSO)
    m.cubo('head', 'zanna_r', (5, 45.5, -23), (7, 49.5, -21), stoffa, OSSO)
    m.cubo('head', 'zanna_anello', (4.5, 47, -23.5), (7.5, 48, -21.5), metallo, ORO)
    m.cubo('head', 'ciuffo_laccio', (-2, 55.5, -14), (2, 58.5, -10), stoffa, ROSSO)
    m.cubo('head', 'ciuffo', (-1.5, 58.5, -13.5), (1.5, 62.5, -10.5), stoffa, BRACHE)
    m.cubo('head', 'ciuffo_coda', (-1, 54.5, -10.5), (1, 61.5, -8.5), stoffa, BRACHE, decora=sfilacciato, gira=(-24, 0, 0), perno=(0, 61.5, -10.5))
    for x, lato in ((-5, 'l'), (2, 'r')):
        m.acceso('head', f'occhio_{lato}', (x, 50, -19.5), (x + 3, 52, -18.5), GIALLI)

    orecchie = {'gira': (0, 20, 14), 'perno': (-6.5, 52, -12)}
    m.due('ear', 'orecchio', (-12, 49, -13), (-6, 53, -11), pelle, p, decora=interno, **orecchie)
    m.due('ear', 'orecchio_punta', (-15, 49, -12.5), (-12, 51, -11.5), pelle, p, **orecchie)

    arto(m, p, 4, 5.5, 3, 50, 2)
    # La mezza botte sulla spalla sinistra: doghe, due cerchi, e i chiodi piantati dal di dentro.
    botte = {'gira': (0, 0, 14), 'perno': (-19, 46, -1)}
    m.cubo('upper_arm_l', 'botte', (-28, 41, -9), (-16, 54, 7), doghe, DOGHE, **botte)
    for i, y in enumerate((42.5, 50)):
        m.cubo('upper_arm_l', f'botte_cerchio_{i + 1}', (-28.5, y, -9.5), (-15.5, y + 2, 7.5), metallo, BRUNITO, decora=borchie, **botte)
    for i, (x, z) in enumerate(((-26, -6.5), (-26, -1.5), (-26, 3.5), (-21, -4), (-21, 1))):
        m.cubo('upper_arm_l', f'chiodo_{i + 1}', (x, 54, z), (x + 1, 57, z + 1), metallo, FERRO, **botte)
    m.cubo('upper_arm_r', 'cinghia_braccio', (14.5, 39, -5.5), (23.5, 42, 3.5), cuoio, CUOIO, decora=borchie)
    # La catena della campana, avvolta al polso sinistro; a destra le fasce.
    for i, y in enumerate((20.5, 25)):
        m.cubo('forearm_l', f'catena_{i + 1}', (-25.5, y, -7.5), (-12.5, y + 3, 5.5), metallo, CATENA, decora=borchie, gira=(0, 0, 4 - 7 * i), perno=(-19, y + 1.5, -1))
    m.cubo('forearm_r', 'fasciatura', (13, 21.5, -7), (25, 27.5, 5), fasce, BENDE)
    m.due('hand', 'mano', (-24.5, 11, -6.5), (-13.5, 17, 4.5), pelle, p)
    for i, z in enumerate((-6.5, -3, 0.5)):
        m.due('hand', f'dito_{i + 1}', (-24, 7, z), (-18, 11, z + 3), pelle, p, decora=nocche)
    m.due('hand', 'pollice', (-15.5, 8, -5), (-12.5, 13, -2), pelle, p)

    m.due('thigh', 'coscia', (-12.5, 14, -5), (-2.5, 22, 5), stoffa, BRACHE, decora=orlo)
    m.due('shin', 'giunto_ginocchio', (-11, 9.5, -3.5), (-4, 14.5, 3.5), pelle, p)
    m.due('shin', 'stinco', (-11.5, 3, -4), (-3.5, 10, 4), pelle, p)
    m.cubo('shin_l', 'fasciatura_gamba', (-12, 4.5, -4.5), (-3, 7.5, 4.5), fasce, BENDE)
    m.cubo('shin_r', 'ceppo', (3, 4.5, -5), (12, 7.5, 5), metallo, CATENA, decora=borchie)
    m.due('foot', 'piede', (-12.5, 0, -7), (-2.5, 4, 5), pelle, p)
    for i, (x, z) in enumerate(((-12.5, -9), (-9, -10), (-5.5, -9))):
        m.due('foot', f'dito_piede_{i + 1}', (x, 0, z), (x + 3, 3, -7), pelle, p, decora=unghie)

    # La campana, appesa sotto la trave: la bocca guarda in basso, e col braccio alzato guarda avanti.
    m.cubo('weapon', 'trave', (17.5, 10.5, -35), (20.5, 13.5, 13), cuoio, MANICO)
    m.cubo('weapon', 'trave_fascia', (17, 10, 9), (21, 14, 11), metallo, BRUNITO)
    for i, z in enumerate((-32, -26)):
        m.cubo('weapon', f'staffa_{i + 1}', (17, 9, z), (21, 14, z + 2), metallo, GHISA)
    m.cubo('weapon', 'campana_cima', (14.5, 6.5, -32.5), (23.5, 9.5, -23.5), fuso, BRONZO)
    m.cubo('weapon', 'campana', (13, -2, -34), (25, 7, -22), fuso, BRONZO, senza=('down',),
           decora=insieme(giro_chiaro(1, ORO), giro_chiaro(6, ORO), segno((8, 3), (8, 4), (9, 5), (9, 6), colore=CREPA)))
    m.cubo('weapon', 'campana_svaso', (11.5, -4.5, -35.5), (26.5, -1.5, -20.5), fuso, BRONZO)
    for nome, da, a in (('davanti', (10, -7, -37), (28, -4, -34)), ('dietro', (10, -7, -22), (28, -4, -19)), ('sinistra', (10, -7, -34), (13, -4, -22)), ('destra', (25, -7, -34), (28, -4, -22))):
        m.cubo('weapon', f'campana_labbro_{nome}', da, a, fuso, [ORO[0], BRONZO[0], BRONZO[1], BRONZO[2]])
    m.cubo('weapon', 'campana_buio', (13, -5, -34), (25, -4, -22), stoffa, BUIO, solo=('down',))
    m.cubo('weapon', 'battaglio', (17, -7, -30), (21, -3, -26), metallo, CATENA)
    return m


# ---- B: il Re dei Lumi ---------------------------------------------------------------------------------------------------

def re_dei_lumi():
    """Lungo, magro e curvo, sempre in scena: corona di candele, mantello di tende, panciotto di un altro, e un lampione per scettro."""
    m = Creatura('boss_b', {
        'pelvis': (0, 27, 0), 'torso': (0, 30, 0), 'head': (0, 46.5, -4), 'upper_arm': (-9, 45, -0.5), 'forearm': (-9, 31.5, -0.5), 'hand': (-9, 18, -0.5),
        'thigh': (-3.5, 27, 0), 'shin': (-3.5, 15, 0), 'foot': (-3.5, 3, 0), 'ear': (-5, 54, -8), 'weapon': (9, 13.5, -0.5), 'crown': (0, 57, -9), 'cloak': (0, 46, 5)},
        {'ear_l': 'head', 'ear_r': 'head', 'weapon': 'hand_r', 'crown': 'head', 'cloak': 'torso'}, lato=256)
    m.lato_acceso = 32
    p = PALLIDA

    m.cubo('pelvis', 'bacino', (-6, 26, -4), (6, 31, 4), stoffa, TENDA)
    m.cubo('pelvis', 'fascia', (-6.5, 29.5, -4.5), (6.5, 33.5, 4.5), fasce, ROSSO)
    for i, (x, y) in enumerate(((0.5, 20), (3.5, 23))):
        m.cubo('pelvis', f'fascia_capo_{i + 1}', (x, y, -6), (x + 2, 31, -4), stoffa, ROSSO, decora=sfilacciato, gira=(4, 0, 3 + 6 * i), perno=(x + 1, 31, -5))
    # Le chiavi della città, al fianco sinistro.
    m.cubo('pelvis', 'chiavi_anello', (-8, 26, -3.5), (-6, 30, 0.5), metallo, GHISA)
    for i, (z, g) in enumerate(((-2.5, 8), (0.5, -10))):
        m.cubo('pelvis', f'chiave_{i + 1}', (-8.5, 19.5, z), (-7.5, 26.5, z + 1), metallo, ORO, gira=(g, 0, 0), perno=(-8, 26.5, z + 0.5))
        m.cubo('pelvis', f'chiave_dente_{i + 1}', (-8.5, 19.5, z - 2), (-7.5, 21.5, z), metallo, ORO, gira=(g, 0, 0), perno=(-8, 26.5, z + 0.5))

    m.cubo('torso', 'vita', (-5, 31, -3.5), (5, 38, 3.5), stoffa, BLU, decora=bottoni)
    m.cubo('torso', 'petto', (-7, 37.5, -5), (7, 48.5, 4), stoffa, BLU, decora=insieme(bottoni, rattoppo(9, 6, 3, 3, TENDA, lati=('north',))))
    m.cubo('torso', 'jabot', (-2, 41.5, -6.5), (2, 46.5, -4.5), pieghe, CAMICIA, decora=sfilacciato)
    m.cubo('torso', 'spilla', (-1, 44.5, -7.5), (1, 46.5, -6.5), metallo, ORO)
    m.cubo('torso', 'collo', (-2.5, 45, -7), (2.5, 51, -1), pelle, p)
    # Il collo di pelliccia, alto dietro la testa: un ermellino che ha visto giorni migliori.
    m.cubo('torso', 'pelliccia', (-8, 45, -5.5), (8, 50, 8.5), pelo, PELO, gira=(-6, 0, 0), perno=(0, 47, 1))
    m.cubo('torso', 'pelliccia_alta', (-7, 48.5, 3), (7, 54.5, 7), pelo, PELO, gira=(-10, 0, 0), perno=(0, 48.5, 5))

    # Il mantello, di tende cucite insieme, che si allarga a ogni telo e finisce a brandelli.
    cade = {'perno': (0, 47, 5.5)}
    m.cubo('cloak', 'mantello_alto', (-9, 29, 5.5), (9, 47, 8.5), pieghe, VELLUTO, gira=(-5, 0, 0), decora=rattoppo(10, 8, 6, 6, BLU), **cade)
    m.cubo('cloak', 'mantello_medio', (-11, 14, 5), (11, 31, 9), pieghe, VELLUTO, gira=(-7, 0, 0), decora=insieme(bordo(GALLONE), rattoppo(3, 5, 5, 6, TENDA)), **cade)
    for i, (x, largo, y, colori) in enumerate(((-10.5, 6, 6, VELLUTO), (-4, 5, 9, ROSSO), (1.5, 4, 4, VELLUTO), (6, 4, 8, TENDA))):
        m.cubo('cloak', f'mantello_lembo_{i + 1}', (x, y, 5.5), (x + largo, 15, 8.5), stoffa, colori, decora=sfilacciato, gira=(-7, 0, 0), **cade)

    m.cubo('head', 'cranio', (-5, 49, -14), (5, 58, -4), pelle, p, decora=insieme(orbita((0, 3, 4, 4), (6, 3, 4, 4)), segno((4, 1), (5, 1), colore=p[2])))
    m.cubo('head', 'muso', (-4, 45.5, -15), (4, 50.5, -7), pelle, p, decora=insieme(bocca((1, 4, 6)), segno((2, 1), colore=ORO[1])))
    m.cubo('head', 'mento', (-2.5, 43, -15.5), (2.5, 46, -11.5), pelle, p)
    m.cubo('head', 'pizzetto', (-1, 38.5, -15), (1, 43.5, -13), stoffa, BRACHE, decora=sfilacciato, gira=(8, 0, 0), perno=(0, 43.5, -14))
    m.cubo('head', 'naso', (-1, 50, -21), (1, 52, -13), pelle, a_naso(p), gira=(-24, 0, 0), perno=(0, 52, -13.5))
    m.cubo('head', 'narici', (-1.5, 49.5, -16), (1.5, 51.5, -13), pelle, p)
    m.cubo('head', 'ciglio_l', (-5.5, 54.5, -15.5), (-0.5, 55.5, -13.5), pelle, [p[1], p[2], p[2], p[3]], gira=(0, 0, -14))
    m.cubo('head', 'ciglio_r', (0.5, 55, -15.5), (5.5, 56, -13.5), pelle, [p[1], p[2], p[2], p[3]], gira=(0, 0, 8))
    for x, lato in ((-4, 'l'), (1, 'r')):
        m.acceso('head', f'occhio_{lato}', (x, 52, -14.5), (x + 3, 54, -13.5), GIALLI)

    orecchie = {'gira': (0, 24, -26), 'perno': (-5, 54, -8)}
    m.due('ear', 'orecchio', (-11, 51, -9), (-4, 55, -7), pelle, p, decora=interno, **orecchie)
    m.due('ear', 'orecchio_mezzo', (-16, 52, -9), (-11, 55, -7), pelle, p, decora=interno, **orecchie)
    m.due('ear', 'orecchio_punta', (-21, 53, -8.5), (-16, 55, -7.5), pelle, p, **orecchie)
    for i, x in enumerate((12.5, 14.5)):
        m.cubo('ear_r', f'anello_{i + 1}', (x, 49.5 + i * 0.5, -9.5), (x + 1, 52.5 + i * 0.5, -6.5), metallo, ORO, gira=(0, -24, 26), perno=(5, 54, -8))

    # La corona: un lampadario rovesciato, con cinque candele accese.
    m.cubo('crown', 'corona', (-6, 56.5, -15), (6, 59.5, -3), metallo, ORO, decora=segno((2, 1), (6, 1), (10, 1), lati=INTORNO, colore=T['fiori rossi'][3]))
    for i, (x, z, alta) in enumerate(((0, -9, 6), (-4, -13, 3), (4, -13, 4), (-4, -5, 4), (4, -5, 3))):
        m.cubo('crown', f'candela_{i + 1}', (x - 1.5, 59.5, z - 1.5), (x + 1.5, 59.5 + alta, z + 1.5), stoffa, CERA, decora=colature)
        m.acceso('crown', f'fiammella_{i + 1}', (x - 1, 59.5 + alta, z - 1), (x + 1, 62.5 + alta, z + 1), FIAMMA)

    arto(m, p, 2, 2.5, 2, 47.5, 1.5)
    m.due('upper_arm', 'manica', (-11.5, 35, -3), (-6.5, 46, 2), stoffa, CAMICIA, decora=sfilacciato)
    # Sulla spalla sinistra un lembo del mantello; a destra la spallina di un ufficiale.
    m.cubo('upper_arm_l', 'mantellina', (-12.5, 37.5, -4), (-6.5, 48.5, 3), pieghe, VELLUTO, decora=bordo(GALLONE), gira=(0, 0, 4), perno=(-9, 47, -0.5))
    m.cubo('upper_arm_r', 'spallina', (7, 46, -3.5), (13, 48, 2.5), metallo, ORO, gira=(0, 0, -8), perno=(9, 47, -0.5))
    m.cubo('upper_arm_r', 'spallina_frangia', (11, 43, -3.5), (13, 46, 2.5), pieghe, ORO, gira=(0, 0, -8), perno=(9, 47, -0.5))
    m.due('forearm', 'polsino', (-12, 20, -4), (-6, 23, 3), pieghe, CAMICIA, decora=sfilacciato)
    # La mano che comanda: dita lunghe e aperte, con un anello.
    m.cubo('hand_l', 'mano_l', (-11.5, 13, -3), (-6.5, 17, 2), pelle, p)
    for i, (z, y, g) in enumerate(((-3, 6, 10), (-1, 5, 0), (1, 7, -10))):
        m.cubo('hand_l', f'dito_{i + 1}', (-10, y, z), (-9, 13, z + 1), pelle, p, gira=(g, 0, 0), perno=(-9.5, 13, z + 0.5), decora=artiglio)
    m.cubo('hand_l', 'pollice_l', (-7, 9, -3.5), (-6, 14, -2.5), pelle, p, gira=(16, 0, 14), perno=(-6.5, 14, -3), decora=artiglio)
    m.cubo('hand_l', 'anello_mano', (-10.5, 10.5, -1.5), (-8.5, 11.5, 0.5), metallo, ORO)
    m.cubo('hand_r', 'mano_r', (6.5, 11.5, -3), (11.5, 17.5, 2), pelle, p, decora=nocche)
    m.cubo('hand_r', 'pollice_r', (6, 12.5, -4), (8, 14.5, -3), pelle, p)

    m.due('thigh', 'coscia', (-6.5, 17, -2.5), (-1.5, 28, 2.5), stoffa, TENDA)
    m.due('shin', 'giunto_ginocchio', (-5.5, 13, -2), (-1.5, 17, 2), stoffa, TENDA)
    m.cubo('shin_l', 'ginocchio_toppa', (-5, 13.5, -3), (-2, 16.5, -1), stoffa, CUOIO, decora=rattoppo(0, 0, 3, 3, CUOIO, lati=('north',)))
    m.due('shin', 'stinco', (-5.5, 3, -2), (-1.5, 13, 2), fasce, BENDE)
    # Scarpe da signore, con la punta che torna su: una per sorte.
    for lato, s, colori in (('l', -1, VELLUTO), ('r', 1, CUOIO)):
        for nome, x, da, a, materia, suoi in (('scarpa', (-6, -1), (0, -6), (4, 3), cuoio, colori), ('scarpa_punta', (-5, -2), (0, -11), (2, -6), cuoio, colori),
                                              ('scarpa_ricciolo', (-4.5, -2.5), (1.5, -12), (5.5, -10), cuoio, colori), ('scarpa_fibbia', (-4.5, -2.5), (2.5, -7), (4.5, -5), metallo, ORO)):
            x0, x1 = x if s < 0 else (-x[1], -x[0])
            m.cubo('foot_' + lato, f'{nome}_{lato}', (x0, *da), (x1, *a), materia, suoi, decora=orlo if nome == 'scarpa' else None)

    # Il lampione, strappato alla strada: palo di ghisa e lanterna accesa. Nella mano sta lungo −Z, con la lanterna in fondo.
    def palo(nome, da, a, mezzo, materia, colori, **altro):
        m.cubo('weapon', nome, (9 - mezzo, 13.5 - mezzo, da), (9 + mezzo, 13.5 + mezzo, a), materia, colori, **altro)
    palo('palo', -30, 26, 1, metallo, GHISA)
    palo('palo_piede', 21, 27, 1.5, metallo, GHISA)
    palo('palo_zolla', 26.5, 29.5, 2.5, metallo, toni('roccia', 2, 1, 0, 0))     # un pezzo di strada, ancora attaccato
    palo('palo_nodo', -19, -17, 2, metallo, GHISA)
    palo('palo_presa', -5, 4, 1.5, cuoio, CUOIO)
    palo('lanterna_base', -32, -30, 3.5, metallo, GHISA)
    m.acceso('weapon', 'lanterna_luce', (6.5, 11, -40), (11.5, 16, -32), VETRO)
    for i, (x, y) in enumerate(((6, 10.5), (11, 10.5), (6, 15.5), (11, 15.5))):
        m.cubo('weapon', f'lanterna_montante_{i + 1}', (x, y, -40.5), (x + 1, y + 1, -31.5), metallo, GHISA)
    palo('lanterna_tetto', -42, -40, 4, metallo, GHISA)
    palo('lanterna_cupola', -44, -42, 2.5, metallo, GHISA)
    palo('lanterna_pomo', -46, -44, 1, metallo, ORO)
    return m


# ---- le pose --------------------------------------------------------------------------------------------------------------

# I comandi sono quelli di genera_goblin.py: bacino (x, y, z e tre gradi), gli altri gradi; i piedi dal riposo.
FERMO_A = {
    'bacino': (-1.5, -1.6, 0, -7, -6, 0), 'busto': (-9, -4, 0), 'testa': (15, 8, 0),
    'braccio_l': (14, 0, -13), 'gomito_l': (26, 0, 0), 'mano_l': (-8, 0, 0), 'braccio_r': (30, 0, 16), 'gomito_r': (30, 0, 0), 'mano_r': (-30, 0, 0),
    'piede_l': (-3.5, 0, -2.5, 0, 14), 'piede_r': (2.5, 0, 2, 0, -20), 'orecchio_l': ZERO, 'orecchio_r': ZERO}
PRONTO_A = con(FERMO_A, bacino=(1.0, -3.0, 2.5, 4, -20, 0), busto=(10, -10, 0), testa=(-6, 26, 0), braccio_r=(82, 0, 12), gomito_r=(66, 0, 0), mano_r=(-22, 0, 0),
               braccio_l=(34, 0, -40), gomito_l=(58, 0, 0), mano_l=(0, 0, 0), piede_l=(-2.5, 0, -6.5, 0, 14), piede_r=(3, 0, 5, 0, -26), orecchio_l=(0, 18, 10), orecchio_r=(0, -18, -10))
FERMO_B = {
    'bacino': (0, -1.2, 0, -4, -10, 0), 'busto': (-10, -4, 0), 'testa': (10, 14, 5),
    'braccio_l': (16, 0, -34), 'gomito_l': (78, 0, 0), 'mano_l': (34, 0, 0), 'braccio_r': (34, 0, 14), 'gomito_r': (62, 0, 0), 'mano_r': (8, 0, 0),
    'piede_l': (-1.0, 0, -4.5, 0, 12), 'piede_r': (1.4, 0, 2.5, 0, -24), 'orecchio_l': ZERO, 'orecchio_r': ZERO}
PRONTO_B = con(FERMO_B, bacino=(1.0, -4.2, 2.0, 2, -34, 0), busto=(6, -13, 0), testa=(-2, 28, 0), braccio_r=(66, -20, 40), gomito_r=(52, 0, 0), mano_r=(-10, 0, 0),
               mantello=(-18, 0, 0), braccio_l=(70, 14, -10), gomito_l=(6, 0, 0), mano_l=(24, 0, 0), piede_l=(-1.5, 0, -11, 0, 24), piede_r=(2.4, 0, 6, 0, -38), orecchio_l=(0, 16, 12), orecchio_r=(0, -16, -12))
CADE = -10.0     # quanto il mantello torna verso il piombo, col busto piegato in avanti


def appoggia(m, c, giro, presa, stretta=None):
    """Il braccio destro tiene l'arma dove sta: girata di `giro` nel mondo, col pivot in `presa`. Il polso segue l'arma quanto può. `stretta`: il punto
    del mondo dove la mano la stringe, se non è il pivot."""
    for _ in range(4):
        c = con_mano(m, c, 'r', m.perni['weapon'], stretta or presa, 0.01)
        verso = per(inversa(m.mondo(m.ossa(c))['forearm_r'][0]), matrice(giro))
        c['mano_r'] = vicini(gradi(parte(verso, min(1.0, 56 / max(1e-6, angolo(gradi(verso)))))), ZERO)
    o = m.ossa(c)
    r, p = m.mondo(o)['hand_r']
    if 'cloak' in m.padri:
        o.update(cloak={'rotation': c.get('mantello', ZERO)}, crown={'rotation': ZERO})
    o['weapon'] = {'rotation': vicini(gradi(per(inversa(r), matrice(giro))), ZERO), 'position': meno(gira(inversa(r), meno(presa, p)), meno(m.perni['weapon'], m.perni['hand_r']))}
    return o


def respira(m, base, giro, presa, n=60):
    """Fermo: respira e si guarda attorno, con l'arma piantata."""
    fuori = []
    for i in range(n + 1):
        f = i / n
        giu = 0.5 - 0.5 * math.cos(math.tau * f)
        c = {k: list(v) for k, v in base.items()}
        c['bacino'][1] -= 0.3 * giu
        c['busto'][0] -= 1.5 * giu
        c['testa'][0] += 1.2 * giu
        c['testa'][1] += 4 * math.sin(math.tau * f)
        c['gomito_l'][0] += 4 * giu
        c['mantello'] = (-CADE + 1.5 * giu, 0, 0)
        fuori.append(appoggia(m, {k: tuple(v) for k, v in c.items()}, giro, presa))
    return fuori


def anima(m, base, pronto, posata, alzata=None):
    """`posata` e `alzata`: come e dove sta l'arma nel mondo, (gradi, punto). Senza `alzata` la porta la mano."""
    carico = []
    for i in range(31):
        c = con(pronto, bacino=(pronto['bacino'][0], pronto['bacino'][1] - 0.4 * math.sin(math.pi * i / 30), *pronto['bacino'][2:]))
        carico.append(appoggia(m, c, *alzata) if alzata else m.ossa(c))
    m.animazioni = [('idle', respira(m, base, *posata), 'loop'), ('attack_ready', carico, 'loop')]
    return m


def proposte():
    # La campana posata sulla bocca, davanti e di lato; il lampione piantato in terra, appena storto.
    return [anima(campanaro(), FERMO_A, PRONTO_A, ((0, -8, 0), (25, 19, -14))), anima(re_dei_lumi(), FERMO_B, PRONTO_B, ((86, 0, -4), (18, 30.2, -19.5)), ((112, 0, -30), (23.5, 50, -3.5)))]


# ---- le misure -------------------------------------------------------------------------------------------------------------

def disegnabili(m):
    """Il modello per `disegna`: i cubi dipinti, e quelli accesi con la loro texture."""
    fuori, toppe, lato = [], m.toppe, m.lato
    for suoi, quanto in ((toppe, lato), (m.accese, m.lato_acceso)):
        m.toppe, m.lato = suoi, quanto
        d = Modello.__new__(Modello)
        d.quadri, d.bordi, d.texture = [], [], m.stendi().p
        facce = {id(f) for _, f in suoi}
        for osso, c in m.cubi:
            if any(id(f) in facce for f in c['faces'].values()):
                d.aggiungi(c, osso, m.padri[osso])
        fuori.append(d)
    m.toppe, m.lato = toppe, lato
    return fuori


def matrici(m, posa):
    """Osso -> dal riposo alla posa, righe di quattro, come le vuole `disegna`."""
    return {o: tuple((*r[i], p[i] - sum(a * b for a, b in zip(r[i], m.perni[o]))) for i in range(3)) for o, (r, p) in m.mondo(posa).items()}


def attraversano(m):
    """I pezzi che in vista sfarfallano, o si infilano l'uno nell'altro, con lo stesso giudizio dell'equipaggiamento. Di due dello stesso osso, o di un
    osso e suo padre, si guarda solo lo sfarfallio: fasce, cerchi e giunti sono avvolti apposta."""
    compenetrati.LARGA, compenetrati.SCALA = 480, 2.4
    d, fuori = disegnabili(m), []
    for nome, pose, _ in m.animazioni:
        quali = matrici(m, pose[0])
        occhio = compenetrati.Occhio([(v, {}) for v in d], quali)
        tutti = [p for v in d for p in compenetrati.pezzi_in_posa(v, 'equip', quali)]
        esterne = {p.nome: () for p in tutti}
        for i, a in enumerate(tutti):
            for b in tutti[:i]:
                male = compenetrati.giudica(a, b, occhio, esterne)
                vicini_ = a.osso == b.osso or a.osso == m.padri[b.osso] or b.osso == m.padri[a.osso]
                if male and (male[0] == 'sfarfalla' or not vicini_):
                    fuori.append((male[0], round(male[1], 1), nome, a.nome, b.nome))
    return fuori


def controlla(m):
    guai = misure(m) + [f'{c["name"]}: un lato non è intero' for _, c in m.cubi if any((b - a) % 1 for a, b in zip(c['from'], c['to']))]
    for nome, pose, _ in m.animazioni:
        corpo, tutto = ([v for _, _, otto in m.vertici(pose[0], quali) for v in otto] for quali in (lambda o: o != 'weapon', lambda o: True))
        alto, largo, con_arma = ((max(v[i] for v in q) - j) * 0.75 / 16 for q, i, j in ((corpo, 1, 0), (corpo, 0, min(v[0] for v in corpo)), (tutto, 1, 0)))
        print(f'  {nome}: alto {alto:.2f} m, largo {largo:.2f}; con l’arma fino a {con_arma:.2f}')
        if nome == 'idle' and not 2.6 <= alto <= 3.2:
            guai.append(f'alto {alto:.2f} m, fuori da 2,6-3,2')
    for che, quanto, posa, a, b in sorted(attraversano(m), key=lambda v: (v[0], -v[1])):
        print(f'     {che}: {a} e {b}, {quanto} in {posa}')
        if che == 'sfarfalla':
            guai.append(f'{posa}: {a} e {b} sfarfallano')
    return guai


# ---- i file da guardare ------------------------------------------------------------------------------------------------------

def con_dentro(cartella, t):
    """La voce di una texture col PNG dentro: così il file si apre da solo. In gioco/ è vietato, e qui siamo fuori."""
    with open(os.path.join(cartella, t['relative_path']), 'rb') as f:
        return {**t, 'source': 'data:image/png;base64,' + base64.b64encode(f.read()).decode()}


def da_aprire(cartella, nome):
    percorso = os.path.join(cartella, nome + '.bbmodel')
    with open(percorso, encoding='utf-8') as f:
        m = json.load(f)
    m['textures'] = [con_dentro(cartella, t) for t in m['textures']]
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(m, ensure_ascii=False, indent='\t', sort_keys=True))


def in_fila(dove, nome, figure):
    """Un modello solo con più figure accanto, ferme al primo istante di `idle`. `figure`: (cartella, file, x)."""
    tutto = {'ai_agents': 'claude-code', 'ai_used': True, 'animations': [], 'elements': [], 'groups': [], 'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'},
             'name': nome, 'outliner': [], 'resolution': {'height': 256, 'width': 256}, 'textures': []}
    animatori = {}
    for cartella, file, x in figure:
        with open(os.path.join(cartella, file + '.bbmodel'), encoding='utf-8') as f:
            m = json.load(f)
        nuovo = {}

        def di(vecchio):
            return nuovo.setdefault(vecchio, str(uuid.uuid5(uuid.NAMESPACE_URL, f'{nome}/{file}/{vecchio}')))

        def ramo(n):
            return {'uuid': di(n['uuid']), 'children': [ramo(c) if isinstance(c, dict) else di(c) for c in n['children'] if isinstance(c, dict) or c in cubi]}
        prima, cubi = len(tutto['textures']), {e['uuid'] for e in m['elements'] if e['type'] == 'cube'}
        for v in m['elements'] + m['groups']:
            if v['uuid'] in cubi or 'origin' in v and 'faces' not in v:
                v = copy.deepcopy(v)
                v.update({'uuid': di(v['uuid']), 'name': f'{file}_{v["name"]}', **{k: [v[k][0] + x, *v[k][1:]] for k in ('from', 'to', 'origin') if k in v}})
                # Un giunto resta un giunto: lo dice l'inizio del nome.
                if 'giunto_' in v['name']:
                    v['name'] = f'giunto_{v["name"].replace("giunto_", "")}'
                for faccia in v.get('faces', {}).values():
                    if faccia['texture'] is not None:
                        faccia['texture'] += prima
                tutto['elements' if 'faces' in v else 'groups'].append(v)
        tutto['outliner'] += [ramo(n) for n in m['outliner']]
        for t in m['textures']:
            if os.path.abspath(cartella) != os.path.abspath(dove):
                shutil.copyfile(os.path.join(cartella, t['relative_path']), os.path.join(dove, t['relative_path']))
            tutto['textures'].append({**con_dentro(cartella, t), 'id': str(len(tutto['textures'])), 'uuid': di(t['uuid'])})
        for osso, voce in next(a for a in m['animations'] if a['name'] == 'idle')['animators'].items():
            animatori[di(osso)] = {**voce, 'name': f'{file}_{voce["name"]}', 'keyframes': [{**k, 'uuid': di(k['uuid'])} for k in voce['keyframes'] if k['time'] == 0]}
    tutto['animations'] = [{'anim_time_update': '', 'animators': animatori, 'blend_weight': '', 'length': 1, 'loop': 'loop', 'loop_delay': '', 'name': 'idle', 'override': False,
                            'snapping': 30, 'start_delay': '', 'uuid': str(uuid.uuid5(uuid.NAMESPACE_URL, nome + '/idle'))}]
    with open(os.path.join(dove, nome + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(tutto, ensure_ascii=False, indent='\t', sort_keys=True))


if __name__ == '__main__':
    leggi = argparse.ArgumentParser(description='Disegna le due proposte di boss.')
    leggi.add_argument('cartella', nargs='?', help='dove scrivere: mai in gioco/, finché la persona non sceglie')
    leggi.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    leggi.add_argument('--guerriero', help='il .bbmodel del guerriero montato, per il confronto')
    scelti = leggi.parse_args()
    if not scelti.misure and not scelti.cartella:
        leggi.error('serve CARTELLA, o --misure')
    tutti, guai = proposte(), []
    for modello in tutti:
        if scelti.misure:
            guai += [f'{modello.nome}, {g}' for g in controlla(modello)]
        else:
            modello.scrivi(scelti.cartella)
            da_aprire(scelti.cartella, modello.nome)
            print(modello.nome, 'scritto')
    if not scelti.misure:
        fila = [(scelti.cartella, 'boss_a', -62), (scelti.cartella, 'boss_b', 8), (CARTELLA, 'goblin', 48), (CARTELLA, 'goblin_veteran', 78)]
        if scelti.guerriero:
            fila.append((os.path.dirname(scelti.guerriero), os.path.splitext(os.path.basename(scelti.guerriero))[0], 108))
        in_fila(scelti.cartella, 'boss_confronto', fila)
    print(*guai, sep='\n')
    sys.exit(bool(guai))
