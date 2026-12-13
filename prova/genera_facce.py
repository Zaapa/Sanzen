"""Prova la faccia disegnata (SNZ-146, tappa 3: lo stile C con gli occhi a due altezze): otto espressioni su tre persone, e i due mercanti.
Niente entra in gioco/. Gli altri due stili della tappa 1 sono nel commit c8d1b0c.

    python prova/genera_facce.py [CARTELLA] [--mercanti CARTELLA_MODELLI] [--mostra corti|lunghi|treccia]

Scrive in CARTELLA (build/da-guardare) facce_c3_piu1 e facce_c3_piu2.bbmodel, le teste in griglia con gli occhi una e due unità
più in alto della tappa 2, e persona_c3.bbmodel, le persone vestite nei due modi, faccia neutra, con una texture sola, incorporata. In build/modulo_faccia/ mette la faccia come starebbe nel gioco, con le sue ossa e le
pose come animazioni, da dare a verifica_modelli. Poi controlla coi numeri.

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
CAPELLI = [rgb(c) for c in ('#e8e8ec', '#d2d2d8', '#babac2', '#a0a0aa')]  # i toni chiave «tinta» dei capelli e dei vestiti
CIGLIO = CAPELLI[2:]                                                      # i toni chiave delle sopracciglia: chiaro, scuro
IRIDE = [rgb('#4a9bd0'), rgb('#2f6fa8')]                                  # i toni chiave degli occhi: chiaro, scuro
# Per ogni pelle: la linea della bocca, il labbro, la guancia. Quelli dell'argilla sono i toni chiave.
TRATTI = {k: [rgb(c) for c in v] for k, v in {
    'skin_clay': ('#7c4a35', '#ad6c4b', '#c27a48'), 'skin_light': ('#95593e', '#c2825d', '#d29e8e'), 'skin_amber': ('#5a2f26', '#95593e', '#ac6a4d'),
    'skin_brown': ('#3a2a22', '#ac6a4d', '#95593e'), 'skin_dark': ('#1b1c22', '#ad6c4b', '#7c4a35')}.items()}
# Le sopracciglia, chiaro e scuro: più scure dei capelli. Sulle pelli scure si perderebbero: vedi `ciglia`.
CIGLIA = {k: [rgb(c) for c in v] for k, v in {
    'hair_black': ('#2a2b33', '#1b1c22'), 'hair_brown': ('#4f3a2e', '#3a2a22'), 'hair_chestnut': ('#7c3f22', '#5a2f26'),
    'hair_blond': ('#8e6f2c', '#71541f'), 'hair_red': ('#78342a', '#5c2925'), 'hair_grey': ('#776e65', '#6d655d')}.items()}
SCURE = ('skin_brown', 'skin_dark')
COLORI = {
    '.': None, 's': ARGILLA[0], 'a': ARGILLA[1], 'S': ARGILLA[3], 'b': CIGLIO[0], 'B': CIGLIO[1], 'i': IRIDE[0], 'I': IRIDE[1],
    'm': TRATTI['skin_clay'][0], 'n': TRATTI['skin_clay'][1], 'g': TRATTI['skin_clay'][2],
    'W': rgb('#ece7dc'), 'H': rgb('#faf6ee'), 'w': rgb('#b9b3ac'), 'P': rgb('#1b1c22'), 'L': rgb('#25252e'), 'D': rgb('#4a1522'),
    'R': rgb('#832839'), 'T': rgb('#ece2c2')}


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
    specchio. `sempre`: i pezzi fermi."""

    def __init__(self, nome, pezzi, sopracciglia, occhi, bocche, sempre, su=0):
        self.nome, self.pezzi, self.sempre, self.su = nome, {p.osso: p for p in pezzi}, sempre, su
        self.pose = {'brows': sopracciglia, 'eyes': occhi, 'mouth': bocche}

    def posa(self, parte, nome, guarda=0):
        """Osso -> (piano, dx, dy, gradi) dei pezzi che si vedono. `guarda`: -1 verso x < 0, 1 verso x > 0, di un texel."""
        fuori = {}
        for osso, (piano, dx, dy, gradi) in self.pose[parte][nome].items():
            for intero, segno in [(osso, 1)] if osso in self.pezzi else [(osso + '_l', 1), (osso + '_r', -1)]:
                fuori[intero] = (piano, dx * segno + (guarda / 2 if intero.startswith('pupil') else 0), dy, gradi * segno)
        return fuori

    def espressione(self, sopracciglia, occhi, bocca, guarda=0):
        return {**{o: (p, 0, 0, 0) for o, p in self.sempre.items()}, **self.posa('brows', sopracciglia),
                **self.posa('eyes', occhi, guarda), **self.posa('mouth', bocca)}


