"""Le prime abilità di classe (SNZ-303, docs/ABILITA_CLASSE.md §9 riga G): clip, frecce, ghiaccio, effetti e icone.

    python prova/genera_abilita.py              riscrive tutto: le clip in base_animazioni.bbmodel, i modelli, gli effetti e le icone
    python prova/genera_abilita.py --misure     stampa pieghe, istanti e quanto un pezzo entra in un altro, senza scrivere

Le clip, nello scheletro comune (gioco/asset/modelli/base_animazioni.bbmodel), sul posto come tutti i colpi: il corpo lo sposta il codice.
- `leap_guard` (1,0 s, si ferma sull'ultima posa): il Balzo del protettore. Si accuccia dietro lo scudo (0,167 s), **si stacca a 0,2 s**, vola
  raccolto con lo scudo davanti, **tocca terra a 0,7 s** (0,5 s di volo), si schiaccia sull'impatto (0,8 s) e a 1,0 s è in guardia con lo scudo
  alzato, nella posa di `shield_hold`: la protezione dura 4 s a scudo alzato.
- `whirlwind` (1,0 s, si ferma sull'ultima posa): il Turbine. Si carica girando a destra (0,1 s), poi due giri interi verso la sinistra, la spada
  tesa in orizzontale a destra e lo scudo stretto al petto, e torna a guardare avanti a 1,0 s. Gira il bacino, e tutto il corpo con lui: i piedi
  ruotano sul posto. Gli istanti in cui la lama passa davanti li stampa `--misure`.
- `bow_nock` (0,6 s, si ferma sull'ultima posa): l'arciere incocca la freccia speciale. Comincia e finisce nella posa in cui finisce `bow_ready`
  (di fianco, la freccia sotto il mento): la mano destra torna alla faretra (0,23 s), sfila la freccia (0,31 s) e la rimette sulla corda.
  È una clip `bow_`, coi suoi limiti di piega.

I modelli, in gioco/asset/modelli/: `mod_freccia_fuoco` e `mod_freccia_ghiaccio` (le frecce incoccate e in volo: origine sulla cocca, punta
verso −Z), `mod_ghiaccio_piedi` e `mod_ghiaccio_scaglie` (il ghiaccio del congelato: ai piedi e sul corpo; i suoi pezzi sono quelli dei
distruttibili, SNZ-244, coi colori del modello), e le sette icone `icona_*`, figure piatte viste di fronte (da −Z) che `strumenti/icone`
disegna come quelle degli oggetti.

Gli effetti, in gioco/asset/effetti/abilita_*.tres: MultiMesh di cubetti per lo shader `cubetti_mossa.tres`, come quelli del Re dei Lumi
(prova/effetti_re.py dice che cosa sta in ogni valore). Solo libreria standard.
"""
from __future__ import annotations

import argparse
import itertools
import json
import math
import os
import random

from creature import FPS, ZERO, angolo, gira, matrice, meno, mischia, piu
from genera_corsa import FILE
from genera_spada import CORPO, animazione, film, posa, unitario
from genera_spada import CHIUSO
from genera_classi import SPADA
from genera_scudo import CORPO_NUDO
from genera_scudo import BUSTO, GUARDIA_L, PRONTA, SPALLA_L, TESTA, filo_di
import genera_arco as arco
import genera_scudo as scudo

GIOCO = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gioco')
MODELLI = os.path.join(GIOCO, 'asset', 'modelli')
EFFETTI = os.path.join(GIOCO, 'asset', 'effetti')
K = 0.75 / 16       # i metri di un'unità del corpo, nella scena (scala 0,75)

# ==== le clip ====================================================================================================================

PERNO = CORPO.perni['pelvis']
SCUDO = (GUARDIA_L[:3], GUARDIA_L[3:5], GUARDIA_L[5:])


def col_bacino(bacino, punto_):
    """Un punto dato col corpo dritto, dove sta col bacino spostato e girato."""
    return piu(piu(PERNO, bacino[:3]), gira(matrice(bacino[3:]), meno(punto_, PERNO)))


def lama_col_bacino(bacino, verso):
    return unitario(gira(matrice(bacino[3:]), verso))


def guardia(campione, andatura, bacino, piedi, busto=ZERO, testa=ZERO, spada=PRONTA, alza=None):
    """Una chiave del balzo: lo scudo nella guardia di `shield_hold`, la spada pronta; il bacino porta con sé busto, braccia e spada. `alza`
    sposta lo scudo dalla guardia, nel busto: accucciati, la mano dello scudo resterebbe nella coscia."""
    busto, testa, sinistro = piu(BUSTO, busto), piu(TESTA, testa), SCUDO
    if alza:
        c = posa(bacino, busto, testa, SCUDO, piedi, spalla_l=SPALLA_L)
        v = scudo.scudo_a(c, GUARDIA_L, col_bacino(bacino, piu(scudo.CENTRO_GUARDIA, alza)), lama_col_bacino(bacino, scudo.FACCIA_GUARDIA))
        sinistro = (v[:3], v[3:5], v[5:])
    c = posa(bacino, busto, testa, sinistro, piedi, spalla_l=SPALLA_L)
    pugno, lama = spada
    lama = lama_col_bacino(bacino, lama)
    return campione, andatura, c, col_bacino(bacino, pugno), (lama, filo_di(lama))


ALTO = (0.0, 3.5, -2.0)    # lo scudo più su e più avanti: accucciati, in volo e nell'impatto la mano resterebbe nella coscia


STACCO, TOCCA = 6, 21      # i campioni: si stacca a 0,2 s, tocca terra a 0,7 s


def balzo():
    """`leap_guard`, 30 campioni. I piedi: (x, quanto è alta la suola, z, gradi in x, gradi in y) dal riposo."""
    pari = (-0.6, 0, -1.6, 0, 6), (0.6, 0, 1.2, 0, -8)
    return [
        guardia(0, None, (0, -0.5, 0, 0, 0, 0), pari),
        guardia(5, 'dolce', (0, -3.4, 0.6, -6, 0, 0), ((-1.0, 0, -1.4, 0, 8), (0.8, 0, 1.6, 0, -10)), (-1.5, 0, 0), (6, 0, 0), alza=ALTO),
        guardia(STACCO, 'parte', (0, -0.6, 0.2, -6, 0, 0), ((-0.8, 0.6, -1.8, 0, 6), (0.6, 0.3, 1.6, -20, -8)), (-1.5, 0, 0), (5, 0, 0), alza=ALTO),
        guardia(12, 'arriva', (0, 0, 0, -5, 0, 0), ((-0.6, 2.6, -4.4, 16, 6), (0.6, 2.4, 3.2, -14, -8)), (-1, 0, 0), (3, 0, 0), alza=ALTO),
        guardia(18, 'dolce', (0, 0, 0, -3, 0, 0), ((-0.7, 1.4, -3.2, 6, 6), (0.7, 1.0, 2.2, -4, -8)), (0, 0, 0), (1, 0, 0), alza=ALTO),
        guardia(TOCCA, 'parte', (0, -1.0, 0, -3, 0, 0), ((-1.2, 0, -2.6, 0, 8), (1.0, 0, 2.4, 0, -10)), alza=ALTO),
        guardia(24, 'arriva', (0, -3.4, 0.4, -6, 0, 0), ((-1.2, 0, -2.6, 0, 8), (1.0, 0, 2.4, 0, -10)), (-1.5, 0, 0), (6, 0, 0), alza=ALTO),
        guardia(27, 'dolce', (0, -1.8, 0.2, -3, 0, 0), ((-0.8, 0, -2.2, 0, 8), (0.8, 0, 1.8, 0, -10)), alza=ALTO),
        guardia(30, 'dolce', (0, -0.5, 0, 0, 0, 0), pari)]  # torna alla guardia da cui è partito


