"""Disegna i pezzi della sala del trono del Re dei Lumi (SNZ-354, per la sala di SNZ-353): il trono di cera, la grata
dell'arco dell'arena in due stati (chiusa e aperta) e le colate di cera che pendono dal soffitto, in tre misure.

Gli attrezzi, i colori e il modo di stare nei luoghi sono quelli dei pezzi del tema Cera (prova/genera_temi_dungeon.py):
colori «tema cera, …», le fiamme nella texture `_emissivo` coi toni «dungeon, fiamma», il ferro della grata coi toni
«ferro» dei pezzi comuni. Nessun colore nuovo in tavolozza.

- `amb_trono_cera`: l'origine sulla linea della roccia dietro, il davanti a −Z (come la sedia, si posa girato di 180°
  contro la parete nord). Pianta 2 × 1,9 m con la pozza, alto 3,5 m alla fiamma in cima. Ferma fino a 1 m.
- `amb_cancello_arena` / `amb_cancello_arena_aperto`: nello stesso posto e con gli stessi gradi di `grotta_arco_arena`.
  Chiusa sbarra il vano di 2 × 3 m (ferma); aperta resta sollevata nella roccia e se ne vedono solo le punte sotto
  l'architrave, a 2,75 m da terra (non ferma).
- `amb_cera_stalattiti_corte` · `amb_cera_stalattiti` · `amb_cera_stalattiti_lunghe`: l'origine sul fondo della lastra del
  soffitto (y = 0 del pezzo è il soffitto: nella sala di 10 m si posano a y 10), la cera sale di mezzo metro nella lastra.
  Pendono fino a 1,4 m, 2,9 m e 4,9 m sotto il soffitto. Non fermano.

Dopo: strumenti/verifica_modelli --correggi.

    python prova/genera_trono_cera.py
"""
import json
import os
import random

from genera_ambienti import T, Toppa, piastrelle
from genera_conca import GIOCO, NIENTE
from genera_temi_dungeon import Tema, candela_grande, colata, fiammella, macchia, scosta, tappeto

LATI_CERA = {'lati': 'cera', 'up': 'sopra', 'down': 'sopra'}


def toppe_cera(seme, alta=64):
    return {'cera': colata(48, alta, seme), 'sopra': colata(48, 48, seme + 1), 'stoppino': Toppa(16, 16, T['stoppino'][0])}


def colature(m, nome, r, x0, x1, y, z, lunghe, passo=(2, 4), largo=2):
    """Lingue di cera che scendono da un bordo a quota `y`, davanti al piano `z` (verso −Z), fra x0 e x1."""
    x, n = x0, 0
    while x + largo <= x1:
        lungo = r.choice(lunghe)
        if lungo:
            n += 1
            m.cubo(f'{nome}_{n}', (x, y - lungo, z - 1), (x + largo, y + 1, z), LATI_CERA)
            m.cubo(f'{nome}_goccia_{n}', (x - 0.5, y - lungo - 2, z - 2), (x + largo + 0.5, y - lungo, z), LATI_CERA)
        x += largo + r.choice(passo)


# ---- Il trono -------------------------------------------------------------------------------------------------

