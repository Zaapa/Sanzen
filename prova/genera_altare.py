"""Disegna l'altare col portale del dungeon (SNZ-312, ND-02): la meta in cima alla città verticale, scavata nella roccia.

Un basamento di roccia largo 7 m e profondo 4,6 m, alto 0,75 m, con due gradini sul davanti (a +Z, a sud a 0 gradi) e il
lastricato in cima; sopra, l'arco di pietra del portale col velo di 2 × 3 m, la corona d'oro e il cristallo che fluttua,
due obelischi col cristallo acceso dietro e due bracieri di cristallo davanti. Alto 6 m col cristallo. Il velo e tutto ciò
che fa luce sta nella seconda texture e lo anima materiali/vortice.tres (lo stesso del portale), in
scenes/visual/amb_altare_portale.tscn: il velo gira a spirale, rune, cristalli e sentiero pulsano.

Gli attrezzi e i colori sono di genera_ambienti.py e genera_edifici.py: nessun colore nuovo. Scrive solo
gioco/asset/modelli/amb_altare_portale.bbmodel coi suoi due PNG; la riga di pezzi.json, la scena e l'elenco sono scritti a
mano. Si rilancia uguale. Dopo: strumenti/verifica_modelli --correggi.

La collisione (pezzi.json, `altare_portale`): il basamento è una scatola alta 0,75 m, i gradini una rampa che passa per i
loro angoli interni (sale di 4 ogni 5, 38,7°), pile, velo, obelischi e bracieri scatole loro.

    python prova/genera_altare.py
"""
import math
import random

from genera_ambienti import T, Toppa, piastrelle
from genera_edifici import Pezzo, mattoni
from genera_roccia import grana

NIENTE = {'texture': None, 'uv': [0, 0, 0, 0]}
B = 12          # la cima del basamento: 0,75 m
VELO_Z = -21    # il mezzo del velo, in z


class Caso(random.Random):
    """Un cubo a mezzi voxel ha le misure in virgola (3.0), che randint di Python 3.12 e seguenti non prende più."""

    def randint(self, a, b):
        return super().randint(int(a), int(b))


def vuote(m, *lati):
    """Toglie all'ultimo cubo le facce che nessuno vede."""
    for lato in lati:
        m.cubi[-1]['faces'][lato] = dict(NIENTE)


