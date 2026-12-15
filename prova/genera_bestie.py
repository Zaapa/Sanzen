"""Disegna il Ragno di Lume e la Larva di Pozzo (SNZ-167), le specie dei piani 1-4 scelte dalla persona il 16/12/2026, in gioco/asset/modelli:
modelli, texture e animazioni. Le schede sono quelle di SNZ-166.

`lantern_spider`: lo scheletro comune, con le zampe 1 sulle braccia e le 4 sulle gambe; le 2 e le 3 sono ossa in più (`leg_2_a_l` … `leg_3_c_r`),
come `abdomen` e le zanne. `pit_grub`: senza braccia né gambe, il bacino è il segmento di mezzo e gli altri sono ossa in più (`seg_1` la testa,
`seg_2`, `seg_4`, `seg_5`, `jaw`). Guardano −Z, la sinistra è −X; misure a scala 0,75, come il Goblin. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_bestie.py            scrive i .bbmodel e i PNG
    python prova/genera_bestie.py --misure   controlla e stampa ingombri, pieghe, pavimento e istanti, senza scrivere

Le pose si scrivono per chiavi (campione -> osso -> rotazione e posizione); fra due chiavi l'andatura è dolce. Il corpo non scende mai
sotto il pavimento: `appoggia` lo rialza dal bacino, e da morto lo posa a terra. Solo libreria standard.
"""
import argparse
import math
import sys

from creature import FPS, LIMITI, ZERO, Creatura, angolo, pelle
from genera_ambienti import T
from genera_goblin import NERO, OSSO, segno
from genera_vestiti import stoffa

METRI = 0.75 / 16


def toni(nome, *quali):
    return [T[nome][i] for i in quali]


def bordo(colore, lati=('north', 'south', 'east', 'west')):
    def decora(lato, t, c):
        if lato in lati:
            t.rett(0, 0, t.w, 1, colore)
    return decora


# ---- le pose ----------------------------------------------------------------------------------------------------------

def dolce(t):
    return t * t * (3 - 2 * t)


def film(m, chiavi):
    """Dalle chiavi [(campione, {osso: {'rotation': …, 'position': …}})] una posa per campione, tutte le ossa e i due canali."""
    fuori = []
    for (da, prima), (a, dopo) in zip(chiavi, chiavi[1:]):
        for i in range(da, a + (a == chiavi[-1][0])):
            t = dolce((i - da) / (a - da))
            fuori.append({o: {c: tuple(p + (q - p) * t for p, q in zip(prima.get(o, {}).get(c, ZERO), dopo.get(o, {}).get(c, ZERO)))
                              for c in ('rotation', 'position')} for o in m.padri})
    return fuori


def funzione(m, n, posa):
    """Una posa per campione da una funzione del tempo da 0 a 1 (i cicli: il primo e l'ultimo campione coincidono)."""
    return [{o: {c: posa(i / n).get(o, {}).get(c, ZERO) for c in ('rotation', 'position')} for o in m.padri} for i in range(n + 1)]


def appoggia(m, pose, a_terra_da=None):
    """Rialza dal bacino le pose che scenderebbero sotto il pavimento; da `a_terra_da` in poi posa il punto più basso a terra."""
    for i, p in enumerate(pose):
        basso = m.basso(p)
        if basso < 0 or (a_terra_da is not None and i >= a_terra_da):
            x, y, z = p['pelvis']['position']
            p['pelvis']['position'] = (x, y - basso, z)
    return pose


def r(x=0.0, y=0.0, z=0.0):
    return {'rotation': (x, y, z)}


def rp(rot, pos):
    return {'rotation': rot, 'position': pos}


def specchio(osso, cosa):
    """Lo stesso comando all'osso di destra, a specchio: x uguale, y e z col segno cambiato (anche la posizione in x)."""
    fuori = {}
    for c, (x, y, z) in cosa.items():
        fuori[c] = (x, -y, -z) if c == 'rotation' else (-x, y, z)
    return {osso.replace('_l', '_r') if osso.endswith('_l') else osso: fuori}


