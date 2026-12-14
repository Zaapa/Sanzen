"""Disegna le facce (SNZ-146) in gioco/asset/modelli: mod_faccia_<forma degli occhi>.bbmodel e PNG, senza librerie.

    python prova/genera_facce.py [--mostra corti|lunghi|treccia] [--frange FILE]

Scrive anche prova/facce_esempio.json, la proposta dei dati, e build/da-guardare/facce_serie.bbmodel, la serie montata per
guardarla. Poi controlla coi numeri: pezzi, forme, espressioni, bocche e capigliature. Con --frange scrive la ricetta per le
capigliature e le mette corrette in build/frange/, per verifica_modelli. Il contratto col gioco è in ARCHITETTURA 7.4, «La faccia».
Gli stili scartati e la prova sui mercanti sono nei commit c8d1b0c e 8492219.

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
    'R': rgb('#832839'), 'r': rgb('#a33b48'), 'T': rgb('#ece2c2')}


# ---- i pezzi -------------------------------------------------------------------------------------------------------

class Pezzo:
    """Un cubo col suo osso. `righe` è il davanti, dall'alto; di un pezzo sinistro si scrive dal naso verso l'orecchio, e il
    destro è a specchio. `lati`: il colore degli altri lati, None se non si disegnano (una piastra). `alzato`: di quanto sta più
    su a riposo un pezzo nascosto, perché dentro la testa due piastre non stiano mai sullo stesso piano."""

    def __init__(self, osso, x, y, righe, lati=None, spesso=1, piano=None, densita=1, alzato=0):
        largo, alto = len(righe[0]) / densita, len(righe) / densita
        assert largo == int(largo) and alto == int(alto) and len({len(r) for r in righe}) == 1, osso
        self.osso, self.righe, self.lati, self.densita, self.alzato = osso, righe, lati, densita, alzato
        # A riposo il piano davanti sta sulla mezza unità (ARCHITETTURA 7.4): gli ottavi li danno le pose.
        self.davanti = piano if piano is not None else -4.5 if lati is None else -5
        self.da, self.a = [x, y + alzato, self.davanti], [x + int(largo), y + alzato + int(alto), self.davanti + spesso]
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

    def __init__(self, nome, pezzi, sopracciglia, occhi, bocche, sempre):
        self.nome, self.pezzi, self.sempre = nome, {p.osso: p for p in pezzi}, sempre
        self.pose = {'brows': sopracciglia, 'eyes': occhi, 'mouth': bocche}

    def posa(self, parte, nome, guarda=0):
        """Osso -> (piano, dx, dy, gradi) dei pezzi che si vedono. `guarda`: -1 verso x < 0, 1 verso x > 0, di un texel."""
        fuori = {}
        for osso, (piano, dx, dy, gradi) in self.pose[parte][nome].items():
            for intero, segno in [(osso, 1)] if osso in self.pezzi else [(osso + '_l', 1), (osso + '_r', -1)]:
                fuori[intero] = (piano, dx * segno + (guarda / 2 if intero.startswith('pupil') else 0), dy - self.pezzi[intero].alzato, gradi * segno)
        return fuori

    def espressione(self, sopracciglia, occhi, bocca, guarda=0):
        return {**{o: (p, 0, 0, 0) for o, p in self.sempre.items()}, **self.posa('brows', sopracciglia),
                **self.posa('eyes', occhi, guarda), **self.posa('mouth', bocca)}


# Le espressioni sono combinazioni di pose: sopracciglia, occhi, bocca.
ESPRESSIONI = {
    'neutral': ('neutral', 'open', 'neutral'), 'happy': ('happy', 'happy', 'smile'), 'sad': ('sad', 'sad', 'sad'), 'angry': ('angry', 'angry', 'angry'),
    'scared': ('scared', 'scared', 'scared'), 'surprised': ('surprised', 'wide', 'surprised'), 'hurt': ('angry', 'hurt', 'hurt'),
    'asleep': ('happy', 'closed', 'ajar'), 'fainted': ('sad', 'fainted', 'open'), 'suspicious': ('suspicious', 'half', 'neutral'),
    'disgusted': ('disgusted', 'half', 'disgusted')}
PARLA = ('neutral', 'ajar', 'open')    # chiusa, media, aperta

PIASTRA = PELLE - 0.125    # 6 mm davanti alla pelle, a scala 0,75
SOPRA = PIASTRA - 0.125
CIMA = SOPRA - 0.125       # la calotta dei capelli è a -4,5

# Le forme degli occhi, 6 × 6 texel dal naso verso l'orecchio, la riga più bassa a y = 30,5 + `giu`. `pupille`: la piastra alta 4
# che sta sulle ultime quattro righe; `quale`: con ogni disegno dell'occhio, quella intera ('') o quella bassa ('_low').
VUOTO = '......'
FORME = {
    'grandi': {'giu': 0, 'occhi': {
        'open': [VUOTO, VUOTO, 'LLLLL.', 'WWWWW.', 'WWWWW.', 'wWWWw.'], 'angry': [VUOTO, VUOTO, '..LLL.', 'LLLWW.', 'WWWWW.', 'wWWWw.'],
        'sad': [VUOTO, VUOTO, 'LLL...', 'WWLLL.', 'WWWWW.', 'wWWWw.'], 'half': [VUOTO, VUOTO, VUOTO, 'LLLLL.', 'WWWWW.', 'wWWWw.'],
        'wide': [VUOTO, 'LLLLL.', 'WWWWW.', 'WWWWW.', 'WWWWW.', 'wWWWw.']},
        'pupille': {'': ['....', 'IPH.', 'IPI.', 'iii.'], '_low': ['....', '....', 'IPI.', 'iii.'], '_small': ['....', '.P..', '.P..', '....']},
        'basse': ('angry', 'sad', 'half')},
    'tondi': {'giu': -0.5, 'occhi': {
        'open': [VUOTO, '.LLL..', 'LWWWL.', 'WWWWW.', 'WWWWW.', '.WWW..'], 'angry': [VUOTO, VUOTO, '..LLL.', 'LLLWW.', 'WWWWW.', '.WWW..'],
        'sad': [VUOTO, VUOTO, 'LLL...', 'WWLLL.', 'WWWWW.', '.WWW..'], 'half': [VUOTO, VUOTO, VUOTO, 'LLLLL.', 'WWWWW.', '.WWW..'],
        'wide': ['.LLL..', 'LWWWL.', 'WWWWW.', 'WWWWW.', 'WWWWW.', '.WWW..']},
        'pupille': {'': ['.P..', 'IPH.', 'IPI.', '.i..'], '_low': ['....', '....', 'IPI.', '.i..'], '_small': ['....', '.P..', '.P..', '....']},
        'basse': ('angry', 'sad', 'half')},
    'mandorla': {'giu': 0, 'occhi': {
        'open': [VUOTO, VUOTO, '....L.', 'LLLLL.', 'WWWWW.', '.WWWw.'], 'angry': [VUOTO, VUOTO, '...LL.', 'LLLL..', 'LWWWW.', '.WWWw.'],
        'sad': [VUOTO, VUOTO, VUOTO, 'LLLL..', 'WWWWL.', '.WWWL.'], 'half': [VUOTO, VUOTO, VUOTO, '....L.', 'LLLLL.', '.WWWw.'],
        'wide': [VUOTO, '....L.', 'LLLLL.', 'WWWWW.', 'WWWWW.', '.WWWw.']},
        'pupille': {'': ['....', '....', 'IPH.', '.ii.'], '_low': ['....', '....', '....', '.PI.'], '_small': ['....', '.P..', '.P..', '....']},
        'basse': ('half',)},
    'bottone': {'giu': 0, 'occhi': {
        'open': [VUOTO, VUOTO, '.LLL..', VUOTO, VUOTO, VUOTO], 'angry': [VUOTO, VUOTO, '...LL.', '.LL...', VUOTO, VUOTO],
        'sad': [VUOTO, VUOTO, '.LL...', '...LL.', VUOTO, VUOTO], 'half': [VUOTO, VUOTO, VUOTO, '.LLL..', VUOTO, VUOTO],
        'wide': [VUOTO, '.LLL..', 'WWWWW.', 'WWWWW.', 'WWWWW.', 'WWWWW.']},
        'pupille': {'': ['....', 'PHP.', 'PPP.', 'iii.'], '_low': ['....', '....', 'PHP.', 'iii.'], '_small': ['....', '.P..', '.P..', '....']},
        'basse': ('angry', 'sad', 'half')}}
# Gli occhi che sono solo una linea, uguali per tutte le forme.
LINEE = {'happy': [VUOTO, VUOTO, VUOTO, '.LLL..', 'LL.LL.', 'L...L.'], 'closed': [VUOTO, VUOTO, VUOTO, 'aaaaa.', 'LaaaL.', '.LLL..'],
         'hurt': [VUOTO, VUOTO, '...LL.', '.LLL..', '.LLL..', '...LL.'], 'fainted': [VUOTO, VUOTO, 'L...L.', '.L.L..', '..L...', '.L.L..']}
# Le bocche, 16 × 4 texel, da y 28,5 a 30,5: da una guancia all'altra.
BOCCHE = {
    'neutral': ['', '', '...mmmmmm...', '....nnnn....'], 'ajar': ['', '...TTTTTT...', '...DDDDDD...', '....nnnn....'],
    'open': ['...TTTTTT...', '..DRRRRRRD..', '..DRRRRRRD..', '...DDDDDD...'], 'smile': ['', 'gg.m........m.gg', 'gg..mmmmmmmm..gg', '....nnnn....'],
    'sad': ['', '....mmmm....', '..mmnnnnmm..', '.m........m.'], 'angry': ['', '', '..mmmmmmmm..', '..TTTTTTTT..'],
    'scared': ['', '', '...m.mm.m...', '....m..m....'], 'surprised': ['', '....DDDD....', '....DRRD....', '....nnnn....'],
    'hurt': ['', '..mm....mm..', '..TTTTTTTT..', '..mmmmmmmm..'], 'disgusted': ['', '...mmmmmm...', '..mmrrrrmm..', '....rrrr....']}


def faccia(forma):
    """La faccia di una forma degli occhi: tutta disegnata a densità doppia (due texel per unità), solo il naso sporge. Il quasi nero è
    delle pupille e delle ciglia; la bocca ha la linea scura della sua pelle. L'occhio va da 1 a 3,5 unità dal mezzo."""
    q = FORME[forma]
    y, occhi = 30.5 + q['giu'], {**q['occhi'], **LINEE}
    pezzi = [*due('brow_l', -3.5, 32.5, ['..bbb.', '.BBBBB'], densita=2, piano=-5), Pezzo('nose', -0.5, 30.5, ['sa', 'SS'], 'a', densita=2, piano=-5)]
    for n, (nome, righe) in enumerate(occhi.items()):
        pezzi += due('eye_' + nome + '_l', -4, y if nome in q['occhi'] else 30.5, righe, densita=2, piano=-3 + (n - 1) / 2 if n else None)
    for n, (nome, righe) in enumerate(q['pupille'].items()):
        pezzi += due('pupil' + nome + '_l', -3.5, y, righe, densita=2, piano=0.5 + n / 2 if n else -5)
    for n, (nome, righe) in enumerate(BOCCHE.items()):
        pezzi.append(Pezzo('mouth_' + nome, -4, 28.5, [v.center(16, '.') for v in righe], densita=2, piano=-3 + (n - 1) / 2 if n else -5.5, alzato=5.5 if n else 0))
    ciglio = {k: {'brow': (CIMA, 0, dy, gradi)} for k, (dy, gradi) in {
        'neutral': (0.25, 0), 'happy': (0.5, 4), 'sad': (0.375, 16), 'angry': (0, -18), 'scared': (0.375, 18), 'surprised': (0.625, 0), 'disgusted': (0, -6)}.items()}
    # Uno giù e uno su: qui ogni lato ha i suoi gradi, e il destro non è a specchio.
    ciglio['suspicious'] = {'brow_l': (CIMA, 0, 0, -12), 'brow_r': (CIMA, 0, 0.5, -8)}
    pose = {nome: {'eye_' + nome: (PIASTRA, 0, 0, 0)} for nome in occhi}
    pose['scared'] = {**pose['wide'], 'pupil_small': (SOPRA, 0, 0, 0)}
    for nome in q['occhi']:
        pose[nome]['pupil' + ('_low' if nome in q['basse'] else '')] = (SOPRA, 0, 0.25 if nome == 'wide' else 0, 0)
    return Stile(forma, pezzi, ciglio, pose, {n: {'mouth_' + n: (CIMA, 0, 0, 0)} for n in BOCCHE}, {'nose': -5})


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
    return trovati, leggi_png(os.path.join(cartella, m['textures'][0]['relative_path']))