def trono_cera():
    """Il trono del Re dei Lumi, tutto di cera: la pedana a strati nella pozza, il sedile largo coi braccioli e un
    candelone per bracciolo, lo schienale alto fra due pilastri con le candele in cima, la corona a tre punte con la
    candela più alta e, nel mezzo dello schienale, il lume: un disco di cera con la fiamma. Colate dai bordi."""
    m = Tema('amb_trono_cera', toppe_cera(2101), {'fiamma': fiammella(2102)})
    r = random.Random(2103)
    # La pozza e la pedana.
    tappeto(m, 'pozza', macchia(2104, 0, -14, 22, 17, 2), 2, 0, 1, LATI_CERA)
    m.cubo('pedana', (-16, 1, -27), (16, 3, 0), LATI_CERA)
    m.cubo('gradino', (-12, 1, -31), (12, 2, -27), LATI_CERA)
    # Il sedile e i braccioli.
    m.cubo('sedile', (-11, 3, -23), (11, 11, -4), LATI_CERA)
    for n, (a, b) in enumerate(((-15, -11), (11, 15))):
        m.cubo(f'bracciolo_{n + 1}', (a, 3, -22), (b, 17, -4), LATI_CERA)
        m.cubo(f'pomo_{n + 1}', (a - 1, 17, -24), (b + 1, 19, -16), LATI_CERA)
    # Lo schienale fra i pilastri, la corona e il lume.
    m.cubo('schienale', (-12, 11, -4), (12, 38, 0), LATI_CERA)
    for n, (a, b) in enumerate(((-16, -12), (12, 16))):
        m.cubo(f'pilastro_{n + 1}', (a, 3, -5), (b, 42, 0), LATI_CERA)
    m.cubo('corona', (-6, 38, -4), (6, 44, 0), LATI_CERA)
    m.cubo('corona_cima', (-3, 44, -3), (3, 47, -1), LATI_CERA)
    for n, (a, b) in enumerate(((-11, -8), (8, 11))):
        m.cubo(f'punta_{n + 1}', (a, 38, -3.5), (b, 42, -0.5), LATI_CERA)
    m.cubo('disco', (-5, 22, -5), (5, 32, -4), {'lati': 'sopra', 'up': 'sopra', 'down': 'sopra'})
    m.cubo('lume', (-2, 24, -6), (2, 30, -5), 'fiamma')
    # Le colate: dal sedile, dai pomi, dai pilastri e dalla corona.
    colature(m, 'colata_sedile', r, -10, 10, 11, -23, (0, 3, 5, 7))
    colature(m, 'colata_corona', r, -5, 5, 44, -4, (4, 6, 9))
    for n, a in enumerate((-16, 12)):
        colature(m, f'colata_pilastro_{n + 1}', r, a, a + 4, 42, -5, (8, 14), passo=(1,))
        colature(m, f'colata_pomo_{n + 1}', r, a, a + 4, 17, -24, (5, 9), passo=(1,), largo=1)
    # Le candele: sui pomi, sui pilastri e in cima alla corona, tutte accese.
    for n, (x, z, largo, alto, piede) in enumerate(((-13, -20.5, 3, 7, 19), (13, -20.5, 3, 5, 19), (-14, -2.5, 3, 6, 42),
                                                     (14, -2.5, 3, 8, 42), (0, -2, 2, 5, 47))):
        candela_grande(m, n + 1, x, z, largo, alto, r, True, piede=piede)
    scosta(m, 'fusto', 'colatura', 'stoppino', 'fiamma')
    m.pulisci(fondo=0)
    m.ferma = [(-16, 0, -27, 16, 16, 0)]  # al più 1 m: una scatola più alta fa un pavimento sopra di sé
    return m


# ---- La grata dell'arco dell'arena ----------------------------------------------------------------------------

VANO_X, VANO_Y = 16, 48  # il vano di genera_grotta (MEZZO_VANO, VANO): 2 × 3 m
GRATA_Z = (6, 8)          # nella roccia dell'arco, dietro i ritti (che arrivano a z = 5)


def toppe_grata():
    return {'ferro': piastrelle(48, 64, T['ferro'], 2111, 180, (2, 6)), 'cera': colata(16, 16, 2112), 'sopra': colata(16, 16, 2113)}