def due(**ossa):
    """{osso_l: comando} -> anche l'osso di destra a specchio."""
    fuori = {}
    for o, cosa in ossa.items():
        fuori[o] = cosa
        fuori.update(specchio(o, cosa))
    return fuori


# ---- il Ragno di Lume -------------------------------------------------------------------------------------------------

# Le otto zampe: (osso alto, osso basso, punta, z dell'attacco). In gruppo 0 le zampe 1 e 3 di sinistra con le 2 e 4 di destra.
ZAMPE = {'1': ('upper_arm', 'forearm', 'hand', -4.5), '2': ('leg_2_a', 'leg_2_b', 'leg_2_c', -1.5), '3': ('leg_3_a', 'leg_3_b', 'leg_3_c', 1.5),
         '4': ('thigh', 'shin', 'foot', 4.5)}
GINOCCHIO_R, PUNTA_R = (-10.5, 14.5), (-15, 1)


def ragno():
    perni = {'pelvis': (0, 7, 1), 'torso': (0, 7, -2), 'head': (0, 7, -6), 'abdomen': (0, 8, 2), 'fang': (-1.5, 5, -9.5)}
    for a, b, c, z in ZAMPE.values():
        perni[a], perni[b], perni[c] = (-4, 8, z), (*GINOCCHIO_R, z), (*PUNTA_R, z)
    extra = {'abdomen': 'pelvis', 'fang_l': 'head', 'fang_r': 'head'}
    for n, padre in (('2', 'torso'), ('3', 'pelvis')):
        for s in 'lr':
            extra.update({f'leg_{n}_a_{s}': padre, f'leg_{n}_b_{s}': f'leg_{n}_a_{s}', f'leg_{n}_c_{s}': f'leg_{n}_b_{s}'})
    m = Creatura('lantern_spider', perni, extra)
    m.lato_acceso = 32
    pelo = [T['pelliccia'][1], T['ferro'][2], T['ferro'][1], T['ferro'][0]]
    addome = toni('legno scuro', 2, 2, 1, 1)
    uova = toni('fiamma', 2, 1, 0)

    def segmenti(lato, t, c):
        """Le zampe a segmenti netti, come ferro battuto: un anello più scuro ogni tre texel."""
        if lato in ('north', 'south', 'up', 'down'):
            for x in range(2, t.w, 3):
                t.rett(x, 0, 1, t.h, c[3])
        else:
            for y in range(2, t.h, 3):
                t.rett(0, y, t.w, 1, c[3])

    m.cubo('torso', 'corpo', (-4, 5, -6), (4, 10, 1), pelle, pelo)
    m.cubo('head', 'testa', (-3, 5, -10), (3, 9, -6), pelle, pelo, decora=segno((1, 1), (4, 1), (2, 0), (3, 0), colore=OSSO[0]))
    m.cubo('fang_l', 'zanna_l', (-2, 2.5, -10.5), (-1, 5.5, -9.5), stoffa, OSSO)
    m.cubo('fang_r', 'zanna_r', (1, 2.5, -10.5), (2, 5.5, -9.5), stoffa, OSSO)
    m.cubo('abdomen', 'addome', (-6, 4, 1), (6, 14, 13), pelle, addome, decora=bordo(T['legno scuro'][0], ('east', 'west')))
    m.cubo('abdomen', 'addome_coda', (-4, 6, 12.5), (4, 12, 14.5), pelle, addome)
    for i, (x, y, z) in enumerate(((-3, 13.5, 4), (1, 13.5, 7), (-1.5, 13.5, 10), (2.5, 13.5, 2.5), (-5, 9, 14), (1, 8, 14.5), (-2, 11, 14.5),
                                   (-6.5, 8, 5), (-6.5, 10, 9), (4.5, 7, 6), (4.5, 10, 10))):
        m.acceso('abdomen', f'uovo_{i + 1}', (x, y, z), (x + 2, y + 2, z + 2), uova)
    for n, (a, b, c, z) in ZAMPE.items():
        m.due(a, f'zampa_{n}_alta', (-13, 7, z - 1), (-4, 9, z + 1), pelle, pelo, decora=segmenti, gira=(0, 0, -45), perno=(-4, 8, z))
        m.due(b, f'zampa_{n}_bassa', (-11.5, 0.5, z - 1), (-9.5, 14.5, z + 1), pelle, pelo, decora=segmenti, gira=(0, 0, -17), perno=(*GINOCCHIO_R, z))
        m.due(c, f'zampa_{n}_punta', (-16, 0, z - 1), (-14, 1, z + 1), pelle, pelo)
    m.animazioni = animazioni_ragno(m)
    return m


