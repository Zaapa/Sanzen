"""Disegna la segretaria della gilda (SNZ-369, docs/BACHECA_QUEST.md §7 Q-6) in gioco/asset/modelli: modello, texture e animazione.

Sta dietro il bancone di pietra (`amb_bab_bancone`, il piano a 0,875 m) e ci lavora: tiene la tavoletta d'argilla nella sinistra e
ci incide col calamo della destra; ogni tanto alza la testa verso chi arriva. È fatta come i mercanti (prova/genera_mercanti.py): le
15 ossa di base.bbmodel coi pivot suoi, i vestiti nel modello, occhi, bocca e sopracciglia nel modulo della faccia
(`mod_faccia_segretaria`, lo scrive prova/genera_facce.py) sul socket_bocca. I colori sono quelli della città babilonese
(SNZ-357): la veste di smalto blu orlata d'oro, la fascia rossa, i capelli neri col diadema; la pelle è quella del fabbro.
Guarda −Z, la sinistra è −X. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_segretaria.py            scrive il .bbmodel e il PNG
    python prova/genera_segretaria.py --misure   controlla e stampa ingombri e limiti, senza scrivere

Solo libreria standard. Chi la ritocca in Blockbench lo dice qui, se no questo script la riscrive.
"""
import argparse
import math
import sys

import creature
from creature import Creatura, gira, meno, misure, pelle, piu, pista
from genera_ambienti import T, Toppa
from genera_babilonia import COLORI
from genera_goblin import rgb, scossa, segno
from genera_mercanti import COTTA, OCCHI, PUPILLA, braccia, buio_dentro, con_mano, frange, gambe, occhi
from genera_vestiti import ciocche, cuoio, insieme, orlo, stoffa

creature.SUOLA = -6.0, 2.0     # i sandali, come gli stivali dei mercanti


def scala(nome, *quali):
    """Dal più chiaro al più scuro, dai colori della città babilonese (che vanno dallo scuro al chiaro)."""
    toni = rgb(*COLORI['città babilonese, ' + nome])
    return [toni[i] for i in quali]


VESTE = scala('smalto blu', 3, 2, 1, 0)
ORO = scala('oro', 3, 2, 1, 0)
FASCIA = scala('tenda', 3, 2, 1, 0)
CAPELLI = [T['ardesia'][1], T['soffitto'][3], T['soffitto'][1], T['soffitto'][0]]     # neri, col riflesso blu
ARGILLA = scala('pietra', 4, 3, 2, 0)     # l'argilla cruda, chiara: si stacca dalle mani
CALAMO = scala('paglia', 2, 1, 0, 0)
SANDALI = scala('bronzo', 3, 2, 1, 0)
LABBRA = rgb(COLORI['città babilonese, tenda'][2])[0]     # le labbra della faccia (genera_facce.py)
p = COTTA
# Dove si monta la faccia che si muove (prova/genera_facce.py), sulla testa.
FACCIA = (0, 26, -4)


# ---- superfici e decori ----------------------------------------------------------------------------------------------

def liscio(w, h, r, c):
    """L'oro e lo smalto della città: tinta piena, un filo chiaro in cima e uno scuro in fondo."""
    t = Toppa(w, h, c[1])
    if h > 1:
        t.rett(0, 0, w, 1, c[0])
        t.rett(0, h - 1, w, 1, c[2])
    return t


def balza(lato, t, c):
    """L'orlo della veste: la fascia d'oro due righe sopra il fondo e le frange scure sotto."""
    if lato in ('north', 'south', 'east', 'west'):
        t.rett(0, t.h - 3, t.w, 1, ORO[1])
        t.rett(0, t.h - 2, t.w, 1, ORO[2])
        for x in range(0, t.w, 2):
            t.punto(x, t.h - 1, c[3])


def filo_oro(lato, t, c):
    """Il bordo d'oro in fondo alla manica."""
    if lato in ('north', 'south', 'east', 'west'):
        t.rett(0, t.h - 1, t.w, 1, ORO[1])


