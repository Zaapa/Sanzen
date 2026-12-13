"""Disegna il manichino d'allenamento (SNZ-133): amb_manichino_allenamento, modello e animazioni, in gioco/asset/modelli.

Un ceppo fermo (`base`), il palo con la paglia che ci oscilla sopra (`sway`, col perno dove il palo esce dal ceppo) e la
testa di sacco che segue in ritardo (`dummy_head`). Guarda −Z. `hit_front`, `hit_back`, `hit_left` e `hit_right` dicono da
che parte arriva il colpo: la sinistra è quella del manichino, −X. Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_manichino.py            scrive il .bbmodel e il PNG
    python prova/genera_manichino.py --misure   controlla e stampa ingombri, distanze e angoli, senza scrivere

Solo libreria standard. Chi lo ritocca in Blockbench non usi più questo script: la sua versione vince.
"""
import argparse
import json
import math
import os
import random
import uuid

from genera_ambienti import CARTELLA, T, Toppa
from genera_arredi import Arredo, ferro, legno, stoffa
from genera_edifici import LEGNO

NOME = 'amb_manichino_allenamento'
FPS = 30

# Osso -> padre e perno, in unità.
OSSA = {'base': (None, (0, 0, 0)), 'sway': ('base', (0, 5, 0)), 'dummy_head': ('sway', (0, 20.5, 0))}

PAGLIA, CORDA, SACCO, ROSSO, CREMA = T['foglie ocra'], T['terra'], T['tela'][1:] + T['lino'][:1], T['tenda rossa'], T['lino']


# ---- toppe ----------------------------------------------------------------------------------------------------

def paglia(w, h, seme):
    """Steli in piedi, larghi un texel: qualcuno chiaro, pochi in ombra."""
    r = random.Random(seme)
    t = Toppa(w, h, PAGLIA[3])
    for x in range(w):
        y = -r.randint(0, 5)
        while y < h:
            alto = r.randint(3, 8)
            t.rett(x, y, 1, alto, PAGLIA[r.choice((1, 2, 2, 3, 3, 3, 4, 4, 5))])
            y += alto
    return t


def teste(seme):
    """La paglia vista dalla punta degli steli."""
    r = random.Random(seme)
    t = Toppa(16, 16, PAGLIA[2])
    for y in range(16):
        for x in range(16):
            t.punto(x, y, PAGLIA[r.choice((1, 2, 2, 3, 4))])
    return t


def corda():
    t = Toppa(16, 16, CORDA[2])
    for y in range(16):
        for x in range(16):
            t.punto(x, y, CORDA[(1, 3, 3, 2)[(x + y) % 4]])
    return t


def anelli():
    """La cima del ceppo: gli anelli del legno."""
    t = Toppa(16, 16, LEGNO[0])
    for i, tono in enumerate((3, 2, 4, 2, 3)):
        t.rett(i, i, 8 - 2 * i, 8 - 2 * i, LEGNO[tono])
    return t


# Le righe del bersaglio: larghezza e altezza, dall'alto. Insieme fanno un tondo di 8 unità.
RIGHE = ((4, 1), (6, 1), (8, 4), (6, 1), (4, 1))


def bersaglio():
    """Il tondo dipinto, in alto a sinistra: oro, rosso, crema, rosso; e una sciabolata che scopre il legno."""
    t = Toppa(16, 16, ROSSO[0])
    for y in range(8):
        for x in range(8):
            d = math.hypot(x - 3.5, y - 3.5)
            t.punto(x, y, T['oro'][1] if d < 1 else ROSSO[2] if d < 2.2 else CREMA[2] if d < 3.2 else ROSSO[1])
    for x, y in ((5, 1), (6, 2), (4, 6), (1, 4)):
        t.punto(x, y, LEGNO[1])
    return t


def faccia_sacco(seme, cucitura=(), toppa=None, strappo=()):
    """Un lato della testa, 8 × 6 in alto a sinistra di 16 × 16. `cucitura` e `strappo`: texel; `toppa`: x, y, w, h e toni."""
    t = stoffa(16, 16, SACCO, seme)
    if toppa:
        x, y, w, h, toni = toppa
        t.rett(x, y, w, h, toni[1])
        t.rett(x, y, w, 1, toni[2])
        for i in range(0, w, 2):
            t.punto(x + i, y + h - 1, CREMA[2])
    for x, y in cucitura:
        t.punto(x, y, CORDA[0])
    for x, y in strappo:
        t.punto(x, y, PAGLIA[0])
    return t


