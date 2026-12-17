"""Genera le animazioni del KO (SNZ-205) del corpo comune in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_ko.py            riscrive `ko_fall`, `ko_idle`, `ko_crawl`, `ko_rise` e `revive`, e lascia il resto com'è
    python prova/genera_ko.py --misure   stampa pieghe, quote da terra di corpo, pezzi delle classi, armi e vestiti, e gli istanti utili, senza scrivere

Chi è KO sta bocconi, sollevato sugli avambracci, con la testa alta e le gambe distese all'indietro, appena divaricate, i piedi con la punta in giù (SNZ-211:
le gambe «a rana» con lo stinco in su sembravano in aria, e strisciando un piede saliva a 0,5 m: ora ogni giuntura delle gambe sta sotto 0,32 m).
`ko_fall` cede sulle ginocchia e cade in avanti fino a quella posa; `ko_idle` ci resta, col fiato corto; `ko_crawl` striscia sui gomiti, un braccio e
la gamba opposta per volta (la strada la fa il gioco: la clip resta sul posto); `ko_rise` si rialza, a quattro zampe, su un ginocchio, in piedi nella
posa di `idle`. `revive` è chi rianima: in ginocchio sul destro, chinato in avanti, le mani che premono sulla schiena del compagno.

In ogni campione il bacino si alza o si abbassa quanto basta perché il punto più basso tocchi terra: il corpo, oppure i pezzi delle classi indossati
(corazza, schiniere, bracciali, tracolla), che possono entrare di TOLLERANZA unità. Tutto entro BendLimits (90° le giunture, 60° il polso, 15° il busto,
30° la testa; il bacino è libero). Solo libreria standard. Chi le ritocca in Blockbench non usi più questo script: la sua versione vince.
"""
from __future__ import annotations

import argparse
import json
import math

from creature import ANDATURE, FPS, PADRI, ZERO, angolo, gira, matrice, meno, mischia, per, piu, spigoli
from foglio_vestiti import VESTITI, di
from genera_classi import BASE, CLASSI, leggi, pezzi
from genera_corsa import FILE
from genera_spada import animazione

PERNI = {g['name']: tuple(float(v) for v in g['origin']) for g in BASE['groups']}
LIMITI = {'torso': 15, 'head': 30, 'hand_l': 60, 'hand_r': 60}      # BendLimits: le altre ossa 90°, il bacino libero
TOLLERANZA = 0.5     # quanto un pezzo indossato può entrare nel pavimento: 2,3 cm in scena, come in genera_classi --misure
CM = 0.75 / 16 * 100


# ---- le ossa nel mondo -------------------------------------------------------------------------------------------------

def mondo(posa):
    """Osso -> (rotazione, dove sta il pivot). `posa`: osso -> gradi, e 'pos' lo scarto del bacino."""
    fuori = {}
    for osso, padre in PADRI.items():
        r = matrice(posa.get(osso, ZERO))
        if padre is None:
            fuori[osso] = r, piu(PERNI[osso], posa.get('pos', ZERO))
        else:
            rp, pp = fuori[padre]
            fuori[osso] = per(rp, r), piu(pp, gira(rp, meno(PERNI[osso], PERNI[padre])))
    return fuori


def vertici(posa, cubi, m=None):
    """(osso, cubo, gli otto vertici nel mondo) di una lista (osso, come è montato, cubo)."""
    m = m or mondo(posa)
    for osso, come, c in cubi:
        punti = spigoli(c)
        if come is None:
            r, p = m[osso]
            perno = PERNI[osso]
        elif come[0] == 'arma':                      # l'arma in mano: il suo perno sul pugno, girata come il suo marcatore
            _, perno, padre, giro = come
            rp, pp = m[padre]
            r, p = per(rp, matrice(giro)), piu(pp, gira(rp, meno(perno, PERNI[padre])))
        else:                                        # riposta: la matrice della classe porta i punti del modulo sull'osso
            mat, punto = come
            punti = [tuple(sum(mat[i][k] * d[k] for k in range(3)) + mat[i][3] for i in range(3)) for d in (meno(v, punto) for v in punti)]
            r, p = m[osso]
            perno = PERNI[osso]
        yield osso, c['name'], [piu(p, gira(r, meno(v, perno))) for v in punti]