# Le espressioni sono combinazioni di pose: sopracciglia, occhi, bocca e, se serve, sguardo.
ESPRESSIONI = {
    'neutra': ('neutral', 'open', 'neutral'), 'felice': ('happy', 'happy', 'smile'), 'triste': ('sad', 'sad', 'sad'),
    'arrabbiata': ('angry', 'angry', 'angry'), 'spaventata': ('scared', 'scared', 'scared'),
    'sorpresa': ('surprised', 'wide', 'surprised'), 'occhi_chiusi': ('neutral', 'closed', 'neutral'), 'parla': ('neutral', 'open', 'open')}

PIASTRA = PELLE - 0.125    # 6 mm davanti alla pelle, a scala 0,75
SOPRA = PIASTRA - 0.125
CIMA = SOPRA - 0.125       # la calotta dei capelli è a -4,5


def fine(su):
    """C con occhi, sopracciglia e naso `su` unità più in alto della tappa 2, e la bocca la metà: tutto disegnato a densità doppia (due texel per unità), solo il naso sporge. Il quasi nero è delle pupille e delle
    ciglia; la bocca ha la linea scura della sua pelle, e mai un contorno sopra. L'occhio va da 1 a 3,5 unità dal mezzo."""
    def d(*dati, **altro):
        return due(*dati, densita=2, **altro)

    def uno(*dati, **altro):
        return Pezzo(*dati, densita=2, **altro)
    vuota, giu = '............', 28 + su / 2
    pezzi = [
        *d('brow_l', -3.5, 31.5 + su, ['..bbb.', '.BBBBB'], piano=-5), uno('nose', -0.5, 29.5 + su, ['sa', 'SS'], 'a', piano=-5),
        *d('eye_l', -4, 29.5 + su, ['......', '......', 'LLLLL.', 'WWWWW.', 'WWWWW.', 'wWWWw.']),
        *d('pupil_l', -3.5, 29.5 + su, ['....', 'IPH.', 'IPI.', 'iii.'], piano=-5),
        *d('eye_happy_l', -4, 29.5 + su, ['......', '......', '......', '.LLL..', 'LL.LL.', 'L...L.'], piano=-3),
        *d('eye_closed_l', -4, 29.5 + su, ['......', '......', '......', 'aaaaa.', 'LaaaL.', '.LLL..'], piano=-2.5),
        *d('eye_angry_l', -4, 29.5 + su, ['......', '......', '..LLL.', 'LLLWW.', 'WWWWW.', 'wWWWw.'], piano=-2),
        *d('eye_sad_l', -4, 29.5 + su, ['......', '......', 'LLL...', 'WWLLL.', 'WWWWW.', 'wWWWw.'], piano=-1.5),
        *d('eye_wide_l', -4, 29.5 + su, ['......', 'LLLLL.', 'WWWWW.', 'WWWWW.', 'WWWWW.', 'wWWWw.'], piano=-1),
        *d('pupil_low_l', -3.5, 29.5 + su, ['....', '....', 'IPI.', 'iii.'], piano=-0.5),
        *d('pupil_small_l', -3.5, 29.5 + su, ['....', '.P..', '.P..', '....'], piano=0),
        *d('cheek_l', -4, giu + su / 2, ['..gg', '..gg'], piano=-3),
        uno('mouth_neutral', -3, giu, [vuota, vuota, '...mmmmmm...', '....nnnn....'], piano=-5.5),
        uno('mouth_smile', -3, giu, [vuota, '.m........m.', '..mmmmmmmm..', '....nnnn....'], piano=0.5),
        uno('mouth_sad', -3, giu, [vuota, '....mmmm....', '..mmnnnnmm..', '.m........m.'], piano=1),
        uno('mouth_angry', -3, giu, [vuota, vuota, '..mmmmmmmm..', '..TTTTTTTT..'], piano=1.5),
        uno('mouth_scared', -3, giu, [vuota, vuota, '...m.mm.m...', '....m..m....'], piano=2),
        uno('mouth_surprised', -3, giu, [vuota, '....DDDD....', '....DRRD....', '....nnnn....'], piano=2.5),
        uno('mouth_open', -3, giu, ['...TTTTTT...', '..DRRRRRRD..', '..DRRRRRRD..', '...DDDDDD...'], piano=3)]
    occhio, bocca = {'pupil': (SOPRA, 0, 0, 0)}, {n: {'mouth_' + n: (CIMA, 0, 0, 0)} for n in ('neutral', 'smile', 'sad', 'angry', 'scared', 'surprised', 'open')}
    bocca['smile']['cheek'] = (PIASTRA, 0, 0, 0)
    return Stile(f'c3_piu{su}', pezzi, {
        'neutral': {'brow': (CIMA, 0, 0.25, 0)}, 'happy': {'brow': (CIMA, 0, 0.5, 4)}, 'sad': {'brow': (CIMA, 0, 0.375, 16)},
        'angry': {'brow': (CIMA, 0, 0, -18)}, 'scared': {'brow': (CIMA, 0, 0.375, 18)}, 'surprised': {'brow': (CIMA, 0, 0.625, 0)}}, {
        'open': {'eye': (PIASTRA, 0, 0, 0), **occhio}, 'closed': {'eye_closed': (PIASTRA, 0, 0, 0)}, 'happy': {'eye_happy': (PIASTRA, 0, 0, 0)},
        'angry': {'eye_angry': (PIASTRA, 0, 0, 0), 'pupil_low': (SOPRA, 0, 0, 0)}, 'sad': {'eye_sad': (PIASTRA, 0, 0, 0), 'pupil_low': (SOPRA, 0, 0, 0)},
        'wide': {'eye_wide': (PIASTRA, 0, 0, 0), 'pupil': (SOPRA, 0, 0.25, 0)}, 'scared': {'eye_wide': (PIASTRA, 0, 0, 0), 'pupil_small': (SOPRA, 0, 0, 0)}},
        bocca, {'nose': -5}, su)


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


