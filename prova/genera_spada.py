"""Genera i colpi di spada e i gesti con cui si estrae un'arma, del corpo comune, in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_spada.py            riscrive `attack`, `attack_2`, `attack_3`, `attack_draw`, `draw_hip_back` e `draw_back`, e lascia il resto com'è
    python prova/genera_spada.py --misure   stampa velocità, filo e pieghe a ogni campione, senza scrivere

Una posa dice dove stanno bacino, busto e piedi, dov'è il pugno, dove punta la lama e verso dove guarda il filo: spalla, gomito e polso si ricavano,
entro BendLimits. Il gomito è un cardine e l'avambraccio gira su di sé; la spalla può rientrare un poco verso il petto. I tre colpi cominciano dove
finisce quello prima: fendente da destra in alto a sinistra in basso, rovescio da sinistra a destra, e il terzo dall'alto, più pesante.
`attack_draw` è il fendente d'estrazione: la lama esce dal fodero tagliando. Come la lama scorre nel fodero lo decide il gioco (`DrawMotion`), e qui
si ripetono gli stessi conti (`fodero`). ARCHITETTURA §7.4, «Il colpo con l'arma» e «Le armi riposte». Solo libreria standard.
"""
import json
import math
import sys
import uuid

from creature import ANDATURE, FPS, ZERO, angolo, essenziali, gira, gradi, inversa, matrice, meno, mischia, per, piu, vicini
from genera_classi import PUGNO_L, PUGNO_R, guerriero
from genera_corsa import FILE
from genera_mercanti import risolvi

SPAZIO = uuid.UUID('6f1d3a52-5b0e-5c0b-9a57-0c5a11200176')
UNO = ((1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0))

# ---- il fodero, gli stessi conti di DrawMotion -------------------------------------------------------------------------------

BOCCA, PENDE = (-5.25, 18.5, -2.5), (0.0, 0.447214, -0.894427)       # la bocca, e dalla punta all'elsa a riposo
VERSO = (0.82, 0.30, -0.48)                                          # dove guarda l'elsa quando la lama esce: lì il braccio ci arriva
DENTRO, FUORI = 3.0, 16.0                                            # quanto il pugno sta oltre la bocca a lama dentro, e quanta strada fa la lama
PRESA, LIBERA = 0.3, 0.55                                            # a che punto del gesto la mano è sull'elsa, e la lama è fuori


def liscia(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def unitario(v):
    lungo = math.sqrt(sum(x * x for x in v))
    return tuple(x / lungo for x in v)


def croce(a, b):
    return a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]


def punto(a, b):
    return sum(x * y for x, y in zip(a, b))


def attorno_a(asse, gradi_):
    (x, y, z), r = unitario(asse), math.radians(gradi_)
    s, c = math.sin(r), math.cos(r)
    u = 1 - c
    return ((c + x * x * u, x * y * u - z * s, x * z * u + y * s), (y * x * u + z * s, c + y * y * u, y * z * u - x * s), (z * x * u - y * s, z * y * u + x * s, c + z * z * u))


def pende(p):
    """Quanto il fodero è girato verso la mano, da 0 a 1."""
    return liscia((p - 0.4 * PRESA) / (0.6 * PRESA + 0.4 * (LIBERA - PRESA))) * (1 - liscia((p - LIBERA) / (0.7 * (1 - LIBERA))))


def fodero(p):
    """Nel bacino: dove sta il pugno sull'elsa, dove punta la lama e dove guarda il filo, al punto `p` del gesto."""
    verso = unitario(VERSO)
    quanto = math.degrees(math.acos(punto(PENDE, verso))) * pende(p)
    giro = attorno_a(croce(PENDE, verso), quanto)
    asse = gira(giro, PENDE)
    su = gira(giro, (0.0, 0.894427, 0.447214))
    esce = DENTRO + FUORI * liscia((p - PRESA) / (LIBERA - PRESA))
    return piu(BOCCA, tuple(v * esce for v in asse)), tuple(-v for v in asse), tuple(-v for v in su)