# Il turbine (pugni bassi e larghi: lo spallaccio destro resta fuori dalla testa): la spada tesa a destra, il filo in avanti (verso dove va girando a sinistra), lo scudo stretto al petto.
TESA = (15.0, 21.0, -3.0), unitario((1.0, 0.05, -0.32))
CARICA_T = (14.5, 22.5, 2.5), unitario((0.85, 0.15, 0.5))
CHIUSA = (9.0, 16.0, -6.0), unitario((-0.1, 0.25, -1.0))
PARTENZA = (9.8, 20.0, -6.5), PRONTA[1]    # la guardia di partenza col pugno più in fuori e in alto, e il busto non girato: il braccio resta fuori dal petto
GIRI = ((0, 0.0), (3, -32.0), (6, 40.0), (24, 680.0), (27, 712.0), (30, 720.0))     # campione, gradi del bacino attorno a Y


def giro_a(i):
    """I gradi del bacino al campione `i`: lenti a caricare, poi due giri quasi a passo costante, e si frena."""
    for (a, ga), (b, gb) in zip(GIRI, GIRI[1:]):
        if a <= i <= b:
            t = (i - a) / (b - a)
            curva = {0: lambda s: s * s * (3 - 2 * s), 1: lambda s: s * s, 2: lambda s: s, 3: lambda s: 1 - (1 - s) ** 2, 4: lambda s: s * s * (3 - 2 * s)}
            return ga + (gb - ga) * curva[min(4, GIRI.index((a, ga)))](t)
    return GIRI[-1][1]


def turbine():
    """`whirlwind`, 30 campioni: le chiavi col corpo che guarda avanti; il giro lo aggiunge `gira_turbine`."""
    largo = (-1.2, 0, -1.0, 0, 10), (1.2, 0, 1.0, 0, -10)

    def c(campione, andatura, bacino, busto, testa, spada):
        pugno, lama = spada
        cc = posa(bacino, busto, testa, CHIUSO, largo)
        return campione, andatura, cc, col_bacino(bacino, pugno), (lama_col_bacino(bacino, lama), filo_di(lama_col_bacino(bacino, lama)))
    return [
        c(0, None, (0, -0.5, 0, 0, 0, 0), (-2, 0, 0), (2, 8, 0), PARTENZA),
        c(3, 'arriva', (0, -1.8, 0, 0, 0, 0), (-5, -12, 3), (2, 2, 0), CARICA_T),
        c(6, 'dolce', (0, -2.0, 0, 0, 0, 0), (-5, 6, -8), (2, -6, 4), TESA),
        c(24, 'dritta', (0, -2.0, 0, 0, 0, 0), (-5, 6, -8), (2, -6, 4), TESA),
        c(27, 'arriva', (0, -1.6, 0, 0, 0, 0), (-3, 2, -4), (2, 0, 2), TESA),
        c(30, 'dolce', (0, -0.8, 0, 0, 0, 0), (-2, -6, 0), (2, 8, 0), CHIUSA)]


LARGHI = (3.7, 1.0)     # x e z del piede destro, girato col corpo; il sinistro allo specchio, (−3,7; −1)
OGNI = 90.0             # ogni quanti gradi di giro un piede fa un passo: i due a turno, il destro mezzo passo dopo
SCARTO = {'l': 45.0, 'r': 0.0}
PASSO_DA = 0.5          # a che punto dei suoi gradi il passo comincia


def passo(giro, lato):
    """Quanto è girato attorno a Y il posto di un piede, e quanto è alzato, coi gradi del corpo: fermo a terra mentre il corpo gira, poi un
    passo che lo raggiunge e lo passa. Fra il piede e il bacino ci sono al più 45°."""
    if giro <= 0:      # caricando, i piedi restano dove sono
        return 0.0, 0.0
    u = (giro + SCARTO[lato]) / OGNI
    n = math.floor(u)
    f = u - n
    if f < PASSO_DA:
        return OGNI * n, 0.0
    t = (f - PASSO_DA) / (1 - PASSO_DA)
    return OGNI * n + OGNI * t * t * (3 - 2 * t), 1.6 * math.sin(math.pi * t)


def gira_turbine(pose):
    """Il bacino, e con lui busto, braccia e testa, gira attorno a Y dei gradi di `giro_a`. I piedi non scivolano: restano piantati mentre il
    corpo gira e lo seguono a passi, a turno, uno ogni 90° di giro."""
    fuori = []
    for i, p in enumerate(pose):
        giro = giro_a(i)
        x, y, z = p['pelvis']['rotation']
        una = {**p, 'pelvis': {**p['pelvis'], 'rotation': (x, y + giro, z)}}
        for lato, segno, gy in (('l', -1, 10.0), ('r', 1, -10.0)):
            dove, alto = passo(giro, lato)
            dx, _, dz = gira(matrice((0, dove, 0)), (segno * LARGHI[0], 0.0, segno * LARGHI[1]))
            for pezzo, g in zip(('thigh', 'shin', 'foot'), CORPO.gamba(una, lato, (dx - segno * 2.5, alto, dz, 0.0, dove + gy))):
                una[f'{pezzo}_{lato}'] = {'rotation': g}
        fuori.append(una)
    return fuori