OCCHI = {'verdi': [rgb('#74b95f'), rgb('#3b7a41')], 'ambra': [rgb('#dba55c'), rgb('#a5662c')], 'azzurri': [rgb('#7cc3ea'), rgb('#2f6fa8')],
         'nocciola': [rgb('#a5662c'), rgb('#653f28')]}
PERSONE = {
    'chiara': {'pelle': 'skin_light', 'capelli': 'hair_red', 'iride': 'verdi', 'taglio': 'lunghi', 'sopra': ('abito_sopra_tunica', 'cloth_green')},
    'bruna': {'pelle': 'skin_brown', 'capelli': 'hair_black', 'iride': 'ambra', 'taglio': 'corti', 'sopra': ('abito_sopra_camicia', 'cloth_linen')},
    'scura': {'pelle': 'skin_dark', 'capelli': 'hair_blond', 'iride': 'azzurri', 'taglio': 'treccia', 'sopra': ('abito_sopra_gilet', 'cloth_red')}}


def ciglia(capelli, pelle):
    if pelle in SCURE and capelli in ('hair_blond', 'hair_grey'):
        return TINTE[capelli][2:]
    if pelle == 'skin_dark' and capelli in ('hair_red', 'hair_chestnut'):
        return TINTE[capelli][:2]
    return CIGLIA['hair_black' if pelle == 'skin_dark' else capelli]


def tinta(toni, chiavi=CAPELLI):
    return dict(zip(chiavi, TINTE[toni] if isinstance(toni, str) else toni))


def tinta_faccia(p):
    return {**tinta(p['pelle'], ARGILLA), **tinta(ciglia(p['capelli'], p['pelle']), CIGLIO), **tinta(OCCHI[p['iride']], IRIDE),
            **tinta(TRATTI[p['pelle']], TRATTI['skin_clay'])}


