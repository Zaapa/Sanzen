"""Disegna il Re dei Lumi (SNZ-5), il boss del primo dungeon, in gioco/asset/modelli: `goblin_king`, modello, texture e animazioni.

La figura è quella scelta dalla persona fra le due proposte di genera_boss.py. Qui ci vanno sopra i socket dei tagli, le fiamme che si alzano e le
animazioni. Oltre alle 15 ossa: `ear_l`, `ear_r`, `weapon` (il lampione), `crown`, `cloak`, e `flames` e `blaze`, le fiamme delle candele e le lingue
che a riposo stanno nascoste dentro la cera. Vetro e fiamme hanno una texture loro, `_luce_emissivo`: il colore lo cambia la scena.

Il lampione si muove nel mondo, e il braccio destro lo segue; mantello e corona seguono il corpo in ritardo.

    python prova/genera_re.py                     scrive il .bbmodel, i PNG e i colori nuovi della tavolozza
    python prova/genera_re.py --misure            controlla e stampa ingombri, limiti, passi, mani e istanti, senza scrivere
    python prova/genera_re.py --guarda CARTELLA   scrive boss_finale e boss_colori, da aprire fuori dal gioco

Solo libreria standard. Chi lo ritocca in Blockbench non lancia più questo script, se no lo riscrive. Dopo: strumenti/verifica_modelli --correggi.
"""
import argparse
import copy
import math
import os
import sys

import creature
from creature import CARTELLA, FPS, ZERO, Passo, accanto, angolo, dentro, gira, matrice, meno, misure, piu, pista, schianto
from foglio_vestiti import leggi_png
from genera_ambienti import Toppa, scrivi_png
from genera_boss import FERMO_B, FIAMMA, NUOVI, appoggia, attraversano, da_aprire, in_fila, re_dei_lumi
from genera_goblin import TAGLIO, cammina, con, lascia, scossa, tagli, tavolozza

NOME = 'goblin_king'
creature.SUOLA = -11.0, 3.0     # dalla punta della scarpa al tacco

# Dove sta il lampione quando è piantato: i gradi, e il punto del palo che la mano stringe.
POSATO = (86, 0, -4), (18, 30.2, -19.5)
FALCIA, EDITTO = (28, 37), (17, 39)     # campioni: quando la lanterna comincia e finisce di spazzare; il colpo a terra e l'effetto


def re():
    m = re_dei_lumi()
    m.nome = NOME
    m.padri.update(flames='crown', blaze='crown')
    m.perni.update(flames=m.perni['crown'], blaze=m.perni['crown'])
    # Le lingue stanno dentro le candele: quattro unità più giù, una dritta e una girata di 45 gradi.
    for i, (x, z, alta) in enumerate(((0, -9, 6), (-4, -13, 3), (4, -13, 4), (-4, -5, 4), (4, -5, 3))):
        cima = 59.5 + alta
        m.acceso('blaze', f'lingua_{i + 1}', (x - 1, cima - 4, z - 1), (x + 1, cima, z + 1), FIAMMA, senza=('up', 'down'))
        m.acceso('blaze', f'lingua_storta_{i + 1}', (x - 1, cima - 4.5, z - 1), (x + 1, cima - 0.5, z + 1), FIAMMA, senza=('down',), gira=(0, 45, 0), perno=(x, cima - 3, z))
    m.cubi = [('flames' if c['name'].startswith('fiammella') else o, c) for o, c in m.cubi]
    luce = {id(f) for _, c in m.cubi if c['name'].startswith(('fiammella', 'lingua', 'lanterna_luce')) for f in c['faces'].values()}
    m.luce, m.accese, m.lato_acceso = [v for v in m.accese if id(v[1]) in luce], [v for v in m.accese if id(v[1]) not in luce], 16

    tagli(m, spalla=(-7, 44, -0.5), petto=(-7, 44, -0.5), gomito=(-9, 33.5, -0.5), ginocchio=(-3.5, 17, 0), collo=(0, 51, -4), nuca=(0, 49, -6),
          orecchio=((-5, 54, -8), (-4.5, 52.5, -8.5), (0, 24, -26)))
    m.socket('socket_corona', 'head', (0, 58, -9))
    m.socket('socket_lanterna', 'weapon', (9, 13.5, -36))
    return m


# ---- dal corpo alle cose che porta ---------------------------------------------------------------------------------------

class Ferma:
    """Una posa già fatta, vista come la creatura che `appoggia` sa muovere: cambia solo il braccio destro."""

    def __init__(self, m, posa):
        self.m, self.posa, self.perni, self.padri = m, posa, m.perni, {}

    def mondo(self, posa):
        return self.m.mondo(posa)

    def ossa(self, c):
        return {**self.posa, **{f'{o}_r': {**self.posa[f'{o}_r'], 'rotation': tuple(c[f'{v}_r'])} for o, v in (('upper_arm', 'braccio'), ('forearm', 'gomito'), ('hand', 'mano'))}}