def incocca():
    """`bow_nock`, 18 campioni: dalla posa in cui finisce `bow_ready` la mano destra torna alla faretra, sfila la freccia speciale e la rimette
    sotto il mento. Il corpo e il braccio dell'arco restano fermi."""
    n = 18
    fermo = arco.corpo(1.0)

    def destro(t, p, pose):
        return arco.curva([(0.0, arco.LINEA_DA), (0.15, piu(arco.LINEA_DA, (1.5, 2.0, 2.5))), (0.38, arco.nel_busto(p, arco.FARETRA)),
                           (0.52, arco.nel_busto(p, arco.SFILA)), (0.78, piu(arco.LINEA_DA, (1.0, 1.5, 1.5))), (1.0, arco.LINEA_DA)], t)

    def riccio(t):
        return arco.RICCIO - (arco.RICCIO - 50.0) * math.sin(math.pi * min(1.0, max(0.0, (t - 0.05) / 0.85)))
    pose = arco.film(n, lambda t: fermo, {'l': lambda t, p, q: arco.TESO_L, 'r': destro}, {'l': lambda t: 0.0, 'r': riccio},
                     verso=lambda t: arco.GOMITO_R if t < 0.1 or t > 0.75 else None)
    return pose


def clip():
    """Nome -> (una posa per campione, come finisce)."""
    leap, _ = film(balzo(), 'r', (1.0, 7.0, 3.0))
    giro, _ = film(turbine(), 'r', (1.0, 7.0, 3.0))
    return {'leap_guard': (leap, 'hold'), 'whirlwind': (gira_turbine(giro), 'hold'), 'bow_nock': (incocca(), 'hold')}


LIMITI = {'torso': 15, 'head': 30, 'hand_l': 60, 'hand_r': 60}
LIMITI_ARCO = {'torso': 30, 'head': 60, 'hand_l': 60, 'hand_r': 60, 'upper_arm_l': 150, 'upper_arm_r': 150, 'forearm_l': 150, 'forearm_r': 150}


def punta_spada(p):
    """Dove sta la punta della lama, in unità del modello."""
    con = {**p, 'arma_r': {'rotation': SPADA}}
    q = CORPO.mondo(con)['arma_r'][1]
    return max((v for _, _, otto in CORPO.vertici(con, lambda o: o == 'arma_r') for v in otto), key=lambda v: math.dist(v, q))


def suola(p):
    """Quanto sta alto da terra il punto più basso dei piedi del corpo nudo, in unità."""
    m = CORPO.mondo(p)
    basso = 1e9
    for o, c in CORPO_NUDO:
        if o.startswith('foot'):
            r, q = m[o]
            for v in itertools.product(*zip(c['from'], c['to'])):
                basso = min(basso, piu(q, gira(r, meno(v, CORPO.perni[o])))[1])
    return basso


def misure(nuove):
    oltre = []
    for nome, (pose, _) in nuove.items():
        limiti = LIMITI_ARCO if nome.startswith('bow_') else LIMITI
        ossa = [o for o in pose[0] if o != 'pelvis' and 'rotation' in pose[0][o]]
        pieghe = {o: max(angolo(p[o]['rotation']) for p in pose) for o in ossa}
        troppo = [o for o, v in pieghe.items() if v > limiti.get(o, 90) + 0.01]
        oltre += troppo
        print(f'{nome}: {(len(pose) - 1) / FPS:.3f} s, pieghe ' + ', '.join(f'{o} {v:.0f}°' for o, v in pieghe.items()) + (f'  OLTRE: {troppo}' if troppo else ''))
        suole = [suola(p) for p in pose]
        print('    suole da terra: ' + ' '.join(f'{v:.1f}' for v in suole))
        peggio = {}
        for i, p in enumerate(pose):
            if nome.startswith('bow_'):
                prove = (('avambracci e mani nel corpo', ('forearm_l', 'hand_l', 'forearm_r', 'hand_r'), (*arco.CORPO_ARMI, 'shin_l', 'shin_r')),
                         ('braccia nel busto', ('upper_arm_l', 'upper_arm_r'), ('torso',)))
                fatti = {che: arco.entra(p, chi, dove, 0.5) for che, chi, dove in prove}
            else:
                prove = (('braccio e scudo nel corpo', ('upper_arm_l', 'forearm_l', 'hand_l'), ('torso', 'head', 'pelvis', 'thigh_l', 'thigh_r')),
                         ('braccio della spada nel corpo', ('upper_arm_r', 'forearm_r', 'hand_r'), ('torso', 'head', 'pelvis', 'thigh_l', 'thigh_r')),
                         ('le gambe fra loro', ('thigh_l', 'shin_l', 'foot_l'), ('thigh_r', 'shin_r', 'foot_r')),
                         ('la spada nel corpo e nel braccio dello scudo', ('arma_r',), ('torso', 'head', 'pelvis', 'thigh_l', 'thigh_r', 'shin_l', 'shin_r', 'upper_arm_l', 'forearm_l', 'hand_l')))
                fatti = {che: scudo.entra(p, chi, dove) for che, chi, dove in prove}
            for che, dentro in fatti.items():
                for pezzo, (quanto, altro) in dentro.items():
                    if quanto > peggio.get(che, (0.0,))[0]:
                        peggio[che] = (quanto, pezzo, altro, i)
        for che, q in peggio.items():
            print(f'    {che}: {q[0]:.2f} unità, {q[1]} in {q[2]} al campione {q[3]}')
        if nome == 'whirlwind':
            davanti = []
            for i in range(1, len(pose)):
                a, b = punta_spada(pose[i - 1]), punta_spada(pose[i])
                if math.atan2(a[0], -a[2]) < 0 <= math.atan2(b[0], -b[2]) or math.atan2(a[0], -a[2]) > 0 >= math.atan2(b[0], -b[2]):
                    if b[2] < 0:
                        davanti.append(i / FPS)
            raggio = max(math.hypot(punta_spada(p)[0], punta_spada(p)[2]) for p in pose)
            print(f'    la lama passa davanti a {", ".join(f"{t:.2f} s" for t in davanti)}; la punta al più a {raggio * K:.2f} m dal centro')
    return oltre


def scrivi_clip(nuove):
    modello = json.loads(FILE.read_text(encoding='utf-8'))
    animatori = {i: a['name'] for i, a in next(a for a in modello['animations'] if a['name'] == 'walk')['animators'].items()}
    dove = {a['name']: i for i, a in enumerate(modello['animations'])}
    for nome, (pose, fine) in nuove.items():
        una = animazione(nome, pose, fine, animatori)
        if nome in dove:
            modello['animations'][dove[nome]] = una
        else:
            modello['animations'].append(una)
    with FILE.open('w', encoding='utf-8', newline='') as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent='\t', sort_keys=True, ensure_ascii=False))


# ==== i colori ==================================================================================================================

with open(os.path.join(MODELLI, 'tavolozza.json'), encoding='utf-8') as _f:
    TAVOLOZZA = {c['color'] for c in json.load(_f)['colors']}


def toni(*esadecimali):
    """Colori della tavolozza comune, dal più scuro al più chiaro: uno che non c'è è un errore qui, prima che lo dica verifica_modelli."""
    for c in esadecimali:
        assert c in TAVOLOZZA, f'{c} non è nella tavolozza'
    return [tuple(int(c[k:k + 2], 16) for k in (1, 3, 5)) for c in esadecimali]