def accorcia(cubi, su):
    """La proposta per le frange, con gli occhi `su` unità più in alto. La calotta, solo davanti, finisce a 33,5 + su: il resto resta
    com'è, di dietro. Le ciocche della fronte perdono l'unità più bassa e salgono di quanto manca."""
    fatti = []

    def copia(c, **altro):
        return {**c, **{k: list(c[k]) for k in ('from', 'to', 'origin')}, 'faces': {k: {**v, 'uv': list(v['uv'])} for k, v in c['faces'].items()}, **altro}
    for c in cubi:
        c = copia(c)
        if c['name'] in CIOCCHE:
            c['from'][1] += 1
            for lato in ('north', 'south', 'east', 'west'):
                c['faces'][lato]['uv'][3] -= 1
            for k in ('from', 'to', 'origin'):
                c[k][1] += su - 1 + CIOCCHE[c['name']]
        righe = int(33.5 + su - c['from'][1])
        if c['name'] == 'calotta' and righe > 0:
            dietro = copia(c, name='calotta_dietro')
            dietro['from'][2] += 1
            dietro['to'][1] = c['from'][1] + righe
            c['from'][1] += righe
            for lato in ('north', 'south', 'east', 'west'):
                c['faces'][lato]['uv'][3] -= righe
                dietro['faces'][lato]['uv'][1] = dietro['faces'][lato]['uv'][3] - righe
            dietro['faces']['east']['uv'][2] -= 1
            dietro['faces']['west']['uv'][0] += 1
            dietro['faces']['down']['uv'][3] -= 1
            dietro['faces']['up']['texture'] = None
            fatti.append(dietro)
        fatti.append(c)
    return fatti


# Le ciocche della fronte: quanto scendono oggi sotto i 33, alla mezza unità.
CIOCCHE = {'frangia_l': 0.5, 'frangia_r': 0.5, 'ciuffo_tempia': 0.5, 'ciuffo_fronte': 0}


def capelli_di(taglio, su=None):
    cubi, texture = cubi_del_modello(CARTELLA, 'abito_capelli_' + taglio, ('head',))
    return cubi if su is None else accorcia(cubi, su), texture


# ---- i mercanti ------------------------------------------------------------------------------------------------------

# Tengono sopracciglia, naso e barba loro. Gli occhi e la bocca dipinti sul cranio si coprono di pelle, e davanti vanno le piastre:
# piedi della testa, piano della pelle, i texel da coprire (riga, colonna) -> il texel da copiare, i tratti, le piastre.
MERCANTI = {
    'blacksmith': {'piede': 28, 'copri': {(4, 1): (4, 0), (4, 2): (3, 2), (4, 5): (3, 5), (4, 6): (4, 7)}, 'tratti': 'skin_amber', 'iride': 'nocciola', 'avanti': 0,
                   'pezzi': lambda: [*due('eye_l', -4, 30, ['LLLLL.', 'WIPHW.', 'WiPiW.', '.SSS..'], densita=2, piano=PIASTRA),
                                     Pezzo('mouth', -1.5, 27.5, ['mmmmmm', '.nnnn.'], densita=2, piano=-5.625)]},
    'herbalist': {'piede': 23.5, 'copri': {(3, 1): (4, 1), (3, 2): (2, 2), (3, 4): (2, 4), (3, 5): (4, 5), (5, 2): (5, 1), (5, 3): (6, 3), (5, 4): (5, 5)},
                  'tratti': 'skin_light', 'iride': 'verdi', 'avanti': 2,
                  'pezzi': lambda: [*due('eye_l', -3, 26, ['LLLL', 'WIPH', 'WiiW', '.SS.'], densita=2, piano=-6.125),
                                    Pezzo('mouth', -2, 24, ['m......m', '.mmmmmm.'], densita=2, piano=-6.125)]}}


