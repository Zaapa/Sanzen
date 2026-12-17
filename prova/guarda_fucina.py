"""Monta in build/da-guardare/fucina/ le pose del lavoro a mano (SNZ-277) come modelli fermi, da guardare o da far disegnare a Blockbench.

    python prova/guarda_fucina.py

Per ogni clip di base_fucina.bbmodel, a qualche campione: `<clip>_<campione>_fuori` (il corpo base intero, gli attrezzi, la postazione e gli effetti, come
lo vede chi guarda) e `<clip>_<campione>_occhi` (solo braccia, attrezzi, postazione ed effetti, girati perché la camera ferma della prima persona,
quella che `genera_fucina.py --misure` stampa, guardi lungo −Z: la vista `back` di Blockbench la guarda da dietro, come gli occhi). E due fogli:
`pezzi` (i quattro oggetti nei quattro stadi) e `attrezzi`. Le texture stanno dentro i file (`source`): fuori da gioco/ non le guarda nessuno.
Le postazioni (incudine, mantice, vasca, mola) sono i pezzi d'ambiente della Fucina, portati alla scala del corpo (16/12) e messi sotto il pezzo.
"""
from __future__ import annotations

import base64
import json
import math
import os
import uuid

import genera_fucina as gf
from creature import gira, gradi, matrice, meno, per, piu
from genera_ambienti import CARTELLA

USCITA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'build', 'da-guardare', 'fucina')
UNO = ((1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0))
AMBIENTE = 16 / 12          # un'unità d'un pezzo d'ambiente (1/16 m) in unità del corpo (1/16 m a scala 0,75)
BRACCIA = ('upper_arm_l', 'forearm_l', 'hand_l', 'upper_arm_r', 'forearm_r', 'hand_r')


def leggi(nome):
    with open(os.path.join(CARTELLA, nome + '.bbmodel'), encoding='utf-8') as f:
        return json.load(f)