FERRO = toni('#5b606b', '#757b87', '#939aa5', '#b4bac3')                   # città, ferro chiaro
ROSSO = toni('#6e2a2a', '#8a3634', '#a2443d')                              # città, tenda rossa: lo scudo del guerriero
ORO = toni('#b5832c', '#dcab48', '#f3cd74')                                # città, oro
LEGNO = toni('#664229', '#8a5c39', '#9f6e45', '#b18051', '#c39362')        # campo base, legno
SCURO = toni('#3a2a22', '#4a362b', '#5a4436')                              # dungeon, legno scuro
LINO = toni('#cdb99a', '#ddcbad', '#ebdcc1')                               # campo base, lino
BRACE = toni('#8f2f14', '#d4551c', '#f58a2c', '#ffc65a')                   # montagna, brace
FIAMMA = toni('#f07a24', '#ffa53a', '#ffcf62', '#fff0b4')                  # dungeon, fiamma
FUOCO = BRACE[:2] + FIAMMA                                                 # dal rosso cupo al bianco caldo
GHIACCIO = toni('#2f6fa8', '#4a9bd0', '#7cc3ea', '#c8ecff')                # regione, minerale
NEVE = toni('#c3ccd6', '#d9e0e5', '#eceff0', '#f8f6f1')                    # montagna, neve
GELO = GHIACCIO + NEVE[2:]

# ==== i modelli ===================================================================================================================

def macchie(w, h, colori, seme, quante=None, lati=(1, 3)):
    from genera_ambienti import piastrelle
    return piastrelle(w, h, colori, seme, quante or w * h // 6, lati)


def freccia(nome, penne, punta):
    """Una freccia lunga 23 unità (1,08 m a scala 0,75, come `arrow.tscn`): l'origine sulla cocca, la punta verso −Z. Le penne sono due
    croci di cubi che non si sovrappongono, l'asta è di un'unità. `punta(m)` mette la punta e ciò che ha attorno."""
    from genera_arredi import Arredo
    toppe, accese = penne
    m = Arredo(nome, toppe, accese)
    m.sc('cocca', -0.5, -0.5, -1, 1, 1, 1, 'cocca')
    m.sc('penna_alta', -0.5, -1.5, -5, 1, 3, 4, ('penne', 0, 0))     # la fascia colorata è la seconda unità dalla cocca
    m.sc('penna_l', -1.5, -0.5, -5, 1, 1, 4, ('penne', 0, 0))
    m.sc('penna_r', 0.5, -0.5, -5, 1, 1, 4, ('penne', 0, 0))
    m.sc('asta', -0.5, -0.5, -19, 1, 1, 14, 'legno')
    punta(m)
    return m


def freccia_fuoco():
    """`fire_arrow`: la punta di ferro larga, avvolta dietro da una stoppa che brucia, e le fiammelle che salgono; penne con la fascia rossa."""
    from genera_ambienti import Toppa
    penne = macchie(16, 16, LINO, 3031)
    penne.rett(1, 0, 1, 16, ROSSO[1])
    toppe = {'cocca': macchie(16, 16, SCURO, 3032), 'penne': penne, 'legno': macchie(16, 16, LEGNO[1:4], 3033), 'ferro': macchie(16, 16, FERRO, 3034)}
    accese = {'stoppa': macchie(16, 16, BRACE, 3035), 'fuoco': macchie(16, 16, FIAMMA, 3036)}

    def punta(m):
        m.sc('punta', -1, -0.5, -22, 2, 1, 3, 'ferro')
        m.sc('punta_cima', -0.5, -0.5, -23, 1, 1, 1, 'ferro')
        m.sc('stoppa', -1, -1, -18.5, 2, 2, 3, 'stoppa')
        m.sc('fiamma', -0.5, 1, -18.5, 1, 2, 1, 'fuoco')
        m.sc('fiamma_alta', -0.5, 3, -18, 1, 1, 1, 'fuoco')
        m.sc('fiamma_l', -1.5, 0.5, -17.5, 1, 1, 1, 'fuoco')
        m.sc('fiamma_r', 0.5, 1, -17, 1, 1, 1, 'fuoco')
        m.sc('fiamma_dietro', -0.5, 1, -16, 1, 1, 1, 'fuoco')
    return freccia('mod_freccia_fuoco', (toppe, accese), punta)


def freccia_ghiaccio():
    """`frost_arrow`: la punta è un cristallo azzurro, girato di 45° attorno all'asta, con due schegge di brina che tornano indietro; penne
    con la fascia azzurra."""
    penne = macchie(16, 16, LINO, 3041)
    penne.rett(1, 0, 1, 16, GHIACCIO[1])
    toppe = {'cocca': macchie(16, 16, SCURO, 3042), 'penne': penne, 'legno': macchie(16, 16, LEGNO[1:4], 3043), 'brina': macchie(16, 16, NEVE, 3044)}
    accese = {'cristallo': macchie(16, 16, GHIACCIO[1:], 3045)}

    def punta(m):
        m.sc('cristallo', -1, -1, -22, 2, 2, 4, 'cristallo', (0, 0, 45), [0, 0, -20])
        m.sc('cristallo_cima', -0.5, -0.5, -24, 1, 1, 2, 'cristallo', (0, 0, 45), [0, 0, -23])
        m.sc('brina_alta', -0.5, 0.5, -19, 1, 1, 2, 'brina', (-25, 0, 0), [0, 1, -19])
        m.sc('brina_bassa', -0.5, -1.5, -18.5, 1, 1, 2, 'brina', (25, 0, 0), [0, -1, -18.5])
        m.sc('brina_l', -1.5, -0.5, -18, 1, 1, 2, 'brina', (0, -25, 0), [-1, 0, -18])
    return freccia('mod_freccia_ghiaccio', (toppe, accese), punta)


def ghiaccio(nome, pezzi, seme):
    """Blocchi di ghiaccio, ognuno girato del suo (un cubo girato non sfarfalla con quello accanto); nessuna faccia sotto."""
    from genera_arredi import Arredo
    m = Arredo(nome, {'chiaro': macchie(16, 16, GHIACCIO[1:] + NEVE[2:3], seme), 'scuro': macchie(16, 16, GHIACCIO[:3], seme + 1), 'neve': macchie(16, 16, GHIACCIO[2:] + NEVE[2:], seme + 2)})
    for k, (x, y, z, w, h, d, giro, perno, toppa) in enumerate(pezzi):
        m.sc(f'blocco_{k + 1}', x, y, z, w, h, d, {'lati': toppa, 'up': 'neve', 'down': toppa}, giro, perno)
    m.senza_fondo()
    return m


def ghiaccio_piedi():
    """Il ghiaccio che cresce ai piedi del congelato: un anello di blocchi alti da 2 a 7 unità attorno ai piedi, largo 14 (0,66 m a scala 0,75),
    con l'origine a terra al centro. Più alto davanti e di lato; dietro lascia vedere le gambe."""
    r = random.Random('ghiaccio ai piedi')
    pezzi = []
    for k in range(11):
        a = math.tau * (k + r.uniform(-0.2, 0.2)) / 11
        dist = r.choice((4.5, 5, 5.5))
        w, d, h = r.choice((2, 3, 3)), r.choice((2, 3)), r.choice((2, 3, 4, 5, 6, 7)) if math.sin(a) < 0.6 else r.choice((2, 3))
        cx, cz = round(dist * math.cos(a) * 2) / 2, round(dist * math.sin(a) * 2) / 2
        x0, z0 = cx - w / 2, cz - d / 2
        x0, z0 = math.floor(x0 * 2) / 2, math.floor(z0 * 2) / 2
        giro = (r.choice((-12, -8, 8, 12)), r.randint(10, 80), r.choice((-14, -6, 6, 14)))
        pezzi.append((x0, 0, z0, w, h, d, giro, [x0 + w / 2, 0, z0 + d / 2], 'chiaro' if k % 3 else 'scuro'))
    return ghiaccio('mod_ghiaccio_piedi', pezzi, 3051)


def ghiaccio_scaglie():
    """Una crosta di cristalli da montare sul corpo del congelato (spalle, schiena, testa): tre punte che escono da una base di 4 × 4, alte
    fino a 6 unità; l'origine al centro della base, le punte verso +Y."""
    pezzi = [(-2, 0, -2, 4, 2, 4, (0, 20, 0), [0, 0, 0], 'chiaro'),
             (-1, 1, -1, 2, 5, 2, (10, 35, -12), [0, 1, 0], 'chiaro'),
             (0, 1, -1.5, 1, 4, 1, (-8, 10, 28), [0.5, 1, -1], 'scuro'),
             (-2, 1, 0, 1, 3, 1, (24, 50, 6), [-1.5, 1, 0.5], 'chiaro')]
    return ghiaccio('mod_ghiaccio_scaglie', pezzi, 3061)


# ==== le icone ====================================================================================================================
# Un disegno di N × N celle, (0, 0) in basso a sinistra per chi guarda. Ogni cella è (materiale, tono). Diventa un modello piatto, spesso
# un'unità, con una fila di cubi per riga e la faccia davanti (−Z) dipinta cella per cella; strumenti/icone lo guarda di fronte.

N = 29
MATERIALI = {'ferro': FERRO, 'rosso': ROSSO, 'oro': ORO, 'legno': LEGNO, 'lino': LINO, 'fuoco': FUOCO, 'gelo': GELO, 'scuro': SCURO}


class Disegno:
    def __init__(self):
        self.c = {}

    def metti(self, x, y, materiale, tono=None):
        if 0 <= x < N and 0 <= y < N:
            self.c[(x, y)] = (materiale, tono)

    def forma(self, dentro, materiale, tono=None):
        """Ogni cella il cui centro sta nella forma."""
        for x in range(N):
            for y in range(N):
                if dentro(x + 0.5, y + 0.5):
                    self.metti(x, y, materiale, tono(x + 0.5, y + 0.5) if callable(tono) else tono)

    def tratto(self, punti, spesso, materiale, tono=None):
        """Una linea spessa per una fila di punti."""
        def dentro(x, y):
            return any(dist_segmento((x, y), a, b) <= spesso / 2 for a, b in zip(punti, punti[1:]))
        self.forma(dentro, materiale, tono)

    def ombre(self):
        """Il tono di ogni cella senza un tono dato: chiaro dove sopra o a sinistra c'è il vuoto o un altro materiale, scuro sotto e a
        destra, in mezzo i toni di mezzo un po' mescolati."""
        r = random.Random('ombre')
        fuori = {}
        for (x, y), (mat, tono) in self.c.items():
            n = len(MATERIALI[mat])
            if tono is None:
                def altro(dx, dy):
                    v = self.c.get((x + dx, y + dy))
                    return v is None or v[0] != mat
                if altro(0, -1) or altro(1, 0):
                    tono = 0
                elif altro(0, 1) or altro(-1, 0):
                    tono = n - 1
                else:
                    tono = r.choice(range(1, n - 1)) if n > 2 else 1
            fuori[(x, y)] = MATERIALI[mat][max(0, min(n - 1, tono))]
        return fuori


def dist_segmento(p, a, b):
    ax, ay = a
    bx, by = b
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((p[0] - ax) * dx + (p[1] - ay) * dy) / max(1e-9, dx * dx + dy * dy)))
    return math.hypot(p[0] - ax - t * dx, p[1] - ay - t * dy)