def basso(posa, cubi, m=None):
    """Il punto più basso e di quale cubo."""
    return min(((min(v[1] for v in otto), nome) for _, nome, otto in vertici(posa, cubi, m)), default=(99.0, '-'))


# ---- che cosa si misura: il corpo, i pezzi delle classi, le armi, i vestiti ---------------------------------------------------

def gruppi():
    fuori = {'corpo': [(o, None, c) for o, c in pezzi(BASE)]}
    for fai in CLASSI:
        m = fai()
        di_file = {c['name']: f for f, (_, _, _, cubi) in m.moduli.items() for c in cubi}
        addosso = [(o, None, c) for o, c in m.cubi if o in PADRI and di_file[c['name']] not in m.riposte]
        # Lo schiniere è uno, montato su tutti e due gli stinchi (come in genera_classi).
        addosso += [('shin_r', None, {**c, 'name': c['name'] + '_r', 'from': [c['from'][0] + 5, *c['from'][1:]], 'to': [c['to'][0] + 5, *c['to'][1:]],
                                       'origin': [c['origin'][0] + 5, *c['origin'][1:]]}) for o, _, c in addosso if o == 'shin_l']
        # Il fodero, con la spada dentro, pende e lo gira il gioco perché non pianti in terra (HangingPiece): qui non si conta.
        riposto = [(osso, (mat, m.moduli[f][1]), c) for f, (osso, mat) in m.riposte.items() if osso != 'pelvis' for c in m.moduli[f][3]]
        in_mano = [(o, ('arma', m.perni[o], m.padri[o], m.giro_arma[o]), c) for o, c in m.cubi if o in m.giro_arma]
        in_mano += [(o, None, c) for o, c in m.cubi if o in PADRI and di_file[c['name']] in m.riposte]
        nome = m.nome.replace('classe_', '')
        fuori[f'{nome}: pezzi addosso'] = addosso
        fuori[f'{nome}: armi riposte'] = riposto
        fuori[f'{nome}: armi in mano'] = in_mano
    for parte in ('top', 'bottom', 'shoes', 'hair', 'beard'):
        for v in di(parte):
            modello = VESTITI[v]['model']
            cubi = [(o, None, c) for o, c in leggi(modello)] if modello else []
            cubi = [q for q in cubi if q[0] in PADRI]         # le ciocche che cadono le muove il gioco (HairMotion)
            if cubi:
                fuori[f'vestito {modello}'] = cubi
    return fuori


GRUPPI = gruppi()
# Ciò che si porta e poggia a terra con chi ci sta: i pezzi delle classi indossati e i vestiti, non capelli e barbe che pendono.
ADDOSSO = [q for nome, cubi in GRUPPI.items() if nome.endswith('pezzi addosso') or (nome.startswith('vestito') and '_capelli_' not in nome) for q in cubi]


def a_terra(posa, senza=()):
    """La posa col bacino alzato o abbassato perché tocchi terra il corpo, o un pezzo indossato o un vestito fino a TOLLERANZA; le ossa `senza` non
    contano."""
    p = {**posa, 'pos': (posa['pos'][0], 0.0, posa['pos'][2])}
    m = mondo(p)
    corpo, sopra = ([q for q in cubi if q[0] not in senza] for cubi in (GRUPPI['corpo'], ADDOSSO))
    y = min(basso(p, corpo, m)[0], basso(p, sopra, m)[0] + TOLLERANZA)
    return {**p, 'pos': (p['pos'][0], -y, p['pos'][2])}


