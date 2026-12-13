"""Prova gli stili di faccia (SNZ-146, tappa 1): tre stili, sei espressioni e uno sguardo di lato, su due personaggi.
Niente entra in gioco/.

    python prova/genera_facce.py CARTELLA [--mercanti CARTELLA_MODELLI]

Scrive in CARTELLA, per ogni stile: facce_<stile>.bbmodel (le teste in griglia, con in fondo le teste dei mercanti per
confronto) e persona_<stile>.bbmodel (il corpo vestito, faccia neutra), con una texture sola, incorporata. In
CARTELLA/modulo/ mette la faccia come starebbe nel gioco, con le sue ossa e le pose come animazioni, da dare a
verifica_modelli. Poi controlla coi numeri.

Una faccia è un elenco di pezzi, ognuno col suo osso. Una posa dice dove sta ogni pezzo: il piano davanti (z), lo
spostamento e il giro. Un pezzo che la posa non nomina sta dentro la testa, e non si vede: così si cambia disegno senza
shader e senza accendere o spegnere nodi. La pelle è a z = -4; il modello guarda -Z e la sua sinistra è a x < 0.
"""
import argparse
import base64
import json
import math
import os
import shutil
import struct
import uuid
import zlib

from foglio_vestiti import DATI, applica, attorno, leggi_json, leggi_png
from genera_ambienti import CARTELLA, LATI, Toppa

PELLE = -4
DENTRO = -3          # il piano davanti di un pezzo nascosto: un'unità sotto la pelle


def rgb(c):
    return tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))


TINTE = {t['id']: [rgb(c) for c in t['tones']] for t in leggi_json(DATI, 'tinte.json')['entries']}
ARGILLA = TINTE['skin_clay']                                              # i toni chiave della pelle: li tinge già il gioco
CAPELLI = [rgb(c) for c in ('#e8e8ec', '#d2d2d8', '#babac2', '#a0a0aa')]  # i toni chiave «tinta»: qui il colore dei capelli
IRIDE = [rgb('#4a9bd0'), rgb('#2f6fa8')]                                  # i toni chiave degli occhi, da tingere
COLORI = {
    '.': None, 's': ARGILLA[0], 'a': ARGILLA[1], 'S': ARGILLA[3], 'C': CAPELLI[2], 'K': CAPELLI[3], 'i': IRIDE[0], 'I': IRIDE[1],
    'W': rgb('#ece7dc'), 'H': rgb('#faf6ee'), 'w': rgb('#b9b3ac'), 'P': rgb('#1b1c22'), 'L': rgb('#25252e'), 'R': rgb('#832839'),
    'r': rgb('#a33b48'), 'T': rgb('#ece2c2')}


# ---- i pezzi -------------------------------------------------------------------------------------------------------

class Pezzo:
    """Un cubo col suo osso. `righe` è il davanti, dall'alto; di un pezzo sinistro si scrive dal naso verso l'orecchio, e il
    destro è a specchio. `lati`: il colore degli altri lati, None se non si disegnano (una piastra)."""

    def __init__(self, osso, x, y, righe, lati=None, spesso=1, piano=None, densita=1):
        largo, alto = len(righe[0]) / densita, len(righe) / densita
        assert largo == int(largo) and alto == int(alto) and len({len(r) for r in righe}) == 1, osso
        self.osso, self.righe, self.lati, self.densita = osso, righe, lati, densita
        # A riposo il piano davanti sta sulla mezza unità (ARCHITETTURA 7.4): gli ottavi li danno le pose.
        self.davanti = piano if piano is not None else -4.5 if lati is None else -5
        self.da, self.a = [x, y, self.davanti], [x + int(largo), y + int(alto), self.davanti + spesso]
        self.perno = [(p + q) / 2 for p, q in zip(self.da, self.a)]

    def specchio(self):
        s = Pezzo.__new__(Pezzo)
        s.__dict__.update(self.__dict__)
        s.osso, s.righe = self.osso[:-2] + '_r', [r[::-1] for r in self.righe]
        s.da, s.a = [-self.a[0], *self.da[1:]], [-self.da[0], *self.a[1:]]
        s.perno = [-self.perno[0], *self.perno[1:]]
        return s


def due(*dati, **altro):
    p = Pezzo(*dati, **altro)
    return [p, p.specchio()]


