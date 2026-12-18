"""I modelli e le pose del lavoro a mano nel Laboratorio (SNZ-285, docs/MINIGIOCO_ALCHIMISTA.md §10 riga 5).

    python prova/genera_alchimia.py            scrive i modelli in gioco/asset/modelli/ e le clip in base_laboratorio.bbmodel
    python prova/genera_alchimia.py --misure   stampa prese, pieghe e che cosa vede la prima persona, senza scrivere

Lo stesso metodo della Fucina (prova/genera_fucina.py, SNZ-277), di cui si riusano i conti. Nelle unità del corpo (1/16 m prima
della scala 0,75 della scena `visual`):
- `mod_pestello_alchimista` e `mod_mestolo_alchimista`: nella destra, stretti nel pugno come un pugnale tenuto all'ingiù (la punta
  esce dal lato del mignolo): origine nel pugno, la punta verso −Z; `socket_punta` e `socket_coppa`.
- `mod_soffietto_alchimista`: nella sinistra, i due manici nel pugno, il becco verso −Z; l'asse di sopra è un osso (`asse_su`), clip `puff`.
- `mod_boccetta_<vuota|mezza|piena>`: nella destra, nel palmo accanto al pugno (verso −X), la bocca verso −Z; la piena ha il tappo
  (osso `tappo`, clip `cork`). Il liquido, che il gioco colora, c'è nella mezza (due terzi) e nella piena.
- `mod_erbe_mortaio_<foglie|poltiglia|polvere>`: le erbe nei tre stadi, sulla bocca di `amb_mortaio` (origine al centro della bocca).
- `mod_liquido_calderone` (con `gorgo`, clip `swirl`), `mod_bolle_calderone` (clip `boil`, `boil_strong`), `mod_vapore_calderone`
  (clip `steam`): sul brodo di `amb_calderone`.
- `mod_becco_alambicco`: il becco che esce dal tubo di `amb_alambicco` verso chi lavora; `mod_gocce_torbide` e `mod_gocce_limpide`:
  tre gocce che ne cadono, clip `drip` in ciclo.
Il liquido, le bolle, le gocce limpide e il liquido della boccetta sono dipinti coi quattro toni «tinta»: il gioco li cambia col colore
della pozione (`brewColors`), come fa coi vestiti. Misure intere, posizioni a mezze unità (le regole di verifica_modelli).

Le clip del corpo stanno in `base_laboratorio.bbmodel` (lo scheletro di base_animazioni, nessun cubo): solo busto, testa e braccia.
Solo libreria standard.
"""
from __future__ import annotations

import json
import math
import sys

import genera_fucina as gf
import genera_spada
from creature import FPS, ZERO, angolo, gira, matrice, meno, piu
from genera_fucina import Attrezzo, con_ossa, hex_, lungo, perpendicolare, toppa
from genera_corsa import FILE
from genera_spada import CORPO, PUGNI, animazione, croce, film, gesto, unitario

FILE_CLIP = FILE.parent / 'base_laboratorio.bbmodel'

# Come stanno gli attrezzi nel pugno. Pestello e mestolo come un pugnale tenuto all'ingiù: girati di mezzo giro rispetto alla spada, la
# punta esce dal lato del mignolo e, con l'avambraccio in avanti, va in giù. La boccetta come la spada: dritta, la bocca dal lato del
# pollice. Il soffietto come la pinza del fabbro.
GIRO_GIU = (0.0, 170.5, 0.0)
GIRO_BOCCETTA = (0.0, -9.5, 0.0)
GIRO_SOFFIETTO = gf.GIRO_L
GIRO_MANO_L = gf.GIRO_L         # la sinistra senza niente: le dita sul bordo del mortaio, sul tappo


def impugna(giro):
    return tuple(gira(matrice(giro), v) for v in ((0.0, 0.0, -1.0), (0.0, -1.0, 0.0)))


# ---- i colori --------------------------------------------------------------------------------------------------------------------

def toni(*c):
    return [hex_(x) for x in c]