OCCHI = {k: [rgb(c) for c in v] for k, v in {
    'eyes_green': ('#74b95f', '#3b7a41'), 'eyes_blue': ('#7cc3ea', '#2f6fa8'), 'eyes_amber': ('#dba55c', '#a5662c'), 'eyes_brown': ('#a5662c', '#653f28'),
    'eyes_grey': ('#939aa5', '#5b606b'), 'eyes_violet': ('#9a7abb', '#634683'), 'eyes_teal': ('#3f9aa6', '#235c78')}.items()}
PERSONE = {
    'chiara': {'pelle': 'skin_light', 'capelli': 'hair_red', 'iride': 'eyes_green', 'taglio': 'lunghi'},
    'bruna': {'pelle': 'skin_brown', 'capelli': 'hair_black', 'iride': 'eyes_amber', 'taglio': 'corti'},
    'scura': {'pelle': 'skin_dark', 'capelli': 'hair_blond', 'iride': 'eyes_blue', 'taglio': 'treccia'}}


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


def accorcia(cubi):
    """Le frange come le vuole la faccia. La calotta, solo davanti, finisce a 34,5: il resto resta com'è, di dietro. Le ciocche della
    fronte perdono l'unità più bassa, e quelle che scendono ancora salgono di mezza."""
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
                c[k][1] += CIOCCHE[c['name']]
        righe = int(34.5 - c['from'][1])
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


