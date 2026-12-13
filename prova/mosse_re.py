"""Le mosse del Re dei Lumi (SNZ-5), per genera_re.py: la Giravolta, il Salto del lampione, il buio, la riaccensione e l'inciampo.

Il corpo si muove sul posto. Nella Giravolta è il codice che lo porta avanti: i piedi sono disegnati per quella strada, `AVANZA` unità da `GIRI[0]` a
`GIRI[1]`, e lì non scivolano.
"""
import math

import creature
from creature import ANDATURE, ZERO, angolo, gira, gradi, inversa, matrice, meno, mischia, parte, per, piu, pista
from genera_goblin import con
from genera_mercanti import con_mano

GIRI, AVANZA = (28, 64), 64.0       # i campioni in cui il corpo avanza, a velocità costante, e di quanto (3 m)
INCIAMPA = 74                       # il campione della Giravolta da cui parte l'inciampo
PIANTA, STACCO, IMPATTO = 24, 31, 57
PUNTALE = 9, 13.5, 29.5             # il piede del lampione, in fondo al palo
CADUTO = 11.0, 0.0, -24.0           # dove batte, nel Salto
SOFFIO, BUIO = 37, 54               # quando si spengono le candele, e poi il lampione
TORNA_LUCE, TORNA_FUOCO = 6, 15     # quando si riaccendono il lampione, e poi la corona
SPENTE = -3.5
TIRA, COLMO, PIOMBA = 33, 42, 51    # il lampione si stacca da terra con lui, è in cima, e comincia a cadere


def volo(i):
    """Di quanto il bacino sta sopra la guardia, nel Salto: il tirone, la salita che si spegne, il colmo quasi fermo, e il crollo in un quinto di secondo."""
    if i >= PIOMBA:
        return 57.6 - 66.1 * ((i - PIOMBA) / (IMPATTO - PIOMBA)) ** 1.8
    for da, a, y0, y1, v0, v1 in ((STACCO, TIRA, -1.6, 12.0, 5.5, 8.0), (TIRA, COLMO, 12.0, 57.0, 8.0, 0.6), (COLMO, 47, 57.0, 58.6, 0.6, 0.0), (47, PIOMBA, 58.6, 57.6, 0.0, -0.8)):
        if i <= a:
            t, largo = (i - da) / (a - da), a - da
            return y0 * (1 + 2 * t) * (1 - t) ** 2 + v0 * largo * t * (1 - t) ** 2 + y1 * t * t * (3 - 2 * t) - v1 * largo * t * t * (1 - t)


# ---- attrezzi ---------------------------------------------------------------------------------------------------------------

def sopra(m, dove):
    """Il palo non va sotto il pavimento: se ci andrebbe, sale di quanto manca."""
    suoi = [meno(v, m.perni['weapon']) for _, _, otto in m.vertici({}, lambda o: o == 'weapon') for v in otto]

    def valore(i):
        v = dove(i)
        r = matrice(v[:3])
        return (*v[:4], v[4] - min(0.0, min(gira(r, w)[1] for w in suoi) + v[4]), v[5])
    return valore


def dritto(m, giro, terra):
    """Il palo col piede in `terra`, girato così: tre gradi e il punto del perno."""
    return (*giro, *meno(terra, gira(matrice(giro), meno(PUNTALE, m.perni['weapon']))))


class Sinistra:
    """Una posa già fatta di cui si muove solo il braccio sinistro, come lo vuole `con_mano`."""

    def __init__(self, m, posa):
        self.m, self.posa, self.perni = m, posa, m.perni

    def mondo(self, posa):
        return self.m.mondo(posa)

    def ossa(self, c):
        return {**self.posa, 'upper_arm_l': {**self.posa['upper_arm_l'], 'rotation': tuple(c['braccio_l'])}, 'forearm_l': {**self.posa['forearm_l'], 'rotation': tuple(c['gomito_l'])}}


def afferra(m, pose, meta, quanto, palmo=(-8, 10.5, -1.5)):
    """La mano sinistra va a prendere `meta(i, posa)`, un punto del mondo, per quanto dice `quanto(i)`: 0 fa ciò che faceva, 1 ci sta."""
    prima = None
    for i, o in enumerate(pose):
        q = quanto(i)
        if q <= 0.001:
            prima = None
            continue
        da = prima or (o['upper_arm_l']['rotation'], o['forearm_l']['rotation'])
        c = con_mano(Sinistra(m, o), {'braccio_l': da[0], 'gomito_l': da[1]}, 'l', palmo, meta(i, o), 0.01)
        prima = c['braccio_l'], c['gomito_l']
        for osso, g in zip(('upper_arm_l', 'forearm_l'), prima):
            g = mischia(o[osso]['rotation'], g, q)
            # Un soffio sotto il limite di piega, anche se la mano resta un po' più in là.
            o[osso] = {**o[osso], 'rotation': gradi(parte(matrice(g), min(1.0, 88 / max(1e-6, angolo(g)))))}
    return pose