def bezier(p0, p1, p2, n=24):
    return [tuple((1 - t) ** 2 * a + 2 * (1 - t) * t * b + t * t * c for a, b, c in zip(p0, p1, p2)) for t in (k / n for k in range(n + 1))]


def scudo_forma(cx, top, largo, punta, stretto=7.5):
    """Lo scudo a goccia rovesciata del guerriero: dritto fino a `stretto` sotto la cima, poi si stringe fino alla punta."""
    def dentro(x, y):
        if not punta <= y <= top:
            return False
        if y >= top - stretto:
            return abs(x - cx) <= largo / 2
        t = (y - punta) / (top - stretto - punta)
        return abs(x - cx) <= largo / 2 * math.sqrt(max(0.0, t))
    return dentro


def icona_balzo():
    d = Disegno()
    d.forma(scudo_forma(18.5, 17.5, 15, 1.5), 'ferro')
    d.forma(scudo_forma(18.5, 16.5, 13, 3), 'rosso')
    d.forma(lambda x, y: abs(x - 18.5) <= 1 and 3.5 <= y <= 16, 'ferro', 2)
    d.forma(lambda x, y: math.hypot(x - 18.5, y - 11) <= 2.3, 'ferro')
    arco_ = bezier((2.5, 3), (6, 33), (15.5, 20.5))
    d.tratto(arco_, 2.0, 'oro')
    d.tratto([(15.5, 20.5), (11, 21)], 2.0, 'oro')
    d.tratto([(15.5, 20.5), (15, 25)], 2.0, 'oro')
    for x0 in (3, 8):
        d.forma(lambda x, y, x0=x0: x0 <= x <= x0 + 3 and 0.5 <= y <= 1.6, 'fuoco', 3)
    d.forma(lambda x, y: 25.5 <= x <= 28 and 0.5 <= y <= 1.6, 'fuoco', 3)
    return d


