"""Disegna i vestiti e i capelli PROVVISORI di SNZ-121 in gioco/asset/modelli: abito_*.bbmodel e PNG, senza librerie.

Servono a provare la scelta dell'aspetto: quelli veri li fa l'artista (SNZ-120), in Blockbench, con le stesse regole
(ARCHITETTURA 7.4, «I vestiti e l'aspetto»). Ogni file ripete le ossa di base.bbmodel, coi suoi cubi. Le parti da tingere
sono dipinte coi quattro toni chiave 'tinta'; cinture, bottoni e suole coi loro colori.
Dopo: strumenti/verifica_modelli --correggi. Riscrive i file da capo: chi ne rifa' uno lo toglie prima da VESTITI.

    python prova/genera_vestiti.py
"""
import json
import os
import random
import uuid

from genera_ambienti import CARTELLA, LATI, T, Toppa, scrivi_png

# Chiaro, principale, scuro, più scuro: l'ordine dei toni di gioco/dati/tinte.json.
TINTA = ['#e8e8ec', '#d2d2d8', '#babac2', '#a0a0aa']
TONI = [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in TINTA]
CHIARO, PRINCIPALE, SCURO, PIU_SCURO = TONI

with open(os.path.join(CARTELLA, 'base.bbmodel'), encoding='utf-8') as f:
    BASE = json.load(f)