BRACCIO = 24.0, 30.0     # quanto la stretta può stare vicina o lontana dalla spalla, col gomito chiuso o teso


def impugna(m, pose, dove, ciclo=False):
    """La mano destra sul lampione, che nel campione `i` sta in `dove(i)`: tre gradi e un punto. Se il palo è troppo vicino o troppo lontano dalla
    spalla, la mano ci scorre sopra del minimo che basta."""
    scorre, n = [], len(pose)
    for i, o in enumerate(pose):
        v = dove(i)
        asse, spalla = gira(matrice(v[:3]), (0, 0, 1)), m.mondo(o)['upper_arm_r'][1]

        def manca(s):
            d = math.dist(spalla, piu(v[3:], [s * k for k in asse]))
            return max(0.0, BRACCIO[0] - d, d - BRACCIO[1])
        scorre.append(min((10 * manca(s / 2) ** 2 + abs(s / 2) * 0.1, s / 2) for s in range(-24, 41))[1])

    def a(i):
        return scorre[i % (n - 1)] if ciclo else scorre[max(0, min(n - 1, i))]
    fuori, prima = [], None
    for i in [*range(n)] * (2 if ciclo else 1):
        o, v = pose[i], dove(i)
        s = sum(a(i + k) for k in range(-3, 4)) / 7
        c = prima or {f'{k}_r': o[f'{b}_r']['rotation'] for b, k in (('upper_arm', 'braccio'), ('forearm', 'gomito'), ('hand', 'mano'))}
        o = appoggia(Ferma(m, o), c, v[:3], v[3:], piu(v[3:], [s * k for k in gira(matrice(v[:3]), (0, 0, 1))]))
        prima = {f'{k}_r': o[f'{b}_r']['rotation'] for b, k in (('upper_arm', 'braccio'), ('forearm', 'gomito'), ('hand', 'mano'))}
        fuori.append(o)
    return fuori[-n:]


def pugno(m, o):
    """Quanto l'asse del palo passa lontano dal mezzo del pugno."""
    mondo = m.mondo(o)
    (rh, ph), (rw, pw) = mondo['hand_r'], mondo['weapon']
    qui = gira(creature.inversa(rw), meno(piu(ph, gira(rh, meno(m.perni['weapon'], m.perni['hand_r']))), pw))
    return math.hypot(qui[0], qui[1])


def insegue(valori, quanto, giri=1):
    """I valori, in ritardo: a ogni campione ci si avvicina di `quanto`. `giri` 3: un ciclo, si parte da dov'era alla fine."""
    qui, fuori = valori[0], []
    for _ in range(giri):
        fuori = []
        for v in (valori[:-1] if giri > 1 else valori):
            qui = tuple(a + (b - a) * quanto for a, b in zip(qui, v))
            fuori.append(qui)
    return fuori + fuori[:1] if giri > 1 else fuori


def stretto(v, limite):
    """Verso `limite` senza mai passarlo, e senza spigoli."""
    return limite * math.tanh(v / limite)


def segue(m, pose, ciclo):
    """Mantello e corona: pesano, e arrivano dopo. Il mantello non entra nel corpo né sotto il pavimento."""
    giri, n, rotti = 3 if ciclo else 1, len(pose), []
    dritto, capo = ([tuple(gradi_di(m, o, osso)) for o in pose] for osso in ('torso', 'head'))
    # Appeso alle spalle starebbe a piombo: nel mondo si piega un terzo del busto, e ci arriva in ritardo.
    dopo, capo_dopo = insegue([(0.3 * x - 3, y, z) for x, y, z in dritto], 0.2, giri), insegue(capo, 0.3, giri)
    for i, o in enumerate(pose):
        storto = stretto(dopo[i][1] - dritto[i][1], 22)
        o['cloak'] = {'rotation': (max(-34.0, min(14.0, dopo[i][0] - dritto[i][0])), 0.6 * storto, 0.5 * storto)}
        o['crown'] = {'rotation': (stretto(0.35 * (capo_dopo[i][0] - capo[i][0]), 4), 0, stretto(0.25 * (capo_dopo[i][1] - capo[i][1]), 4))}
        rotti.append(serve(m, o))

    # Quanto serve scostarlo, allargato ai campioni vicini e smussato: niente scatti.
    def vicini(valori, i, quali):
        return [valori[(i + k) % (n - 1) if ciclo else max(0, min(n - 1, i + k))] for k in range(-quali, quali + 1)]
    largo = [max(vicini(rotti, i, 3)) for i in range(n)]
    for i, o in enumerate(pose):
        x, y, z = o['cloak']['rotation']
        o['cloak'] = {'rotation': (x - sum(vicini(largo, i, 3)) / 7, y, z)}
    return pose