def capelli_di(taglio, corti=True):
    cubi, texture = cubi_del_modello(CARTELLA, 'abito_capelli_' + taglio, ('head',))
    return accorcia(cubi) if corti else cubi, texture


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


def testa_di(m, stile, chi, posa, iride=None):
    """Pelle, capelli e faccia di una persona, ognuno col posto della sua texture nel montaggio."""
    p, (tela, facce) = {**PERSONE[chi], **({'iride': iride} if iride else {})}, stendi(stile)
    pelle, t_pelle = cubi_del_modello(CARTELLA, 'base', ('head',))
    capelli, t_capelli = capelli_di(p['taglio'])
    tutti = []
    for cubi, chiave, texture, cambia in (
            (pelle, 'pelle ', t_pelle, tinta(p['pelle'], ARGILLA)), (capelli, 'capelli ', t_capelli, tinta(p['capelli'])),
            (cubi_di(stile, facce, posa), 'faccia ', tela.p, tinta_faccia(p))):
        posto = m.texture(chiave + chi + (f" {stile.nome} {p['iride']}" if chiave == 'faccia ' else ''), texture, cambia)
        tutti += [(c, posto) for c in cubi]
    return tutti


PASSO, RIGA = 14, 14


def serie(chi='chiara'):
    """Da sinistra a destra per chi guarda di fronte. Righe 1 e 2: le undici espressioni, gli occhi chiusi, lo sguardo ai due lati.
    Riga 3: le tre bocche di chi parla, neutra, e le stesse da arrabbiata; poi contenta che parla. Riga 4: le quattro forme degli occhi, e le
    tre nuove arrabbiate. Riga 5: i sette colori."""
    m, facce = Montaggio('facce_serie'), {k: faccia(k) for k in FORME}
    righe = [[(n, 'grandi', q, {}) for n, q in ESPRESSIONI.items()]
             + [('blink', 'grandi', ('neutral', 'closed', 'neutral'), {}), ('look_left', 'grandi', ESPRESSIONI['neutral'], {'guarda': -1}),
                ('look_right', 'grandi', ESPRESSIONI['neutral'], {'guarda': 1})],
             [(f'talk_{b}', 'grandi', ('neutral', 'open', b), {}) for b in PARLA] + [(f'talk_angry_{b}', 'grandi', ('angry', 'angry', b), {}) for b in PARLA]
             + [('talk_happy', 'grandi', ('happy', 'happy', 'open'), {})],
             [(f'shape_{k}', k, ESPRESSIONI['neutral'], {}) for k in FORME] + [(f'angry_{k}', k, ESPRESSIONI['angry'], {}) for k in list(FORME)[1:]],
             [(k, 'grandi', ESPRESSIONI['neutral'], {'iride': k}) for k in OCCHI]]
    for y, riga in enumerate([righe[0][:7], righe[0][7:], *righe[1:]]):
        assert len(riga) == 7
        for x, (nome, forma, quali, altro) in enumerate(riga):
            posa = facce[forma].espressione(*quali, altro.get('guarda', 0))
            m.gruppo(nome, testa_di(m, facce[forma], chi, posa, altro.get('iride')), ((3 - x) * PASSO, (4 - y) * RIGA - 27, 0))
    return m