def icona_turbine():
    d = Disegno()
    c = (14.5, 14.5)

    def giro(da, a, raggio=9.8):
        """Un arco del giro in senso antiorario da `da` ad `a` gradi, che finisce con la sua punta; d'oro come la freccia del balzo: il movimento."""
        punti = [(c[0] + raggio * math.cos(math.radians(g)), c[1] + raggio * math.sin(math.radians(g))) for g in range(da, a + 1, 5)]
        d.tratto(punti, 2.6, 'oro')
        g = math.radians(a)
        fuori, avanti = (math.cos(g), math.sin(g)), (-math.sin(g), math.cos(g))
        base = (c[0] + raggio * fuori[0], c[1] + raggio * fuori[1])

        def punta(x, y):
            dx, dy = x - base[0], y - base[1]
            u, v = dx * avanti[0] + dy * avanti[1], dx * fuori[0] + dy * fuori[1]
            return -0.8 <= u <= 6.0 and abs(v) <= 4.2 * (1 - u / 6.0) + 0.2
        d.forma(punta, 'oro')
    # Due archi che girano, con la punta, e la spada che passa nei due vuoti.
    giro(62, 190)
    giro(242, 370)
    d.tratto([(9, 9), (22, 22)], 3.0, 'ferro', 1)
    d.tratto([(9.5, 9.5), (22, 22)], 1.0, 'ferro', 3)
    d.tratto([(5.5, 9.5), (9.5, 5.5)], 2.0, 'oro')
    d.tratto([(5, 5), (8.5, 8.5)], 2.0, 'legno')
    d.forma(lambda x, y: math.hypot(x - 4.5, y - 4.5) <= 1.6, 'oro')
    return d


def asta_di_freccia(d, penne):
    d.tratto([(3.5, 3.5), (19, 19)], 1.7, 'legno')
    for k in range(3):
        a = 3 + 2.2 * k
        d.tratto([(a, a), (a - 2.6, a + 1.2)], 1.3, 'lino', 1 if k != 1 else None)
        d.tratto([(a, a), (a + 1.2, a - 2.6)], 1.3, 'lino', 1 if k != 1 else None)
    d.tratto([(5.2, 5.2), (2.6, 6.4)], 1.3, penne[0], penne[1])
    d.tratto([(5.2, 5.2), (6.4, 2.6)], 1.3, penne[0], penne[1])


def icona_fuoco():
    d = Disegno()
    asta_di_freccia(d, ('rosso', 2))
    # La fiamma attorno alla punta: brucia all'indietro, lungo l'asta, e in su.
    d.forma(lambda x, y: math.hypot(x - 19.5, y - 18.5) <= 6 or (dist_segmento((x, y), (19.5, 18.5), (12.5, 22.5)) <= 3.2 - 0.25 * math.hypot(x - 19.5, y - 18.5)), 'fuoco', 2)
    d.forma(lambda x, y: math.hypot(x - 19.5, y - 18.5) <= 4.2 or dist_segmento((x, y), (19.5, 18.5), (14.5, 21.5)) <= 1.6, 'fuoco', 4)
    d.forma(lambda x, y: math.hypot(x - 20, y - 18.5) <= 2.4, 'fuoco', 5)
    d.tratto([(22, 22), (26.5, 26.5)], 2.2, 'ferro')
    d.forma(lambda x, y: math.hypot(x - 26.8, y - 26.8) <= 1.4, 'ferro', 3)
    for x, y in ((11, 15), (9, 18), (13, 12), (7, 14)):
        d.metti(x, y, 'fuoco', 3)
    return d


def icona_gelo():
    d = Disegno()
    asta_di_freccia(d, ('gelo', 1))
    # La punta di cristallo: un rombo lungo l'asta, chiaro sopra e scuro sotto.
    def rombo(x, y):
        u, v = ((x - 21) + (y - 21)) / math.sqrt(2), ((y - 21) - (x - 21)) / math.sqrt(2)
        return abs(u) / 7.5 + abs(v) / 3.4 <= 1
    d.forma(rombo, 'gelo', lambda x, y: 3 if (y - 21) - (x - 21) > 0.6 else 1 if (y - 21) - (x - 21) < -0.6 else 2)
    d.forma(lambda x, y: dist_segmento((x, y), (17, 21), (24, 21)) < 0.5 or dist_segmento((x, y), (21, 17), (21, 24)) < 0.5, 'gelo', 4)
    for cx, cy, r in ((10, 19, 2), (16, 9, 2), (25, 13, 1), (7, 13, 1)):
        d.tratto([(cx - r - 0.5, cy + 0.5), (cx + r + 1.5, cy + 0.5)], 1.0, 'gelo', 4)
        d.tratto([(cx + 0.5, cy - r - 0.5), (cx + 0.5, cy + r + 1.5)], 1.0, 'gelo', 4)
    return d


def icona_bruciatura():
    d = Disegno()

    def fiamma(cx, base, raggio, alta, piega):
        def dentro(x, y):
            if math.hypot(x - cx, y - base - raggio) <= raggio:
                return True
            if y < base + raggio or y > base + raggio + alta:
                return False
            t = (y - base - raggio) / alta
            mezzo = cx + piega * t * t
            return abs(x - mezzo) <= raggio * (1 - t) ** 1.3
        return dentro
    d.forma(fiamma(14.5, 1.5, 9.0, 17, -3), 'fuoco', 1)
    d.forma(fiamma(7.0, 4.0, 3.2, 9, -2), 'fuoco', 1)
    d.forma(fiamma(22.5, 3.5, 3.6, 10, 2), 'fuoco', 1)
    d.forma(fiamma(14.5, 2.5, 6.8, 12, -2), 'fuoco', 3)
    d.forma(fiamma(14.5, 3.0, 4.2, 7, -1), 'fuoco', 4)
    d.forma(fiamma(14.5, 3.5, 2.4, 3, 0), 'fuoco', 5)
    d.forma(lambda x, y: y < 2.2 and math.hypot(x - 14.5, y - 10.5) <= 9.0, 'fuoco', 0)
    return d


def icona_congelamento():
    d = Disegno()
    c = 14.5
    for k in range(6):
        a = math.radians(90 + 60 * k)
        ux, uy = math.cos(a), math.sin(a)
        d.tratto([(c, c), (c + 13 * ux, c + 13 * uy)], 2.2, 'gelo', 3)
        for lungo, ramo in ((7.0, 4.0), (10.5, 2.6)):
            bx, by = c + lungo * ux, c + lungo * uy
            for s in (-1, 1):
                b = a + s * math.radians(55)
                d.tratto([(bx, by), (bx + ramo * math.cos(b), by + ramo * math.sin(b))], 1.6, 'gelo', 2)
    d.forma(lambda x, y: math.hypot(x - c, y - c) <= 3.0, 'gelo', 1)
    d.forma(lambda x, y: math.hypot(x - c, y - c) <= 1.6, 'gelo', 4)
    return d


