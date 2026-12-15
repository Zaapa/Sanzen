"""Genera le animazioni del tiro con l'arco (SNZ-163) del corpo comune in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_arco.py            riscrive `bow_ready`, `bow_draw`, `bow_hold` e `bow_release`, e lascia il resto del file com'è
    python prova/genera_arco.py --misure   stampa le pieghe, le distanze e quanto un pezzo entra in un altro, senza scrivere

`bow_ready` porta la mano sopra la spalla, verso la faretra, e si mette di fianco col braccio dell'arco teso; `bow_draw` tende la corda fin
sotto il mento, accanto all'angolo della mascella, e il gioco la ferma al punto della carica; `bow_hold` la tiene tesa col respiro;
`bow_release` scocca e torna alla posa da cui comincia `bow_ready`. Bacino e gambe girano col busto, e i piedi restano larghi e fermi da
quando si è in posa. La posa è quella di un arciere vero (SNZ-163, seconda passata): spalle in linea col tiro, braccio dell'arco quasi
dritto all'altezza della spalla, freccia sotto il mento, gomito che tira alto e indietro.

L'arco sta come nella demo di SNZ-20 (`BowAim`), e le ossa si piegano quanto ammettono i limiti delle clip `bow_` (BendLimits,
ARCHITETTURA §7.4): il gomito e la spalla 150°, il polso 60°, il busto 30° e la testa 60°. Si danno i punti in cui va il pugno, e spalla, gomito e polso si ricavano: il
gomito è un cardine, l'avambraccio non gira su di sé, e fra i modi di metterlo si sceglie quello che si piega meno, che non entra nel
corpo e che resta vicino al campione prima. L'arco non si disegna qui: nella mano lo mette dritto il gioco, come nella demo, e
`--misure` lo controlla così. Solo libreria standard. Chi le ritocca in Blockbench non usi più questo script: la sua versione vince.
"""
from __future__ import annotations

import argparse
import itertools
import json
import math
import os

from creature import CARTELLA, FPS, ZERO, angolo, gira, gradi, inversa, matrice, meno, per, piu
from foglio_vestiti import Animazioni
from genera_classi import ARCO, BASE, PUGNO_L, SPADA, arciere, pezzi
from genera_corsa import FILE
from genera_spada import animazione

# ---- la posa del tiro, in unità del modello (avanti è −Z) ----------------------------------------------------------

BACINO = -64.0       # gradi attorno a Y: bacino e gambe di fianco, verso destra
BUSTO = -26.0        # il busto gira ancora: in tutto −90°, le spalle in linea col tiro
TESTA = 50.0         # la testa torna verso il bersaglio: resta a −40° dalla mira, e il bordo del cuoio sulla spalla dell'arco non ci entra
ABBASSA = 0.5        # di quanto scende il bacino: le ginocchia appena piegate
LARGO = 3.6          # mezza distanza fra le caviglie, lungo il fianco (a riposo 2,5)
LINEA = (7.25, 26.5)  # la freccia: sotto il mento (la testa comincia a 27,5, col bacino abbassato), fuori dalla sciarpa
IMPUGNA = 15.3       # quanto davanti sta il pugno dell'arco: il braccio quasi teso, all'altezza della spalla
TESA_DA, TESA_A = 2.0, 3.25  # dove sta la mano che tira, in z: più avanti l'avambraccio entra nella sciarpa; poi accanto alla mascella
GOMITO_R = (3.0, 26.5, 8.5)  # dove si vuole il gomito che tira: alto e indietro, in linea con la freccia
SCOSTA = 40.0        # di quanto si scosta il braccio che tira, a metà della discesa, dopo il tiro
RICCIO = 58.0        # il polso della mano che tira, piegato attorno alla corda

SPALLA, AVAMBRACCIO, POLSO, PUGNO = 3.5, 5.0, 2.5, 2.5   # dalla spalla al gomito, dal gomito al polso, dal polso al centro del pugno
PIEGA = 145.0        # quanto si piegano al più spalla e gomito: un filo sotto i 150° delle clip bow_