def mercante(cartella, nome):
    """I cubi della testa e quelli della faccia nuova, con le due texture."""
    q = MERCANTI[nome]
    cubi, texture = cubi_del_modello(cartella, nome, ('head',))
    texture = [list(riga) for riga in texture]
    u, v = (int(x) for x in next(c for c in cubi if c['name'] == 'cranio')['faces']['north']['uv'][:2])
    for (y, x), (da_y, da_x) in q['copri'].items():
        texture[v + y][u + x] = texture[v + da_y][u + da_x]
    stile = Stile(nome, q['pezzi'](), {}, {}, {}, {})
    tela, facce = stendi(stile)
    pelle = texture[v + 5][u + 1], texture[v + 5][u]
    cambia = {**tinta(TRATTI[q['tratti']], TRATTI['skin_clay']), **tinta(OCCHI[q['iride']], IRIDE), ARGILLA[1]: pelle[0], ARGILLA[3]: pelle[1]}
    return cubi, texture, cubi_di(stile, facce, {o: (p.davanti, 0, 0, 0) for o, p in stile.pezzi.items()}), [[cambia.get(c, c) for c in riga] for riga in tela.p]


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
    """Un .bbmodel da guardare: gruppi di cubi e una texture sola, 512 × 512, con dentro quelle di partenza."""

    def __init__(self, nome):
        self.nome, self.tela, self.gruppi, self.rami, self.elementi = nome, Toppa(512, 512, None), [], [], []
        self.liberi, self.posti = [(x, y) for y in range(0, 512, 64) for x in range(0, 512, 64)], {}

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
            'name': self.nome, 'outliner': self.rami, 'resolution': {'height': 512, 'width': 512},
            'textures': [voce_texture(self.nome, 512, source=dati)]})


def testa_di(m, stile, chi, posa):
    """Pelle, capelli e faccia di una persona, ognuno col posto della sua texture nel montaggio."""
    p, (tela, facce) = PERSONE[chi], stendi(stile)
    pelle, t_pelle = cubi_del_modello(CARTELLA, 'base', ('head',))
    capelli, t_capelli = capelli_di(p['taglio'], stile.su)
    tutti = []
    for cubi, chiave, texture, cambia in (
            (pelle, 'pelle ', t_pelle, tinta(p['pelle'], ARGILLA)), (capelli, 'capelli ', t_capelli, tinta(p['capelli'])),
            (cubi_di(stile, facce, posa), 'faccia ', tela.p, tinta_faccia(p))):
        posto = m.texture(chiave + chi, texture, cambia)
        tutti += [(c, posto) for c in cubi]
    return tutti


PASSO, RIGA = 14, 22    # la barba del fabbro scende sotto la testa, il cappello dell'erborista sale


def griglia(stile, mercanti):
    """Le espressioni in fila da sinistra a destra per chi guarda di fronte, cioè da x grande a x piccolo; una riga per persona.
    In fondo i mercanti: prima rifatti, poi com'erano."""
    m = Montaggio('facce_' + stile.nome)
    for riga, chi in enumerate(PERSONE):
        for n, (nome, quali) in enumerate(ESPRESSIONI.items()):
            m.gruppo(f'{chi}_{nome}', testa_di(m, stile, chi, stile.espressione(*quali)), ((4.5 - n) * PASSO, (2 - riga) * RIGA - 28, 0))
    for riga, nome in enumerate(MERCANTI if mercanti else ()):
        su, avanti = (2 - riga) * RIGA - MERCANTI[nome]['piede'], MERCANTI[nome]['avanti']
        cubi, texture, faccia, t_faccia = mercante(mercanti, nome)
        nuovi = [(c, m.texture(nome, texture, {})) for c in cubi] + [(c, m.texture('faccia ' + nome, t_faccia, {})) for c in faccia]
        m.gruppo(nome + '_rifatto', nuovi, (-3.5 * PASSO - 2, su, avanti))
        cubi, texture = cubi_del_modello(mercanti, nome, ('head',))
        m.gruppo(nome + '_com_era', [(c, m.texture(nome + ' di prima', texture, {})) for c in cubi], (-4.5 * PASSO - 6, su, avanti))
    return m