class Stile:
    """`pose`: parte -> nome -> {osso senza lato: (piano davanti, dx, dy, gradi)}; dx e gradi sono della sinistra, a destra a
    specchio. `sempre`: i pezzi fermi. `sguardo`: di quanto si spostano le due pupille, se a riposo stanno in mezzo all'occhio."""

    def __init__(self, nome, pezzi, sopracciglia, occhi, bocche, sempre, sguardo=None):
        self.sguardo, self.nome, self.pezzi, self.sempre = sguardo, nome, {p.osso: p for p in pezzi}, sempre
        self.pose = {'brows': sopracciglia, 'eyes': occhi, 'mouth': bocche}

    def posa(self, parte, nome, guarda=0):
        """Osso -> (piano, dx, dy, gradi) dei pezzi che si vedono. `guarda`: -1 verso x < 0, 1 verso x > 0. Dove a riposo le
        pupille stanno dalla parte del naso, se ne sposta una sola, di un texel: l'altra guarda già di là."""
        fuori = {}
        for osso, (piano, dx, dy, gradi) in self.pose[parte][nome].items():
            for intero, segno in [(osso, 1)] if osso in self.pezzi else [(osso + '_l', 1), (osso + '_r', -1)]:
                passo = 0
                if intero.startswith('pupil'):
                    passo = guarda * self.sguardo if self.sguardo else guarda * (guarda == -segno)
                fuori[intero] = (piano, dx * segno + passo, dy, gradi * segno)
        return fuori

    def espressione(self, sopracciglia, occhi, bocca, guarda=0):
        return {**{o: (p, 0, 0, 0) for o, p in self.sempre.items()}, **self.posa('brows', sopracciglia),
                **self.posa('eyes', occhi, guarda), **self.posa('mouth', bocca)}


# Le espressioni sono combinazioni di pose: sopracciglia, occhi, bocca, sguardo.
ESPRESSIONI = {
    'neutra': ('neutral', 'open', 'neutral'), 'felice': ('happy', 'happy', 'smile'), 'arrabbiata': ('angry', 'angry', 'angry'),
    'spaventata': ('scared', 'wide', 'scared'), 'occhi_chiusi': ('neutral', 'closed', 'neutral'),
    'parla': ('neutral', 'open', 'open'), 'guarda_di_lato': ('neutral', 'open', 'neutral', 1)}

# Le sopracciglia a rilievo, comuni ad A e B: davanti alla calotta dei capelli, dietro le frange.
SOPRACCIGLIA = {'neutral': {'brow': (-5.25, 0, 0, 0)}, 'happy': {'brow': (-5.25, 0, 0.5, 6)},
                'angry': {'brow': (-5.25, 0, -0.5, -20)}, 'scared': {'brow': (-5.25, 0, 0.5, 20)}}


def rilievo():
    """A: tutto a cubetti. Anche l'occhio è un cubo, e la pupilla un altro davanti; la bocca è fatta di tre pezzi che si muovono.
    Due pezzi uno davanti all'altro non hanno mai un fianco in comune: per questo i sedicesimi."""
    pezzi = [
        *due('brow_l', -3.5, 32, ['CKC'], 'K', 2), *due('eye_l', -3, 29.5, ['WW', 'WW', 'WW'], 'w', piano=-4.5),
        *due('pupil_l', -2.5, 30, ['P', 'I'], 'P'), *due('lash_l', -3, 30, ['LL'], 'L', piano=-3),
        *due('cheek_l', -3.5, 30, ['sss'], 'a', piano=-2), Pezzo('nose', -1, 30, ['ss', 'SS'], 'a', 2, piano=-6),
        Pezzo('lip', -1, 28.5, ['LL'], 'L', piano=-4.5), *due('lip_corner_l', -2, 28.5, ['L'], 'L', piano=-4.5),
        Pezzo('mouth_small', -1, 28, ['RR'], 'L', piano=-3), Pezzo('mouth_wide', -2, 28, ['LTTL', 'LRRL'], 'L', piano=-2),
        Pezzo('teeth', -2, 28, ['TTTT'], 'T', piano=-1)]
    aperto = {'eye': (-4.25, 0.0625, 0.4375, 0), 'pupil': (-4.75, 0.5, 0, 0)}
    return Stile('a_rilievo', pezzi, SOPRACCIGLIA, {
        'open': aperto, 'angry': aperto, 'closed': {'lash': (-4.5, 0, 0, 0)}, 'happy': {**aperto, 'cheek': (-5, 0, -0.125, 0)},
        'wide': {**aperto, 'pupil': (-4.75, 0.5, 0.25, 0)}}, {
        'neutral': {'lip': (-4.5, 0, 0, 0), 'lip_corner': (-4.5, 0, 0, 0)},
        'smile': {'lip': (-4.5, 0, -0.25, 0), 'lip_corner': (-4.5, -0.0625, 0.625, 0)},
        'angry': {'lip': (-4.5, 0, 0.5, 0), 'lip_corner': (-4.5, -0.0625, -0.5, 0), 'teeth': (-4.25, 0, 0.0625, 0)},
        'scared': {'lip': (-4.5, 0, 0.5, 0), 'lip_corner': (-4.5, 0, -0.25, 0), 'mouth_small': (-4.25, 0, 0, 0)},
        'open': {'mouth_wide': (-4.375, 0, 0, 0)}}, {'nose': -6})


PIASTRA = PELLE - 0.125    # 6 mm davanti alla pelle, a scala 0,75
SOPRA = PIASTRA - 0.125