def gradi_di(m, o, osso):
    return creature.gradi(m.mondo(o)[osso][0])


def serve(m, o, al_piu=40):
    """Di quanti gradi il mantello va scostato dalle gambe, e dal pavimento."""
    x, y, z = o['cloak']['rotation']
    for k in range(0, al_piu, 2):
        prova = {**o, 'cloak': {'rotation': (x - k, y, z)}}
        if m.basso(prova, lambda q: q == 'cloak') > 0.1 and not any(dentro(m, prova, q, ('cloak',), 1.5, 0.2)[0] for q in ('shin_l', 'shin_r', 'foot_l', 'foot_r', 'thigh_l', 'thigh_r', 'pelvis')):
            return k
    return al_piu


def arde(pose, quanto, ciclo_di=8):
    """Le fiamme. `quanto(i)`: 0 a riposo, 4 la lingua tutta fuori, −3.5 spente dentro la cera. Tremano appena."""
    for i, o in enumerate(pose):
        q = quanto(i)
        trema = 0.0 if q < 0 else (0.22 + 0.1 * q) * (math.sin(math.tau * i / ciclo_di) * 0.6 + math.sin(math.tau * 2 * i / ciclo_di + 1) * 0.4 + 1) / 2
        # La lingua non sale più della fiamma: la regge da sotto.
        su = min(4.0, q + trema) if q >= 0 else q
        o['flames'] = {'rotation': ZERO, 'position': (0, round(su, 3), 0)}
        o['blaze'] = {'rotation': ZERO, 'position': (0, round(max(0.0, su), 3), 0)}
    return pose


def finisci(m, pose, dove=None, ciclo=False, quanto=lambda i: 0.0):
    if dove:
        pose = impugna(m, pose, dove, ciclo)
    pose = arde(segue(m, pose, ciclo), quanto)
    if ciclo:
        pose[-1] = copy.deepcopy(pose[0])
    return pose


# ---- le animazioni ----------------------------------------------------------------------------------------------------------

def animazioni(m):
    b, fermo = FERMO_B, (*POSATO[0], *POSATO[1])

    # Fermo: respira, si guarda attorno da padrone, e le dita contano.
    n = 72
    quieto = []
    for i in range(n + 1):
        f = i / n
        giu = 0.5 - 0.5 * math.cos(math.tau * f)
        c = {k: list(v) for k, v in b.items()}
        c['bacino'][1] -= 0.35 * giu
        c['busto'][0] -= 1.5 * giu
        c['testa'][0] += 1.5 * giu
        c['testa'][1] += 7 * math.sin(math.tau * f)
        c['testa'][2] += 3 * math.sin(math.tau * f)
        c['gomito_l'][0] += 5 * giu
        c['mano_l'][0] += 14 * scossa(f, 0.3, 0.12) + 14 * scossa(f, 0.55, 0.12)
        c['orecchio_l'] = (0, 0, 10 * scossa(f, 0.4) - 3 * giu)
        c['orecchio_r'] = (0, 0, -10 * scossa(f, 0.78) + 3 * giu)
        quieto.append(m.ossa({k: tuple(v) for k, v in c.items()}))
    quieto = finisci(m, quieto, lambda i: fermo, True)

    # Cammina: lungo e impettito, il lampione in mano come uno scettro, staccato da terra.
    passi = 32
    passo = Passo(30.0, 0.58, -8.2, -24.0, 1.6, caviglia=3.0)

    def incede(onda, su):
        return {'bacino': (0, -2.5 + 0.35 * su, 0, -5, -8 * onda, 2 * onda), 'busto': (-7, 8 * onda, -2 * onda), 'testa': (8, 0, 0),
                'braccio_l': (12 - 20 * onda, 0, -24), 'gomito_l': (46 - 12 * onda, 0, 0), 'mano_l': (22 + 10 * onda, 0, 0),
                'braccio_r': b['braccio_r'], 'gomito_r': b['gomito_r'], 'mano_r': b['mano_r'], 'orecchio_l': (0, 5, 6 * su), 'orecchio_r': (0, -5, -6 * su)}

    def scettro(i):
        f = math.tau * i / passi
        return 85 + 4 * math.sin(f), 0, -3, 17.0, 33.0 + 0.7 * math.cos(2 * f), -18.5 - 1.2 * math.cos(f)
    cammino = finisci(m, cammina(m, passi, passo, 0.2, incede), scettro, True)

    # Colpito: il busto scatta indietro, il mantello si alza, e torna in guardia. Il lampione resta piantato.
    urto = con(b, bacino=(0.5, -1.6, 2.4, 7, 2, 0), busto=(9, 5, 0), testa=(16, -6, -8), braccio_l=(50, 0, -52), gomito_l=(40, 0, 0), mano_l=(-20, 0, 0), orecchio_l=(0, 30, 14), orecchio_r=(0, -30, -14))
    cede = con(b, bacino=(0.3, -2.4, 0.8, -8, -6, 0), busto=(-11, -2, 0), testa=(4, 8, 4), orecchio_l=(0, -8, -8), orecchio_r=(0, 8, 8))
    brucia = pista([(0, (0,)), (3, (2.2,)), (10, (0,))])
    colpito = finisci(m, m.film([(0, '', b), (3, 'arriva', urto), (8, 'dolce', cede), (15, 'dolce', b)]), lambda i: fermo,
                      quanto=lambda i: brucia(i)[0])

    return [('idle', quieto, 'loop'), ('walk', cammino, 'loop'), ('hit', colpito, 'once'), ('attack_sweep', falciata(m, b, fermo), 'once'),
            ('attack_edict', editto(m, b, fermo), 'once'), ('death', morte(m, b, fermo), 'hold')]


