"""I modelli e le pose del lavoro a mano nella Fucina (SNZ-277, docs/MINIGIOCO_FABBRO.md §9 riga 6).

    python prova/genera_fucina.py            scrive i modelli in gioco/asset/modelli/ e le clip in base_fucina.bbmodel
    python prova/genera_fucina.py --misure   stampa prese, pieghe e che cosa vede la prima persona a ogni chiave, senza scrivere

I modelli, nelle unità del corpo (1/16 m prima della scala 0,75 della scena `visual`):
- `mod_martello_fabbro`: nella destra (origine nel pugno, la testa verso −Z, a due bocche: batte verso −Y o +Y); `socket_bocca` sulla bocca di −Y.
- `mod_pinza_fabbro`: nella sinistra; le ganasce verso −Z, `socket_pezzo` fra le ganasce, 7 unità dal pugno. Come stanno nel pugno: `GIRO_R`, `GIRO_L`.
- `mod_pezzo_<spada|arco|corazza|elmo>_<grezzo|rovente|paglia|temprato>`: il pezzo nei quattro stadi, con l'origine dove lo stringe la pinza
  (si monta su `socket_pezzo` senza giri) e il resto verso −Z, steso: largo in X, spesso in Y. `socket_colpo` è dove batte il martello.
  Grezzo, rovente e paglia fanno luce da sé (texture `_emissivo`); il temprato no.
- `mod_crogiolo_colata` (nella pinza, il becco a +X: si versa girando la pinza) e `mod_getto_colata` (il filo di metallo, dall'alto in giù).
- `mod_scintille_fucina`: 10 scintille, ognuna un osso; clip `burst` (colpo perfetto), `burst_small` (colpo buono) e `stream` (la mola).
- `mod_vapore_tempra`: 6 sbuffi, ognuno un osso; clip `steam` in ciclo.

Le clip del corpo stanno in `base_fucina.bbmodel` (lo scheletro di base_animazioni, nessun cubo): solo busto, testa e braccia, come la mappa.
Le braccia si ricavano coi conti di genera_spada.py (`film`), entro BendLimits. Solo libreria standard.
"""
from __future__ import annotations

import json
import math
import os
import sys

import genera_spada
from creature import FPS, ZERO, angolo, gira, gradi, matrice, meno, per, piu
from genera_ambienti import CARTELLA, T, Toppa, piastrelle, venature
from genera_arredi import Arredo
from genera_corsa import FILE
from genera_spada import CORPO, IMPUGNA, PUGNI, animazione, croce, film, gesto, posa, unitario

FILE_CLIP = FILE.parent / 'base_fucina.bbmodel'

# Come stanno gli attrezzi nel pugno: girati come la spada (−9,5° e 9,5° attorno a Y), ma col davanti abbassato verso le dita, di 40° il
# martello e di 60° la pinza: si lavora davanti al petto con l'avambraccio alto, e così il polso resta entro i suoi 60°. L'arco, nella sinistra,
# come lo tiene l'arciere.
GIRO_R, GIRO_L = (-88.0, 0.0, 0.0), (-60.0, 9.5, 0.0)
GIRO_MANO_R = (-40.0, -9.5, 0.0)     # la destra senza martello (mantice, colata, mola, corda): come prima prende la leva, la pinza, la corda
IMPUGNA_ARCO = IMPUGNA['l']
IMPUGNA_PINZA = tuple(gira(matrice(GIRO_L), v) for v in ((0.0, 0.0, -1.0), (0.0, -1.0, 0.0)))
IMPUGNA_MARTELLO = tuple(gira(matrice(GIRO_R), v) for v in ((0.0, 0.0, -1.0), (0.0, -1.0, 0.0)))
IMPUGNA_MANO_R = tuple(gira(matrice(GIRO_MANO_R), v) for v in ((0.0, 0.0, -1.0), (0.0, -1.0, 0.0)))
IMPUGNA['r'] = genera_spada.IMPUGNA['r'] = IMPUGNA_MANO_R
SOCKET_PEZZO = (0.0, 0.0, -7.0)
OCCHI = (0.0, 1.56 / 0.75 * 16, -0.27 / 0.75 * 16)          # la camera della prima persona (ThirdPersonCamera: Height + EyeUp, EyeForward)
CAMPO = 72.0                                                 # IndoorFov, in verticale

# ---- i colori --------------------------------------------------------------------------------------------------------------------

def hex_(c):
    return tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))