ARCIERE = arciere()
CUBI = [(o, {'rotation': [0, 0, 0], **c}) for o, c in pezzi(BASE)] + [(o, c) for o, c in ARCIERE.cubi if o != 'fodero']
ANIMAZIONI = Animazioni(os.path.join(CARTELLA, 'base_animazioni.bbmodel'))
PARTENZA = {**ARCIERE.posa(ANIMAZIONI, 'idle', 0),
            **{o: v for o, v in ARCIERE.posa(ANIMAZIONI, 'draw_back', 20 / 30).items() if o.endswith('_l') and not o.startswith(('thigh', 'shin', 'foot'))}}


def liscia(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def unitario(v):
    lungo = math.sqrt(sum(x * x for x in v))
    return tuple(x / lungo for x in v)


def punto(a, b):
    return sum(x * y for x, y in zip(a, b))


def croce(a, b):
    return a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]


def mondo(posa):
    return ARCIERE.mondo({**posa, 'arma_l': {'rotation': ARCO}, 'arma_r': {'rotation': SPADA}})


def pugno(posa, lato):
    r, p = mondo(posa)[f'hand_{lato}']
    return piu(p, gira(r, (0.0, -POLSO, 0.0)))


# ---- il corpo: bacino, busto, testa e piedi ---------------------------------------------------------------------------

def piedi(quanto):
    """I due piedi, da fermi (0) alla posa (1): le caviglie lungo il fianco del bacino girato, e le punte con lui."""
    giro = matrice((0, BACINO * quanto, 0))
    fuori = {}
    for lato, segno in (('l', -1), ('r', 1)):
        largo = 2.5 + (LARGO - 2.5) * quanto
        x, _, z = gira(giro, (largo * segno, 0, 0))
        fuori[lato] = (x - 2.5 * segno, 0.0, z, 0.0, BACINO * quanto)
    return fuori


def corpo(giro, busto=ZERO, testa=ZERO, passi=None, alza=(0.0, 0.0)):
    """La posa senza le braccia: `giro` da 0 a 1 verso la posa del tiro, poi i gradi in più del busto e della testa. I piedi stanno a
    `passi` (da 0 a 1, ognuno il suo) e si alzano di `alza`."""
    passi = passi or (giro, giro)
    posa = {'pelvis': {'rotation': (0.0, BACINO * giro, 0.0), 'position': (0.0, -ABBASSA * giro, 0.0)},
            'torso': {'rotation': piu((0.0, BUSTO * giro, 0.0), busto)}, 'head': {'rotation': piu((0.0, TESTA * giro, 0.0), testa)}}
    for (lato, quanto), su in zip(zip('lr', passi), alza):
        x, y, z, a, b = piedi(quanto)[lato]
        posa.update(dict(zip((f'thigh_{lato}', f'shin_{lato}', f'foot_{lato}'), ({'rotation': g} for g in ARCIERE.gamba(posa, lato, (x, y + su, z, a, b))))))
    for osso in ('upper_arm_l', 'forearm_l', 'hand_l', 'upper_arm_r', 'forearm_r', 'hand_r'):
        posa[osso] = {'rotation': ZERO}
    return posa


# ---- le braccia ---------------------------------------------------------------------------------------------------------

