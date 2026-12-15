"""I modelli di prova delle specie dei piani 1-4 del dungeon (SNZ-167): solo forma e colori, in posa ferma, senza animazioni.

Servono alla persona per scegliere le specie anche guardandole (le proposte del game designer, SNZ-166). Scrivono
gioco/asset/modelli/prova_specie_<nome>.bbmodel col suo PNG (e `_emissivo.png` per ciò che fa luce), con gli attrezzi di
creature.py e genera_goblin.py. Una specie scelta si rifà poi per bene, con le animazioni, in un generatore suo.

    python prova/genera_prova_specie.py               scrive tutti i modelli di prova, poi strumenti/verifica_modelli --correggi
    python prova/genera_prova_specie.py ratto talpa   solo quelli nominati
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
from genera_goblin import a_naso, arti, bocca, dita, goblin, orbite, rgb, segno, sfilacciato, tavolozza, unghie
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


# 1. Il Rosicchiatore: un ratto di galleria senza pelo, grosso come un gatto; lungo 0,61 m senza la coda, alto 0,30 m.
@specie
def rosicchiatore():
    m = creatura('rosicchiatore', {
        'pelvis': (0, 4, 2), 'torso': (0, 4, 0), 'head': (0, 5, -3.5), 'upper_arm': (-2.5, 3.5, -2), 'forearm': (-2.5, 2, -2), 'hand': (-2.5, 1, -2),
        'thigh': (-3.5, 4, 2.5), 'shin': (-3.5, 2.5, 2.5), 'foot': (-3.5, 1, 2.5), 'jaw': (0, 3, -6), 'tail_1': (0, 4.5, 4), 'tail_2': (0, 3, 8.5)},
        {'jaw': 'head', 'tail_1': 'pelvis', 'tail_2': 'tail_1'}, lato=64)
    p = toni('stipite', 3, 2, 1, 0)
    ventre = toni('stipite', 4, 4, 3, 3)
    rosa = [T['terracotta'][3], T['terracotta'][2], T['terracotta'][1], T['terracotta'][0]]
    occhi_ = nuovi('occhi del rosicchiatore', '#b8e6a0') * 3
    pancia = insieme(tinta_sotto(ventre), macchie(p[2:], 8, 'ratto'))
    m.cubo('torso', 'spalle', (-3, 2.5, -4.5), (3, 6.5, 0.5), pelle, p, decora=pancia)
    m.cubo('pelvis', 'groppa', (-3.5, 2, -0.5), (3.5, 7, 4.5), pelle, p, decora=pancia)
    m.cubo('head', 'testa', (-2, 3, -7.5), (2, 7, -3.5), pelle, p, decora=tinta_sotto(ventre))
    m.cubo('head', 'muso', (-1, 2.5, -9), (1, 4.5, -7), pelle, p, decora=insieme(tinta_sotto(ventre), segno((0, 0), (1, 0), colore=rosa[2])))
    m.cubo('head', 'naso', (-0.5, 4, -9.5), (0.5, 5, -8.5), pelle, rosa)
    m.due('head', 'orecchio', (-3, 6.5, -5), (-1, 8.5, -4), pelle, rosa, decora=bordo(p[1], ('south',)))
    m.cubo('jaw', 'incisivo_l', (-1, 0.5, -9), (0, 2.5, -8), stoffa, OSSO)
    m.cubo('jaw', 'incisivo_r', (0, 0.5, -9), (1, 2.5, -8), stoffa, OSSO)
    for lato, x in (('l', -2.5), ('r', 1.5)):
        m.acceso('head', f'occhio_{lato}', (x, 5, -8), (x + 1, 6, -7), occhi_)
    m.due('upper_arm', 'zampa_davanti', (-3.5, 1, -3), (-1.5, 3, -1), pelle, p)
    m.due('hand', 'piede_davanti', (-3.5, 0, -4.5), (-1.5, 1, -1.5), pelle, rosa, decora=dita)
    m.due('thigh', 'zampa_dietro', (-4.5, 1, 1), (-2.5, 5, 4), pelle, p)
    m.due('foot', 'piede_dietro', (-4.5, 0, 0), (-2.5, 1, 4), pelle, rosa, decora=dita)
    m.cubo('tail_1', 'coda_1', (-0.5, 4, 4), (0.5, 5, 9), pelle, rosa, gira=(20, 0, 0), perno=(0, 4.5, 4))
    m.cubo('tail_2', 'coda_2', (-0.5, 2.5, 8.5), (0.5, 3.5, 14.5), pelle, rosa, gira=(30, 0, 0), perno=(0, 3, 8.5))
    return m


# 2. Lo Scarabeo di Volta: una cupola di pietra scura coi licheni, sei zampe, il corno; lungo 1,6 m, largo 1,2, alto 0,84.
@specie
def scarabeo():
    m = creatura('scarabeo', {
        'pelvis': (0, 8, 6), 'torso': (0, 8, -2), 'head': (0, 8, -9), 'upper_arm': (-9, 6, -6), 'forearm': (-11, 6, -6), 'hand': (-11, 1, -6),
        'thigh': (-9, 6, 9), 'shin': (-11, 6, 9), 'foot': (-11, 1, 9), 'shell': (0, 12, 2), 'horn': (0, 10, -14), 'mandible': (-3, 6, -15),
        'leg_mid': (-9, 6, 1.5), 'leg_mid_low': (-11, 6, 1.5)},
        {'shell': 'torso', 'horn': 'head', 'mandible_l': 'head', 'mandible_r': 'head', 'leg_mid_l': 'torso', 'leg_mid_r': 'torso',
         'leg_mid_low_l': 'leg_mid_l', 'leg_mid_low_r': 'leg_mid_r'})
    m.lato_acceso = 64
    pietra = toni('muro', 4, 3, 2, 1)
    licheni = macchie([*T['muschio'], T['fiori bianchi'][0]], 14, 'licheni', lati=('up', 'north', 'south', 'east', 'west'))
    ferro = [T['ferro'][2], T['ferro'][2], T['ferro'][1], T['ferro'][0]]
    brace = rgb('#f58a2c', '#d4551c', '#8f2f14')
    m.cubo('torso', 'ventre', (-8, 4, -9), (8, 7, 12), pelle, ferro)
    m.cubo('shell', 'guscio_1', (-10, 6.5, -10), (10, 12.5, 14), pelle, pietra, decora=licheni)
    m.cubo('shell', 'guscio_2', (-8, 12, -8), (8, 16, 12), pelle, pietra, decora=licheni)
    m.cubo('shell', 'guscio_3', (-5, 15.5, -5), (5, 18.5, 9), pelle, pietra, decora=licheni)
    # Le crepe color brace fra le placche: fanno luce da sé (nel gioco si accenderanno nella carica; qui sono sempre accese).
    m.acceso('shell', 'crepa_dorso', (-0.5, 18, -5.5), (0.5, 19, 9.5), brace)
    m.acceso('shell', 'crepa_dietro', (-0.5, 7, 13.5), (0.5, 15, 14.5), brace)
    for lato, s in (('l', -1), ('r', 1)):
        x0 = -10.5 if s < 0 else 9.5
        m.acceso('shell', f'crepa_fianco_{lato}', (x0, 9, -8), (x0 + 1, 10, 12), brace)
        m.acceso('shell', f'crepa_spalla_{lato}', (s * 4 - 0.5, 12.5, -8.5), (s * 4 + 0.5, 16.5, -7.5), brace)
        m.acceso('shell', f'crepa_mezzo_{lato}', (s * 8.5 - 0.5, 12.5, 1), (s * 8.5 + 0.5, 13.5, 6), brace)
    m.cubo('head', 'testa', (-5, 5, -16), (5, 11, -9), pelle, ferro, decora=macchie([T['ferro'][0]], 10, 'testa'))
    m.cubo('horn', 'corno', (-1.5, 10.5, -15), (1.5, 14.5, -12), pelle, pietra, gira=(-20, 0, 0), perno=(0, 10.5, -13.5))
    m.cubo('horn', 'corno_punta', (-1, 14, -16), (1, 17, -14), pelle, OSSO, gira=(-20, 0, 0), perno=(0, 10.5, -13.5))
    m.due('mandible', 'mandibola', (-4, 5.5, -19), (-2, 7.5, -15), pelle, ferro, gira=(0, -12, 0), perno=(-3, 6.5, -15))
    for osso, sotto, z in (('upper_arm', 'forearm', -6), ('leg_mid', 'leg_mid_low', 1.5), ('thigh', 'shin', 9)):
        nome = {'upper_arm': 'davanti', 'leg_mid': 'mezzo', 'thigh': 'dietro'}[osso]
        m.due(osso, f'femore_{nome}', (-11.5, 5, z - 1.5), (-8.5, 7, z + 1.5), pelle, ferro)
        m.due(sotto, f'tibia_{nome}', (-12, 1, z - 1), (-10, 6, z + 1), pelle, ferro)
    m.due('hand', 'artiglio_davanti', (-12.5, 0, -8), (-10.5, 1, -5), pelle, ferro, decora=unghie)
    m.due('foot', 'artiglio_dietro', (-12.5, 0, 8), (-10.5, 1, 11), pelle, ferro, decora=unghie)
    m.due('leg_mid_low', 'artiglio_mezzo', (-12.5, 0, 0), (-10.5, 1, 3), pelle, ferro, decora=unghie)
    return m


# 3. Il Soffiaspore: un fungo che cammina su due radici, alto 1,31 m, col cappello largo 1,22 m e le macchie verde-azzurre accese.
@specie
def soffiaspore():
    m = creatura('soffiaspore', {
        'pelvis': (0, 6, 0), 'torso': (0, 8, 0), 'head': (0, 21, 0), 'thigh': (-3, 6, 0), 'shin': (-3.5, 3.5, 0), 'foot': (-4, 1.5, 0), 'sac': (0, 20, -4.5)},
        {'sac': 'head'}, senza=('upper_arm', 'forearm', 'hand'))
    m.lato_acceso = 64
    gambo = [T['tela'][1], T['tela'][0], T['pelliccia'][2], T['pelliccia'][1]]
    cappello = toni('legno scuro', 2, 1, 0, 0)
    luce = rgb('#b4dfd2', '#7bbcb0', '#57a098')
    terra = [T['terra'][1], T['terra'][1], T['terra'][0], T['terra'][0]]
    m.cubo('pelvis', 'base_gambo', (-5, 5, -5), (5, 9, 5), pelle, gambo, decora=macchie(terra[2:], 10, 'base'))
    m.cubo('torso', 'gambo', (-4.5, 8.5, -4.5), (4.5, 21.5, 4.5), pelle, gambo)
    m.cubo('head', 'lamelle', (-12, 21, -12), (12, 22, 12), fasce, toni('tela', 1, 0, 0, 0))
    m.cubo('head', 'cappello', (-13, 22, -13), (13, 26, 13), pelle, cappello, decora=bordo(cappello[3]))
    m.cubo('head', 'cappello_cima', (-10, 26, -10), (10, 29, 10), pelle, cappello)
    macchie_ = [(-12, 26, -2, 3), (9, 26, -12, 3), (10, 26, 6, 2), (-8, 26, 10, 2), (-12, 26, -11, 2), (1, 26, 10.5, 2), (-1, 26, -12.5, 2), (10.5, 26, -3, 2),
                (-6, 29, -6, 3), (3, 29, -8, 2), (4, 29, 2, 3), (-5, 29, 4, 2), (-1, 29, -1, 2)]
    for i, (x, y, z, w) in enumerate(macchie_):
        m.acceso('head', f'macchia_{i + 1}', (x, y - 0.5, z), (x + w, y + 0.5, z + w), luce)
    for i, (x, z, lungo) in enumerate(((-6, -13.5, 3), (4, -13.5, 2), (-13.5, 3, 3), (12.5, -7, 2), (12.5, 5, 3), (-2, 12.5, 3))):
        dx, dz = (lungo, 1) if z in (-13.5, 12.5) else (1, lungo)
        m.acceso('head', f'macchia_orlo_{i + 1}', (x, 23, z), (x + dx, 25, z + dz), luce)
    m.acceso('sac', 'sacca', (-3, 15, -7), (3, 20, -4), luce)
    m.socket('socket_bocca', 'sac', (0, 17.5, -7))
    m.due('thigh', 'radice', (-5.5, 3, -2), (-1.5, 7, 2), pelle, terra)
    m.due('shin', 'radice_bassa', (-6, 1, -2.5), (-2, 4, 1.5), pelle, terra)
    m.due('foot', 'radice_piede', (-7, 0, -3), (-2, 1, 2), pelle, terra)
    m.due('foot', 'radichetta', (-8.5, 0, -5), (-6.5, 1, -3), pelle, terra)
    return m


# 4. Il Sassobocca: un mucchio di pietre che è una bocca. Chiuso è largo 1,22 m, profondo 1 m, alto 0,7 m; aperto il coperchio sale.
def sassobocca(aperto):
    m = creatura('sassobocca' + ('_aperto' if aperto else ''), {
        'pelvis': (0, 5, 4), 'torso': (0, 5, 0), 'head': (0, 8, 10), 'upper_arm': (-8, 3, -5), 'forearm': (-8, 2, -5), 'hand': (-8, 1, -5),
        'thigh': (-8, 3, 5), 'shin': (-8, 2, 5), 'foot': (-8, 1, 5), 'tongue': (0, 8, 4), 'eye': (-4.5, 10.5, -10.5)},
        {'tongue': 'torso', 'eye_l': 'head', 'eye_r': 'head'})
    guscio = toni('pavimento', 4, 3, 2, 1)
    sasso = toni('muro', 3, 2, 2, 1)
    gola = toni('tappeto', 2, 1, 0, 0)
    denti = toni('stipite', 4, 4, 3, 2)
    viola = rgb('#c9a4f2', '#c9a4f2', '#9a6bd6') if aperto else rgb('#9a6bd6', '#6f43a8', '#6f43a8')
    polvere = macchie(sasso[2:], 10, 'polvere')
    # Il coperchio gira attorno alla cerniera dietro (la testa): aperto, di 70°; le pietre sopra, ferme o appena storte da chiuso.
    su = {'gira': (70, 0, 0), 'perno': (0, 8, 10)} if aperto else {}

    def storta(g):
        return su or {'gira': g, 'perno': None}
    m.cubo('torso', 'mascella', (-12, 2, -10), (12, 8, 10), pelle, guscio, decora=insieme(polvere, tinta_sotto(gola, 'up')))
    m.cubo('torso', 'pietra_bassa_1', (-13, 2, -6), (-11, 6, 3), pelle, sasso, gira=(0, 8, 6))
    m.cubo('torso', 'pietra_bassa_2', (10.5, 2, -3), (13.5, 5, 6), pelle, guscio, gira=(0, -10, -5))
    m.cubo('tongue', 'lingua', (-3, 7.5, -6), (3, 8.5, 4), pelle, gola)
    m.cubo('head', 'guscio', (-13, 8, -10.5), (13, 13, 10.5), pelle, guscio, decora=insieme(polvere, tinta_sotto(gola)), **su)
    m.cubo('head', 'guscio_cima', (-9, 12.5, -7), (8, 15.5, 6), pelle, sasso, decora=polvere, **storta((0, 6, 3)))
    m.cubo('head', 'pietra_1', (3, 13, -9), (10, 16, -2), pelle, guscio, decora=polvere, **storta((8, -12, -6)))
    m.cubo('head', 'pietra_2', (-12, 12.5, 1), (-6, 15.5, 8), pelle, sasso, **storta((-6, 10, 9)))
    m.cubo('head', 'pietra_3', (5, 12.5, 4), (11, 14.5, 9), pelle, guscio, **storta((5, -20, 4)))
    for i, x in enumerate((-10, -6, -2, 2.5, 7)):
        m.cubo('head', f'dente_su_{i + 1}', (x, 6.5, -9.5), (x + 1, 8.5, -8.5), pelle, denti, **su)
    for i, x in enumerate((-8, -4, 0.5, 5, 9)):
        m.cubo('torso', f'dente_giu_{i + 1}', (x, 7.5, -9.5), (x + 1, 9.5, -8.5), pelle, denti)
    for lato, s in (('l', -1), ('r', 1)):
        x = -6 if s < 0 else 3
        m.acceso(f'eye_{lato}', f'fessura_{lato}', (x, 10, -11), (x + 3, 11, -10), viola, **su)
    for osso, z in (('upper_arm', -5), ('thigh', 5)):
        m.due(osso, f'zampa_{"davanti" if z < 0 else "dietro"}', (-9.5, 0.5, z - 1.5), (-6.5, 3.5, z + 1.5), pelle, sasso)
    return m


SPECIE['sassobocca'] = lambda: sassobocca(False)
SPECIE['sassobocca_aperto'] = lambda: sassobocca(True)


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