TONI = {
    'bosso': toni('#9f6e45', '#b18051', '#c39362'),                    # campo base, legno 3-5
    'legno': toni('#664229', '#8a5c39', '#9f6e45'),                    # campo base, legno 1-3
    'cuoio': toni('#4d2f1e', '#653f28', '#7d5033'),                    # casa, cuoio
    'rame': toni('#7a4428', '#a05c34', '#c27a48'),                     # città, rame 1-3
    'vetro': toni('#8fd9cf', '#c8ecff', '#dcfff4'),                    # città, vortice 4-5; regione, minerale 4
    'sughero': toni('#8a5c39', '#9f6e45', '#b18051'),                  # campo base, legno 2-4
    'foglie': toni('#2c5b34', '#3b7a41', '#4f9a4e', '#74b95f'),        # regione, erba fresca
    'germogli': toni('#4f9a4e', '#74b95f', '#b6dc45'),                 # regione, erba fresca 3-4; germogli 1
    'poltiglia': toni('#25392a', '#2f4733', '#3a573d', '#476a47'),     # roccia viva, muschio 2-5
    'polvere': toni('#486a5e', '#577c6d', '#698e7e'),                  # città, tegole verdi 3-5
    'tinta': toni('#a0a0aa', '#babac2', '#d2d2d8', '#e8e8ec'),         # tinta: il gioco li cambia col colore della pozione
    'schiuma': toni('#d2d2d8', '#e8e8ec'),
    'vapore': toni('#dfe6e4', '#ebf0ee', '#f5f8f6'),                   # grotta, vapore
    'torbido': toni('#5c5a48', '#6e6a55', '#827c64', '#aea788'),       # montagna, fondale 2-4; roccia viva, uova 2
}
STADI_ERBE = ('foglie', 'poltiglia', 'polvere')
BOCCA, LATO_BOCCETTA = 2.0, 1.5      # la bocca della boccetta: sopra il pugno e di lato, verso −X
BOCCETTE = ('vuota', 'mezza', 'piena')


# ---- gli attrezzi ----------------------------------------------------------------------------------------------------------------

def pestello():
    m = Attrezzo('mod_pestello_alchimista', {'bosso': gf.venature(16, 16, TONI['bosso'], 2851), 'testa': toppa(TONI['bosso'], 2852)})
    m.scatola('pomo', (-1, -1, 1), (1, 1, 2), 'bosso')
    m.scatola('fusto', (-0.5, -0.5, -3), (0.5, 0.5, 1), 'bosso')
    m.scatola('testa', (-1, -1, -5), (1, 1, -3), 'testa')
    m.socket('socket_punta', (0, 0, -5))
    return m


def mestolo():
    m = Attrezzo('mod_mestolo_alchimista', {'legno': gf.venature(16, 16, TONI['legno'], 2853), 'coppa': toppa(TONI['legno'], 2854)})
    m.scatola('manico', (-0.5, -0.5, -11), (0.5, 0.5, 1), 'legno')
    m.scatola('coppa', (-1.5, -1, -14), (1.5, 1, -11), 'coppa')
    m.socket('socket_coppa', (0, 0, -12.5))
    return m


def soffietto():
    m = Attrezzo('mod_soffietto_alchimista', {'legno': gf.venature(16, 16, TONI['legno'], 2855), 'cuoio': toppa(TONI['cuoio'], 2856),
                                              'rame': toppa(TONI['rame'], 2857)})
    m.scatola('manico_giu', (-0.5, -1, -1), (0.5, 0, 2), 'legno')
    m.scatola('asse_giu', (-2, -1, -6), (2, 0, -1), 'legno')
    m.scatola('cuoio', (-1.5, 0, -5.5), (1.5, 1, -1.5), 'cuoio')
    m.scatola('tavola_su', (-2, 1, -6), (2, 2, -1), 'legno')
    m.scatola('manico_su', (-0.5, 1, -1), (0.5, 2, 1), 'legno')
    m.scatola('becco', (-0.5, -0.5, -9), (0.5, 0.5, -6), 'rame')
    m.socket('socket_becco', (0, 0, -9))
    ossa = {'fermo': ((0, 0, 0), ['manico_giu', 'asse_giu', 'becco']), 'mantice': ((0, 0, -6), ['cuoio']),
            'asse_su': ((0, 1, -6), ['tavola_su', 'manico_su'])}
    n = 9                                                   # 0,3 s: si chiude in 0,1 s e si riapre
    pose = []
    for k in range(n + 1):
        t = min(1.0, k / 3) if k <= 3 else max(0.0, 1 - (k - 3) / 6)
        t = t * t * (3 - 2 * t)
        pose.append({'fermo': {}, 'mantice': {'position': (0.0, -0.75 * t, 0.0)}, 'asse_su': {'rotation': (-11.0 * t, 0.0, 0.0)}})
    return m, ossa, {'puff': (pose, 'once')}


def boccetta(quale):
    """La boccetta nel palmo, accanto al pugno (verso −X, il lato delle dita): il pugno ne copre un fianco e il resto si vede, anche da
    sopra. Il corpo è alto 3: vuoto, pieno per due terzi (la mezza) o pieno."""
    m = Attrezzo(f'mod_boccetta_{quale}', {'vetro': toppa(TONI['vetro'], 2858, (1, 2)), 'sughero': toppa(TONI['sughero'], 2859, (1, 2)),
                                           'liquido': toppa(TONI['tinta'], 2860, (1, 3))})
    x = -LATO_BOCCETTA
    pieno = {'vuota': 0, 'mezza': 2, 'piena': 3}[quale]
    if pieno < 3:
        m.scatola('corpo', (x - 1.5, -1.5, -1), (x + 1.5, 1.5, 2 - pieno), 'vetro')
    if pieno:
        m.scatola('liquido', (x - 1.5, -1.5, 2 - pieno), (x + 1.5, 1.5, 2), 'liquido')
    m.scatola('collo', (x - 0.5, -0.5, -BOCCA), (x + 0.5, 0.5, -1), 'vetro')
    m.socket('socket_bocca', (x, 0, -BOCCA))
    if quale != 'piena':
        return m
    m.scatola('tappo_cubo', (x - 1, -1, -BOCCA - 1), (x + 1, 1, -BOCCA), 'sughero')
    ossa = {'vetro': ((0, 0, 0), ['liquido', 'collo']), 'tappo': ((x, 0, -BOCCA), ['tappo_cubo'])}
    n = 6                                                   # 0,2 s: il tappo scende di 2,5 unità sulla bocca
    pose = []
    for k in range(n + 1):
        t = 1 - (1 - k / n) ** 2
        pose.append({'vetro': {}, 'tappo': {'position': (0.0, 0.0, -2.5 * (1 - t))}})
    return m, ossa, {'cork': (pose, 'once')}