def braccio(spalla, rt, fine, riccio, giro):
    """Spalla e gomito perché il pugno stia in `fine` col polso piegato di `riccio`, col gomito girato di `giro` gradi attorno alla
    retta dalla spalla al pugno; `spalla` è il perno del braccio e `rt` il giro del busto, nel mondo. (gradi della spalla, piega del
    gomito, dove sta il gomito), o None se il pugno è troppo lontano o troppo vicino."""
    b = math.radians(riccio)
    lungo = math.sqrt(AVAMBRACCIO ** 2 + PUGNO ** 2 + 2 * AVAMBRACCIO * PUGNO * math.cos(b))
    scarto = math.degrees(math.atan2(PUGNO * math.sin(b), AVAMBRACCIO + PUGNO * math.cos(b)))
    via = meno(fine, spalla)
    d = math.sqrt(punto(via, via))
    if not lungo - SPALLA + 1e-3 <= d <= lungo + SPALLA - 1e-3:
        return None
    u = unitario(via)
    polo = unitario(meno((0.0, -1.0, 0.0), tuple(x * -u[1] for x in u))) if abs(u[1]) < 0.99 else (1.0, 0.0, 0.0)
    altro = croce(u, polo)
    c, s = math.cos(math.radians(giro)), math.sin(math.radians(giro))
    fuori = tuple(c * x + s * y for x, y in zip(polo, altro))
    lungo_su = (SPALLA ** 2 - lungo ** 2 + d * d) / (2 * d)
    gomito = piu(spalla, tuple(u[i] * lungo_su + fuori[i] * math.sqrt(max(0.0, SPALLA ** 2 - lungo_su ** 2)) for i in range(3)))
    a, f = unitario(meno(gomito, spalla)), unitario(meno(fine, gomito))
    tutta = math.degrees(math.acos(max(-1.0, min(1.0, punto(a, f)))))
    su = tuple(-x for x in a)
    dritto = meno(f, tuple(x * punto(f, a) for x in a))
    dietro = tuple(-x for x in unitario(dritto if punto(dritto, dritto) > 1e-9 else fuori))
    destra = croce(su, dietro)
    mondo_braccio = tuple((destra[i], su[i], dietro[i]) for i in range(3))
    return gradi(per(inversa(rt), mondo_braccio)), tutta - scarto, gomito


def con_braccio(posa, lato, spalla, piega, riccio):
    return {**posa, f'upper_arm_{lato}': {'rotation': spalla}, f'forearm_{lato}': {'rotation': (piega, 0.0, 0.0)}, f'hand_{lato}': {'rotation': (riccio, 0.0, 0.0)}}


def metti(posa, lato, fine, riccio, gomito_prima=None, verso=None):
    """Il braccio col pugno in `fine`: fra i giri del gomito ammessi, quello che entra meno nel corpo, si piega meno, sta vicino a prima e,
    se c'è, vicino a `verso`."""
    modi = []
    m = mondo(posa)
    for giro in range(-180, 180, 5):
        fatto = braccio(m[f'upper_arm_{lato}'][1], m['torso'][0], fine, riccio, giro)
        if fatto is None:
            return None
        spalla, piega, gomito = fatto
        if angolo(spalla) <= PIEGA and 0.0 <= piega <= PIEGA:
            modi.append((0.02 * angolo(spalla) + (0.6 * math.dist(gomito, gomito_prima) if gomito_prima else 0.0) + (5.0 * math.dist(gomito, verso) if verso else 0.0), spalla, piega, gomito))
    scelto = None
    for costo, spalla, piega, gomito in sorted(modi, key=lambda m: m[0])[:12]:
        una = con_braccio(posa, lato, spalla, piega, riccio)
        dentro = max([v[0] for v in entra(una, BRACCIA[lato], CORPO_ARMI, 1.0).values()] + [0.0])
        if scelto is None or costo + 30 * dentro < scelto[0]:
            scelto = (costo + 30 * dentro, una, gomito)
    return scelto and (scelto[1], scelto[2])


# ---- quanto un pezzo entra in un altro ----------------------------------------------------------------------------------

BRACCIA = {lato: (f'upper_arm_{lato}', f'forearm_{lato}', f'hand_{lato}') for lato in 'lr'}
CORPO_ARMI = ('torso', 'head', 'pelvis', 'thigh_l', 'thigh_r')
DENTRO_LA_SPALLA = ('spalla_l', 'spalla_r')    # il cubo della spalla sta già nel petto a riposo