# ---- come starebbe nel gioco -----------------------------------------------------------------------------------------

def modulo(stile, cartella):
    """mod_faccia_<forma>: un osso per pezzo, l'origine sul socket_bocca della testa (0, 28, -4), e ogni posa è un'animazione
    (brows_angry, mouth_smile…) che muove solo le ossa della sua parte. Gli occhi e la bocca scattano, le sopracciglia si possono sfumare."""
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
                     'interpolation': 'linear' if parte == 'brows' else 'step', 'uuid': id_di(nome, parte, n, osso, canale)}
                    for canale, valori in (('position', (dx, dy, piano - p.davanti)), ('rotation', (0, 0, gradi)))]}
            animazioni.append({'animators': tracce, 'length': 0.1, 'loop': 'hold', 'name': f'{parte}_{n}', 'override': False, 'snapping': 24,
                               'uuid': id_di(nome, 'animazione', parte, n)})
    scrivi_rgba(os.path.join(cartella, nome + '.png'), tela)
    scrivi_json(os.path.join(cartella, nome + '.bbmodel'), {
        'ai_agents': 'claude-code', 'ai_used': True, 'animations': animazioni, 'elements': elementi, 'groups': ossa,
        'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': nome,
        'outliner': [{'children': rami, 'uuid': ossa[0]['uuid']}], 'resolution': {'height': 64, 'width': 64}, 'textures': [voce_texture(nome, 64)]})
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