TONI = {
    'grezzo': [hex_(c) for c in ('#5a2f26', '#8f2f14', '#8f2f14', '#d4551c')],        # tegole 1, brace 1-2: rosso scuro, con la crosta
    'rovente': [hex_(c) for c in ('#d4551c', '#f07a24', '#f58a2c', '#ffa53a')],       # brace 2-3, fiamma 1-2
    'paglia': [hex_(c) for c in ('#dcab48', '#ffc65a', '#ffcf62', '#fff0b4')],        # oro 2, brace 4, fiamma 3-4
    'temprato': [hex_(c) for c in ('#5b606b', '#757b87', '#939aa5', '#b4bac3')],      # ferro chiaro 1-4
    'brunito': [hex_(c) for c in ('#48505f', '#565f6f', '#677182')],                  # ardesia 3-5: il codolo e i bordi del temprato
    'ferro': [hex_(c) for c in ('#1b1c22', '#2a2b33', '#3a3b45')],                    # dungeon, ferro
    'acciaio': [hex_(c) for c in ('#5b606b', '#757b87', '#939aa5')],
    'legno': [hex_(c) for c in ('#664229', '#8a5c39', '#9f6e45')],
    'argilla': [hex_(c) for c in ('#7c4a35', '#95593e', '#ad6c4b')],                  # terracotta 1-3
    'scintilla': [hex_(c) for c in ('#ffa53a', '#ffcf62', '#fff0b4')],
    'vapore': [hex_(c) for c in ('#dfe6e4', '#ebf0ee', '#f5f8f6')],
}
STADI = ('grezzo', 'rovente', 'paglia', 'temprato')
OGGETTI = ('spada', 'arco', 'corazza', 'elmo')


def toppa(toni, seme, lati=(1, 3)):
    return piastrelle(16, 16, toni, seme, 30, lati)


# ---- i modelli statici -----------------------------------------------------------------------------------------------------------

class Attrezzo(Arredo):
    """Un modello d'un gruppo solo. `tutto_acceso`: l'unica texture è quella che fa luce da sé."""

    def __init__(self, nome, toppe, accese=None, tutto_acceso=False):
        super().__init__(nome, toppe, accese)
        if tutto_acceso:
            _, tela, occupati = self.immagini[0]
            self.immagini[0] = (nome + '_emissivo', tela, occupati)

    def scatola(self, nome, da, a, materiali):
        self.cubo(nome, da, a, materiali)


def martello():
    m = Attrezzo('mod_martello_fabbro', {'legno': venature(16, 16, TONI['legno'], 2771), 'testa': toppa(TONI['acciaio'], 2772),
                                         'bocca': toppa(TONI['temprato'][1:], 2773)})
    m.scatola('manico', (-0.5, -0.5, -9), (0.5, 0.5, 1), 'legno')
    m.scatola('testa', (-1, -2.5, -11), (1, 2.5, -8), {'lati': 'testa', 'up': 'bocca', 'down': 'bocca'})
    m.socket('socket_bocca', (0, -2.5, -9.5))
    return m


def pinza():
    m = Attrezzo('mod_pinza_fabbro', {'ferro': toppa(TONI['ferro'], 2774), 'chiaro': toppa(TONI['acciaio'], 2775)})
    m.scatola('manico_su', (-0.5, 0, -4), (0.5, 1, 2), 'ferro')
    m.scatola('manico_giu', (-0.5, -1, -4), (0.5, 0, 1), 'ferro')
    m.scatola('perno', (-1, -1, -5), (1, 1, -4), 'chiaro')
    m.scatola('ganascia_su', (-0.5, 0.5, -8), (0.5, 1.5, -5), 'ferro')
    m.scatola('ganascia_giu', (-0.5, -1.5, -8), (0.5, -0.5, -5), 'ferro')
    m.socket('socket_pezzo', SOCKET_PEZZO)
    return m


# Le forme del pezzo: (nome del cubo, da, a, toppa) con 'pieno' il colore dello stadio e 'bordo' quello scuro del temprato.
FORME = {
    'spada': {
        'grezzo': [('lingotto', (-1, -0.5, -5), (1, 0.5, 1), 'pieno')],
        'rovente': [('barra', (-1, -0.5, -10), (1, 0.5, 1), 'pieno'), ('punta', (-0.5, -0.5, -11), (0.5, 0.5, -10), 'pieno')],
        'finita': [('codolo', (-0.5, -0.5, -2), (0.5, 0.5, 1), 'bordo'), ('lama', (-1, -0.5, -15), (1, 0.5, -2), 'pieno'),
                   ('punta', (-0.5, -0.5, -17), (0.5, 0.5, -15), 'pieno')],
    },
    'arco': {
        'grezzo': [('tondino', (-0.5, -0.5, -6), (0.5, 0.5, 1), 'pieno')],
        'rovente': [('lamina', (-1, -0.5, -9), (1, 0.5, 1), 'pieno')],
        'finita': [('lamina', (-1, -0.5, -11), (1, 0.5, 1), 'pieno'), ('ricciolo_alto', (-1, 0.5, -11), (1, 1.5, -10), 'bordo'),
                   ('ricciolo_basso', (-1, 0.5, 0), (1, 1.5, 1), 'bordo')],
    },
    'corazza': {
        'grezzo': [('lingotto', (-2, -0.5, -5), (2, 0.5, 1), 'pieno')],
        'rovente': [('piastra', (-3.5, -0.5, -7), (3.5, 0.5, 1), 'pieno')],
        'finita': [('piastra', (-4, -0.5, -8), (4, 0.5, 1), 'pieno'), ('scollo', (-3, 0.5, -9), (3, 1.5, -8), 'bordo'),
                   ('orlo_l', (-4, 0.5, -8), (-3, 1.5, 1), 'bordo'), ('orlo_r', (3, 0.5, -8), (4, 1.5, 1), 'bordo'),
                   ('costola', (-0.5, 0.5, -7), (0.5, 1.5, -4), 'pieno')]},
    'elmo': {
        'grezzo': [('lingotto', (-1.5, -0.5, -5), (1.5, 0.5, 1), 'pieno')],
        'rovente': [('disco', (-3, -0.5, -6), (3, 0.5, 0), 'pieno'), ('bombatura', (-2, 0.5, -5), (2, 1.5, -1), 'pieno'),
                    ('presa', (-0.5, -0.5, 0), (0.5, 0.5, 1), 'pieno')],
        'finita': [('falda', (-3.5, -0.5, -9.5), (3.5, 0.5, 0.5), 'bordo'), ('calotta', (-3, 0.5, -9), (3, 3.5, -3), 'pieno'),
                   ('cima', (-2, 3.5, -8), (2, 4.5, -4), 'pieno'), ('cresta', (-0.5, 4.5, -8.5), (0.5, 5.5, -3.5), 'bordo')]},
}


