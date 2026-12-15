"""I modelli di prova delle specie dei piani 1-4 del dungeon (SNZ-167): solo forma e colori, in posa ferma, senza animazioni.

Servono alla persona per scegliere le specie anche guardandole (le proposte del game designer, SNZ-166). Scrivono
gioco/asset/modelli/prova_specie_<nome>.bbmodel col suo PNG (e `_emissivo.png` per ciò che fa luce), con gli attrezzi di
creature.py e genera_goblin.py. Una specie scelta si rifà poi per bene, con le animazioni, in un generatore suo.

    python prova/genera_prova_specie.py               scrive tutti i modelli di prova, poi strumenti/verifica_modelli --correggi
    python prova/genera_prova_specie.py melma larva   solo quelli nominati
    python prova/genera_prova_specie.py --misure      non scrive: ingombri, triangoli, colori e contrasto col dungeon e col Goblin

Lo scheletro: le 15 ossa di base.bbmodel, coi pivot ricavati dalle taglie (`bipede`, `quadrupede`); ossa in più figlie di
quelle comuni. Le misure sono nella scala del modello (1 unità = 1/16 m), in gioco a 0,75 come il Goblin: 16 unità = 0,75 m.
I colori vengono dalla tavolozza (genera_ambienti.T); quelli nuovi di una specie stanno in NUOVI e finiscono in tavolozza.json.
Solo libreria standard.
"""
import argparse
import colorsys
import math
import random
import sys

from creature import PADRI, Creatura
from genera_ambienti import CARTELLA, T
from creature import corda, metallo, pelle
from genera_goblin import a_naso, arti, bocca, dita, goblin, interno, orbite, rgb, segno, sfilacciato, tavolozza, unghie
from genera_vestiti import cuoio, fasce, insieme, orlo, stoffa

SCALA = 0.75
METRI = SCALA / 16

# I colori nuovi delle specie di prova, dal più chiaro al più scuro: 'specie di prova, <che cosa>' -> toni.
NUOVI = {}


def toni(nome, *quali):
    return [T[nome][i] for i in quali]


# ---- la tavolozza del dungeon (SNZ-6): ciò che sta intorno alla specie ------------------------------------------------

# Dal più chiaro al più scuro, quattro toni come vuole Vestito.cubo. Per vestiti, armi e attrezzi presi nel dungeon.
DUNGEON = {
    'muro': toni('muro', 5, 4, 2, 0),
    'pavimento': toni('pavimento', 4, 3, 1, 0),
    'soffitto': toni('soffitto', 3, 2, 1, 0),
    'stipite': toni('stipite', 4, 3, 1, 0),
    'muschio': toni('muschio', 1, 1, 0, 0),
    'ferro': toni('ferro', 2, 1, 0, 0),
    'legno scuro': toni('legno scuro', 2, 1, 0, 0),
    'fiamma': toni('fiamma', 3, 2, 1, 0),
}
# Cose che tornano utili, già nella tavolozza.
CUOIO = toni('cuoio', 2, 1, 1, 0)
TELA = toni('tela', 2, 1, 0, 0)
OSSO = toni('cera', 1, 0, 0, 0)
CORDA = toni('terra', 3, 2, 1, 0)
NERO = T['soffitto'][1]
# Ciò che fa luce da sé (gli occhi del Goblin sono gialli: una specie nuova ne prende un altro, per distinguersi al buio).
LUCI = {'gialla': toni('vetro acceso', 2, 1, 0), 'verde': toni('pozione verde', 2, 1, 0), 'viola': toni('pozione viola', 2, 1, 0),
        'azzurra': toni('vortice', 4, 3, 2), 'blu': toni('minerale', 3, 2, 1), 'arancio': toni('fiamma', 3, 2, 1)}


def nuovi(nome, *colori):
    """Una scala nuova, dal chiaro allo scuro, da aggiungere alla tavolozza: restituisce i toni per Vestito.cubo."""
    NUOVI['specie di prova, ' + nome] = colori
    return rgb(*colori)


# ---- gli scheletri -------------------------------------------------------------------------------------------------------

def mezzo(v):
    """Al multiplo di 0,5 più vicino: `from`, `origin` e `position` lo vogliono (verifica_modelli)."""
    return round(v * 2) / 2


def bipede(gamba, busto, braccio, spalla, anca=3.0, collo=2.5, avanti=0.0, piede=2.0):
    """I pivot delle 15 ossa, per chi sta in piedi, in unità: `gamba` dalla caviglia all'anca, `busto` dal torso alla spalla, `braccio`
    dalla spalla al polso, `spalla` e `anca` di quanto stanno di lato, `collo` di quanto la testa sta sopra la spalla e `avanti` di quanto
    sporge (negativo: in avanti, verso −Z). Il corpo base è bipede(15, 6.5, 8.5, 6.5, 2.5, 2.5); il Goblin circa bipede(9, 7, 11, 7, 3, 0.5, -3)."""
    bacino = piede + gamba
    torso, spalle = bacino + 2, bacino + 2 + busto
    return {'pelvis': (0, bacino, 0), 'torso': (0, mezzo(torso), 0), 'head': (0, mezzo(spalle + collo), mezzo(avanti)),
            'upper_arm': (-spalla, mezzo(spalle), 0), 'forearm': (-spalla, mezzo(spalle - braccio * 0.45), 0), 'hand': (-spalla, mezzo(spalle - braccio), 0),
            'thigh': (-anca, bacino, 0), 'shin': (-anca, mezzo(piede + gamba * 0.5), 0), 'foot': (-anca, piede, 0)}