def pixel():
    """B: occhi e bocca disegnati a texel su piastre a filo della pelle, che si danno il cambio; sopracciglia e naso a rilievo."""
    pezzi = [
        *due('brow_l', -3.5, 32, ['CKC'], 'K', 2), Pezzo('nose', -1, 30, ['sS'], 'a', 2, piano=-5.5),
        *due('eye_l', -3, 30, ['WW', 'WW', 'WW']), *due('pupil_l', -2, 30, ['P', 'I'], piano=-5),
        *due('pupil_small_l', -2, 31, ['P'], piano=-3), *due('eye_happy_l', -4, 30, ['.L.', 'L.L'], piano=-2.5),
        *due('eye_closed_l', -4, 30, ['aa.', 'LLL'], piano=-2),
        Pezzo('mouth_neutral', -3, 28, ['.LLLL.', '..SS..']), Pezzo('mouth_smile', -3, 28, ['LTTTTL', '.LRRL.'], piano=-3),
        Pezzo('mouth_angry', -3, 28, ['.LLLL.', 'LTTTTL'], piano=-2.5),
        Pezzo('mouth_scared', -3, 28, ['L.LL.L', '.L..L.'], piano=-2), Pezzo('mouth_open', -3, 28, ['.LTTL.', '.LRRL.'], piano=-1.5)]
    aperto = {'eye': (PIASTRA, 0, 0, 0), 'pupil': (SOPRA, 0, 0, 0)}
    return Stile('b_pixel', pezzi, SOPRACCIGLIA, {
        'open': aperto, 'angry': aperto, 'closed': {'eye_closed': (PIASTRA, 0, 0, 0)},
        'happy': {'eye_happy': (PIASTRA, 0, 0, 0)}, 'wide': {'eye': (PIASTRA, 0, 0, 0), 'pupil_small': (SOPRA, 0, 0, 0)}},
        {n: {'mouth_' + n: (PIASTRA, 0, 0, 0)} for n in ('neutral', 'smile', 'angry', 'scared', 'open')}, {'nose': -5.5})


def fine():
    """C: tutto disegnato, sopracciglia comprese, a densità doppia (due texel per unità): iride, riflesso, ciglia. Solo il naso
    sporge. Occhi e sopracciglia stanno mezza unità più in basso, perché la calotta dei capelli passa davanti al disegno.
    La piastra della bocca passa davanti a quelle degli occhi: hanno una riga in comune."""
    def d(*dati, **altro):
        return due(*dati, densita=2, **altro)

    def uno(*dati, **altro):
        return Pezzo(*dati, densita=2, **altro)
    pezzi = [
        *d('brow_l', -4, 31.5, ['KCCCC.', '.KKKKC'], piano=-5), uno('nose', -0.5, 29.5, ['sa', 'SS'], 'a', piano=-5),
        *d('eye_l', -4, 29, ['......', '.LLLLL', '.WWWW.', '.WWWW.', '.wWWw.', '..SS..']),
        *d('pupil_l', -3, 29, ['..HP', '..PP', '..iI', '....'], piano=-5),
        *d('eye_happy_l', -4, 29, ['......', '..LL..', '.LLLL.', 'LL..LL', 'L....L', '......'], piano=-3),
        *d('eye_closed_l', -4, 29, ['......', '.aaaa.', '.aaaa.', 'L....L', 'LLLLLL', '..SS..'], piano=-2.5),
        *d('eye_angry_l', -4, 29, ['......', '....LL', '.LLLLL', '.LWWW.', '.wWWw.', '..SS..'], piano=-2),
        *d('pupil_angry_l', -3, 29, ['....', '..PP', '..iI', '....'], piano=-1.5),
        *d('eye_wide_l', -4, 29, ['.LLLL.', 'LWWWWL', '.WWWW.', '.WWWW.', '.WWWW.', '..ww..'], piano=-1),
        *d('pupil_small_l', -3, 29, ['....', '..PP', '..iP', '....'], piano=-0.5),
        uno('mouth_neutral', -3, 28, ['............', '............', '...LLLLLL...', '....SSSS....']),
        uno('mouth_smile', -3, 28, ['............', '.LLLLLLLLLL.', '.LTTTTTTTTL.', '..LLRRRRLL..'], piano=-3),
        uno('mouth_angry', -3, 28, ['............', '..LLLLLLLL..', '.LTTLTTLTTL.', '.LLLLLLLLLL.'], piano=-2.5),
        uno('mouth_scared', -3, 28, ['............', '.LL..LL..LL.', 'LLLLLLLLLLLL', 'L..LL..LL..L'], piano=-2),
        uno('mouth_open', -3, 28, ['............', '...LLLLLL...', '...LTTTTL...', '...LRrrRL...'], piano=-1.5)]
    return Stile('c_fine', pezzi, {
        'neutral': {'brow': (-4.375, 0.125, 0.25, 0)}, 'happy': {'brow': (-4.375, 0.125, 0.5, 4)},
        'angry': {'brow': (-4.375, 0.125, -0.25, -18)}, 'scared': {'brow': (-4.375, 0.125, 0.5, 14)}}, {
        'open': {'eye': (PIASTRA, 0, 0, 0), 'pupil': (SOPRA, 0, 0, 0)}, 'closed': {'eye_closed': (PIASTRA, 0, 0, 0)},
        'happy': {'eye_happy': (PIASTRA, 0, 0, 0)}, 'angry': {'eye_angry': (PIASTRA, 0, 0, 0), 'pupil_angry': (SOPRA, 0, 0, 0)},
        'wide': {'eye_wide': (PIASTRA, 0, 0, 0), 'pupil_small': (SOPRA, 0, 0, 0)}},
        {n: {'mouth_' + n: (SOPRA - 0.125, 0, 0, 0)} for n in ('neutral', 'smile', 'angry', 'scared', 'open')}, {'nose': -5}, 0.5)