def zampa(n, lato, giro=0.0, alza=0.0, piega=0.0):
    """Una zampa: `giro` attorno all'attacco, in orizzontale (positivo: la punta va indietro), `alza` quanto sale, `piega` il ginocchio verso il
    corpo. A sinistra; a destra lo specchio, con la punta che va indietro allo stesso modo."""
    a, b, _, _ = ZAMPE[n]
    s = 1 if lato == 'l' else -1
    return {f'{a}_{lato}': r(0, giro * s, -alza * s), f'{b}_{lato}': r(0, 0, piega * s)}


def tutte(**comandi):
    fuori = {}
    for n in ZAMPE:
        for lato in 'lr':
            fuori.update(zampa(n, lato, **comandi))
    return fuori


GRUPPO = {('1', 'l'): 0, ('3', 'l'): 0, ('2', 'r'): 0, ('4', 'r'): 0, ('1', 'r'): 1, ('3', 'r'): 1, ('2', 'l'): 1, ('4', 'l'): 1}


def animazioni_ragno(m):
    def fermo(t):
        p = {'abdomen': rp((2 * math.sin(math.tau * t), 0, 0), (0, 0.3 * math.sin(math.tau * t), 0)),
             'fang_l': r(0, 4 * max(0.0, math.sin(math.tau * 2 * t)), 0), 'fang_r': r(0, -4 * max(0.0, math.sin(math.tau * 2 * t)), 0)}
        for (n, lato), _ in GRUPPO.items():
            k = int(n) + (lato == 'r') * 4
            p.update(zampa(n, lato, giro=4 * math.sin(math.tau * (t - k / 8)), alza=3 * max(0.0, math.sin(math.tau * (t - k / 8)))))
        return p

    # Il cammino: a quattro zampe per volta. A terra la punta gira indietro attorno all'attacco e resta sul pavimento; in aria torna avanti, alta.
    ampio, alto = 22.0, 22.0

    def cammina(t):
        p = {'abdomen': rp((3 * math.sin(2 * math.tau * t), 0, 0), (0, 0.3 * math.sin(2 * math.tau * t), 0))}
        for (n, lato), g in GRUPPO.items():
            f = (t + 0.5 * g) % 1
            if f < 0.5:
                p.update(zampa(n, lato, giro=-ampio + 2 * ampio * f / 0.5))
            else:
                s = (f - 0.5) / 0.5
                p.update(zampa(n, lato, giro=ampio - 2 * ampio * dolce(s), alza=alto * math.sin(math.pi * s)))
        return p

    # Il morso: si alza sulle zampe di dietro fino a 0,45 s, le zampe davanti in alto e le zanne aperte; morde a 0,5 s, avanti e giù.
    alzato = {'pelvis': rp((24, 0, 0), (0, 0, 2.8)), 'head': r(-14, 0, 0), **due(fang_l=r(0, 30, 0)),
              **zampa('1', 'l', giro=-20, alza=34), **zampa('1', 'r', giro=-20, alza=34), **zampa('2', 'l', giro=-8, alza=18), **zampa('2', 'r', giro=-8, alza=18),
              **zampa('4', 'l', giro=-6), **zampa('4', 'r', giro=-6)}
    morde = {'pelvis': rp((-6, 0, 0), (0, 0, -3.5)), 'head': r(12, 0, 0), **due(fang_l=r(0, -12, 0)),
             **zampa('1', 'l', giro=-24, alza=6), **zampa('1', 'r', giro=-24, alza=6), **zampa('4', 'l', giro=14), **zampa('4', 'r', giro=14),
             **zampa('3', 'l', giro=10), **zampa('3', 'r', giro=10)}
    attacco = appoggia(m, film(m, [(0, {}), (12, alzato), (14, alzato), (15, morde), (18, morde), (27, {})]))

    colpito = appoggia(m, film(m, [(0, {}), (3, {'pelvis': rp((-9, 0, 5), (0, 0.6, 1.6)), 'head': r(-10, 0, 0), **due(fang_l=r(0, 20, 0)), **tutte(alza=10)}), (9, {})]))

    # Muore: raccoglie le zampe, si rovescia sul fianco sinistro e resta sul dorso con le zampe chiuse. La luce che si spegne la fa la scena.
    chiuse = {**tutte(alza=30, piega=60), **due(fang_l=r(0, 20, 0))}
    strette = {**tutte(alza=55, piega=88), **due(fang_l=r(0, -10, 0))}
    morte = appoggia(m, film(m, [(0, {}), (8, {**chiuse, 'pelvis': rp((0, 0, 0), (0, 2, 0))}),
                                 (18, {**chiuse, 'pelvis': rp((0, 0, -100), (0, 6, 0))}),
                                 (28, {**strette, 'pelvis': rp((0, 0, -180), (0, 3, 0))}), (36, {**strette, 'pelvis': rp((0, 0, -180), (0, 3, 0))})]), 26)
    return [('idle', funzione(m, 54, fermo), 'loop'), ('walk', funzione(m, 15, cammina), 'loop'), ('attack', attacco, 'once'), ('hit', colpito, 'once'),
            ('death', morte, 'hold')]