def sul(m, o, osso, punto):
    """Dove sta nel mondo un punto dato a riposo su `osso`."""
    r, p = m.mondo(o)[osso]
    return piu(p, gira(r, meno(punto, m.perni[osso])))


def corona(pose, curva):
    """La corona si muove per conto suo, sulla testa: tre gradi e tre unità in più di quelli del ritardo."""
    for i, o in enumerate(pose):
        v = curva(i)
        o['crown'] = {'rotation': piu(o['crown']['rotation'], v[:3]), 'position': tuple(v[3:])}
    return pose


def ferma_la_corona(m, pose, quando, giro, abbassa, peso):
    """La corona tenuta in mano: ferma nel mondo dov'era al campione `quando`, dritta come dice `giro`, e più giù di `abbassa(i)`."""
    da = sul(m, pose[quando], 'crown', m.perni['crown'])
    for i, o in enumerate(pose):
        q = peso(i)
        if q > 0:
            rt, pt = m.mondo(o)['head']
            posto = piu(da, (0, -abbassa(i), 0))
            c = {'rotation': gradi(per(inversa(rt), matrice(giro))), 'position': meno(gira(inversa(rt), meno(posto, pt)), meno(m.perni['crown'], m.perni['head']))}
            o['crown'] = {canale: mischia(o['crown'][canale], c[canale], q) for canale in c}
    return pose


# ---- la Giravolta -------------------------------------------------------------------------------------------------------------