# ---- la texture di una faccia, e i cubi di una posa ------------------------------------------------------------------

def stendi(stile):
    """La texture 64 × 64 della faccia, e per ogni osso le facce del suo cubo (`uv` e `texture`)."""
    tela, x, y, alta, facce = Toppa(64, 64, None), 0, 0, 0, {}
    for p in sorted(stile.pezzi.values(), key=lambda v: (-len(v.righe), -len(v.righe[0]))):
        dx, dy, dz = (int(b - a) * p.densita for a, b in zip(p.da, p.a))
        misure = {'north': (dx, dy), 'south': (dx, dy), 'east': (dz, dy), 'west': (dz, dy), 'up': (dx, dz), 'down': (dx, dz)}
        facce[p.osso] = {}
        for lato in LATI:
            w, h = misure[lato]
            # Il dietro sta dentro la testa.
            if lato == 'south' or (lato != 'north' and p.lati is None):
                facce[p.osso][lato] = {'texture': None, 'uv': [0, 0, w, h]}
                continue
            if x + w > 64:
                x, y, alta = 0, y + alta, 0
            assert y + h <= 64, f'{stile.nome}: la texture è piena'
            for j in range(h):
                for i in range(w):
                    tela.punto(x + i, y + j, COLORI[p.righe[j][i] if lato == 'north' else p.lati])
            facce[p.osso][lato] = {'texture': 0, 'uv': [x, y, x + w, y + h]}
            x, alta = x + w, max(alta, h)
    return tela, facce


def cubi_di(stile, facce, posa):
    """I cubi della faccia in una posa, nello spazio della testa. Quelli nascosti restano fuori."""
    dati = []
    for osso, (piano, dx, dy, gradi) in posa.items():
        p = stile.pezzi[osso]
        s = dx, dy, piano - p.davanti
        dati.append({'name': osso, 'rotation': [0, 0, gradi], 'faces': facce[osso],
                     **{k: [v + q for v, q in zip(c, s)] for k, c in (('from', p.da), ('to', p.a), ('origin', p.perno))}})
    return dati


# ---- i modelli che ci sono già ---------------------------------------------------------------------------------------

def cubi_del_modello(cartella, nome, ossa=None):
    """I cubi di un modello (solo quelli sotto le `ossa`, se ci sono) e la sua texture."""
    m, trovati = leggi_json(cartella, nome + '.bbmodel'), []
    nomi, cubi = {g['uuid']: g['name'] for g in m['groups']}, {e['uuid']: e for e in m['elements'] if e['type'] == 'cube'}

    def scendi(nodo, dentro):
        dentro = dentro or ossa is None or nomi[nodo['uuid']] in ossa
        for figlio in nodo['children']:
            if isinstance(figlio, dict):
                scendi(figlio, dentro)
            elif figlio in cubi and dentro:
                c = cubi[figlio]
                trovati.append({'rotation': c.get('rotation') or [0, 0, 0], **{k: c[k] for k in ('name', 'from', 'to', 'origin', 'faces')}})
    for nodo in m['outliner']:
        scendi(nodo, False)
    return trovati, leggi_png(os.path.join(cartella, nome + '.png'))


OCCHI = {'verdi': [rgb('#74b95f'), rgb('#3b7a41')], 'ambra': [rgb('#dba55c'), rgb('#a5662c')]}
PERSONE = {
    'chiara': {'pelle': 'skin_light', 'capelli': 'hair_red', 'iride': 'verdi', 'modello': 'abito_capelli_lunghi',
               'sopra': ('abito_sopra_tunica', 'cloth_green')},
    'bruna': {'pelle': 'skin_brown', 'capelli': 'hair_black', 'iride': 'ambra', 'modello': 'abito_capelli_corti',
              'sopra': ('abito_sopra_camicia', 'cloth_linen')}}


def tinta(**coppie):
    chiavi = {'pelle': ARGILLA, 'capelli': CAPELLI, 'iride': IRIDE}
    return {a: b for quale, nome in coppie.items() for a, b in zip(chiavi[quale], OCCHI.get(nome) or TINTE[nome])}