# ---- il braccio che porta la spada ---------------------------------------------------------------------------------------------

CORPO = guerriero()
IMPUGNA = {lato: tuple(gira(matrice(CORPO.giro_arma[f'arma_{lato}']), v) for v in ((0.0, 0.0, -1.0), (0.0, -1.0, 0.0))) for lato in 'lr'}
PUGNI = {'l': PUGNO_L, 'r': PUGNO_R}


def gomito(piega, gira_):
    return gradi(per(matrice((piega, 0, 0)), matrice((0, gira_, 0))))


def braccio(c, v, lato):
    return {**c, f'braccio_{lato}': tuple(v[:3]), f'gomito_{lato}': gomito(v[3], v[4]), f'mano_{lato}': tuple(v[5:8])}


def risolto(errore, v, giri=60):
    n = len(v)
    for _ in range(giri):
        e = errore(v)
        j = [[(a - b) / 0.1 for a, b in zip(errore([w + 0.1 * (i == k) for k, w in enumerate(v)]), e)] for i in range(n)]
        passo = risolvi([[sum(a * b for a, b in zip(j[p], j[q])) + 2e-3 * (p == q) for q in range(n)] for p in range(n)], [-sum(a * b for a, b in zip(j[p], e)) for p in range(n)])
        quanto = min(1.0, 14 / max(1e-9, *map(abs, passo)))
        v = [a + quanto * b for a, b in zip(v, passo)]
        if max(map(abs, passo)) < 0.02:
            break
    return v


def candidati(c, pugno, lama, filo, semi, lato='r', quanto=(0.5, 7.0, 3.0)):
    """Le pose di un braccio che mettono il pugno lì, con la lama e il filo in quei versi: (otto numeri, errore), dalla migliore. Il filo può essere
    l'uno o l'altro dei due della lama. Il verso della lama conta più del posto del pugno: è quello che si vede."""
    lama = unitario(lama)
    filo = unitario(meno(filo, tuple(v * punto(filo, lama) for v in lama)))
    mondo = CORPO.mondo(CORPO.ossa(braccio(c, [0.0] * 8, lato)))
    (rt, _), spalla = mondo['torso'], mondo[f'upper_arm_{lato}'][1]
    giu_g, giu_m = (meno(CORPO.perni[a + lato], CORPO.perni[b + lato]) for a, b in (('forearm_', 'upper_arm_'), ('hand_', 'forearm_')))
    nel_pugno, (avanti, sotto), (al_posto, alla_lama, al_filo) = meno(PUGNI[lato], CORPO.perni[f'hand_{lato}']), IMPUGNA[lato], quanto
    fuori = []
    for segno in (1, -1) if lato == 'r' else (1,):
        def errore(v):
            g = gomito(v[3], v[4])
            r = per(rt, matrice(v[:3]))
            q = piu(spalla, gira(r, giu_g))
            r = per(r, matrice(g))
            q = piu(q, gira(r, giu_m))
            r = per(r, matrice(v[5:8]))
            troppo = [max(0.0, angolo(v[:3]) - 84), max(0.0, angolo(g) - 86), max(0.0, angolo(v[5:8]) - 56), max(0.0, 4 - v[3]), max(0.0, v[3] - 86), max(0.0, abs(v[4]) - 75)]
            return [*(al_posto * (a - b) for a, b in zip(piu(q, gira(r, nel_pugno)), pugno)), *(alla_lama * (a - b) for a, b in zip(gira(r, avanti), lama)),
                    *(al_filo * (segno * a - b) for a, b in zip(gira(r, sotto), filo)), *(0.5 * x for x in troppo), *(0.004 * x for x in v)]
        for da in semi:
            v = risolto(errore, list(da))
            e = errore(v)
            costo = sum(x * x for x in e)
            if all(math.dist(v, w) > 8 for w, _, _ in fuori):
                fuori.append((v, costo, (math.dist(e[:3], ZERO) / al_posto, math.degrees(math.dist(e[3:6], ZERO) / alla_lama), math.degrees(math.dist(e[6:9], ZERO) / al_filo), segno)))
    fuori.sort(key=lambda x: x[1])
    return [x for segno in (1, -1) for x in [f for f in fuori if f[2][3] == segno][:8]]


