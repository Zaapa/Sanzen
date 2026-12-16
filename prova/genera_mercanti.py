"""Disegna i mercanti della città (SNZ-5), il fabbro e l'erborista, in gioco/asset/modelli: modelli, texture e animazioni.

Le 15 ossa di base.bbmodel con proporzioni loro, e in più `weapon`, figlia di `hand_r`: il martello e il bastone. Guardano −Z,
la sinistra è −X. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_mercanti.py            scrive i .bbmodel, i PNG e i colori nuovi della tavolozza
    python prova/genera_mercanti.py --misure   controlla e stampa ingombri, limiti, passi e istanti, senza scrivere

Solo libreria standard. Chi ne ritocca uno in Blockbench lo toglie prima da MERCANTI, se no questo script lo riscrive.
"""
import argparse
import math
import sys

import creature
from creature import FPS, ZERO, Creatura, Passo, accanto, angolo, corda, gira, gradi, inversa, meno, metallo, misure, pelle, per, pista, piu, schianto, vicini
from genera_ambienti import T
from genera_goblin import cammina, con, lascia, rgb, scossa, segno, tavolozza, toni
from genera_vestiti import ciocche, cuoio, insieme, orlo, stoffa, suola

creature.SUOLA = -6.0, 2.0     # gli stivali sono più corti dei piedi dei goblin

# Dal più chiaro al più scuro, come in genera_goblin.py.
NUOVI = {'città, pelle del fabbro': ('#c98d66', '#b67a55', '#9c6444', '#784a33'), 'città, pelle dell’erborista': ('#ecd0b4', '#dcbb9d', '#c29c80', '#9a755f')}
COTTA, ANZIANA = (rgb(*c) for c in NUOVI.values())

CUOIO = toni('cuoio', 2, 1, 1, 0)
GUANTI = toni('legno scuro', 2, 1, 1, 0)
CAMICIA = [T['lino'][1], T['lino'][0], T['intonaco'][1], T['intonaco'][0]]
BRACHE = toni('ardesia', 3, 2, 1, 0)
BARBA = toni('foglie rosse', 3, 2, 1, 0)
GRIGIA = toni('pietra chiara', 4, 3, 2, 1)
FERRO = toni('ferro chiaro', 3, 2, 1, 0)
NERO_FERRO = [T['ferro chiaro'][0], T['ardesia'][3], T['ardesia'][2], T['ardesia'][1]]
RAME = toni('rame', 3, 2, 1, 0)
MANICO = toni('legno', 3, 2, 1, 0)
LENTE = T['soffitto'][0]     # vetro affumicato: chiaro sembrerebbe un secondo paio d'occhi
VIOLA = toni('tegole viola', 4, 3, 2, 1)
SCIALLE = toni('erba fresca', 3, 2, 1, 0)
PAGLIA = toni('foglie ocra', 4, 3, 2, 1)
GREMBIULE = [T['lino'][2], T['lino'][1], T['lino'][0], T['intonaco'][1]]
CANUTA = [T['fiori bianchi'][3], T['fiori bianchi'][2], T['fiori bianchi'][1], T['fiori bianchi'][0]]
VIMINI = [T['tela'][2], T['tela'][1], T['tela'][0], T['legno'][0]]
FOGLIE = toni('erba fresca', 3, 2, 1, 0)
SALVIA = [T['germogli'][0], T['erba fresca'][3], T['erba fresca'][2], T['erba fresca'][1]]
LAVANDA = toni('fiori viola', 3, 2, 1, 0)
CALENDULA = [T['foglie arancio'][5], T['foglie arancio'][4], T['foglie arancio'][3], T['foglie arancio'][2]]
NODOSO = toni('corteccia', 3, 2, 1, 0)
OCCHI = T['fiori bianchi'][2]
PUPILLA = T['soffitto'][1]
# Dove si monta la faccia che si muove (SNZ-150, prova/genera_facce.py), sulla testa: il socket_bocca. Sopracciglia e baffi sono suoi.
FACCIA = {'blacksmith': (0, 28, -4), 'herbalist': (0, 23.5, -6)}


# ---- decorazioni ------------------------------------------------------------------------------------------------------

def occhi(riga, colonne, rughe=(), aperti=True):
    """Gli occhi, un texel bianco e uno scuro verso il naso; sopra e sotto, la borsa. `rughe`: texel in ombra. Senza `aperti` resta
    solo la borsa: gli occhi sono quelli del modulo della faccia (SNZ-150), che ci sta sopra."""
    def decora(lato, t, c):
        if lato == 'north':
            for x, dentro in colonne:
                if aperti:
                    t.punto(x, riga, OCCHI)
                    t.punto(dentro, riga, PUPILLA)
                t.rett(min(x, dentro), riga + 1, 2, 1, c[2])
                t.rett(min(x, dentro), riga - 1, 2, 1, c[2])
            for x, y in rughe:
                t.punto(x, y, c[3])
    return decora


def ciocche_grigie(*colonne):
    """Qualche ciocca ingrigita nella barba."""
    def decora(lato, t, c):
        if lato in ('north', 'south'):
            for x in colonne:
                t.rett(x, 1, 1, t.h, GRIGIA[1])
    return decora


def tasca(x, y, w, h, colore=3):
    def decora(lato, t, c):
        if lato == 'north':
            t.rett(x, y, w, h, c[2])
            t.rett(x, y, w, 1, c[colore])
    return decora


def vimini(w, h, r, c):
    """L'intreccio: due sopra e due sotto, a righe sfalsate."""
    t = creature.Toppa(w, h, c[1])
    for y in range(h):
        for x in range(w):
            t.punto(x, y, c[(0, 1, 2, 2)[(x + 2 * (y % 2)) % 4]])
    return t