def quadrupede(alto, lungo, largo, collo=1.0, piede=1.5):
    """Per chi va a quattro zampe, con lo scheletro comune: le braccia sono le zampe davanti (figlie del busto), le gambe quelle dietro
    (figlie del bacino). Il bacino sta sulle anche, dietro; il busto al centro; la testa davanti, a −Z. `alto`: dal piede alla schiena."""
    schiena, z = piede + alto, lungo / 2
    return {'pelvis': (0, mezzo(schiena - 1), mezzo(z * 0.5)), 'torso': (0, mezzo(schiena - 1), 0), 'head': (0, mezzo(schiena + collo), mezzo(-z)),
            'upper_arm': (-largo, mezzo(schiena - 1.5), mezzo(-z + 2)), 'forearm': (-largo, mezzo(piede + alto * 0.45), mezzo(-z + 2)),
            'hand': (-largo, piede, mezzo(-z + 2)),
            'thigh': (-largo, mezzo(schiena - 1.5), mezzo(z - 2)), 'shin': (-largo, mezzo(piede + alto * 0.45), mezzo(z - 2)), 'foot': (-largo, piede, mezzo(z - 2))}


# Taglie già provate, dal più piccolo: la scelta di partenza di una proposta. In metri, a scala 0,75, l'altezza della testa.
TAGLIE = {
    'minuta': dict(gamba=4, busto=4, braccio=6, spalla=4, anca=2, collo=1.5),          # ~0,7 m
    'goblin': dict(gamba=9, busto=7, braccio=11, spalla=7, anca=3, collo=0.5, avanti=-3),  # ~1,3 m, come il Goblin
    'umana': dict(gamba=15, busto=6.5, braccio=8.5, spalla=6.5, anca=2.5, collo=2.5),     # ~1,7 m, il corpo base
    'grossa': dict(gamba=16, busto=11, braccio=15, spalla=10, anca=4, collo=1.5, avanti=-2),  # ~2,2 m
}


def creatura(nome, perni, extra=None, lato=128, senza=()):
    """Il modello vuoto: `nome` senza il prefisso, che mette questa funzione; `senza` le ossa comuni che la specie non ha (le braccia di
    un fungo), con le loro figlie."""
    padri = dict(PADRI)
    while True:
        via = [o for o, padre in padri.items() if any(o.startswith(s) for s in senza) or (padre and padre not in padri)]
        if not via:
            break
        for o in via:
            del padri[o]
    return Creatura('prova_specie_' + nome, perni, extra, lato, padri)


# ---- i corpi di partenza: da cambiare, una specie alla volta -----------------------------------------------------------

def tronco(m, p, vesti=None, largo=4, fondo=3):
    """Bacino e busto di un bipede, larghi due volte `largo` e fondi due volte `fondo`; `vesti`, se c'è, copre il bacino."""
    bacino, torso, spalla = m.perni['pelvis'][1], m.perni['torso'][1], m.perni['upper_arm_l'][1]
    m.cubo('pelvis', 'bacino', (-largo, bacino - 1, -fondo), (largo, torso, fondo), stoffa if vesti else pelle, vesti or p)
    m.cubo('torso', 'petto', (-largo - 1, torso, -fondo - 0.5), (largo + 1, spalla + 1, fondo + 0.5), pelle, p)


def gambe(m, p, mezza=1.5, vesti=None, piede=(5, 7)):
    """Coscia, stinco e piede di un bipede: le gambe larghe due volte `mezza`; il piede largo `piede[0]` e lungo `piede[1]`, davanti."""
    x, anca = m.perni['thigh_l'][0], m.perni['thigh_l'][1]
    ginocchio, caviglia = m.perni['shin_l'][1], m.perni['foot_l'][1]
    m.due('thigh', 'coscia', (x - mezza, ginocchio, -mezza), (x + mezza, anca, mezza), stoffa if vesti else pelle, vesti or p, decora=vesti and orlo)
    m.due('shin', 'stinco', (x - mezza, caviglia, -mezza), (x + mezza, ginocchio, mezza), pelle, p)
    w, lungo = piede
    m.due('foot', 'piede', (x - w / 2, 0, -lungo + 2), (x + w / 2, caviglia, 2), pelle, p, decora=dita)


def testa(m, p, w, h, d, sotto=None, avanti=2.0):
    """Il cranio sull'osso `head`: largo `w`, alto `h`, fondo `d`, col fondo a `sotto` (il pivot, se manca) e il dietro a `avanti` dal pivot.
    Restituisce dove sta la faccia davanti (z), per metterci occhi e bocca."""
    _, y, z = m.perni['head']
    y = y if sotto is None else sotto
    fronte = mezzo(z + avanti - d)
    m.cubo('head', 'cranio', (-w / 2, y, fronte), (w / 2, y + h, fronte + d), pelle, p)
    return fronte