# Da dove si comincia a cercare il braccio: in alto, avanti, di traverso, indietro, col palmo da una parte o dall'altra.
SEMI = [(x, y, z, 45.0, t, 0.0, 0.0, 0.0) for x, y, z in ((20, 0, 10), (75, 0, 10), (60, 40, 0), (30, -30, 70), (-30, 0, 30)) for t in (-50.0, 10.0, 60.0)]


def in_arco(verso, gradi_, avanti=(0.0, 0.0, -1.0)):
    """La lama a tanti gradi dal davanti nel piano del taglio, dalla parte di `verso`, col filo verso dove va: i gradi calano."""
    alto = unitario(meno(verso, tuple(v * punto(verso, avanti) for v in avanti)))
    s, c = math.sin(math.radians(gradi_)), math.cos(math.radians(gradi_))
    return tuple(c * a + s * b for a, b in zip(avanti, alto)), tuple(s * a - c * b for a, b in zip(avanti, alto))


def posa(bacino, busto, testa, sinistro, piedi=((0, 0, 0, 0, 4), (0, 0, 0, 0, -4)), spalla_r=ZERO, spalla_l=ZERO):
    """Bacino: spostamento e gradi. `sinistro`: i gradi di spalla, gomito (piega, giro) e mano del braccio dello scudo."""
    s, (p, g), mano = sinistro
    return {'bacino': bacino, 'busto': busto, 'testa': testa, 'braccio_l': s, 'gomito_l': gomito(p, g), 'mano_l': mano, 'piede_l': piedi[0], 'piede_r': piedi[1],
            'braccio_r': ZERO, 'gomito_r': ZERO, 'mano_r': ZERO, 'spalla_r': spalla_r, 'spalla_l': spalla_l}


# Lo scudo: raccolto davanti al petto, aperto quando il busto gira a destra, e in guardia.
CHIUSO = (30, 10, -14), (62, 0), ZERO
APERTO = (-8, 0, -34), (48, 0), ZERO
GUARDIA = (12, 0, -10), (44, 0), ZERO
DIETRO = (-30, 0, -22), (56, 0), ZERO
FERMO = (2, 0, -4), (14, 0), ZERO
PARI = (-0.4, 0, -0.5, 0, 6), (0.4, 0, 0.8, 0, -10)
PASSO = (-0.6, 0, 1.6, -14, 8), (0.6, 0, -3.6, 0, -8)        # il mezzo passo: avanti va il destro, e dietro si alza il tallone
PASSO_2 = (-0.8, 0, -3.4, 0, 12), (0.8, 0, 2.2, -16, -14)
LARGO = (-1.0, 0, 2.6, -22, 10), (0.8, 0, -5.4, 0, -6)

# Ogni chiave: (campione, andatura per arrivarci, la posa, il pugno, (lama, filo)). L'anca parte prima del busto, e il busto prima del braccio.
D1, D2, D3 = (0.72, 0.70, 0.0), (-1.0, -0.06, 0.0), (0.10, 1.0, 0.0)