def falciata(m, b, fermo):
    """Quasi un secondo avvolto su se stesso, la lanterna alta dietro la spalla e la mano che indica; poi spazza a mezza altezza da destra a sinistra, e
    resta piegato sul lampione, scoperto."""
    carica = con(b, bacino=(0.8, -3.6, 2.0, 1, -26, 0), busto=(5, -12, 0), testa=(-1, 27, 0), braccio_l=(66, 10, -12), gomito_l=(10, 0, 0), mano_l=(26, 0, 0),
                 piede_l=(-1.5, 0, -9.0, 0, 20), piede_r=(2.4, 0, 5, 0, -34), orecchio_l=(0, 16, 12), orecchio_r=(0, -16, -12))
    tiene = con(carica, bacino=(1.0, -4.4, 2.6, 2, -36, 0), busto=(6, -13, 0), testa=(-2, 28, 0))
    colpo = con(b, bacino=(0, -5.0, -3.4, -10, 8, 0), busto=(-11, 8, 0), testa=(14, -8, 0), braccio_l=(-18, 0, -48), gomito_l=(30, 0, 0), mano_l=(10, 0, 0),
                piede_l=(-1.5, 0, -9.0, 0, 20), piede_r=(2.4, 0, 5, -20, -20), orecchio_l=(0, 24, 4), orecchio_r=(0, -24, -4))
    fondo = con(colpo, bacino=(-1.0, -5.2, -3.8, -12, 38, 0), busto=(-9, 10, 0), testa=(14, -23, 0), braccio_l=(-34, 0, -52), gomito_l=(40, 0, 0))
    ansima = con(fondo, bacino=(-1.0, -6.2, -3.4, -16, 36, 0), busto=(-13, 6, 0), testa=(-8, -14, 0), braccio_l=(6, 0, -18), gomito_l=(16, 0, 0), orecchio_l=(0, -6, -14), orecchio_r=(0, 6, 14))
    fiato = con(ansima, bacino=(-1.0, -5.6, -3.2, -14, 35, 0), busto=(-11, 6, 0), testa=(-4, -12, 0))
    pose = m.film([(0, '', b), (14, 'dolce', carica), (27, 'dolce', tiene), (32, 'parte', colpo), (36, 'arriva', fondo), (44, 'dolce', ansima), (52, 'dolce', fiato), (60, 'dolce', ansima), (78, 'dolce', b)])
    # Gradi del palo (quanto è alta la lanterna, e verso dove: 0 avanti, + a sinistra) e dove lo stringe.
    lampo = pista([(0, fermo), (7, (76, -44, 0, 25, 38, -17)), (14, (56, -92, 0, 23, 45, -5)), (27, (46, -112, 0, 25, 46, -1)), (30, (16, -62, 0, 29, 32, -20)), (33, (7, 10, 0, 21, 26, -33)), (36, (4, 98, 0, 3, 26, -36)),
                   (40, (-5, 124, 0, 1, 25, -36)), (46, (-19, 122, 0, 1, 22, -35)), (60, (-19, 122, 0, 1, 22, -35)), (69, (46, 40, -2, 17, 29, -29)), (78, fermo)])
    fuoco = pista([(0, (0,)), (14, (1.0,)), (27, (2.4,)), (34, (3.4,)), (46, (0,))])
    return finisci(m, pose, lampo, quanto=lambda i: fuoco(i)[0])