# ---- le erbe nel mortaio ----------------------------------------------------------------------------------------------------------
# L'origine è al centro della bocca di amb_mortaio (la coppa è larga 8 unità del corpo); le erbe ci stanno sopra, larghe 7.

ALTEZZA_ERBE = {'foglie': 3, 'poltiglia': 2, 'polvere': 2}
COLPO = (0.0, 1.5, 0.5)         # dove batte il pestello, rispetto alla bocca: dentro le foglie, sulla poltiglia e sulla polvere


def erbe(stadio):
    if stadio == 'foglie':
        m = Attrezzo('mod_erbe_mortaio_foglie', {'foglie': toppa(TONI['foglie'], 2861, (1, 3)), 'chiare': toppa(TONI['germogli'], 2862, (1, 2))})
        m.scatola('letto', (-3.5, 0, -3.5), (3.5, 1, 3.5), 'foglie')
        # Foglie lunghe 2 e sottili 1, dentro 3 unità dal centro anche girate: non escono dalla bocca (larga 8).
        for i, (x, y, z, g, quale) in enumerate(((-1.5, 1, -1.5, 20, 'foglie'), (1.5, 1, -1.5, -35, 'chiare'), (-1.5, 1, 1.5, 60, 'chiare'),
                                                 (1.5, 1, 1.5, -10, 'foglie'), (0, 2, 0, 45, 'foglie'), (-0.5, 1, 0, -70, 'foglie'),
                                                 (2, 1, 0, 80, 'chiare'), (0, 2, -1.5, -15, 'chiare'), (0.5, 2, 1.5, 25, 'foglie'))):
            m.cubo(f'foglia_{i + 1}', (x - 1, y, z - 0.5), (x + 1, y + 1, z + 0.5), quale, (0, g, 0))
    elif stadio == 'poltiglia':
        m = Attrezzo('mod_erbe_mortaio_poltiglia', {'poltiglia': toppa(TONI['poltiglia'], 2863, (1, 3)), 'foglie': toppa(TONI['foglie'][:3], 2864, (1, 2))})
        m.scatola('letto', (-3.5, 0, -3.5), (3.5, 1, 3.5), 'poltiglia')
        for i, (x, z, w) in enumerate(((-1.5, -1, 2), (1.5, 1, 3), (-1, 2, 1), (2, -2, 1))):
            m.scatola(f'grumo_{i + 1}', (x - w / 2, 1, z - w / 2), (x + w / 2, 2, z + w / 2), 'poltiglia')
        for i, (x, z, g) in enumerate(((-2.5, 2.5, 30), (2.5, 2.5, -40))):
            m.cubo(f'brandello_{i + 1}', (x - 1, 1, z - 0.5), (x + 1, 2, z + 0.5), 'foglie', (0, g, 0))
    else:
        m = Attrezzo('mod_erbe_mortaio_polvere', {'polvere': toppa(TONI['polvere'], 2865, (1, 2))})
        m.scatola('letto', (-3.5, 0, -3.5), (3.5, 1, 3.5), 'polvere')
        m.scatola('mucchio', (-1.5, 1, -1.5), (1.5, 2, 1.5), 'polvere')
    m.socket('socket_colpo', COLPO)
    return m


# ---- il calderone ------------------------------------------------------------------------------------------------------------------
# L'origine è al centro della cima del brodo di amb_calderone (16 unità del corpo di lato): il liquido lo copre e sta mezza unità sopra.