def scatola(m, osso, c):
    r, p = m[osso]
    rc = matrice(c['rotation'])
    mezzo = [(b - a) / 2 for a, b in zip(c['from'], c['to'])]
    centro = piu(c['origin'], gira(rc, meno([(a + b) / 2 for a, b in zip(c['from'], c['to'])], c['origin'])))
    return per(r, rc), piu(p, gira(r, meno(centro, ARCIERE.perni[osso]))), mezzo


def arco_dritto(posa):
    """I cubi dell'arco come li mette il gioco: dritto nel pugno sinistro, la corda verso chi tira (BowAim)."""
    fine = pugno(posa, 'l')
    giro = ((1.0, 0.0, 0.0), (0.0, 0.0, -1.0), (0.0, 1.0, 0.0))
    for osso, c in ARCIERE.cubi:
        if osso == 'arma_l' and c['name'] != 'corda':
            rc = matrice(c['rotation'])
            mezzo = [(b - a) / 2 for a, b in zip(c['from'], c['to'])]
            centro = piu(c['origin'], gira(rc, meno([(a + b) / 2 for a, b in zip(c['from'], c['to'])], c['origin'])))
            yield c['name'], per(giro, rc), piu(fine, gira(giro, meno(centro, PUGNO_L))), mezzo


def entra(posa, chi, dove, passo=0.5, arco=False):
    """Pezzo -> (di quanto entra, in che cosa) per i cubi delle ossa `chi` nei cubi delle ossa `dove`; con `arco`, l'arco nel resto."""
    m = mondo(posa)
    scatole = [(c['name'], *scatola(m, o, c)) for o, c in CUBI if o in dove]
    scatole = [(n, inversa(r), centro, mezzo) for n, r, centro, mezzo in scatole]
    pezzi_ = [(c['name'], *scatola(m, o, c)) for o, c in CUBI if o in chi and c['name'] not in DENTRO_LA_SPALLA]
    if arco:
        pezzi_ += list(arco_dritto(posa))
    fuori = {}
    for nome, r, centro, mezzo in pezzi_:
        raggio = math.sqrt(sum(h * h for h in mezzo))
        vicine = [(altro, ri, c2, m2) for altro, ri, c2, m2 in scatole if math.dist(centro, c2) < raggio + math.sqrt(sum(h * h for h in m2))]
        if not vicine:
            continue
        n = [max(1, round(2 * h / passo)) for h in mezzo]
        for ijk in itertools.product(*(range(v + 1) for v in n)):
            q = piu(centro, gira(r, tuple(-h + 2 * h * i / k for h, i, k in zip(mezzo, ijk, n))))
            for altro, ri, c2, m2 in vicine:
                dx, dy, dz = q[0] - c2[0], q[1] - c2[1], q[2] - c2[2]
                quanto = min(m2[k] - abs(ri[k][0] * dx + ri[k][1] * dy + ri[k][2] * dz) for k in range(3))
                if quanto > fuori.get(nome, (0.0,))[0]:
                    fuori[nome] = (quanto, altro)
    return fuori


# ---- i percorsi dei pugni ---------------------------------------------------------------------------------------------

def nel_busto(posa, p):
    """Un punto del busto, dove sta nel mondo in questa posa."""
    r, q = mondo(posa)['torso']
    return piu(q, gira(r, meno(p, ARCIERE.perni['torso'])))


def curva(punti, t):
    """Fra (tempo, punto) dati, una curva che passa da tutti senza spigoli (Catmull-Rom sui tempi)."""
    tempi = [a for a, _ in punti]
    i = next((i for i in range(len(punti) - 1) if t <= tempi[i + 1]), len(punti) - 2)
    (t0, p0), (t1, p1) = punti[i], punti[i + 1]
    s = min(1.0, max(0.0, (t - t0) / (t1 - t0)))
    def pendenza(k):
        a, b = max(0, k - 1), min(len(punti) - 1, k + 1)
        return tuple((y - x) / (tempi[b] - tempi[a]) * (t1 - t0) for x, y in zip(punti[a][1], punti[b][1]))
    m0, m1 = pendenza(i), pendenza(i + 1)
    h = (2 * s ** 3 - 3 * s ** 2 + 1, s ** 3 - 2 * s ** 2 + s, -2 * s ** 3 + 3 * s ** 2, s ** 3 - s ** 2)
    return tuple(h[0] * a + h[1] * b + h[2] * c + h[3] * d for a, b, c, d in zip(p0, m0, p1, m1))