# ---- il montaggio ----------------------------------------------------------------------------------------------------

def scrivi_json(percorso, dati):
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(dati, ensure_ascii=False, indent='\t', sort_keys=True))


def scrivi_rgba(percorso, tela):
    """Come scrivi_png, ma col trasparente: le piastre sono ritagliate."""
    def pezzo(tipo, dati):
        return struct.pack('>I', len(dati)) + tipo + dati + struct.pack('>I', zlib.crc32(tipo + dati))
    righe = b''.join(b'\0' + b''.join(bytes((*c, 255)) if c else bytes(4) for c in riga) for riga in tela.p)
    with open(percorso, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + pezzo(b'IHDR', struct.pack('>IIBBBBB', tela.w, tela.h, 8, 6, 0, 0, 0))
                + pezzo(b'IDAT', zlib.compress(righe, 9)) + pezzo(b'IEND', b''))


def id_di(*nomi):
    return str(uuid.uuid5(uuid.NAMESPACE_URL, '/'.join(('sanzen', *map(str, nomi)))))


def voce_texture(nome, lato, **altro):
    return {'folder': '', 'height': lato, 'id': '0', 'internal': True, 'name': nome + '.png', 'relative_path': nome + '.png',
            'render_mode': 'default', 'saved': True, 'uuid': id_di(nome, 'texture'), 'uv_height': lato, 'uv_width': lato,
            'visible': True, 'width': lato, 'wrap_mode': 'limited', **altro}


class Montaggio:
    """Un .bbmodel da guardare: gruppi di cubi e una texture sola, 256 × 256, con dentro quelle di partenza."""

    def __init__(self, nome):
        self.nome, self.tela, self.gruppi, self.rami, self.elementi = nome, Toppa(256, 256, None), [], [], []
        self.liberi, self.posti = [(x, y) for y in range(0, 256, 64) for x in range(0, 256, 64)], {}

    def texture(self, chiave, righe, cambia):
        """Mette una texture, tinta, in un posto libero; dà il posto."""
        if chiave not in self.posti:
            lato = len(righe)
            for x, y in self.liberi:
                suoi = [(x + i, y + j) for j in range(0, lato, 64) for i in range(0, lato, 64)]
                if set(suoi) <= set(self.liberi):
                    break
            else:
                raise ValueError(f'{self.nome}: la texture è piena')
            self.liberi = [p for p in self.liberi if p not in suoi]
            for j, riga in enumerate(righe):
                self.tela.p[y + j][x:x + lato] = [cambia.get(c, c) for c in riga]
            self.posti[chiave] = x, y
        return self.posti[chiave]

    def gruppo(self, nome, cubi, sposta=(0, 0, 0)):
        """`cubi`: elenco di (cubo, posto della sua texture)."""
        figli = []
        for n, (c, (u, v)) in enumerate(cubi):
            facce = {lato: {'texture': None if f.get('texture') is None else 0, 'uv': [q + (v if i % 2 else u) for i, q in enumerate(f['uv'])]}
                     for lato, f in c['faces'].items()}
            figli.append(id_di(self.nome, nome, n))
            self.elementi.append({
                'autouv': 0, 'box_uv': False, 'color': 0, 'export': True, 'faces': facce, 'locked': False, 'name': f"{nome}_{c['name']}",
                'rotation': c['rotation'], 'type': 'cube', 'uuid': figli[-1],
                **{k: [p + q for p, q in zip(c[k], sposta)] for k in ('from', 'to', 'origin')}})
        self.gruppi.append({'name': nome, 'origin': [sposta[0], sposta[1] + 28, sposta[2]], 'rotation': [0, 0, 0], 'uuid': id_di(self.nome, nome)})
        self.rami.append({'children': figli, 'uuid': id_di(self.nome, nome)})

    def scrivi(self, cartella):
        percorso = os.path.join(cartella, self.nome)
        scrivi_rgba(percorso + '.png', self.tela)
        with open(percorso + '.png', 'rb') as f:
            dati = 'data:image/png;base64,' + base64.b64encode(f.read()).decode()
        scrivi_json(percorso + '.bbmodel', {
            'elements': self.elementi, 'groups': self.gruppi, 'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'},
            'name': self.nome, 'outliner': self.rami, 'resolution': {'height': 256, 'width': 256},
            'textures': [voce_texture(self.nome, 256, source=dati)]})


def testa_di(m, stile, chi, posa):
    """Pelle, capelli e faccia di una persona, ognuno col posto della sua texture nel montaggio."""
    p, (tela, facce) = PERSONE[chi], stendi(stile)
    pelle, t_pelle = cubi_del_modello(CARTELLA, 'base', ('head',))
    capelli, t_capelli = cubi_del_modello(CARTELLA, p['modello'], ('head',))
    tutti = []
    for cubi, chiave, texture, cambia in (
            (pelle, 'pelle ', t_pelle, tinta(pelle=p['pelle'])), (capelli, 'capelli ', t_capelli, tinta(capelli=p['capelli'])),
            (cubi_di(stile, facce, posa), 'faccia ', tela.p, tinta(pelle=p['pelle'], capelli=p['capelli'], iride=p['iride']))):
        posto = m.texture(chiave + chi, texture, cambia)
        tutti += [(c, posto) for c in cubi]
    return tutti