def colpi():
    riposo = posa((0, -0.3, 0, -1, -4, 0), (-2, -4, 0), (2, 8, 0), GUARDIA, PARI)
    uno = [
        (0, None, posa((0, -0.5, 0.2, 0, -8, 0), (0, -8, 0), (0, 14, 0), GUARDIA, PARI), (9.5, 22, -6), in_arco(D1, 88)),
        (3, 'arriva', posa((0.3, -0.7, 0.6, 2, -20, 0), (2, -14, 0), (-2, 25, 0), CHIUSO, PARI), (10.5, 29.5, -1.0), in_arco(D1, 128)),
        (4, 'dritta', posa((0.1, -1.0, -1.0, -2, 2, 0), (0, -9, 0), (2, 12, 0), CHIUSO, PASSO), (8.6, 29.0, -7.0), in_arco(D1, 72)),
        (5, 'dritta', posa((-0.2, -1.4, -2.4, -5, 18, 0), (-4, 8, 0), (8, -18, 0), APERTO, PASSO), (2.0, 24.5, -11.6), in_arco(D1, -10)),
        (6, 'dritta', posa((-0.4, -1.6, -3.0, -6, 26, 0), (-7, 12, 0), (10, -26, 0), APERTO, PASSO), (-4.4, 19.4, -9.2), in_arco(D1, -84)),
        (7, 'arriva', posa((-0.4, -1.7, -3.1, -6, 28, 0), (-7, 12.5, 0), (10, -27, 0), APERTO, PASSO), (-6.4, 18.2, -7.0), in_arco(D1, -112)),
        (15, 'dolce', posa((-0.3, -1.5, -2.6, -5, 25, 0), (-6, 11, 0), (9, -27, 0), APERTO, PASSO), (-6.4, 18.9, -7.0), in_arco(D1, -108)),
        (24, 'dolce', riposo, (7.5, 16.5, -5.0), ((-0.1, 0.12, -1), (0, -1, 0)))]
    fine = posa((-0.3, -1.5, -2.6, -5, 25, 0), (-6, 11, 0), (9, -27, 0), APERTO, PASSO)
    due = [
        (0, None, fine, (-6.4, 18.9, -7.0), in_arco(D1, -108)),
        (3, 'arriva', posa((-0.4, -1.4, -1.6, -2, 30, 0), (-2, 13, 0), (3, -27, 0), DIETRO, PASSO), (-6.2, 23.6, -7.4), in_arco(D2, 112)),
        (4, 'dritta', posa((0.0, -1.5, -2.2, -3, 10, 0), (-2, 9, 0), (4, -18, 0), DIETRO, PASSO_2), (-2.4, 24.2, -10.8), in_arco(D2, 62)),
        (5, 'dritta', posa((0.3, -1.6, -3.0, -3, -10, 0), (-3, -6, 0), (5, 15, 0), APERTO, PASSO_2), (6.0, 24.2, -12.2), in_arco(D2, -12)),
        (6, 'dritta', posa((0.5, -1.6, -3.2, -3, -22, 0), (-2, -12, 0), (4, 26, 0), GUARDIA, PASSO_2), (12.0, 23.8, -7.6), in_arco(D2, -82)),
        (7, 'arriva', posa((0.5, -1.6, -3.2, -3, -25, 0), (-2, -13, 0), (4, 27, 0), CHIUSO, PASSO_2), (13.4, 23.6, -4.6), in_arco(D2, -108)),
        (15, 'dolce', posa((0.4, -1.4, -2.8, -3, -22, 0), (-2, -12, 0), (4, 27, 0), CHIUSO, PASSO_2), (13.0, 23.2, -5.2), in_arco(D2, -102)),
        (24, 'dolce', riposo, (7.5, 16.5, -5.0), ((-0.1, 0.12, -1), (0, -1, 0)))]
    fine = posa((0.4, -1.4, -2.8, -3, -22, 0), (-2, -12, 0), (4, 27, 0), CHIUSO, PASSO_2)
    tre = [
        (0, None, fine, (13.0, 23.2, -5.2), in_arco(D2, -102)),
        (4, 'dolce', posa((0.2, -0.4, -0.6, 5, -14, 0), (8, -8, 0), (-8, 20, 0), CHIUSO, PARI), (8.0, 32.0, -2.4), in_arco(D3, 118), ),
        (5, 'arriva', posa((0.2, -0.3, -0.2, 6, -12, 0), (9, -7, 0), (-10, 18, 0), CHIUSO, PARI), (7.4, 32.8, -2.0), in_arco(D3, 136)),
        (6, 'dritta', posa((0.0, -1.2, -2.4, -4, 0, 0), (4, -4, 0), (-2, 4, 0), CHIUSO, LARGO), (6.4, 32.2, -7.2), in_arco(D3, 84)),
        (7, 'dritta', posa((-0.2, -2.6, -4.6, -14, 8, 0), (-8, 4, 0), (14, -10, 0), APERTO, LARGO), (4.0, 24.0, -14.4), in_arco(D3, 8)),
        (8, 'dritta', posa((-0.3, -3.3, -5.4, -18, 12, 0), (-12, 6, 0), (22, -14, 0), DIETRO, LARGO), (2.6, 16.2, -15.4), in_arco(D3, -46)),
        (9, 'arriva', posa((-0.3, -3.5, -5.5, -19, 12, 0), (-12.5, 6, 0), (23, -14, 0), DIETRO, LARGO), (2.4, 15.0, -15.0), in_arco(D3, -56)),
        (17, 'dolce', posa((-0.3, -3.1, -5.0, -17, 11, 0), (-11, 5, 0), (20, -13, 0), DIETRO, LARGO), (2.6, 15.6, -14.6), in_arco(D3, -52)),
        (28, 'dolce', riposo, (7.5, 16.5, -5.0), ((-0.1, 0.12, -1), (0, -1, 0)))]
    return uno, due, tre