LINEA_DA = (LINEA[0], LINEA[1], TESA_DA)
LINEA_A = (LINEA[0], LINEA[1], TESA_A)
PRESA = (6.5, LINEA[1] - 1.0, -IMPUGNA)   # la freccia passa sopra il pugno, accanto all'arco
# Verso la faretra, nel busto (i punti della prima passata, col gomito a 90°): la mano non arriva alle penne, dietro la spalla; arriva al più sopra la spalla, a 5,5 unità
# dalla freccia più vicina, e di lì sfila salendo lungo la faretra.
FARETRA = (11.0, 30.5, -2.0)
SFILA = (11.9, 31.7, -2.0)
FUORI = (14.5, 22.0, 2.0)     # di lato, a braccio quasi teso, mentre sale verso la faretra


SCARTI = []   # di quanto un pugno è rimasto lontano da dove doveva andare: (unità, campione, lato)


def arriva(m, lato, dove, riccio):
    for giro in range(-180, 180, 10):
        fatto = braccio(m[f'upper_arm_{lato}'][1], m['torso'][0], dove, riccio, giro)
        if fatto is None:
            return False
        if angolo(fatto[0]) <= PIEGA - 1 and 1.0 <= fatto[1] <= PIEGA - 1:
            return True
    return False


VICINI = sorted((p for p in itertools.product(*[[k * 0.5 for k in range(-12, 13)]] * 3) if sum(v * v for v in p) <= 36), key=lambda p: sum(v * v for v in p))


def piu_vicino(posa, lato, dove, riccio):
    m = mondo(posa)
    for p in VICINI:
        q = piu(dove, p)
        if arriva(m, lato, q, riccio):
            return math.sqrt(sum(v * v for v in p)), q
    raise ValueError(f'il pugno {lato} non arriva entro 6 unità da {dove}')


def film(campioni, corpo_a, pugni, ricci, ciclo=False, verso=None):
    """Una posa per campione. `pugni[lato](t, posa, pose)` dice dove va il pugno, o dà i gradi di spalla, gomito e mano (un dizionario per
    osso); `pose` sono quelle dei campioni prima. `ricci[lato](t)` è il polso; `verso(t)`, se c'è, dove si vuole il gomito che tira."""
    pose, gomiti = [], {'l': None, 'r': None}
    for i in range(campioni + 1):
        t = i / campioni
        posa = corpo_a(t)
        for lato in 'lr':
            dove = pugni[lato](t, posa, pose)
            if isinstance(dove, dict):
                posa = {**posa, **{osso: {'rotation': g} for osso, g in dove.items()}}
                gomiti[lato] = None
                continue
            vuole = verso(t) if verso and lato == 'r' else None
            fatto, scarto = metti(posa, lato, dove, ricci[lato](t), gomiti[lato], vuole), 0.0
            if fatto is None:     # dove il braccio non ci arriva senza piegarsi troppo, il pugno va nel punto più vicino a cui arriva
                scarto, vicino = piu_vicino(posa, lato, dove, ricci[lato](t))
                fatto = metti(posa, lato, vicino, ricci[lato](t), gomiti[lato], vuole)
            if fatto is None:
                raise ValueError(f'campione {i}: il pugno {lato} non arriva vicino a {tuple(round(v, 2) for v in dove)}')
            SCARTI.append((scarto, i, lato))
            posa, gomiti[lato] = fatto
        pose.append(posa)
    if ciclo:
        pose[-1] = pose[0]
    return pose


def verso(da, a, t):
    """I gradi di un braccio, da una posa a un'altra, per la via più corta."""
    return {osso: gradi(miscela(matrice(da[osso]['rotation']), matrice(a[osso]['rotation']), t)) for osso in da}