PASSO, RIGA = 14, 22    # la barba del fabbro scende sotto la testa, il cappello dell'erborista sale


def griglia(stile, mercanti):
    """Le espressioni in fila da sinistra a destra per chi guarda di fronte, cioè da x grande a x piccolo; una riga per persona."""
    m = Montaggio('facce_' + stile.nome)
    for r, chi in enumerate(PERSONE):
        for n, (nome, quali) in enumerate(ESPRESSIONI.items()):
            m.gruppo(f'{chi}_{nome}', testa_di(m, stile, chi, stile.espressione(*quali)), ((3.5 - n) * PASSO, (1 - r) * RIGA - 28, 0))
    if mercanti:
        for r, (nome, piede, avanti) in enumerate((('blacksmith', 28, 0), ('herbalist', 23.5, 2))):
            cubi, texture = cubi_del_modello(mercanti, nome, ('head',))
            posto = m.texture(nome, texture, {})
            m.gruppo(nome, [(c, posto) for c in cubi], (-3.5 * PASSO - 2, (1 - r) * RIGA - piede, avanti))
    return m


def persona(stile, chi='chiara'):
    m, p = Montaggio('persona_' + stile.nome), PERSONE[chi]
    tutti = testa_di(m, stile, chi, stile.espressione(*ESPRESSIONI['neutra']))
    for nome, chiave, cambia in (
            ('base', 'pelle ' + chi, {}), (p['modello'], 'capelli ' + chi, {}), (p['sopra'][0], 'sopra', tinta(capelli=p['sopra'][1])),
            ('abito_sotto_pantaloni', 'sotto', tinta(capelli='cloth_blue')), ('abito_scarpe_stivali', 'scarpe', tinta(capelli='cloth_brown'))):
        cubi, texture = cubi_del_modello(CARTELLA, nome)
        testa = [c['name'] for c in cubi_del_modello(CARTELLA, nome, ('head',))[0]]
        posto = m.texture(chiave, texture, cambia)
        tutti += [(c, posto) for c in cubi if c['name'] not in testa]
    m.gruppo('persona', tutti)
    return m


# ---- come starebbe nel gioco -----------------------------------------------------------------------------------------

def modulo(stile, cartella):
    """mod_faccia_<stile>: un osso per pezzo, l'origine sul socket_bocca della testa (0, 28, -4), e ogni posa è un'animazione
    (brows_angry, mouth_smile…) che muove solo le ossa della sua parte. Le piastre scattano, il rilievo si muove."""
    nome, (tela, facce) = 'mod_faccia_' + stile.nome[2:], stendi(stile)

    def qui(v):
        return [v[0], v[1] - 28, v[2] - PELLE]
    ossa = [{'name': 'face', 'origin': [0, 0, 0], 'rotation': [0, 0, 0], 'uuid': id_di(nome, 'osso', 'face')}]
    elementi, rami, animazioni = [], [], []
    for p in stile.pezzi.values():
        ossa.append({'name': p.osso, 'origin': qui(p.perno), 'rotation': [0, 0, 0], 'uuid': id_di(nome, 'osso', p.osso)})
        elementi.append({'autouv': 0, 'box_uv': False, 'color': 0, 'export': True, 'faces': facce[p.osso], 'from': qui(p.da), 'to': qui(p.a),
                         'locked': False, 'name': 'pezzo_' + p.osso, 'origin': qui(p.perno), 'rotation': [0, 0, 0], 'type': 'cube', 'uuid': id_di(nome, 'cubo', p.osso)})
        rami.append({'children': [elementi[-1]['uuid']], 'uuid': ossa[-1]['uuid']})
    for parte, pose in stile.pose.items():
        della_parte = {osso for n in pose for osso in stile.posa(parte, n)}
        for n in pose:
            fuori, tracce = stile.posa(parte, n), {}
            for osso in sorted(della_parte):
                p = stile.pezzi[osso]
                # Chi non è in questa posa rientra; a riposo quasi tutti sono già dentro.
                piano, dx, dy, gradi = fuori.get(osso, (max(p.davanti, DENTRO), 0, 0, 0))
                tracce[id_di(nome, 'osso', osso)] = {'name': osso, 'type': 'bone', 'keyframes': [
                    {'channel': canale, 'color': -1, 'data_points': [dict(zip('xyz', map(str, valori)))], 'time': 0,
                     'interpolation': 'linear' if p.lati else 'step', 'uuid': id_di(nome, parte, n, osso, canale)}
                    for canale, valori in (('position', (dx, dy, piano - p.davanti)), ('rotation', (0, 0, gradi)))]}
            animazioni.append({'animators': tracce, 'length': 0.1, 'loop': 'hold', 'name': f'{parte}_{n}', 'override': False, 'snapping': 24,
                               'uuid': id_di(nome, 'animazione', parte, n)})
    os.makedirs(cartella, exist_ok=True)
    scrivi_rgba(os.path.join(cartella, nome + '.png'), tela)
    scrivi_json(os.path.join(cartella, nome + '.bbmodel'), {
        'ai_agents': 'claude-code', 'ai_used': True, 'animations': animazioni, 'elements': elementi, 'groups': ossa,
        'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': nome,
        'outliner': [{'children': rami, 'uuid': ossa[0]['uuid']}], 'resolution': {'height': 64, 'width': 64}, 'textures': [voce_texture(nome, 64)]})
    for nome_file in ('tavolozza.json', 'base.bbmodel', 'base.png'):
        shutil.copy(os.path.join(CARTELLA, nome_file), cartella)
    triangoli = 2 * sum(f['texture'] is not None for e in elementi for f in e['faces'].values())
    return f'{triangoli} triangoli, 1 texture, {len(ossa)} ossa, {len(animazioni)} pose'