def icona_provocato():
    d = Disegno()
    d.forma(scudo_forma(14.5, 27, 22, 1.5, 11), 'rosso', 0)
    d.forma(scudo_forma(14.5, 25.5, 19, 3.5, 10.5), 'rosso', 2)
    # Il segno della sfida: due tagli a V dalla cima al centro, chiari.
    d.tratto([(8, 21.5), (14.5, 13.5), (21, 21.5)], 2.6, 'ferro', 3)
    d.forma(lambda x, y: math.hypot(x - 14.5, y - 8.5) <= 1.7, 'ferro', 3)
    return d


ICONE = (('icona_guardian_leap', icona_balzo), ('icona_whirlwind', icona_turbine), ('icona_fire_arrow', icona_fuoco),
         ('icona_frost_arrow', icona_gelo), ('icona_stato_burn', icona_bruciatura), ('icona_stato_freeze', icona_congelamento),
         ('icona_stato_taunt', icona_provocato))


def icona(nome, disegno):
    """Il modello di un'icona: una fila di cubi per ogni tratto di riga, spessi un'unità; la faccia davanti (−Z, `north`) prende le celle del
    disegno, le altre il colore di mezzo. Vista da davanti, la colonna 0 sta a sinistra (+X) e la riga 0 in basso."""
    from genera_ambienti import Toppa
    from genera_arredi import Arredo
    celle = disegno.ombre()
    tela = Toppa(32, 32, None)
    for (x, y), colore in celle.items():
        tela.punto(x, N - 1 - y, colore)
    fianchi = Toppa(32, 16, celle[next(iter(sorted(celle)))])
    for (x, y), colore in celle.items():
        fianchi.punto(x, 0, colore)
    m = Arredo(nome, {'figura': tela, 'fianchi': fianchi})
    k = 0
    for y in range(N):
        x = 0
        while x < N:
            if (x, y) not in celle:
                x += 1
                continue
            fine = x
            while fine + 1 < N and (fine + 1, y) in celle:
                fine += 1
            w = fine - x + 1
            k += 1
            m.sc(f'riga_{k}', N / 2 - x - w, y, -0.5, w, 1, 1, {'north': ('figura', x, N - 1 - y), 'lati': ('fianchi', x, 0), 'up': ('fianchi', x, 0),
                                                              'down': ('fianchi', x, 0)})
            x = fine + 1
    return m


# ==== gli effetti =================================================================================================================

def lineare(c):
    return tuple((v / 255 / 12.92) if v <= 10 else ((v / 255 + 0.055) / 1.055) ** 2.4 for v in c)


class Effetto:
    """I cubetti di un effetto, come in effetti_re.py: per ognuno velocità, caduta, dove nasce, colore, quando nasce, quanto vive, il lato e
    l'altezza da terra di dove nasce (in metri, nel nodo dell'effetto)."""

    def __init__(self, nome, dura, ciclo=False):
        self.nome, self.dura, self.ciclo, self.cubi = nome, dura, ciclo, []
        self.caso = random.Random('abilita ' + nome)

    def fra(self, a, b):
        return self.caso.uniform(a, b)

    def cubo(self, nasce, vita, lato, posto, verso, colori, luce, cade=0.0, terra=None):
        x, y, z = posto
        if not self.ciclo:
            vita = min(vita, self.dura - nasce - 0.01)
        if vita > 0.06:
            alto = max(y, lato / 2) if terra is None else terra
            self.cubi.append((verso, (0, -cade, 0), (0, 0, 0), (x, max(y, lato / 2), z), (*lineare(self.caso.choice(colori)), 1 if luce else 0),
                              (nasce, vita, lato, alto)))

    def anello(self, t, centro, quanti, veloce, colori, luce, lato, vita, su=(0.1, 0.4), largo=0.2, cade=0.0, alto=(0.02, 0.08)):
        for k in range(quanti):
            a, v = math.tau * (k + self.fra(-0.4, 0.4)) / quanti, self.fra(*veloce)
            self.cubo(t + self.fra(0, 0.03), self.fra(*vita), self.fra(*lato), (centro[0] + largo * math.cos(a), self.fra(*alto), centro[2] + largo * math.sin(a)),
                      (v * math.cos(a), self.fra(*su), v * math.sin(a)), colori, luce, cade)

    def sbuffo(self, t, posto, quanti, forza, colori, luce, lato=(0.04, 0.08), vita=(0.3, 0.6), su=0.6, cade=0.0):
        for _ in range(quanti):
            a, f = self.fra(0, math.tau), forza * self.fra(0.4, 1)
            self.cubo(t + self.fra(0, 0.05), self.fra(*vita), self.fra(*lato), piu(posto, [self.fra(-0.08, 0.08) for _ in range(3)]),
                      (f * math.cos(a), su * self.fra(0.5, 1.5), f * math.sin(a)), colori, luce, cade)

    def chiudi_ciclo(self):
        """Chi vive a cavallo della fine c'è anche all'inizio."""
        if self.ciclo:
            self.cubi += [(*c[:5], (c[5][0] - self.dura, *c[5][1:])) for c in self.cubi if c[5][0] + c[5][1] > self.dura]

    def insieme(self):
        return max(sum(0 <= t / 60 - c[5][0] < c[5][1] for c in self.cubi) for t in range(round(self.dura * 60)))

    def scrivi(self):
        self.chiudi_ciclo()

        def numeri(cubo):
            veloce, cade, resta, posto, colore, altro = cubo
            righe = [v for k in range(3) for v in (veloce[k], cade[k], resta[k], posto[k])]
            return ', '.join(f'{round(v, 3) + 0:g}' for v in (*righe, *colore, *altro))
        with open(os.path.join(EFFETTI, f'{self.nome}.tres'), 'w', encoding='utf-8', newline='\n') as f:
            f.write('[gd_resource type="MultiMesh" load_steps=2 format=3]\n\n[ext_resource type="BoxMesh" path="res://asset/effetti/cubetto.tres" id="1_cubo"]\n\n[resource]\n'
                    f'transform_format = 1\nuse_colors = true\nuse_custom_data = true\ninstance_count = {len(self.cubi)}\nmesh = ExtResource("1_cubo")\n'
                    f'buffer = PackedFloat32Array({", ".join(numeri(c) for c in self.cubi)})\n')
        return f'{self.nome}: {self.dura:g} s{" in ciclo" if self.ciclo else ""}, {len(self.cubi)} cubetti, al più {self.insieme()} insieme'


POLVERE = (184, 168, 143), (160, 146, 126), (204, 190, 165)
ACCIAIO = (180, 186, 195), (210, 216, 224), (232, 240, 244)
ARIA = (214, 226, 232), (186, 202, 212), (232, 240, 244)
PIETRA = (120, 122, 130), (92, 94, 104), (148, 148, 152)