def braccio_di(posa, lato):
    return {osso: posa[osso] for osso in BRACCIA[lato]}


def miscela(a, b, t):
    """Da una rotazione a un'altra, per la via più corta."""
    d = per(inversa(a), b)
    giro = math.radians(angolo(gradi(d)))
    if giro < 1e-6:
        return a
    x, y, z = unitario((d[2][1] - d[1][2], d[0][2] - d[2][0], d[1][0] - d[0][1]))
    s, c = math.sin(giro * t), math.cos(giro * t)
    u = 1 - c
    return per(a, ((c + x * x * u, x * y * u - z * s, x * z * u + y * s), (y * x * u + z * s, c + y * y * u, y * z * u - x * s), (z * x * u - y * s, z * y * u + x * s, c + z * z * u)))


# ---- le quattro animazioni -------------------------------------------------------------------------------------------

def passi(t, primo, secondo, durata, alto=(1.3, 0.3)):
    """Quanto ognuno dei due piedi è andato verso la posa, e quanto è alzato: il primo fa il passo, il secondo gira sul posto."""
    fatti = tuple(liscia((t - inizio) / durata) for inizio in (primo, secondo))
    su = tuple(a * math.sin(math.pi * min(1.0, max(0.0, (t - inizio) / durata))) for a, inizio in zip(alto, (primo, secondo)))
    return fatti, su


TIRO_L = braccio_di(metti(corpo(1.0), 'l', PRESA, 0.0)[0], 'l')     # il braccio dell'arco, teso verso la presa
TESO_L = {o: v['rotation'] for o, v in TIRO_L.items()}               # tendendo e tenendo non si piega più: va col busto
PRESA_TESA = pugno({**corpo(1.0, (0.0, -1.0, 0.0)), **TIRO_L}, 'l')  # dove sta il pugno dell'arco, col busto girato di un grado in più


def pronti():
    """`bow_ready`, 0,8 s: la mano destra sale sopra la spalla, verso la faretra, e sfila la freccia mentre ci si gira; l'arco sale
    davanti; la freccia arriva alla guancia. Il piede sinistro fa il passo, il destro gira sul posto."""
    n = 24
    parte_r = pugno(PARTENZA, 'r')

    def il_corpo(t):
        fatti, su = passi(t, 0.08, 0.2, 0.45)
        return corpo(liscia(t / 0.62), passi=fatti, alza=su)

    def destro(t, posa, pose):
        if t <= 0.45:
            return curva([(0.0, parte_r), (0.16, nel_busto(posa, FUORI)), (0.32, nel_busto(posa, FARETRA)), (0.45, nel_busto(posa, SFILA))], t)
        dopo = corpo(liscia(0.45 / 0.62))
        return curva([(0.32, nel_busto(dopo, FARETRA)), (0.45, nel_busto(dopo, SFILA)), (0.68, piu(LINEA_DA, (1.0, 1.5, 1.5))), (1.0, LINEA_DA)], t)

    def sinistro(t, posa, pose):
        return verso(braccio_di(PARTENZA, 'l'), TIRO_L, liscia((t - 0.05) / 0.75))

    ricci = {'l': lambda t: 0.0, 'r': lambda t: 50.0 * liscia((t - 0.08) / 0.22) + (RICCIO - 50.0) * liscia((t - 0.5) / 0.4)}
    pose = film(n, il_corpo, {'l': sinistro, 'r': destro}, ricci, verso=lambda t: GOMITO_R if t > 0.6 else None)
    for k in range(1, 4):     # il braccio destro parte dalla posa di partenza
        pose[k] = {**pose[k], **{o: {'rotation': g} for o, g in verso(braccio_di(PARTENZA, 'r'), braccio_di(pose[k], 'r'), liscia(k / 4)).items()}}
    pose[0] = {**pose[0], **braccio_di(PARTENZA, 'r')}
    return pose, 'hold'