def giravolta(g, m, b, fermo):
    """Quasi un secondo avvolto su se stesso; poi due giri interi sui piedi, uno alla volta, col lampione teso e il mantello che si apre; poi il lampione
    lo trascina ancora un po', e resta piegato e scoperto. Dà le pose, e i comandi con cui l'inciampo prosegue."""
    n = 100
    imbarda = pista([(0, (-10,)), (14, (-27,)), (27, (-46,)), (33, (26,)), (60, (584,)), (66, (696,)), (71, (738,)), (76, (748,)), (86, (746,)), (n, (710,))])
    bacino = pista([(0, b['bacino'][:4]), (14, (0.8, -3.6, 2.0, 1)), (27, (1.0, -5.0, 2.6, 2)), (34, (0, -3.9, -0.5, -4)), (58, (0, -3.7, 0, -3)), (66, (-0.5, -4.4, -2.5, -8)),
                    (74, (-1.0, -6.0, -3.4, -14)), (80, (-1.0, -6.4, -3.4, -16)), (86, (-1.0, -5.8, -3.2, -14)), (n, b['bacino'][:4])])

    def strada(i):
        return AVANZA * max(0.0, min(1.0, (i - GIRI[0]) / (GIRI[1] - GIRI[0])))

    # I piedi: quali campioni uno sta a terra, su che punto del pavimento gira la pianta, e i gradi con cui arriva e con cui se ne va.
    def a_riposo(lato, piede):
        x, _, z, _, y = piede
        perno = m.perni[f'foot_{lato}']
        avanti = gira(matrice((0, y, 0)), (0, 0, -4))
        return perno[0] + x + avanti[0], perno[2] + z + avanti[2]
    inizio = {'l': (-1.5, 0, -9.0, 0, 20), 'r': (2.4, 0, 5, 0, -34)}
    fine_l, fine_r = a_riposo('l', (-2.5, 0, -9.0, 0, 24)), a_riposo('r', (3.4, 0, 5, 0, -26))
    mette, toglie = pista([(4, (0,)), (14, (1,))]), pista([(86, (0,)), (n, (1,))])
    r1, l2, r3, l4 = (min(i for i in range(28, n) if imbarda(i)[0] >= v) for v in (80, 262, 442, 622))
    r5 = l4 + 8

    def mezzo(a, c):
        return -strada((a + c) / 2)
    appoggi = {
        'l': [(-9, r1, a_riposo('l', inizio['l']), 20, 86), (l2, r3, (-3.5, mezzo(l2, r3)), imbarda(l2)[0] + 34, imbarda(r3)[0] - 34), (l4, 999, (fine_l[0], fine_l[1] - AVANZA), imbarda(l4)[0] + 46, 744)],
        'r': [(-9, 29, a_riposo('r', inizio['r']), -34, -34), (r1, l2, (-3.0, mezzo(r1, l2)), imbarda(r1)[0] + 26, imbarda(l2)[0] - 42), (r3, l4, (-3.0, mezzo(r3, l4)), imbarda(r3)[0] + 26, imbarda(l4)[0] - 42),
              (r5, 999, (fine_r[0], fine_r[1] - AVANZA), 694, 694)]}

    def poggia(quale, i):
        """La caviglia nel modello e quanto è girato il piede, al campione `i` di un appoggio."""
        da, a, (x, z), y0, y1 = quale
        # Il primo si gira da quando parte il corpo, l'ultimo finché il corpo si ferma.
        da, a = max(da, 28), min(a, 74)
        y = y0 + (y1 - y0) * max(0.0, min(1.0, (i - da) / max(1, a - da)))
        v = gira(matrice((0, y, 0)), (0, 0, -4))
        return x - v[0], z - v[2] + strada(i), y

    def nel_corpo(stato, i):
        x, z, y = stato
        p = gira(matrice((0, -imbarda(i)[0], 0)), (x - bacino(i)[0], 0, z - bacino(i)[2]))
        return p[0], p[2], y - imbarda(i)[0]

    def piede(lato, i):
        perno = m.perni[f'foot_{lato}']
        suo = next((q for q in appoggi[lato] if q[0] <= i <= q[1]), None)
        if suo:
            (x, z, y), su, punta = poggia(suo, i), 0.0, 0.0
        else:
            prima, dopo = next((p, d) for p, d in zip(appoggi[lato], appoggi[lato][1:]) if p[1] < i < d[0])
            t = (i - prima[1]) / (dopo[0] - prima[1])
            x, z, y = mischia(nel_corpo(poggia(prima, prima[1]), prima[1]), nel_corpo(poggia(dopo, dopo[0]), dopo[0]), ANDATURE['dolce'](t))
            # La gamba libera sta larga, un po' indietro, e bassa.
            arco = math.sin(math.pi * t)
            p = gira(matrice((0, imbarda(i)[0], 0)), (x + (-3.5 if lato == 'l' else 3.5) * arco, 0, z + 4.0 * arco))
            x, z, y = p[0] + bacino(i)[0], p[2] + bacino(i)[2], y + imbarda(i)[0]
            su, punta = 1.6 * arco, -7 * arco
        c = x - perno[0], su, z - perno[2], punta, y
        # All'inizio viene dalla guardia e alla fine ci torna: un passetto.
        for t in (1 - mette(i)[0], toglie(i)[0]):
            if t > 0:
                quale = b[f'piede_{lato}']
                c = mischia(c, (*quale[:4], quale[4] + 360 * round((c[4] - quale[4]) / 360)), t)
                c = c[0], c[1] + 1.2 * math.sin(math.pi * t), *c[2:]
        return c

    piste = {
        'busto': pista([(0, b['busto']), (14, (5, -12, 0)), (27, (6, -13, 0)), (34, (-2, 10, 5)), (58, (-2, 9, 5)), (68, (-9, 10, 0)), (80, (-13, 5, 0)), (86, (-11, 6, 0)), (n, b['busto'])]),
        'testa': pista([(0, b['testa']), (14, (-1, 27, 0)), (27, (-2, 28, 0)), (33, (6, 22, -6)), (58, (6, 22, -6)), (70, (14, -16, 0)), (80, (-8, -14, 0)), (86, (-4, -12, 0)), (n, b['testa'])]),
        'braccio_l': pista([(0, b['braccio_l']), (14, (66, 10, -12)), (27, (66, 10, -14)), (35, (4, 0, -72)), (60, (4, 0, -76)), (70, (-30, 0, -56)), (81, (6, 0, -20)), (87, (10, 0, -22)), (n, b['braccio_l'])]),
        'gomito_l': pista([(0, b['gomito_l']), (14, (10, 0, 0)), (27, (10, 0, 0)), (36, (14, 0, 0)), (60, (12, 0, 0)), (70, (38, 0, 0)), (81, (18, 0, 0)), (n, b['gomito_l'])]),
        'mano_l': pista([(0, b['mano_l']), (14, (26, 0, 0)), (27, (26, 0, 0)), (36, (-20, 0, 0)), (60, (-24, 0, 0)), (72, (10, 0, 0)), (84, (0, 0, 0)), (n, b['mano_l'])]),
        'orecchio_l': pista([(0, ZERO), (14, (0, 16, 12)), (27, (0, 16, 12)), (35, (0, 40, 0)), (60, (0, 40, 0)), (72, (0, -16, -6)), (82, (0, -6, -14)), (n, ZERO)]),
        'orecchio_r': pista([(0, ZERO), (14, (0, -16, -12)), (27, (0, -16, -12)), (35, (0, 22, 0)), (60, (0, 22, 0)), (72, (0, 30, 6)), (82, (0, 6, 14)), (n, ZERO)])}

    def comandi(i):
        x, y, z, gx = bacino(i)
        return {**{k: b[k] for k in ('braccio_r', 'gomito_r', 'mano_r')}, **{k: v(i) for k, v in piste.items()}, 'bacino': (x, y, z, gx, imbarda(i)[0], 0), 'piede_l': piede('l', i), 'piede_r': piede('r', i)}
    tutti, pose = [comandi(i) for i in range(n + 1)], []
    for i, c in enumerate(tutti):
        for su in (0.25 * k * s for k in range(25) for s in (-1, 1)):
            try:
                pose.append(m.ossa({**c, 'bacino': (c['bacino'][0], c['bacino'][1] + su, *c['bacino'][2:])}))
                break
            except creature.GambaImpossibile:
                pass
        else:
            raise ValueError(f'giravolta: gambe impossibili al campione {i}: {c["piede_l"]} {c["piede_r"]}')
        if abs(su) > 0.6:
            print(f'     giravolta {i}: il bacino si sposta di {su:.2f} perché le gambe arrivino')

    # Il palo, nel corpo che gira: a che angolo sta dal bacino (0 avanti, + a sinistra), quanto lontano, quanto alto, e com'è girato.
    palo = pista([(0, (-32.7, 26.5, 30.2, 86, 10)), (7, (-42, 29, 38, 76, -26)), (14, (-51, 24, 45, 56, -66)), (27, (-42, 25, 46, 46, -68)), (33, (-66, 38, 34, 10, -92)), (40, (-70, 40, 30.5, 3, -84)), (50, (-68, 40, 29, 1, -78)),
                  (60, (-66, 39, 30, 4, -72)), (66, (-46, 37, 28, 2, -20)), (INCIAMPA, (-26, 35, 24, -8, 84)), (80, (-28, 35, 22, -19, 94)), (87, (-28, 35, 22, -19, 94)), (94, (-34, 33, 30, 46, 36)), (n, (-32.7, 26.5, 30.2, 86, 10))])
    storta = pista([(0, (-4,)), (12, (0,)), (90, (0,)), (n, (-4,))])

    def teso(i):
        verso, lontano, alto, alza, giro = palo(i)
        a = math.radians(verso + imbarda(i)[0])
        return alza, giro + imbarda(i)[0], storta(i)[0], -lontano * math.sin(a), alto, -lontano * math.cos(a)
    lampo = sopra(m, teso)
    apre = pista([(27, (0, 0, 0)), (34, (-24, -16, 0)), (42, (-50, -20, 0)), (60, (-56, -18, 0)), (67, (-50, 8, 0)), (74, (-24, 18, 8)), (82, (0, -5, -3)), (90, (0, 0, 0))])
    fuoco = pista([(0, (0,)), (14, (1.0,)), (27, (2.4,)), (40, (3.6,)), (62, (3.6,)), (76, (0,))])
    pose = g.finisci(m, pose, lampo, quanto=lambda i: fuoco(i)[0], apre=apre)
    corona(pose, pista([(28, ZERO * 2), (40, (0, 0, 5, 0, 0, 0)), (60, (0, 0, 5, 0, 0, 0)), (70, (-5, 0, -5, 0, 0, 0)), (82, ZERO * 2)]))
    return pose, tutti[INCIAMPA], lampo(INCIAMPA)