def editto(m, b, fermo):
    """Alza il lampione e lo pianta con un colpo; la mano sinistra sale e le candele divampano; poi la mano cala, ed è l'effetto. Resta vuoto, appeso al palo."""
    alza = con(b, bacino=(0.2, -1.7, 0.6, 3, -14, 0), busto=(4, -6, 0), testa=(4, 16, 0), braccio_l=(20, 0, -30), gomito_l=(60, 0, 0))
    batte = con(b, bacino=(0.2, -3.2, -0.8, -8, -8, 0), busto=(-12, -2, 0), testa=(12, 8, 0), braccio_l=(14, 0, -34), gomito_l=(70, 0, 0), mano_l=(0, 0, 0))
    chiama = con(b, bacino=(0, -1.9, 1.2, 6, -4, 0), busto=(10, 2, 0), testa=(14, 4, 0), braccio_l=(50, 45, -40), gomito_l=(84, 0, 0), mano_l=(-24, 0, 0), orecchio_l=(0, 20, 14), orecchio_r=(0, -20, -14))
    colma = con(chiama, bacino=(0, -2.2, 1.6, 8, -2, 0), busto=(12, 3, 0), testa=(18, 2, 0), braccio_l=(54, 42, -38), gomito_l=(86, 0, 0), mano_l=(-34, 0, 0))
    ordina = con(b, bacino=(0, -3.8, -1.8, -12, 2, 0), busto=(-12, 4, 0), testa=(14, -2, 0), braccio_l=(60, 0, -18), gomito_l=(12, 0, 0), mano_l=(-10, 0, 0), orecchio_l=(0, 26, 4), orecchio_r=(0, -26, -4))
    vuoto = con(b, bacino=(0.6, -4.6, -1.8, -12, -10, 0), busto=(-13, -4, 0), testa=(-10, 6, -5), braccio_l=(24, 0, -16), gomito_l=(26, 0, 0), mano_l=(0, 0, 0), orecchio_l=(0, 14, -16), orecchio_r=(0, -14, 16))
    fiato = con(vuoto, bacino=(0.6, -4.0, -1.8, -10, -10, 0), busto=(-11, -4, 0), testa=(-6, 6, -5))
    pose = m.film([(0, '', b), (11, 'dolce', alza), (17, 'parte', batte), (29, 'dolce', chiama), (36, 'dolce', colma), (39, 'parte', ordina), (46, 'dolce', ordina), (56, 'dolce', vuoto), (66, 'dolce', fiato), (80, 'dolce', b)])
    x, y, z = fermo[3:]
    palo = accanto(pista([(0, fermo[:3]), (11, (88, 0, -3)), (17, fermo[:3])]), pista([(0, (x, y, z)), (11, (x, y + 6.5, z + 1)), (12, (x, y + 6.6, z + 1)), (17, (x, y, z))]))
    fuoco = pista([(0, (0,)), (16, (0,)), (20, (2.4,)), (36, (4.0,)), (40, (4.0,)), (54, (0.6,)), (66, (0,))])
    return finisci(m, pose, palo, quanto=lambda i: fuoco(i)[0])