# ---- i controlli -----------------------------------------------------------------------------------------------------

FITTO = 8    # raggi per unità: a 5,5 m un texel copre circa 8 pixel (ARCHITETTURA 7.4)
X0, X1, Y0, Y1 = -6, 6, 26, 38


def di_fronte(cubi):
    """Per ogni raggio lungo z il pezzo che si vede: (z, nome, colore); il colore manca se il raggio prende un fianco."""
    w, h = (X1 - X0) * FITTO, (Y1 - Y0) * FITTO
    visti = [[(9e9, None, None)] * w for _ in range(h)]
    for c, righe in cubi:
        r, da, a = attorno(c['rotation'], c['origin']), c['from'], c['to']
        angoli = [applica(r, (x, y, z)) for x in (da[0], a[0]) for y in (da[1], a[1]) for z in (da[2], a[2])]
        verso, (u0, v0, u1, v1) = [r[2][k] for k in range(3)], c['faces']['north']['uv']

        def estremi(asse, primo, quanti):
            v = [p[asse] for p in angoli]
            return range(max(0, math.floor((min(v) - primo) * FITTO)), min(quanti, math.ceil((max(v) - primo) * FITTO)))
        for j in estremi(1, Y0, h):
            for i in estremi(0, X0, w):
                p = X0 + (i + 0.5) / FITTO - r[0][3], Y0 + (j + 0.5) / FITTO - r[1][3], -100 - r[2][3]
                base = [sum(r[n][k] * p[n] for n in range(3)) for k in range(3)]    # il raggio nello spazio del cubo
                entra, esce, asse = -9e9, 9e9, 2
                for k in range(3):
                    if abs(verso[k]) < 1e-9:
                        if not da[k] <= base[k] <= a[k]:
                            esce = -9e9
                        continue
                    t0, t1 = sorted(((da[k] - base[k]) / verso[k], (a[k] - base[k]) / verso[k]))
                    if t0 > entra:
                        entra, asse = t0, k
                    esce = min(esce, t1)
                if entra >= esce or entra - 100 >= visti[j][i][0]:
                    continue
                colore = None
                if asse == 2 and c['faces']['north'].get('texture') is not None:
                    x, y = (base[k] + verso[k] * entra for k in range(2))
                    u, v = u0 + (a[0] - x) / (a[0] - da[0]) * (u1 - u0), v0 + (a[1] - y) / (a[1] - da[1]) * (v1 - v0)
                    colore = righe[min(int(v), int(max(v0, v1)) - 1)][min(int(u), int(max(u0, u1)) - 1)]
                    if colore is None:
                        continue
                visti[j][i] = entra - 100, c['name'], colore
    return visti


def rettangolo(c):
    r = attorno(c['rotation'], c['origin'])
    return [applica(r, (x, y, 0))[:2] for x, y in ((c['from'][0], c['from'][1]), (c['to'][0], c['from'][1]), (c['to'][0], c['to'][1]), (c['from'][0], c['to'][1]))]


def sovrapposti(a, b):
    """Due rettangoli girati attorno a z hanno in comune più di un soffio? Assi separatori."""
    for g in (a['rotation'][2], a['rotation'][2] + 90, b['rotation'][2], b['rotation'][2] + 90):
        nx, ny = math.cos(math.radians(g)), math.sin(math.radians(g))
        s, t = ([x * nx + y * ny for x, y in rettangolo(c)] for c in (a, b))
        if max(s) <= min(t) + 0.01 or max(t) <= min(s) + 0.01:
            return False
    return True