def altare_portale():
    m = Pezzo('amb_altare_portale', 128, 128)
    m.r = Caso(m.nome)
    m.luce(48, 48)
    # La seconda texture ha la forma che vuole vortice.tres: il velo largo 32 a sinistra, poi cinque strisce di tono larghe 3.
    v = T['vortice']
    velo = Toppa(32, 48, v[0])
    for a in range(0, 32, 2):
        for b in range(0, 48, 2):
            x, y = a - 15, (b - 23) * 0.72
            velo.rett(a, b, 2, 2, v[int(((math.hypot(x, y) * 0.055 + math.atan2(y, x) / math.pi) % 1) * 4)])
    m.toppa('velo', velo, 1)
    toni = Toppa(16, 16, v[4])
    for i in range(5):
        toni.rett(3 * i, 0, 3, 16, v[i])
    m.toppa('toni', toni, 1)

    pietra, roccia = T['stipite'], T['roccia']
    m.toppa('lastre', piastrelle(64, 64, T['pietra chiara'][1:], 3121, 520, (3, 7)))
    m.toppa('arco', mattoni(64, 48, pietra, 3122))
    m.toppa('scura', mattoni(64, 32, T['muro'][1:], 3123))
    m.toppa('piana', piastrelle(48, 32, pietra[1:4], 3124, 140, (3, 6)))
    m.toppa('roccia', grana(64, 16, roccia, 3125))
    m.toppa('oro', piastrelle(16, 16, T['oro'], 3126, 26, (1, 3)))

    chiara = {'lati': 'arco', 'up': 'piana', 'down': 'piana'}
    scura = {'lati': 'scura', 'up': 'piana', 'down': 'piana'}
    oro = 'oro'
    acceso = {'lati': ('toni', 0, 0), 'up': ('toni', 0, 0), 'down': ('toni', 0, 0)}

    # Il basamento, in due metà, e i due gradini sul davanti: roccia ai lati, lastre sopra.
    for i, (x0, x1, dentro) in enumerate(((-56, 0, 'east'), (0, 56, 'west'))):
        base = {'lati': 'roccia', 'up': 'lastre', 'down': 'lastre'}
        m.cubo(f'basamento_{i + 1}', (x0, 0, -40), (x1, B, 24), base)
        vuote(m, 'down', dentro)
        m.cubo(f'gradino_alto_{i + 1}', (x0, 0, 24), (x1, 8, 29), base)
        vuote(m, 'down', 'north', dentro)
        m.cubo(f'gradino_basso_{i + 1}', (x0, 0, 29), (x1, 4, 34), base)
        vuote(m, 'down', 'north', dentro)

    # Il sentiero di rune che porta al velo, appena sopra il lastricato.
    for i, z in enumerate((11, 1, -9)):
        m.cubo(f'runa_sentiero_{i + 1}', (-3, B - 0.5, z), (3, B + 0.5, z + 4), acceso)
        vuote(m, 'down')

    def lato(verso, x, w):
        return x if verso < 0 else -x - w

    # L'arco, uguale davanti e dietro, sul basamento.
    zv = VELO_Z
    for i, verso in enumerate((-1, 1)):
        def sc(nome, x, y, z, w, h, d, materiali, giu=True):
            m.sc(f'{nome}_{i + 1}', lato(verso, x, w), y, z, w, h, d, materiali)
            if giu:
                vuote(m, 'down')
        sc('zoccolo', -34, B, zv - 10, 18, 6, 20, scura)
        sc('pila', -30, B + 6, zv - 7, 14, 38, 14, chiara)
        for j in range(3):
            m.sc(f'runa_{i + 1}{j + 1}', lato(verso, -25, 3), B + 13 + 10 * j, zv - 7.5, 3, 5, 15,
                 {'lati': ('toni', 9, 0), 'east': ('toni', 0, 0), 'west': ('toni', 0, 0), 'up': ('toni', 9, 0), 'down': ('toni', 9, 0)})
        sc('capitello', -32, B + 44, zv - 9, 17, 5, 18, scura, False)
        sc('spalla', -28, B + 49, zv - 7, 14, 8, 14, chiara)
        # Gli obelischi dietro, agli angoli del basamento, col cristallo acceso in cima: si vedono da lontano.
        sc('obelisco_piede', -52, B, -38, 12, 4, 12, scura)
        sc('obelisco', -50, B + 4, -36, 8, 36, 8, chiara)
        sc('obelisco_collare', -51, B + 40, -37, 10, 3, 10, oro)
        sc('obelisco_cristallo', -49, B + 43, -35, 6, 10, 6, acceso)
        sc('obelisco_punta', -47.5, B + 53, -33.5, 3, 4, 3, acceso)
        # I bracieri davanti: un piede di pietra, la coppa d'oro e il cristallo acceso, girato di mezzo quarto.
        sc('braciere_piede', -48, B, 12, 4, 10, 4, chiara)
        sc('braciere_coppa', -50, B + 10, 10, 8, 3, 8, oro, False)
        x = lato(verso, -47.5, 3)
        m.cubo(f'braciere_cristallo_{i + 1}', (x, B + 12, 12.5), (x + 3, B + 19, 15.5), acceso, (0, 45, 0), [x + 1.5, B + 15.5, 14])

    m.sc('arco', -22, B + 48, zv - 6, 44, 13, 12, chiara)
    m.sc('chiave', -5, B + 47.5, zv - 8, 10, 16, 16, scura)
    m.sc('cima', -13, B + 61, zv - 5, 26, 5, 10, chiara)
    vuote(m, 'down')
    m.sc('corona', -8, B + 66, zv - 4, 16, 3, 8, oro)
    vuote(m, 'down')
    for i, x in enumerate((-8, 6)):
        m.sc(f'corona_dente_{i + 1}', x, B + 69, zv - 2, 2, 3, 4, oro)
        vuote(m, 'down')
    # Il cristallo che fluttua sopra la corona: un cubo girato di 45 gradi, che si legge come un rombo.
    m.cubo('cristallo', (-5, B + 73, zv - 3), (5, B + 83, zv + 3), acceso, (0, 0, 45), [0, B + 78, zv])
    m.sc('velo', -16, B, zv - 1, 32, 48, 2, {'lati': ('velo', 0, 0), 'up': ('velo', 0, 0), 'down': ('velo', 0, 0)})
    m.socket('socket_luce', (0, B + 26, zv + 10))
    return m


if __name__ == '__main__':
    modello = altare_portale()
    modello.scrivi()
    print(modello.nome, 12 * len(modello.cubi), 'triangoli')