def morte(m, b, fermo):
    """Il colpo lo raddrizza, la mano lascia il palo, e cade all'indietro tutto d'un pezzo, girando sui talloni, lungo disteso sul mantello che gli si
    apre di lato. Il lampione cade dall'altra parte. Le candele si spengono."""
    n, terra, via = 46, 25, 5
    o = m.ossa(b)
    gambe = {lato: sum((o[f'{p}_{lato}']['rotation'] for p in ('thigh', 'shin', 'foot')), ()) for lato in 'lr'}
    giro = accanto(schianto(0, terra, (-4.0,), (GIU['bacino'],), 2.1), pista([(0, (-10, 0)), (terra, (4, 0))]))
    piste = {
        'busto': pista([(0, b['busto']), (6, (8, 2, 0)), (17, (-6, 3, 0)), (27, GIU['busto'])]),
        'testa': pista([(0, b['testa']), (6, (18, 6, 2)), (17, (-12, 8, 4)), (26, (4, 10, 5)), (32, GIU['testa'])]),
        'braccio_l': pista([(0, b['braccio_l']), (9, (50, 0, -60)), (20, (56, 0, -56)), (33, (GIU['braccio'], 0, -60))]),
        'braccio_r': pista([(0, b['braccio_r']), (12, (56, 0, 44)), (21, (60, 0, 46)), (32, (GIU['braccio'], 0, 46))]),
        'gomito_l': pista([(0, b['gomito_l']), (12, (34, 0, 0)), (22, (44, 0, 0)), (36, (12, 0, 0))]),
        'gomito_r': pista([(0, b['gomito_r']), (12, (30, 0, 0)), (22, (40, 0, 0)), (35, (18, 0, 0))]),
        'mano_l': pista([(0, b['mano_l']), (10, (-20, 0, 0)), (26, (24, 0, 0)), (39, (4, 0, 0))]),
        'mano_r': pista([(0, b['mano_r']), (14, (-16, 0, 0)), (19, (6, TORCE, 0)), (38, (4, TORCE, 0))]),
        'gamba_l': pista([(0, gambe['l']), (12, (6, 0, -6, -14, 0, 0, -10, 10, 0)), (27, (GIU['gambe'], 0, -8, -3, 0, 0, -14, 8, 0))]),
        'gamba_r': pista([(0, gambe['r']), (12, (2, 0, 6, -18, 0, 0, 0, -16, 0)), (28, (GIU['gambe'], 0, 7, -5, 0, 0, -18, -10, 0))]),
        'orecchio_l': pista([(0, ZERO), (12, (0, -24, 8)), (26, (0, -34, 0)), (40, (0, -20, 0))]),
        'orecchio_r': pista([(0, ZERO), (12, (0, 24, -8)), (26, (0, 34, 0)), (41, (0, 20, 0))])}
    telo = pista([(0, (11, 0, 0)), (10, (2, 0, 4)), (terra - 3, (GIU['mantello'][0] * 0.6, 0, GIU['mantello'][2] * 0.8)), (terra + 2, GIU['mantello'])])
    spente, fissi = pista([(4, (0,)), (14, (-3.5,))]), ('weapon', 'forearm_l', 'forearm_r', 'hand_l', 'hand_r', 'ear_l', 'ear_r')
    pose, tacco = [], None
    for i in range(n + 1):
        c = {'bacino': (0, 0, 0, *giro(i)), **{k: v(i) for k, v in piste.items()}}
        o = m.ossa(c)
        o.update(cloak={'rotation': telo(i)}, crown={'rotation': (5 * telo(i)[2] / GIU['mantello'][2], 0, 3 * telo(i)[2] / GIU['mantello'][2])}, flames={'rotation': ZERO}, blaze={'rotation': ZERO})
        # Il corpo scende finché tocca col suo punto più basso; i talloni restano dov'erano.
        su = -m.basso(o, lambda q: q not in fissi)
        z = sum(m.mondo(o)[f'foot_{lato}'][1][2] for lato in 'lr') / 2
        tacco = z if tacco is None else tacco
        o['pelvis']['position'] = 0, su, tacco - z + SCIVOLA * creature.ANDATURE['dolce'](min(1.0, i / terra))
        pose.append(posa_braccia(m, o, i >= 34))
    # All'inizio è nella posa di guardia, e ci si stacca nei primi campioni.
    guardia = impugna(m, [m.ossa(b)], lambda i: fermo)[0]
    for i in range(via):
        t = creature.ANDATURE['dolce'](i / via)
        for osso, v in guardia.items():
            if osso not in ('cloak', 'crown', 'weapon'):
                pose[i][osso] = {canale: creature.mischia(v.get(canale, ZERO), pose[i][osso].get(canale, ZERO), t) for canale in ('rotation', 'position')}
    tenute = impugna(m, pose[:via + 1], lambda i: fermo)
    for i, o in enumerate(pose):
        if i <= via:
            pose[i] = {**tenute[i], 'cloak': o['cloak'], 'crown': o['crown']}
        else:
            # La mano lascia il palo, e in otto campioni torna a fare ciò che fa il corpo.
            t = creature.ANDATURE['dolce'](min(1.0, (i - via) / 8))
            for osso in ('upper_arm_r', 'forearm_r', 'hand_r'):
                o[osso] = {**o[osso], 'rotation': creature.mischia(tenute[via][osso]['rotation'], o[osso]['rotation'], t)}
    for o in pose:
        o['pelvis']['position'] = piu(o['pelvis']['position'], (0, max(0.0, -m.basso(o, lambda q: q not in fissi)), 0))
    cade(m, pose, via, fermo)
    return arde(pose, lambda i: spente(i)[0])


# Com'è steso: il bacino e le gambe sul pavimento, le spalle sul mantello girato di lato, la testa sul collo di pelliccia.
GIU = {'bacino': 78.0, 'busto': (2, 3, 0), 'testa': (24, 10, 4), 'braccio': -8.0, 'gambe': 10.0, 'mantello': (14, 0, 48)}
TORCE = -58.0       # il polso destro, steso: di taglio, verso il palo che ha lasciato
SCIVOLA = -3.0     # quanto i talloni strisciano in avanti, nella caduta


def posa_braccia(m, o, giu):
    """Un braccio non va sotto il pavimento; e alla fine (`giu`) ci si appoggia."""
    for lato in 'lr':
        osso = f'upper_arm_{lato}'
        x, y, z = o[osso]['rotation']

        def quota(k):
            return m.basso({**o, osso: {**o[osso], 'rotation': (x + k, y, z)}}, lambda q: q in (f'forearm_{lato}', f'hand_{lato}', osso))
        if quota(0) < 0.05:
            k = next((k for k in range(0, 90) if quota(k) >= 0.05), 0)
            o[osso] = {**o[osso], 'rotation': (x + k, y, z)}
    return o