def liquido():
    m = Attrezzo('mod_liquido_calderone', {'liquido': gf.piastrelle(32, 32, TONI['tinta'], 2866, 120, (2, 4)), 'schiuma': toppa(TONI['schiuma'], 2867, (1, 2))},
                 tutto_acceso=True)
    m.scatola('liquido', (-8.5, -0.5, -8.5), (8.5, 0.5, 8.5), 'liquido')
    ossa = {'fermo': ((0, 0, 0), ['liquido']), 'gorgo': ((0, 0, 0), [])}
    # Due giri di ricci, quattro per giro: la figura torna uguale dopo un quarto di giro, e il gorgo gira di 90° per ciclo.
    giro = [(2.5, 0.0), (0.0, 2.5), (-2.5, 0.0), (0.0, -2.5), (4.0, 4.0), (-4.0, 4.0), (-4.0, -4.0), (4.0, -4.0)]
    for i, (x, z) in enumerate(giro):
        g = -math.degrees(math.atan2(z, x)) - 90 + (20 if i >= 4 else 0)
        m.cubo(f'riccio_{i + 1}', (x - 1.5, 0, z - 0.5), (x + 1.5, 1, z + 0.5), 'schiuma', (0, g, 0), [x, 0.5, z])
        ossa['gorgo'][1].append(f'riccio_{i + 1}')
    n = 30                                                  # un quarto di giro al secondo, in ciclo
    pose = [{'fermo': {}, 'gorgo': {'rotation': (0.0, 90.0 * k / n, 0.0)}} for k in range(n + 1)]
    return m, ossa, {'swirl': (pose, 'loop')}


BOLLE = [(-4.0, -2.0, 2), (2.5, -4.5, 1), (4.0, 1.5, 2), (-1.0, 3.5, 1), (0.5, -0.5, 1), (-5.0, 3.0, 1), (5.5, -3.5, 1), (-2.0, -5.5, 2)]


def bolle():
    """Le bolle aspettano sotto il pelo (alla quota 0 la cima): salgono, scoppiano e tornano giù."""
    m = Attrezzo('mod_bolle_calderone', {'bolla': toppa(TONI['tinta'][2:], 2868, (1, 2))}, tutto_acceso=True)
    ossa = {}
    for i, (x, z, lato) in enumerate(BOLLE):
        nome = f'bolla_{i + 1}'
        h = lato / 2
        m.scatola(nome + '_cubo', (x - h, -lato, z - h), (x + h, 0, z + h), 'bolla')
        ossa[nome] = ((x, 0, z), [nome + '_cubo'])

    def bollore(n, quante, su):
        pose = []
        for k in range(n + 1):
            una = {}
            for i, (_, _, lato) in enumerate(BOLLE):
                t = (k / n + i * 0.37) % 1.0
                y = lato * 0.6 + su * math.sin(math.pi * t / 0.7) if i < quante and t < 0.7 else 0.0
                una[f'bolla_{i + 1}'] = {'position': (0.0, y, 0.0)}
            pose.append(una)
        pose[-1] = pose[0]
        return pose
    return m, ossa, {'boil': (bollore(36, 5, 0.6), 'loop'), 'boil_strong': (bollore(18, len(BOLLE), 1.6), 'loop')}


SBUFFI = [(-4.0, 1.0, 2.0, 2), (3.0, 1.5, -3.0, 2), (5.0, 2.0, 3.0, 1), (-3.0, 2.5, -4.5, 1), (0.0, 3.0, 0.0, 2), (1.5, 3.5, 4.5, 1),
          (-5.5, 4.0, -1.0, 1), (4.0, 4.5, -0.5, 1)]


def vapore():
    m = Attrezzo('mod_vapore_calderone', {'vapore': toppa(TONI['vapore'], 2869, (2, 4))})
    ossa = {}
    for i, (x, y, z, lato) in enumerate(SBUFFI):
        nome = f'sbuffo_{i + 1}'
        h = lato / 2
        m.scatola(nome + '_cubo', (x - h, y, z - h), (x + h, y + lato, z + h), 'vapore')
        ossa[nome] = ((x, y, z), [nome + '_cubo'])
    n = 72                                                  # 2,4 s in ciclo
    pose = []
    for k in range(n + 1):
        una = {}
        for i, (x, y, z, _) in enumerate(SBUFFI):
            t = (k / n + i / len(SBUFFI)) % 1.0
            una[f'sbuffo_{i + 1}'] = {'position': (x * 0.5 * t, 18.0 * t - y + 1.0, z * 0.5 * t)}
        pose.append(una)
    pose[-1] = pose[0]
    return m, ossa, {'steam': (pose, 'loop')}


# ---- l'alambicco ---------------------------------------------------------------------------------------------------------------------

def becco():
    """Il becco di rame che esce dal tubo dell'alambicco verso chi lavora (−Z: il davanti del pezzo), e piega in giù. L'origine è al centro
    della fine del tubo (14,5; 15,5; 0 nelle unità di amb_alambicco; il tubo è largo 4 unità del corpo); `socket_goccia` è dove si staccano
    le gocce."""
    m = Attrezzo('mod_becco_alambicco', {'rame': toppa(TONI['rame'], 2872, (1, 3))})
    m.scatola('tubo', (-0.5, 3, -6), (0.5, 4, -3), 'rame')
    m.scatola('gomito', (-0.5, 1, -6), (0.5, 3, -5), 'rame')
    m.scatola('anello', (-1, 2.5, -4), (1, 4.5, -2), 'rame')
    m.socket('socket_goccia', (0, 1, -5.5))
    return m