# ---- le pose ---------------------------------------------------------------------------------------------------------------

def specchio(lato_l, **resto):
    """Le ossa `_l` date, le `_r` speculari (y e z di segno opposto)."""
    fuori = dict(resto)
    for osso, g in lato_l.items():
        fuori[osso] = g
        if osso.endswith('_l') and osso[:-2] + '_r' not in lato_l:
            fuori[osso[:-2] + '_r'] = (g[0], -g[1], -g[2])
    return fuori


def posa(pelvis=ZERO, torso=ZERO, head=ZERO, pos=ZERO, **ossa):
    tutte = {o: ZERO for o in PADRI}
    tutte.update(pelvis=pelvis, torso=torso, head=head, **ossa)
    return {**tutte, 'pos': pos}


IDLE = posa(upper_arm_l=(0, 0, -3), upper_arm_r=(0, 0, 3), forearm_l=(10, 0, 0), forearm_r=(10, 0, 0))     # `idle` al primo campione

GAMBE_DISTESE = {'thigh_l': (0, 14, -6), 'shin_l': (-6, 0, 0), 'foot_l': (55, 0, 0)}
BRACCIA_SUI_GOMITI = {'upper_arm_l': (75, 0, -20), 'forearm_l': (72, 0, 0), 'hand_l': (15, 0, 0)}
STESO = posa(pelvis=(-85, 0, 0), torso=(12, 0, 0), head=(26, 0, 0), **specchio({**BRACCIA_SUI_GOMITI, **GAMBE_DISTESE}))
FIATO = {**STESO, 'torso': (14.5, 0, 0), 'head': (28.5, 0, 0), **specchio({'upper_arm_l': (78, 0, -20), 'forearm_l': (70, 0, 0), 'hand_l': (15, 0, 0)})}


def ko_fall():
    # Le gambe cedono, i piedi passano sulle punte e le ginocchia battono a terra; poi si va giù in avanti, sulle mani, e ci si tira su sui gomiti.
    cede = posa(pelvis=(-12, 0, 0), torso=(-10, 0, 0), head=(-18, 0, 0), **specchio({
        'upper_arm_l': (12, 0, -8), 'forearm_l': (20, 0, 0), 'thigh_l': (15, 0, -4), 'shin_l': (-40, 0, 0), 'foot_l': (37, 0, 0)}))
    punte = posa(pelvis=(-20, 0, 0), torso=(-11, 0, 0), head=(-19, 0, 0), **specchio({
        'upper_arm_l': (15, 0, -9), 'forearm_l': (22, 0, 0), 'thigh_l': (10, 0, -4), 'shin_l': (-80, 0, 0), 'foot_l': (20, 0, 0)}))
    ginocchia = posa(pelvis=(-22, 0, 0), torso=(-12, 0, 0), head=(-20, 0, 0), **specchio({
        'upper_arm_l': (18, 0, -10), 'forearm_l': (25, 0, 0), 'thigh_l': (22, 0, -4), 'shin_l': (-88, 0, 0), 'foot_l': (-40, 0, 0)}))
    avanti = posa(pelvis=(-58, 0, 0), torso=(0, 0, 0), head=(5, 0, 0), **specchio({
        'upper_arm_l': (70, 0, -18), 'forearm_l': (40, 0, 0), 'hand_l': (30, 0, 0), 'thigh_l': (35, 30, -15), 'shin_l': (-60, 0, 0), 'foot_l': (-88, 0, 0)}))
    giu = posa(pelvis=(-88, 0, 0), torso=(4, 0, 0), head=(12, 0, 0), **specchio({
        'upper_arm_l': (66, 0, -22), 'forearm_l': (80, 0, 0), 'hand_l': (20, 0, 0), **GAMBE_DISTESE, 'shin_l': (-15, 0, 0)}))
    return [(0, 'dolce', IDLE), (6, 'parte', cede), (8, 'dritta', punte), (10, 'parte', ginocchia), (18, 'parte', avanti), (24, 'dolce', giu),
            (33, 'dolce', STESO)], 'hold'