def occhi(m, luce, y, fronte, distanza=3, w=2, h=2):
    """Due occhi che fanno luce, a `distanza` dal centro (al bordo interno), sporgenti mezza unità dalla faccia a z = `fronte`."""
    for x, lato in ((-distanza - w, 'l'), (distanza, 'r')):
        m.acceso('head', f'occhio_{lato}', (x, y, fronte - 0.5), (x + w, y + h, fronte + 0.5), luce)


def zampe(m, p, mezza=1.5, piede=(3, 4)):
    """Le quattro zampe di un quadrupede, dritte sotto il corpo."""
    for davanti, sopra, sotto, fondo in ((True, 'upper_arm', 'forearm', 'hand'), (False, 'thigh', 'shin', 'foot')):
        x, y, z = m.perni[sopra + '_l']
        ginocchio, caviglia = m.perni[sotto + '_l'][1], m.perni[fondo + '_l'][1]
        nome = 'zampa_davanti' if davanti else 'zampa_dietro'
        m.due(sopra, nome, (x - mezza, ginocchio, z - mezza), (x + mezza, y + 1, z + mezza), pelle, p)
        m.due(sotto, nome + '_bassa', (x - mezza + 0.5, caviglia, z - mezza + 0.5), (x + mezza - 0.5, ginocchio, z + mezza - 0.5), pelle, p)
        m.due(fondo, nome + '_piede', (x - piede[0] / 2, 0, z - piede[1] + 1), (x + piede[0] / 2, caviglia, z + 1), pelle, p, decora=dita)


# ---- le specie di prova --------------------------------------------------------------------------------------------------
# Una funzione per proposta di SNZ-166, che restituisce la Creatura; il nome del file è prova_specie_<chiave di SPECIE>.

SPECIE = {}


def specie(fai):
    SPECIE[fai.__name__] = fai
    return fai


def tinta_sotto(colori, lato_='down'):
    """Una faccia di un altro colore (il ventre, il palato), con l'orlo dei fianchi di un tono in ombra."""
    def decora(lato, t, c):
        if lato == lato_:
            t.rett(0, 0, t.w, t.h, colori[1])
            for x in range(0, t.w, 3):
                t.punto(x, (x * 7) % max(1, t.h), colori[0])
    return decora