def onda():
    """`abilita_onda`, 1,2 s: l'atterraggio del balzo, da far partire dove tocca terra (`leap_guard` a 0,7 s). Un colpo sordo di polvere e
    sassolini, e l'onda color brace che corre sul terreno fino a 8 m in 0,9 s (la provocazione), con una seconda più corta dentro."""
    e = Effetto('abilita_onda', 1.2)
    e.anello(0.0, (0, 0, 0), 150, (25.0, 27.0), BRACE, True, (0.14, 0.22), (0.85, 0.95), su=(0.0, 0.25))
    e.anello(0.04, (0, 0, 0), 90, (12.0, 14.0), FIAMMA[:3], True, (0.1, 0.16), (0.6, 0.75), su=(0.1, 0.5))
    e.anello(0.0, (0, 0, 0), 28, (2.5, 4.5), POLVERE, False, (0.08, 0.16), (0.45, 0.7), su=(0.6, 1.6), largo=0.3, cade=4.0)
    e.sbuffo(0.0, (0, 0.05, 0), 14, 2.5, PIETRA, False, (0.05, 0.09), (0.4, 0.6), su=2.6, cade=9.8)
    return e


def filo():
    """`abilita_filo`, 1 s in ciclo: il filo di luce dorata fra il guerriero e il compagno protetto. Lungo 1 m da (0, 0, 0) a (0, 0, −1): la
    scena lo mette all'altezza del petto, lo gira verso il compagno e lo allunga in Z quanto la distanza (i cubetti restano grandi uguali).
    Il filo fermo, e due lampi che corrono dal guerriero al compagno."""
    e = Effetto('abilita_filo', 1.0, True)
    colori = ORO + toni('#d9a441')
    for meta in (0.0, 0.5):
        for k in range(26):
            z = -k / 25
            e.cubo(meta, 1.0, e.fra(0.035, 0.05), (e.fra(-0.01, 0.01), e.fra(-0.01, 0.01), z), (0, 0, 0), colori, True, terra=10.0)
    for parte in (0.0, 0.5):
        for k in range(12):
            e.cubo(parte + k * 0.03, 0.22, 0.07, (0, 0, -k / 11), (e.fra(-0.05, 0.05), e.fra(0.05, 0.2), e.fra(-0.05, 0.05)), ORO[2:] + FIAMMA[3:], True, terra=10.0)
    return e


def fiammelle():
    """`abilita_fiammelle`, 1 s in ciclo: le fiammelle di chi brucia. Attorno a un corpo alto 1,6 m e largo 0,6 (il personaggio a scala 0,75):
    la scena le stringe o le allarga sul corpo del nemico. Salgono e si spengono in 0,3-0,5 s, più fitte in basso."""
    e = Effetto('abilita_fiammelle', 1.0, True)
    for k in range(44):
        t = k / 44 + e.fra(0, 0.02)
        a, y = e.fra(0, math.tau), 1.6 * e.fra(0.0, 1.0) ** 1.4
        r = e.fra(0.2, 0.32)
        e.cubo(t, e.fra(0.3, 0.5), e.fra(0.05, 0.1), (r * math.cos(a), y + 0.05, r * math.sin(a)), (e.fra(-0.1, 0.1), e.fra(0.7, 1.2), e.fra(-0.1, 0.1)),
               FUOCO[1:], True, cade=-0.8, terra=10.0)
    return e


def turbine_effetti(pose):
    """`abilita_turbine`, 1 s, con la clip `whirlwind` (la scena lo fa partire con lei): la scia color acciaio della punta e di metà lama, una
    folata d'aria che arriva ai 3 m dell'area a ogni passaggio davanti, e la polvere che gira ai piedi."""
    e = Effetto('abilita_turbine', 1.0)

    def dove(t, quanto):
        i = max(0.0, min(len(pose) - 1.0, t * FPS))
        giu = min(len(pose) - 2, int(i))
        a, b = (punta_spada(pose[k]) for k in (giu, giu + 1))
        q = mischia(a, b, i - giu)
        m = CORPO.mondo({**pose[giu], 'arma_r': {'rotation': SPADA}})
        mano = m['hand_r'][1]
        return tuple(K * (h + (v - h) * quanto) for v, h in zip(q, mano))

    for quanto, passo, colori in ((1.0, 0.07, ACCIAIO), (0.6, 0.1, ACCIAIO[:2])):
        strada, prima, t = 0.0, dove(0.15, quanto), 0.15
        while t < 0.9:
            t += 1 / 600
            qui = dove(t, quanto)
            strada += math.dist(prima, qui)
            prima = qui
            if strada >= passo:
                strada -= passo
                e.cubo(t, e.fra(0.16, 0.24), e.fra(0.05, 0.08) * (1.2 if quanto == 1.0 else 1), qui, (e.fra(-0.1, 0.1), e.fra(-0.05, 0.1), e.fra(-0.1, 0.1)),
                       colori, True, terra=qui[1])
    for t in (0.23, 0.6):
        e.anello(t - 0.03, (0, 0, 0), 40, (6.5, 8.0), ARIA, False, (0.04, 0.07), (0.28, 0.36), su=(0.0, 0.2), largo=1.2, alto=(0.5, 1.1))
    for k in range(36):
        t = 0.2 + 0.65 * k / 36
        a = e.fra(0, math.tau)
        e.cubo(t, e.fra(0.3, 0.5), e.fra(0.05, 0.1), (0.25 * math.cos(a), 0.04, 0.25 * math.sin(a)),
               (2.2 * math.cos(a + 1.2), e.fra(0.2, 0.8), 2.2 * math.sin(a + 1.2)), POLVERE, False, 1.5)
    return e


def scrivi_tutto(nuove):
    scrivi_clip(nuove)
    for fai in (freccia_fuoco, freccia_ghiaccio, ghiaccio_piedi, ghiaccio_scaglie):
        m = fai()
        m.scrivi(MODELLI)
        print(f'{m.nome}: {12 * len(m.cubi)} triangoli')
    for nome, fai in ICONE:
        m = icona(nome, fai())
        m.scrivi(MODELLI)
        print(f'{m.nome}: {len(m.cubi)} cubi')
    for e in (onda(), filo(), fiammelle(), turbine_effetti(nuove['whirlwind'][0])):
        print(e.scrivi())


def main() -> None:
    leggi = argparse.ArgumentParser(description='Le clip, i modelli, gli effetti e le icone delle prime abilità di classe (SNZ-303).')
    leggi.add_argument('--misure', action='store_true', help='stampa le misure e non scrive')
    scelti = leggi.parse_args()
    nuove = clip()
    oltre = misure(nuove)
    if scelti.misure:
        raise SystemExit(bool(oltre))
    if oltre:
        raise SystemExit(f'pieghe oltre i limiti: {oltre}')
    scrivi_tutto(nuove)


if __name__ == '__main__':
    main()
