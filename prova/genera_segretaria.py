"""Disegna la segretaria della gilda (SNZ-369, docs/BACHECA_QUEST.md §7 Q-6) in gioco/asset/modelli: modello, texture e animazione.

Sta dietro il bancone di pietra (`amb_bab_bancone`, il piano a 0,875 m) e ci lavora: tiene il registro nella sinistra e ci scrive
con la penna della destra; ogni tanto alza la testa verso chi arriva. È fatta come i mercanti (prova/genera_mercanti.py): le
15 ossa di base.bbmodel coi pivot suoi, i vestiti nel modello, occhi, bocca e sopracciglia nel modulo della faccia
(`mod_faccia_segretaria`, lo scrive prova/genera_facce.py) sul socket_bocca. Lo stile è il fantasy degli altri personaggi, non il
babilonese delle strutture (la persona, SNZ-369); la pelle è quella del fabbro, uniforme.
Guarda −Z, la sinistra è −X. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_segretaria.py            scrive il .bbmodel e il PNG
    python prova/genera_segretaria.py --misure   controlla e stampa ingombri e limiti, senza scrivere

Solo libreria standard. Chi la ritocca in Blockbench lo dice qui, se no questo script la riscrive.
"""
import argparse
import math
import sys

import creature
from creature import Creatura, gira, meno, misure, piu, pista
from genera_ambienti import T, Toppa
from genera_goblin import scossa, segno, toni
from genera_mercanti import COTTA, OCCHI, PUPILLA, braccia, con_mano, gambe
from genera_vestiti import ciocche, cuoio, insieme, orlo, stoffa

creature.SUOLA = -6.0, 2.0     # i sandali, come gli stivali dei mercanti


VESTE = toni('ardesia', 4, 3, 2, 1)     # la veste lunga, grigio ardesia: sobria
LINO = [T['lino'][2], T['lino'][1], T['lino'][0], T['corteccia'][3]]     # la camicia
GILET = toni('cuoio', 2, 1, 1, 0)
FASCIA = toni('tenda rossa', 2, 1, 1, 0)     # la fascia della gilda
ORO = toni('oro', 2, 1, 0, 0)
CAPELLI = toni('legno scuro', 2, 1, 0, 0)     # castano scuro
PAGINE = [T['lino'][2], T['lino'][1], T['lino'][0], T['legno scuro'][0]]     # il registro: le pagine, e l'inchiostro
COPERTA = toni('cuoio', 2, 1, 0, 0)
PENNA = [T['lino'][2], T['lino'][2], T['lino'][1], T['lino'][0]]
SCARPE = toni('cuoio', 1, 1, 0, 0)
LABBRA = T['tenda rossa'][2]     # le labbra della faccia (genera_facce.py)
p = COTTA
PELLE = [p[1], p[1], p[1], p[1]]     # uniforme: niente macchie sul viso
ROSSORE = p[0]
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


def rossore(lato, t, c):
    """Un leggero rossore, un texel chiaro per guancia sotto gli occhi."""
    if lato == 'north':
        t.punto(1, 4, ROSSORE)
        t.punto(5, 4, ROSSORE)


def pagina(lato, t, c):
    """Il registro aperto: la pagina chiara con le righe sottili sulla faccia scritta, la coperta di cuoio attorno."""
    if lato == 'north':
        t.rett(1, 1, t.w - 2, t.h - 2, PAGINE[0])
        for y in range(2, t.h - 1, 2):
            t.rett(1, y, t.w - 3 - y % 3, 1, PAGINE[2])


# ---- il modello -------------------------------------------------------------------------------------------------------