def giri_di_paglia(lato, t, c):
    """La falda è cucita a giri: sopra e sotto quadrati uno dentro l'altro, di lato una riga."""
    if lato in ('up', 'down'):
        for k in range(0, min(t.w, t.h) // 2, 2):
            for x, y, w, h in ((k, k, t.w - 2 * k, 1), (k, t.h - 1 - k, t.w - 2 * k, 1), (k, k, 1, t.h - 2 * k), (t.w - 1 - k, k, 1, t.h - 2 * k)):
                t.rett(x, y, w, h, c[2] if lato == 'up' else c[3])


# ---- le parti in comune --------------------------------------------------------------------------------------------------

def braccia(m, mezzo, sopra, sotto, gomito=None):
    """Dalla spalla al polso. `sopra` e `sotto`: (materia, colori) del braccio e dell'avambraccio; il gomito è come il braccio, se non si dice."""
    (x, spalla, z), piega, polso = m.perni['upper_arm_l'], m.perni['forearm_l'][1], m.perni['hand_l'][1]
    cima = piega + 2 + math.ceil(spalla + 1.5 - piega - 2)
    for osso, nome, da, a, come in (('upper_arm', 'braccio', piega + 2, cima, sopra), ('forearm', 'giunto_gomito', piega - 2, piega + 2, gomito or sopra),
                                    ('forearm', 'avambraccio', polso + 1, piega - 2, sotto), ('hand', 'giunto_polso', polso - 1, polso + 1, sotto)):
        m.due(osso, nome, (x - mezzo, da, z - mezzo), (x + mezzo, a, z + mezzo), *come, senza=('up',) if nome == 'avambraccio' else ())


def gambe(m, mezzo, colori, stivale):
    x, piega = m.perni['shin_l'][0], m.perni['shin_l'][1]
    cima = piega + 2 + math.ceil(m.perni['thigh_l'][1] + 1 - piega - 2)
    m.due('thigh', 'coscia', (x - mezzo, piega + 2, -mezzo), (x + mezzo, cima, mezzo), stoffa, colori)
    m.due('shin', 'giunto_ginocchio', (x - mezzo, piega - 2, -mezzo), (x + mezzo, piega + 2, mezzo), stoffa, colori)
    m.due('shin', 'stinco', (x - mezzo, 2, -mezzo), (x + mezzo, piega - 2, mezzo), stoffa, colori)
    m.due('foot', 'piede', (x - mezzo - 0.5, 0, -4), (x + mezzo + 0.5, 2, 2), cuoio, stivale, decora=suola)


# ---- il fabbro ----------------------------------------------------------------------------------------------------------

def fabbro():
    """Cinquant'anni, largo e pesante: calvo, la barba rossa a due trecce, gli occhialoni sulla fronte, il grembiule di cuoio e la mazza in spalla."""
    m = Creatura('blacksmith', {
        'pelvis': (0, 15, 0), 'torso': (0, 17, 0), 'head': (0, 28, 0), 'upper_arm': (-8.5, 25.5, 0), 'forearm': (-8.5, 21.5, 0), 'hand': (-8.5, 15.5, 0),
        'thigh': (-3, 15, 0), 'shin': (-3, 9, 0), 'foot': (-3, 2, 0), 'weapon': (8.5, 12.5, 0)}, {'weapon': 'hand_r'})
    p = COTTA

    m.cubo('pelvis', 'bacino', (-5.5, 13.5, -3), (5.5, 16.5, 3), stoffa, BRACHE)
    m.cubo('pelvis', 'cinta', (-7, 15, -5.5), (7, 17, 4.5), cuoio, CUOIO)
    m.cubo('pelvis', 'grembiule_vita', (-5.5, 11, -6.5), (5.5, 18, -5.5), cuoio, CUOIO, decora=insieme(orlo, tasca(1, 2, 4, 3)))
    m.cubo('pelvis', 'laccio_grembiule', (-7.5, 16.5, -6), (7.5, 17.5, 5), corda, MANICO, senza=('down',))
    m.due('pelvis', 'fiocco', (-2.5, 13, 4.5), (-0.5, 17, 5.5), cuoio, CUOIO, gira=(0, 0, -16), perno=(-0.5, 17, 5))
    # Le tenaglie infilate nella cinta, di dietro.
    for nome, x, g in (('tenaglia_1', 4, 10), ('tenaglia_2', 5, -10)):
        m.cubo('pelvis', nome, (x, 12, 4.5), (x + 1, 20, 5.5), metallo, NERO_FERRO, gira=(0, 0, g))
    m.cubo('pelvis', 'tenaglia_bocca', (4, 19.5, 3.5), (6, 21.5, 5.5), metallo, NERO_FERRO)
    m.cubo('pelvis', 'borsa', (-7.5, 12, 0), (-5.5, 16, 4), cuoio, GUANTI, decora=orlo)

    m.cubo('torso', 'pancia', (-6.5, 17, -5), (6.5, 24, 4), stoffa, CAMICIA)
    m.cubo('torso', 'petto', (-6, 24, -4), (6, 28, 3), stoffa, CAMICIA)
    m.cubo('torso', 'collo', (-2.5, 26.5, -2), (2.5, 28.5, 2), pelle, p, senza=('down',))
    m.cubo('torso', 'colletto', (-3, 28, -3.5), (3, 29, 2.5), stoffa, CAMICIA, senza=('down',))
    m.cubo('torso', 'grembiule_pancia', (-5, 18, -6), (5, 24, -5), cuoio, CUOIO, senza=('south',))
    m.cubo('torso', 'grembiule_petto', (-4, 24, -5), (4, 27, -4), cuoio, CUOIO, decora=tasca(2, 1, 4, 2))
    m.due('torso', 'bretella_davanti', (-5, 25.5, -4.5), (-3, 27.5, -2.5), cuoio, GUANTI)
    m.due('torso', 'bretella_spalla', (-5, 27.5, -4.5), (-3, 28.5, 3.5), cuoio, GUANTI)
    # Di dietro le bretelle s'incrociano.
    m.cubo('torso', 'bretella_dietro_1', (-1, 18, 3.5), (1, 28, 4.5), cuoio, GUANTI, gira=(0, 0, 24), perno=(0, 23, 4))
    m.cubo('torso', 'bretella_dietro_2', (-1, 18, 3), (1, 28, 4), cuoio, GUANTI, gira=(0, 0, -24), perno=(0, 23, 4))
    m.cubo('torso', 'bretella_anello', (-1.5, 21.5, 3.5), (1.5, 24.5, 4.5), metallo, RAME)

    m.cubo('head', 'cranio', (-4, 28, -4), (4, 36, 4), pelle, p, decora=insieme(occhi(4, ((1, 2), (6, 5)), ((0, 5), (7, 5)), aperti=False), segno((2, 1), (3, 1), (5, 2), lati=('south', 'up'), colore=p[2])))
    m.cubo('head', 'corona', (-4.5, 29.5, 0.5), (4.5, 32.5, 4.5), ciocche, BARBA, decora=ciocche_grigie(1, 6))
    m.due('head', 'basetta', (-4.5, 29.5, -2.5), (-3.5, 33.5, 0.5), ciocche, [GRIGIA[1], GRIGIA[2], GRIGIA[2], GRIGIA[3]])
    m.due('head', 'orecchio', (-5.5, 30.5, -0.5), (-4.5, 32.5, 1.5), pelle, p)
    m.cubo('head', 'cinghia_occhiali', (-4.5, 33.5, -4.5), (4.5, 34.5, 4.5), cuoio, GUANTI)
    m.due('head', 'occhiale', (-4, 33, -5), (-1, 36, -4), metallo, RAME, decora=lente)
    m.cubo('head', 'ponte_occhiali', (-1, 34, -5), (1, 35, -4), metallo, RAME)
    m.due('head', 'sopracciglio', (-3.5, 32, -5), (-0.5, 33, -4), ciocche, BARBA, gira=(0, 0, 8))
    m.cubo('head', 'naso', (-1, 29.5, -6), (1, 31.5, -4), pelle, [p[0], p[0], p[1], p[2]], decora=segno((0, 1), (1, 1), colore=T['terracotta'][1]))
    m.due('head', 'baffo', (-4, 28.5, -6), (0, 29.5, -5), ciocche, BARBA, gira=(0, 0, 10))
    m.cubo('head', 'barba', (-4.5, 26.5, -5.5), (4.5, 29.5, -1.5), ciocche, BARBA, decora=ciocche_grigie(1, 7))
    m.cubo('head', 'barba_bassa', (-3.5, 23.5, -7), (3.5, 27.5, -5), ciocche, BARBA, decora=ciocche_grigie(3))
    m.due('head', 'treccia', (-3, 20.5, -7.5), (-1, 23.5, -5.5), ciocche, BARBA, decora=orlo)
    m.due('head', 'anello_barba', (-3.5, 21, -8), (-0.5, 22, -5), metallo, RAME)
    m.togli('sopracciglio_l', 'sopracciglio_r', 'baffo_l', 'baffo_r')
    m.socket('socket_bocca', 'head', FACCIA[m.nome])

    braccia(m, 2, (stoffa, CAMICIA), (pelle, p), (pelle, p))
    m.due('upper_arm', 'manica', (-11, 23, -2.5), (-6, 28, 2.5), stoffa, CAMICIA)
    m.due('upper_arm', 'rimbocco', (-11.5, 21, -3), (-5.5, 23, 3), stoffa, CAMICIA, decora=orlo)
    m.due('forearm', 'bracciale', (-11, 16, -2.5), (-6, 19, 2.5), cuoio, CUOIO, decora=orlo)
    m.due('hand', 'guanto', (-11, 10.5, -2.5), (-6, 14.5, 2.5), cuoio, GUANTI)
    m.due('hand', 'pollice', (-7, 12, -3.5), (-5, 14, -1.5), cuoio, GUANTI)

    gambe(m, 2, BRACHE, GUANTI)
    m.due('shin', 'stivale', (-5.5, 2, -2.5), (-0.5, 6, 2.5), cuoio, GUANTI, decora=orlo, senza=('down',))
    m.due('foot', 'puntale', (-5.5, 0, -6), (-0.5, 2, -4), metallo, NERO_FERRO)
    # Il grembiule sotto la vita va con le cosce, come il gonnellino.
    m.due('thigh', 'grembiule', (-6, 6, -5), (0, 13, -4), cuoio, CUOIO, decora=orlo)

    # La mazza: il manico lungo, la testa di traverso, più alta che larga.
    m.cubo('weapon', 'manico', (8, 12, -18), (9, 13, 5), cuoio, MANICO)
    m.cubo('weapon', 'impugnatura', (7.5, 11.5, -3), (9.5, 13.5, 3), corda, CUOIO)
    m.cubo('weapon', 'mazza', (6.5, 9, -21), (10.5, 16, -17), metallo, NERO_FERRO)
    m.cubo('weapon', 'mazza_bocca', (6, 8, -21.5), (11, 10, -16.5), metallo, FERRO)
    m.cubo('weapon', 'mazza_penna', (6, 15, -21.5), (11, 17, -16.5), metallo, FERRO)
    m.animazioni = animazioni_fabbro(m)
    return m


def lente(lato, t, c):
    if lato == 'north':
        t.rett(1, 1, 1, 1, LENTE)
        t.rett(0, 0, 1, 1, c[0])


# ---- l'erborista ------------------------------------------------------------------------------------------------------------

def erborista():
    """Settant'anni, piccola e curva: il cappello di paglia a falda larga, lo scialle verde sul vestito viola, la gerla d'erbe in spalla e il bastone."""
    m = Creatura('herbalist', {
        'pelvis': (0, 13, 0), 'torso': (0, 15, 0), 'head': (0, 23.5, -2), 'upper_arm': (-6, 21, -0.5), 'forearm': (-6, 17, -0.5), 'hand': (-6, 12, -0.5),
        'thigh': (-2.5, 13, 0), 'shin': (-2.5, 8, 0), 'foot': (-2.5, 2, 0), 'weapon': (6, 9.5, -0.5)}, {'weapon': 'hand_r'})
    p = ANZIANA

    m.cubo('pelvis', 'gonna', (-5, 8.5, -4), (5, 14.5, 4), stoffa, VIOLA)
    m.cubo('pelvis', 'cinta', (-5.5, 14, -4.5), (5.5, 15, 4.5), corda, CUOIO)
    m.cubo('pelvis', 'grembiule', (-3, 8, -5), (3, 14, -4), stoffa, GREMBIULE, decora=tasca(1, 2, 4, 3))
    m.cubo('pelvis', 'borsello', (5, 10, -1.5), (7, 14, 2.5), cuoio, CUOIO, decora=orlo)
    m.due('thigh', 'orlo_gonna', (-6, 3.5, -4.5), (0, 10.5, 4.5), stoffa, VIOLA, decora=ricamo)
    m.due('thigh', 'orlo_grembiule', (-4, 4.5, -5.5), (0, 9.5, -4.5), stoffa, GREMBIULE, decora=orlo)

    m.cubo('torso', 'vita', (-4, 14.5, -2.5), (4, 17.5, 2.5), stoffa, VIOLA, senza=('down',))
    m.cubo('torso', 'petto', (-4.5, 17.5, -3.5), (4.5, 22.5, 2.5), stoffa, VIOLA)
    m.cubo('torso', 'collo', (-2, 22.5, -3.5), (2, 24.5, 0.5), pelle, p)
    m.cubo('torso', 'scialle', (-7, 20.5, -4), (7, 23.5, 4), stoffa, SCIALLE, decora=frange)
    m.cubo('torso', 'scialle_punta', (-3, 17.5, -5), (3, 21.5, -4), stoffa, SCIALLE, decora=frange)
    m.cubo('torso', 'scialle_nodo', (-1.5, 19, -6), (1.5, 21, -4), metallo, RAME, senza=('south',))
    # La gerla, piena.
    m.cubo('torso', 'gerla', (-4, 13, 4), (4, 22, 9), vimini, VIMINI)
    m.cubo('torso', 'gerla_orlo', (-4.5, 21, 3.5), (4.5, 23, 9.5), corda, MANICO)
    m.due('torso', 'spallaccio', (-5, 19, -4.5), (-4, 24, 4.5), cuoio, CUOIO, senza=('down', 'south'))
    for i, (x, y, z, alto, g, toni_) in enumerate(((-3.5, 22, 4.5, 5, (6, 0, 14), FOGLIE), (0.5, 22, 5.5, 6, (-6, 0, -8), SALVIA), (-1.5, 22, 6.5, 4, (-14, 0, 4), FOGLIE), (2, 22, 4, 4, (8, 0, -22), FOGLIE))):
        m.cubo('torso', f'erba_{i + 1}', (x, y, z), (x + 2, y + alto, z + 2), stoffa, toni_, gira=g, perno=(x + 1, y, z + 1))
        fiore = (LAVANDA, CALENDULA, LAVANDA, CANUTA)[i]
        m.cubo('torso', f'fiore_{i + 1}', (x - 0.5, y + alto - 1, z - 0.5), (x + 2.5, y + alto + 1, z + 2.5), stoffa, fiore, gira=g, perno=(x + 1, y, z + 1))

    m.cubo('head', 'cranio', (-3.5, 23.5, -6), (3.5, 30.5, 1), pelle, p, decora=occhi(3, ((1, 2), (5, 4)), ((0, 4), (6, 4), (1, 6), (5, 6)), aperti=False))
    m.cubo('head', 'capelli', (-4, 25, -2), (4, 30, 2), ciocche, CANUTA)
    m.due('head', 'ciuffo', (-4, 26, -5), (-3, 30, -2), ciocche, CANUTA, decora=orlo)
    m.cubo('head', 'crocchia', (-2, 24.5, 1.5), (2, 27.5, 4.5), ciocche, CANUTA)
    m.cubo('head', 'naso', (-1, 25.5, -8), (1, 27.5, -6), pelle, [p[0], p[0], p[1], p[2]], decora=segno((0, 1), (1, 1), colore=p[2]))
    m.due('head', 'gota', (-3, 25, -6.5), (-1, 26, -5.5), pelle, [p[2], p[2], p[2], p[3]])
    m.due('head', 'sopracciglio', (-3, 28, -7), (-1, 29, -6), ciocche, CANUTA, gira=(0, 0, 10))
    m.togli('sopracciglio_l', 'sopracciglio_r')
    m.socket('socket_bocca', 'head', FACCIA[m.nome])
    # Il cappello, alzato sul davanti: da sotto la falda il viso si vede.
    cappello = {'gira': (8, 0, 0), 'perno': (0, 30, -2.5)}
    m.cubo('head', 'falda', (-7.5, 29.5, -10), (7.5, 30.5, 5), stoffa, PAGLIA, decora=giri_di_paglia, **cappello)
    m.cubo('head', 'coppa', (-4, 30.5, -6.5), (4, 33.5, 1.5), stoffa, PAGLIA, **cappello)
    m.cubo('head', 'nastro', (-4.5, 30.5, -7), (4.5, 31.5, 2), stoffa, SCIALLE, **cappello)
    m.cubo('head', 'punta', (-2.5, 33, -4.5), (2.5, 36, 0.5), stoffa, PAGLIA, gira=(-6, 0, 10), perno=(0, 33, -2))
    m.cubo('head', 'punta_piegata', (-3.5, 35, -3.5), (-0.5, 37, -0.5), stoffa, PAGLIA, gira=(-12, 0, 34), perno=(-1, 35, -2))
    for i, (x, fiore) in enumerate(((2.5, LAVANDA), (4.5, CALENDULA))):
        m.cubo('head', f'fiore_cappello_{i + 1}', (x, 31 + i * 0.5, -8 + i), (x + 2, 33 + i * 0.5, -6 + i), stoffa, fiore, gira=(0, 20, 12))
    m.cubo('head', 'foglia_cappello', (3, 32, -6.5), (5, 35, -5.5), stoffa, FOGLIE, gira=(0, 20, -24))

    braccia(m, 1.5, (stoffa, VIOLA), (pelle, p), (stoffa, VIOLA))
    m.due('forearm', 'manica_larga', (-8.5, 12.5, -3), (-3.5, 15.5, 2), stoffa, VIOLA, decora=insieme(ricamo, buio_dentro))
    m.due('hand', 'mano', (-7.5, 8, -2), (-4.5, 11, 1), pelle, p)
    m.due('hand', 'pollice', (-5.5, 9.5, -3), (-4.5, 11.5, -2), pelle, p)
    gambe(m, 1.5, CUOIO, CUOIO)
    m.due('foot', 'punta_scarpa', (-4.5, 0, -6), (-0.5, 2, -4), cuoio, CUOIO)

    # Il mazzetto appena colto, nella mano sinistra.
    m.cubo('hand_l', 'gambi', (-6.5, 9, -4.5), (-5.5, 10, 1.5), corda, FOGLIE, senza=('north',))
    m.cubo('hand_l', 'mazzetto', (-7.5, 8, -7.5), (-4.5, 11, -4.5), stoffa, SALVIA)
    m.cubo('hand_l', 'mazzetto_fiori', (-7, 8.5, -9.5), (-5, 10.5, -7.5), stoffa, LAVANDA)
    m.cubo('hand_l', 'mazzetto_fiore', (-8, 9.5, -8.5), (-6, 11.5, -6.5), stoffa, LAVANDA)

    # Il bastone è lungo −Z, di traverso alla mano: col gomito piegato sta in piedi. In cima è nodoso, con un mazzo appeso e un'ampolla.
    m.cubo('weapon', 'bastone', (5.5, 9, -17), (6.5, 10, 13), cuoio, NODOSO)
    m.cubo('weapon', 'bastone_nodo', (5, 8.5, -19), (7, 10.5, -16), cuoio, NODOSO)
    m.cubo('weapon', 'bastone_ricciolo', (5.5, 5, -20.5), (6.5, 10, -18.5), cuoio, NODOSO)
    m.cubo('weapon', 'bastone_punta', (5.5, 4, -18.5), (6.5, 6, -16.5), cuoio, NODOSO)
    m.cubo('weapon', 'erbe_appese', (5, 4, -16.5), (7, 7, -12.5), stoffa, FOGLIE)
    m.cubo('weapon', 'fiori_appesi', (4.5, 3.5, -13), (7.5, 6.5, -11), stoffa, LAVANDA)
    m.animazioni = animazioni_erborista(m)
    return m


def ricamo(lato, t, c):
    """Una riga chiara sopra l'orlo scuro."""
    orlo(lato, t, c)
    if lato in ('north', 'south', 'east', 'west'):
        t.rett(0, t.h - 2, t.w, 1, T['ricamo'][0])


def frange(lato, t, c):
    if lato in ('north', 'south', 'east', 'west'):
        for x in range(0, t.w, 2):
            t.punto(x, t.h - 1, c[3])


def buio_dentro(lato, t, c):
    """Dentro la manica non arriva luce."""
    if lato == 'down':
        t.rett(0, 0, t.w, t.h, c[3])


# ---- pose e mani ------------------------------------------------------------------------------------------------------------

def con_mano(m, c, lato, punto, meta, peso=0.02):
    """I comandi `c` col braccio che porta `punto` (dato a riposo, sulla mano o su ciò che tiene) a `meta` nel mondo: spalla e gomito si muovono del
    minimo che basta. Se è lontano ci va vicino."""
    osso, (sx, sy, sz), (gx, gy, gz) = f'hand_{lato}', c[f'braccio_{lato}'], c[f'gomito_{lato}']
    da = [sx, sy, sz, gx]

    def prova(v):
        return {**c, f'braccio_{lato}': tuple(v[:3]), f'gomito_{lato}': (v[3], gy, gz)}

    def errore(v):
        r, p = m.mondo(m.ossa(prova(v)))[osso]
        fuori = max(0.0, angolo(v[:3]) - 86) * 0.2, max(0.0, v[3] - 87) * 0.5, max(0.0, 2 - v[3]) * 0.5
        return [*meno(piu(p, gira(r, meno(punto, m.perni[osso]))), meta), *(peso * (a - b) for a, b in zip(v, da)), *fuori]
    v = list(da)
    for _ in range(25):
        e = errore(v)
        j = [[(a - b) / 0.1 for a, b in zip(errore([w + 0.1 * (i == k) for k, w in enumerate(v)]), e)] for i in range(4)]
        passo = risolvi([[sum(a * b for a, b in zip(j[p], j[q])) + 1e-4 * (p == q) for q in range(4)] for p in range(4)], [-sum(a * b for a, b in zip(j[p], e)) for p in range(4)])
        quanto = min(1.0, 10 / max(1e-9, *map(abs, passo)))
        v = [a + quanto * b for a, b in zip(v, passo)]
        if max(map(abs, passo)) < 0.01:
            break
    return prova(v)


def risolvi(a, b):
    """Un sistema piccolo, con Gauss."""
    n, a = len(b), [[*riga, v] for riga, v in zip(a, b)]
    for i in range(n):
        k = max(range(i, n), key=lambda j: abs(a[j][i]))
        a[i], a[k] = a[k], a[i]
        for j in range(n):
            if j != i:
                q = a[j][i] / a[i][i]
                a[j] = [x - q * y for x, y in zip(a[j], a[i])]
    return [a[i][n] / a[i][i] for i in range(n)]


# ---- animazioni: il fabbro --------------------------------------------------------------------------------------------------

# La mazza sta di traverso alla mano: col gomito chiuso e il polso alzato il manico torna indietro e poggia sulla spalla.
FERMO_F = {
    'bacino': (0, -0.5, 0, -2, 6, 0), 'busto': (-1, 2, 0), 'testa': (2, -8, 0),
    'braccio_l': (4, 0, -13), 'gomito_l': (24, 0, 0), 'mano_l': (0, 0, 0), 'braccio_r': (32, 0, 6), 'gomito_r': (84, 0, 0), 'mano_r': (46, 0, 0),
    'piede_l': (-1.2, 0, -1.6, 0, 12), 'piede_r': (1.2, 0, 1.2, 0, -20)}


def animazioni_fabbro(m):
    b, n = FERMO_F, 144
    # La mano sinistra sulla barba: a riposo è a (-8.5, 12, 0).
    mano, alto, basso = (-8.5, 12, 0), (-4.2, 25.0, -11.8), (-4.8, 21.0, -12.0)
    su = pista([(62, (0,)), (80, (1,)), (116, (1,)), (136, (0,))])
    liscia = pista([(78, (0,)), (90, (1,)), (100, (0,)), (114, (1,))])

    def lavora(i):
        """Sbuffa, si fa saltare due volte la mazza sulla spalla, poi si liscia la barba."""
        f = i / n
        fiato, colpetto, alza = 0.5 - 0.5 * math.cos(3 * math.tau * f), scossa(f, 0.16, 0.055) + 0.6 * scossa(f, 0.26, 0.05), su(i)[0]
        c = {k: list(v) for k, v in b.items()}
        c['bacino'][1] -= 0.25 * fiato + 0.25 * scossa(f, 0.2, 0.05) + 0.15 * scossa(f, 0.3, 0.05)
        c['busto'][0] -= 1.5 * fiato
        c['testa'][0] += 1.2 * fiato - 3 * alza
        c['testa'][1] += 14 * math.sin(math.tau * f) * (1 - alza) + 4 * alza
        c['braccio_r'][0] += 3 * colpetto
        c['mano_r'][0] -= 11 * colpetto
        c = {k: tuple(v) for k, v in c.items()}
        if alza > 0:
            sale = con(c, braccio_l=(77.6, -22.8, -19.4), gomito_l=(40.9, 0, 0), mano_l=(-8.8, 0, 22.4))
            sale = con_mano(m, sale, 'l', mano, creature.mischia(alto, basso, liscia(i)[0]))
            c.update({k: creature.mischia(c[k], sale[k], alza) for k in ('braccio_l', 'gomito_l', 'mano_l')})
        return m.ossa(c)

    passo = Passo(21.0, 0.6, -5.2, -22.0, 1.4)

    def marcia(onda, su):
        return {'bacino': (0, -0.75 + 0.25 * su, 0, -5, -6 * onda, 2.5 * onda), 'busto': (-3, 5 * onda, -2 * onda), 'testa': (6, 1 * onda, 0),
                'braccio_l': (4 - 24 * onda, 0, -14), 'gomito_l': (30 - 10 * onda, 0, 0), 'mano_l': (0, 0, 0),
                'braccio_r': (36 + 3 * onda, 0, 6), 'gomito_r': (84, 0, 0), 'mano_r': (47 + 2 * su, 0, 0)}

    # L'attacco: la mazza lascia la spalla, sale sopra la testa e cala davanti, col peso dietro.
    carica = con(b, bacino=(0.6, -0.9, 1.6, 5, -16, 0), busto=(6, -8, 0), testa=(-6, 18, 0), braccio_r=(80, -16, 4), gomito_r=(64, 0, 0), mano_r=(18, 0, 0),
                 braccio_l=(48, 0, -8), gomito_l=(36, 0, 0))
    tiene = con(carica, bacino=(0.6, -1.1, 2.2, 8, -20, 0), busto=(8, -9, 0), gomito_r=(70, 0, 0), mano_r=(24, 0, 0))
    colpo = con(b, bacino=(-0.4, -2.0, -4.2, -24, 14, 0), busto=(-10, 8, 0), testa=(22, -12, 0), braccio_r=(62, 0, -2), gomito_r=(10, 0, 0), mano_r=(-34, 0, 0),
                braccio_l=(-20, 0, -28), gomito_l=(46, 0, 0), piede_l=(-1.2, 0, -7.2, 0, 6), piede_r=(1.2, 0, 1.6, -18, -14))
    fondo = con(colpo, bacino=(-0.4, -2.3, -4.6, -27, 16, 0), testa=(24, -10, 0), braccio_r=(52, 0, -2), gomito_r=(9, 0, 0), mano_r=(-36, 0, 0))
    leva = con(b, bacino=(0, -1.0, -1.2, -8, 4, 0), braccio_r=(58, -6, 6), gomito_r=(66, 0, 0), mano_r=(10, 0, 0))
    attacca = m.film([(0, '', b), (10, 'dolce', carica), (16, 'dolce', tiene), (20, 'parte', colpo), (22, 'arriva', fondo), (27, 'dritta', fondo), (36, 'dolce', leva), (45, 'dolce', b)])

    # Muore: cade di schiena come un albero, e la mazza gli scivola via. La posa a terra viene da una ricerca sulle quote: chi cambia un cubo la rifà.
    steso = con(b, collo=(0, 0.3, -1.86), bacino=(0, -9.34, 8, 90, 3, 2), busto=(6, 1, 0), testa=(0, 16, 3), spalla_l=ZERO, spalla_r=ZERO,
                gamba_l=(6, -9.6, -3.8, -29.9, 0, 0, -20.8, 0, -14), gamba_r=(-4, 21.8, 14.4, -12.7, 0, 0, -14.9, 6.1, 0),
                braccio_l=(-18, -0.3, -37.3), gomito_l=(15.1, 0, 0), mano_l=(-6.5, 0, -2.8), braccio_r=(-25.5, -21.8, 62.3), gomito_r=(16.9, 0, 0), mano_r=(-3.1, 0, 0))
    del steso['piede_l'], steso['piede_r']
    g, p = b['bacino'], steso['bacino']
    muore = m.crollo(b, steso, {
        'bacino': accanto(schianto(0, 20, g[:1], p[:1]), pista([(0, g[1:2]), (7, (-1.6,)), (15, (-4.4,)), (22, p[1:2])]), schianto(0, 22, g[2:3], p[2:3], 1.3), schianto(0, 22, g[3:4], p[3:4], 1.8),
                          pista([(0, g[4:]), (22, p[4:])])),
        'busto': pista([(0, b['busto']), (8, (-11, 2, 0)), (15, (-9, 2, 0)), (22, steso['busto'])]),
        'testa': pista([(0, b['testa']), (8, (-8, -2, 0)), (19, (-18, 8, 2)), (29, steso['testa'])]),
        'collo': pista([(0, ZERO), (8, ZERO), (21, steso['collo'])]), 'spalla_l': lambda i: ZERO, 'spalla_r': lambda i: ZERO,
        'braccio_l': pista([(0, b['braccio_l']), (10, (30, 0, -26)), (19, (22, 6, -46)), (30, steso['braccio_l'])]),
        'braccio_r': pista([(0, b['braccio_r']), (9, (40, 0, 22)), (18, (18, -10, 46)), (29, steso['braccio_r'])]),
        'gomito_l': pista([(0, b['gomito_l']), (10, (20, 0, 0)), (20, (42, 0, 0)), (32, steso['gomito_l'])]),
        'gomito_r': pista([(0, b['gomito_r']), (10, (62, 0, 0)), (20, (40, 0, 0)), (31, steso['gomito_r'])]),
        'mano_l': pista([(0, b['mano_l']), (10, (-20, 0, 0)), (22, (20, 0, 0)), (34, steso['mano_l'])]),
        'mano_r': pista([(0, b['mano_r']), (11, (4, 0, 0)), (22, (18, 0, 0)), (33, steso['mano_r'])])},
        {'l': accanto(pista([(2, (0, 0)), (22, (1, 1))]), lambda i: (0,)), 'r': accanto(pista([(4, (0, 0)), (22, (1, 1))]), lambda i: (0,))}, 42)
    lascia(m, muore, 8, (22.0, 2.0))
    return [('idle', [lavora(i) for i in range(n + 1)], 'loop'), ('walk', cammina(m, 27, passo, 0.2, marcia), 'loop'), ('attack', attacca, 'once'), ('death', muore, 'hold')]


# ---- animazioni: l'erborista --------------------------------------------------------------------------------------------------

FERMO_E = {
    'bacino': (0, -0.4, 0, -9, 0, 0), 'busto': (-12, 0, 0), 'testa': (17, 0, 0),
    'braccio_l': (22, 0, -8), 'gomito_l': (58, 0, 0), 'mano_l': (8, 0, 0), 'braccio_r': (40, -28, 12), 'gomito_r': (60, 0, 0), 'mano_r': (10, 0, 0),
    'piede_l': (-0.6, 0, -1.2, 0, 8), 'piede_r': (0.6, 0, 0.8, 0, -12)}
PUNTALE = 13.0     # quanto il piede del bastone è più avanti dello zero, in z, a riposo


def pianta(m, o, punta):
    """Mette il piede del bastone in `punta` e lo fa passare per la mano, che ci scorre sopra."""
    r, p = m.mondo(o)['hand_r']
    presa = piu(p, gira(r, meno(m.perni['weapon'], m.perni['hand_r'])))
    # Il giro più corto che porta l'asse del bastone, come sta nella mano, sulla retta fra la punta e la mano.
    asse, d = gira(r, (0, 0, -1)), meno(presa, punta)
    lungo = math.hypot(*d)
    d = tuple(v / lungo for v in d)
    w = per(fra(asse, d), r)
    dove = piu(punta, [v * (PUNTALE - m.perni['weapon'][2]) for v in d])
    o['weapon'] = {'rotation': vicini(gradi(per(inversa(r), w)), ZERO), 'position': meno(gira(inversa(r), meno(dove, p)), meno(m.perni['weapon'], m.perni['hand_r']))}
    return o


def fra(a, b):
    """Il giro più corto che porta il versore `a` su `b`."""
    v, c = (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]), sum(x * y for x, y in zip(a, b))
    k = 1 / (1 + c)
    return ((c + k * v[0] ** 2, k * v[0] * v[1] - v[2], k * v[0] * v[2] + v[1]), (k * v[0] * v[1] + v[2], c + k * v[1] ** 2, k * v[1] * v[2] - v[0]),
            (k * v[0] * v[2] - v[1], k * v[1] * v[2] + v[0], c + k * v[2] ** 2))