def gocce(limpide):
    """Tre gocce in fila sotto il becco (l'origine è `socket_goccia`): nel ciclo partono a turno dal becco e cadono di 3 unità."""
    nome = 'mod_gocce_limpide' if limpide else 'mod_gocce_torbide'
    m = Attrezzo(nome, {'goccia': toppa(TONI['tinta'][1:] if limpide else TONI['torbido'], 2870 + limpide, (1, 2))}, tutto_acceso=limpide)
    ossa = {}
    for i in range(3):
        n_ = f'goccia_{i + 1}'
        m.scatola(n_ + '_cubo', (-0.5, -1 - 1.5 * i, -0.5), (0.5, -1.5 * i, 0.5), 'goccia')
        ossa[n_] = ((0, -1.5 * i, 0), [n_ + '_cubo'])
    n = 18                                                  # 0,6 s in ciclo: una goccia ogni 0,2 s
    pose = []
    for k in range(n + 1):
        una = {}
        for i in range(3):
            t = (k / n + i / 3) % 1.0
            una[f'goccia_{i + 1}'] = {'position': (0.0, 1.5 * i - 3.0 * t * t, 0.0)}
        pose.append(una)
    pose[-1] = pose[0]
    return m, ossa, {'drip': (pose, 'loop')}


# ---- le postazioni, rispetto al corpo (che guarda −Z) ---------------------------------------------------------------------------------

AMBIENTE = 16 / 12
MORTAIO = (1.0, (15 + 5) * AMBIENTE, -12.5)        # il centro della bocca del mortaio, sul banco (il piano a 15, la coppa alta 5)
CALDERONE = (0.0, 15.5 * AMBIENTE, -16.0)          # il centro della cima del brodo (l'orlo largo 21 unità, il davanti a 5,3 dal corpo)
# L'alambicco gira il davanti verso chi lavora. Il tubo che scende (collo_3 di amb_alambicco, largo 4) finisce a 15,5 unità del pezzo: dagli
# occhi coprirebbe ciò che gli sta sotto, quindi le gocce cadono da mod_becco_alambicco, che ne esce verso chi lavora.
TUBO = (3.0, 15.5 * AMBIENTE, -9.5 - 5.5)        # il centro della fine del tubo
BECCO = piu(TUBO, (0.0, 1.0, 5.5))               # la punta del becco, da cui cadono le gocce
PUNTA_PESTELLO = 5

# ---- le pose ---------------------------------------------------------------------------------------------------------------------

chino = gf.chino
RIPOSO_L = (-7.5, 16.0, -3.0), (unitario((0.15, -0.9, -0.4)), unitario((0.4, -0.3, 0.85)))


def grind():
    """Il pestello sale e batte sulle erbe a cadenza: il colpo a 0,4 s, poi un giro di polso che schiaccia, e di nuovo su. In ciclo, 0,8 s.
    La sinistra tiene la coppa dal suo spigolo vicino."""
    n = 24
    contatto = piu(MORTAIO, COLPO)
    lama_giu = unitario((-0.3, -0.6, -0.75))
    pugno_giu = meno(contatto, lungo(lama_giu, PUNTA_PESTELLO))
    # SNZ-378: in alto il polso alza la testa del pestello verso il davanti (la lama quasi in piano): il braccio è già al limite delle
    # pieghe e il pugno sale di poco, così è la testa che si stacca dalle erbe di 2,5 unità e ci ricade. Prima la lama restava giù e
    # la punta scivolava di lato senza alzarsi: dagli occhi il pestello sembrava fermo.
    lama_su = unitario((-0.25, -0.15, -0.95))
    pugno_su = piu(pugno_giu, (0.3, 1.8, 0.4))
    corpo = chino((-10.0, 0.0, 0.0), (-16.0, 0.0, 0.0))
    filo = perpendicolare((1.0, 0.0, 0.0), lama_giu)
    destra = [(0, None, corpo, pugno_su, (lama_su, perpendicolare(filo, lama_su))),
              (12, 'parte', corpo, pugno_giu, (lama_giu, filo)),
              (15, 'dolce', corpo, piu(pugno_giu, (0.25, 0.1, -0.1)), (lama_giu, perpendicolare((0.9, 0.0, 0.4), lama_giu))),
              (n, 'dolce', corpo, pugno_su, (lama_su, perpendicolare(filo, lama_su)))]
    pugno_l = (MORTAIO[0] - 4.8, MORTAIO[1] - 0.9, MORTAIO[2] + 3.8)
    lama_l = unitario((0.7, -0.15, -0.7))
    sinistra = [(0, None, corpo, pugno_l, (lama_l, perpendicolare(gf.FILO_GIU, lama_l))),
                (12, 'dolce', corpo, pugno_l, (lama_l, perpendicolare(gf.FILO_GIU, lama_l))),
                (13, 'dritta', corpo, piu(pugno_l, (0, -0.15, 0)), (lama_l, perpendicolare(gf.FILO_GIU, lama_l))),
                (n, 'dolce', corpo, pugno_l, (lama_l, perpendicolare(gf.FILO_GIU, lama_l)))]
    return n, destra, sinistra