def segretaria():
    """La funzionaria della gilda, trent'anni, dritta e composta, nello stile dei personaggi del gioco (la persona, SNZ-369: «lo stile
    fantasy, non necessariamente babilonese»): la veste lunga grigio ardesia, la camicia chiara, il gilet di cuoio con lo stemma
    d'oro della gilda sul petto, la fascia rossa in vita; i capelli castani raccolti nella crocchia; il registro e la penna. La pelle
    è uniforme: occhi, bocca e sopracciglia sono della faccia (mod_faccia_segretaria)."""
    m = Creatura('guild_secretary', {
        'pelvis': (0, 14, 0), 'torso': (0, 16, 0), 'head': (0, 26, -0.5), 'upper_arm': (-6, 24, 0), 'forearm': (-6, 20, 0), 'hand': (-6, 15, 0),
        'thigh': (-2.5, 14, 0), 'shin': (-2.5, 8, 0), 'foot': (-2.5, 2, 0), 'weapon': (6, 12, 0)}, {'weapon': 'hand_r'})

    # La veste: la gonna sul bacino e la parte lunga sulle cosce, fino alle caviglie.
    m.cubo('pelvis', 'gonna', (-4.5, 8.5, -3.5), (4.5, 15.5, 3.5), stoffa, VESTE)
    m.due('thigh', 'veste', (-6, 1.5, -4.5), (0, 9.5, 4.5), stoffa, VESTE, decora=orlo)

    m.cubo('torso', 'vita', (-3.5, 14.5, -2.5), (3.5, 18.5, 2.5), stoffa, VESTE, senza=('down',))
    m.cubo('torso', 'petto', (-4.5, 18.5, -2.5), (4.5, 24.5, 2.5), stoffa, LINO)
    m.cubo('torso', 'collo', (-1.5, 24, -1.5), (1.5, 26, 1.5), liscio, PELLE, senza=('down',))
    # Il gilet: due quarti, aperti davanti sulla camicia.
    m.due('torso', 'gilet', (-5, 17, -3), (-1, 24, 3), cuoio, GILET, decora=orlo)
    m.cubo('torso', 'fascia', (-5.5, 15, -4), (5.5, 17, 4), stoffa, FASCIA)
    m.cubo('torso', 'nodo', (2, 12.5, -4.5), (4, 16.5, -3.5), stoffa, FASCIA, decora=orlo)
    # Lo stemma della gilda sul petto: lo scudetto d'oro col punto rosso.
    m.cubo('torso', 'stemma', (-4, 20.5, -4), (-2, 22.5, -3), liscio, ORO, decora=segno((0, 1), (1, 1), colore=FASCIA[1]))

    # La testa: il viso sotto la frangia, i capelli raccolti nella crocchia.
    m.cubo('head', 'cranio', (-3.5, 26, -4), (3.5, 33, 3), liscio, PELLE, decora=rossore)
    m.cubo('head', 'naso', (-0.5, 28, -5), (0.5, 30, -4), liscio, PELLE)
    m.due('head', 'sopracciglio', (-3, 30, -5), (-1, 31, -4), ciocche, CAPELLI, gira=(0, 0, 6))
    m.togli('sopracciglio_l', 'sopracciglio_r')
    m.socket('socket_bocca', 'head', FACCIA)
    m.cubo('head', 'calotta', (-4, 30, -3.5), (4, 34, 3.5), ciocche, CAPELLI)
    m.cubo('head', 'frangia', (-4, 32, -4.5), (4, 34, -3.5), ciocche, CAPELLI)
    m.due('head', 'ciocca', (-4.5, 25, -4), (-3.5, 33, 0), ciocche, CAPELLI, decora=orlo)
    m.cubo('head', 'chioma', (-4, 24, 1), (4, 30, 4), ciocche, CAPELLI, decora=orlo)
    m.cubo('head', 'crocchia', (-2.5, 30.5, 3.5), (2.5, 34.5, 6.5), ciocche, CAPELLI)
    m.cubo('head', 'nastro', (-3, 31, 3), (3, 32, 7), stoffa, FASCIA)

    # Le braccia: la camicia fino ai polsi, coi polsini; le mani.
    braccia(m, 1.5, (stoffa, LINO), (stoffa, LINO), (stoffa, LINO))
    m.due('upper_arm', 'manica', (-8.5, 21, -2), (-3.5, 25, 2), stoffa, LINO)
    m.due('forearm', 'polsino', (-8, 16.5, -2), (-4, 17.5, 2), cuoio, GILET)
    m.due('hand', 'mano', (-7.5, 11, -1.5), (-4.5, 14, 1.5), liscio, PELLE)
    m.due('hand', 'pollice', (-5.5, 12, -2.5), (-4.5, 14, -1.5), liscio, PELLE)
    gambe(m, 1.5, VESTE, SCARPE)
    m.due('foot', 'punta', (-4.5, 0, -6), (-0.5, 2, -4), cuoio, SCARPE)

    # Il registro tenuto per il bordo nella sinistra: a riposo pende in piedi, col braccio in avanti sta di piatto e la pagina scritta
    # (−Z a riposo) guarda in su. La penna nella destra è l'osso `weapon`, come il martello del fabbro.
    m.cubo('hand_l', 'tavoletta', TAVOLETTA[0], TAVOLETTA[1], liscio, COPERTA, decora=pagina)
    m.cubo('weapon', 'calamo', (5.5, 9, -0.5), (6.5, 14, 0.5), liscio, PENNA, gira=(-GIRO_CALAMO, 0, 0), perno=(6, 12, 0))
    m.cubo('weapon', 'calamo_punta', (5.5, 8, -0.5), (6.5, 9, 0.5), liscio, toni('legno scuro', 0, 0, 0, 0), gira=(-GIRO_CALAMO, 0, 0), perno=(6, 12, 0))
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