# ---- l'inciampo -----------------------------------------------------------------------------------------------------------------

BENDA = -13, 0, 5, 0, -4.4, -1.0       # la corona sugli occhi: gradi e unità


def inciampo(g, m, b, fermo, prima, comandi, palo):
    """Da dove la Giravolta finisce: pesta il mantello e lo strappo lo tira indietro, la corona gli cade sugli occhi, barcolla di qua e di là appeso al
    palo, annaspa, e se la rimette a posto come se niente fosse."""
    n = 70

    def indietro(v, quale):
        return (*v[:quale], v[quale] - 720, *v[quale + 1:])
    da = {**comandi, 'bacino': indietro(comandi['bacino'], 4), 'piede_l': indietro(comandi['piede_l'], 4), 'piede_r': indietro(comandi['piede_r'], 4)}
    palo = indietro(palo, 1)
    su = con(b, orecchio_l=(0, 30, 16), orecchio_r=(0, -30, -16))
    strappo = con(su, bacino=(0.5, -3.0, 3.4, 12, 16, 0), busto=(10, 6, 0), testa=(22, -6, 0), braccio_l=(60, 0, -64), gomito_l=(20, 0, 0), mano_l=(-30, 0, 0), piede_l=(-2.5, 5.0, -13, 18, 20), piede_r=(3.4, 0, 5, 0, -26))
    giu = con(b, bacino=(0, -5.2, -4.4, -24, 8, 0), busto=(-12, 0, 0), testa=(-18, 4, 0), braccio_l=(-44, 0, -60), gomito_l=(10, 0, 0), mano_l=(-10, 0, 0), piede_l=(-2.5, 0, -14, 0, 16), piede_r=(3.4, 0, 4, -26, -22),
              orecchio_l=(0, -20, -10), orecchio_r=(0, 20, 10))
    destra = con(b, bacino=(3.2, -3.0, 0.6, 4, -18, -7), busto=(4, -6, -8), testa=(4, -10, -14), braccio_l=(58, 0, -66), gomito_l=(24, 0, 0), mano_l=(-26, 0, 0), piede_l=(-1.0, 2.4, -6, -8, 14), piede_r=(6.0, 0, 3, 0, -34),
                 orecchio_l=(0, 10, 18), orecchio_r=(0, -10, 10))
    sinistra = con(b, bacino=(-3.4, -3.2, -0.6, -6, 14, 7), busto=(-5, 8, 8), testa=(6, 14, 14), braccio_l=(76, -6, -30), gomito_l=(6, 0, 0), mano_l=(-20, 0, 0), piede_l=(-5.4, 0, -6, 0, 24), piede_r=(5.0, 2.0, 4, -10, -22),
                   orecchio_l=(0, -10, -10), orecchio_r=(0, 10, -18))
    cerca = con(b, bacino=(-0.6, -2.8, -1.2, -8, -8, 0), busto=(-6, -8, 0), testa=(8, -18, -6), braccio_l=(70, -34, 4), gomito_l=(10, 0, 0), mano_l=(16, 0, 0), piede_l=(-3.6, 0, -6, 0, 20), piede_r=(2.6, 0, 3.4, 0, -26),
                orecchio_l=(0, 12, 12), orecchio_r=(0, -12, -12))
    capisce = con(b, bacino=(0, -2.4, 0, -4, -8, 0), busto=(-4, -2, 0), testa=(4, 4, 6), braccio_l=(54, 40, -40), gomito_l=(70, 0, 0), mano_l=(0, 0, 0), piede_l=(-3.0, 0, -6, 0, 18))
    a_posto = con(capisce, bacino=(0, -1.6, 0.8, 4, -8, 0), busto=(8, -2, 0), testa=(16, 4, 4), orecchio_l=(0, 18, 14), orecchio_r=(0, -18, -14))
    pose = m.film([(0, '', da), (7, 'arriva', strappo), (14, 'parte', giu), (23, 'dolce', destra), (32, 'dolce', sinistra), (40, 'dolce', cerca), (47, 'dolce', capisce), (54, 'dolce', a_posto), (58, 'dolce', a_posto), (n, 'dolce', b)])
    # Il palo: l'alza di scatto, lo ripianta per reggersi, e ci si appende di qua e di là.
    piede = piu(fermo[3:], gira(matrice(fermo[:3]), meno(PUNTALE, m.perni['weapon'])))
    chiodo = piu(piede, (2, 0, -1))
    lampo = sopra(m, pista([(0, palo), (7, (34, 40, 0, 18, 33, -22)), (14, dritto(m, (70, 6, 0), chiodo)), (23, dritto(m, (88, 0, -15), chiodo)), (32, dritto(m, (78, 0, 10), chiodo)), (40, dritto(m, (88, 0, -7), chiodo)),
                            (48, dritto(m, (84, 0, -2), chiodo)), (52, dritto(m, (85, 0, -3), piu(piede, (1, 1.5, -0.5)))), (56, fermo), (n, fermo)]))
    fuoco = pista([(0, (0,)), (8, (1.8,)), (14, (-1.2,)), (30, (0,)), (49, (0,)), (53, (2.6,)), (62, (0,))])
    apre = pista([(0, (0, 0, 0)), (5, (16, 0, -6)), (9, (14, 0, -6)), (16, (-30, 6, 6)), (25, (0, -10, -4)), (34, (0, 10, 4)), (44, (0, 0, 0))])
    pose = g.finisci(m, pose, lampo, quanto=lambda i: fuoco(i)[0], apre=apre, braccio=prima)
    corona(pose, pista([(0, ZERO * 2), (6, (6, 0, -4, 0, 1.5, 0)), (10, (2, 0, 0, 0, 2.6, 0)), (15, BENDA), (18, (-10, 0, 7, 0, -4.0, -1.0)), (23, (-12, 0, 8, 0, -4.4, -1.0)), (32, (-13, 0, 0, 0, -4.4, -1.0)), (49, BENDA),
                        (54, (5, 0, -3, 0, 1.4, 0)), (58, ZERO * 2)]))
    # La mano va al bordo della corona e la spinge su.
    va = pista([(41, (0,)), (48, (1,)), (56, (1,)), (64, (0,))])
    afferra(m, pose, lambda i, o: sul(m, o, 'crown', (-7.5, 57.0, -15.0)), lambda i: va(i)[0])
    # I primi campioni proseguono da dov'era la Giravolta: mantello, corona e fiamme non saltano.
    for i in range(8):
        t = ANDATURE['dolce'](i / 8)
        for osso in ('cloak', 'crown', 'flames', 'blaze'):
            pose[i][osso] = {canale: mischia(prima[osso].get(canale, ZERO), pose[i][osso].get(canale, ZERO), t) for canale in ('rotation', 'position')}
    return pose