GIRO_MESTOLO = 4.5, 1.8                         # il raggio del giro della coppa e quello del pugno
CENTRO_PUGNO_MESTOLO = (4.0, 27.5, -9.0)       # a destra del mestolo: dagli occhi il manico non sta dietro al pugno
SOFFIETTO_PUGNO = (-10.0, 21.5, -7.5)
SOFFIETTO_LAMA = unitario((-0.05, -0.7, -0.7))


def stir():
    """Il mestolo gira in tondo nel brodo, un giro al secondo, in ciclo (0,8-1,4 giri al secondo: il gioco cambia la velocità della
    clip). La sinistra tiene fermo il soffietto, col becco verso le braci."""
    n = 30
    corpo = chino((-8.0, 0.0, 0.0), (-22.0, 0.0, 0.0))
    destra = []
    for k in range(0, n + 1, 3):
        a = 2 * math.pi * k / n
        c, s = math.cos(a), -math.sin(a)
        pugno = piu(CENTRO_PUGNO_MESTOLO, (GIRO_MESTOLO[1] * c, 0.0, GIRO_MESTOLO[1] * s))
        coppa = piu(CALDERONE, (GIRO_MESTOLO[0] * c, -1.8, GIRO_MESTOLO[0] * s))
        lama = unitario(meno(coppa, pugno))
        destra.append((k, None if k == 0 else 'dritta', corpo, pugno, (lama, perpendicolare((1.0, 0.0, 0.3), lama))))
    sinistra = [(0, None, corpo, SOFFIETTO_PUGNO, (SOFFIETTO_LAMA, perpendicolare(gf.FILO_GIU, SOFFIETTO_LAMA))),
                (n, 'dolce', corpo, SOFFIETTO_PUGNO, (SOFFIETTO_LAMA, perpendicolare(gf.FILO_GIU, SOFFIETTO_LAMA)))]
    return n, destra, sinistra


def blow():
    """Solo la sinistra: una soffiata (0,3 s), il pugno che stringe e spinge il soffietto verso le braci. Si mette sopra alch_stir,
    sulle ossa del braccio sinistro, insieme alla clip `puff` del soffietto."""
    n = 9
    corpo = chino((-8.0, 0.0, 0.0), (-22.0, 0.0, 0.0))
    filo = perpendicolare(gf.FILO_GIU, SOFFIETTO_LAMA)
    lama_2 = unitario(piu(SOFFIETTO_LAMA, (0.0, -0.12, 0.0)))
    sinistra = [(0, None, corpo, SOFFIETTO_PUGNO, (SOFFIETTO_LAMA, filo)),
                (3, 'arriva', corpo, piu(SOFFIETTO_PUGNO, (0.0, -0.6, -0.5)), (lama_2, perpendicolare(gf.FILO_GIU, lama_2))),
                (n, 'dolce', corpo, SOFFIETTO_PUGNO, (SOFFIETTO_LAMA, filo))]
    return n, None, sinistra


SU = (0.0, 1.0, 0.0)
PRONTA = (8.5, 21.0, -6.0)      # la boccetta pronta, di lato al becco
SOTTO_BECCO = 2.0               # la bocca della boccetta sotto il becco: in mezzo si vedono le gocce
INCLINATA = unitario((0.05, 0.9, -0.45))   # sotto il becco la boccetta pende in avanti: la bocca arriva più lontano del pugno


def bocca_a(bocca, lama, filo):
    """Il pugno destro, perché la bocca della boccetta stia in `bocca` con la boccetta dritta lungo `lama` e il filo (−Y) verso `filo`."""
    filo = perpendicolare(filo, lama)
    x = croce(filo, lama)                       # l'asse X della boccetta: −Y × −Z
    return meno(bocca, piu(lungo(lama, BOCCA), lungo(x, -LATO_BOCCETTA))), filo


AVANTI = (0.0, 0.0, -1.0)      # il filo della boccetta in mano: col pollice in avanti la boccetta sta a sinistra del pugno, verso chi guarda


def place():
    """La destra porta la boccetta da accanto al becco a sotto il becco (0,4 s), e si ferma: lì si riempie. La sinistra a riposo."""
    n = 12
    corpo_0, corpo_1 = chino((-8.0, 0.0, 0.0), (-24.0, 0.0, 0.0)), chino((-14.0, 0.0, 0.0), (-28.0, 0.0, 0.0))
    lama = INCLINATA
    sotto, filo = bocca_a(piu(BECCO, (0.0, -SOTTO_BECCO, 0.0)), lama, AVANTI)
    destra = [(0, None, corpo_0, PRONTA, (lama, filo)),
              (7, 'dolce', corpo_1, piu(sotto, (0.6, -1.2, 0.3)), (lama, filo)),
              (n, 'arriva', corpo_1, sotto, (lama, filo))]
    sinistra = [(0, None, corpo_0, *RIPOSO_L), (7, 'dolce', corpo_1, *RIPOSO_L), (n, 'dolce', corpo_1, *RIPOSO_L)]
    return n, destra, sinistra