def estrazione():
    """Il fendente d'estrazione: finché la lama è nel fodero il pugno sta sull'elsa."""
    riposo = posa((0, -0.3, 0, -1, -4, 0), (-2, -4, 0), (2, 8, 0), GUARDIA, PARI)
    return [
        (0, None, posa((0, -0.5, 0.2, -2, 10, 0), (-3, 9, 0), (4, -15, 0), DIETRO, PARI, (-0.6, 0, -0.6)), 0.12),
        (2, 'dritta', posa((-0.2, -1.2, 0.2, -4, 22, 0), (-4, 13.5, 0), (6, -27, 0), DIETRO, PARI, (-1.8, -0.4, -1.4)), PRESA),
        (3, 'dritta', posa((-0.1, -1.3, -0.8, -4, 14, 0), (-4, 11, 0), (6, -22, 0), DIETRO, PASSO, (-1.2, 0, -1.4)), (PRESA + LIBERA) / 2),
        (4, 'dritta', posa((0.0, -1.4, -2.0, -4, 2, 0), (-3, 2, 0), (6, -4, 0), DIETRO, PASSO, (0, 0, -1.2)), LIBERA),
        (5, 'dritta', posa((0.2, -1.5, -2.8, -4, -8, 0), (-2, -7, 0), (5, 13, 0), DIETRO, PASSO), (8.6, 25.6, -11.6), in_arco((-1.0, -0.42, 0.0), 22)),
        (6, 'dritta', posa((0.4, -1.5, -3.0, -3, -18, 0), (-1, -12, 0), (3, 26, 0), DIETRO, PASSO), (12.2, 27.2, -8.0), in_arco((-1.0, -0.42, 0.0), -38)),
        (7, 'arriva', posa((0.4, -1.5, -3.0, -3, -22, 0), (0, -13, 0), (2, 29, 0), DIETRO, PASSO), (13.4, 28.0, -5.2), in_arco((-1.0, -0.42, 0.0), -66)),
        (15, 'dolce', posa((0.3, -1.3, -2.5, -3, -18, 0), (0, -12, 0), (2, 27, 0), DIETRO, PASSO), (13.2, 27.4, -5.6), in_arco((-1.0, -0.42, 0.0), -62)),
        (24, 'dolce', riposo, (7.5, 16.5, -5.0), ((-0.1, 0.12, -1), (0, -1, 0)))]