# ---- il Salto del lampione ------------------------------------------------------------------------------------------------------

def salto(g, m, b, fermo):
    """Carica il lampione dietro la spalla, lo pianta davanti a sé, si schiaccia e ci si tira su; il palo si stacca da terra e va con lui. In cima, a 4 m, resta
    un attimo sospeso, spalancato, col lampione dietro la testa; poi piomba giù e lo batte a terra. Si schiaccia, rimbalza, e resta appeso al palo, scoperto."""
    n = 88
    carica = con(b, bacino=(0.6, -4.0, 3.4, 6, -24, 0), busto=(9, -10, 0), testa=(2, 22, 0), braccio_l=(72, 0, -16), gomito_l=(16, 0, 0), mano_l=(20, 0, 0), piede_l=(-1.5, 0, -8.0, 0, 16), piede_r=(2.4, 0, 5, 0, -34),
                 orecchio_l=(0, 16, 12), orecchio_r=(0, -16, -12))
    tiene = con(carica, bacino=(0.8, -5.0, 4.0, 8, -28, 0))
    pianta = con(b, bacino=(0.6, -6.4, -1.6, -14, -16, 0), busto=(-13, -5, 0), testa=(12, 12, 0), braccio_l=(70, -30, 10), gomito_l=(20, 0, 0), mano_l=(10, 0, 0), piede_l=(-1.5, 0, -8.0, 0, 16), piede_r=(2.4, 0, 4, 0, -30),
                 orecchio_l=(0, 20, 4), orecchio_r=(0, -20, -4))
    molla = con(pianta, bacino=(0.6, -7.6, -1.0, -20, -16, 0), busto=(-13, -4, 0), testa=(18, 12, 0))
    spinge = con(pianta, bacino=(0.6, -1.6, -2.4, -6, -14, 0), busto=(4, -4, 0), testa=(16, 10, 0), piede_l=(-1.5, 0, -7.0, -24, 12), piede_r=(2.4, 0, 2, -26, -20))

    def in_aria(coscia_l, stinco_l, coscia_r, stinco_r, punta, **altro):
        c = con(b, **altro)
        del c['piede_l'], c['piede_r']
        c['gamba_l'], c['gamba_r'] = (coscia_l, 0, -8, stinco_l, 0, 0, punta, 0, 0), (coscia_r, 0, 7, stinco_r, 0, 0, punta, 0, 0)
        return c
    sale = in_aria(20, -30, -22, -14, -40, bacino=(0.4, 10, -2.6, 2, -12, 0), busto=(10, -4, 0), testa=(14, 10, 0), braccio_l=(70, -20, -6), gomito_l=(20, 0, 0), mano_l=(0, 0, 0), orecchio_l=(0, 0, -24), orecchio_r=(0, 0, 24))
    colmo = in_aria(78, -84, 4, -62, -30, bacino=(-0.6, 18, -2.0, 4, -8, 0), busto=(12, -4, 0), testa=(-12, 10, 0), braccio_l=(14, 0, -82), gomito_l=(14, 0, 0), mano_l=(-26, 0, 0), orecchio_l=(0, 0, 10), orecchio_r=(0, 0, -10))
    sospeso = con(colmo, bacino=(-0.8, 18, -2.0, 9, -10, 0), busto=(13, -6, 0), testa=(-18, 12, 0), braccio_l=(26, 0, -83))
    sospeso['gamba_l'], sospeso['gamba_r'] = (86, 0, -8, -88, 0, 0, -30, 0, 0), (18, 0, 7, -80, 0, 0, -34, 0, 0)
    scende = in_aria(66, -70, 38, -78, -6, bacino=(-0.6, 10, -2.0, -14, -8, 0), busto=(-8, 0, 0), testa=(6, 8, 0), braccio_l=(60, 0, -70), gomito_l=(30, 0, 0), mano_l=(-20, 0, 0), orecchio_l=(0, 10, 38), orecchio_r=(0, -10, -38))
    batte = con(b, bacino=(0, -7.0, -2.6, -18, -4, 0), busto=(-13, 4, 0), testa=(8, 6, 0), braccio_l=(6, 0, -68), gomito_l=(26, 0, 0), mano_l=(0, 0, 0), piede_l=(-4.6, 0, -11, 0, 24), piede_r=(4.4, 0, 6.5, 0, -32),
                orecchio_l=(0, 10, -22), orecchio_r=(0, -10, 22))
    affonda = con(batte, bacino=(0, -8.2, -2.8, -22, -4, 0), testa=(-10, 4, 0), braccio_l=(-14, 0, -40), orecchio_l=(0, 10, -34), orecchio_r=(0, -10, 34))
    rimbalza = con(batte, bacino=(0.2, -4.4, -2.0, -10, -6, 0), busto=(-4, 2, 0), testa=(14, 6, 0), braccio_l=(30, 0, -58), orecchio_l=(0, 10, 20), orecchio_r=(0, -10, -20))
    vuoto = con(batte, bacino=(0.4, -6.6, -2.4, -14, -8, 0), busto=(-13, 0, 0), testa=(-14, 4, -5), braccio_l=(34, 0, -26), gomito_l=(40, 0, 0), orecchio_l=(0, 12, -18), orecchio_r=(0, -12, 18))
    fiato = con(vuoto, bacino=(0.4, -5.8, -2.4, -12, -8, 0), busto=(-11, 0, 0), testa=(-9, 4, -5))
    pose = m.film([(0, '', b), (12, 'dolce', carica), (19, 'dolce', tiene), (PIANTA, 'parte', pianta), (28, 'arriva', molla), (STACCO, 'parte', spinge), (36, 'dolce', sale), (COLMO + 1, 'dolce', colmo), (50, 'dolce', sospeso), (54, 'dolce', scende),
                   (IMPATTO, 'parte', batte), (59, 'arriva', affonda), (64, 'dolce', rimbalza), (70, 'dolce', vuoto), (76, 'dolce', fiato), (n, 'dolce', b)])
    for i in range(STACCO + 1, IMPATTO):
        x, _, z = pose[i]['pelvis']['position']
        pose[i]['pelvis']['position'] = x, volo(i), z
    chiodo = (16.5, 0.0, -17.0)
    terra = pista([(0, fermo), (12, (110, 0, -4, 22, 38, -9)), (19, (118, 0, -5, 22, 40, -6)), (PIANTA, dritto(m, (98, 0, -9), chiodo)), (TIRA, dritto(m, (90, 0, -8), chiodo))])

    def giu(giro, dove):
        v = dritto(m, giro, dove)
        return (*v[:4], v[4] - volo(IMPATTO), v[5])
    # In aria il palo sta col corpo: questi sono i suoi posti come se lui fosse in piedi.
    parte_da = terra(TIRA)
    aria = pista([(TIRA, (*parte_da[:4], parte_da[4] - volo(TIRA), parte_da[5])), (38, (92, 0, -8, 18, 30, -15)), (COLMO + 1, (124, 0, -8, 21, 43, -8)), (PIOMBA, (134, 0, -10, 21, 47, -3)), (54, (120, 0, -9, 18, 44, -14)), (IMPATTO, giu((87, 0, -8), CADUTO))])
    dopo = pista([(IMPATTO, dritto(m, (87, 0, -8), CADUTO)), (60, dritto(m, (84, 0, -6), piu(CADUTO, (0, 2.2, 0)))), (63, dritto(m, (87, 0, -8), CADUTO)), (74, dritto(m, (87, 0, -8), CADUTO)), (81, dritto(m, (88, 0, -5), (15, 5, -21))), (n, fermo)])

    def dove(i):
        if i <= TIRA or i >= IMPATTO:
            return (terra if i <= TIRA else dopo)(i)
        v = aria(i)
        return (*v[:4], v[4] + volo(i), v[5])
    lampo = sopra(m, dove)
    # La corona divampa in cima.
    fuoco = pista([(0, (0,)), (12, (1.2,)), (PIANTA, (2.6,)), (30, (1.0,)), (38, (1.0,)), (COLMO + 1, (4.0,)), (IMPATTO + 1, (4.0,)), (70, (0.4,)), (80, (0,))])
    apre = pista([(26, (0, 0, 0)), (STACCO, (10, 0, 0)), (37, (6, 0, 0)), (COLMO + 1, (-44, 0, 0)), (PIOMBA, (-56, 0, 0)), (55, (-82, 0, 0)), (IMPATTO + 1, (-84, 0, 0)), (66, (-16, 0, 0)), (72, (4, 0, 0)), (78, (0, 0, 0))])
    pose = g.finisci(m, pose, lampo, quanto=lambda i: fuoco(i)[0], apre=apre)
    # Cadendo la corona resta indietro, e gli ricasca in testa.
    corona(pose, pista([(48, ZERO * 2), (54, (5, 0, 4, 0, 1.4, 0)), (57, (4, 0, 4, 0, 1.6, 0)), (60, (-3, 0, -3, 0, 0, 0)), (66, ZERO * 2)]))
    # La sinistra prende il palo, sopra la destra e poi sotto, mentre si tira su.
    tiene_l = pista([(19, (0,)), (PIANTA, (1,)), (36, (1,)), (41, (0,))])

    def sul_palo(i, _):
        v = lampo(i)
        return piu(v[3:], gira(matrice(v[:3]), (0, 0, 3 - 14 * ANDATURE['dolce'](max(0.0, min(1.0, (i - 28) / 12))))))
    return afferra(m, pose, sul_palo, lambda i: tiene_l(i)[0])