def cancello_arena(nome='amb_cancello_arena', su=0):
    """La grata: otto sbarre di ferro con la punta, due traverse che entrano nella roccia ai lati, e la cera colata sopra
    le traverse. `su`: di quanto è sollevata; se è aperta, delle sbarre resta solo il tratto sotto l'architrave."""
    m = Tema(nome, toppe_grata())
    r = random.Random(2114)
    z0, z1 = GRATA_Z
    fondo = su  # dove finiscono le punte
    taglio = VANO_Y + 4 if su else VANO_Y + 2  # le sbarre entrano nella roccia sopra il vano
    for n in range(8):
        x = -15 + 4 * n
        m.cubo(f'sbarra_{n + 1}', (x, fondo + 2, z0), (x + 2, taglio, z1), 'ferro')
        m.cubo(f'punta_{n + 1}', (x + 0.5, fondo, z0 + 0.5), (x + 1.5, fondo + 2, z1 - 0.5), 'ferro')
    if not su:
        for n, y in enumerate((10, 28)):
            m.cubo(f'traversa_{n + 1}', (-VANO_X - 1, y, z0 - 0.5), (VANO_X + 1, y + 2, z1 + 0.5), 'ferro')
            # La cera colata sulla traversa: grumi sopra e lingue che pendono, da tutte e due le facce.
            # Ogni grumo avvolge una sbarra (un'unità di là per parte), così non ha facce sul piano di un'altra.
            for k, b in enumerate(sorted(r.sample(range(8), 5))):
                x = -15 + 4 * b
                m.cubo(f'grumo_{n + 1}_{k + 1}', (x - 1, y + 2, z0 - 1), (x + 3, y + 3, z1 + 1), LATI_CERA)
                lungo = r.choice((2, 4, 6))
                zz = (z0 - 1.5, z0 - 0.5) if k % 2 else (z1 + 0.5, z1 + 1.5)
                m.cubo(f'lingua_{n + 1}_{k + 1}', (x + 0.5, y - lungo, zz[0]), (x + 1.5, y + 2, zz[1]), LATI_CERA)
    m.pulisci()
    if not su:
        m.ferma = [(-VANO_X, 0, z0, VANO_X, VANO_Y, z1)]
    return m


# ---- Le colate dal soffitto -----------------------------------------------------------------------------------

# Le colate: (x, z, piani dal soffitto in giù: largo, profondo, alto). La prima è la più lunga.
CORTE = ((-2, 1, ((9, 8, 4), (6, 5, 6), (3, 3, 6), (2, 2, 4))), (6, -3, ((6, 6, 3), (4, 3, 4), (2, 2, 3))),
         (-7, -4, ((5, 5, 3), (3, 3, 3), (1, 1, 2))))
MEDIE = ((-3, 1, ((12, 10, 5), (8, 8, 9), (6, 5, 10), (4, 4, 9), (2, 2, 7), (1, 1, 3))),
         (7, -3, ((9, 8, 4), (6, 6, 8), (4, 4, 8), (2, 2, 6))), (-10, -6, ((6, 6, 4), (4, 4, 5), (2, 2, 5), (1, 1, 2))),
         (9, 7, ((5, 5, 3), (3, 3, 4), (1, 1, 3))))
LUNGHE = ((-2, 1, ((16, 14, 6), (12, 11, 10), (9, 8, 14), (7, 6, 14), (5, 4, 12), (3, 3, 10), (2, 2, 8), (1, 1, 4))),
          (10, -4, ((10, 9, 5), (7, 7, 10), (5, 5, 10), (3, 3, 8), (2, 2, 5))),
          (-12, -8, ((8, 8, 4), (6, 5, 8), (4, 4, 8), (2, 2, 6), (1, 1, 2))),
          (8, 10, ((7, 6, 4), (5, 4, 6), (3, 3, 6), (1, 1, 3))), (-11, 9, ((5, 5, 3), (3, 3, 4), (1, 1, 3))))