def tendi():
    """`bow_draw`, 0,8 s: la corda dalla guancia a dietro l'orecchio, a passo costante: il gioco la ferma al punto della carica."""
    n = 24
    return film(n, lambda t: corpo(1.0, (0.0, -1.0 * t, 0.0)), {'l': lambda t, p, q: TESO_L, 'r': lambda t, p, q: piu(LINEA_DA, (0.0, 0.0, (TESA_A - TESA_DA) * t))},
                {'l': lambda t: 0.0, 'r': lambda t: RICCIO}, verso=lambda t: GOMITO_R), 'hold'


def tieni():
    """`bow_hold`, 2,4 s in ciclo: tesa, col respiro: il busto sale e scende di un grado, la mano che tira trema appena."""
    n = 72

    def il_corpo(t):
        return corpo(1.0, (0.9 * math.sin(2 * math.pi * t), -1.0, 0.0), (-0.6 * math.sin(2 * math.pi * t), 0.0, 0.0))

    def destro(t, posa, pose):
        return piu(LINEA_A, (0.0, 0.1 * math.sin(4 * math.pi * t), 0.12 * math.sin(2 * math.pi * t + 1.0)))

    return film(n, il_corpo, {'l': lambda t, p, q: TESO_L, 'r': destro}, {'l': lambda t: 0.0, 'r': lambda t: RICCIO}, ciclo=True, verso=lambda t: GOMITO_R), 'loop'


def scocca():
    """`bow_release`, 0,7 s: la mano che tira scatta indietro e si apre, l'arco spinge avanti e cala; poi si torna alla posa da cui
    comincia `bow_ready`, coi piedi di nuovo sotto le anche."""
    n = 21
    lascia = 6     # fino a qui i pugni seguono un percorso; poi le braccia tornano alla partenza

    def il_corpo(t):
        fatti, su = passi(t, 0.3, 0.4, 0.45, (0.3, 1.1))
        giro = 1.0 - liscia((t - 0.3) / 0.6)
        return corpo(giro, (0.0, -1.0 * giro, 0.0), passi=(1.0 - fatti[1], 1.0 - fatti[0]), alza=(su[1], su[0]))

    def destro(t, posa, pose):
        if len(pose) > lascia:     # tornando giù il gomito si scosta dal petto, che intanto gira verso di lui
            s = liscia((t - lascia / n) / 0.62)
            giu = verso(braccio_di(pose[lascia], 'r'), braccio_di(PARTENZA, 'r'), s)
            return {**giu, 'upper_arm_r': gradi(per(matrice(giu['upper_arm_r']), matrice((0.0, 0.0, SCOSTA * math.sin(math.pi * s)))))}
        return curva([(0.0, LINEA_A), (0.1, piu(LINEA_A, (1.6, 0.3, 1.2))), (lascia / n, piu(LINEA_A, (1.6, -1.0, 0.6)))], t)

    def sinistro(t, posa, pose):
        if len(pose) > lascia:
            return verso(braccio_di(pose[lascia], 'l'), braccio_di(PARTENZA, 'l'), liscia((t - lascia / n) / 0.62))
        return curva([(0.0, PRESA_TESA), (0.1, piu(PRESA_TESA, (0.0, -0.5, -0.5))), (lascia / n, piu(PRESA_TESA, (-0.5, -2.0, 0.0)))], t)

    ricci = {'l': lambda t: 0.0, 'r': lambda t: RICCIO * (1.0 - 0.6 * liscia(t / 0.12))}
    return film(n, il_corpo, {'l': sinistro, 'r': destro}, ricci, verso=lambda t: GOMITO_R), 'hold'


NOMI = (('bow_ready', pronti), ('bow_draw', tendi), ('bow_hold', tieni), ('bow_release', scocca))


# ---- le misure --------------------------------------------------------------------------------------------------------

LIMITI = {'torso': 30, 'head': 60, 'hand_l': 60, 'hand_r': 60}   # le clip bow_: braccia e avambracci 150°