# ---- il buio ----------------------------------------------------------------------------------------------------------------------

def soffia(g, m, b, fermo):
    """Si toglie la corona come una torta di compleanno, se la porta davanti alla bocca, prende fiato fino a gonfiarsi, e soffia: le candele. Poi alza la testa
    verso il lampione, e un soffio spegne anche quello. Al buio si rimette la corona."""
    n = 80
    prende = con(b, bacino=(0, -1.6, 0.4, 0, -8, 0), busto=(-4, 2, 0), testa=(-8, 2, 0), braccio_l=(50, 45, -40), gomito_l=(80, 0, 0), mano_l=ZERO, spalla_l=ZERO, spalla_r=ZERO, collo=ZERO)
    porta = con(prende, bacino=(0, -2.4, 0.4, -4, -6, 0), busto=(-6, 4, 0), testa=(-10, -4, 0), braccio_l=(60, 0, -20), gomito_l=(60, 0, 0), orecchio_l=(0, 10, 8), orecchio_r=(0, -10, -8))
    gonfio = con(porta, bacino=(0, -1.6, 2.4, 10, -6, 0), busto=(13, 3, 0), testa=(14, -4, 0), spalla_l=(-0.6, 1.8, 0), spalla_r=(0.6, 1.2, 0), collo=(0, 0.6, 1.0), orecchio_l=(0, 24, 20), orecchio_r=(0, -24, -20))
    via = con(porta, bacino=(0, -3.4, -2.6, -14, -6, 0), busto=(-13, 3, 0), testa=(-4, -2, 0), spalla_l=(0, -0.6, 0), spalla_r=(0, -0.4, 0), collo=(0, -0.4, -2.0), orecchio_l=(0, -18, -16), orecchio_r=(0, 18, 16))
    fine = con(via, bacino=(0, -3.6, -2.8, -15, -6, 0))
    guarda = con(porta, bacino=(0.4, -2.0, 1.0, 6, -14, 0), busto=(10, -6, 0), testa=(22, -16, 0), spalla_l=(-0.3, 1.2, 0), spalla_r=(0.3, 0.8, 0), collo=(0, 0.4, 0.6), orecchio_l=(0, 18, 12), orecchio_r=(0, -18, -12))
    sbuffo = con(guarda, bacino=(0.4, -2.4, -0.6, 0, -16, 0), busto=(4, -8, 0), testa=(25, -14, 0), spalla_l=ZERO, spalla_r=ZERO, collo=(0, 0.4, -2.0), orecchio_l=(0, -12, -12), orecchio_r=(0, 12, 12))
    rimette = con(prende, busto=ZERO, testa=(0, 4, 0))
    fondo = con(b, spalla_l=ZERO, spalla_r=ZERO, collo=ZERO)
    pose = m.film([(0, '', b), (10, 'dolce', prende), (21, 'dolce', porta), (33, 'dolce', gonfio), (SOFFIO, 'parte', via), (42, 'arriva', fine), (50, 'dolce', guarda), (BUIO, 'parte', sbuffo), (58, 'dolce', sbuffo), (67, 'dolce', rimette), (n, 'dolce', fondo)])
    spegne = pista([(0, (0,)), (24, (0.6,)), (33, (1.6,)), (SOFFIO - 1, (0.8,)), (SOFFIO + 2, (SPENTE,))])
    apre = pista([(21, (0, 0, 0)), (33, (8, 0, 0)), (39, (-12, 0, 0)), (50, (4, 0, 0)), (60, (0, 0, 0))])
    pose = g.finisci(m, pose, lambda i: fermo, quanto=lambda i: spegne(i)[0], apre=apre)
    davanti, cala, tiene = (14, 0, 4, -2.0, -12.0, -20.0), pista([(42, (0,)), (50, (3,)), (57, (3,)), (64, (0,))]), pista([(16, (0,)), (24, (1,)), (57, (1,)), (64, (0,))])
    corona(pose, pista([(10, ZERO * 2), (15, (6, 0, 0, -1.5, 7.0, -5.0)), (23, davanti), (57, davanti), (64, (4, 0, 0, -1.5, 6.0, -5.0)), (69, ZERO * 2)]))
    ferma_la_corona(m, pose, 41, (6, -6, 3), lambda i: cala(i)[0], lambda i: tiene(i)[0])
    va = pista([(3, (0,)), (10, (1,)), (69, (1,)), (77, (0,))])
    return afferra(m, pose, lambda i, o: sul(m, o, 'crown', (-7.5, 57.5, -14.0)), lambda i: va(i)[0])