def persona(stili):
    """Le persone vestite, una accanto all'altra, faccia neutra: a sinistra di chi guarda il primo stile, a destra il secondo."""
    m = Montaggio('persona_c3')
    for n, (stile, (chi, p)) in enumerate((stile, voce) for stile in stili for voce in PERSONE.items()):
        tutti = testa_di(m, stile, chi, stile.espressione(*ESPRESSIONI['neutra']))
        for nome, chiave, cambia in (
                ('base', 'pelle ' + chi, {}), ('abito_capelli_' + p['taglio'], 'capelli ' + chi, {}), (p['sopra'][0], 'sopra ' + chi, tinta(p['sopra'][1])),
                ('abito_sotto_pantaloni', 'sotto', tinta('cloth_blue')), ('abito_scarpe_stivali', 'scarpe', tinta('cloth_brown'))):
            cubi, texture = cubi_del_modello(CARTELLA, nome)
            testa = [c['name'] for c in cubi_del_modello(CARTELLA, nome, ('head',))[0]]
            posto = m.texture(chiave, texture, cambia)
            tutti += [(c, posto) for c in cubi if c['name'] not in testa]
        m.gruppo(f'persona_{chi}_{stile.nome[3:]}', tutti, ((2.5 - n) * 24 + (6 if n < 3 else -6), 0, 0))
    return m


# ---- come starebbe nel gioco -----------------------------------------------------------------------------------------

def modulo(stile, cartella):
    """mod_faccia_<stile>: un osso per pezzo, l'origine sul socket_bocca della testa (0, 28, -4), e ogni posa è un'animazione
    (brows_angry, mouth_smile…) che muove solo le ossa della sua parte. Le piastre scattano, il rilievo si muove."""
    nome, (tela, facce) = 'mod_faccia_' + stile.nome, stendi(stile)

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


def controlla_pezzi(dove, faccia, altri, pelle=PELLE, bordi=(4, 28, 36)):
    """I pezzi davanti alla pelle, attaccati e dentro i bordi della testa; niente facce sullo stesso piano."""
    problemi = []
    for n, a in enumerate(faccia):
        if a['from'][2] > pelle - 0.1:
            problemi.append(f"{dove}: {a['name']} non è davanti alla pelle, z {a['from'][2]}")
        if any(abs(x) > bordi[0] + 0.001 or not bordi[1] - 0.001 <= y <= bordi[2] + 0.001 for x, y in rettangolo(a)):
            problemi.append(f"{dove}: {a['name']} esce dalla testa: {[(round(x, 2), round(y, 2)) for x, y in rettangolo(a)]}")
        for b in faccia[n + 1:] + altri:
            if b['rotation'][0] or b['rotation'][1]:
                continue
            if abs(a['from'][2] - b['from'][2]) < 0.1 and sovrapposti(a, b):
                problemi.append(f"{dove}: {a['name']} e {b['name']} sullo stesso piano, z {a['from'][2]}")
            problemi += [f"{dove}: {a['name']} e {b['name']} hanno lo stesso fianco {lato}" for lato in fianchi_in_comune(a, b)]
    return problemi


def coperti(visti, soli, nomi):
    """Quanta parte di ogni pezzo nascondono i capelli, in %."""
    conta = {n: [sum(v[1] == n for riga in tutti for v in riga) for tutti in (visti, soli)] for n in nomi}
    return {n: round(100 * (1 - a / b)) for n, (a, b) in conta.items() if b and a < 0.95 * b}


