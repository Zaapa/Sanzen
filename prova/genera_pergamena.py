"""La pergamena della mappa (SNZ-243): il modello `mod_pergamena_mappa` e le clip `map_draw`, `map_hold` e `map_stow` del corpo comune.

    python prova/genera_pergamena.py            scrive mod_pergamena_mappa.bbmodel coi suoi due PNG, e le tre clip in base_animazioni.bbmodel
    python prova/genera_pergamena.py --misure   stampa dove stanno mani, rulli e mappa, quanto sbagliano le prese e le pieghe, senza scrivere

La pergamena si tiene aperta con due mani per i manici in basso dei due rulli, davanti al petto, inclinata di 40° verso chi legge: così la mappa
è tutta scoperta e dagli occhi della prima persona si vede quasi di faccia. Il modello ha l'origine nel pugno destro, sull'asse del rullo
destro, e la scena lo monta sulla mano destra (`hand_r`) con `ATTACCO`: il rullo sinistro, il foglio e la mano sinistra seguono. Si apre e si
chiude da codice: il foglio (osso `foglio`, perno sul bordo destro) si scala in X di `s`, il rullo sinistro (osso `rullo_l`) va a destra di
12·(1 − s) unità; s = 1 aperta, s = 0 arrotolata coi due rulli che si toccano.

Le clip sono solo busto, testa e braccia, come quelle dello scudo: le gambe restano quelle del passo. `map_hold` tiene ferme le braccia, il busto
dritto e il collo fermo (gli occhi della prima persona non ballano); la testa china guarda la mappa e si muove appena, per chi guarda da fuori.
`map_draw` (0,667 s): la destra va alla bisaccia sul fianco destro, ne esce la pergamena arrotolata (si vede da `VISIBILE`), la porta davanti al
petto dove la prende la sinistra, e le due mani la aprono; `map_stow` è lo stesso al contrario. Le braccia si ricavano coi conti di
genera_spada.py (`film`), entro BendLimits. Solo libreria standard.
"""
from __future__ import annotations

import json
import math
import random
import sys

import genera_spada
from creature import FPS, ZERO, angolo, gira, gradi, matrice, meno, per, piu
from foglio_vestiti import Animazioni
from genera_ambienti import CARTELLA, T, Toppa
from genera_arredi import Arredo
from genera_corsa import FILE
from genera_spada import CORPO, IMPUGNA, PUGNI, animazione, film, gesto, posa, unitario

# La sinistra tiene il suo rullo come la destra il suo, allo specchio: lo stesso verso nella mano, con la x cambiata di segno.
IMPUGNA['l'] = tuple((-v[0], v[1], v[2]) for v in IMPUGNA['r'])
genera_spada.IMPUGNA['l'] = IMPUGNA['l']

# ---- il modello ---------------------------------------------------------------------------------------------------------------
# Nel modello (unità, come il corpo): l'origine è la presa destra, sull'asse del rullo destro; +Y lungo i rulli verso la cima, +Z dalla
# parte di chi legge (la faccia con la mappa guarda +Z), +X verso la mano destra. Il foglio sta fra x = −13 e −1, y = 1,5 e 9,5.

LARGO, ALTO = 12, 8                        # la mappa, in unità: 56 × 38 cm a scala 0,75
ASSE_L = -14.0                             # l'asse del rullo sinistro, aperta; arrotolata sta a −2
CENTRO_MAPPA = (-7.0, 5.5, 0.5)           # il centro della faccia della mappa
INCLINA = 40.0                             # di quanto la cima va via da chi legge


def colori(nome, *quali):
    return [T[nome][i] for i in quali]