def cera_stalattiti(nome, colate, seme):
    """Colate di cera che pendono dal soffitto: un cappello che si allarga sul soffitto, poi piani che si stringono e
    piegano un poco, e la goccia in fondo. In cima entrano mezzo metro nella lastra; il sopra non si disegna."""
    m = Tema(nome, toppe_cera(seme))
    for s, (x, z, piani) in enumerate(colate):
        r = random.Random(seme + 1 + s)
        y, dx, dz = 8, 0, 0
        for p, (w, d, h) in enumerate(piani):
            a, b = x + dx - w / 2, z + dz - d / 2
            alto = h + (8 if p == 0 else 0)
            m.cubo(f'colata_{s + 1}_{p + 1}', (a, y - alto, b), (a + w, y, b + d), LATI_CERA)
            y -= alto
            dx, dz = dx + r.choice((-0.5, 0, 0.5)), dz + r.choice((-0.5, 0, 0.5))
        # La goccia che sta per cadere, appena più larga della punta.
        w = piani[-1][0]
        m.cubo(f'goccia_{s + 1}', (x + dx - w / 2 - 0.5, y - 2, z + dz - w / 2 - 0.5), (x + dx + w / 2 + 0.5, y, z + dz + w / 2 + 0.5), LATI_CERA)
    scosta(m, 'colata', 'goccia')
    m.pulisci(senza=('up',))
    return m


PEZZI = (trono_cera, cancello_arena, lambda: cancello_arena('amb_cancello_arena_aperto', 44),
         lambda: cera_stalattiti('amb_cera_stalattiti_corte', CORTE, 2121), lambda: cera_stalattiti('amb_cera_stalattiti', MEDIE, 2131),
         lambda: cera_stalattiti('amb_cera_stalattiti_lunghe', LUNGHE, 2141))

SOLO_VISTA = '"blocksWalk": false, "blocksCamera": false, "castsShadow": false'
RIGHE = {
    'amb_trono_cera': '"blocksCamera": false',
    'amb_cancello_arena': '"blocksCamera": false',
    'amb_cancello_arena_aperto': '"blocksWalk": false, "blocksCamera": false, "closed": "cancello_arena"',  # la chiusa che il gioco ci mette allo scontro (SNZ-399)
    'amb_cera_stalattiti_corte': SOLO_VISTA,
    'amb_cera_stalattiti': SOLO_VISTA,
    'amb_cera_stalattiti_lunghe': SOLO_VISTA,
}


def riga_pezzo(m):
    def n(v):
        return f'{round(v / 16, 4) + 0:g}'
    campi = [f'"id": "{m.nome[4:]}"', f'"model": "{m.nome}"']
    if getattr(m, 'ferma', None):
        campi.append('"boxes": [' + ', '.join('[' + ', '.join(map(n, s)) + ']' for s in m.ferma) + ']')
    return '    { ' + ', '.join(campi + [RIGHE[m.nome]]) + ' }'


def scrivi_pezzi(modelli):
    """Le righe vanno dopo quelle della cera di SNZ-187; quelle di prima di questi pezzi si tolgono."""
    percorso = os.path.join(GIOCO, 'dati', 'pezzi.json')
    with open(percorso, encoding='utf-8') as f:
        righe = f.read().split('\n')
    nuove = {m.nome[4:]: riga_pezzo(m) for m in modelli}
    righe = [r for r in righe if not any(r.startswith(f'    {{ "id": "{i}",') for i in nuove)]
    dopo = next(i for i, r in enumerate(righe) if '"id": "cera_colata_parete_alta"' in r) + 1
    righe[dopo:dopo] = [r + ',' for r in nuove.values()]
    json.loads('\n'.join(righe))
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe))


if __name__ == '__main__':
    modelli = [pezzo() for pezzo in PEZZI]
    for modello in modelli:
        modello.scrivi()
        misure = [(min(c['from'][i] for c in modello.cubi), max(c['to'][i] for c in modello.cubi)) for i in range(3)]
        print(f"{modello.nome}: {modello.triangoli()} triangoli, {len(modello.cubi)} cubi,", ' × '.join(f'{(b - a) / 16:.2f}' for a, b in misure), 'm',
              '(y da', f'{misure[1][0] / 16:g} a {misure[1][1] / 16:g})')
    scrivi_pezzi(modelli)