def ko_idle():
    # Il fiato corto: due respiri in 1,2 s, il petto che sale sugli avambracci.
    return [(0, 'dolce', STESO), (6, 'dolce', FIATO), (18, 'dolce', STESO), (24, 'dolce', FIATO), (36, 'dolce', STESO)], 'loop'


def ko_rise():
    # Si spinge sulle mani, a quattro zampe, in ginocchio col busto su; il piede sinistro passa avanti largo, di lato, e ci si alza in un passo.
    spinge = posa(pelvis=(-80, 0, 0), torso=(10, 0, 0), head=(20, 0, 0), **specchio({
        'upper_arm_l': (62, 0, -12), 'forearm_l': (30, 0, 0), 'hand_l': (55, 0, 0), 'thigh_l': (30, 30, -15), 'shin_l': (-60, 0, 0), 'foot_l': (-45, 0, 0)}))
    carponi = posa(pelvis=(-72, 0, 0), torso=(4, 0, 0), head=(14, 0, 0), **specchio({
        'upper_arm_l': (66, 0, -6), 'forearm_l': (0, 0, 0), 'hand_l': (55, 0, 0), 'thigh_l': (72, 0, -4), 'shin_l': (-88, 0, 0), 'foot_l': (-75, 0, 0)}))
    in_ginocchio = posa(pelvis=(-5, 0, 0), torso=(4, 0, 0), head=(2, 0, 0), **specchio({
        'upper_arm_l': (10, 0, -8), 'forearm_l': (25, 0, 0), 'thigh_l': (5, 0, -4), 'shin_l': (-88, 0, 0), 'foot_l': (-75, 0, 0)}))
    passa = {**in_ginocchio, 'thigh_l': (55, 0, -40), 'shin_l': (-88, 0, 0), 'foot_l': (-40, 0, 0)}
    passo = posa(pelvis=(-8, 0, 0), torso=(5, 0, 0), head=(2, 0, 0), upper_arm_l=(15, 0, -8), forearm_l=(30, 0, 0), upper_arm_r=(8, 0, 8), forearm_r=(20, 0, 0),
                 thigh_l=(60, 0, -4), shin_l=(-60, 0, 0), foot_l=(8, 0, 0), thigh_r=(-20, 0, 4), shin_r=(-30, 0, 0), foot_r=(25, 0, 0))
    return [(0, 'dolce', STESO), (8, 'dolce', spinge), (16, 'dolce', carponi), (26, 'dolce', in_ginocchio), (32, 'dolce', passa), (36, 'dolce', passo),
            (48, 'dolce', IDLE)], 'hold'


# ---- le braccia che vanno dove serve ---------------------------------------------------------------------------------------------

PUGNO = 14.0     # la y del pugno, nella mano a riposo


def pugno(p, lato):
    r, q = mondo(p)[f'hand_{lato}']
    return piu(q, gira(r, meno((PERNI[f'hand_{lato}'][0], PUGNO, 0.0), PERNI[f'hand_{lato}'])))


MANO = {lato: [q for q in GRUPPI['corpo'] if q[0] == f'hand_{lato}'] for lato in 'lr'}
BRACCIO = {lato: [q for q in GRUPPI['corpo'] + ADDOSSO if q[0] in (f'upper_arm_{lato}', f'forearm_{lato}', f'hand_{lato}')] for lato in 'lr'}