# Il gesto: venti campioni, e conta solo ciò che sta dal busto in su.
GESTO = 20
IN_PIEDI = (0, 0, 0, 0, 0, 0)


def gesto_destro():
    """La mano va all'elsa, la lama esce lungo il fodero, e con un arco davanti al viso va in guardia."""
    def c(busto, spalla=ZERO):
        return posa(IN_PIEDI, busto, tuple(-v for v in busto), FERMO, spalla_r=spalla)
    return [
        (0, None, c((0, 2, 0)), (7.0, 14.8, -2.0), ((-0.05, -0.05, -1), (0, -1, 0))),
        (3, 'dolce', c((-3, 10, 0), (-1.0, 0, -0.8)), 0.15),
        (6, 'dolce', c((-4, 13.5, 0), (-2.0, -0.4, -1.5)), PRESA),
        (8, 'dritta', c((-2, 6, 0), (-1.2, 0, -1.4)), 0.4),
        (11, 'dritta', c((1, -8, 0), (0, 0, -1.2)), LIBERA),
        (13, 'dritta', c((2, -10, 0), (0, 0, -0.4)), (10.0, 26.6, -8.0), in_arco((-0.9, 0.35, 0.0), 60)),
        (15, 'dritta', c((1, -6, 0)), (10.0, 25.0, -7.6), in_arco((-0.45, 1.0, 0.0), 62)),
        (20, 'dolce', c((0, 0, 0)), (7.0, 15.2, -3.0), ((-0.05, 0.05, -1), (0, -1, 0)))]


def gesto_scudo():
    """La mano va dietro, al bordo dello scudo, lo stacca dalla schiena e lo porta di lato e poi davanti."""
    def c(spalla=ZERO):
        return posa(IN_PIEDI, ZERO, ZERO, FERMO, spalla_l=spalla)
    dietro = (0.2, -0.3, 1.0), (0.4, -1.0, 0.0)
    return [
        (0, None, c(), (-7.5, 14.8, -0.5), ((0, 0, -1), (0, -1, 0))),
        (3, 'dolce', c((0, 0, 0.6)), (-9.5, 18.5, 4.0), dietro),
        (6, 'dolce', c((0.6, 0, 1.4)), (-5.8, 20.5, 5.4), dietro),
        (11, 'dolce', c((0, 0, 0.8)), (-11.0, 20.5, 5.4), dietro),
        (15, 'dolce', c(), (-12.5, 20.0, -2.5), ((0.2, 0, -1), (0, -1, 0))),
        (20, 'dolce', c(), (-8.5, 16.5, -3.5), ((0, 0, -1), (0, -1, 0)))]


ARCO_SU, ARCO_LATO = (-0.707, 0.707, 0.0), (-0.707, -0.707, 0.0)     # come sta riposto: dove vanno i due assi dell'arco
ARCO_DOVE, ARCO_ESCE = (-2, 19.5, 3.5), (-8.0, 9.5, -0.5)


def gesto_arco():
    """La mano sinistra sale dietro la spalla, prende l'arco per il braccio alto, lo sfila in su e lo porta giù davanti."""
    def c(busto, spalla=ZERO):
        return posa(IN_PIEDI, busto, tuple(-v for v in busto), FERMO, spalla_l=spalla)
    return [
        (0, None, c((0, 0, 0)), (-7.0, 14.8, -0.5), ((0, 0, -1), (0, -1, 0))),
        (3, 'dolce', c((0, 5, 0), (0, 0.5, 0.4)), (-13.0, 25.5, -2.0), (ARCO_SU, ARCO_LATO)),
        (6, 'dolce', c((2, 10, 0), (0.6, 1.2, 1.0)), (-9.5, 28.0, 3.5), (ARCO_SU, ARCO_LATO)),
        (11, 'dolce', c((2, 8, 0), (0.4, 1.2, 0.8)), piu(ARCO_DOVE, ARCO_ESCE), (ARCO_SU, ARCO_LATO)),
        (15, 'dolce', c((0, -4, 0)), (-11.5, 24.5, -6.0), ((-0.3, 0.8, -0.5), (-0.8, -0.5, -0.3))),
        (20, 'dolce', c((0, 0, 0)), (-7.5, 15.5, -2.5), gira_arco())]


