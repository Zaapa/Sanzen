"""Genera le animazioni della parata con lo scudo del guerriero (SNZ-191) del corpo comune in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_scudo.py            riscrive `shield_raise`, `shield_hold`, `shield_block`, `shield_parry` e `shield_lower`, e lascia il resto com'è
    python prova/genera_scudo.py --misure   stampa pieghe, quanto un pezzo entra in un altro, dove sta lo scudo e quanto copre, senza scrivere

Solo busto, testa e braccia, come i gesti delle armi (`draw_back`): le gambe restano quelle del passo, quindi le stesse clip valgono da fermi e
camminando. `shield_raise` porta lo scudo davanti al petto in 4 campioni (0,133 s: lo scudo è pronto lì); `shield_hold` lo tiene, col respiro;
`shield_block` è il colpo parato: lo scudo cede indietro col busto e torna; `shield_parry` è la parata perfetta: una spinta breve in avanti, col
busto che entra; `shield_lower` torna alla posa di `idle`. La spada resta nella destra, avanti e alta, pronta al contrattacco.

Lo scudo (`mod_scudo_guerriero`) sta fuori dall'avambraccio sinistro, a 5,5 unità dall'asse, col centro sull'avambraccio, parallelo al fianco: il suo centro e la sua faccia si
contano da lì. Il braccio sinistro si dà coi suoi otto numeri (spalla, piega e giro del gomito, mano) e, dove la posa cambia, si ricava dal punto
in cui deve andare lo scudo; il destro lo mette `genera_spada.film` dal pugno e dal verso della lama. Tutto entro BendLimits (90° le giunture, 60° il
polso, 15° il busto, 30° la testa). Solo libreria standard. Chi le ritocca in Blockbench non usi più questo script: la sua versione vince.
"""
from __future__ import annotations

import argparse
import itertools
import json
import math

from creature import FPS, ZERO, angolo, gira, inversa, matrice, meno, mischia, per, piu
from foglio_vestiti import Animazioni
from genera_classi import BASE, SCUDO_GIRO, SPADA, pezzi
from genera_corsa import FILE
from genera_spada import CORPO, IMPUGNA, PUGNI, animazione, braccio, film, gesto, gomito, posa, punto, risolto, unitario

# ---- lo scudo, nell'avambraccio sinistro --------------------------------------------------------------------------------

CENTRO_SCUDO = (-12.0, 19.0, 0.0)                                  # il perno dei cubi dello scudo, sulla faccia davanti all'imbracciatura
FACCIA = gira(matrice((0, SCUDO_GIRO, 0)), (-1.0, 0.0, 0.0))       # verso dove guarda la faccia, girata come nel modello
CORPO_NUDO = [(o, {'rotation': [0, 0, 0], **c}) for o, c in pezzi(BASE)]
TUTTI = CORPO_NUDO + [(o, c) for o, c in CORPO.cubi if o != 'fodero']
SCUDO = [(o, c) for o, c in CORPO.cubi if o == 'forearm_l' and c['name'].startswith(('scudo', 'umbone'))]
DENTRO_LA_SPALLA = ('spalla_l', 'spalla_r')    # il cubo della spalla sta già nel petto a riposo
# Il centro del cubo della testa, e da dove a dove stanno gli occhi, in altezza (genera_facce: la riga più bassa a 30,5, quelli tondi a 30).
TESTA_CENTRO, OCCHI = (0.0, 32.0), (30.0, 33.5)

# ---- le pose, coi numeri della ricerca (SNZ-191) ------------------------------------------------------------------------
# La guardia, con lo scudo grande imbracciato al centro (SNZ-191): lo scudo dritto, con la faccia al bersaglio (10°), e l'avambraccio quasi in
# orizzontale (24°) davanti alla spalla sinistra; il busto gira a destra di 12° e piega di 5° a destra, la spalla sinistra viene avanti di
# 1,4 unità, la testa si alza di 3° e resta verso il bersaglio. Più dritto, l'avambraccio entra nella corazza: il braccio è corto (3,5 unità
# dalla spalla al gomito). Gli occhi stanno sopra il bordo (vedi --misure).

BUSTO, TESTA = (0.09, -11.66, 4.88), (-2.61, 7.77, -4.99)
SPALLA_L = (-0.88, 0.2, -1.44)
GUARDIA_L = (29.82, -73.17, -43.14, 72.66, 9.77, -57.3, 0.59, 4.01)     # spalla, piega e giro del gomito, mano
# A metà dell'alzata: il gomito fuori e avanti, lo scudo di lato al petto e già girato in avanti.
MEZZO_BUSTO, MEZZO_TESTA, MEZZO_SPALLA = (-2.0, -6.0, 0.0), (-1.0, 6.0, 0.0), (0.0, 0.1, -0.8)
MEZZO_L = (8.8, -20.0, -1.0, 21.1, -56.7, -19.9, 16.0, 9.6)