def fianchi_in_comune(a, b):
    """I fianchi disegnati di due cubi dritti che stanno sullo stesso piano, dallo stesso verso, e si sovrappongono fuori dalla pelle."""
    if any(a['rotation']) or any(b['rotation']):
        return
    for lato, asse, capo in (('east', 0, 'to'), ('west', 0, 'from'), ('up', 1, 'to'), ('down', 1, 'from')):
        altro = 1 - asse
        if (all(c['faces'][lato].get('texture') is not None for c in (a, b)) and abs(a[capo][asse] - b[capo][asse]) < 0.03
                and min(a['to'][altro], b['to'][altro]) > max(a['from'][altro], b['from'][altro]) + 0.01
                and min(a['to'][2], b['to'][2], PELLE) > max(a['from'][2], b['from'][2])):
            yield lato


def controlla(stile, mostra=None):
    """Ogni espressione con ogni taglio di capelli: i pezzi davanti alla pelle, attaccati e dentro i bordi della testa; niente
    facce sullo stesso piano; che cosa coprono i capelli; quanti texel cambiano dalla neutra."""
    problemi, (tela, facce) = [], stendi(stile)
    testa, t_testa = cubi_del_modello(CARTELLA, 'base', ('head',))
    for capelli in ('corti', 'lunghi', 'treccia'):
        chioma, t_chioma = cubi_del_modello(CARTELLA, 'abito_capelli_' + capelli, ('head',))
        neutra = None
        for nome, quali in ESPRESSIONI.items():
            faccia, dove = cubi_di(stile, facce, stile.espressione(*quali)), f'{stile.nome}, {capelli}, {nome}'
            for c in faccia:
                if c['from'][2] > PELLE - 0.1 or c['to'][2] < PELLE:
                    problemi.append(f"{dove}: {c['name']} va da z {c['from'][2]} a {c['to'][2]}: non è davanti alla pelle, o è staccato")
                if any(abs(x) > 4.001 or not 27.999 <= y <= 36.001 for x, y in rettangolo(c)):
                    problemi.append(f"{dove}: {c['name']} esce dalla testa: {[(round(x, 2), round(y, 2)) for x, y in rettangolo(c)]}")
            piani = [c for c in faccia + testa + chioma if not c['rotation'][0] and not c['rotation'][1]]
            for n, a in enumerate(faccia):
                for b in piani[n + 1:]:
                    if abs(a['from'][2] - b['from'][2]) < 0.1 and sovrapposti(a, b):
                        problemi.append(f"{dove}: {a['name']} e {b['name']} sullo stesso piano, z {a['from'][2]}")
                    for lato in fianchi_in_comune(a, b):
                        problemi.append(f"{dove}: {a['name']} e {b['name']} hanno lo stesso fianco {lato}")
            senza = [(c, tela.p) for c in faccia] + [(c, t_testa) for c in testa]
            visti, soli = di_fronte(senza + [(c, t_chioma) for c in chioma]), di_fronte(senza)
            nomi = [c['name'] for c in faccia]
            conta = {n: [sum(v[1] == n for riga in tutti for v in riga) for tutti in (visti, soli)] for n in nomi}
            coperti = {n: round(100 * (1 - a / b)) for n, (a, b) in conta.items() if b and a < 0.8 * b}
            colori = [[v[2] if v[1] in nomi or v[1] == 'testa' else 0 for v in riga] for riga in visti]
            neutra = neutra or colori
            diversi = sum(a != b for x, y in zip(colori, neutra) for a, b in zip(x, y)) / FITTO ** 2
            print(f'  {capelli:8}{nome:15}{diversi:5.1f} texel diversi dalla neutra' + (f'; coperti dai capelli, in %: {coperti}' if coperti else '')
                  + ''.join(f'; {n} non si vede' for n, (_, b) in conta.items() if not b))
            if mostra == capelli:
                lettere = {c: k for k, c in COLORI.items()}
                for j in range(36 * FITTO - Y0 * FITTO - 3, 2 * FITTO - 1, -FITTO // 2):
                    print('      ' + ''.join('#' if v[1] and v[1] not in nomi + ['testa'] else '-' if v[1] == 'testa' else lettere.get(v[2], '|')
                                             for v in visti[j][(X1 + 5) * FITTO - 3:FITTO - 1:-FITTO // 2]))
    return problemi


def main():
    a = argparse.ArgumentParser()
    a.add_argument('cartella')
    a.add_argument('--mercanti', help='la cartella coi modelli blacksmith e herbalist, da mettere accanto')
    a.add_argument('--mostra', help='un taglio di capelli: la mappa a lettere di ciò che si vede di fronte')
    o = a.parse_args()
    os.makedirs(o.cartella, exist_ok=True)
    problemi = []
    for stile in (rilievo(), pixel(), fine()):
        griglia(stile, o.mercanti).scrivi(o.cartella)
        persona(stile).scrivi(o.cartella)
        print(f"{stile.nome}: {modulo(stile, os.path.join(o.cartella, 'modulo_' + stile.nome))}")
        problemi += controlla(stile, o.mostra)
    print('\n'.join(problemi) or 'Nessun problema.')
    return bool(problemi)


if __name__ == '__main__':
    raise SystemExit(main())