def cade(m, pose, via, fermo):
    """Il lampione, lasciato, cade come un palo: gira attorno al suo piede sempre più in fretta, e resta steso. Di quanto si gira attorno a sé stesso e da che
    parte finisce lo sceglie la mano: un osso non gira più di 90 gradi."""
    (gx, gy, gz), presa = fermo[:3], fermo[3:]
    perno, piede, arrivo = m.perni['weapon'], (9, 13.5, 29), via + 24
    terra = piu(presa, gira(matrice((gx, gy, gz)), meno(piede, perno)))
    suoi = [meno(v, perno) for _, _, otto in m.vertici({}, lambda o: o == 'weapon') for v in otto]
    mani = [m.mondo(o)['hand_r'] for o in pose]

    def girato(verso, rolla, i):
        t = min(1.0, (i - via) / (arrivo - via))
        giu = t ** 2.4
        return giu, creature.per(matrice((gx + (-3.0 - gx) * giu, gy + verso * giu, gz * (1 - giu))), matrice((0, 0, rolla * t)))

    def moto(verso, rolla):
        fuori = []
        for i in range(via + 1, len(pose)):
            giu, w = girato(verso, rolla, i)
            p = meno(terra, gira(w, meno(piede, perno)))
            sotto = min(gira(w, v)[1] for v in suoi) + p[1]
            fuori.append((w, (p[0], p[1] - min(0.0, sotto) - max(0.0, sotto) * giu, p[2])))
        return fuori

    def peggio(chi):
        return max(angolo(creature.gradi(creature.per(creature.inversa(mani[i][0]), girato(*chi, i)[1]))) for i in range(via + 1, len(pose)))
    scelta = min(((v, r) for v in range(-130, -29, 10) for r in range(-180, 181, 15)), key=peggio)
    print(f'     il lampione cade a {scelta[0]}°, girando su di sé di {scelta[1]}°: dalla mano al più {peggio(scelta):.0f}°')
    for i, (w, p) in enumerate(moto(*scelta), via + 1):
        rm, pm = mani[i]
        pose[i]['weapon'] = {'rotation': creature.vicini(creature.gradi(creature.per(creature.inversa(rm), w)), pose[i - 1]['weapon']['rotation']),
                             'position': meno(gira(creature.inversa(rm), meno(p, pm)), meno(perno, m.perni['hand_r']))}


# ---- le misure ------------------------------------------------------------------------------------------------------------------

def lanterna(m, posa):
    r, p = m.mondo(posa)['weapon']
    return piu(p, gira(r, meno((9, 13.5, -36), m.perni['weapon'])))


def controlla(m):
    metri, film, guai = 0.75 / 16, {n: p for n, p, _ in m.animazioni}, []
    # `misure` conosce la morte dei goblin, che posano a terra da soli: il Re giace sul mantello e sulla pelliccia, e ha il suo controllo qui sotto.
    veri = m.animazioni
    m.animazioni = [(n if n != 'death' else 'death (il Re)', p, c) for n, p, c in veri]
    guai += misure(m, vietati=TAGLIO[:2])
    m.animazioni = veri
    for nome, pose in film.items():
        giu = min((m.basso(p, lambda q: q == o), o, i) for i, p in enumerate(pose) for o in m.padri if any(q == o for q, _ in m.cubi))
        lontana = max((pugno(m, p), i) for i, p in enumerate(pose) if nome != 'death' or i <= 5)
        print(f'  {nome}: tutto da terra {giu[0]:.2f} unità ({giu[1]}, {giu[2]}); il palo fuori dal pugno al più {lontana[0]:.2f} unità, al {lontana[1]}')
        if giu[0] < -0.25:
            guai.append(f'{nome}: {giu[1]} va sotto terra di {-giu[0]:.2f} unità al campione {giu[2]}')
        if lontana[0] > 1.0:
            guai.append(f'{nome}: il palo esce dal pugno di {lontana[0]:.2f} unità al campione {lontana[1]}')
        if nome != 'walk' and max(math.dist(pose[0][o].get('rotation', ZERO), film['idle'][0][o].get('rotation', ZERO)) for o in m.padri if o != 'cloak') > 4:
            guai.append(f'{nome}: non comincia dalla posa di idle')
        for chi, dove in (('cloak', ('shin_l', 'shin_r', 'foot_l', 'foot_r')), ('weapon', ('crown', 'cloak', 'ear_l', 'ear_r', 'hand_l', 'forearm_l', 'foot_l', 'foot_r'))):
            trovati = [(q, i, d) for i in range(0, len(pose), 2) for q, d in [dentro(m, pose[i], chi, dove, 1)] if q]
            if trovati:
                print(f'     {chi}: {max(trovati)}')
    # I piedi: chi tocca non scorre nel mondo, se il corpo va alla velocità del ciclo.
    for lato in 'lr':
        y = [m.basso(p, lambda o: o == 'foot_' + lato) for p in film['walk']]
        z = [m.mondo(p)['foot_' + lato][1][2] for p in film['walk']]
        piatti = [i for i in range(len(y) - 1) if y[i] < 0.05 and y[i + 1] < 0.05 and abs(m.mondo(film['walk'][i])['foot_' + lato][1][1] - 3) < 0.05 and abs(m.mondo(film['walk'][i + 1])['foot_' + lato][1][1] - 3) < 0.05]
        scorre = [z[i + 1] - z[i] for i in piatti]
        print(f'     walk, piede {lato}: piatto a terra in {len(piatti)} campioni, scorre di {min(scorre):.2f}…{max(scorre):.2f} unità')
        if max(scorre) - min(scorre) > 0.1:
            guai.append(f'walk: il piede {lato} scivola')
    prima = None
    for i in range(24, 48):
        x, y, z = lanterna(m, film['attack_sweep'][i])
        a = math.degrees(math.atan2(-x, -z))
        corre = math.dist((x, y, z), prima) * metri * FPS if prima else 0
        prima = (x, y, z)
        print(f'     attack_sweep {i} ({i / FPS:.2f} s): lanterna a {a:.0f}°, {math.hypot(x, z) * metri:.2f} m dal centro, alta {y * metri:.2f}, {corre:.0f} m/s')
    alto = max(max(v[1] for _, _, otto in m.vertici(p) for v in otto) for pose in film.values() for p in pose) * metri
    print(f'     il punto più alto di tutte le animazioni: {alto:.2f} m')
    veri = m.animazioni
    m.animazioni = [(f'{n} {i}', [film[n][i]], '') for n, quali in (('idle', (0,)), ('walk', (0, 8, 16, 24)), ('hit', (3,)), ('attack_sweep', (14, 27, 30, 33, 36, 46)), ('attack_edict', (11, 17, 36, 39, 56)), ('death', (10, 18, 26, 46))) for i in quali]
    unite = m.accese
    m.accese = m.accese + m.luce
    m.lato_acceso = 32
    for che, quanto, posa, uno, due in sorted(attraversano(m), key=lambda v: (v[0], -v[1])):
        print(f'     {che}: {uno} e {due}, {quanto} in {posa}')
        # Dentro la cera una fiamma che cala e la sua lingua si toccano, e nessuno le vede.
        if che == 'sfarfalla' and not (uno.startswith('lingua') and due.startswith('fiammella')):
            guai.append(f'{posa}: {uno} e {due} sfarfallano')
    m.accese, m.lato_acceso, m.animazioni = unite, 16, veri
    return guai