def cork():
    """Piena, la boccetta sale davanti agli occhi e la sinistra ci preme sopra il tappo (0,6 s), e si ferma."""
    n = 18
    corpo_0, corpo_1 = chino((-14.0, 0.0, 0.0), (-28.0, 0.0, 0.0)), chino((-6.0, 0.0, 0.0), (-16.0, 0.0, 0.0))
    sotto, filo = bocca_a(piu(BECCO, (0.0, -SOTTO_BECCO, 0.0)), INCLINATA, AVANTI)
    bocca = (-0.5, 26.5, -10.0)
    su, filo_su = bocca_a(bocca, SU, AVANTI)
    destra = [(0, None, corpo_0, sotto, (INCLINATA, filo)), (8, 'dolce', corpo_1, su, (SU, filo_su)), (n, 'dolce', corpo_1, su, (SU, filo_su))]
    # La sinistra prende il tappo fra le dita, di lato, e lo spinge giù nel collo: il pugno a sinistra della bocca, le dita verso la boccetta.
    tappo = piu(bocca, (-1.3, 0.4, 0.0))
    lama_l = unitario((1.0, -0.35, -0.2))
    filo_l = perpendicolare(gf.FILO_GIU, lama_l)
    sinistra = [(0, None, corpo_0, *RIPOSO_L), (8, 'dolce', corpo_1, piu(tappo, (-1.5, 2.5, 0.5)), (lama_l, filo_l)),
                (12, 'dolce', corpo_1, piu(tappo, (0.0, 1.0, 0.0)), (lama_l, filo_l)), (15, 'dritta', corpo_1, tappo, (lama_l, filo_l)),
                (n, 'dolce', corpo_1, tappo, (lama_l, filo_l))]
    return n, destra, sinistra


# Nome della clip -> (costruttore, come finisce, che cosa c'è in mano: (destra, sinistra), la postazione).
CLIP = {
    'alch_grind': (grind, 'loop', ('pestello', None), 'mortaio'),
    'alch_stir': (stir, 'loop', ('mestolo', 'soffietto'), 'calderone'),
    'alch_blow': (blow, 'once', (None, 'soffietto'), 'calderone'),
    'alch_distill_place': (place, 'hold', ('boccetta', None), 'alambicco'),
    'alch_cork': (cork, 'hold', ('boccetta', None), 'alambicco'),
}
GIRI = {'pestello': GIRO_GIU, 'mestolo': GIRO_GIU, 'boccetta': GIRO_BOCCETTA, 'soffietto': GIRO_SOFFIETTO, None: None}
QUANTO = {'pestello': (1.0, 6.0, 0.3), 'mestolo': (1.0, 6.0, 1.0), 'boccetta': (1.0, 6.0, 3.0), 'soffietto': (1.0, 4.0, 1.0), None: (1.0, 2.0, 1.0)}


def clip(nome):
    costruttore, fine, (r, l), _ = CLIP[nome]
    n, chiavi_r, chiavi_l = costruttore()
    prima = dict(genera_spada.IMPUGNA)
    parti, sbagli = [], {}
    try:
        for lato, chiavi, cosa, quanto in (('r', chiavi_r, r, QUANTO[r]), ('l', chiavi_l, l, QUANTO[l])):
            if chiavi is None:
                continue
            giro = GIRI[cosa] or (gf.GIRO_MANO_R if lato == 'r' else GIRO_MANO_L)
            genera_spada.IMPUGNA[lato] = impugna(giro)
            pose, sb = gf.polso_dritto(lambda: film(chiavi, lato, quanto))
            assert len(pose) == n + 1, (nome, lato, len(pose))
            parti.append((pose, lato))
            sbagli[lato] = (pose, sb)
    finally:
        genera_spada.IMPUGNA.update(prima)
    return gesto(*parti), sbagli, fine


def tutte():
    fuori = {}
    for nome in CLIP:
        fuori[nome] = clip(nome)
    p, s, _ = fuori['alch_distill_place']
    fuori['alch_distill_remove'] = (p[::-1], {}, 'hold')
    return fuori


# ---- dove stanno gli attrezzi -------------------------------------------------------------------------------------------------------

MODELLO = {'pestello': 'mod_pestello_alchimista', 'mestolo': 'mod_mestolo_alchimista', 'boccetta': 'mod_boccetta_vuota', 'soffietto': 'mod_soffietto_alchimista'}


def attrezzi(p, nome):
    """Ciò che si vede in mano nella posa: nome del modello -> (rotazione, origine)."""
    r_, l_ = CLIP[nome.replace('_remove', '_place')][2]
    if nome == 'alch_blow':
        r_ = 'mestolo'
    fuori = {}
    for lato, cosa in (('r', r_), ('l', l_)):
        if cosa:
            fuori[MODELLO[cosa]] = gf.in_mano(gf.intera(p), lato, GIRI[cosa]) if f'hand_{lato}' in p else None
    return {k: v for k, v in fuori.items() if v}