def unite(capelli, testa, stile, tela, facce):
    """Ogni sopracciglio con ogni occhio, sguardo e bocca, dentro i bordi e mai sullo stesso piano fra loro o coi capelli. Le tre parti non
    si muovono insieme, quindi bastano le coppie: valgono per tutte le combinazioni."""
    problemi = []
    parti = [[(f'{parte} {n}{g:+d}' if g else f'{parte} {n}', cubi_di(stile, facce, stile.posa(parte, n, g))) for n in pose for g in ((-1, 0, 1) if parte == 'eyes' else (0,))]
             for parte, pose in stile.pose.items()]
    naso = cubi_di(stile, facce, {'nose': (-5, 0, 0, 0)})
    for k, parte in enumerate(parti):
        for nome, cubi in parte:
            for taglio, chioma in capelli.items():
                problemi += controlla_pezzi(f'{stile.nome}, {taglio}, {nome}', cubi, testa + chioma + naso)
            for altra in parti[k + 1:]:
                for altro_nome, altri in altra:
                    problemi += controlla_pezzi(f'{stile.nome}, {nome} con {altro_nome}', cubi, altri)
    return problemi, math.prod(len(p) for p in parti) * len(capelli)


def sguardi():
    """Con lo sguardo di lato l'iride non esce dall'occhio, sulla pelle. Il bottone non ha il bianco: lì si sposta tutto l'occhio."""
    problemi = []
    for forma, q in FORME.items():
        for nome, righe in q['occhi'].items():
            if not any('W' in v for v in righe):
                continue
            su = 1 if nome == 'wide' else 0    # gli occhi larghi alzano la pupilla, ma non di un texel intero
            for pupilla in ('_low' if nome in q['basse'] else '', *(('_small',) if nome == 'wide' else ())):
                for guarda in (-1, 0, 1):
                    for j, riga in enumerate(q['pupille'][pupilla]):
                        for i, c in enumerate(riga):
                            if c != '.' and any(righe[2 + j - k][1 + i + guarda] == '.' for k in range(su + 1)):
                                problemi.append(f'{forma}, {nome}: con lo sguardo {guarda:+d} la pupilla{pupilla} esce dall\'occhio')
    return sorted(set(problemi))