# ---- il modello -----------------------------------------------------------------------------------------------

class Manichino(Arredo):
    """Un arredo coi cubi divisi fra più ossa."""

    def __init__(self, toppe):
        super().__init__(NOME, toppe)
        self.osso, self.di = None, {}

    def cubo(self, nome, *resto, **altro):
        super().cubo(nome, *resto, **altro)
        self.di[nome] = self.osso

    def gruppi(self):
        comuni = {'autouv': 0, 'color': 0, 'export': True, 'locked': False, 'rotation': [0, 0, 0], 'visibility': True}
        return [{**comuni, 'name': osso, 'origin': list(perno), 'uuid': self.uuid('osso/' + osso)} for osso, (_, perno) in OSSA.items()]

    def ramo(self, osso):
        figli = [c['uuid'] for c in self.cubi if self.di[c['name']] == osso] + [self.ramo(o) for o, (padre, _) in OSSA.items() if padre == osso]
        return {'children': figli, 'uuid': self.uuid('osso/' + osso)}

    def scrivi(self, cartella=CARTELLA):
        super().scrivi(cartella)
        percorso = os.path.join(cartella, NOME + '.bbmodel')
        with open(percorso, encoding='utf-8') as f:
            modello = json.load(f)
        modello.update(groups=self.gruppi(), outliner=[self.ramo('base')], animations=[self.animazione(*a) for a in ANIMAZIONI])
        with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
            f.write(json.dumps(modello, ensure_ascii=False, indent='\t', sort_keys=True))

    def animazione(self, nome, campioni, ogni, ciclo, posa):
        animatori = {}
        for osso in ('sway', 'dummy_head'):
            chiavi = []
            for i in range(0, campioni + 1, ogni):
                x, y, z = (round(v, 3) + 0.0 for v in posa(i / campioni)[osso])
                chiavi.append({'channel': 'rotation', 'color': -1, 'data_points': [{'x': x, 'y': y, 'z': z}], 'interpolation': 'linear',
                               'time': round(i / FPS, 4), 'uuid': self.uuid(f'{nome}/{osso}/{i}')})
            animatori[self.uuid('osso/' + osso)] = {'keyframes': chiavi, 'name': osso, 'type': 'bone'}
        return {'anim_time_update': '', 'animators': animatori, 'blend_weight': '', 'length': round(campioni / FPS, 4), 'loop': ciclo, 'loop_delay': '',
                'name': nome, 'override': False, 'snapping': FPS, 'start_delay': '', 'uuid': self.uuid(nome)}