# ---- da guardare fuori dal gioco ------------------------------------------------------------------------------------------------

# Per quanto si moltiplicano i colori di vetro e fiamme: gli stessi numeri di goblin_king.tscn.
COLORI = {'ambra': (1, 1, 1), 'falciata': (1, 0.2, 0.14), 'editto_fuoco': (0.25, 0.95, 4), 'editto_goblin': (0.12, 0.95, 1.15)}


def guarda(cartella):
    m = re()
    m.animazioni = animazioni(m)
    film = {n: p for n, p, _ in m.animazioni}
    m.scrivi(cartella)
    os.replace(os.path.join(cartella, NOME + '.bbmodel'), os.path.join(cartella, 'boss_finale.bbmodel'))
    da_aprire(cartella, 'boss_finale')
    fila = []
    for i, (colore, posa) in enumerate((('ambra', film['idle'][0]), ('falciata', film['attack_sweep'][27]), ('editto_fuoco', film['attack_edict'][36]), ('editto_goblin', film['attack_edict'][36]))):
        m = re()
        m.nome = 're_' + colore
        m.animazioni = [('idle', [posa, posa], 'loop')]
        m.scrivi(cartella)
        nome = os.path.join(cartella, m.nome + '_luce_emissivo.png')
        righe = leggi_png(nome)
        tela = Toppa(len(righe[0]), len(righe), None)
        tela.p = [[c and tuple(min(255, round(v * k)) for v, k in zip(c, COLORI[colore])) for c in riga] for riga in righe]
        scrivi_png(nome, tela)
        fila.append((cartella, m.nome, 90 - 60 * i))
    in_fila(cartella, 'boss_colori', fila)
    for _, nome, _ in fila:
        os.remove(os.path.join(cartella, nome + '.bbmodel'))


if __name__ == '__main__':
    leggi = argparse.ArgumentParser(description='Disegna il Re dei Lumi.')
    leggi.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    leggi.add_argument('--guarda', metavar='CARTELLA', help='scrive boss_finale e boss_colori in una cartella fuori da gioco/')
    scelti, guai = leggi.parse_args(), []
    if scelti.guarda:
        guarda(scelti.guarda)
    else:
        modello = re()
        modello.animazioni = animazioni(modello)
        if scelti.misure:
            guai = controlla(modello)
        else:
            modello.scrivi()
            tavolozza({k: v for k, v in NUOVI.items() if k.endswith('del re')})
            print(modello.nome, 'scritto')
    print(*guai, sep='\n')
    sys.exit(bool(guai))