def gira_arco():
    return tuple(gira(matrice((12, 0, 0)), v) for v in IMPUGNA['l'])


def gesto(*parti):
    """Un gesto solo, da chi dà le sue ossa per primo: il busto lo muove il primo. Le ossa che nessuno usa restano senza chiavi."""
    fuori = []
    for pose in zip(*(f for f, _ in parti)):
        una = {'torso': pose[0]['torso'], 'head': pose[0]['head']}
        for o, (_, lato) in zip(pose, parti):
            una.update({f'{p}_{lato}': o[f'{p}_{lato}'] for p in ('upper_arm', 'forearm', 'hand')})
        fuori.append(una)
    return fuori


def tutte():
    """Nome -> (una posa per campione, come finisce, quanto sbaglia ogni chiave)."""
    fuori = {}
    for nome, chiavi in zip(('attack', 'attack_2', 'attack_3', 'attack_draw'), (*colpi(), estrazione())):
        fuori[nome] = (*film(chiavi), 'once')
    (destro, a), (scudo, b), (arco, c) = film(gesto_destro(), quanto=(1.0, 7.0, 3.0)), film(gesto_scudo(), 'l', (1.0, 1.5, 1.0)), film(gesto_arco(), 'l', (1.0, 5.0, 2.0))
    fuori['draw_hip_back'] = gesto((destro, 'r'), (scudo, 'l')), [*a, *b], 'hold'
    fuori['draw_back'] = gesto((arco, 'l')), c, 'hold'
    return fuori




# ---- dalle chiavi ai campioni ---------------------------------------------------------------------------------------------------

# Quanto costa cambiare modo di tenere il braccio fra una chiave e l'altra: poco, e il polso si rivolta; tanto, e la lama va dove non deve.
CAMBIA = 0.004


def film(chiavi, lato='r', quanto=(0.5, 7.0, 3.0)):
    """Una posa per campione. A ogni chiave il braccio ha più modi di portare lì la spada: si sceglie la fila di pose che sbaglia meno e che cambia meno
    dall'una all'altra; in mezzo si mischiano gli otto numeri."""
    file = []
    for quale, (campione, _, c, *spada) in enumerate(chiavi):
        taglia = quale > 0 and campione - chiavi[quale - 1][0] == 1      # nel taglio la lama non si rivolta
        dentro = isinstance(spada[0], float)
        if dentro:
            r, p = matrice(c['bacino'][3:]), piu(CORPO.perni['pelvis'], c['bacino'][:3])
            pugno, lama, filo = fodero(spada[0])
            spada = piu(p, gira(r, meno(pugno, CORPO.perni['pelvis']))), (gira(r, lama), gira(r, filo))
        (pugno, (lama, filo)), prima = spada, []
        for v, costo, e in candidati(c, pugno, lama, filo, SEMI if lato == 'r' else [(x, -y, -z, g, -t, *m) for x, y, z, g, t, *m in SEMI], lato, quanto):
            if dentro and e[3] < 0:
                continue
            if not file:
                prima.append((costo, [(v, e)]))
                continue
            totale, via = min(((t + CAMBIA * sum((a - b) ** 2 for a, b in zip(v, via[-1][0])) + 40 * (taglia and e[3] != via[-1][1][3]), via) for t, via in file), key=lambda x: x[0])
            prima.append((totale + costo, [*via, (v, e)]))
        file = prima
    _, via = min(file, key=lambda x: x[0])
    fuori, braccia = [], [v for v, _ in via]
    for (a, _, prima, *_), (b, andatura, poi, *_), v, w in zip(chiavi, chiavi[1:], braccia, braccia[1:]):
        for i in range(a, b + (b == chiavi[-1][0])):
            t = ANDATURE[andatura]((i - a) / (b - a))
            fuori.append(CORPO.ossa(braccio({k: mischia(prima[k], poi[k], t) for k in poi}, mischia(v, w, t), lato)))
    return fuori, [(k[0], *e) for k, (_, e) in zip(chiavi, via)]