def animazioni_erborista(m):
    b, n = FERMO_E, 132
    fermo_qui = (9.5, 0.15, -8.5)     # dove il bastone tocca terra
    su = pista([(34, (0,)), (54, (1,)), (88, (1,)), (112, (0,))])
    fiuta = pista([(52, (0,)), (60, (1,)), (68, (0,)), (77, (1,)), (88, (0,))])
    fiori = (-6, 9.5, -9.5)

    def lavora(i):
        """Respira, guarda il mazzetto, se lo porta al naso e lo annusa due volte; il bastone resta piantato."""
        f = i / n
        fiato, alza = 0.5 - 0.5 * math.cos(2 * math.tau * f), su(i)[0]
        c = {k: list(v) for k, v in b.items()}
        c['bacino'][1] -= 0.18 * fiato
        c['busto'][0] -= 1.2 * fiato * (1 - alza) - 1.5 * fiuta(i)[0] * alza
        c['testa'][0] += 1.0 * fiato - 3 * alza + 3 * fiuta(i)[0]
        c['testa'][1] += 12 * math.sin(math.tau * f) * (1 - alza) + 8 * alza
        c['testa'][2] += 5 * alza
        c = {k: tuple(v) for k, v in c.items()}
        if alza > 0:
            r, p = m.mondo(m.ossa(c))['head']
            naso = piu(p, gira(r, meno((-1.0, 25.4, -9.2 + 0.6 * fiuta(i)[0]), m.perni['head'])))
            sale = con_mano(m, con(c, braccio_l=ANNUSA[0], gomito_l=ANNUSA[1], mano_l=ANNUSA[2]), 'l', fiori, naso)
            c.update({k: creature.mischia(c[k], sale[k], alza) for k in ('braccio_l', 'gomito_l', 'mano_l')})
        return pianta(m, m.ossa(c), fermo_qui)

    passo, punta = Passo(14.0, 0.62, -3.6, -16.0, 0.9), Passo(14.0, 0.5, -12.0, 0.0, 2.2)
    giro = 27

    def marcia(onda, su):
        return {'bacino': (0, -0.55 + 0.15 * su, 0, -11, -4 * onda, 2 * onda), 'busto': (-12, 3 * onda, -2 * onda), 'testa': (19, 1 * onda, 0),
                'braccio_l': (24 - 8 * onda, 0, -8), 'gomito_l': (56, 0, 0), 'mano_l': (8, 0, 0),
                'braccio_r': (38 + 12 * onda, -28, 12), 'gomito_r': (60 - 6 * onda, 0, 0), 'mano_r': (10, 0, 0)}
    cammino = cammina(m, giro, passo, 0.0, marcia)
    for i, o in enumerate(cammino):
        y, z, _ = punta.piede(i / giro)      # insieme al piede sinistro
        pianta(m, o, (9.5, y + 0.15, z))

    # L'attacco: alza il bastone con un colpo di reni e lo cala. La presa resta quella di `idle`.
    alza = con(b, bacino=(0.4, -0.4, 1.0, 0, -18, 0), busto=(0, -10, 0), testa=(4, 20, 0), braccio_r=(76, -30, 10), gomito_r=(56, 0, 0), mano_r=(0, 0, 0), braccio_l=(40, 0, -14))
    tiene = con(alza, bacino=(0.4, -0.5, 1.5, 3, -21, 0), busto=(3, -11, 0), gomito_r=(62, 0, 0), mano_r=(6, 0, 0))
    colpo = con(b, bacino=(-0.3, -1.0, -3.0, -18, 14, 0), busto=(-11, 8, 0), testa=(24, -14, 0), braccio_r=(66, -26, 14), gomito_r=(14, 0, 0), mano_r=(-20, 0, 0),
                braccio_l=(-10, 0, -26), gomito_l=(50, 0, 0), piede_l=(-0.6, 0, -5.0, 0, 4), piede_r=(0.6, 0, 1.2, -14, -10))
    fondo = con(colpo, bacino=(-0.3, -1.2, -3.3, -21, 16, 0), testa=(26, -12, 0), braccio_r=(58, -26, 14), gomito_r=(12, 0, 0), mano_r=(-22, 0, 0))
    attacca = m.film([(0, '', b), (9, 'dolce', alza), (14, 'dolce', tiene), (18, 'parte', colpo), (20, 'arriva', fondo), (25, 'dritta', fondo), (32, 'dolce', con(b, bacino=(0, -0.6, -1.4, -10, 4, 0), braccio_r=(58, -26, 14), gomito_r=(52, 0, 0), mano_r=(4, 0, 0))), (40, 'dolce', b)])

    # Muore: le cedono le ginocchia e si accascia in avanti, il cappello a terra e la gerla sopra; il bastone cade di lato.
    steso = con(b, collo=(0, 0.3, 0), bacino=(0, -7.8, -11, -89, -2, 0), busto=(9, 1, 0), testa=(20, 11, 3), spalla_l=ZERO, spalla_r=ZERO,
                gamba_l=(-6, -1.2, -10, -1, 0, 0, -1.4, -4.7, -0.6), gamba_r=(-8.7, 16.4, 13.8, -1, 0, 0, -6.6, -3.5, 6.5),
                braccio_l=(-14, -20, -68), gomito_l=(22, 0, 0), mano_l=(-53.9, 0, 0.8), braccio_r=(-5, -7.8, 70), gomito_r=(25, 0, 0), mano_r=(6.4, 0, -0.7))
    del steso['piede_l'], steso['piede_r']
    g, p = b['bacino'], steso['bacino']

    gira_piede = pista([(10, (0,)), (18, (0.4,)), (23, (1,))])

    def gamba_di(c):
        """Dalla caviglia (la media delle due) all'anca: dove sta la caviglia, quanto è inclinato il piede, quanto è lunga la retta e che angolo fa."""
        o = m.ossa(c)
        mondo = m.mondo(o)
        z = sum(mondo[f'foot_{q}'][1][2] for q in 'lr') / 2
        y = sum(mondo[f'foot_{q}'][1][1] for q in 'lr') / 2
        inclina = sum(sum(o[x + q]['rotation'][0] for x in ('thigh_', 'shin_', 'foot_')) + o['pelvis']['rotation'][0] for q in 'lr') / 2
        dy, dz = mondo['pelvis'][1][1] - y, mondo['pelvis'][1][2] - z
        return z, y - m.rialzo(inclina), inclina, math.hypot(dy, dz), math.atan2(-dz, dy)
    qui, la = gamba_di(b), gamba_di(steso)

    def ribalta(i):
        """Il corpo gira attorno ai piedi, sempre più svelto, coi ginocchi che cedono un poco."""
        quanto = min(1.0, i / 23) ** 1.8
        z, y, _, lungo, a = creature.mischia(qui, la, quanto)
        y += m.rialzo(creature.mischia(qui, la, gira_piede(i)[0])[2])
        tende = 1 - (1 - quanto) ** 2     # i ginocchi si stendono prima che arrivi a terra
        lungo = qui[3] + (la[3] - qui[3]) * tende - 0.3 * math.sin(math.pi * tende)
        return (p[0] * quanto, y + lungo * math.cos(a) - m.perni['pelvis'][1], z - lungo * math.sin(a), *creature.mischia(g[3:], p[3:], quanto))
    muore = m.crollo(b, steso, {
        'bacino': lambda i: ribalta(i),
        'busto': pista([(0, b['busto']), (14, (-9, 1, 0)), (22, steso['busto'])]),
        'testa': pista([(0, b['testa']), (6, (10, 8, 2)), (22, steso['testa'])]),
        'collo': pista([(0, ZERO), (10, ZERO), (22, (0, 0.3, 1.2)), (29, steso['collo'])]), 'spalla_l': lambda i: ZERO, 'spalla_r': lambda i: ZERO,
        'braccio_l': pista([(0, b['braccio_l']), (9, (26, 0, -30)), (20, (-8, -14, -74)), (31, steso['braccio_l'])]),
        'braccio_r': pista([(0, b['braccio_r']), (9, (34, 0, 34)), (20, (-2, 0, 80)), (30, steso['braccio_r'])]),
        'gomito_l': pista([(0, b['gomito_l']), (12, (46, 0, 0)), (32, steso['gomito_l'])]),
        'gomito_r': pista([(0, b['gomito_r']), (12, (40, 0, 0)), (32, steso['gomito_r'])]),
        'mano_l': pista([(0, b['mano_l']), (10, (-20, 0, 0)), (21, (-56, 0, 0)), (33, steso['mano_l'])]),
        'mano_r': pista([(0, b['mano_r']), (12, (-14, 0, 0)), (24, (8, 0, 0)), (34, steso['mano_r'])])},
        {'l': accanto(lambda i: (min(1.0, i / 23) ** 1.8,), gira_piede, lambda i: (0,)),
         'r': accanto(lambda i: (min(1.0, i / 23) ** 1.8,), gira_piede, lambda i: (0,))}, 42)
    # Quando la gonna tocca, le gambe si stendono nella posa finale: cercando il ginocchio da un campione all'altro qui la soluzione salterebbe.
    gambe_a_terra, ultima = [f'{o}_{q}' for o in ('thigh', 'shin', 'foot') for q in 'lr'], m.ossa(steso)
    for i in range(20, len(muore)):
        for o in gambe_a_terra:
            muore[i][o] = {'rotation': creature.mischia(muore[19][o]['rotation'], ultima[o]['rotation'], min(1.0, (i - 19) / 4))}
        x, _, z = muore[i]['pelvis']['position']
        muore[i]['pelvis']['position'] = x, ribalta(i)[1], z
        sotto = m.basso(muore[i], lambda o: not o.startswith(('weapon', 'forearm', 'hand', 'upper')))
        muore[i]['pelvis']['position'] = x, ribalta(i)[1] - min(0.0, sotto), z
    riposo = lavora(0)['weapon']
    for o in attacca + muore:
        o['weapon'] = dict(riposo)
    for o in muore[:6]:
        pianta(m, o, fermo_qui)
    lascia(m, muore, 5, (16.0, -6.0))
    return [('idle', [lavora(i) for i in range(n + 1)], 'loop'), ('walk', cammino, 'loop'), ('attack', attacca, 'once'), ('death', muore, 'hold')]