def raggiungi(p, lato, y, z, apre):
    """La posa con spalla e gomito di `lato` girati in x perché il braccio, coi pezzi delle classi, tocchi quota `y` col suo punto più basso, col pugno a
    `z` nel mondo; la spalla aperta di `apre` gradi."""
    s = 1 if lato == 'l' else -1
    spalla, gomito, polso = (f'{o}_{lato}' for o in ('upper_arm', 'forearm', 'hand'))
    rt, pt = mondo(p)[PADRI[spalla]]
    # Gli spigoli di ogni cubo del braccio, già scostati dal perno del suo osso: dopo si gira e si sposta e basta.
    spigoli_di = {o: [meno(v, PERNI[o]) for q in BRACCIO[lato] if q[0] == o for v in next(vertici(posa(), [q]))[2]] for o in (spalla, gomito, polso)}
    dito = meno((PERNI[polso][0], PUGNO, 0.0), PERNI[polso])

    def ossa(a, f):
        r1 = per(rt, matrice((a, 0, -apre * s)))
        p1 = piu(pt, gira(rt, meno(PERNI[spalla], PERNI[PADRI[spalla]])))
        r2 = per(r1, matrice((f, 0, 0)))
        p2 = piu(p1, gira(r1, meno(PERNI[gomito], PERNI[spalla])))
        r3 = per(r2, matrice(p[polso]))
        p3 = piu(p2, gira(r2, meno(PERNI[polso], PERNI[gomito])))
        return {spalla: (r1, p1), gomito: (r2, p2), polso: (r3, p3)}

    def errore(a, f):
        if angolo((a, 0, apre)) > 88 or not 0 <= f <= 88:
            return 1e9
        m = ossa(a, f)
        giu = min(q[1] + sum(m[o][0][1][k] * v[k] for k in range(3)) for o, tutti in spigoli_di.items() for v in tutti for q in (m[o][1],))
        dove = piu(m[polso][1], gira(m[polso][0], dito))
        return 20 * (giu - y) ** 2 + (dove[2] - z) ** 2      # la quota prima di tutto
    _, a, f = min((errore(a, f), a, f) for a in range(-40, 90, 5) for f in range(0, 90, 5))
    passo = 2.5
    while passo > 0.05:
        _, a, f = min((errore(a + da, f + df), a + da, f + df) for da in (-passo, 0, passo) for df in (-passo, 0, passo))
        passo /= 2
    return {**p, spalla: (round(a, 2), 0, -apre * s), gomito: (round(f, 2), 0, 0)}


def con_le_mani(p, mani):
    """`mani`: lato -> (y, z, apre). Prima il corpo a terra senza le braccia che si muovono, poi le braccia, poi di nuovo a terra con tutto: se un
    pugno non ci arriva resta dove può, e se andasse sotto il corpo si alza."""
    p = a_terra(p, senza=tuple(f'{o}_{lato}' for lato in mani for o in ('upper_arm', 'forearm', 'hand')))
    for lato, (y, z, apre) in mani.items():
        p = raggiungi(p, lato, y, z, apre)
    return a_terra(p)


# ---- strisciare --------------------------------------------------------------------------------------------------------------

STRISCIA = 48                   # campioni di un ciclo: 1,6 s
AVANTI, SOTTO = -15.8, -12.0    # dove prende terra il pugno, e fin dove tira: z nel mondo (più indietro, a terra, il braccio non ci arriva)
PUGNO_A_TERRA, ALZA = 0.0, 3.0  # la quota della mano che tira, e quanto si alza tornando avanti
GAMBA_TESA = (0, 14, -6), (-6, 0, 0), (55, 0, 0)
GAMBA_SU = (12, 20, -45), (-40, 0, 0), (55, 0, 0)


def bracciata(u):
    """Dove sta il pugno a `u` del suo ciclo: da 0 a 0,5 tira a terra, a velocità costante; poi torna avanti, alto."""
    if u < 0.5:
        return PUGNO_A_TERRA, AVANTI + (SOTTO - AVANTI) * u / 0.5
    t = (u - 0.5) / 0.5
    return PUGNO_A_TERRA + ALZA * math.sin(math.pi * t), SOTTO + (AVANTI - SOTTO) * ANDATURE['dolce'](t)