class Vestito:
    def __init__(self, nome, lato=64):
        self.nome, self.r = nome, random.Random(nome)
        self.tela = Toppa(lato, lato, None)
        self.x = self.y = self.alta = 0
        self.cubi = []  # (osso, cubo)

    def uuid(self, nome):
        return str(uuid.uuid5(uuid.NAMESPACE_URL, f'sanzen/{self.nome}/{nome}'))

    def stoffa(self, w, h):
        """Come la pelle del corpo: il tono principale e piastrelle di toni vicini; l'orlo in basso è più scuro."""
        t = Toppa(w, h, PRINCIPALE)
        for _ in range(w * h // 8):
            t.rett(self.r.randint(-1, w - 1), self.r.randint(-1, h - 1), self.r.randint(1, 3), self.r.randint(1, 2),
                   self.r.choice((CHIARO, SCURO, SCURO, PRINCIPALE)))
        return t

    def posto(self, w, h):
        """Il prossimo rettangolo libero, a file."""
        if self.x + w > self.tela.w:
            self.x, self.y, self.alta = 0, self.y + self.alta, 0
        assert self.y + h <= self.tela.h, f'{self.nome}: la texture è piena'
        dove = self.x, self.y
        self.x, self.alta = self.x + w, max(self.alta, h)
        return dove

    def cubo(self, osso, nome, da, a, decora=None, senza=()):
        """Un guscio sull'osso. `decora(lato, toppa)` ci dipinge sopra; `senza` sono le facce che non si disegnano."""
        dx, dy, dz = (int(a[i] - da[i]) for i in range(3))
        misure = {'north': (dx, dy), 'south': (dx, dy), 'east': (dz, dy), 'west': (dz, dy), 'up': (dx, dz), 'down': (dx, dz)}
        facce = {}
        for lato in LATI:
            w, h = misure[lato]
            if lato in senza:
                facce[lato] = {'texture': None, 'uv': [0, 0, w, h]}
                continue
            t = self.stoffa(w, h)
            if decora:
                decora(lato, t)
            x, y = self.posto(w, h)
            for j in range(h):
                self.tela.p[y + j][x:x + w] = t.p[j]
            facce[lato] = {'texture': 0, 'uv': [x, y, x + w, y + h]}
        self.cubi.append((osso, {
            'autouv': 0, 'box_uv': False, 'color': 0, 'export': True, 'faces': facce, 'from': list(da), 'locked': False,
            'name': nome, 'origin': [(da[i] + a[i]) / 2 for i in range(3)], 'rotation': [0, 0, 0], 'to': list(a),
            'type': 'cube', 'uuid': self.uuid(nome)}))

    def due(self, osso, nome, da, a, decora=None, senza=()):
        """Lo stesso guscio a sinistra (x < 0) e, a specchio, a destra."""
        self.cubo(osso + '_l', nome + '_l', da, a, decora, senza)
        specchio = {'east': 'west', 'west': 'east'}
        self.cubo(osso + '_r', nome + '_r', (-a[0], da[1], da[2]), (-da[0], a[1], a[2]), decora, [specchio.get(s, s) for s in senza])

    def scrivi(self):
        scrivi_png(os.path.join(CARTELLA, self.nome + '.png'), self.tela)
        nomi = {g['uuid']: g['name'] for g in BASE['groups']}

        def ramo(nodo):
            osso = nomi[nodo['uuid']]
            figli = [ramo(c) for c in nodo['children'] if isinstance(c, dict)]
            return {'children': figli + [c['uuid'] for o, c in self.cubi if o == osso], 'uuid': self.uuid('osso ' + osso)}
        lato = self.tela.w
        modello = {
            'ai_agents': 'claude-code', 'ai_used': True, 'elements': [c for _, c in self.cubi],
            'groups': [{**g, 'uuid': self.uuid('osso ' + g['name'])} for g in BASE['groups']],
            'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': self.nome,
            'outliner': [ramo(n) for n in BASE['outliner']], 'resolution': {'height': lato, 'width': lato},
            'textures': [{'folder': '', 'height': lato, 'id': '0', 'internal': True, 'name': self.nome + '.png',
                          'relative_path': self.nome + '.png', 'render_mode': 'default', 'saved': True,
                          'uuid': self.uuid('texture'), 'uv_height': lato, 'uv_width': lato, 'visible': True, 'width': lato,
                          'wrap_mode': 'limited'}]}
        with open(os.path.join(CARTELLA, self.nome + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(json.dumps(modello, ensure_ascii=False, indent='\t', sort_keys=True))


# ---- decorazioni ------------------------------------------------------------------------------------------------

FIANCHI = ('north', 'south', 'east', 'west')


def orlo(lato, t):
    if lato in FIANCHI:
        t.rett(0, t.h - 1, t.w, 1, PIU_SCURO)


def collo_e_bottoni(lato, t):
    if lato == 'north':
        t.rett(t.w // 2 - 1, 0, 2, t.h, CHIARO)
        for y in range(1, t.h, 2):
            t.punto(t.w // 2, y, T['legno scuro'][1])


def cintura(lato, t):
    if lato in FIANCHI:
        t.rett(0, 1, t.w, 1, T['legno scuro'][1])
        if lato == 'north':
            t.rett(t.w // 2 - 1, 1, 2, 1, T['oro'][1])


def vita(lato, t):
    if lato in FIANCHI:
        t.rett(0, 0, t.w, 1, PIU_SCURO)


def suola(lato, t):
    if lato in FIANCHI:
        t.rett(0, t.h - 1, t.w, 1, T['legno scuro'][0])
    if lato == 'down':
        t.rett(0, 0, t.w, t.h, T['legno scuro'][0])


def ciocche(lato, t):
    """I capelli cadono: righe in piedi invece delle piastrelle."""
    r = random.Random(f'{lato}{t.w}{t.h}')
    for x in range(t.w):
        t.rett(x, 0, 1, t.h, r.choice((PRINCIPALE, PRINCIPALE, SCURO, CHIARO)))
        if r.random() < 0.5:
            t.rett(x, r.randrange(t.h), 1, 2, r.choice((SCURO, PIU_SCURO)))


# ---- i vestiti ---------------------------------------------------------------------------------------------------
#
# Ogni guscio contiene il suo pezzo del corpo con mezza unità di margine per lato, e ne ha il nome. I pantaloni stanno
# dentro la vita dei pantaloni, la camicia dentro i pantaloni, la falda della tunica sopra tutti e due.

def capelli_corti():
    v = Vestito('abito_capelli_corti')
    v.cubo('head', 'calotta', (-4.5, 33.5, -4.5), (4.5, 36.5, 4.5), ciocche)
    v.cubo('head', 'nuca', (-4.5, 30.5, -0.5), (4.5, 33.5, 4.5), ciocche)
    return v


def capelli_lunghi():
    v = Vestito('abito_capelli_lunghi')
    v.cubo('head', 'calotta', (-4.5, 33.5, -4.5), (4.5, 36.5, 4.5), ciocche)
    v.cubo('head', 'nuca', (-4.5, 27.5, -0.5), (4.5, 33.5, 4.5), ciocche)
    v.cubo('head', 'coda', (-3.5, 22.5, 3), (3.5, 28.5, 5), ciocche)
    return v


def busto(v, davanti):
    v.cubo('torso', 'petto', (-5.5, 21.5, -3.5), (5.5, 27.5, 2.5), davanti)
    v.cubo('torso', 'addome', (-4, 18.5, -2.5), (4, 21.5, 2.5), davanti)


def camicia():
    v = Vestito('abito_sopra_camicia')
    busto(v, collo_e_bottoni)
    v.due('upper_arm', 'braccio', (-8.5, 24, -2), (-4.5, 28, 2))
    v.due('forearm', 'giunto_gomito', (-8.5, 20, -2), (-4.5, 24, 2))
    v.due('forearm', 'avambraccio', (-8.5, 17, -2), (-4.5, 20, 2), orlo)
    return v


def tunica():
    v = Vestito('abito_sopra_tunica')
    busto(v, None)
    v.due('upper_arm', 'braccio', (-8.5, 24, -2), (-4.5, 28, 2), orlo)
    v.cubo('pelvis', 'falda', (-6, 16, -3.5), (6, 20, 3.5), lambda lato, t: (orlo(lato, t), cintura(lato, t)))
    return v


def bacino(v):
    v.cubo('pelvis', 'bacino', (-5.5, 16.5, -3), (5.5, 19.5, 3), vita)


def pantaloni():
    v = Vestito('abito_sotto_pantaloni')
    bacino(v)
    v.due('thigh', 'coscia', (-5, 11.5, -2.5), (0, 17.5, 2.5))
    v.due('shin', 'giunto_ginocchio', (-5, 8.5, -2.5), (0, 11.5, 2.5))
    v.due('shin', 'stinco', (-5, 2.5, -2.5), (0, 8.5, 2.5), orlo)
    return v


def pantaloni_corti():
    v = Vestito('abito_sotto_corti')
    bacino(v)
    v.due('thigh', 'coscia', (-5, 12.5, -2.5), (0, 17.5, 2.5), orlo)
    return v


def scarpe_basse():
    v = Vestito('abito_scarpe_basse')
    v.due('foot', 'piede', (-6, -0.5, -5.5), (0, 2.5, 2.5), suola)
    return v


VESTITI = (capelli_corti, capelli_lunghi, camicia, tunica, pantaloni, pantaloni_corti, scarpe_basse)


def tavolozza():
    """I quattro toni chiave in tavolozza.json; i colori degli altri restano com'erano."""
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = [v for v in json.load(f)['colors'] if not v['name'].startswith('tinta, ')]
    voci += [{'color': c, 'name': f'tinta, {n}'} for c, n in zip(TINTA, ('chiaro', 'principale', 'scuro', 'più scuro'))]
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


if __name__ == '__main__':
    tavolozza()
    for vestito in VESTITI:
        modello = vestito()
        modello.scrivi()
        print(modello.nome, 12 * len(modello.cubi), 'triangoli')