def controlla(stile, mostra=None):
    """Ogni espressione con ogni taglio di capelli, con la frange di oggi e accorciate; e quanti texel cambiano fra due espressioni."""
    problemi, (tela, facce) = [], stendi(stile)
    testa, t_testa = cubi_del_modello(CARTELLA, 'base', ('head',))
    for taglio in ('corti', 'lunghi', 'treccia'):
        colori = {}
        for nome, quali in ESPRESSIONI.items():
            faccia = cubi_di(stile, facce, stile.espressione(*quali))
            nomi, senza, scritto = [c['name'] for c in faccia], [(c, tela.p) for c in faccia] + [(c, t_testa) for c in testa], []
            soli = di_fronte(senza)
            for corta in (None, stile.su):
                chioma, t_chioma = capelli_di(taglio, corta)
                problemi += controlla_pezzi(f"{stile.nome}, {taglio}{' accorciati' if corta else ''}, {nome}", faccia, testa + chioma)
                visti = di_fronte(senza + [(c, t_chioma) for c in chioma])
                scritto.append(coperti(visti, soli, nomi))
            colori[nome] = [[v[2] if v[1] in nomi or v[1] == 'testa' else 0 for v in riga] for riga in visti]
            print(f'  {taglio:8}{nome:13} coperti dai capelli, in %: oggi {scritto[0]}, accorciati {scritto[1]}')
            if mostra == taglio:
                lettere = {c: k for k, c in COLORI.items()}
                for j in range((36 - Y0) * FITTO - 2, 2 * FITTO - 1, -FITTO // 2):
                    print('      ' + ''.join('#' if v[1] and v[1] not in nomi + ['testa'] else '-' if v[1] == 'testa' else lettere.get(v[2], '|')
                                             for v in visti[j][(X1 + 5) * FITTO - 3:FITTO - 1:-FITTO // 2]))
        nomi = list(colori)
        coppie = sorted((sum(a != b for x, y in zip(colori[p], colori[q]) for a, b in zip(x, y)) / FITTO ** 2, p, q) for i, p in enumerate(nomi) for q in nomi[i + 1:])
        print(f'  {taglio}: le coppie più vicine, in unità quadre: ' + '; '.join(f'{p}-{q} {v:.1f}' for v, p, q in coppie[:4])
              + '; ' + '; '.join(f'{p}-{q} {v:.1f}' for v, p, q in coppie if {p, q} == {'felice', 'spaventata'}))
    return problemi


def contrasti():
    """Linea della bocca e sopracciglia contro la pelle: 1 è uguale."""
    def luce(c):
        v = [x / 255 / 12.92 if x <= 10 else ((x / 255 + 0.055) / 1.055) ** 2.4 for x in c]
        return 0.2126 * v[0] + 0.7152 * v[1] + 0.0722 * v[2] + 0.05

    def fra(a, b):
        a, b = sorted((luce(a), luce(b)))
        return round(b / a, 1)
    for pelle, tratti in TRATTI.items():
        fondo = TINTE[pelle][1]
        print(f'  {pelle[5:]:6} bocca {fra(tratti[0], fondo)}, labbro {fra(tratti[1], fondo)}, sopracciglia '
              + ', '.join(f'{k[5:]} {fra(ciglia(k, pelle)[1], fondo)}' for k in CIGLIA))


def main():
    radice = os.path.join(CARTELLA, '..', '..', '..', 'build')
    a = argparse.ArgumentParser()
    a.add_argument('cartella', nargs='?', default=os.path.join(radice, 'da-guardare'))
    a.add_argument('--mercanti', help='la cartella coi modelli blacksmith e herbalist, da mettere accanto')
    a.add_argument('--mostra', help='un taglio di capelli: la mappa a lettere di ciò che si vede di fronte')
    o = a.parse_args()
    os.makedirs(o.cartella, exist_ok=True)
    stili = [fine(1), fine(2)]
    persona(stili).scrivi(o.cartella)
    contrasti()
    problemi = []
    for stile in stili:
        griglia(stile, o.mercanti).scrivi(o.cartella)
        print(f"{stile.nome}: {modulo(stile, os.path.join(radice, 'modulo_faccia', stile.nome))}")
        problemi += controlla(stile, o.mostra)
    for nome in MERCANTI if o.mercanti else ():
        cubi, texture, faccia, t_faccia = mercante(o.mercanti, nome)
        cranio = next(c for c in cubi if c['name'] == 'cranio')
        # La bocca del fabbro sta sulla barba, più avanti: il piano della pelle basta per gli altri.
        problemi += controlla_pezzi(nome, faccia, cubi, cranio['from'][2], (cranio['to'][0], cranio['from'][1] - 1, cranio['to'][1]))
        su = {**cranio, 'from': cranio['from']}
        sposta = 28 - su['from'][1]
        alzati = [({**c, **{k: [c[k][0], c[k][1] + sposta, c[k][2]] for k in ('from', 'to', 'origin')}}, t) for cc, t in ((faccia, t_faccia), (cubi, texture)) for c in cc]
        nomi = [c['name'] for c in faccia]
        print(f'  {nome}: coperti da naso, sopracciglia, barba e cappello, in %: {coperti(di_fronte(alzati), di_fronte([v for v in alzati if v[0]["name"] in nomi]), nomi)}')
    print('\n'.join(problemi) or 'Nessun problema.')
    return bool(problemi)


if __name__ == '__main__':
    raise SystemExit(main())