def ko_crawl_pose():
    fuori = []
    for i in range(STRISCIA + 1):
        fase = i / STRISCIA
        giro = 5 * math.sin(2 * math.pi * fase)
        lati, mani = {}, {}
        for lato, s, u in (('l', 1, fase), ('r', -1, (fase + 0.5) % 1)):
            su = 0.5 - 0.5 * math.cos(2 * math.pi * u)       # il ginocchio sale mentre il suo braccio tira, ed è su quando ha tirato
            for osso, tesa, alta in zip(('thigh', 'shin', 'foot'), GAMBA_TESA, GAMBA_SU):
                g = mischia(tesa, alta, su)
                lati[f'{osso}_{lato}'] = (g[0], g[1] * s, g[2] * s)
            lati[f'hand_{lato}'] = (20, 0, 0)
            mani[lato] = (*bracciata(u), 18)
        p = posa(pelvis=(-80, giro, 0), torso=(12, -giro, 0), head=(25, -giro / 2, 0), **lati)
        fuori.append(con_le_mani(p, mani))
    fuori[-1] = fuori[0]
    return fuori


# ---- chi rianima -----------------------------------------------------------------------------------------------------------

SCHIENA, DAVANTI, PREME = 9.5, -10.0, 1.0     # dove posa le mani: la schiena di chi è KO, a quella quota e a quella z; quanto preme


def chino(preme):
    """Chi rianima, in ginocchio sul destro e chinato; `preme` da 0 (mani appoggiate) a 1 (premute giù)."""
    p = posa(pelvis=(-25, 0, 0), torso=(-11 - 3 * preme, 0, 0), head=(-22, 0, 0), hand_l=(35, 0, 0), hand_r=(35, 0, 0),
             thigh_l=(88, 0, -6), shin_l=(-30, 0, 0), foot_l=(-33, 0, 0), thigh_r=(40, 0, 6), shin_r=(-88, 0, 0), foot_r=(-75, 0, 0))
    return con_le_mani(p, {'l': (SCHIENA - PREME * preme, DAVANTI, 14), 'r': (SCHIENA - PREME * preme, DAVANTI, 14)})


def revive_pose():
    return [chino(0.5 - 0.5 * math.cos(2 * math.pi * 2 * i / 36)) for i in range(37)]


NOMI = (('ko_fall', ko_fall), ('ko_idle', ko_idle), ('ko_crawl', ko_crawl_pose), ('ko_rise', ko_rise), ('revive', revive_pose))


def film(chiavi):
    """Una posa per campione, a terra."""
    fuori = []
    for (a, _, prima), (b, andatura, poi) in zip(chiavi, chiavi[1:]):
        for i in range(a, b + (b == chiavi[-1][0])):
            t = ANDATURE[andatura]((i - a) / (b - a))
            fuori.append(a_terra({o: mischia(prima[o], poi[o], t) for o in prima}))
    return fuori


def tutte():
    fuori = {}
    for nome, fai in NOMI:
        if nome in ('ko_crawl', 'revive'):
            pose, fine = fai(), 'loop'
        else:
            chiavi, fine = fai()
            pose = film(chiavi)
        if fine == 'loop':
            pose[-1] = pose[0]
        fuori[nome] = pose, fine
    return fuori


def per_il_file(p):
    """La posa come la vuole `animazione`: gradi su ogni osso, lo scarto solo sul bacino."""
    return {o: {'rotation': p[o], **({'position': p['pos']} if o == 'pelvis' else {})} for o in PADRI}


# ---- le misure -------------------------------------------------------------------------------------------------------------

def quando(pose, prova):
    return next((i for i, p in enumerate(pose) if prova(p)), None)