class Montaggio:
    def __init__(self, nome):
        self.nome, self.cubi, self.texture, self.indici = nome, [], [], {}

    def tex(self, modello, t):
        chiave = t['relative_path']
        if chiave not in self.indici:
            with open(os.path.join(CARTELLA, chiave), 'rb') as f:
                dati = 'data:image/png;base64,' + base64.b64encode(f.read()).decode()
            self.indici[chiave] = len(self.texture)
            self.texture.append({'id': str(len(self.texture)), 'name': chiave, 'folder': '', 'relative_path': '', 'source': dati,
                                 'render_mode': t.get('render_mode', 'default'), 'uuid': str(uuid.uuid4()), 'width': t['width'], 'height': t['height'],
                                 'uv_width': t['uv_width'], 'uv_height': t['uv_height'], 'internal': True, 'saved': True, 'visible': True,
                                 'wrap_mode': 'limited'})
        return self.indici[chiave]

    def modello(self, nome, giro=UNO, dove=(0.0, 0.0, 0.0), scala=1.0, ossa=None, per_osso=None, senza=()):
        """I cubi di `nome`, girati di `giro` e messi in `dove`; `per_osso`: osso -> (giro, dove), al posto dei due, per i modelli con le ossa."""
        m = leggi(nome)
        gruppi = {g['uuid']: g['name'] for g in m['groups']}
        cubi = {e['uuid']: e for e in m['elements'] if e['type'] == 'cube'}
        indici = [self.tex(m, t) for t in m['textures']]

        def scendi(nodo, osso):
            osso = gruppi[nodo['uuid']]
            for figlio in nodo['children']:
                if isinstance(figlio, dict):
                    scendi(figlio, osso)
                elif figlio in cubi and (ossa is None or osso in ossa) and cubi[figlio]['name'] not in senza:
                    r, t = per_osso[osso] if per_osso else (giro, dove)
                    self.cubo(cubi[figlio], r, t, scala, indici)
        for nodo in m['outliner']:
            scendi(nodo, None)

    def cubo(self, c, r, t, scala, indici):
        o = piu(t, gira(r, tuple(v * scala for v in c['origin'])))
        giro = per(r, matrice(c.get('rotation') or (0, 0, 0)))
        facce = {lato: {'texture': None if f.get('texture') is None else indici[f['texture']], 'uv': f['uv']} for lato, f in c['faces'].items()}
        self.cubi.append({'name': f'{c["name"]}_{len(self.cubi)}', 'type': 'cube', 'uuid': str(uuid.uuid4()), 'box_uv': False, 'autouv': 0, 'color': 0,
                          'export': True, 'locked': False, 'origin': list(o), 'rotation': list(gradi(giro)), 'faces': facce,
                          'from': [o[i] + (c['from'][i] - c['origin'][i]) * scala for i in range(3)],
                          'to': [o[i] + (c['to'][i] - c['origin'][i]) * scala for i in range(3)]})

    def girato(self, w, centro):
        """Tutto girato di `w` attorno a `centro`, che va nell'origine."""
        for c in self.cubi:
            o = gira(w, meno(c['origin'], centro))
            d = [a - b for a, b in zip(c['from'], c['origin'])], [a - b for a, b in zip(c['to'], c['origin'])]
            c['origin'], c['rotation'] = list(o), list(gradi(per(w, matrice(c['rotation']))))
            c['from'], c['to'] = [o[i] + d[0][i] for i in range(3)], [o[i] + d[1][i] for i in range(3)]

    def scrivi(self):
        os.makedirs(USCITA, exist_ok=True)
        g = str(uuid.uuid4())
        file = {'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': self.nome, 'elements': self.cubi,
                'groups': [{'name': 'tutto', 'origin': [0, 0, 0], 'rotation': [0, 0, 0], 'uuid': g, 'export': True, 'visibility': True}],
                'outliner': [{'uuid': g, 'children': [c['uuid'] for c in self.cubi]}], 'resolution': {'width': 64, 'height': 64}, 'textures': self.texture}
        with open(os.path.join(USCITA, self.nome + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
            json.dump(file, f, ensure_ascii=False, indent='\t')


# ---- il corpo in posa, gli attrezzi, le postazioni ----------------------------------------------------------------------------------

def corpo(m, p, ossa=None):
    mondo = gf.CORPO.mondo(gf.intera(p))
    per_osso = {o: (r, meno(q, gira(r, gf.CORPO.perni[o]))) for o, (r, q) in mondo.items() if o in gf.CORPO.perni}
    m.modello('base', ossa=ossa, per_osso=per_osso)


def attrezzi(m, p, nome):
    for modello, (r, o) in gf.attrezzi(p, nome).items():
        m.modello(modello, r, o)
    return gf.attrezzi(p, nome)


def ambiente(m, nome, giro_y, dove):
    # Il martello che sta posato sull'incudine, e la spada nella vasca, qui confonderebbero: restano fuori.
    m.modello(nome, matrice((0, giro_y, 0)), dove, AMBIENTE, senza=('manico', 'martello', 'spada', 'guardia'))


def postazione(m, nome, pose, i, tenuti):
    """La postazione della clip messa dove la posa la vuole, e gli effetti."""
    p = pose[i]
    pezzo = next(((r, o, k) for k, (r, o) in tenuti.items() if k.startswith('mod_pezzo')), None)
    if nome in ('forge_hammer', 'forge_rivet'):
        r, o, k = pezzo
        c = piu(o, gira(r, gf.colpo(k.split('_')[3])))
        ambiente(m, 'amb_incudine', 0, (c[0], c[1] - 1.0 - 15 * AMBIENTE, c[2]))
        if nome == 'forge_hammer' and i in (4, 5, 6):
            scintille(m, c, 'burst', i - 3)
    elif nome == 'forge_bellows':
        mondo = gf.punti_visti(pose[0], nome)
        mezzo = tuple((a + b) / 2 for a, b in zip(mondo['pugno l'], mondo['pugno r']))
        punta = tuple(v * AMBIENTE for v in gira(matrice((0, 90, 0)), (-10.74, 21.5, 0.0)))
        ambiente(m, 'amb_mantice', 90, meno(mezzo, punta))
    elif nome in ('forge_quench', 'forge_quench_lift'):
        r, o, k = pezzo
        ultimo = pose[-1] if nome == 'forge_quench' else pose[0]
        r2, o2 = gf.attrezzi(ultimo, 'forge_quench')[k]
        pelo = piu(o2, gira(r2, (0.0, 0.0, -8.0)))           # dove il pezzo entra nell'acqua, immerso
        punta = piu(o2, gira(r2, (0.0, 0.0, -14.0)))
        ambiente(m, 'amb_vasca', 90, (punta[0], pelo[1] - 8 * AMBIENTE, punta[2] - 8 * AMBIENTE))
        if (nome == 'forge_quench' and i == len(pose) - 1) or (nome == 'forge_quench_lift' and i == 0):
            vapore(m, pelo, 20)
    elif nome == 'forge_grind':
        r, o, k = pezzo
        contatto = piu(o, gira(r, (0.0, -0.5, -3.0)))
        ambiente(m, 'amb_mola', 90, (contatto[0], contatto[1] - 18 * AMBIENTE, contatto[2]))
        scintille(m, contatto, 'stream', 6)
    elif nome == 'forge_pour':
        r, o = tenuti['mod_crogiolo_colata']
        becco = piu(o, gira(r, (3.5, 1.0, -2.5)))
        if i >= 20:
            m.modello('mod_getto_colata', UNO, becco)
    elif nome == 'forge_string':
        r, o = tenuti['mod_arco_corto']
        m.modello('mod_corda_arco', r, piu(o, gira(r, (0.0, 3.5, 0.0))))


def scintille(m, dove, clip, k):
    s, ossa, c = gf.scintille()
    pose = c[clip][0]
    per_osso = {o: (UNO, piu(dove, pose[k][o]['position'])) for o in ossa}
    per_osso['pezzo'] = (UNO, dove)
    m.modello('mod_scintille_fucina', ossa=set(ossa), per_osso=per_osso)


def vapore(m, dove, k):
    _, ossa, c = gf.vapore()
    pose = c['steam'][0]
    per_osso = {o: (UNO, piu(dove, pose[k][o]['position'])) for o in ossa}
    m.modello('mod_vapore_tempra', ossa=set(ossa), per_osso=per_osso)


def occhi(m, avanti):
    destra = gf.unitario(gf.croce(avanti, (0.0, 1.0, 0.0)))
    su = gf.croce(destra, avanti)
    m.girato((destra, su, tuple(-v for v in avanti)), gf.OCCHI)
    # Ciò che sta dietro gli occhi, o fuori dal campo della camera (72° in alto, 16:9 di lato), non si vede: fuori. Così Blockbench, che
    # inquadra tutto ciò che c'è, inquadra quasi ciò che vedrebbero gli occhi.
    alto, largo = math.tan(math.radians(gf.CAMPO / 2 + 4)), math.tan(math.radians(gf.CAMPO / 2)) * 16 / 9 + 0.1
    m.cubi = [c for c in m.cubi if c['origin'][2] < -1.0 and abs(c['origin'][1]) <= -c['origin'][2] * alto and abs(c['origin'][0]) <= -c['origin'][2] * largo]


# I campioni da guardare, per clip: (campione, che cosa si vede).
CAMPIONI = {
    'forge_bellows': [(0, 'leva in alto'), (5, 'leva tirata giù')],
    'forge_pour': [(0, 'crogiolo dritto'), (30, 'crogiolo girato, il getto')],
    'forge_hammer': [(0, 'martello alzato'), (3, 'il colpo'), (5, 'il rimbalzo, le scintille')],
    'forge_quench': [(0, 'si guarda il colore'), (18, 'immerso, il vapore')],
    'forge_grind': [(7, 'a metà tratto, le scintille')],
    'forge_rivet': [(0, 'martello pronto'), (2, 'il colpo sul ribattino')],
    'forge_string': [(0, 'la destra alla presa'), (9, 'la corda alla punta')],
}


def main():
    nuove = gf.tutte()
    for nome, campioni in CAMPIONI.items():
        pose = nuove[nome][0]
        avanti = gf.camera(pose, nome)
        for i, _ in campioni:
            for vista in ('fuori', 'occhi'):
                m = Montaggio(f'{nome}_{i:02d}_{vista}')
                corpo(m, pose[i], None if vista == 'fuori' else BRACCIA)
                tenuti = attrezzi(m, pose[i], nome)
                postazione(m, nome, pose, i, tenuti)
                if vista == 'occhi':
                    occhi(m, avanti)
                m.scrivi()
    m = Montaggio('pezzi')
    for riga, oggetto in enumerate(gf.OGGETTI):
        for colonna, stadio in enumerate(gf.STADI):
            m.modello(f'mod_pezzo_{oggetto}_{stadio}', UNO, (colonna * 12.0, 0.0, riga * 16.0))
    m.scrivi()
    m = Montaggio('attrezzi')
    for k, (nome, dove) in enumerate((('mod_martello_fabbro', (0, 0, 0)), ('mod_pinza_fabbro', (8, 0, 0)), ('mod_crogiolo_colata', (16, 0, -2)),
                                      ('mod_getto_colata', (24, 9, -2)))):
        m.modello(nome, UNO, dove)
    scintille(m, (34.0, 0.0, -4.0), 'burst', 4)
    vapore(m, (44.0, 0.0, -4.0), 20)
    m.scrivi()


if __name__ == '__main__':
    main()