def cunei(lato, t, c):
    """La tavoletta incisa: righe di segni a cuneo, scuri, sulla faccia di sopra."""
    if lato == 'up':
        for y in range(1, t.h - 1, 2):
            for x in range(1, t.w - 1, 2):
                if (x + y) % 3:
                    t.punto(x, y, c[3])


def rombi(lato, t, c):
    """La fascia della vita: rombi d'oro ogni quattro texel."""
    if lato in ('north', 'south', 'east', 'west'):
        for x in range(1, t.w, 4):
            t.punto(x, 0, ORO[1])
            t.punto(x, 1, ORO[0])


# ---- il modello -------------------------------------------------------------------------------------------------------

def segretaria():
    """Trent'anni, dritta e composta: la veste lunga di smalto blu con l'orlo d'oro, la fascia rossa in vita col pendente a frange, i
    capelli neri raccolti nella crocchia col diadema d'oro, gli orecchini, i bracciali; la tavoletta d'argilla e il calamo."""
    m = Creatura('guild_secretary', {
        'pelvis': (0, 14, 0), 'torso': (0, 16, 0), 'head': (0, 26, -0.5), 'upper_arm': (-6, 24, 0), 'forearm': (-6, 20, 0), 'hand': (-6, 15, 0),
        'thigh': (-2.5, 14, 0), 'shin': (-2.5, 8, 0), 'foot': (-2.5, 2, 0), 'weapon': (6, 12, 0)}, {'weapon': 'hand_r'})

    # La veste: la gonna sul bacino, la parte lunga sulle cosce fino alle caviglie, il pendente a frange davanti.
    m.cubo('pelvis', 'gonna', (-4.5, 8.5, -3.5), (4.5, 15.5, 3.5), stoffa, VESTE)
    m.due('thigh', 'veste', (-6, 1.5, -4.5), (0, 9.5, 4.5), stoffa, VESTE, decora=balza)
    m.cubo('pelvis', 'pendente', (-1.5, 6, -5), (1.5, 15, -4), stoffa, FASCIA, decora=insieme(frange, rombi))

    m.cubo('torso', 'vita', (-3.5, 14.5, -2.5), (3.5, 18.5, 2.5), stoffa, VESTE, senza=('down',))
    m.cubo('torso', 'petto', (-4.5, 18.5, -3), (4.5, 24.5, 3), stoffa, VESTE)
    m.cubo('torso', 'collo', (-1.5, 24, -1.5), (1.5, 26, 1.5), pelle, p, senza=('down',))
    m.cubo('torso', 'scollo', (-2.5, 23, -3.5), (2.5, 24, -2.5), pelle, p)
    m.cubo('torso', 'collana', (-3, 22.5, -4), (3, 23.5, -3), liscio, ORO, decora=segno((1, 0), (3, 0), (5, 0), colore=VESTE[1]))
    m.cubo('torso', 'fascia', (-4, 16, -3), (4, 18, 3), stoffa, FASCIA, decora=rombi)
    m.cubo('torso', 'fibbia', (-1, 15.5, -3.5), (1, 18.5, -2.5), liscio, ORO)

    # La testa: il viso sotto la frangia, i capelli neri raccolti, il diadema col castone blu.
    m.cubo('head', 'cranio', (-3.5, 26, -4), (3.5, 33, 3), pelle, p, decora=occhi(3, ((1, 2), (5, 4)), aperti=False))
    m.cubo('head', 'naso', (-0.5, 28, -5), (0.5, 30, -4), pelle, [p[0], p[0], p[1], p[2]])
    m.due('head', 'gota', (-3, 27.5, -4.5), (-2, 28.5, -3.5), pelle, [p[1], p[1], p[1], p[2]])
    m.due('head', 'sopracciglio', (-3, 30, -5), (-1, 31, -4), ciocche, CAPELLI, gira=(0, 0, 6))
    m.togli('sopracciglio_l', 'sopracciglio_r')
    m.socket('socket_bocca', 'head', FACCIA)
    m.cubo('head', 'calotta', (-4, 30, -3.5), (4, 34, 3.5), ciocche, CAPELLI)
    m.cubo('head', 'frangia', (-4, 32, -4.5), (4, 34, -3.5), ciocche, CAPELLI)
    m.due('head', 'ciocca', (-4.5, 25, -4), (-3.5, 33, 0), ciocche, CAPELLI, decora=orlo)
    m.cubo('head', 'chioma', (-4, 22, 1), (4, 30, 4), ciocche, CAPELLI, decora=orlo)
    m.cubo('head', 'crocchia', (-2.5, 30.5, 3.5), (2.5, 34.5, 6.5), ciocche, CAPELLI)
    m.cubo('head', 'spillone', (-4, 32, 4.5), (4, 33, 5.5), liscio, ORO)
    m.cubo('head', 'diadema', (-5, 31.5, -5.5), (5, 32.5, 4.5), liscio, ORO, senza=('down',))
    m.cubo('head', 'castone', (-1, 31, -6), (1, 33, -5), liscio, VESTE)
    m.due('head', 'orecchino', (-5, 23.5, -2), (-4, 25.5, -1), liscio, ORO)

    # Le braccia: la manica corta orlata d'oro, i bracciali, le mani.
    braccia(m, 1.5, (stoffa, VESTE), (pelle, p), (pelle, p))
    m.due('upper_arm', 'manica', (-8.5, 21, -2.5), (-3.5, 25, 2.5), stoffa, VESTE, decora=insieme(filo_oro, buio_dentro))
    m.due('forearm', 'bracciale', (-8, 16.5, -2), (-4, 17.5, 2), liscio, ORO)
    m.due('hand', 'mano', (-7.5, 11, -1.5), (-4.5, 14, 1.5), pelle, p)
    m.due('hand', 'pollice', (-5.5, 12, -2.5), (-4.5, 14, -1.5), pelle, p)
    gambe(m, 1.5, VESTE, SANDALI)
    m.due('foot', 'punta', (-4.5, 0, -6), (-0.5, 2, -4), cuoio, SANDALI)

    # La tavoletta d'argilla tenuta per il bordo nella sinistra: a riposo pende in piedi, col braccio in avanti sta di piatto e la faccia
    # incisa (−Z a riposo) guarda in su. Il calamo nella destra è l'osso `weapon`, come il martello del fabbro: a riposo punta indietro.
    m.cubo('hand_l', 'tavoletta', TAVOLETTA[0], TAVOLETTA[1], pelle, ARGILLA, decora=cunei)
    m.cubo('weapon', 'calamo', (5.5, 9, -0.5), (6.5, 14, 0.5), liscio, CALAMO, gira=(-GIRO_CALAMO, 0, 0), perno=(6, 12, 0))
    m.cubo('weapon', 'calamo_punta', (5.5, 8, -0.5), (6.5, 9, 0.5), liscio, CAPELLI, gira=(-GIRO_CALAMO, 0, 0), perno=(6, 12, 0))
    m.animazioni = animazioni(m)
    return m