def misure(nome, pose):
    n = len(pose) - 1
    guai = []
    pieghe = {o: max(angolo(p[o]) for p in pose) for o in PADRI if o != 'pelvis'}
    oltre = [o for o, v in pieghe.items() if v > LIMITI.get(o, 90) - 0.2]
    guai += [f'{nome}: {o} gira di {pieghe[o]:.1f}°' for o in oltre]
    print(f'\n{nome}: {n / FPS:.3f} s, {n + 1} campioni; pieghe al più: ' + ', '.join(f'{o} {v:.0f}°' for o, v in pieghe.items()))
    quote = {}
    for i, p in enumerate(pose):
        m = mondo(p)
        for gruppo, cubi in GRUPPI.items():
            q, chi = basso(p, cubi, m)
            if gruppo not in quote or q < quote[gruppo][0]:
                quote[gruppo] = q, i, chi
    print('    quota più bassa, in unità (1 = 4,7 cm), e quando:')
    for gruppo, (q, i, chi) in quote.items():
        if not gruppo.startswith('vestito'):
            print(f'      {gruppo:<28}{q:6.2f}  al campione {i:2d} ({chi})')
    vestiti = sorted((q, g, i, chi) for g, (q, i, chi) in quote.items() if g.startswith('vestito'))
    print('      vestiti, i più bassi:     ' + '; '.join(f'{g[8:]} {q:.2f} al {i} ({chi})' for q, g, i, chi in vestiti[:4]))
    for gruppo, (q, i, chi) in quote.items():
        soglia = -0.5 if gruppo == 'corpo' else -TOLLERANZA - 0.05
        if q < soglia and 'armi in mano' not in gruppo and 'barba' not in gruppo and 'baffi' not in gruppo:
            guai.append(f'{nome}: {gruppo} sotto il pavimento di {-q:.2f} unità al campione {i} ({chi})')
    return guai