def riaccende(g, m, b, fermo):
    """Riappare fermo, al buio. Il lampione si riaccende di colpo; lui alza il mento e fa schioccare le dita, e divampa la corona."""
    n = 34
    alza = con(b, bacino=(0, -1.6, 0.8, 2, -10, 0), busto=(6, -3, 0), testa=(10, 12, 2), braccio_l=(50, 30, -38), gomito_l=(84, 0, 0), mano_l=(30, 0, 0), orecchio_l=(0, 10, 8), orecchio_r=(0, -10, -8))
    schiocca = con(alza, bacino=(0, -2.0, 0.2, -2, -10, 0), busto=(2, -3, 0), testa=(16, 12, 2), mano_l=(-34, 0, 0), orecchio_l=(0, 26, 18), orecchio_r=(0, -26, -18))
    pose = m.film([(0, '', b), (TORNA_LUCE - 1, 'dolce', b), (13, 'dolce', alza), (TORNA_FUOCO, 'parte', schiocca), (21, 'dolce', schiocca), (n, 'dolce', b)])
    fuoco = pista([(TORNA_FUOCO - 1, (SPENTE,)), (TORNA_FUOCO + 1, (4.0,)), (21, (3.0,)), (30, (0,))])
    return g.finisci(m, pose, lambda i: fermo, quanto=lambda i: fuoco(i)[0], apre=lambda i: ZERO)