def macchie(colori, quante, seme, lati=('up', 'north', 'south', 'east', 'west')):
    """Macchie di uno o due texel, sparse a caso ma sempre uguali (licheni, muschio, polvere)."""
    def decora(lato, t, c):
        if lato in lati:
            r = random.Random(f'{seme}/{lato}/{t.w}x{t.h}')
            for _ in range(max(1, t.w * t.h * quante // 100)):
                t.rett(r.randrange(t.w), r.randrange(t.h), r.choice((1, 1, 2)), 1, r.choice(colori))
    return decora


def bordo(colore, lati=('north', 'south', 'east', 'west')):
    """Una riga di un colore in alto sui fianchi: la crepa fra due strati di roccia."""
    def decora(lato, t, c):
        if lato in lati:
            t.rett(0, 0, t.w, 1, colore)
    return decora


# Secondo giro (la persona ha scartato il primo il 16/12/2026). Misure a scala 0,75: 1 m = 21,3 unità.

CERA = [T['cera'][1], T['cera'][0], T['tela'][2], T['tela'][1]]


def oggetti_dentro(lato, t, c):
    """Ciò che la melma ha inghiottito, scuro sotto la cera: un chiodo, una moneta, uno stoppino."""
    ferro, oro = T['ferro'], T['oro']
    if lato == 'north' and t.w > 8:
        t.rett(3, 1, 4, 1, ferro[2])
        t.punto(2, 0, ferro[1])
        t.rett(t.w - 6, 2, 2, 2, oro[0])
    elif lato == 'east' and t.w > 8:
        t.rett(4, 1, 1, 3, ferro[1])
        t.rett(t.w - 5, 2, 3, 1, T['legno scuro'][0])
    elif lato == 'south' and t.w > 8:
        t.rett(6, 2, 2, 2, oro[0])


# 1. La Melma di Cera: una goccia di cera di candela, alta 0,61 m e larga 0,8 m, con lo stoppino acceso in cima.
@specie
def melma():
    m = creatura('melma', {'pelvis': (0, 2, 0), 'torso': (0, 4, 0), 'wick': (0, 13, 0)}, {'wick': 'torso'}, lato=128,
                 senza=('head', 'upper_arm', 'forearm', 'hand', 'thigh', 'shin', 'foot'))
    fiamma = toni('fiamma', 3, 2, 1)
    m.cubo('pelvis', 'cera_base', (-8.5, 0, -8.5), (8.5, 4, 8.5), pelle, CERA, decora=oggetti_dentro)
    m.cubo('torso', 'cera_1', (-7.5, 3.5, -7.5), (7.5, 7.5, 7.5), pelle, CERA, decora=oggetti_dentro)
    m.cubo('torso', 'cera_2', (-6, 7, -6), (6, 10, 6), pelle, CERA)
    m.cubo('torso', 'cera_3', (-4, 9.5, -4), (4, 11.5, 4), pelle, CERA)
    m.cubo('torso', 'cera_cima', (-2, 11, -2), (2, 13, 2), pelle, CERA)
    for i, (da, a) in enumerate((((-9, 0.5, -3), (-8, 3.5, -1)), ((8, 0.5, 2), (9, 2.5, 4)), ((-2, 0.5, -9), (1, 2.5, -8)), ((3, 0.5, 8), (5, 3.5, 9)),
                                 ((-6.5, 3, -8), (-4.5, 6, -7)), ((7, 3, -3), (8, 6, -1)))):
        m.cubo('torso' if da[1] >= 3 else 'pelvis', f'colatura_{i + 1}', da, a, pelle, CERA)
    m.cubo('wick', 'stoppino', (-0.5, 12, -0.5), (0.5, 15, 0.5), stoffa, toni('legno scuro', 2, 1, 0, 0))
    m.acceso('wick', 'fiamma', (-1, 15, -1), (1, 18, 1), fiamma)
    m.acceso('wick', 'fiamma_punta', (-0.5, 18, -0.5), (0.5, 19, 0.5), fiamma)
    return m


# 2. Lo Scheletro Murato: alto 1,59 m, ossa ingrigite prese nella malta, un blocco di mattoni sulla spalla sinistra, un martello da muratore.
@specie
def scheletro():
    m = creatura('scheletro', {
        'pelvis': (0, 16, 0), 'torso': (0, 18, 0), 'head': (0, 27, 0), 'upper_arm': (-6, 24.5, 0), 'forearm': (-6, 20.5, 0), 'hand': (-6, 15.5, 0),
        'thigh': (-2.5, 16, 0), 'shin': (-2.5, 9, 0), 'foot': (-2.5, 2, 0), 'jaw': (0, 27.5, -1), 'weapon': (6, 14, 0)},
        {'jaw': 'head', 'weapon': 'hand_r'})
    ossa = [T['cera'][0], T['tela'][2], T['tela'][1], T['tela'][0]]
    malta = toni('muro', 5, 4, 3, 2)
    occhi_ = toni('minerale', 3, 2, 1)

    def mattoni(lato, t, c):
        """File di mattoni sfalsate, con la malta in mezzo."""
        for y in range(0, t.h, 2):
            t.rett(0, y, t.w, 1, c[3])
            for x in range((y // 2) % 2 * 2, t.w, 4):
                t.punto(x, y + 1, c[3])

    def orbite_(lato, t, c):
        if lato == 'north':
            t.rett(0, 2, 2, 2, NERO)
            t.rett(t.w - 2, 2, 2, 2, NERO)
            t.punto(t.w // 2 - 1, 4, NERO)
            t.punto(t.w // 2, 4, NERO)

    m.cubo('pelvis', 'bacino', (-4, 15, -2), (4, 18, 2), pelle, ossa, decora=macchie(malta[2:], 10, 'bacino'))
    m.cubo('torso', 'spina', (-1, 18, 1), (1, 25, 3), pelle, ossa)
    for i, y in enumerate((19.5, 21.5, 23.5)):
        m.cubo('torso', f'costole_{i + 1}', (-4, y - 0.5, -2.5), (4, y + 0.5, 2.5), pelle, ossa)
    m.cubo('torso', 'sterno', (-0.5, 18.5, -3), (0.5, 24.5, -2), pelle, ossa)
    m.cubo('torso', 'clavicole', (-5, 24, -1), (5, 25, 1), pelle, ossa)
    m.cubo('torso', 'malta_schiena', (-4, 19, 2), (2, 23, 4), pelle, malta, decora=mattoni, gira=(0, 0, 8))
    m.cubo('head', 'collo', (-1.5, 24.5, -0.5), (1.5, 27.5, 1.5), pelle, ossa)
    m.cubo('head', 'cranio', (-3, 27.5, -3.5), (3, 33.5, 2.5), pelle, ossa, decora=insieme(orbite_, macchie(malta[2:], 6, 'cranio', lati=('up', 'east'))))
    m.cubo('jaw', 'mandibola', (-2.5, 26, -3), (2.5, 28, 1), pelle, ossa, decora=bocca((0, 2, 4)))
    for lato, x in (('l', -2.5), ('r', 0.5)):
        m.acceso('head', f'occhio_{lato}', (x, 30, -4), (x + 2, 31, -3), occhi_)
    m.due('upper_arm', 'omero', (-7, 21, -1), (-5, 25, 1), pelle, ossa)
    m.due('forearm', 'radio', (-7, 16.5, -1), (-5, 20.5, 1), pelle, ossa)
    m.due('hand', 'mano', (-7.5, 12.5, -1.5), (-4.5, 16.5, 1.5), pelle, ossa, decora=dita)
    # La malta sulla spalla sinistra, e il braccio destro, quello del martello, più grosso: ci è rimasta attaccata la parete.
    m.cubo('upper_arm_l', 'malta_spalla', (-9.5, 21.5, -3), (-3.5, 27.5, 3), pelle, malta, decora=mattoni, gira=(0, 0, 10), perno=(-6, 24.5, 0))
    m.cubo('upper_arm_l', 'mattone', (-10.5, 26.5, -2), (-5.5, 28.5, 1), pelle, malta, gira=(0, 15, -14), perno=(-8, 27.5, -0.5))
    m.cubo('forearm_r', 'malta_braccio', (4, 16, -2), (8, 20, 2), pelle, malta, decora=mattoni)
    m.due('thigh', 'femore', (-3.5, 9, -1), (-1.5, 16, 1), pelle, ossa)
    m.due('shin', 'tibia', (-3.5, 2, -1), (-1.5, 9, 1), pelle, ossa)
    m.due('foot', 'piede', (-4, 0, -4), (-1, 2, 2), pelle, ossa, decora=dita)
    m.cubo('weapon', 'manico', (5.5, 13.5, -7.5), (6.5, 14.5, 2.5), pelle, toni('legno scuro', 2, 1, 0, 0))
    m.cubo('weapon', 'testa_martello', (5, 12, -10), (7, 16, -7), metallo, [T['ferro'][2], T['ferro'][1], T['ferro'][1], T['ferro'][0]])
    m.cubo('weapon', 'ghiera', (5, 13, -7), (7, 15, -6), metallo, toni('rame', 1, 0, 0, 0))
    return m


# 3. Il Ragno di Lume: una gabbia di otto zampe larga 1,4 m e alta 0,7, l'addome come una lanterna con le uova accese.
@specie
def ragno():
    zampe_ = {'upper_arm': ('forearm', 'hand', -4.5), 'leg_2_a': ('leg_2_b', 'leg_2_c', -1.5), 'leg_3_a': ('leg_3_b', 'leg_3_c', 1.5),
              'thigh': ('shin', 'foot', 4.5)}
    perni = {'pelvis': (0, 7, 1), 'torso': (0, 7, -2), 'head': (0, 7, -6), 'abdomen': (0, 8, 2), 'fang': (-1.5, 5, -9.5)}
    ginocchio, punta = (-10.5, 14.5), (-15, 1)
    for a, (b, c, z) in zampe_.items():
        perni[a], perni[b], perni[c] = (-4, 8, z), (*ginocchio, z), (*punta, z)
    m = creatura('ragno', perni, {'abdomen': 'pelvis', 'fang_l': 'head', 'fang_r': 'head', 'leg_2_a_l': 'torso', 'leg_2_a_r': 'torso',
                                  'leg_2_b_l': 'leg_2_a_l', 'leg_2_b_r': 'leg_2_a_r', 'leg_2_c_l': 'leg_2_b_l', 'leg_2_c_r': 'leg_2_b_r',
                                  'leg_3_a_l': 'pelvis', 'leg_3_a_r': 'pelvis', 'leg_3_b_l': 'leg_3_a_l', 'leg_3_b_r': 'leg_3_a_r',
                                  'leg_3_c_l': 'leg_3_b_l', 'leg_3_c_r': 'leg_3_b_r'})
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
    for a, (b, c, z) in zampe_.items():
        nome = {'upper_arm': '1', 'leg_2_a': '2', 'leg_3_a': '3', 'thigh': '4'}[a]
        m.due(a, f'zampa_{nome}_alta', (-13, 7, z - 1), (-4, 9, z + 1), pelle, pelo, decora=segmenti, gira=(0, 0, -45), perno=(-4, 8, z))
        m.due(b, f'zampa_{nome}_bassa', (-11.5, -0.5, z - 1), (-9.5, 14.5, z + 1), pelle, pelo, decora=segmenti, gira=(0, 0, -17), perno=(*ginocchio, z))
        m.due(c, f'zampa_{nome}_punta', (-16, 0, z - 1), (-14, 1, z + 1), pelle, pelo)
    return m


# 4. Lo Sterratore: un avventuriero morto nelle gallerie, alto 1,6 m e piegato in avanti, la lanterna verde al collo e la piccozza nella schiena.
@specie
def sterratore():
    m = creatura('sterratore', {
        'pelvis': (0, 17, 0), 'torso': (0, 19, 0), 'head': (0, 28, 0), 'upper_arm': (-6.5, 25.5, 0), 'forearm': (-6.5, 22, 0), 'hand': (-6.5, 17, 0),
        'thigh': (-2.5, 17, 0), 'shin': (-2.5, 10, 0), 'foot': (-2.5, 2, 0), 'lantern': (0, 25, -4.5), 'pick': (0, 21, 3)},
        {'lantern': 'torso', 'pick': 'torso'})
    pelle_ = nuovi('pelle dello sterratore', '#6f7a6a', '#5a6457', '#475044') + rgb('#475044')
    tela = toni('tela', 1, 0, 0, 0)
    cuoio_ = toni('cuoio', 2, 1, 0, 0)
    legno = toni('legno scuro', 2, 1, 0, 0)
    ferro = [T['ferro'][2], T['ferro'][2], T['ferro'][1], T['ferro'][0]]
    vetro = [T['pozione verde'][1], T['pozione verde'][0], T['pozione verde'][0]]
    muffa = macchie([T['muschio'][0], T['soffitto'][2]], 12, 'muffa')
    # Tutto ciò che sta sopra il bacino è piegato in avanti di 15° attorno al pivot del busto; la testa pende anche di lato.
    curvo = {'gira': (-15, 0, 0), 'perno': (0, 19, 0)}

    def faccia(lato, t, c):
        if lato == 'north':
            t.rett(1, 2, 2, 1, T['cera'][0])
            t.rett(t.w - 3, 2, 2, 1, T['cera'][0])
            t.rett(2, 5, t.w - 4, 2, NERO)

    m.cubo('pelvis', 'brache', (-5, 15, -2.5), (5, 19, 2.5), stoffa, tela, decora=muffa)
    m.cubo('pelvis', 'cintura', (-5.5, 17.5, -3), (5.5, 18.5, 3), cuoio, cuoio_)
    m.due('thigh', 'coscia', (-4.5, 10, -2), (-0.5, 17, 2), stoffa, tela, decora=insieme(orlo, muffa))
    m.due('shin', 'stinco', (-4.5, 3, -2), (-0.5, 10, 2), pelle, pelle_)
    m.due('foot', 'stivale', (-5, 0, -4.5), (0, 5, 2.5), cuoio, cuoio_, decora=orlo)
    m.cubo('torso', 'tunica', (-4.5, 18.5, -2.5), (4.5, 26.5, 2.5), stoffa, tela, decora=insieme(muffa, segno((2, 3), (3, 3), (6, 5), colore=pelle_[2])), **curvo)
    m.cubo('torso', 'giubba', (-5, 21, -3), (5, 26, 3), cuoio, cuoio_, decora=sfilacciato, **curvo)
    m.cubo('head', 'testa', (-3.5, 28, -3.5), (3.5, 35, 3.5), pelle, pelle_, decora=faccia, gira=(-15, 0, 10), perno=(0, 19, 0))
    m.cubo('head', 'mascella', (-2.5, 26.5, -4), (2.5, 28.5, -1), pelle, pelle_, gira=(-5, 0, 10), perno=(0, 19, 0))
    m.cubo('head', 'capelli', (-4, 33, -4), (4, 35, 4), stoffa, toni('pelliccia', 1, 0, 0, 0), decora=sfilacciato, gira=(-15, 0, 10), perno=(0, 19, 0))
    for lato, s, giu in (('l', -1, 1), ('r', 1, 0)):
        x = -8 if s < 0 else 5
        m.cubo(f'upper_arm_{lato}', f'manica_{lato}', (x, 21.5 - giu, -1.5), (x + 3, 26.5 - giu, 1.5), cuoio, cuoio_, decora=sfilacciato, **curvo)
        m.cubo(f'forearm_{lato}', f'avambraccio_{lato}', (x, 16.5 - giu, -1.5), (x + 3, 21.5 - giu, 1.5), pelle, pelle_, **curvo)
        m.cubo(f'hand_{lato}', f'mano_{lato}', (x, 12.5 - giu, -1.5), (x + 3, 16.5 - giu, 1.5), pelle, pelle_, decora=dita, **curvo)
    m.cubo('lantern', 'cinghia', (-0.5, 22, -6), (0.5, 26, -5), cuoio, cuoio_, **curvo)
    m.cubo('lantern', 'lanterna_tetto', (-2, 21.5, -8.5), (2, 22.5, -4.5), metallo, ferro, **curvo)
    m.cubo('lantern', 'lanterna_fondo', (-2, 17.5, -8.5), (2, 18.5, -4.5), metallo, ferro, **curvo)
    m.acceso('lantern', 'vetro', (-1.5, 18.5, -8), (1.5, 21.5, -5), vetro, **curvo)
    m.cubo('pick', 'piccozza_manico', (-0.5, 21, 2.5), (0.5, 33, 3.5), pelle, legno, gira=(-30, 0, 0), perno=(0, 21, 3))
    m.cubo('pick', 'piccozza_ferro', (-3.5, 20.5, 2), (3.5, 21.5, 3), metallo, ferro, gira=(-30, 0, 0), perno=(0, 21, 3))
    return m


# 5. Lo Stormo di Pipistrelli: un esemplare, il corpo di 0,25 m e le ali a brandelli aperte di 0,94 m; orecchie lunghe come quelle dei goblin.
@specie
def pipistrello():
    m = creatura('pipistrello', {
        'pelvis': (0, 4, 0), 'torso': (0, 5, 0), 'head': (0, 6, -1), 'upper_arm': (-2, 5.5, 0), 'forearm': (-6, 5.5, -0.5), 'hand': (-10, 5.5, -0.5),
        'thigh': (-1, 2.5, 1.5), 'shin': (-1, 1.5, 1.5), 'foot': (-1, 1, 1.5), 'ear': (-1, 9, -1.5)},
        {'ear_l': 'head', 'ear_r': 'head'}, lato=64)
    pelo = toni('pelliccia', 1, 1, 0, 0)
    ala = toni('tegole viola', 1, 1, 0, 0)
    occhi_ = rgb('#91ac62') * 3

    def strappi(lato, t, c):
        """Buchi e orli strappati nella membrana, scuri come il soffitto."""
        if lato in ('up', 'down'):
            r = random.Random(f'ala/{t.w}x{t.h}')
            for _ in range(max(1, t.w * t.h // 12)):
                t.punto(r.randrange(t.w), r.randrange(t.h), NERO)

    m.cubo('pelvis', 'corpo', (-2, 2, -2), (2, 6, 2), pelle, pelo)
    m.cubo('head', 'testa', (-1.5, 6, -3), (1.5, 9, 0), pelle, pelo, decora=segno((1, 0), colore=OSSO[0]))
    for lato, x in (('l', -2), ('r', 1)):
        m.acceso('head', f'occhio_{lato}', (x, 7, -3.5), (x + 1, 8, -2.5), occhi_)
    m.due('ear', 'orecchio', (-6, 8.5, -2), (-1, 9.5, -1), pelle, pelo, decora=interno, gira=(0, 0, -25), perno=(-1, 9, -1.5))
    m.due('upper_arm', 'membrana_1', (-6, 4, -1), (-2, 5, 5), pelle, ala, decora=strappi)
    m.due('upper_arm', 'osso_ala_1', (-6, 5, -1), (-2, 6, 0), pelle, pelo)
    m.due('forearm', 'membrana_2', (-10, 4, -1), (-6, 5, 3), pelle, ala, decora=strappi)
    m.due('forearm', 'brandello_2', (-9, 4, 3), (-8, 5, 5), pelle, ala)
    m.due('forearm', 'osso_ala_2', (-10, 5, -1), (-6, 6, 0), pelle, pelo)
    m.due('hand', 'punta_ala', (-11, 4, -1), (-10, 5, 2), pelle, ala)
    m.due('hand', 'dito_ala', (-11, 5, -1.5), (-10, 6, -0.5), pelle, OSSO)
    m.due('thigh', 'zampa', (-1.5, 1, 0.5), (-0.5, 3, 1.5), pelle, pelo)
    m.due('foot', 'artiglio', (-1.5, 0, 0.5), (-0.5, 1, 2.5), pelle, OSSO)
    return m


# 6. La Larva di Pozzo: un vermone bianco lungo 1,03 m e alto 0,33 m, a segmenti rigidi come vertebre, la bocca rotonda coi denti.
@specie
def larva():
    m = creatura('larva', {'pelvis': (0, 3, 1.5), 'torso': (0, 3, -3.5), 'head': (0, 3.5, -6), 'jaw': (0, 3.5, -11), 'tail_1': (0, 2.5, 4),
                           'tail_2': (0, 2, 8)}, {'jaw': 'head', 'tail_1': 'pelvis', 'tail_2': 'tail_1'}, lato=64,
                 senza=('upper_arm', 'forearm', 'hand', 'thigh', 'shin', 'foot'))
    cera = [T['cera'][1], T['cera'][0], T['cera'][0], T['tela'][2]]
    gola = toni('tappeto', 1, 1, 0, 0)

    def bocca_tonda(lato, t, c):
        if lato == 'north':
            t.rett(1, 1, t.w - 2, t.h - 2, gola[1])
            t.rett(2, 2, t.w - 4, t.h - 4, gola[2])
            for x in range(1, t.w - 1, 2):
                t.punto(x, 1, OSSO[0])
                t.punto(x + 1, t.h - 2, OSSO[0])

    def anelli(lato, t, c):
        """L'orlo di ogni segmento in ombra, come una vertebra."""
        if lato in ('east', 'west'):
            t.rett(0, 0, 1, t.h, c[3])
        elif lato == 'up':
            t.rett(0, 0, t.w, 1, c[3])
    pezzi = (('head', 'segmento_1', 3.5, 7, -11, -6), ('torso', 'segmento_2', 3, 6, -6, -1), ('pelvis', 'segmento_3', 2.5, 5, -1, 4),
             ('tail_1', 'segmento_4', 2, 4, 4, 8), ('tail_2', 'segmento_5', 1.5, 3, 8, 11))
    for osso, nome, mezza, alta, z0, z1 in pezzi:
        m.cubo(osso, nome, (-mezza, 0, z0), (mezza, alta, z1), pelle, cera, decora=anelli)
        m.cubo(osso, nome.replace('segmento', 'cresta'), (-0.5, alta - 0.5, z0 + 1), (0.5, alta + 0.5, z1 - 1), pelle, cera)
        if alta > 4:
            m.due(osso, nome.replace('segmento', 'apofisi'), (-mezza - 1, 1.5, z0 + 1.5), (-mezza + 1, 2.5, z1 - 1.5), pelle, cera)
    m.cubo('jaw', 'bocca', (-2.5, 1, -11.5), (2.5, 6, -10.5), pelle, cera, decora=bocca_tonda)
    return m



# ---- le misure: ciò che serve alla persona per giudicare, e al voxel artist per non sbagliare ---------------------------

def lineare(c):
    c = c / 255
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def luminanza(rgb_):
    r, g, b = (lineare(v) for v in rgb_)
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def texel(toppe):
    """Colore -> quanti texel lo usano, sulle facce disegnate."""
    conta = {}
    for t, _ in toppe:
        for riga in t.p:
            for c in riga:
                if c:
                    conta[c] = conta.get(c, 0) + 1
    return conta


def aspetto(m):
    """Luminanza media (0-1, lineare), quota di texel che fanno luce, la tinta più usata e la saturazione media."""
    corpo, acceso = texel(m.toppe), texel(m.accese)
    tutti = sum(corpo.values()) or 1
    media = sum(luminanza(c) * n for c, n in corpo.items()) / tutti
    hsv = {c: colorsys.rgb_to_hsv(*(v / 255 for v in c)) for c in corpo}
    saturo = sum(hsv[c][1] * n for c, n in corpo.items()) / tutti
    principali = sorted(corpo.items(), key=lambda v: -v[1])[:3]
    return {'luce': media, 'accesi': sum(acceso.values()) / (tutti + sum(acceso.values())), 'saturo': saturo,
            'principali': [('#%02x%02x%02x' % c, round(n / tutti * 100)) for c, n in principali]}


def tinta(m):
    """La tinta media dei texel saturi (sopra 0,2), in gradi, o None se il corpo è grigio."""
    x = y = n = 0.0
    for c, quanti in texel(m.toppe).items():
        h, s, _ = colorsys.rgb_to_hsv(*(v / 255 for v in c))
        if s > 0.2:
            x, y, n = x + math.cos(h * math.tau) * quanti, y + math.sin(h * math.tau) * quanti, n + quanti
    return None if not n else round(math.degrees(math.atan2(y, x)) % 360)


def ingombro(m):
    tutti = [v for _, _, otto in m.vertici({}) for v in otto]
    return [(min(v[i] for v in tutti) * METRI, max(v[i] for v in tutti) * METRI) for i in range(3)]


def misura(m, riferimenti):
    (x0, x1), (y0, y1), (z0, z1) = ingombro(m)
    a = aspetto(m)
    triangoli = 2 * sum(f['texture'] is not None for _, c in m.cubi for f in c['faces'].values())
    print(f'{m.nome}: {len(m.cubi)} cubi, {triangoli} triangoli; alto {y1:.2f} m, largo {x1 - x0:.2f}, lungo {z1 - z0:.2f}')
    print(f'   luce media {a["luce"]:.3f}, saturazione {a["saturo"]:.2f}, tinta {tinta(m)}°, fa luce il {a["accesi"] * 100:.1f} %; colori più usati',
          *(f'{c} {q} %' for c, q in a['principali']))
    for nome, (luce, tinta_) in riferimenti.items():
        rapporto = (a['luce'] + 0.05) / (luce + 0.05)
        diversa = '—' if tinta_ is None or tinta(m) is None else f'{min(abs(tinta(m) - tinta_), 360 - abs(tinta(m) - tinta_))}°'
        print(f'   contro {nome}: luce {rapporto:.2f} volte, tinta diversa di {diversa}')
    guai = [f'{m.nome}: {c["name"]} misura {d}: ogni lato è un numero intero di unità' for _, c in m.cubi
            for d in [[b - a_ for a_, b in zip(c['from'], c['to'])]] if any(v != int(v) for v in d)]
    if a['luce'] < 0.012:
        guai.append(f'{m.nome}: troppo scuro, luce media {a["luce"]:.3f}: al buio del dungeon sparisce')
    return guai


def riferimenti():
    """Muro e pavimento del dungeon, e il Goblin: luce media e tinta."""
    muro = sum(luminanza(c) for c in T['muro'] + T['pavimento']) / len(T['muro'] + T['pavimento'])
    g = goblin()
    return {'il dungeon': (muro, None), 'il Goblin': (aspetto(g)['luce'], tinta(g))}


if __name__ == '__main__':
    leggi = argparse.ArgumentParser(description='Disegna i modelli di prova delle specie dei piani 1-4 (SNZ-167).')
    leggi.add_argument('nomi', nargs='*', help='le specie da fare (tutte, se mancano): ' + ', '.join(SPECIE))
    leggi.add_argument('--misure', action='store_true', help='stampa le misure e non scrive')
    argomenti = leggi.parse_args()
    ignote = set(argomenti.nomi) - set(SPECIE)
    if ignote:
        sys.exit('specie che non ci sono: ' + ', '.join(sorted(ignote)))
    rif, guai = riferimenti(), []
    for nome in argomenti.nomi or SPECIE:
        modello = SPECIE[nome]()
        guai += misura(modello, rif)
        if not argomenti.misure:
            modello.scrivi()
            print('   scritto')
    if NUOVI and not argomenti.misure:
        tavolozza(NUOVI)
    print(*guai, sep='\n')
    sys.exit(bool(guai))