ANNUSA = (51.3, 1.8, -14.1), (39.5, 0, 0), (13, -15.4, 13.8)     # vicino a questa, il braccio non entra nel petto


# ---- le misure ----------------------------------------------------------------------------------------------------------------

def controlla(m):
    guai, metri, film = misure(m), 0.75 / 16, {n: p for n, p, _ in m.animazioni}
    for nome in ('attack', 'death'):
        for quando, posa in (('comincia', film[nome][0]), ('finisce', film['attack'][-1])):
            if max(math.dist(posa[o].get(c, ZERO), film['idle'][0][o].get(c, ZERO)) for o in m.padri for c in ('rotation', 'position')) > 0.01:
                guai.append(f'{nome}: non {quando} nella posa di idle')
    punta = [m.basso(p, lambda o: o == 'weapon') for p in film['idle']]
    print(f'     idle: arma da terra {min(punta) * metri:.2f}…{max(punta) * metri:.2f} m')
    for i in range(0, len(film['attack']), 2):
        x, y, z = zip(*(v for _, n, otto in m.vertici(film['attack'][i], lambda o: o == 'weapon') if n in ('mazza', 'bastone_nodo') for v in otto))
        print(f'     attack {i} ({i / FPS:.2f} s): la testa dell’arma alta {min(y) * metri:.2f}…{max(y) * metri:.2f}, avanti {-min(z) * metri:.2f}, di lato {sum(x) / len(x) * metri:.2f} m')
    for lato in 'lr':
        print(f'     walk, suola {lato}:', *(f'{m.basso(p, lambda o: o == "foot_" + lato):.1f}' for p in film['walk']))
    return guai


MERCANTI = (fabbro, erborista)

if __name__ == '__main__':
    leggi = argparse.ArgumentParser(description='Disegna il fabbro e l’erborista.')
    leggi.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    solo_misure, guai = leggi.parse_args().misure, []
    for fai in MERCANTI:
        modello = fai()
        if solo_misure:
            guai += [f'{modello.nome}, {g}' for g in controlla(modello)]
        else:
            modello.scrivi()
            print(modello.nome, 'scritto')
    if not solo_misure:
        tavolozza(NUOVI)
    print(*guai, sep='\n')
    sys.exit(bool(guai))