def legno_dritto(w, h, toni, seme):
    """Le venature lungo l'altezza: i rulli stanno in piedi."""
    r, t = random.Random(seme), Toppa(w, h, toni[1])
    for _ in range(w * h // 10):
        t.rett(r.randint(0, w - 1), r.randint(-1, h - 1), 1, r.randint(3, 7), r.choice(toni))
    return t


def carta(w, h, toni, seme, quante=None):
    r, t = random.Random(seme), Toppa(w, h, toni[-1])
    for _ in range(quante if quante is not None else w * h // 8):
        t.rett(r.randint(0, w - 1), r.randint(0, h - 1), r.choice((1, 2, 3)), 1, r.choice(toni[:-1]))
    return t


def retro():
    """Il dietro del foglio, che vedono gli altri: la carta col disegno della mappa che trapassa, sbiadito."""
    lino = T['lino']
    t = carta(16, 16, [lino[1], lino[2]], 2431, 20)
    for x, y, w, h in ((1, 1, 4, 3), (7, 2, 3, 2), (2, 5, 1, 2), (4, 6, 5, 1), (9, 4, 1, 3), (8, 6, 3, 1)):
        for i in range(w):
            t.punto(x + i, y, lino[0])
            t.punto(x + i, y + h - 1, lino[0])
        for j in range(h):
            t.punto(x, y + j, lino[0])
            t.punto(x + w - 1, y + j, lino[0])
    return t


def rotolo():
    """La carta arrotolata, di fianco: i giri si vedono come strisce in piedi."""
    lino = T['lino']
    t = Toppa(16, 16, lino[2])
    for x in range(0, 16, 2):
        t.rett(x, 0, 1, 16, lino[1])
    return t


def testa_rotolo():
    """Sopra e sotto il rotolo: la spirale attorno al legno."""
    lino = T['lino']
    t = Toppa(16, 16, lino[2])
    t.rett(0, 0, 16, 16, lino[1])
    for x in range(0, 16, 2):
        t.rett(x, 0, 1, 16, lino[2])
    return t


def modello():
    m = Arredo('mod_pergamena_mappa', {
        'legno': legno_dritto(16, 16, colori('legno', 1, 2, 3), 2432),
        'pomo': legno_dritto(16, 16, T['legno scuro'], 2433),
        'rotolo': rotolo(), 'testa': testa_rotolo(), 'retro': retro(),
        'bordo': carta(16, 16, [T['lino'][0], T['lino'][1]], 2434)})
    ossa = {'pezzo': [], 'foglio': [], 'rullo_l': []}

    def rullo(osso, x, lato):
        for nome, y0, y1, mezzo, toppa in (('pomo_basso', -2, -1, 1, 'pomo'), ('manico_basso', -1, 1, 0.5, 'legno'),
                                           ('rotolo', 1, 10, 1, {'lati': 'rotolo', 'up': 'testa', 'down': 'testa'}),
                                           ('manico_alto', 10, 11, 0.5, 'legno'), ('pomo_alto', 11, 12, 1, 'pomo')):
            m.cubo(f'{nome}_{lato}', (x - mezzo, y0, -mezzo), (x + mezzo, y1, mezzo), toppa)
            ossa[osso].append(m.cubi[-1])

    rullo('pezzo', 0.0, 'r')
    rullo('rullo_l', ASSE_L, 'l')
    m.cubo('carta', (-13, 1.5, -0.5), (-1, 9.5, 0.5), {'lati': 'bordo', 'north': 'retro', 'south': 'retro'})
    # La faccia della mappa prende tutta la seconda texture: (0, 0) in alto a sinistra per chi legge, u verso la mano destra, v verso le mani.
    m.cubi[-1]['faces']['south'] = {'texture': 1, 'uv': [0, 0, LARGO, ALTO]}
    ossa['foglio'].append(m.cubi[-1])
    lino = T['lino']
    m.immagini.append(('mod_pergamena_mappa_disegno', Toppa(LARGO, ALTO, lino[2]), []))
    m.locator.append({'ignore_inherited_scale': False, 'locked': False, 'name': 'socket_mappa', 'position': list(CENTRO_MAPPA),
                      'rotation': [0, 0, 0], 'type': 'locator', 'uuid': m.uuid('socket_mappa'), 'visibility': True})
    return m, ossa


def scrivi_modello(m, ossa):
    """Come `Modello.scrivi`, con tre ossa: `pezzo` (il rullo destro, nella mano), e sotto `foglio` e `rullo_l`."""
    from genera_ambienti import scrivi_png
    import os
    texture = []
    for i, (nome, tela, _) in enumerate(m.immagini):
        scrivi_png(os.path.join(CARTELLA, nome + '.png'), tela)
        texture.append({'folder': '', 'height': tela.h, 'id': str(i), 'internal': True, 'name': nome + '.png', 'relative_path': nome + '.png',
                        'render_mode': 'default', 'saved': True, 'uuid': m.uuid(nome + '.png'), 'uv_height': tela.h, 'uv_width': tela.w,
                        'visible': True, 'width': tela.w, 'wrap_mode': 'limited'})
    origini = {'pezzo': [0, 0, 0], 'foglio': [-1, 0, 0], 'rullo_l': [ASSE_L, 0, 0]}
    gruppi = [{'autouv': 0, 'color': 0, 'export': True, 'locked': False, 'name': nome, 'origin': origini[nome], 'rotation': [0, 0, 0],
               'uuid': m.uuid('osso/' + nome), 'visibility': True} for nome in ('pezzo', 'foglio', 'rullo_l')]
    figli = {nome: [c['uuid'] for c in cubi] for nome, cubi in ossa.items()}
    figli['foglio'].append(m.locator[0]['uuid'])
    albero = [{'children': [*figli['pezzo'], {'children': figli['foglio'], 'uuid': m.uuid('osso/foglio')},
                            {'children': figli['rullo_l'], 'uuid': m.uuid('osso/rullo_l')}], 'uuid': m.uuid('osso/pezzo')}]
    prima = m.immagini[0][1]
    file = {'ai_agents': 'claude-code', 'ai_used': True, 'elements': m.cubi + m.locator, 'groups': gruppi,
            'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': m.nome, 'outliner': albero,
            'resolution': {'height': prima.h, 'width': prima.w}, 'textures': texture}
    with open(os.path.join(CARTELLA, m.nome + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(file, ensure_ascii=False, indent='\t', sort_keys=True))


# ---- come sta nella mano --------------------------------------------------------------------------------------------------------
# Nella mano destra a riposo: il rullo va dove andrebbe la lama della spada (IMPUGNA), le dita girano attorno al manico verso il dietro del
# foglio (−Z della pergamena). L'origine è il pugno, 2,5 unità sotto il perno della mano, come per la spada.

def attacco():
    lama, filo = IMPUGNA['r']
    y, z = unitario(lama), unitario(tuple(-v for v in filo))
    x = genera_spada.croce(y, z)
    return tuple(tuple(c[i] for c in (x, y, z)) for i in range(3)), meno(PUGNI['r'], CORPO.perni['hand_r'])


ATTACCO = attacco()     # (rotazione nella mano, dove sta l'origine dal perno della mano)


def pergamena(p):
    """Nella posa: (rotazione, origine) della pergamena nel mondo del modello."""
    r, q = CORPO.mondo(p)['hand_r']
    giro, dove = ATTACCO
    return per(r, giro), piu(q, gira(r, dove))


def nel_mondo(p, punto_):
    r, o = pergamena(p)
    return piu(o, gira(r, punto_))


def pugno(p, lato):
    r, q = CORPO.mondo(p)[f'hand_{lato}']
    return piu(q, gira(r, meno(PUGNI[lato], CORPO.perni[f'hand_{lato}'])))


# ---- le pose -------------------------------------------------------------------------------------------------------------------

SU = gira(matrice((-INCLINA, 0, 0)), (0.0, 1.0, 0.0))       # il verso dei rulli, aperta in mano: in su e via da chi legge
DIETRO = gira(matrice((-INCLINA, 0, 0)), (0.0, 0.0, -1.0))  # il dietro del foglio, dove girano le dita
PRESA = (7.0, 22.5, -9.0)                                    # il pugno destro, aperta; il sinistro sta a −7 (14 unità d'asse)
TESTA = (-25.0, 0.0, 0.0)                                    # china sulla mappa
FERMA = posa(genera_spada.IN_PIEDI, ZERO, TESTA, genera_spada.FERMO)
OCCHI = (0.0, 1.56 / 0.75 * 16, -0.27 / 0.75 * 16)          # la camera della prima persona (ThirdPersonCamera: Height + EyeUp, EyeForward)
N = 20                                                       # i campioni di map_draw e map_stow
VISIBILE = 5                                                 # in map_draw si vede da qui (in map_stow fino a N − VISIBILE)
APRE = 12                                                    # da qui le mani la aprono: s va da 0 a 1 fino a N


def liscia(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def aperta(i):
    """s al campione i di map_draw."""
    return liscia((i - APRE) / (N - APRE))


def riposo():
    p = CORPO.posa(Animazioni(str(FILE)), 'idle', 0)
    c = posa(genera_spada.IN_PIEDI, p['torso']['rotation'], p['head']['rotation'],
             (p['upper_arm_l']['rotation'], (p['forearm_l']['rotation'][0], 0.0), p['hand_l']['rotation']))
    c['braccio_r'], c['gomito_r'], c['mano_r'] = p['upper_arm_r']['rotation'], p['forearm_r']['rotation'], p['hand_r']['rotation']
    m = CORPO.mondo(CORPO.ossa(c))
    fuori = {}
    for lato in 'lr':
        r, _ = m[f'hand_{lato}']
        fuori[lato] = pugno(CORPO.ossa(c), lato), (unitario(gira(r, IMPUGNA[lato][0])), unitario(gira(r, IMPUGNA[lato][1])))
    return c, fuori


def destra_draw():
    """La destra: alla bisaccia, su davanti al petto arrotolata, e poi verso destra mentre si apre."""
    c0, mani = riposo()
    chiavi = [(0, None, c0, *mani['r']),
              (VISIBILE, 'dolce', FERMA, (9.0, 16.0, 1.0), (unitario((0.35, -1.0, -0.25)), unitario((0.0, -0.25, -1.0)))),
              (9, 'dolce', FERMA, (5.0, 20.0, -6.5), (unitario((0.0, 0.4, -1.0)), unitario((0.0, -1.0, -0.4)))),
              (APRE, 'dolce', FERMA, (1.0, PRESA[1], PRESA[2]), (SU, DIETRO))]
    for i in range(APRE + 1, N + 1):
        chiavi.append((i, 'dritta', FERMA, (1.0 + 6.0 * aperta(i), PRESA[1], PRESA[2]), (SU, DIETRO)))
    return film(chiavi, 'r', (1.0, 7.0, 3.0))


def presa_sinistra(p, s):
    """Dove va il pugno sinistro, e i versi del suo rullo, con la pergamena aperta di s."""
    r, _ = pergamena(p)
    return nel_mondo(p, (-2.0 - 12.0 * s, 0.0, 0.0)), (gira(r, (0.0, 1.0, 0.0)), gira(r, (0.0, 0.0, -1.0)))


def sinistra_draw(destra):
    c0, mani = riposo()
    chiavi = [(0, None, c0, *mani['l']),
              (7, 'dolce', FERMA, (-3.5, 19.5, -6.0), (unitario((0.0, 0.6, -0.8)), unitario((0.0, -0.8, -0.6))))]
    for i in range(APRE, N + 1):
        chiavi.append((i, 'dolce' if i == APRE else 'dritta', FERMA, *presa_sinistra(destra[i], aperta(i))))
    return film(chiavi, 'l', (1.0, 7.0, 3.0))


def draw():
    destra, sbagli_r = destra_draw()
    sinistra, sbagli_l = sinistra_draw(destra)
    return gesto((destra, 'r'), (sinistra, 'l')), destra, sinistra, sbagli_r + sbagli_l


def hold(aperta_):
    """`map_hold`, 2,4 s in ciclo: le braccia come all'ultimo campione di map_draw; la testa scorre la mappa, appena."""
    pose = []
    for i in range(72 + 1):
        t = i / 72
        testa = (TESTA[0] + 2.0 * math.sin(2 * math.pi * t) ** 2, 4.0 * math.sin(2 * math.pi * t), 0.0)
        una = dict(aperta_)
        una['head'] = {'rotation': testa}
        pose.append(una)
    pose[-1] = pose[0]
    return pose


# ---- le misure -------------------------------------------------------------------------------------------------------------------

def intera(p):
    return {**{o: {'rotation': ZERO} for o in CORPO.padri}, **p}


def misure(clip, destra, sinistra, sbagli):
    for s in sbagli:
        print('    chiave al campione %d: pugno a %.2f, lama a %.1f°, filo a %.1f° (%d)' % s)
    for osso, limite in (('torso', 15), ('head', 30), ('hand_l', 60), ('hand_r', 60), ('upper_arm_l', 90), ('upper_arm_r', 90),
                         ('forearm_l', 90), ('forearm_r', 90)):
        piu_su = max(angolo(p[osso]['rotation']) for p in clip)
        print(f'    {osso} {piu_su:.0f}°' + (' OLTRE' if piu_su > limite else ''), end='')
    print()
    for i in range(0, N + 1):
        p = intera(clip[i])
        r, o = pergamena(p)
        l = presa_sinistra(p, aperta(i))[0]
        print(f'    {i:2d} ({i / FPS:.3f} s) s={aperta(i):.2f}  pugno r ' + ' '.join(f'{v:5.1f}' for v in pugno(p, 'r'))
              + '  pugno l ' + ' '.join(f'{v:5.1f}' for v in pugno(p, 'l')) + '  rullo l ' + ' '.join(f'{v:5.1f}' for v in l)
              + f'  scarto {math.dist(pugno(p, "l"), l):.2f}')
    p = intera(clip[N])
    r, o = pergamena(p)
    centro, faccia = nel_mondo(p, CENTRO_MAPPA), gira(r, (0.0, 0.0, 1.0))
    verso = unitario(meno(OCCHI, centro))
    print('  aperta: origine', ' '.join(f'{v:.2f}' for v in o), ' gradi della pergamena', ' '.join(f'{v:.1f}' for v in gradi(r)))
    print('  centro della mappa', ' '.join(f'{v:.2f}' for v in centro), ' faccia', ' '.join(f'{v:.3f}' for v in faccia))
    print(f'  dagli occhi {OCCHI[1]:.2f}, {OCCHI[2]:.2f}: distanza {math.dist(OCCHI, centro):.2f} unità ({math.dist(OCCHI, centro) * 0.75 / 16:.3f} m),'
          f' {math.degrees(math.asin(-meno(centro, OCCHI)[1] / math.dist(OCCHI, centro))):.1f}° sotto l\'orizzonte,'
          f' la faccia a {math.degrees(math.acos(sum(a * b for a, b in zip(verso, faccia)))):.1f}° dallo sguardo')
    giro, dove = ATTACCO
    print('  ATTACCO in hand_r: Transform3D(' + ', '.join(f'{v:.6g}' for v in [*giro[0], *giro[1], *giro[2]])
          + ', ' + ', '.join(f'{v / 16:.6g}' for v in dove) + ')')


def main():
    clip, destra, sinistra, sbagli = draw()
    ferma = clip[N]
    tenuta = hold(ferma)
    nuove = {'map_draw': (clip, 'hold'), 'map_hold': (tenuta, 'loop'), 'map_stow': (clip[::-1], 'hold')}
    if '--misure' in sys.argv:
        misure(clip, destra, sinistra, sbagli)
        return
    m, ossa = modello()
    scrivi_modello(m, ossa)
    file = json.loads(FILE.read_text(encoding='utf-8'))
    animatori = {i: a['name'] for i, a in next(a for a in file['animations'] if a['name'] == 'walk')['animators'].items()}
    dove = {a['name']: i for i, a in enumerate(file['animations'])}
    for nome, (pose, fine) in nuove.items():
        una = animazione(nome, pose, fine, animatori)
        if nome in dove:
            file['animations'][dove[nome]] = una
        else:
            file['animations'].append(una)
    with FILE.open('w', encoding='utf-8', newline='') as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(file, indent='\t', sort_keys=True, ensure_ascii=False))


if __name__ == '__main__':
    main()