GIRO_CALAMO = 10     # quanto il calamo esce dal pugno verso il dietro, a riposo: col braccio in avanti punta avanti e appena in giù
TAVOLETTA = (-5.5, 6.5, -0.5), (-0.5, 13.5, 0.5)


# ---- l'animazione -------------------------------------------------------------------------------------------------------

# Bacino: x, y, z dal riposo e tre gradi (−x piega in avanti, +y gira a sinistra); +x alza braccio e gomito in avanti. Piedi: x, quota della
# suola, z, e quanto girano in x e in y. Le braccia le mette `con_mano`: la tavoletta bassa davanti al petto, il calamo che la tocca
# di lato; mani, avambracci e calamo restano sempre sotto la base del collo e lontani dal viso (SNZ-369, seconda revisione).
FERMO = {
    'bacino': (0, -0.4, 0, -3, 0, 0), 'busto': (-7, 0, 0), 'testa': (-4, 0, 0),
    'braccio_l': (12, 0, -4), 'gomito_l': (76, 0, 0), 'mano_l': (0, 0, 0), 'braccio_r': (14, 0, 6), 'gomito_r': (76, 0, 0), 'mano_r': (0, 0, 0),
    'piede_l': (-0.5, 0, -0.5, 0, 6), 'piede_r': (0.5, 0, 0.5, 0, -6)}