def animazione(nome, pose, ciclo, animatori):
    """Come la scrive Blockbench, con le chiavi che servono e basta."""
    fuori = {}
    for identita, osso in animatori.items():
        chiavi = []
        for canale, scarto in (('rotation', 0.25), ('position', 0.02)):
            if not any(canale in p.get(osso, {}) for p in pose):
                continue
            valori = [pose[0][osso].get(canale, ZERO)]
            for p in pose[1:]:
                v = p[osso].get(canale, ZERO)
                valori.append(vicini(v, valori[-1]) if canale == 'rotation' else v)
            if canale == 'position' and max(abs(v) for tre in valori for v in tre) < 0.005:
                continue
            for i in essenziali(valori, scarto):
                x, y, z = (round(v, 2) + 0.0 for v in valori[i])
                chiavi.append({'channel': canale, 'color': -1, 'data_points': [{'x': x, 'y': y, 'z': z}], 'interpolation': 'linear', 'time': round(i / FPS, 4),
                               'uuid': str(uuid.uuid5(SPAZIO, f'{nome}/{osso}/{canale}/{i}'))})
        if chiavi:
            fuori[identita] = {'keyframes': chiavi, 'name': osso, 'type': 'bone'}
    return {'anim_time_update': '', 'animators': fuori, 'blend_weight': '', 'length': round((len(pose) - 1) / FPS, 4), 'loop': ciclo, 'loop_delay': '', 'name': nome,
            'override': False, 'snapping': FPS, 'start_delay': '', 'uuid': str(uuid.uuid5(SPAZIO, nome))}


def misure(nome, pose, sbagli):
    print(nome, f'{(len(pose) - 1) / FPS:.2f} s', *('campione %d: pugno a %.1f, lama a %.0f°, filo a %.0f° (%d)' % s for s in sbagli), sep='\n    ')
    for osso, limite in (('torso', 15), ('head', 30), ('hand_l', 60), ('hand_r', 60), ('upper_arm_l', 90), ('upper_arm_r', 90), ('forearm_l', 90), ('forearm_r', 90)):
        piu_su = max(angolo(p[osso]['rotation']) for p in pose if osso in p) if any(osso in p for p in pose) else 0
        print(f'    {osso} {piu_su:.0f}°' + (' OLTRE' if piu_su > limite else ''), end='')
    print()


def main():
    nuove = tutte()
    if '--misure' in sys.argv:
        for nome, (pose, sbagli, _) in nuove.items():
            misure(nome, pose, sbagli)
        return
    modello = json.loads(FILE.read_text(encoding='utf-8'))
    animatori = {i: a['name'] for i, a in next(a for a in modello['animations'] if a['name'] == 'walk')['animators'].items()}
    dove = {a['name']: i for i, a in enumerate(modello['animations'])}
    for nome, (pose, _, ciclo) in nuove.items():
        una = animazione(nome, pose, ciclo, animatori)
        if nome in dove:
            modello['animations'][dove[nome]] = una
        else:
            modello['animations'].append(una)
    with FILE.open('w', encoding='utf-8', newline='') as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent='\t', sort_keys=True, ensure_ascii=False))


if __name__ == '__main__':
    main()