def manichino():
    m = Manichino({
        'paglia': paglia(32, 32, 1701), 'teste': teste(1702), 'corda': corda(), 'legno': legno(32, 32, 1703), 'scuro': legno(32, 16, 1704, T['corteccia']),
        'anelli': anelli(), 'ferro': ferro(16, 16, 1705), 'bersaglio': bersaglio(), 'sacco': stoffa(16, 16, SACCO, 1706), 'telo': stoffa(16, 16, T['coperta'][1:], 1707),
        # Cuciture storte e di lato: niente che si possa prendere per occhi o bocca.
        'davanti': faccia_sacco(1708, cucitura=((6, 0), (6, 2), (7, 3), (6, 4))),
        'dietro': faccia_sacco(1709, toppa=(1, 1, 4, 4, T['coperta'])),
        'fianco': faccia_sacco(1710, strappo=((2, 2), (3, 2), (4, 3), (5, 3)))})

    m.osso = 'base'
    m.sc('trave_1', -8, 0, -1.5, 16, 3, 3, 'scuro')
    m.sc('trave_2', -1.5, 0, -8, 3, 2, 16, 'scuro')
    m.sc('ceppo', -4, 0, -4, 8, 4, 8, {'lati': 'legno', 'up': ('anelli', 0, 0), 'down': 'legno'})
    m.sc('cerchio_ceppo', -4.5, 2.5, -4.5, 9, 1, 9, 'ferro')
    m.senza_fondo()
    m.sc('collare', -2.5, 4, -2.5, 5, 2, 5, 'corda')
    for i, (x, z, gx, gz) in enumerate(((-7, 0, 0, 8), (7, 0, 0, -8), (0, -7, -8, 0), (0, 7, 8, 0))):
        m.sc(f'picchetto_{i + 1}', x - 0.5, 0.5, z - 0.5, 1, 4, 1, 'ferro', (gx, 0, gz))

    m.osso = 'sway'
    m.sc('palo', -1.5, 3, -1.5, 3, 16, 3, 'legno')
    fasci = {'lati': 'paglia', 'up': 'teste', 'down': 'teste'}
    m.sc('paglia_bassa', -5, 9, -4, 10, 6, 8, fasci)
    m.sc('paglia_alta', -4.5, 13.5, -3.5, 9, 7, 7, fasci)
    # Le punte che escono sotto, aperte in fuori e lunghe ognuna a modo suo.
    for lato, (nx, nz, meta, fuori) in enumerate(((0, -1, 5, 3), (0, 1, 5, 3), (-1, 0, 4, 4), (1, 0, 4, 4))):
        for i, (largo, alto, gradi) in enumerate(((3, 3, 14), (3, 2, 20), (2, 3, 10))):
            lungo = (-meta + 0.5, -meta + 3.5, meta - 2.5)[i] * (1 if lato % 2 else -1) - (0 if lato % 2 else largo)
            y = 10 - alto
            if nz:
                m.sc(f'punta_{lato + 1}_{i + 1}', lungo, y, nz * fuori - 0.5, largo, alto, 1, fasci, (-nz * gradi, 0, 0), [lungo, 10, nz * fuori])
            else:
                m.sc(f'punta_{lato + 1}_{i + 1}', nx * fuori - 0.5, y, lungo, 1, alto, largo, fasci, (0, 0, nx * gradi), [nx * fuori, 10, lungo])
    m.sc('corda_bassa', -5.5, 10, -4.5, 11, 1, 9, 'corda')
    m.sc('corda_media', -5.5, 14.5, -4.5, 11, 1, 9, 'corda')
    m.sc('corda_alta', -5, 19, -4, 10, 1, 8, 'corda')
    # Dietro la corda è incrociata, con un nodo e i due capi: di spalle si riconosce da questo.
    m.sc('croce_1', -0.5, 9, 3, 1, 12, 2, 'corda', (0, 0, 38))
    m.sc('croce_2', -0.5, 9, 3.5, 1, 12, 2, 'corda', (0, 0, -38))
    m.sc('nodo', -1, 14, 4, 2, 2, 2, 'corda')
    m.sc('capo_1', -1.5, 11, 4.5, 1, 4, 1, 'corda', (0, 0, -14))
    m.sc('capo_2', 0.5, 12, 4.5, 1, 3, 1, 'corda', (0, 0, 18))
    # Il braccio di legno, un po' storto, legato al palo e coi capi consumati.
    storto, perno = (0, 0, -4), [0, 17.5, 0]
    m.sc('traversa', -10, 16.5, -1, 20, 2, 2, 'legno', storto, perno)
    for i, x in enumerate((-7, 5)):
        m.sc(f'legatura_{i + 1}', x, 16, -1.5, 2, 3, 3, 'corda', storto, perno)
    m.sc('capo_3', -6.5, 13, 0.5, 1, 4, 1, 'corda', (0, 0, 6))
    y, v = 18.5, 0
    for i, (largo, alto) in enumerate(RIGHE):
        tondo = {'lati': 'legno', 'up': 'legno', 'down': 'legno', 'north': ('bersaglio', 4 - largo // 2, v)}
        y, v = y - alto, v + alto
        m.sc(f'bersaglio_{i + 1}', -largo / 2, y, -5.5, largo, alto, 2, tondo)
    # Un telo cucito su un fianco, e la paglia che scappa da un taglio sull'altro.
    m.sc('rattoppo', 4.5, 11, -2, 1, 3, 4, 'telo')
    for i, (y, z, g) in enumerate(((12, -2, 35), (11.5, 0, 20), (12.5, 1.5, 48))):
        m.sc(f'ciuffo_{i + 1}', -6.5, y, z, 3, 1, 1, 'paglia', (0, 0, g))
    for i, (x, z, gx, gz) in enumerate(((-3.5, -2.5, -12, 18), (2.5, 1.5, 15, -20), (2, -3, -18, -8))):
        m.sc(f'spalla_{i + 1}', x, 19.5, z, 2, 2, 2, fasci, (gx, 0, gz))

    m.osso = 'dummy_head'
    m.sc('collo', -2, 19.5, -2, 4, 2, 4, 'corda')
    m.sc('sacco', -4, 20.5, -3.5, 8, 6, 7, {'north': ('davanti', 0, 0), 'south': ('dietro', 0, 0), 'west': ('fianco', 0, 0), 'east': 'sacco', 'up': 'sacco', 'down': 'sacco'})
    m.sc('sacco_cima', -3, 26, -2.5, 6, 1, 5, 'sacco')
    m.sc('laccio', -1.5, 27, -1.5, 3, 1, 3, 'corda')
    m.sc('bocca_sacco', -2, 27.5, -2, 4, 2, 4, {'lati': 'sacco', 'up': 'teste', 'down': 'sacco'}, (0, 22, 0))
    m.sc('ciuffo_testa', -5, 23, -1.5, 2, 1, 2, 'paglia', (0, 0, 30))
    return m


# ---- le animazioni --------------------------------------------------------------------------------------------

COLPO = 16          # campioni: 0,533 s
PIEGA = 13.0        # gradi, il primo colpo d'onda
PERIODO = 0.4       # secondi
SMORZA = 4.5        # al secondo
RITARDO = 0.04      # secondi: la testa arriva dopo
FRUSTA = 1.25       # e va un poco più in là


def dolce(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def onda(s):
    """Da ferma, spinta e lasciata andare: un seno che si smorza, 1 al primo massimo."""
    def nuda(x):
        return math.exp(-SMORZA * x) * math.sin(math.tau * x / PERIODO) if x > 0 else 0.0
    cima = math.atan(math.tau / PERIODO / SMORZA) * PERIODO / math.tau
    return nuda(s) / nuda(cima)


def colpo(dx, dz):
    """La posa di un colpo che spinge verso (dx, dz): la cima ci va, torna, e alla fine è ferma dov'era."""
    def posa(t):
        s = t * COLPO / FPS
        spegne = 1 - dolce((t - 0.6) / 0.4)
        palo, testa = PIEGA * onda(s) * spegne, PIEGA * FRUSTA * onda(s - RITARDO) * spegne
        # +X porta la cima verso +Z, +Z la porta verso −X. Un filo di giro: il colpo non è mai in mezzo.
        return {'sway': (dz * palo, 0.3 * palo, -dx * palo), 'dummy_head': (dz * (testa - palo), 0.4 * (testa - palo), -dx * (testa - palo))}
    return posa


def fermo(t):
    """Appena un respiro di vento. Seni interi sul ciclo: la fine è l'inizio."""
    a = math.tau * t
    return {'sway': (0.5 * math.sin(a), 0, 0.35 * math.sin(2 * a)), 'dummy_head': (0.8 * math.sin(a - 0.7) + 0.8 * math.sin(0.7), 0, 0.5 * math.sin(2 * a))}


# Nome, quanti campioni, ogni quanti una chiave, come finisce, la posa. Il nome dice da dove arriva il colpo.
ANIMAZIONI = (('idle', 120, 6, 'loop', fermo), ('hit_front', COLPO, 1, 'once', colpo(0, 1)), ('hit_back', COLPO, 1, 'once', colpo(0, -1)),
              ('hit_left', COLPO, 1, 'once', colpo(1, 0)), ('hit_right', COLPO, 1, 'once', colpo(-1, 0)))


# ---- le misure ------------------------------------------------------------------------------------------------

def gira(p, gradi, perno):
    """Rz·Ry·Rx attorno al perno, come l'importatore."""
    x, y, z = (a - b for a, b in zip(p, perno))
    a, b, c = (math.radians(g) for g in gradi)
    y, z = y * math.cos(a) - z * math.sin(a), y * math.sin(a) + z * math.cos(a)
    x, z = x * math.cos(b) + z * math.sin(b), -x * math.sin(b) + z * math.cos(b)
    x, y = x * math.cos(c) - y * math.sin(c), x * math.sin(c) + y * math.cos(c)
    return tuple(v + w for v, w in zip((x, y, z), perno))


def vertici(m, posa):
    """Cubo -> i vertici nella posa."""
    fuori = {}
    for c in m.cubi:
        punti = [gira((x, y, z), c['rotation'], c['origin']) for x in (c['from'][0], c['to'][0]) for y in (c['from'][1], c['to'][1]) for z in (c['from'][2], c['to'][2])]
        osso = m.di[c['name']]
        while osso:
            punti = [gira(p, posa.get(osso, (0, 0, 0)), OSSA[osso][1]) for p in punti]
            osso = OSSA[osso][0]
        fuori[c['name']] = punti
    return fuori


def misure(m):
    riposo = vertici(m, {})
    tutti = [p for q in riposo.values() for p in q]
    print('riposo, unità:', *(f'{asse} {min(p[i] for p in tutti):.2f}…{max(p[i] for p in tutti):.2f}' for i, asse in enumerate('xyz')), f'; alto {max(p[1] for p in tutti) / 16:.2f} m')
    largo = lambda quali: max(math.hypot(p[0], p[2]) for n, q in riposo.items() if quali(n) for p in q) / 16
    print(f"raggio: base {largo(lambda n: m.di[n] == 'base'):.2f} m, paglia {largo(lambda n: n.startswith(('paglia', 'punta', 'corda'))):.2f} m, traversa {largo(lambda n: n == 'traversa'):.2f} m")
    for nome, campioni, _, _, posa in ANIMAZIONI:
        pose = [posa(i / campioni) for i in range(campioni + 1)]
        estremi = max(abs(v) for p in (pose[0], pose[-1]) for o in p.values() for v in o)
        assert estremi < 1e-9, f'{nome}: la prima o l’ultima chiave non è a riposo ({estremi})'
        giu, collare, cima = 99, 0, 0
        for p in pose:
            qui = vertici(m, p)
            giu = min(giu, *(v[1] for n, q in qui.items() if m.di[n] != 'base' and n != 'palo' for v in q))
            # Quanto il palo si scosta dal suo posto al filo di sopra del collare (il perno è un'unità più giù).
            collare = max(collare, *(abs(v) for x in (-1.5, 1.5) for z in (-1.5, 1.5) for v in gira((x, 6, z), p['sway'], OSSA['sway'][1])[::2]))
            cima = max(cima, *(math.dist(a, b) for a, b in zip(qui['laccio'], riposo['laccio'])))
        assert giu > 4, f'{nome}: la paglia tocca il ceppo ({giu:.2f})'
        assert collare < 2.5, f'{nome}: il palo buca il collare ({collare:.2f})'
        print(f"{nome}: {campioni / FPS:.3f} s, palo al più {max(math.hypot(p['sway'][0], p['sway'][2]) for p in pose):.1f}°, testa {max(math.hypot(p['dummy_head'][0], p['dummy_head'][2]) for p in pose):.1f}°, "
              f'cima spostata di {cima / 16:.2f} m, punto più basso della paglia {giu:.2f} (ceppo 4), palo nel collare {collare:.2f} su 2,5')
        if nome == 'hit_front':
            print('   gradi, campione per campione:', *(f"{p['sway'][0]:.1f}/{p['dummy_head'][0]:.1f}" for p in pose))


if __name__ == '__main__':
    leggi = argparse.ArgumentParser(description='Disegna il manichino d’allenamento.')
    leggi.add_argument('--misure', action='store_true', help='controlla e stampa le misure, e non scrive')
    modello = manichino()
    if leggi.parse_args().misure:
        misure(modello)
    else:
        modello.scrivi()
    print(NOME, 12 * len(modello.cubi), 'triangoli, texture', modello.largo, '×', modello.alto)