TIENE = (-3, 19.5, -8)     # dove sta il centro della tavoletta, nel mondo
N = 180     # 6 s


def animazioni(m):
    b = FERMO
    alza = pista([(0, (0,)), (96, (0,)), (110, (1,)), (150, (1,)), (166, (0,)), (N, (0,))])
    centro = tuple((u + v) / 2 for u, v in zip(*TAVOLETTA))
    punta = next(tuple(sum(v[k] for v in otto) / 8 for k in range(3)) for _, n, otto in m.vertici({}) if n == 'calamo_punta')
    avanza = pista([(0, (0,)), (96, (1,)), (150, (1,)), (172, (0,)), (N, (0,))])

    def lavora(i):
        """Respira; incide la tavoletta a colpetti, riga dopo riga; poi alza la testa verso chi arriva, annuisce e torna a scrivere."""
        f, su = i / N, alza(i)[0]
        fiato = 0.5 - 0.5 * math.cos(3 * math.tau * f)
        incide = (1 - su) * sum(scossa(f, k / 14, 0.03) for k in range(14))
        c = {k: list(v) for k, v in b.items()}
        c['bacino'][1] -= 0.15 * fiato
        c['busto'][0] -= 1.0 * fiato
        c['testa'][0] += 0.8 * fiato + 20 * su + 4 * scossa(f, 0.72, 0.04)
        c['testa'][1] += 3 * math.sin(math.tau * f) * (1 - su) - 10 * su
        c['testa'][2] += 4 * su
        c = {k: tuple(v) for k, v in c.items()}
        c = con_mano(m, c, 'l', centro, piu(TIENE, (0, 0.2 * fiato, 0)))
        # Il calamo scorre sulla riga: la tavoletta a riposo è in piedi, x verso il centro e y in giù.
        r, q = m.mondo(m.ossa(c))['hand_l']
        riga = 0.5 - 0.5 * math.cos(math.tau * f * 3)
        punto = (-2.5 + 2 * riga, 12 - 4 * avanza(i)[0], TAVOLETTA[0][2])
        sopra = gira(r, (0, 0, -1))
        dove = piu(piu(q, gira(r, meno(punto, m.perni['hand_l']))), tuple(v * (0.2 + 1.0 * (1 - incide) + 0.5 * su) for v in sopra))
        c = con_mano(m, c, 'r', punta, dove)
        return m.ossa(c)
    return [('idle', [lavora(i) for i in range(N + 1)], 'loop')]


def controlla(m):
    guai = misure(m)
    film = {n: p for n, p, _ in m.animazioni}
    metri = 0.75 / 16
    for nome in ('tavoletta', 'calamo_punta'):
        y = [min(v[1] for _, n, otto in m.vertici(posa, lambda o: o in ('hand_l', 'weapon')) if n == nome for v in otto) for posa in film['idle']]
        print(f'     idle: {nome} da terra {min(y) * metri:.2f}…{max(y) * metri:.2f} m')
    return guai


if __name__ == '__main__':
    leggi = argparse.ArgumentParser(description='Disegna la segretaria della gilda.')
    leggi.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    solo_misure = leggi.parse_args().misure
    modello = segretaria()
    guai = controlla(modello)
    if not solo_misure:
        modello.scrivi()
        print(modello.nome, 'scritto')
    print(*guai, sep='\n')
    sys.exit(bool(guai))