def misure(nome, pose):
    pieghe = {o: max(angolo(p[o]['rotation']) for p in pose) for o in ('torso', 'head', 'upper_arm_l', 'forearm_l', 'hand_l', 'upper_arm_r', 'forearm_r', 'hand_r', 'thigh_l', 'shin_l', 'foot_l', 'thigh_r', 'shin_r', 'foot_r')}
    oltre = [o for o, v in pieghe.items() if v > LIMITI.get(o, 150 if o.startswith(('upper_arm', 'forearm')) else 90)]
    print(f'{nome}: {(len(pose) - 1) / FPS:.2f} s, pieghe ' + ', '.join(f'{o} {v:.0f}°' for o, v in pieghe.items()) + (f'  OLTRE: {oltre}' if oltre else ''))
    peggio = {}
    for i, posa in enumerate(pose):
        for che, chi, dove, arco in (('avambracci e mani nel corpo', ('forearm_l', 'hand_l', 'forearm_r', 'hand_r'), (*CORPO_ARMI, 'shin_l', 'shin_r'), False),
                                     ('braccia nel corpo', ('upper_arm_l', 'upper_arm_r'), ('head', 'pelvis', 'thigh_l', 'thigh_r'), False),
                                     ('braccia nel busto', ('upper_arm_l', 'upper_arm_r'), ('torso',), False),
                                     ('una mano nell\'altro braccio', BRACCIA['r'], BRACCIA['l'], False),
                                     ('l\'arco nel corpo e nel braccio che tira', (), (*CORPO_ARMI, *BRACCIA['r']), nome != 'bow_ready' or i == len(pose) - 1)):
            if not chi and not arco:
                continue
            for pezzo, (quanto, altro) in entra(posa, chi, dove, 0.5, arco).items():
                if quanto > peggio.get(che, (0.0,))[0]:
                    peggio[che] = (quanto, pezzo, altro, i)
    for che in ('avambracci e mani nel corpo', 'braccia nel corpo', 'braccia nel busto', 'una mano nell\'altro braccio', 'l\'arco nel corpo e nel braccio che tira'):
        q = peggio.get(che)
        print(f'    {che}: ' + (f'{q[0]:.2f} unità, {q[1]} in {q[2]} al campione {q[3]}' if q else 'mai'))
    suole = [min(centro[1] - sum(abs(r[1][k]) * mezzo[k] for k in range(3)) for o, c in CUBI if o.startswith('foot') for r, centro, mezzo in [scatola(mondo(p), o, c)]) for p in pose]
    print(f'    suole da {min(suole):.2f} a {max(suole):.2f}; pugno destro a ' + ', '.join(f'{i}: ' + ' '.join(f'{v:.1f}' for v in pugno(pose[i], 'r')) for i in (0, len(pose) // 2, len(pose) - 1)))
    return oltre


def main() -> None:
    leggi = argparse.ArgumentParser(description="Genera bow_ready, bow_draw, bow_hold e bow_release in base_animazioni.bbmodel.")
    leggi.add_argument('--misure', action='store_true', help='stampa le misure e non scrive')
    scelti = leggi.parse_args()
    nuove = {nome: fai() for nome, fai in NOMI}
    if scelti.misure:
        for nome, (pose, _) in nuove.items():
            misure(nome, pose)
        return
    modello = json.loads(FILE.read_text(encoding='utf-8'))
    animatori = {i: a['name'] for i, a in next(a for a in modello['animations'] if a['name'] == 'walk')['animators'].items()}
    dove = {a['name']: i for i, a in enumerate(modello['animations'])}
    for nome, (pose, ciclo) in nuove.items():
        una = animazione(nome, pose, ciclo, animatori)
        if nome in dove:
            modello['animations'][dove[nome]] = una
        else:
            modello['animations'].append(una)
    with FILE.open('w', encoding='utf-8', newline='') as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent='\t', sort_keys=True, ensure_ascii=False))


if __name__ == '__main__':
    main()