# La spada: avanti, alta, la punta che sale; il filo verso il basso. Nel colpo parato cede col busto; nella parata perfetta si carica.
PRONTA = (8.8, 19.0, -6.5), unitario((0.05, 0.45, -0.89))
CEDE = (8.2, 19.8, -5.0), unitario((0.05, 0.55, -0.83))
CARICA = (9.2, 20.0, -5.0), unitario((0.15, 0.75, -0.65))


def filo_di(lama):
    """Il filo verso il basso, a squadra con la lama."""
    giu = (0.0, -1.0, 0.0)
    return unitario(meno(giu, tuple(v * punto(giu, lama) for v in lama)))


def liscia(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


# ---- dove sta lo scudo, e quanto un pezzo entra in un altro --------------------------------------------------------------

def mondo(p):
    return CORPO.mondo({**p, 'arma_r': {'rotation': SPADA}})


def scudo_in(m):
    r, p = m['forearm_l']
    return piu(p, gira(r, meno(CENTRO_SCUDO, CORPO.perni['forearm_l']))), gira(r, FACCIA)


def scatole(m, cubi):
    fuori = []
    for o, c in cubi:
        r, p = m[o]
        rc = matrice(c['rotation'])
        mezzo = [(b - a) / 2 for a, b in zip(c['from'], c['to'])]
        centro = piu(c['origin'], gira(rc, meno([(a + b) / 2 for a, b in zip(c['from'], c['to'])], c['origin'])))
        fuori.append((c['name'], per(r, rc), piu(p, gira(r, meno(centro, CORPO.perni[o]))), mezzo))
    return fuori


def entra(p, chi, dove, passo=0.5):
    """Pezzo -> (di quanto entra, in che cosa), per i cubi delle ossa `chi` nei cubi delle ossa `dove`."""
    m = mondo(p)
    contro = [(n, inversa(r), c, h) for n, r, c, h in scatole(m, [(o, c) for o, c in TUTTI if o in dove])]
    fuori = {}
    for nome, r, centro, mezzo in scatole(m, [(o, c) for o, c in TUTTI if o in chi and c['name'] not in DENTRO_LA_SPALLA]):
        raggio = math.sqrt(sum(h * h for h in mezzo))
        vicine = [s for s in contro if math.dist(centro, s[2]) < raggio + math.sqrt(sum(h * h for h in s[3]))]
        if not vicine:
            continue
        n = [max(1, round(2 * h / passo)) for h in mezzo]
        for ijk in itertools.product(*(range(v + 1) for v in n)):
            q = piu(centro, gira(r, tuple(-h + 2 * h * i / k for h, i, k in zip(mezzo, ijk, n))))
            for altro, ri, c2, m2 in vicine:
                d = meno(q, c2)
                quanto = min(m2[k] - abs(punto(ri[k], d)) for k in range(3))
                if quanto > fuori.get(nome, (0.0,))[0]:
                    fuori[nome] = (quanto, altro)
    return fuori


def raggio(scatola, x, y):
    """Dove un raggio che viene da davanti (da −Z) in (x, y) entra nella scatola, o None."""
    _, r, c, h = scatola
    o, basso, alto = (x - c[0], y - c[1], -100.0 - c[2]), -1e9, 1e9
    for k in range(3):
        oo, dd = punto((r[0][k], r[1][k], r[2][k]), o), r[2][k]
        if abs(dd) < 1e-9:
            if abs(oo) > h[k]:
                return None
            continue
        t1, t2 = (-h[k] - oo) / dd, (h[k] - oo) / dd
        basso, alto = max(basso, min(t1, t2)), min(alto, max(t1, t2))
    return basso if basso <= alto else None


def copertura(p, passo=0.25):
    """Visti da davanti, quanta parte della testa e del petto (collo compreso) sta dietro lo scudo. La testa si conta anche in due: sotto gli
    occhi (`sotto`, ciò che lo scudo deve coprire) e gli occhi (`occhi`, che stanno sopra il bordo e non si coprono, SNZ-191)."""
    m = mondo(p)
    corpo = [s for s in scatole(m, CORPO_NUDO) if s[0] in ('testa', 'collo', 'petto')]
    scudo = scatole(m, SCUDO)
    conti = {'testa': [0, 0], 'petto': [0, 0], 'sotto': [0, 0], 'occhi': [0, 0]}
    for i, j in itertools.product(range(round(12 / passo) + 1), range(round(20 / passo) + 1)):
        x, y = -6 + i * passo, 18 + j * passo
        colpi = [(t, s) for s in corpo for t in [raggio(s, x, y)] if t is not None]
        if not colpi:
            continue
        t, s = min(colpi, key=lambda v: v[0])
        davanti = [v for v in (raggio(q, x, y) for q in scudo) if v is not None]
        coperto = bool(davanti) and min(davanti) < t
        chi = ['testa' if s[0] == 'testa' else 'petto']
        if s[0] == 'testa':
            _, r, c, _ = s
            d = meno((x, y, -100.0 + t), c)
            lx, ly = (TESTA_CENTRO[k] + sum(r[i][k] * d[i] for i in range(3)) for k in (0, 1))
            chi.append('sotto' if ly < OCCHI[0] else 'occhi' if ly <= OCCHI[1] and 1 <= abs(lx) <= 3.5 else None)
        for k in chi:
            if k:
                conti[k][0] += 1
                conti[k][1] += coperto
    return {k: v[1] / max(1, v[0]) for k, v in conti.items()}


# ---- il braccio dello scudo, da dove deve andare lo scudo ----------------------------------------------------------------

OSTACOLI = (('torso', (-4.5, 19, -5), (4.5, 27, 3)), ('head', (-4, 27.5, -4), (4, 36, 4)), ('pelvis', (-4.5, 14, -2.5), (4.5, 19, 2.5)))


def ingombro(m):
    """Di quanto i punti del braccio sinistro, ognuno con 1,6 unità attorno, entrano nelle scatole del busto, della testa e del bacino."""
    r, p = m['upper_arm_l']
    rf, pf = m['forearm_l']
    rh, ph = m['hand_l']
    punti = [piu(p, gira(r, (0, -1.75, 0))), pf, piu(pf, gira(rf, (0, -2.5, 0))), ph, piu(ph, gira(rh, (0, -1.5, 0))), piu(ph, gira(rh, (0, -3, 0)))]
    fuori = 0.0
    for osso, a, b in OSTACOLI:
        ro, po = m[osso]
        for q in punti:
            q = piu(gira(inversa(ro), meno(q, po)), CORPO.perni[osso])
            fuori += max(0.0, min(min(q[k] - a[k] + 1.6, b[k] + 1.6 - q[k]) for k in range(3)))
    return fuori


def scudo_a(c, da, centro, faccia):
    """Gli otto numeri del braccio sinistro perché lo scudo stia in `centro` con la faccia verso `faccia`, partendo da `da` e restandoci vicino."""
    faccia = unitario(faccia)

    def errore(v):
        m = mondo(CORPO.ossa(braccio(c, v, 'l')))
        q, n = scudo_in(m)
        g = gomito(v[3], v[4])
        troppo = [max(0.0, angolo(v[:3]) - 84), max(0.0, angolo(g) - 86), max(0.0, angolo(v[5:8]) - 56), max(0.0, 4 - v[3]), max(0.0, v[3] - 86)]
        return [*(a - b for a, b in zip(q, centro)), *(6 * (a - b) for a, b in zip(n, faccia)), *(0.5 * x for x in troppo), 4 * ingombro(m),
                *(0.01 * (a - b) for a, b in zip(v, da))]
    return tuple(risolto(errore, list(da), 80))


def con_scudo(busto, testa, sinistro, spalla=SPALLA_L):
    """La posa dei comandi, col braccio sinistro dato dagli otto numeri."""
    return posa(ZERO + ZERO, busto, testa, (sinistro[:3], sinistro[3:5], sinistro[5:]), spalla_l=spalla)


def chiave(campione, andatura, c, spada):
    pugno, lama = spada
    return campione, andatura, c, pugno, (lama, filo_di(lama))


GUARDIA = con_scudo(BUSTO, TESTA, GUARDIA_L)
MEZZO = con_scudo(MEZZO_BUSTO, MEZZO_TESTA, MEZZO_L, MEZZO_SPALLA)
MEZZA_SPADA = (7.8, 17.0, -4.5), unitario((0.1, 0.3, -0.95))
CENTRO_GUARDIA, FACCIA_GUARDIA = scudo_in(mondo(CORPO.ossa(braccio(GUARDIA, list(GUARDIA_L), 'l'))))


def riposo():
    """La posa da cui si alza e a cui si abbassa: `idle` al primo campione, il braccio destro col pugno e la lama dove sono lì."""
    p = CORPO.posa(Animazioni(str(FILE)), 'idle', 0)
    sinistro = (*p['upper_arm_l']['rotation'], p['forearm_l']['rotation'][0], 0.0, *p['hand_l']['rotation'])
    m = mondo(p)
    r, q = m['hand_r']
    pugno = piu(q, gira(r, meno(PUGNI['r'], CORPO.perni['hand_r'])))
    return con_scudo(p['torso']['rotation'], p['head']['rotation'], sinistro, ZERO), (pugno, unitario(gira(r, IMPUGNA['r'][0])))


# ---- le cinque animazioni -------------------------------------------------------------------------------------------------

def quasi():
    """Un campione prima della guardia: lo scudo grande ha già la faccia della guardia, un'unità più avanti e 1,5 più a sinistra (più vicino,
    lo spallaccio entra nel petto). Mischiando la posa di mezzo con la guardia la faccia si piegava indietro, e il bordo alto passava nella testa
    (SNZ-191)."""
    busto, testa = mischia(MEZZO_BUSTO, BUSTO, 0.7), mischia(MEZZO_TESTA, TESTA, 0.7)
    sinistro = scudo_a(con_scudo(busto, testa, GUARDIA_L), GUARDIA_L, piu(CENTRO_GUARDIA, (-1.5, 0.0, -1.0)), FACCIA_GUARDIA)
    return con_scudo(busto, testa, sinistro)


def alza():
    """`shield_raise`, 4 campioni (0,133 s): dal riposo alla guardia, la spada sale davanti. A metà il gomito è già fuori, davanti alla spalla."""
    fermo, spada = riposo()
    return [chiave(0, None, fermo, spada),
            chiave(2, 'parte', MEZZO, MEZZA_SPADA),
            chiave(3, 'dolce', quasi(), PRONTA),
            chiave(4, 'dolce', GUARDIA, PRONTA)], 'hold'


def tieni():
    """`shield_hold`, 1,2 s in ciclo: la guardia col respiro, il busto che si china di un grado in più e torna."""
    respiro = con_scudo(piu(BUSTO, (-1.0, 0.0, 0.0)), piu(TESTA, (1.0, 0.0, 0.0)), GUARDIA_L)
    return [chiave(0, None, GUARDIA, PRONTA), chiave(18, 'dolce', respiro, ((PRONTA[0][0], PRONTA[0][1] - 0.2, PRONTA[0][2]), PRONTA[1])),
            chiave(36, 'dolce', GUARDIA, PRONTA)], 'loop'


CEDUTO_BUSTO, CEDUTO_TESTA = (2.0, -14.0, 0.0), piu(TESTA, (8.0, 2.0, 0.0))


def para():
    """`shield_block`, 0,4 s: il colpo arriva al campione 0; in 2 campioni (0,067 s) lo scudo cede indietro e in su col busto, poi torna in
    guardia con un filo di rimbalzo."""
    ceduto = scudo_a(con_scudo(CEDUTO_BUSTO, CEDUTO_TESTA, GUARDIA_L), GUARDIA_L, piu(CENTRO_GUARDIA, (0.2, 0.4, 0.7)), piu(FACCIA_GUARDIA, (0.0, 0.1, 0.0)))
    rimbalzo = con_scudo(piu(BUSTO, (-1.0, 0.0, 0.0)), TESTA, GUARDIA_L)
    return [chiave(0, None, GUARDIA, PRONTA),
            chiave(2, 'arriva', con_scudo(CEDUTO_BUSTO, CEDUTO_TESTA, ceduto), CEDE),
            chiave(6, 'dolce', rimbalzo, PRONTA),
            chiave(12, 'dolce', GUARDIA, PRONTA)], 'hold'


SPINTA_BUSTO, SPINTA_TESTA = (-8.0, -12.5, 0.0), piu(TESTA, (9.0, 0.0, -5.0))


def spingi():
    """`shield_parry`, 0,3 s: la parata perfetta. Lo scudo va avanti di 2 unità in 3 campioni (0,1 s: la spinta), e 1,5 a sinistra perché lo
    spallaccio non entri nel petto, col busto che si china; la spada si carica indietro e in alto; poi in 6 campioni si torna in guardia,
    pronti al contrattacco."""
    avanti = scudo_a(con_scudo(SPINTA_BUSTO, SPINTA_TESTA, GUARDIA_L), GUARDIA_L, piu(CENTRO_GUARDIA, (-1.5, 0.5, -2.0)), FACCIA_GUARDIA)
    return [chiave(0, None, GUARDIA, PRONTA),
            chiave(3, 'arriva', con_scudo(SPINTA_BUSTO, SPINTA_TESTA, avanti), CARICA),
            chiave(9, 'dolce', GUARDIA, PRONTA)], 'hold'


def abbassa():
    """`shield_lower`, 8 campioni (0,267 s): dalla guardia al riposo di `idle`, per le pose di `shield_raise` al contrario."""
    fermo, spada = riposo()
    return [chiave(0, None, GUARDIA, PRONTA),
            chiave(1, 'dolce', quasi(), PRONTA),
            chiave(2, 'dolce', MEZZO, MEZZA_SPADA),
            chiave(8, 'dolce', fermo, spada)], 'hold'


NOMI = (('shield_raise', alza), ('shield_hold', tieni), ('shield_block', para), ('shield_parry', spingi), ('shield_lower', abbassa))


def tutte():
    """Nome -> (una posa per campione, solo busto, testa e braccia; come finisce)."""
    fuori = {}
    for nome, fai in NOMI:
        chiavi, fine = fai()
        pose, _ = film(chiavi, 'r', (1.0, 7.0, 3.0))
        pose = gesto((pose, 'r'), (pose, 'l'))
        if fine == 'loop':
            pose[-1] = pose[0]
        fuori[nome] = pose, fine
    return fuori


# ---- le misure --------------------------------------------------------------------------------------------------------

LIMITI = {'torso': 15, 'head': 30, 'hand_l': 60, 'hand_r': 60}     # BendLimits: le altre ossa 90°
CORPO_SOLO = ('torso', 'head', 'pelvis')


def intera(p):
    """La posa con bacino e gambe a riposo, per le misure."""
    return {**{o: {'rotation': ZERO} for o in CORPO.padri}, **p}


def misure(nome, pose):
    pieghe = {o: max(angolo(p[o]['rotation']) for p in pose) for o in ('torso', 'head', 'upper_arm_l', 'forearm_l', 'hand_l', 'upper_arm_r', 'forearm_r', 'hand_r')}
    oltre = [o for o, v in pieghe.items() if v > LIMITI.get(o, 90)]
    print(f'{nome}: {(len(pose) - 1) / FPS:.3f} s, pieghe ' + ', '.join(f'{o} {v:.0f}°' for o, v in pieghe.items()) + (f'  OLTRE: {oltre}' if oltre else ''))
    peggio = {}
    for i, p in enumerate(pose):
        p = intera(p)
        for che, chi, dove in (('braccio e scudo nel corpo', ('upper_arm_l', 'forearm_l', 'hand_l'), CORPO_SOLO),
                               ('braccio della spada nel corpo', ('upper_arm_r', 'forearm_r', 'hand_r'), CORPO_SOLO),
                               ('la spada nel corpo e nel braccio dello scudo', ('arma_r',), (*CORPO_SOLO, 'upper_arm_l', 'forearm_l', 'hand_l'))):
            for pezzo, (quanto, altro) in entra(p, chi, dove).items():
                if quanto > peggio.get(che, (0.0,))[0]:
                    peggio[che] = (quanto, pezzo, altro, i)
    for che in ('braccio e scudo nel corpo', 'braccio della spada nel corpo', 'la spada nel corpo e nel braccio dello scudo'):
        q = peggio.get(che)
        print(f'    {che}: ' + (f'{q[0]:.2f} unità, {q[1]} in {q[2]} al campione {q[3]}' if q else 'mai'))
    for i in sorted({0, 1, 2, 3, len(pose) // 2, len(pose) - 1}):
        p = intera(pose[i])
        centro, faccia = scudo_in(mondo(p))
        quanto = copertura(p)
        print(f'    campione {i} ({i / FPS:.3f} s): scudo in ' + ' '.join(f'{v:.1f}' for v in centro) + ', faccia ' + ' '.join(f'{v:.2f}' for v in faccia)
              + f', copre la testa al {quanto["testa"]:.0%} (sotto gli occhi al {quanto["sotto"]:.0%}, gli occhi al {quanto["occhi"]:.0%}) e il petto al {quanto["petto"]:.0%}')
    return oltre


def main() -> None:
    leggi = argparse.ArgumentParser(description='Genera shield_raise, shield_hold, shield_block, shield_parry e shield_lower in base_animazioni.bbmodel.')
    leggi.add_argument('--misure', action='store_true', help='stampa le misure e non scrive')
    scelti = leggi.parse_args()
    nuove = tutte()
    if scelti.misure:
        oltre = [o for nome, (pose, _) in nuove.items() for o in misure(nome, pose)]
        raise SystemExit(bool(oltre))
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


if __name__ == '__main__':
    main()