# ---- la Larva di Pozzo ------------------------------------------------------------------------------------------------

# I segmenti, dalla testa alla coda: osso, inizio e fine in z, larghezza e altezza. Fra due segmenti un anello più stretto e scuro.
SEGMENTI = (('seg_1', -11, -5, 8, 7), ('seg_2', -5, 0, 7, 6), ('pelvis', 0, 4, 6, 5), ('seg_4', 4, 8, 5, 4), ('seg_5', 8, 11, 4, 3))


def larva():
    padri = {'pelvis': None, 'seg_2': 'pelvis', 'seg_1': 'seg_2', 'jaw': 'seg_1', 'seg_4': 'pelvis', 'seg_5': 'seg_4'}
    perni = {'pelvis': (0, 2.5, 2), 'seg_2': (0, 2.5, 0), 'seg_1': (0, 3, -5), 'jaw': (0, 2.5, -11), 'seg_4': (0, 2, 4), 'seg_5': (0, 1.5, 8)}
    m = Creatura('pit_grub', perni, lato=128, padri=padri)
    cera = [T['cera'][1], T['cera'][0], T['cera'][0], T['tela'][2]]
    dorso = [T['cera'][0], T['tela'][2], T['tela'][2], T['tela'][1]]
    anello = toni('tela', 2, 1, 1, 0)
    gola = toni('tappeto', 2, 1, 0, 0)

    def pieghe(lato, t, c):
        """Sul dorso e sui fianchi le pieghe della pelle, di traverso; sotto, il ventre più chiaro."""
        if lato == 'up':
            for y in range(1, t.h, 2):
                t.rett(0, y, t.w, 1, c[3])
        elif lato in ('east', 'west'):
            for x in range(1, t.w, 3):
                t.rett(x, 0, 1, max(1, t.h // 3), c[2])
        elif lato == 'down':
            t.rett(0, 0, t.w, t.h, c[0])

    for i, (osso, z0, z1, w, h) in enumerate(SEGMENTI):
        n = i + 1
        # Tondo: un nucleo pieno, e sopra e sotto uno strato più stretto; i bordi in z restano dentro, così fra i segmenti si vede il solco.
        m.cubo(osso, f'segmento_{n}', (-w / 2, 1, z0 + 0.5), (w / 2, h, z1 - 0.5), pelle, cera, decora=pieghe)
        m.cubo(osso, f'dorso_{n}', (-w / 2 + 1, h, z0 + 1), (w / 2 - 1, h + 1, z1 - 1), pelle, dorso, decora=pieghe)
        m.cubo(osso, f'ventre_{n}', (-w / 2 + 1, 0, z0 + 1), (w / 2 - 1, 1, z1 - 1), pelle, cera)
        # La vertebra: una cresta sul dorso, come un'apofisi.
        mezza = 0.5 if z1 - z0 == 4 else 1      # non lunga quanto il dorso, se no le facce davanti e dietro starebbero sullo stesso piano
        m.cubo(osso, f'cresta_{n}', (-0.5, h + 0.5, (z0 + z1) / 2 - mezza), (0.5, h + 1.5 + (n < 3), (z0 + z1) / 2 + mezza), pelle, dorso)
        if osso != 'seg_5':
            m.cubo(osso if z1 <= 0 else SEGMENTI[i + 1][0], f'anello_{n}', (-w / 2 + 1.5, 1.5, z1 - 1), (w / 2 - 1.5, h - 1.5, z1 + 1), pelle, anello)
    m.cubo('seg_5', 'punta', (-1, 0.5, 10), (1, 2.5, 13), pelle, dorso)
    # La bocca tonda davanti: la corona di denti sopra (ferma) e il labbro di sotto, che si apre (`jaw`).
    m.cubo('seg_1', 'bocca', (-2.5, 1.5, -11.5), (2.5, 6.5, -10.5), pelle, gola, decora=bocca_tonda(gola))
    m.cubo('seg_1', 'corona', (-3, 5.5, -12), (3, 7.5, -10), pelle, cera, decora=denti_giu)
    m.cubo('jaw', 'labbro', (-3, 0.5, -12), (3, 2.5, -10), pelle, cera, decora=denti_su)
    m.animazioni = animazioni_larva(m)
    return m


def bocca_tonda(gola):
    def decora(lato, t, c):
        if lato == 'north':
            t.rett(1, 1, t.w - 2, t.h - 2, gola[2])
            t.rett(2, 2, t.w - 4, t.h - 4, NERO)
    return decora


def denti_giu(lato, t, c):
    if lato in ('north', 'down'):
        for x in range(0, t.w, 2):
            t.punto(x, t.h - 1 if lato == 'north' else 0, OSSO[0])


def denti_su(lato, t, c):
    if lato in ('north', 'up'):
        for x in range(1, t.w, 2):
            t.punto(x, 0, OSSO[0])


# Di quanto sale il bacino nel balzo, in unità: la bocca arriva ad altezza della testa di un personaggio (1,5-1,7 m).
SALTO_SU = 23.0


def animazioni_larva(m):
    def fermo(t):
        s = math.sin(math.tau * t)
        return {'seg_2': r(2 + 2 * s, 0, 0), 'seg_1': r(2 + 2 * math.sin(math.tau * t - 0.8), 3 * math.sin(math.tau * t - 0.4), 0), 'jaw': r(4 + 4 * s, 0, 0),
                'seg_4': r(0, 5 * math.sin(math.tau * t + 1), 0), 'seg_5': r(0, 7 * math.sin(math.tau * t + 0.3), 0)}

    # Il cammino: un'onda che va dalla coda alla testa, la gobba che passa da un segmento all'altro, e la coda che ondeggia.
    def cammina(t):
        def gobba(fase):
            return max(0.0, math.sin(math.tau * t - fase))
        return {'pelvis': rp((4 * math.sin(math.tau * t - 1.6), 0, 0), (0, 0.8 * gobba(1.2), 0)), 'seg_4': r(-10 * gobba(0), 4 * math.sin(math.tau * t), 0),
                'seg_5': r(-8 * gobba(-0.8), 6 * math.sin(math.tau * t - 0.6), 0), 'seg_2': r(10 * gobba(2.2), 0, 0), 'seg_1': r(8 * gobba(3.0), 0, 0),
                'jaw': r(3 * gobba(3.0), 0, 0)}

    # Il morso è un balzo (la persona, 16/12/2026). Si acquatta e raccoglie la coda fino a 0,3 s; scatta in alto, la bocca aperta, e morde a 0,467 s
    # ad altezza della testa di un personaggio; ricade a 0,8 s e torna in posa a 1 s. La radice resta a z = 0: in avanti la porta il gioco (SNZ-175),
    # coi tempi e la strada scritti in ELENCO.md. In su la porta la clip.
    acquattata = {'pelvis': rp((-4, 0, 0), ZERO), 'seg_2': r(-2, 0, 0), 'seg_1': r(-4, 0, 0), 'seg_4': r(0, 30, 0), 'seg_5': r(0, 50, 0), 'jaw': r(6, 0, 0)}
    stacco = {'pelvis': rp((38, 0, 0), (0, SALTO_SU * 0.45, 0)), 'seg_2': r(12, 0, 0), 'seg_1': r(-6, 0, 0), 'seg_4': r(-20, 10, 0), 'seg_5': r(-20, 15, 0),
              'jaw': r(45, 0, 0)}
    in_alto = {'pelvis': rp((30, 0, 0), (0, SALTO_SU, 0)), 'seg_2': r(14, 0, 0), 'seg_1': r(-26, 0, 0), 'seg_4': r(-24, 0, 0), 'seg_5': r(-28, 0, 0),
               'jaw': r(45, 0, 0)}
    morso = {**in_alto, 'pelvis': rp((26, 0, 0), (0, SALTO_SU, 0)), 'seg_1': r(-20, 0, 0), 'jaw': r(-4, 0, 0)}
    giu = {'pelvis': rp((-12, 0, 0), (0, 2, 0)), 'seg_2': r(-6, 0, 0), 'seg_1': r(10, 0, 0), 'seg_4': r(14, 0, 0), 'seg_5': r(10, 0, 0)}
    attacco = appoggia(m, film(m, [(0, {}), (9, acquattata), (11, stacco), (13, in_alto), (14, morso), (16, morso), (24, giu), (30, {})]))

    colpito = appoggia(m, film(m, [(0, {}), (3, {'seg_2': r(14, 0, 0), 'seg_1': r(10, 0, 0), 'seg_4': r(-12, 0, 0), 'seg_5': r(-10, 0, 0), 'jaw': r(20, 0, 0)}), (9, {})]))

    # Muore: si gira sul fianco e si arrotola a C, la testa verso la coda.
    girata = {'pelvis': rp((0, 0, 30), (0, 1, 0)), 'seg_2': r(0, 40, 0), 'seg_1': r(0, 55, 0), 'jaw': r(30, 0, 0), 'seg_4': r(0, -50, 0), 'seg_5': r(0, -60, 0)}
    morte = appoggia(m, film(m, [(0, {}), (6, {'seg_2': r(20, 0, 0), 'seg_1': r(16, 0, 0), 'jaw': r(30, 0, 0), 'seg_4': r(-10, 0, 0)}),
                                 (22, girata), (30, {**girata, 'pelvis': rp((0, 0, 34), (0, 1, 0))})]), 22)
    return [('idle', funzione(m, 60, fermo), 'loop'), ('walk', appoggia(m, funzione(m, 24, cammina)), 'loop'), ('attack', attacco, 'once'),
            ('hit', colpito, 'once'), ('death', morte, 'hold')]


# ---- le misure ----------------------------------------------------------------------------------------------------------

def misure(m, colpo, chi):
    """Stampa e controlla: ingombri, pieghe, pavimento, cicli chiusi; e dove arrivano `chi` (i cubi) all'istante del colpo."""
    guai = []
    tutti = [v for _, _, otto in m.vertici({}) for v in otto]
    tri = 2 * sum(f['texture'] is not None for _, c in m.cubi for f in c['faces'].values())
    print(f'\n{m.nome}: {len(m.cubi)} cubi, {tri} triangoli; a riposo', *(f'{a} {min(v[i] for v in tutti) * METRI:.2f}…{max(v[i] for v in tutti) * METRI:.2f} m' for i, a in enumerate('xyz')))
    for c in m.cubi:
        d = [b - a for a, b in zip(c[1]['from'], c[1]['to'])]
        if any(v != int(v) for v in d):
            guai.append(f'{m.nome}: {c[1]["name"]} misura {d}')
    for nome, pose, ciclo in m.animazioni:
        n = len(pose) - 1
        bassi = [m.basso(p) for p in pose]
        cime = [max(v[1] for _, _, otto in m.vertici(p) for v in otto) for p in pose]
        print(f'  {nome}: {n / FPS:.2f} s ({ciclo}); cima {min(cime) * METRI:.2f}…{max(cime) * METRI:.2f} m; da terra {min(bassi):.2f}…{max(bassi):.2f} unità, alla fine {bassi[-1]:.2f}')
        for osso in m.padri:
            if m.padri[osso] is None:
                continue
            peggio = max(range(n + 1), key=lambda i: angolo(pose[i][osso]['rotation']))
            if angolo(pose[peggio][osso]['rotation']) > LIMITI.get(osso, 90) - 0.2:
                guai.append(f'{m.nome}, {nome}: {osso} gira di {angolo(pose[peggio][osso]["rotation"]):.1f}° al campione {peggio}')
        if min(bassi) < -0.25:
            guai.append(f'{m.nome}, {nome}: sotto il pavimento di {-min(bassi):.2f}')
        if ciclo == 'loop' and any(math.dist(pose[0][o][c], pose[-1][o][c]) > 0.01 for o in m.padri for c in ('rotation', 'position')):
            guai.append(f'{m.nome}, {nome}: il ciclo non si chiude')
        if nome == 'death' and bassi[-1] > 0.05:
            guai.append(f'{m.nome}, death: finisce sospeso a {bassi[-1]:.2f}')
        if nome == 'attack':
            punte = [v for _, c, otto in m.vertici(pose[colpo]) if c in chi for v in otto]
            print(f'     colpo al campione {colpo} ({colpo / FPS:.3f} s): {", ".join(chi)} a {-min(v[2] for v in punte) * METRI:.2f} m davanti al centro, alti {min(v[1] for v in punte) * METRI:.2f}…{max(v[1] for v in punte) * METRI:.2f} m')
    if 'walk' in dict((n, p) for n, p, _ in m.animazioni) and 'foot_l' in m.padri:
        pose = dict((n, p) for n, p, _ in m.animazioni)['walk']
        print('     walk, punta della zampa 4 sinistra (y, z):', *(f'{min(v[1] for _, c, o in m.vertici(p, lambda x: x == "foot_l") for v in o):.1f}/{min(v[2] for _, c, o in m.vertici(p, lambda x: x == "foot_l") for v in o):.1f}' for p in pose))
    return guai


BESTIE = {'lantern_spider': (ragno, 15, ('zanna_l', 'zanna_r')), 'pit_grub': (larva, 14, ('corona', 'labbro'))}

if __name__ == '__main__':
    leggi = argparse.ArgumentParser(description='Disegna il Ragno di Lume e la Larva di Pozzo.')
    leggi.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    solo, guai = leggi.parse_args().misure, []
    for nome, (fai, colpo, chi) in BESTIE.items():
        modello = fai()
        guai += misure(modello, colpo, chi)
        if not solo:
            modello.scrivi()
            print('   scritto')
    print(*guai, sep='\n')
    sys.exit(bool(guai))