PUNTE = {'mod_pestello_alchimista': (0, 0, -PUNTA_PESTELLO), 'mod_mestolo_alchimista': (0, 0, -12.5), 'mod_boccetta_vuota': (-LATO_BOCCETTA, 0, -BOCCA),
         'mod_soffietto_alchimista': (0, 0, -9)}


def punti_visti(p, nome):
    m = CORPO.mondo(gf.intera(p))
    punti = {f'pugno {lato}': piu(m[f'hand_{lato}'][1], gira(m[f'hand_{lato}'][0], meno(PUGNI[lato], CORPO.perni[f'hand_{lato}']))) for lato in 'lr'}
    for modello, (r, o) in attrezzi(p, nome).items():
        punti[modello.split('_')[1]] = piu(o, gira(r, PUNTE[modello]))
    punti['postazione'] = {'mortaio': MORTAIO, 'calderone': CALDERONE, 'alambicco': piu(TUBO, (0.0, 3.0, 0.0))}[CLIP[nome.replace('_remove', '_place')][3]]
    return punti


def camera(pose, nome):
    versi = [unitario(meno(v, gf.OCCHI)) for p in pose for k, v in punti_visti(p, nome).items()]
    return unitario(tuple(sum(v[i] for v in versi) for i in range(3)))


# ---- le misure e la scrittura -------------------------------------------------------------------------------------------------------

def misure(nuove):
    for nome, (pose, sbagli, fine) in nuove.items():
        print(f'{nome} {(len(pose) - 1) / FPS:.3f} s, {fine}')
        for lato, (_, sb) in sbagli.items():
            for s in sb:
                print(f'    {lato} chiave al campione %d: pugno a %.2f, lama a %.1f°, filo a %.1f° (%d)' % s)
        print('   ', '  '.join(f'{o} {max(angolo(p[o]["rotation"]) for p in pose if o in p):.0f}°' + (' OLTRE' if max(angolo(p[o]['rotation']) for p in pose if o in p) > lim else '')
                              for o, lim in gf.LIMITI if any(o in p for p in pose)))
        if nome == 'alch_blow':
            continue
        avanti = camera(pose, nome)
        b, g = gf.beccheggio(avanti)
        print(f'    camera ferma: {b:.0f}° in su, {g:.0f}° a sinistra; dagli occhi, (in su, a destra) in gradi')
        for i in sorted({0, (len(pose) - 1) // 2, len(pose) - 1, *(s[0] for _, sb in sbagli.values() for s in sb)}):
            punti = punti_visti(pose[i], nome)
            _, fuori = gf.sguardo(punti, avanti)
            dentro = all(abs(v) <= gf.CAMPO / 2 - 4 and abs(h) <= 48 for k, (v, h) in fuori.items())
            riga = f'    {i:2d}:' + ('' if dentro else ' FUORI') + ' ' + '  '.join(f'{k} ({v:.0f}, {h:.0f})' for k, (v, h) in fuori.items())
            pz = {**{k: v for k, v in punti.items()}}
            if 'pestello' in pz:
                riga += f'  | punta-colpo {math.dist(pz["pestello"], piu(MORTAIO, COLPO)):.1f}'
            if 'mestolo' in pz:
                riga += f'  | coppa sotto il brodo {CALDERONE[1] - pz["mestolo"][1]:.1f}, dal centro {math.dist((pz["mestolo"][0], pz["mestolo"][2]), (CALDERONE[0], CALDERONE[2])):.1f}'
            if 'boccetta' in pz:
                riga += f'  | bocca-becco {math.dist(pz["boccetta"], BECCO):.1f} (il giusto: {SOTTO_BECCO})'
            print(riga)


def scrivi_clip(nuove):
    base = json.loads(FILE.read_text(encoding='utf-8'))
    animatori = {i: a['name'] for i, a in next(a for a in base['animations'] if a['name'] == 'walk')['animators'].items()}
    file = {k: v for k, v in base.items() if k != 'animations'}
    file['name'] = 'base_laboratorio'
    file['animations'] = [animazione(nome, pose, fine, animatori) for nome, (pose, _, fine) in nuove.items()]
    with FILE_CLIP.open('w', encoding='utf-8', newline='') as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(file, indent='\t', sort_keys=True, ensure_ascii=False))


def modelli():
    return [pestello(), mestolo(), becco(), boccetta('vuota'), boccetta('mezza'), *(erbe(s) for s in STADI_ERBE)]


def con_le_ossa():
    return [soffietto(), boccetta('piena'), liquido(), bolle(), vapore(), gocce(False), gocce(True)]


def main():
    nuove = tutte()
    if '--misure' in sys.argv:
        misure(nuove)
        return
    for m in modelli():
        m.scrivi()
    for m, ossa, c in con_le_ossa():
        con_ossa(m, ossa, c)
    scrivi_clip(nuove)


if __name__ == '__main__':
    main()