def controlla(mostra=None):
    """Le forme, le espressioni, le bocche e le capigliature: i piani di tutte le combinazioni; che cosa coprono i capelli; quanto sono
    diverse fra loro le facce, in unità quadre (la testa ne ha 64)."""
    problemi = sguardi()
    testa, t_testa = cubi_del_modello(CARTELLA, 'base', ('head',))
    capelli = {t: capelli_di(t) for t in ('corti', 'lunghi', 'treccia')}

    def distanza(a, b):
        return sum(p != q for x, y in zip(a, b) for p, q in zip(x, y)) / FITTO ** 2
    neutre = {}
    for forma in FORME:
        stile = faccia(forma)
        tela, facce = stendi(stile)
        trovati, quante = unite({t: c for t, (c, _) in capelli.items()}, testa, stile, tela, facce)
        problemi += trovati
        colori = {}
        for nome, quali in {**ESPRESSIONI, **{f'{n} che parla, {b}': (*q[:2], b) for n, q in ESPRESSIONI.items() for b in PARLA}}.items():
            cubi = cubi_di(stile, facce, stile.espressione(*quali))
            senza = [(c, tela.p) for c in cubi] + [(c, t_testa) for c in testa]
            soli, nomi = di_fronte(senza), [c['name'] for c in cubi]
            for taglio, (chioma, t_chioma) in capelli.items():
                visti = di_fronte(senza + [(c, t_chioma) for c in chioma])
                for osso, parte in coperti(visti, soli, nomi).items():
                    # Le guance stanno nella piastra del sorriso, e i capelli lunghi le incorniciano.
                    if not osso.startswith('mouth_smile'):
                        problemi.append(f'{forma}, {taglio}, {nome}: i capelli coprono il {parte} % di {osso}')
                if mostra == taglio and 'parla' not in nome:
                    lettere = {c: k for k, c in COLORI.items()}
                    print(f'  {forma} {nome}')
                    for j in range((36 - Y0) * FITTO - 10, 2 * FITTO - 1, -FITTO // 2):
                        print('      ' + ''.join('#' if v[1] and v[1] not in nomi + ['testa'] else '-' if v[1] == 'testa' else lettere.get(v[2], '|')
                                                 for v in visti[j][(X1 + 5) * FITTO - 3:FITTO - 1:-FITTO // 2]))
            colori[nome] = [[v[2] for v in riga] for riga in soli]
        neutre[forma] = colori['neutral']
        coppie = sorted((distanza(colori[a], colori[b]), a, b) for i, a in enumerate(ESPRESSIONI) for b in list(ESPRESSIONI)[i + 1:])
        bocche = min((distanza(colori[f'{n} che parla, {a}'], colori[f'{n} che parla, {b}']), a, b) for n in ESPRESSIONI for a, b in zip(PARLA, (*PARLA[1:], PARLA[0])))
        print(f'  {forma}: {quante} combinazioni; espressioni più vicine: ' + '; '.join(f'{a}-{b} {v:.1f}' for v, a, b in coppie[:4]) + f'; bocche più vicine: {bocche[1]}-{bocche[2]} {bocche[0]:.1f}')
    print('  forme, da neutre: ' + '; '.join(f'{a}-{b} {distanza(neutre[a], neutre[b]):.1f}' for i, a in enumerate(FORME) for b in list(FORME)[i + 1:]))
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


# ---- i dati e le frange ----------------------------------------------------------------------------------------------

def esempio():
    """La proposta dei dati, nella forma di vestiti.json e tinte.json: una riga per voce."""
    def colore(c):
        return '#%02x%02x%02x' % c

    def elenco(nome, voci):
        return f'  "{nome}": [\n' + ',\n'.join('    ' + json.dumps(v, ensure_ascii=False).replace('{', '{ ').replace('}', ' }') for v in voci) + '\n  ]'
    scure = [(c, p) for p in SCURE for c in CIGLIA if ciglia(c, p) != CIGLIA[c]]
    forme = {'grandi': 'eyes_large', 'tondi': 'eyes_round', 'mandorla': 'eyes_almond', 'bottone': 'eyes_button'}
    return '{\n' + ',\n'.join((
        elenco('keys', [{'use': u, 'tones': [colore(c) for c in t]} for u, t in (('skin', ARGILLA), ('brow', CIGLIO), ('eyes', IRIDE), ('face', TRATTI['skin_clay']))]),
        elenco('eyeShapes', [{'id': forme[k], 'model': 'mod_faccia_' + k} for k in FORME]),
        elenco('eyeColors', [{'id': k, 'use': 'eyes', 'tones': [colore(c) for c in v]} for k, v in OCCHI.items()]),
        elenco('faceTones', [{'skin': k, 'tones': [colore(c) for c in v]} for k, v in TRATTI.items()]),
        elenco('browTones', [{'hair': k, 'tones': [colore(c) for c in v]} for k, v in CIGLIA.items()]
               + [{'hair': c, 'skin': p, 'tones': [colore(v) for v in ciglia(c, p)]} for c, p in scure]),
        elenco('expressions', [{'id': k, 'brows': a, 'eyes': b, 'mouth': c, **({'blinks': False} if b in LINEE else {})} for k, (a, b, c) in ESPRESSIONI.items()]),
        elenco('talkMouths', [{'mouth': b} for b in PARLA]))) + '\n}\n'


def ricetta(percorso, cartella):
    """Le capigliature di oggi corrette, in `cartella`, e i valori prima e dopo, in `percorso`."""
    os.makedirs(cartella, exist_ok=True)
    for n in ('tavolozza.json', 'base.bbmodel', 'base.png'):
        shutil.copy(os.path.join(CARTELLA, n), cartella)
    righe = []
    for taglio in ('corti', 'lunghi', 'treccia'):
        nome = 'abito_capelli_' + taglio
        m = leggi_json(CARTELLA, nome + '.bbmodel')
        vecchi = {e['name']: e for e in m['elements']}
        nuovi = accorcia([e for e in m['elements']])
        testa = next(g['uuid'] for g in m['groups'] if g['name'] == 'head')
        righe += [f'\n## {nome}.bbmodel', '', '| Cubo | Campo | Prima | Dopo |', '|---|---|---|---|']
        for c in nuovi:
            prima = vecchi.get(c['name'])
            if prima is None:
                c['uuid'] = id_di(nome, c['name'])
                righe.append(f"| `{c['name']}` (nuovo, osso `head`) | from, to, origin, rotation | — | {c['from']}, {c['to']}, {c['origin']}, {c['rotation']} |")
                righe += [f"| | uv {lato} | — | {'texture null' if v['texture'] is None else v['uv']} |" for lato, v in c['faces'].items()]

                def metti(nodo):
                    if nodo['uuid'] == testa:
                        nodo['children'].append(c['uuid'])
                    for figlio in nodo['children']:
                        if isinstance(figlio, dict):
                            metti(figlio)
                metti(m['outliner'][0])
                continue
            for campo in ('from', 'to', 'origin'):
                if prima[campo] != c[campo]:
                    righe.append(f"| `{c['name']}` | {campo} | {prima[campo]} | {c[campo]} |")
            for lato, v in c['faces'].items():
                if prima['faces'][lato]['uv'] != v['uv']:
                    righe.append(f"| `{c['name']}` | uv {lato} | {prima['faces'][lato]['uv']} | {v['uv']} |")
        m['elements'] = nuovi
        scrivi_json(os.path.join(cartella, nome + '.bbmodel'), m)
        shutil.copy(os.path.join(CARTELLA, nome + '.png'), cartella)
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe) + '\n')


def main():
    radice = os.path.join(CARTELLA, '..', '..', '..')
    a = argparse.ArgumentParser()
    a.add_argument('--mostra', help='un taglio di capelli: la mappa a lettere di ciò che si vede di fronte')
    a.add_argument('--frange', help='il file dove scrivere la ricetta delle frange')
    o = a.parse_args()
    for forma in FORME:
        print(f'mod_faccia_{forma}: {modulo(faccia(forma), CARTELLA)}')
    with open(os.path.join(radice, 'prova', 'facce_esempio.json'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(esempio())
    if o.frange:
        ricetta(o.frange, os.path.join(radice, 'build', 'frange'))
    os.makedirs(os.path.join(radice, 'build', 'da-guardare'), exist_ok=True)
    serie().scrivi(os.path.join(radice, 'build', 'da-guardare'))
    contrasti()
    problemi = controlla(o.mostra)
    print('\n'.join(problemi) or 'Nessun problema.')
    return bool(problemi)


if __name__ == '__main__':
    raise SystemExit(main())