def istanti(nuove):
    """Gli istanti utili per il gioco: quando si tocca terra, quando si è giù, la strada di una bracciata, dove stanno le mani di chi rianima."""
    def punto(p, osso, locale):
        r, q = mondo(p)[osso]
        return piu(q, gira(r, meno(locale, PERNI[osso])))
    def quota(p, ossa):
        return min(v[1] for _, _, otto in vertici(p, [q for q in GRUPPI['corpo'] if q[0] in ossa]) for v in otto)

    cade, _ = nuove['ko_fall']
    def tocca(p):
        """L'osso che tocca terra: quello del punto più basso, del corpo o di un pezzo indossato (che può entrare di TOLLERANZA)."""
        m = mondo(p)
        return min(min((min(v[1] for v in otto), o) for o, _, otto in vertici(p, GRUPPI['corpo'], m)),
                   min((min(v[1] for v in otto) + TOLLERANZA, o) for o, _, otto in vertici(p, ADDOSSO, m)))[1]
    ginocchia = quando(cade, lambda p: tocca(p) in ('shin_l', 'shin_r'))
    mani = quando(cade, lambda p: tocca(p) in ('forearm_l', 'forearm_r', 'hand_l', 'hand_r', 'upper_arm_l', 'upper_arm_r'))
    petto = [p['pos'][1] + PERNI['pelvis'][1] for p in cade]
    print(f'\nko_fall: le ginocchia a terra al campione {ginocchia} ({ginocchia / FPS:.3f} s), mani e avambracci al {mani} ({mani / FPS:.3f} s); '
          f'il bacino da {petto[0]:.1f} a {petto[-1]:.1f} unità; dall\'ultimo campione è la posa di ko_idle')

    striscia, _ = nuove['ko_crawl']
    durata, strada = (len(striscia) - 1) / FPS, 0.0
    for lato in 'lr':
        v = [pugno(p, lato) for p in striscia]
        terra = [basso(p, MANO[lato])[0] for p in striscia]
        tira = [v[i + 1][2] - v[i][2] for i in range(len(v) - 1) if terra[i] < 0.3 and v[i + 1][2] > v[i][2]]
        strada += sum(tira)
        print(f'ko_crawl: il pugno {lato} prende terra a z {min(q[2] for q in v):.1f} e tira fino a {max(q[2] for q in v):.1f}, per {sum(tira):.1f} unità in '
              f'{len(tira)} campioni; quota da {min(q[1] for q in v):.1f} a {max(q[1] for q in v):.1f}')
    print(f'ko_crawl: un ciclo di {durata:.1f} s fa {strada:.1f} unità, {strada * 0.75 / 16:.2f} m a scala 0,75: {strada * 0.75 / 16 / durata:.2f} m/s '
          f'perché il pugno a terra non scivoli; il pugno sinistro prende terra a 0 s, il destro a {durata / 2:.1f} s')

    su, _ = nuove['ko_rise']
    mani_su = quando(su, lambda p: tocca(p) not in ('forearm_l', 'forearm_r', 'hand_l', 'hand_r', 'upper_arm_l', 'upper_arm_r'))
    ginocchia_su = next(i for i in range(mani_su, len(su)) if tocca(su[i]) in ('foot_l', 'foot_r'))
    print(f'ko_rise: mani e avambracci lasciano terra al campione {mani_su} ({mani_su / FPS:.3f} s), a quattro zampe a 0,533 s, in ginocchio col '
          f'busto su a 0,867 s, le ginocchia lasciano terra al {ginocchia_su} ({ginocchia_su / FPS:.3f} s); all\'ultimo ({(len(su) - 1) / FPS:.3f} s) è la '
          f'posa di idle; il bacino al più a {max(p["pos"][1] for p in su) + PERNI["pelvis"][1]:.1f} unità (in piedi 17)')

    chi, _ = nuove['revive']
    for i in (0, 9):
        m = pugno(chi[i], 'l')
        print(f'revive, campione {i}: i pugni a z {m[2]:.1f} e quota {m[1]:.1f} unità ({-m[2] * 0.75 / 16:.2f} m davanti al bacino, '
              f'{m[1] * 0.75 / 16:.2f} m da terra); ginocchio destro a {quota(chi[i], ("shin_r",)):.2f}, piede sinistro a {quota(chi[i], ("foot_l",)):.2f}')
    steso = nuove['ko_idle'][0][0]
    schiena = max(v[1] for _, _, otto in vertici(steso, [q for q in GRUPPI['corpo'] if q[0] == 'torso']) for v in otto)
    centro = [punto(steso, 'torso', (0.0, 23.5, 0.0))]
    print(f'ko_idle: la schiena al più a {schiena:.1f} unità da terra, il centro del busto a z {centro[0][2]:.1f} ({-centro[0][2] * 0.75 / 16:.2f} m davanti al bacino)')


def main() -> None:
    leggi_ = argparse.ArgumentParser(description='Genera ko_fall, ko_idle, ko_crawl, ko_rise e revive in base_animazioni.bbmodel.')
    leggi_.add_argument('--misure', action='store_true', help='stampa le misure e non scrive')
    scelti = leggi_.parse_args()
    nuove = tutte()
    if scelti.misure:
        guai = [g for nome, (pose, _) in nuove.items() for g in misure(nome, pose)]
        istanti(nuove)
        print('\n' + ('\n'.join(guai) if guai else 'nessun guaio'))
        raise SystemExit(bool(guai))
    modello = json.loads(FILE.read_text(encoding='utf-8'))
    animatori = {i: a['name'] for i, a in next(a for a in modello['animations'] if a['name'] == 'walk')['animators'].items()}
    dove = {a['name']: i for i, a in enumerate(modello['animations'])}
    for nome, (pose, fine) in nuove.items():
        una = animazione(nome, [per_il_file(p) for p in pose], fine, animatori)
        if nome in dove:
            modello['animations'][dove[nome]] = una
        else:
            modello['animations'].append(una)
    with FILE.open('w', encoding='utf-8', newline='') as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent='\t', sort_keys=True, ensure_ascii=False))


if __name__ == '__main__':
    main()