def colpo(stadio):
    """Dove batte il martello: a 4 unità dalle ganasce nella martellatura (grezzo e rovente), a 2,5 il ribattino (paglia e temprato)."""
    return (0, 0.5, -4) if stadio in ('grezzo', 'rovente') else (0, 0.5, -2.5)


def pezzo(oggetto, stadio, seme):
    acceso = stadio != 'temprato'
    pieno = toppa(TONI[stadio], seme)
    bordo = toppa(TONI['brunito'], seme + 1) if not acceso else toppa(TONI[stadio][:2], seme + 1)
    m = Attrezzo(f'mod_pezzo_{oggetto}_{stadio}', {'pieno': pieno, 'bordo': bordo}, tutto_acceso=acceso)
    forma = FORME[oggetto]['finita' if stadio in ('paglia', 'temprato') else stadio]
    for nome, da, a, quale in forma:
        m.scatola(nome, da, a, quale)
    m.socket('socket_colpo', colpo(stadio))
    return m


def crogiolo():
    m = Attrezzo('mod_crogiolo_colata', {'argilla': toppa(TONI['argilla'], 2776)}, accese={'metallo': toppa(TONI['rovente'], 2777)})
    m.scatola('corpo', (-2, -3, -4.5), (2, 1, -0.5), 'argilla')
    m.scatola('orlo_n', (-2.5, 0.5, -5), (2.5, 1.5, -4), 'argilla')
    m.scatola('orlo_s', (-2.5, 0.5, -1), (2.5, 1.5, 0), 'argilla')
    m.scatola('orlo_l', (-2.5, 0.5, -4), (-1.5, 1.5, -1), 'argilla')
    m.scatola('orlo_r', (1.5, 0.5, -4), (2.5, 1.5, -1), 'argilla')
    m.scatola('becco', (2.5, 0.5, -3), (3.5, 1.5, -2), 'argilla')
    m.cubo('metallo', (-1.5, 0.5, -4), (1.5, 1.5, -1), 'metallo')
    m.socket('socket_becco', (3.5, 1, -2.5))
    return m


def getto():
    m = Attrezzo('mod_getto_colata', {'getto': toppa(TONI['paglia'][1:] + TONI['rovente'][2:], 2778)}, tutto_acceso=True)
    m.scatola('filo', (-0.5, -8, -0.5), (0.5, 0, 0.5), 'getto')
    m.scatola('pozza', (-1, -9, -1), (1, -8, 1), 'getto')
    return m


# ---- i modelli con le ossa: scintille e vapore -----------------------------------------------------------------------------------

