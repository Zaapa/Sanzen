"""Disegna i pezzi d'ambiente amb_* (SNZ-6) in gioco/asset/modelli: .bbmodel e PNG, senza librerie.

Ogni materiale è una toppa della texture allineata a 16 texel (ARCHITETTURA 7.4, A-35); le facce ne ritagliano un
rettangolo della loro misura. Dopo: strumenti/verifica_modelli --correggi, che porta i file alla forma canonica.
Riscrive i pezzi da capo: chi ne ritocca uno in Blockbench lo toglie prima da PEZZI.

    python prova/genera_ambienti.py
"""
import itertools
import json
import os
import random
import struct
import uuid
import zlib

CARTELLA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gioco', 'asset', 'modelli')
LATI = ('north', 'east', 'south', 'west', 'up', 'down')

# Toni dal più scuro al più chiaro. I nomi finiscono in tavolozza.json.
COLORI = {
    'campo base, erba': ['#6c6836', '#7c763c', '#8d8444', '#9f924e', '#bda65a'],
    'campo base, steli': ['#57592f', '#74733a', '#948640', '#b69a49', '#cfb25c'],
    'campo base, terra': ['#5d4535', '#6d523e', '#7d6049', '#8e6f55'],
    'campo base, corteccia': ['#4f3a2e', '#604737', '#715542', '#82644e'],
    'campo base, foglie arancio': ['#7c3f22', '#9a4e26', '#b8622c', '#cf7a35', '#e09746', '#efb867'],
    'campo base, foglie rosse': ['#5c2925', '#78342a', '#944031', '#ad4f38', '#c56746', '#d98b5d'],
    'campo base, foglie ocra': ['#71541f', '#8e6f2c', '#aa8737', '#c19d45', '#d5b55c', '#e8d084'],
    'campo base, fiori viola': ['#4b3566', '#634683', '#7d5ba0', '#9a7abb'],
    'campo base, fiori bianchi': ['#b9b3ac', '#d6d0c6', '#ece7dc', '#faf6ee'],
    'campo base, fiori rossi': ['#4a1522', '#651c2c', '#832839', '#a33b48'],
    'campo base, roccia': ['#776e65', '#887e73', '#998e81', '#aa9e90', '#bcb0a0'],
    'campo base, legno': ['#664229', '#8a5c39', '#9f6e45', '#b18051', '#c39362'],
    'campo base, coperta': ['#2f4a53', '#3a5a64', '#466a74', '#567b84'],
    'campo base, lino': ['#cdb99a', '#ddcbad', '#ebdcc1'],
    'campo base, filo di lana': ['#d9a441'],
    'città, intonaco': ['#b09a7d', '#c3ad8f', '#d1bd9d', '#decdae', '#eadcc2'],
    'città, pietra chiara': ['#6d655d', '#8b8277', '#9c9286', '#ada396', '#bfb5a7'],
    'città, tegole': ['#5a2f26', '#713b2d', '#874835', '#9a573f', '#ac6a4d'],
    'città, tegole verdi': ['#2f4640', '#3b584f', '#486a5e', '#577c6d', '#698e7e'],
    'città, tegole viola': ['#3a2945', '#4c375a', '#5f476f', '#745a84', '#8a6f99'],
    'città, tenda rossa': ['#6e2a2a', '#8a3634', '#a2443d'],
    'città, tenda verde': ['#3f5a34', '#527042', '#678550'],
    'città, ferro chiaro': ['#5b606b', '#757b87', '#939aa5', '#b4bac3'],
    'città, rame': ['#7a4428', '#a05c34', '#c27a48', '#dd9c68'],
    'città, terracotta': ['#7c4a35', '#95593e', '#ad6c4b', '#c2825d'],
    'città, oro': ['#b5832c', '#dcab48', '#f3cd74'],
    'città, vetro acceso': ['#e8a44a', '#f5c56b', '#ffe0a0'],
    'città, pozione viola': ['#6f43a8', '#9a6bd6', '#c9a4f2'],
    'città, pozione verde': ['#4c9a4a', '#79c765', '#b9ee97'],
    'città, vortice': ['#173047', '#235c78', '#3f9aa6', '#8fd9cf', '#dcfff4'],
    'casa, ardesia': ['#2e3440', '#3b4250', '#48505f', '#565f6f', '#677182'],
    'casa, tappeto': ['#5c2430', '#742f3b', '#8c3d45'],
    'casa, tappeto blu': ['#27364f', '#34476a', '#435a82'],
    'casa, ricamo': ['#c9a35a', '#e0c07c'],
    'casa, pelliccia': ['#5d4a3c', '#75604d', '#8e7760', '#a89078'],
    'casa, cuoio': ['#4d2f1e', '#653f28', '#7d5033'],
    'casa, cera': ['#d8cba6', '#ece2c2'],
    'casa, pane': ['#a5662c', '#c4853f', '#dba55c'],
    'casa, libri': ['#6b2f2c', '#2f5149', '#34426b', '#7a5a2a'],
    'casa, tela': ['#8f7a58', '#a68f69', '#bba67f'],
    'regione, roccia scura': ['#2b2f3a', '#383d4a', '#464c5a', '#565d6c'],
    'regione, minerale': ['#2f6fa8', '#4a9bd0', '#7cc3ea', '#c8ecff'],
    'regione, erba fresca': ['#2c5b34', '#3b7a41', '#4f9a4e', '#74b95f'],
    'regione, germogli': ['#b6dc45', '#e2f57a'],
    'dungeon, muro': ['#25252e', '#3b3b48', '#454553', '#4f4f5e', '#5a5a6a', '#676778'],
    'dungeon, pavimento': ['#302f37', '#403f48', '#4a4852', '#54525c', '#5f5d67'],
    'dungeon, soffitto': ['#1d1d25', '#282831', '#30303a', '#383843'],
    'dungeon, stipite': ['#4b4753', '#5c5764', '#6a6572', '#787380', '#8a8491'],
    'dungeon, muschio': ['#36493f', '#42584a'],
    'dungeon, ferro': ['#1b1c22', '#2a2b33', '#3a3b45'],
    'dungeon, legno scuro': ['#3a2a22', '#4a362b', '#5a4436'],
    'dungeon, fiamma': ['#f07a24', '#ffa53a', '#ffcf62', '#fff0b4'],
}
T = {nome.split(', ')[1]: [tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in toni] for nome, toni in COLORI.items()}


# ---- toppe ----------------------------------------------------------------------------------------------------

class Toppa:
    """Un rettangolo di texel da dipingere."""

    def __init__(self, w, h, colore):
        self.w, self.h = w, h
        self.p = [[colore] * w for _ in range(h)]

    def rett(self, x, y, w, h, colore):
        for j in range(max(0, y), min(self.h, y + h)):
            for i in range(max(0, x), min(self.w, x + w)):
                self.p[j][i] = colore

    def punto(self, x, y, colore):
        self.rett(x, y, 1, 1, colore)


def piastrelle(w, h, toni, seme, quante=None, lati=(2, 4)):
    """La stessa superficie del personaggio: piastrelle irregolari di toni vicini, senza contorni."""
    r = random.Random(seme)
    t = Toppa(w, h, toni[len(toni) // 2])
    for _ in range(quante or w * h // 9):
        t.rett(r.randint(-1, w - 1), r.randint(-1, h - 1), r.randint(*lati), r.randint(*lati), r.choice(toni))
    return t


def foglie_cadute(t, quante, r):
    """Foglie d'autunno sul terreno: due texel, una chiara e una in ombra."""
    for _ in range(quante):
        x, y = r.randint(1, t.w - 3), r.randint(1, t.h - 3)
        toni = T[r.choice(('foglie arancio', 'foglie arancio', 'foglie rosse', 'foglie ocra'))]
        t.rett(x, y, 2, 1, toni[3])
        t.punto(x + r.randint(0, 1), y + 1, toni[1])


def erba_sopra(seme):
    e = T['erba']
    t = piastrelle(16, 16, e[1:4], seme, 34)
    r = random.Random(seme + 1)
    for _ in range(6):
        x, y = r.randint(1, 14), r.randint(1, 13)
        t.punto(x, y, e[4])
        t.punto(x, y + 1, e[0])
    foglie_cadute(t, 2, r)
    return t


def terra_lato(seme, cima=None, frangia=(2, 5)):
    t = piastrelle(16, 16, T['terra'], seme, 30)
    r = random.Random(seme + 7)
    if cima:
        x = 0
        while x < 16:
            largo, alto = r.randint(1, 3), r.randint(*frangia)
            t.rett(x, 0, largo, alto, r.choice(cima[1:3]))
            t.rett(x, alto, largo, 1, T['terra'][0])
            x += largo
        t.rett(0, 0, 16, 1, cima[-2])
    return t


def ciottolo(t, x, y, w, h, tono):
    """Un sasso tondo visto da sopra: angoli smussati, luce in alto, ombra sotto."""
    r = T['roccia']
    t.rett(x, y + 1, w, h, T['terra'][0])
    t.rett(x, y, w, h, r[tono])
    t.rett(x, y, w, 1, r[min(4, tono + 1)])
    t.rett(x + w // 2, y + h - 1, w - w // 2, 1, r[tono - 1])
    if w > 2 and h > 2:
        for a, b in ((x, y), (x + w - 1, y), (x, y + h - 1), (x + w - 1, y + h - 1)):
            t.punto(a, b, T['terra'][1])


def sentiero_sopra():
    """Ciottoli di misure diverse nella terra battuta."""
    t = piastrelle(16, 16, T['terra'][1:], 21, 30)
    for x, y, w, h, c in ((0, 1, 5, 4, 3), (6, 0, 3, 3, 1), (10, 1, 5, 5, 2), (1, 7, 3, 3, 2), (5, 5, 4, 5, 4), (11, 8, 4, 3, 3),
                          (0, 12, 3, 3, 4), (4, 11, 5, 4, 2), (10, 12, 3, 3, 3), (14, 12, 2, 2, 1), (9, 10, 2, 1, 1), (3, 5, 1, 1, 2)):
        ciottolo(t, x, y, w, h, min(c, 3))
    foglie_cadute(t, 1, random.Random(24))
    return t


def terra_sopra():
    t = piastrelle(16, 16, T['terra'][1:], 22, 34)
    for x, y, w, h, c in ((2, 3, 2, 2, 2), (11, 2, 3, 2, 3), (7, 9, 2, 1, 2), (13, 11, 2, 2, 2), (3, 12, 3, 2, 3)):
        ciottolo(t, x, y, w, h, c)
    foglie_cadute(t, 3, random.Random(23))
    return t


def corteccia(w, h, seme):
    c = T['corteccia']
    r = random.Random(seme)
    t = Toppa(w, h, c[1])
    for x in range(0, w, 2):
        y = -r.randint(0, 5)
        while y < h:
            alto = r.randint(3, 8)
            t.rett(x, y, 2, alto, c[r.choice((0, 1, 1, 2, 2, 3))])
            y += alto
    return t


def foglie(w, h, colore, quali, seme):
    f = [T[colore][i] for i in quali]
    t = piastrelle(w, h, f[1:-1], seme, w * h // 8, (2, 5))
    r = random.Random(seme + 3)
    for _ in range(w * h // 40):
        x, y = r.randint(0, w - 3), r.randint(0, h - 3)
        t.rett(x, y, 2, 1, f[-1])
        t.rett(x, y + 1, 2, 1, f[0])
    return t


def assi(w, h, toni, seme, alte=4):
    """Assi orizzontali alte `alte`, con la fuga scura sotto ognuna."""
    r = random.Random(seme)
    t = Toppa(w, h, toni[2])
    for y in range(0, h, alte):
        tono = r.choice((2, 3))
        t.rett(0, y, w, alte, toni[tono])
        for _ in range(w // 5):
            vicino = toni[r.choice((tono - 1, min(tono + 1, len(toni) - 1)))]
            t.rett(r.randint(0, w - 2), y + r.randint(0, alte - 2), r.randint(3, 7), 1, vicino)
        t.rett(0, y + alte - 1, w, 1, toni[0])
    return t


def venature(w, h, toni, seme):
    t = Toppa(w, h, toni[1])
    r = random.Random(seme)
    for _ in range(w * h // 10):
        t.rett(r.randint(-1, w - 1), r.randint(0, h - 1), r.randint(3, 7), 1, r.choice(toni))
    return t


def coperta(w, h):
    c, oro = T['coperta'], T['filo di lana']
    t = piastrelle(w, h, c[1:], 5, w * h // 12, (2, 4))
    for y in range(3, h, 8):
        t.rett(0, y, w, 1, oro[0])
        t.rett(0, y + 2, w, 1, c[0])
    return t


def pietra(t, x, y, w, h, toni, r, tono):
    """Una pietra squadrata: luce sopra, ombra sotto e dentro poche piastrelle."""
    t.rett(x, y, w, h, toni[tono])
    for _ in range(max(1, w * h // 14)):
        a, b = r.randint(x, x + w - 2), r.randint(y + 1, y + h - 3)
        vicino = toni[min(len(toni) - 1, max(1, tono + r.choice((-1, 1))))]
        t.rett(a, b, min(r.randint(2, 3), x + w - a), r.randint(1, 2), vicino)
    t.rett(x, y, w, 1, toni[min(tono + 1, len(toni) - 1)])
    t.rett(x, y + h - 1, w, 1, toni[max(1, tono - 1)])


def muro(seme, muschio=False):
    """Due corsi di pietre. Le fughe ai bordi sono uguali su ogni faccia, e la pietra che passa nella cella accanto ha
    sempre lo stesso tono: così due muri vicini, girati come si vuole, combaciano."""
    toni = T['muro']
    r = random.Random(seme)
    t = Toppa(16, 16, toni[0])
    pietra(t, 5, 0, 7, 7, toni, r, r.choice((2, 4)))
    pietra(t, 0, 0, 4, 7, toni, r, 3)
    pietra(t, 13, 0, 3, 7, toni, r, 3)
    pietra(t, 0, 8, 7, 7, toni, r, 3)
    pietra(t, 8, 8, 8, 7, toni, r, 3)
    if muschio:
        m = T['muschio']
        for x, y, w, h in ((5, 5, 5, 2), (8, 7, 3, 2), (1, 13, 4, 2), (3, 12, 2, 1)):
            t.rett(x, y, w, h, m[0])
            t.rett(x, y, w - 1, 1, m[1])
    return t


def pavimento():
    """Lastre irregolari. Le fughe tagliano i lati a metà e gli angoli restano lastra: quattro celle vicine ne fanno una
    più grande, e il metro della cella non si vede."""
    toni = T['pavimento']
    t = piastrelle(16, 16, toni[1:4], 41, 20, (2, 5))
    t.rett(0, 0, 7, 7, toni[2])
    t.rett(1, 2, 4, 3, toni[1])
    t.rett(8, 8, 3, 4, toni[3])
    for x, y, w, h in ((7, 0, 1, 10), (0, 7, 7, 1), (10, 7, 6, 1), (10, 7, 1, 5), (7, 9, 3, 1), (7, 12, 4, 1), (7, 12, 1, 4)):
        t.rett(x, y, w, h, toni[0])
    for x, y, w in ((1, 8, 4), (11, 8, 4), (8, 10, 2), (8, 0, 3)):
        t.rett(x, y, w, 1, toni[4])
    for x, y in ((12, 12), (13, 12), (13, 13), (14, 13), (3, 11), (3, 12), (4, 12)):
        t.punto(x, y, toni[0])
    return t


def soffitto_sotto():
    toni = T['soffitto']
    t = piastrelle(16, 16, toni[1:], 51, 22, (3, 6))
    for x, y, w, h in ((0, 7, 6, 1), (5, 4, 1, 4), (5, 4, 7, 1), (11, 4, 1, 7), (11, 7, 5, 1), (7, 11, 1, 5), (7, 11, 5, 1), (7, 0, 1, 4)):
        t.rett(x, y, w, h, toni[0])
    return t


def conci(w, h, seme):
    """Blocchi chiari e squadrati, alti 8: il bordo della porta si riconosce dal muro."""
    toni = T['stipite']
    r = random.Random(seme)
    t = Toppa(w, h, toni[0])
    for y in range(0, h, 8):
        passo = 16 if (y // 8) % 2 == 0 else 8
        for x in range(0, w, passo):
            pietra(t, x, y, passo - (1 if x + passo < w else 0), 7, toni, r, r.choice((2, 3)))
    return t


def archi(w, h):
    """I conci dell'architrave, in piedi, con la chiave al centro."""
    toni = T['stipite']
    r = random.Random(9)
    t = Toppa(w, h, toni[0])
    tagli = [0, 8, 16, 24, 40, 48, 56, 64]
    for a, b in zip(tagli, tagli[1:]):
        pietra(t, a, 0, b - a - (1 if b < w else 0), h - 1, toni, r, 3 if b - a == 16 else 2)
    return t


# ---- modelli --------------------------------------------------------------------------------------------------

class Modello:
    def __init__(self, nome, largo, alto):
        self.nome, self.largo, self.alto = nome, largo, alto
        self.r = random.Random(nome)
        self.immagini = [(nome, Toppa(largo, alto, None), [])]
        self.toppe, self.cubi, self.locator = {}, [], []

    def toppa(self, nome, t, immagine=0):
        """Mette la toppa nel primo posto libero, a passi di 16 texel."""
        assert t.w % 16 == 0 and t.h % 16 == 0
        _, tela, occupati = self.immagini[immagine]
        for y in range(0, tela.h - t.h + 1, 16):
            for x in range(0, tela.w - t.w + 1, 16):
                if all(x + t.w <= a or a + w <= x or y + t.h <= b or b + h <= y for a, b, w, h in occupati):
                    occupati.append((x, y, t.w, t.h))
                    for j in range(t.h):
                        tela.p[y + j][x:x + t.w] = t.p[j]
                    self.toppe[nome] = (immagine, x, y, t.w, t.h)
                    return
        raise ValueError(f"{self.nome}: non c'è posto per {nome}")

    def cubo(self, nome, da, a, materiali, rotazione=(0, 0, 0), perno=None):
        """`materiali`: una toppa per tutte le facce, o lato → toppa; 'lati' vale per i quattro in piedi. Una toppa è un
        nome (il ritaglio si sceglie a caso, sempre uguale) o (nome, u, v)."""
        if not isinstance(materiali, dict):
            materiali = {'lati': materiali, 'up': materiali, 'down': materiali}
        dx, dy, dz = (a[i] - da[i] for i in range(3))
        misure = {'north': (dx, dy), 'south': (dx, dy), 'east': (dz, dy), 'west': (dz, dy), 'up': (dx, dz), 'down': (dx, dz)}
        facce = {}
        for lato in LATI:
            voce = materiali[lato] if lato in materiali else materiali['lati']
            w, h = misure[lato]
            immagine, x, y, tw, th = self.toppe[voce if isinstance(voce, str) else voce[0]]
            u, v = (self.r.randint(0, max(0, tw - w)), self.r.randint(0, max(0, th - h))) if isinstance(voce, str) else voce[1:]
            assert u + w <= tw and v + h <= th, f'{self.nome}/{nome}/{lato}: {w}x{h} non sta in {voce}'
            facce[lato] = {'texture': immagine, 'uv': [x + u, y + v, x + u + w, y + v + h]}
        self.cubi.append({
            'autouv': 0, 'box_uv': False, 'color': 0, 'export': True, 'faces': facce, 'from': list(da), 'locked': False,
            'name': nome, 'origin': perno or [(da[i] + a[i]) / 2 for i in range(3)], 'rotation': list(rotazione),
            'to': list(a), 'type': 'cube', 'uuid': self.uuid(nome)})

    def senza_fondo(self, *quali):
        """Toglie le facce di sotto che non si vedono mai (a terra, o su un altro cubo): per i pezzi che nei luoghi stanno a
        centinaia. `quali`: come cominciano i nomi dei cubi; senza, tutti."""
        for cubo in self.cubi:
            if not cubo['name'].startswith(quali or ''):
                continue
            cubo['faces']['down'] = {'texture': None, 'uv': [0, 0, 0, 0]}

    def uuid(self, nome):
        return str(uuid.uuid5(uuid.NAMESPACE_URL, f'sanzen/{self.nome}/{nome}'))

    def socket(self, nome, dove):
        self.locator.append({'ignore_inherited_scale': False, 'locked': False, 'name': nome, 'position': list(dove),
                             'rotation': [0, 0, 0], 'type': 'locator', 'uuid': self.uuid(nome), 'visibility': True})

    def scrivi(self, cartella=CARTELLA):
        elementi = self.cubi + self.locator
        texture = []
        for i, (nome, tela, _) in enumerate(self.immagini):
            scrivi_png(os.path.join(cartella, nome + '.png'), tela)
            texture.append({'folder': '', 'height': tela.h, 'id': str(i), 'internal': True, 'name': nome + '.png',
                            'relative_path': nome + '.png', 'render_mode': 'emissive' if nome.endswith('_emissivo') else 'default',
                            'saved': True, 'uuid': self.uuid(nome + '.png'), 'uv_height': tela.h, 'uv_width': tela.w,
                            'visible': True, 'width': tela.w, 'wrap_mode': 'limited'})
        gruppo = self.uuid('gruppo')
        modello = {
            'ai_agents': 'claude-code', 'ai_used': True, 'elements': elementi,
            'groups': [{'autouv': 0, 'color': 0, 'export': True, 'locked': False, 'name': 'pezzo', 'origin': [0, 0, 0],
                        'rotation': [0, 0, 0], 'uuid': gruppo, 'visibility': True}],
            'meta': {'box_uv': False, 'format_version': '5.0', 'model_format': 'free'}, 'name': self.nome,
            'outliner': [{'children': [e['uuid'] for e in elementi], 'uuid': gruppo}],
            'resolution': {'height': self.alto, 'width': self.largo}, 'textures': texture}
        with open(os.path.join(cartella, self.nome + '.bbmodel'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(json.dumps(modello, ensure_ascii=False, indent='\t', sort_keys=True))


def scrivi_png(percorso, tela):
    # Un texel che nessuna toppa usa prende il colore del vicino: le mipmap non ci mescolano un nero.
    righe, ultimo = [], next(c for riga in tela.p for c in riga if c)
    for riga in tela.p:
        byte = bytearray([0])
        for c in riga:
            ultimo = c or ultimo
            byte += bytes(ultimo)
        righe.append(bytes(byte))

    def pezzo(tipo, dati):
        return struct.pack('>I', len(dati)) + tipo + dati + struct.pack('>I', zlib.crc32(tipo + dati))
    with open(percorso, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + pezzo(b'IHDR', struct.pack('>IIBBBBB', tela.w, tela.h, 8, 2, 0, 0, 0))
                + pezzo(b'IDAT', zlib.compress(b''.join(righe), 9)) + pezzo(b'IEND', b''))


def blocco(nome, lati, sopra, sotto):
    """Una cella piena: quattro lati diversi, sopra e sotto."""
    m = Modello(nome, 64, 32)
    for lato, t in zip(('north', 'east', 'south', 'west'), lati):
        m.toppa(lato, t)
    m.toppa('up', sopra)
    m.toppa('down', sotto)
    m.cubo('blocco', (-8, 0, -8), (8, 16, 8), {lato: (lato, 0, 0) for lato in LATI})
    return m


def terreno_erba():
    return blocco('amb_terreno_erba', [terra_lato(12 + i, T['erba']) for i in range(4)], erba_sopra(11), terra_lato(18))


def terreno_terra():
    return blocco('amb_terreno_terra', [terra_lato(22 + i) for i in range(4)], terra_sopra(), terra_lato(28))


def sentiero():
    return blocco('amb_sentiero', [terra_lato(32 + i, T['roccia'], (1, 2)) for i in range(4)], sentiero_sopra(), terra_lato(38))


def ciottoli():
    """Sassi bassi da spargere su terra e sentiero: solo da vedere, alti al più 12 cm."""
    m = Modello('amb_ciottoli', 32, 16)
    r = T['roccia']
    m.toppa('lato', piastrelle(16, 16, r[:3], 75, 24, (2, 4)))
    m.toppa('sopra', piastrelle(16, 16, r[2:], 76, 24, (2, 4)))
    for i, (x, z, w, h, p) in enumerate(((-7, -5, 4, 2, 3), (-1, -7, 3, 1, 2), (4, -4, 3, 1, 4), (-4, 1, 2, 1, 2), (1, 3, 5, 2, 3), (-7, 5, 3, 1, 2), (6, 6, 2, 1, 2))):
        m.cubo(f'sasso_{i + 1}', (x, 0, z), (x + w, h, z + p), {'lati': 'lato', 'up': 'sopra', 'down': 'lato'})
    m.senza_fondo()
    return m


def foglie_a_terra():
    m = Modello('amb_foglie_a_terra', 48, 16)
    for nome in ('arancio', 'rosse', 'ocra'):
        m.toppa(nome, piastrelle(16, 16, T['foglie ' + nome][1:5], 77, 30, (1, 2)))
    # Una per quadrato di 4 texel: girate come si vuole non si sovrappongono, e non sfarfallano.
    r = random.Random(78)
    for i, (a, b) in enumerate(r.sample([(a, b) for a in range(4) for b in range(4)], 10)):
        w, p = r.choice(((3, 2), (2, 3), (2, 2), (1, 2)))
        x, z = a * 4 - 8, b * 4 - 8
        m.cubo(f'foglia_{i + 1}', (x, 0, z), (x + w, 1, z + p), ('arancio', 'rosse', 'ocra')[i % 3], (0, r.choice((-35, -20, 0, 15, 30, 50)), 0))
    m.senza_fondo()
    return m


def foglia():
    """Una foglia sola, che cade: materiali/foglia_cade.tres le dà uno dei tre colori e la fa scendere."""
    m = Modello('amb_foglia', 48, 16)
    for nome in ('arancio', 'rosse', 'ocra'):
        m.toppa(nome, piastrelle(16, 16, T['foglie ' + nome][2:5], 171, 30, (1, 2)))
    m.cubo('foglia', (-1, 0, -1), (1, 1, 1), {lato: ('arancio', 2 + 2 * i, 4) for i, lato in enumerate(LATI)})
    return m


def erba_alta():
    """Un ciuffo alto fino a 1 m. Lo muove il vento di asset/materiali/erba_vento.tres: piede fermo, punta che oscilla."""
    m = Modello('amb_erba_alta', 32, 16)
    e = T['steli']
    for nome, sposta in (('verde', 0), ('secca', 3)):
        t = Toppa(16, 16, e[1])
        for x in range(16):
            tagli = (2 + (x // 2) % 2 - (1 if sposta == 0 else 0), 5 + sposta, 10 + sposta)
            for y in range(16):
                t.punto(x, y, e[4] if y < tagli[0] else e[3] if y < tagli[1] else e[2] if y < tagli[2] else e[1] if y < 14 else e[0])
        m.toppa(nome, t)
    # x, z, larghezza, altezza, secco, inclinazione: gli steli si aprono a ventaglio, i più larghi hanno la punta stretta.
    steli = ((-5, -3, 2, 12, 0, (-6, 0, 8)), (-1, -5, 2, 15, 1, (-8, 0, 2)), (3, -3, 2, 11, 0, (-5, 0, -9)), (-2, 0, 2, 16, 1, (0, 0, 3)),
             (4, 1, 2, 13, 1, (4, 0, -8)), (-5, 3, 1, 9, 0, (9, 0, 8)), (1, 4, 2, 12, 0, (8, 0, -3)), (-1, 2, 1, 10, 0, (5, 0, 5)))
    for i, (x, z, w, alto, secca, gradi) in enumerate(steli):
        nome, u = 'secca' if secca else 'verde', (i * 2) % 14
        taglio = alto if w == 1 else alto - 4
        piede = [x + w / 2, 0, z + 0.5]
        m.cubo(f'stelo_{i + 1}', (x, 0, z), (x + w, taglio, z + 1), (nome, u, alto - taglio), gradi, piede)
        if w == 2:
            m.cubo(f'punta_{i + 1}', (x + i % 2, taglio, z), (x + i % 2 + 1, alto, z + 1), (nome, u, 0), gradi, piede)
    m.senza_fondo()
    return m


def albero(nome, colore):
    # La chioma ha una texture sua, quindi una superficie sua: il vento muove quella e il tronco resta fermo.
    m = Modello(nome, 32, 48)
    m.immagini.append((nome + '_chioma', Toppa(96, 96, None), []))
    m.toppa('corteccia', corteccia(32, 48, 64))
    m.toppa('chiare', foglie(48, 48, colore, (1, 3, 4, 4, 5), 61), 1)
    m.toppa('medie', foglie(48, 48, colore, (0, 2, 3, 3, 4), 62), 1)
    m.toppa('scure', foglie(48, 48, colore, (0, 0, 1, 2, 2), 63), 1)
    chioma = {'lati': 'medie', 'up': 'chiare', 'down': 'scure'}
    bassa = {'lati': 'scure', 'up': 'medie', 'down': 'scure'}
    m.cubo('tronco', (-4, 0, -4), (4, 38, 4), 'corteccia')
    for nome, da, a in (('radice_1', (-6, 0, -2), (-4, 5, 2)), ('radice_2', (4, 0, -3), (7, 3, 1)),
                        ('radice_3', (-3, 0, 4), (1, 6, 6)), ('radice_4', (-1, 0, -7), (3, 4, -4)),
                        ('ramo_1', (4, 17, -2), (15, 20, 1)), ('ramo_2', (-13, 20, -1), (-4, 23, 2))):
        m.cubo(nome, da, a, 'corteccia')
    masse = [((11, 16, -6), (21, 26, 5), bassa), ((-20, 19, -5), (-10, 27, 7), bassa), ((-19, 25, -17), (18, 41, 19), bassa),
             ((-15, 34, -21), (16, 53, 16), chioma), ((-22, 37, -11), (-2, 55, 12), chioma), ((3, 31, -13), (23, 50, 13), chioma),
             ((-12, 36, 5), (13, 51, 23), chioma), ((-13, 50, -14), (14, 66, 13), chioma), ((-6, 60, -8), (9, 74, 8), chioma),
             ((-17, 48, -4), (-5, 61, 9), chioma), ((6, 47, -9), (18, 59, 5), chioma)]
    r = random.Random(m.nome)
    fatte = [((-4, 0, -4), (4, 38, 4))]  # il tronco

    def aggiungi(da, a, quale):
        # Due facce sullo stesso piano sfarfallano: quella massa si sposta o si salta.
        if any(da[i] == b[i] or a[i] == c[i] for b, c in fatte for i in range(3)):
            return False
        fatte.append((da, a))
        m.cubo(f'chioma_{len(fatte) - 1}', da, a, quale)
        return True
    for da, a, quale in masse:
        for tentativo in itertools.count():
            largo = 2 + tentativo // 40  # se lì attorno i piani sono tutti presi, si va un po' più in là
            s = [r.randint(-largo, largo) for _ in range(3)]
            if aggiungi(tuple(da[i] + s[i] for i in range(3)), tuple(a[i] + s[i] for i in range(3)), quale):
                break
    # I ciuffi piccoli rompono i bordi delle masse: ognuno esce per metà da una di loro.
    ciuffi = 0
    while ciuffi < 16:
        da, a = r.choice(fatte[3:12])
        lato, verso = r.choice((0, 2, 0, 2, 1)), r.choice((0, 1))
        centro = [r.randint(da[i], a[i]) for i in range(3)]
        centro[lato] = a[1] if lato == 1 else (da, a)[verso][lato]
        mezzo = [r.randint(3, 6), r.randint(3, 5), r.randint(3, 6)]
        ciuffi += aggiungi(tuple(centro[i] - mezzo[i] for i in range(3)), tuple(centro[i] + mezzo[i] for i in range(3)),
                           {'lati': r.choice(('medie', 'medie', 'chiare')), 'up': 'chiare', 'down': 'scure'})
    return m


def albero_arancio():
    return albero('amb_albero_arancio', 'foglie arancio')


def albero_rosso():
    return albero('amb_albero_rosso', 'foglie rosse')


def albero_ocra():
    return albero('amb_albero_ocra', 'foglie ocra')


def roccia():
    m = Modello('amb_roccia', 64, 64)
    r, e = T['roccia'], T['erba']
    m.toppa('lato', piastrelle(32, 32, r[0:4], 71, 90, (2, 6)))
    m.toppa('sopra', piastrelle(32, 32, r[2:], 72, 80, (2, 6)))
    m.toppa('muschio', piastrelle(32, 16, e[:4], 73, 50, (2, 4)))
    masso = {'lati': 'lato', 'up': 'sopra', 'down': 'lato'}
    m.cubo('masso_1', (-12, 0, -9), (9, 15, 10), masso)
    m.cubo('masso_2', (-9, 4, -12), (6, 21, 7), masso)
    # I massi bassi girano attorno al primo senza entrarci: le basi sono tutte a y = 0.
    m.cubo('masso_3', (9, 0, -11), (14, 10, 5), masso)
    m.cubo('masso_4', (-8, 0, -11), (9, 10, -9), masso)
    m.cubo('masso_5', (-14, 0, -3), (-12, 8, 12), masso)
    m.cubo('masso_6', (-12, 0, 10), (-2, 8, 12), masso)
    m.cubo('sasso', (9, 0, 7), (13, 5, 12), masso)
    m.cubo('muschio_1', (-10, 21, -9), (-1, 22, 3), 'muschio')
    m.cubo('muschio_2', (9, 10, -8), (15, 11, 1), 'muschio')
    m.cubo('muschio_3', (-13, 15, 3), (-6, 16, 11), 'muschio')
    return m


def cassa_toppe(m):
    legno = T['legno']
    m.toppa('assi', assi(16, 16, legno, 81))
    m.toppa('telaio', venature(16, 16, legno[2:], 82))
    m.toppa('dentro', venature(16, 16, legno[:2], 83))


def cassa():
    m = Modello('amb_cassa', 32, 32)
    cassa_toppe(m)
    m.cubo('corpo', (-6, 1, -6), (6, 13, 6), ('assi', 2, 1))
    angoli = [(x, z) for x in (-7, 5) for z in (-7, 5)]
    for n, (x, z) in enumerate(angoli):
        m.cubo(f'montante_{n + 1}', (x, 0, z), (x + 2, 14, z + 2), 'telaio')
    for n, (y, k) in enumerate((y, k) for y in (0, 12) for k in (-7, 5)):
        m.cubo(f'traversa_{n + 1}', (-5, y, k), (5, y + 2, k + 2), 'telaio')
        m.cubo(f'fianco_{n + 1}', (k, y, -5), (k + 2, y + 2, 5), 'telaio')
    return m


def cassa_rotta():
    m = Modello('amb_cassa_rotto', 32, 32)
    cassa_toppe(m)
    m.cubo('fondo', (-5, 1, -5), (5, 2, 5), {'lati': 'dentro', 'up': ('assi', 2, 1), 'down': ('assi', 2, 0)})
    for n, (x, z, alto) in enumerate(((-7, -7, 5), (-7, 5, 11), (5, 5, 7), (5, -7, 3))):
        m.cubo(f'montante_{n + 1}', (x, 0, z), (x + 2, alto, z + 2), {'lati': 'telaio', 'up': 'dentro', 'down': 'telaio'})
    for n, k in enumerate((-7, 5)):
        m.cubo(f'traversa_{n + 1}', (-5, 0, k), (5, 2, k + 2), 'telaio')
        m.cubo(f'fianco_{n + 1}', (k, 0, -5), (k + 2, 2, 5), 'telaio')
    for nome, da, a, v in (('parete_1', (-5, 2, 5), (-1, 9, 6), 2), ('parete_2', (0, 2, 5), (4, 5, 6), 4), ('parete_3', (-6, 2, -3), (-5, 6, 4), 3)):
        m.cubo(nome, da, a, {'lati': ('assi', 3, v), 'up': 'dentro', 'down': 'dentro'})
    asse = {'lati': 'telaio', 'up': 'telaio', 'down': 'telaio'}
    m.cubo('asse_1', (-5, 5, -3), (8, 6, 0), asse, (0, 25, -28))
    m.cubo('asse_2', (3, 2, -5), (6, 3, 7), asse, (-14, -18, 0))
    m.cubo('asse_3', (-12, 0, -11), (-1, 1, -8), asse, (0, 20, 0))
    m.cubo('asse_4', (8, 0, -4), (11, 1, 8), asse, (0, 12, 0))
    m.cubo('scheggia_1', (9, 0, -11), (12, 1, -10), 'telaio', (0, 35, 0))
    m.cubo('scheggia_2', (-11, 0, 8), (-7, 1, 10), 'telaio', (0, -30, 0))
    return m


def letto():
    """Due celle, la testata a −Z: da z = −8 a z = 24."""
    m = Modello('amb_letto', 96, 64)
    legno = T['legno']
    m.toppa('coperta', coperta(32, 32))
    m.toppa('lino', piastrelle(32, 32, T['lino'], 93, 80, (2, 5)))
    m.toppa('sotto', venature(16, 32, legno[:2], 94))
    m.toppa('legno', venature(32, 32, legno[1:], 91))
    m.toppa('assi', assi(16, 16, legno, 92))
    for i, (x, z, alto) in enumerate(((-8, -8, 16), (6, -8, 16), (-8, 22, 10), (6, 22, 10))):
        m.cubo(f'gamba_{i + 1}', (x, 0, z), (x + 2, alto, z + 2), 'legno')
    m.cubo('testata', (-6, 3, -7), (6, 14, -6), {'lati': ('assi', 0, 0), 'up': 'legno', 'down': 'legno'})
    m.cubo('pediera', (-6, 3, 22), (6, 9, 23), {'lati': ('assi', 2, 4), 'up': 'legno', 'down': 'legno'})
    m.cubo('sponda_1', (-8, 3, -6), (-7, 6, 22), 'legno')
    m.cubo('sponda_2', (7, 3, -6), (8, 6, 22), 'legno')
    m.cubo('materasso', (-7, 4, -6), (7, 8, 21), {'lati': 'lino', 'up': 'lino', 'down': 'sotto'})
    m.cubo('cuscino', (-5, 8, -5), (5, 11, 1), 'lino')
    m.cubo('risvolto', (-7, 8, 3), (7, 10, 6), 'lino')
    m.cubo('coperta', (-8, 6, 6), (8, 9, 22), {'lati': ('coperta', 0, 3), 'up': ('coperta', 8, 0), 'down': 'coperta'})
    return m


def pavimento_pietra():
    return blocco('amb_pavimento_pietra_scura', [muro(101 + i) for i in range(4)], pavimento(), soffitto_sotto())


def muro_pietra():
    return blocco('amb_muro_pietra_scura', [muro(111 + i, muschio=i == 2) for i in range(4)], muro(116), muro(117))


def soffitto_pietra():
    return blocco('amb_soffitto_pietra_scura', [muro(121 + i) for i in range(4)], soffitto_sotto(), soffitto_sotto())


def stipite():
    """Un lato della porta, alto 3 m: il vano è dalla parte di +X. L'altro lato è lo stesso pezzo girato di mezzo giro."""
    m = Modello('amb_stipite_pietra_scura', 64, 64)
    m.toppa('conci', conci(16, 48, 131))
    m.toppa('conci_lato', conci(16, 48, 132))
    m.toppa('piana', piastrelle(16, 16, T['stipite'][1:4], 133, 16, (3, 6)))
    for nome, da, a in (('base', (-8, 0, -8), (8, 8, 8)), ('fusto', (-8, 8, -7), (7, 40, 7)), ('capitello', (-8, 40, -8), (8, 48, 8))):
        v = 48 - a[1]
        m.cubo(nome, da, a, {'north': ('conci', 0, v), 'south': ('conci', 0, v), 'east': ('conci_lato', 0, v), 'west': ('conci_lato', 0, v),
                             'up': ('piana', 0, 0), 'down': ('piana', 0, 0)})
    return m


def architrave():
    """Sopra la porta, largo 4 m: poggia sui due stipiti e copre il vano di 2 m. L'origine è nella prima cella."""
    m = Modello('amb_architrave_pietra_scura', 64, 48)
    m.toppa('fronte', archi(64, 16))
    m.toppa('testa', conci(16, 16, 141))
    m.toppa('piana', piastrelle(48, 16, T['stipite'][1:4], 142, 60, (3, 6)))
    for nome, x, w in (('testa_1', -8, 16), ('campata', 8, 32), ('testa_2', 40, 16)):
        m.cubo(nome, (x, 0, -8), (x + w, 16, 8), {'lati': ('testa', 0, 0), 'north': ('fronte', x + 8, 0), 'south': ('fronte', x + 8, 0),
                                                  'up': ('piana', 0, 0), 'down': ('piana', 0, 0)})
    return m


def fuoco(m, y, z):
    """Il cesto di ferro e la fiamma, uguali in tutte le torce: al campo base come nel dungeon."""
    m.immagini.append((m.nome + '_emissivo', Toppa(16, 16, None), []))
    toni = T['fiamma']
    fiamma = Toppa(16, 16, toni[1])
    for a in range(16):
        for b in range(16):
            fiamma.punto(a, b, toni[(0, 1, 1, 2, 2, 3, 2, 3, 1, 1, 2, 2, 1, 0, 1, 0)[(b + (a * 5 % 3)) % 16]])
    m.toppa('fiamma', fiamma, 1)
    m.cubo('cesto', (-3, y, z - 3), (3, y + 2, z + 3), 'ferro')
    for i, (a, b) in enumerate(((-3, -3), (2, -3), (-3, 2), (2, 2))):
        m.cubo(f'punta_{i + 1}', (a, y + 2, z + b), (a + 1, y + 4, z + b + 1), 'ferro')
    # Ogni blocco ha le sue colonne di texel, con una libera in mezzo: materiali/fiamma.tres lo riconosce da lì e lo
    # muove intero. Ognuno comincia dentro quello sotto, così salendo non si stacca.
    for i, (x, b, k, w, alto, u) in enumerate(((-2, 2, -2, 4, 4, 0), (-1, 5, -1, 2, 4, 5), (-0.5, 8, -0.5, 1, 3, 8),
                                              (-2.5, 3, -0.5, 2, 5, 10), (0.5, 3, -2.5, 2, 4, 13))):
        m.cubo(f'fiamma_{i + 1}', (x, y + b, z + k), (x + w, y + b + alto, z + k + w), ('fiamma', u, 0))


def fiore(nome, colore):
    """Una piantina con due corolle, alta mezzo metro: sta dove l'erba è rada. Si muove col vento dell'erba."""
    m = Modello(nome, 48, 16)
    c, e = T[colore], T['steli']
    m.toppa('petali', piastrelle(16, 16, c[1:], 161, 60, (1, 2)))
    m.toppa('stelo', piastrelle(16, 16, e[:3], 162, 40, (1, 3)))
    m.toppa('cuore', piastrelle(16, 16, T['filo di lana'] + T['foglie ocra'][3:5], 163, 60, (1, 2)))
    petali = {'lati': 'petali', 'up': 'petali', 'down': 'petali'}
    for i, (x, z, alto, gradi) in enumerate(((-1, -1, 7, (0, 0, 5)), (2, 1, 5, (4, 0, -8)))):
        piede = [x + 0.5, 0, z + 0.5]
        m.cubo(f'stelo_{i + 1}', (x, 0, z), (x + 1, alto, z + 1), 'stelo', gradi, piede)
        # La corolla è una croce: due petali lunghi incrociati, a mezzo voxel di quota, e il cuore che sporge.
        m.cubo(f'petali_{i + 1}a', (x - 1, alto, z), (x + 2, alto + 1, z + 1), petali, gradi, piede)
        m.cubo(f'petali_{i + 1}b', (x, alto - 0.5, z - 1), (x + 1, alto + 0.5, z + 2), petali, gradi, piede)
        m.cubo(f'cuore_{i + 1}', (x, alto + 0.5, z), (x + 1, alto + 1.5, z + 1), 'cuore', gradi, piede)
    m.cubo('foglia', (-3, 0, 0), (0, 1, 1), 'stelo', (0, 30, 20), [0, 0, 0.5])
    return m


def fiore_viola():
    return fiore('amb_fiore_viola', 'fiori viola')


def fiore_bianco():
    return fiore('amb_fiore_bianco', 'fiori bianchi')


def fiore_rosso():
    return fiore('amb_fiore_rosso', 'fiori rossi')


def torcia_toppe(m):
    m.toppa('ferro', piastrelle(16, 16, T['ferro'], 151, 24, (2, 4)))
    m.toppa('legno', venature(32, 32, T['legno scuro'], 152))


def torcia():
    """Si appende al muro che sta dalla parte di +Z della sua cella. La luce va nel punto socket_luce."""
    m = Modello('amb_torcia', 64, 32)
    torcia_toppe(m)
    fuoco(m, 9, 2)
    m.cubo('piastra', (-3, 0, 7), (3, 9, 8), 'ferro')
    m.cubo('braccio', (-1, 3, 4), (1, 5, 7), 'ferro')
    m.cubo('manico', (-1, 0, 1), (1, 9, 3), 'legno')
    m.cubo('anello', (-2, 3, 0), (2, 5, 4), 'ferro')
    m.socket('socket_luce', (0, 16, -2))
    return m


def torcia_palo():
    """La stessa torcia su un palo piantato a terra, alta 2,4 m."""
    m = Modello('amb_torcia_palo', 64, 32)
    torcia_toppe(m)
    fuoco(m, 28, 0)
    m.cubo('palo', (-1, 0, -1), (1, 28, 1), 'legno')
    m.cubo('fascia', (-2, 23, -2), (2, 26, 2), 'ferro')
    m.cubo('zeppa_1', (-3, 0, -2), (-1, 3, 1), 'legno')
    m.cubo('zeppa_2', (1, 0, -1), (3, 4, 2), 'legno')
    m.socket('socket_luce', (0, 36, 0))
    return m


PEZZI = (terreno_erba, terreno_terra, sentiero, erba_alta, fiore_viola, fiore_bianco, fiore_rosso, foglie_a_terra, foglia, ciottoli, albero_arancio, albero_rosso, albero_ocra,
         roccia, cassa, cassa_rotta, letto, torcia_palo,
         torcia, pavimento_pietra, muro_pietra, soffitto_pietra, stipite, architrave)


def tavolozza():
    """Rimette in tavolozza.json i colori di questi pezzi; quelli degli altri restano com'erano."""
    percorso = os.path.join(CARTELLA, 'tavolozza.json')
    with open(percorso, encoding='utf-8') as f:
        voci = [v for v in json.load(f)['colors'] if not v['name'].startswith(('campo base, ', 'dungeon, ', 'città, ', 'regione, ', 'casa, '))]
    for nome, toni in COLORI.items():
        voci += [{'color': c, 'name': f'{nome} {i + 1}'} for i, c in enumerate(toni)]
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n  "colors": [\n' + ',\n'.join('    { "color": "%s", "name": "%s" }' % (v['color'], v['name']) for v in voci) + '\n  ]\n}\n')


if __name__ == '__main__':
    tavolozza()
    for pezzo in PEZZI:
        modello = pezzo()
        modello.scrivi()
        print(modello.nome, 12 * len(modello.cubi), 'triangoli')