def con_ossa(m, ossa, clip):
    """Scrive `m` con l'osso `pezzo` e, sotto, un osso per ogni voce di `ossa` (nome -> (perno, cubi)); `clip`: nome -> (pose, fine)."""
    texture = []
    from genera_ambienti import scrivi_png
    for i, (nome, tela, _) in enumerate(m.immagini):
        scrivi_png(os.path.join(CARTELLA, nome + '.png'), tela)
        texture.append({'folder': '', 'height': tela.h, 'id': str(i), 'internal': True, 'name': nome + '.png', 'relative_path': nome + '.png',
                        'render_mode': 'emissive' if nome.endswith('_emissivo') else 'default', 'saved': True, 'uuid': m.uuid(nome + '.png'),
                        'uv_height': tela.h, 'uv_width': tela.w, 'visible': True, 'width': tela.w, 'wrap_mode': 'limited'})
    nomi = ['pezzo', *ossa]
    gruppi = [{'autouv': 0, 'color': 0, 'export': True, 'locked': False, 'name': n, 'origin': list(ossa[n][0]) if n in ossa else [0, 0, 0],
               'rotation': [0, 0, 0], 'uuid': m.uuid('osso/' + n), 'visibility': True} for n in nomi]
    per_nome = {c['name']: c['uuid'] for c in m.cubi}
    albero = [{'children': [{'children': [per_nome[c] for c in ossa[n][1]], 'uuid': m.uuid('osso/' + n)} for n in ossa], 'uuid': m.uuid('osso/pezzo')}]
    animatori = {m.uuid('osso/' + n): n for n in ossa}
    file = {'ai_agents': 'claude-code', 'ai_used': True, 'animations': [animazione(n, p, f, animatori) for n, (p, f) in clip.items()],
            'elements': m.cubi, 'groups': gruppi, 'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': m.nome,
            'outliner': albero, 'resolution': {'height': m.immagini[0][1].h, 'width': m.immagini[0][1].w}, 'textures': texture}
    with open(os.path.join(CARTELLA, m.nome + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(file, ensure_ascii=False, indent='\t', sort_keys=True))


G = 9.81 / (0.75 / 16) / FPS ** 2       # unità per campione, al quadrato
SCINTILLE = 10
RIPOSO_SCINTILLA = [((i % 4) - 1.5, 0.0, (i // 4) - 1.0) for i in range(SCINTILLE)]


def scintille():
    m = Attrezzo('mod_scintille_fucina', {'scintilla': toppa(TONI['scintilla'], 2779, (1, 2))}, tutto_acceso=True)
    ossa = {}
    for i, (x, y, z) in enumerate(RIPOSO_SCINTILLA):
        nome = f'scintilla_{i + 1}'
        m.scatola(nome + '_cubo', (x - 0.5, y - 0.5, z - 0.5), (x + 0.5, y + 0.5, z + 0.5), 'scintilla')
        ossa[nome] = ((x, y, z), [nome + '_cubo'])

    def volo(n, quante, forza, verso=None, apertura=math.pi):
        pose = []
        for k in range(n + 1):
            una = {}
            for i, (x0, _, z0) in enumerate(RIPOSO_SCINTILLA):
                if i >= quante:
                    una[f'scintilla_{i + 1}'] = {'position': (0.0, -3.0, 0.0)}      # sotto la superficie battuta: non si vede
                    continue
                a = (verso or 0.0) + apertura * ((i * 0.618) % 1.0 - 0.5) * 2
                v = forza * (0.55 + 0.45 * ((i * 0.37) % 1.0))
                su = forza * (0.9 + 0.5 * ((i * 0.53) % 1.0)) if verso is None else forza * 0.35 * ((i * 0.53) % 1.0)
                una[f'scintilla_{i + 1}'] = {'position': (math.sin(a) * v * k - x0 * min(1.0, k / 2), su * k - G * k * k / 2, -math.cos(a) * v * k - z0 * min(1.0, k / 2))}
            pose.append(una)
        return pose

    clip = {'burst': (volo(12, SCINTILLE, 1.0), 'hold'), 'burst_small': (volo(9, 5, 0.6), 'hold'),
            'stream': (volo(12, SCINTILLE, 1.3, verso=0.0, apertura=0.35), 'hold')}
    return m, ossa, clip


SBUFFI = [(-1.5, 0.0, 1.0, 2), (1.0, 0.5, -1.5, 3), (2.0, 1.0, 1.5, 2), (-2.0, 1.5, -2.0, 3), (0.0, 2.0, 0.0, 2), (0.5, 2.5, 2.5, 2)]


def vapore():
    m = Attrezzo('mod_vapore_tempra', {'vapore': toppa(TONI['vapore'], 2780, (2, 4))})
    ossa = {}
    for i, (x, y, z, lato) in enumerate(SBUFFI):
        nome = f'sbuffo_{i + 1}'
        mezzo = lato / 2
        m.scatola(nome + '_cubo', (x - mezzo, y, z - mezzo), (x + mezzo, y + lato, z + mezzo), 'vapore')
        ossa[nome] = ((x, y, z), [nome + '_cubo'])
    n = 45                                   # 1,5 s in ciclo
    pose = []
    for k in range(n + 1):
        una = {}
        for i, (x, _, z, _) in enumerate(SBUFFI):
            t = (k / n + i / len(SBUFFI)) % 1.0
            una[f'sbuffo_{i + 1}'] = {'position': (x * 0.8 * t, 14.0 * t, z * 0.8 * t - 2.0 * t)}
        pose.append(una)
    pose[-1] = pose[0]
    return m, ossa, {'steam': (pose, 'loop')}


# ---- le pose ---------------------------------------------------------------------------------------------------------------------
# Il corpo guarda −Z; le postazioni stanno davanti, alla portata delle braccia (dalla spalla al pugno ci sono 11 unità). Il busto si china di 8°.

BUSTO, TESTA = (-8.0, 0.0, 0.0), (-20.0, 0.0, 0.0)
LIBERO_L = (2, 0, -4), (14, 0), ZERO


def chino(busto=BUSTO, testa=TESTA):
    return posa(genera_spada.IN_PIEDI, busto, testa, LIBERO_L)


def lungo(v, quanto):
    return tuple(x * quanto for x in v)


def perpendicolare(f, lama):
    lama = unitario(lama)
    return unitario(meno(f, lungo(lama, sum(a * b for a, b in zip(f, lama)))))


def rollio(f0, lama, gradi_):
    """Il filo girato attorno alla lama: col becco del crogiolo a +X, i gradi positivi versano."""
    lama, f0 = unitario(lama), perpendicolare(f0, lama)
    lato = croce(lama, f0)
    a = math.radians(gradi_)
    return tuple(math.cos(a) * p + math.sin(a) * q for p, q in zip(f0, lato))


# Le postazioni (unità del corpo): dove si batte, dov'è il manico del mantice, la ruota della mola, l'acqua.
INCUDINE = (0.0, 21.0, -16.0)        # sul pezzo, sopra la tavola dell'incudine (alta 20)
MANTICE = (0.0, 26.5, -10.5)         # la punta della leva
MOLA = (3.0, 24.0, -10.5)            # la cima della ruota, girata verso chi lavora
ACQUA = 10.5                         # il pelo dell'acqua della vasca

LAMA_PINZA_INC = unitario((0.5, -0.03, -0.85))
PINZA_INC = meno(INCUDINE, lungo(LAMA_PINZA_INC, 7 + 4))            # il pugno sinistro: il colpo cade 4 unità oltre le ganasce
RIBATTINO = piu(PINZA_INC, lungo(LAMA_PINZA_INC, 7 + 2.5))           # il ribattino, 2,5 unità oltre le ganasce
FILO_GIU = (0.0, -1.0, 0.0)


def martello_a(colpo, lama, filo):
    """Il pugno destro, perché la bocca del martello stia su `colpo` con il manico verso `lama`."""
    lama, filo = unitario(lama), perpendicolare(filo, lama)
    return meno(colpo, piu(lungo(lama, 9.5), lungo(filo, 2.5)))


def battuta(n, impatto, alto, colpo, lama_su, filo_su, lama_giu):
    """La destra: dall'alto al colpo (a `impatto`), il rimbalzo e di nuovo in alto alla fine."""
    giu = (lama_giu, FILO_GIU)
    sopra = martello_a(colpo, lama_giu, FILO_GIU)
    rimbalzo = unitario(piu(lama_giu, (0.0, 0.35, 0.0)))
    return [(0, None, chino(), alto, (lama_su, filo_su)),
            (impatto - 1, 'parte', chino(), piu(alto, lungo(meno(sopra, alto), 0.55)), (unitario(piu(lama_su, lama_giu)), unitario(piu(filo_su, FILO_GIU)))),
            (impatto, 'dritta', chino(), sopra, giu),
            (impatto + 2, 'arriva', chino(), piu(sopra, (0.3, 1.2, 0.2)), (rimbalzo, FILO_GIU)),
            (n, 'dolce', chino(), alto, (lama_su, filo_su))]


def tenuta_l(n, pugno, lama, filo=FILO_GIU, scossa=None):
    chiavi = [(0, None, chino(), pugno, (lama, filo))]
    if scossa:
        chiavi += [(scossa, 'dolce', chino(), pugno, (lama, filo)), (scossa + 1, 'dritta', chino(), piu(pugno, (0, -0.3, 0)), (lama, filo))]
    chiavi.append((n, 'dolce', chino(), pugno, (lama, filo)))
    return chiavi


RIPOSO_R = (7.0, 17.5, -4.5), (unitario((0.0, -0.45, -1.0)), unitario((0.0, -1.0, 0.45)))     # il martello giù, accanto alla gamba


def ferma_r(n):
    return [(0, None, chino(), *RIPOSO_R), (n, 'dolce', chino(), *RIPOSO_R)]


def hammer(dove=INCUDINE):
    n = 15
    destra = battuta(n, 3, (4.5, 29.0, -6.0), dove, unitario((0.0, 0.95, -0.3)), unitario((0.0, 0.3, 0.95)), unitario((-0.2, -0.08, -0.98)))
    return n, destra, tenuta_l(n, PINZA_INC, LAMA_PINZA_INC, scossa=3)


def rivet(dove=RIBATTINO):
    n = 12
    destra = battuta(n, 2, (3.5, 26.5, -7.0), dove, unitario((-0.15, 0.5, -0.85)), unitario((0.0, -0.85, -0.5)), unitario((-0.2, -0.08, -0.98)))
    return n, destra, tenuta_l(n, PINZA_INC, LAMA_PINZA_INC, scossa=2)


def bellows():
    """Le due mani sulla punta della leva, la tirano giù e la lasciano risalire."""
    n = 12
    lama_su, lama_giu = unitario((0.0, -0.1, -1.0)), unitario((0.0, -0.5, -0.85))
    giu = piu(MANTICE, (0.0, -4.5, 0.6))

    def mano(dx):
        return [(0, None, chino((-6, 0, 0)), piu(MANTICE, (dx, 0, 0)), (lama_su, FILO_GIU)),
                (5, 'dolce', chino((-10, 0, 0)), piu(giu, (dx, 0, 0)), (lama_giu, perpendicolare(FILO_GIU, lama_giu))),
                (n, 'dolce', chino((-6, 0, 0)), piu(MANTICE, (dx, 0, 0)), (lama_su, FILO_GIU))]
    return n, mano(1.4), mano(-1.4)


def pour():
    """La pinza col crogiolo in due mani: la sinistra in fondo ai manici, la destra 3 unità più avanti; il crogiolo si gira di 95°."""
    n = 30
    lama = unitario((0.45, -0.25, -0.86))
    pugno_l = (-3.5, 23.5, -9.0)
    chiavi_l, chiavi_r = [], []
    for k, (i, andatura) in enumerate(((0, None), (10, 'dolce'), (20, 'dolce'), (n, 'dolce'))):
        f = rollio(FILO_GIU, lama, 95.0 * i / n)
        dove = piu(pugno_l, (0.0, -0.8 * i / n, 0.0))
        chiavi_l.append((i, andatura, chino(), dove, (lama, f)))
        chiavi_r.append((i, andatura, chino(), piu(dove, lungo(lama, 3.0)), (lama, f)))
    return n, chiavi_r, chiavi_l


def quench():
    """La sinistra porta il pezzo dalla vista (davanti agli occhi, per guardarne il colore) giù nell'acqua."""
    n = 18
    su, lama_su = (-3.5, 23.5, -9.5), unitario((0.45, -0.12, -0.88))
    giu, lama_giu = (-3.0, 21.5, -9.5), unitario((0.3, -0.55, -0.78))
    sinistra = [(0, None, chino(), su, (lama_su, perpendicolare(FILO_GIU, lama_su))),
                (n, 'dolce', chino((-11, 0, 0)), giu, (lama_giu, perpendicolare(FILO_GIU, lama_giu)))]
    destra = [(0, None, chino(), *RIPOSO_R), (n, 'dolce', chino((-11, 0, 0)), *RIPOSO_R)]
    return n, destra, sinistra


def grind():
    """Il pezzo steso di traverso sulla cima della mola: la sinistra con la pinza, la destra che preme sulla lama; un tratto da sinistra a destra."""
    n = 15
    lama = unitario((1.0, 0.0, -0.05))
    da, a = -2.0, 3.0
    sinistra, destra = [], []
    for i, andatura, s in ((0, None, da), (n, 'dolce', a)):
        pugno_l = (MOLA[0] - 3.0 - 7.0 + s, MOLA[1] + 0.5, MOLA[2])
        sinistra.append((i, andatura, chino(), pugno_l, (lama, FILO_GIU)))
        destra.append((i, andatura, chino(), (MOLA[0] + 3.0 + s, MOLA[1] + 1.5, MOLA[2] + 0.5), (unitario((-0.3, -1.0, -0.2)), unitario((0.0, 0.2, -1.0)))))
    return n, destra, sinistra


def string():
    """L'arco steso davanti, di traverso (la punta di sopra a destra, la corda verso il petto) nella sinistra; la destra tira la corda dalla
    presa fino alla punta."""
    n = 13
    pugno_l, lama_l, filo_l = (-1.5, 23.0, -10.0), unitario((1.0, 0.2, 0.05)), (0.0, 0.0, -1.0)
    sinistra = [(0, None, chino(), pugno_l, (lama_l, perpendicolare(filo_l, lama_l))), (n, 'dolce', chino(), pugno_l, (lama_l, perpendicolare(filo_l, lama_l)))]
    lama_r, filo_r = unitario((0.0, -0.3, -1.0)), (-1.0, 0.0, 0.0)
    destra = [(0, None, chino(), (1.5, 23.5, -6.5), (lama_r, filo_r)),
              (9, 'dolce', chino(), (8.5, 25.5, -6.5), (lama_r, filo_r)),
              (n, 'dolce', chino(), (7.5, 25.0, -6.5), (lama_r, filo_r))]
    return n, destra, sinistra


# Nome della clip -> (costruttore, come finisce, che cosa c'è in mano: (destra, sinistra, nella pinza), la postazione).
CLIP = {
    'forge_bellows': (bellows, 'once', (None, None, None), 'mantice'),
    'forge_pour': (pour, 'hold', (None, 'pinza', 'crogiolo'), 'crogiolo'),
    'forge_hammer': (hammer, 'hold', ('martello', 'pinza', 'pezzo'), 'incudine'),
    'forge_quench': (quench, 'hold', ('a riposo', 'pinza', 'pezzo'), 'vasca'),
    'forge_grind': (grind, 'once', (None, 'pinza', 'pezzo'), 'mola'),
    'forge_rivet': (rivet, 'hold', ('martello', 'pinza', 'corazza'), 'incudine'),
    'forge_string': (string, 'once', (None, 'arco', None), 'banco'),
}
QUANTO_R = {'forge_pour': (1.0, 0.8, 0.1), 'forge_bellows': (1.0, 4.0, 1.0), 'forge_grind': (1.0, 2.0, 1.0), 'forge_string': (1.0, 1.0, 0.5)}


POLSO = 0.04    # quanto costa un grado di polso, contro un'unità di pugno fuori posto


def polso_dritto(fai):
    """`fai` coi conti di genera_spada, ma col polso che costa: così il manico del martello resta in linea con l'avambraccio e lo muovono
    gomito e spalla."""
    vecchio = genera_spada.risolto

    def risolto(errore, v, giri=60):
        return vecchio(lambda w: [*errore(w), *(POLSO * x for x in w[5:8])], v, giri)
    genera_spada.risolto = risolto
    try:
        return fai()
    finally:
        genera_spada.risolto = vecchio


def clip(nome):
    costruttore, fine, (r, l, nella), _ = CLIP[nome]
    n, chiavi_r, chiavi_l = costruttore()
    prima = genera_spada.IMPUGNA['l']
    genera_spada.IMPUGNA['l'] = IMPUGNA_ARCO if l == 'arco' else IMPUGNA_PINZA
    try:
        sinistra, sbagli_l = film(chiavi_l, 'l', (1.0, 7.0, 3.0))
    finally:
        genera_spada.IMPUGNA['l'] = prima
    genera_spada.IMPUGNA['r'] = IMPUGNA_MARTELLO if r in ('martello', 'a riposo') else IMPUGNA_MANO_R
    if r == 'martello':
        # Il martello batte dove la pinza ha messo davvero il pezzo, al campione del colpo.
        impatto = chiavi_r[2][0]
        rp, op = in_mano(sinistra[impatto], 'l', GIRO_L)
        stadio = 'paglia' if nome == 'forge_rivet' else 'rovente'
        _, chiavi_r, _ = costruttore(piu(op, gira(rp, piu(SOCKET_PEZZO, colpo(stadio)))))
    if r == 'martello':
        destra, sbagli_r = polso_dritto(lambda: film(chiavi_r, 'r', QUANTO_R.get(nome, (1.0, 7.0, 3.0))))
    else:
        destra, sbagli_r = film(chiavi_r, 'r', QUANTO_R.get(nome, (1.0, 7.0, 3.0)))
    assert len(destra) == len(sinistra) == n + 1, (nome, len(destra), len(sinistra))
    return gesto((destra, 'r'), (sinistra, 'l')), destra, sinistra, sbagli_r, sbagli_l, fine


def tutte():
    fuori = {}
    for nome in CLIP:
        pose, destra, sinistra, sr, sl, fine = clip(nome)
        fuori[nome] = pose, destra, sinistra, sr, sl, fine
    fuori['forge_quench_lift'] = (fuori['forge_quench'][0][::-1], fuori['forge_quench'][1][::-1], fuori['forge_quench'][2][::-1], [], [], 'hold')
    return fuori


# ---- dove stanno gli attrezzi -------------------------------------------------------------------------------------------------------

def intera(p):
    return {**{o: {'rotation': ZERO} for o in CORPO.padri}, **p}


def in_mano(p, lato, giro):
    """(rotazione, origine) di ciò che sta nel pugno `lato` col giro `giro`, nel mondo del modello."""
    r, q = CORPO.mondo(intera(p))[f'hand_{lato}']
    return per(r, matrice(giro)), piu(q, gira(r, meno(PUGNI[lato], CORPO.perni[f'hand_{lato}'])))


GIRO_ARCO = genera_spada.CORPO.giro_arma['arma_l']


def attrezzi(p, nome):
    """Ciò che si vede in mano nella posa: nome del modello -> (rotazione, origine)."""
    r_, l_, nella = CLIP[nome.replace('_lift', '')][2]
    fuori = {}
    if r_ in ('martello', 'a riposo'):
        fuori['mod_martello_fabbro'] = in_mano(p, 'r', GIRO_R)
    if l_ == 'pinza':
        r, o = in_mano(p, 'l', GIRO_L)
        fuori['mod_pinza_fabbro'] = r, o
        dove = piu(o, gira(r, SOCKET_PEZZO))
        if nella == 'crogiolo':
            fuori['mod_crogiolo_colata'] = r, dove
        elif nella == 'corazza':
            fuori['mod_pezzo_corazza_rovente'] = r, dove
        elif nella == 'pezzo':
            fuori['mod_pezzo_spada_' + ('temprato' if nome == 'forge_grind' else 'paglia' if 'quench' in nome else 'rovente')] = r, dove
    if l_ == 'arco':
        fuori['mod_arco_corto'] = in_mano(p, 'l', GIRO_ARCO)
    return fuori


def punti_visti(p, nome):
    """I punti che la prima persona deve vedere: i due pugni e il punto di lavoro degli attrezzi."""
    m = CORPO.mondo(intera(p))
    punti = {f'pugno {lato}': piu(m[f'hand_{lato}'][1], gira(m[f'hand_{lato}'][0], meno(PUGNI[lato], CORPO.perni[f'hand_{lato}']))) for lato in 'lr'}
    for modello, (r, o) in attrezzi(p, nome).items():
        if modello == 'mod_martello_fabbro':
            bocche = [piu(o, gira(r, (0, y, -9.5))) for y in (-2.5, 2.5)]
            punti['bocca del martello'] = min(bocche, key=lambda v: v[1])
        elif modello.startswith('mod_pezzo') or modello == 'mod_crogiolo_colata':
            punti['pezzo'] = piu(o, gira(r, (0, 0, -4)))
        elif modello == 'mod_arco_corto':
            punti['punta di sopra'] = piu(o, gira(r, (0, 0, -12)))
    return punti


def sguardo(punti, avanti=None):
    """Il verso della camera (senza, quello che tiene al centro i punti) e, per ogni punto, quanto ne sta in su e di lato, in gradi."""
    if avanti is None:
        versi = [unitario(meno(v, OCCHI)) for v in punti.values()]
        avanti = unitario(tuple(sum(v[i] for v in versi) for i in range(3)))
    destra = unitario(croce(avanti, (0.0, 1.0, 0.0)))
    su = croce(destra, avanti)
    fuori = {}
    for k, v in punti.items():
        d = unitario(meno(v, OCCHI))
        f = sum(a * b for a, b in zip(d, avanti))
        fuori[k] = (math.degrees(math.atan2(sum(a * b for a, b in zip(d, su)), f)), math.degrees(math.atan2(sum(a * b for a, b in zip(d, destra)), f)))
    return avanti, fuori


def camera(pose, nome):
    """Una camera ferma per tutta la clip: guarda il centro dei pugni e del pezzo, su tutti i campioni."""
    versi = [unitario(meno(v, OCCHI)) for p in pose for k, v in punti_visti(p, nome).items() if k != 'bocca del martello']
    return unitario(tuple(sum(v[i] for v in versi) for i in range(3)))


def beccheggio(v):
    return math.degrees(math.asin(v[1])), math.degrees(math.atan2(-v[0], -v[2]))


# ---- le misure e la scrittura -------------------------------------------------------------------------------------------------------

LIMITI = (('torso', 15), ('head', 30), ('hand_l', 60), ('hand_r', 60), ('upper_arm_l', 90), ('upper_arm_r', 90), ('forearm_l', 90), ('forearm_r', 90))


def misure(nuove):
    for nome, (pose, _, _, sr, sl, fine) in nuove.items():
        print(f'{nome} {(len(pose) - 1) / FPS:.3f} s, {fine}')
        for lato, sbagli in (('r', sr), ('l', sl)):
            for s in sbagli:
                print(f'    {lato} chiave al campione %d: pugno a %.2f, lama a %.1f°, filo a %.1f° (%d)' % s)
        print('   ', '  '.join(f'{o} {max(angolo(p[o]["rotation"]) for p in pose):.0f}°' + (' OLTRE' if max(angolo(p[o]['rotation']) for p in pose) > lim else '')
                              for o, lim in LIMITI))
        avanti = camera(pose, nome)
        b, g = beccheggio(avanti)
        print(f'    camera ferma: {b:.0f}° in su, {g:.0f}° a sinistra; dagli occhi, (in su, a destra) in gradi')
        for i in sorted({0, (len(pose) - 1) // 2, len(pose) - 1, *(s[0] for s in sr)}):
            punti = punti_visti(pose[i], nome)
            _, fuori = sguardo(punti, avanti)
            dentro = all(abs(v) <= CAMPO / 2 - 4 and abs(h) <= 48 for k, (v, h) in fuori.items() if k != 'bocca del martello')
            riga = f'    {i:2d}:' + ('' if dentro else ' FUORI') + ' ' + '  '.join(f'{k} ({v:.0f}, {h:.0f})' for k, (v, h) in fuori.items())
            pezzi = {m: (r, o) for m, (r, o) in attrezzi(pose[i], nome).items() if m.startswith('mod_pezzo')}
            if 'bocca del martello' in punti and pezzi:
                (m, (r, o)), = pezzi.items()
                dove = piu(o, gira(r, colpo(m.split('_')[3])))
                rm, om = attrezzi(pose[i], nome)['mod_martello_fabbro']
                mondo = CORPO.mondo(intera(pose[i]))
                avambraccio = unitario(meno(mondo['hand_r'][1], mondo['forearm_r'][1]))
                manico = gira(rm, (0.0, 0.0, -1.0))
                riga += f'  | manico-avambraccio {math.degrees(math.acos(max(-1.0, min(1.0, sum(a * b for a, b in zip(avambraccio, manico)))))):.0f}°'
                riga += f'  | bocca-colpo {math.dist(punti["bocca del martello"], dove):.1f}, il pezzo pende {math.degrees(math.acos(gira(r, (0, 1, 0))[1])):.0f}°'
            print(riga)


def scrivi_clip(nuove):
    base = json.loads(FILE.read_text(encoding='utf-8'))
    animatori = {i: a['name'] for i, a in next(a for a in base['animations'] if a['name'] == 'walk')['animators'].items()}
    file = {k: v for k, v in base.items() if k != 'animations'}
    file['name'] = 'base_fucina'
    file['animations'] = [animazione(nome, pose, fine, animatori) for nome, (pose, _, _, _, _, fine) in nuove.items()]
    with FILE_CLIP.open('w', encoding='utf-8', newline='') as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(file, indent='\t', sort_keys=True, ensure_ascii=False))


def modelli():
    fuori = [martello(), pinza(), crogiolo(), getto()]
    seme = 2800
    for oggetto in OGGETTI:
        for stadio in STADI:
            fuori.append(pezzo(oggetto, stadio, seme))
            seme += 2
    return fuori


def main():
    nuove = tutte()
    if '--misure' in sys.argv:
        misure(nuove)
        return
    for m in modelli():
        m.scrivi()
    for m, ossa, c in (scintille(), vapore()):
        con_ossa(m, ossa, c)
    scrivi_clip(nuove)


if __name__ == '__main__':
    main()
