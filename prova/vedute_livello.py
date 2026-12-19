"""Le vedute di un luogo per la persona (SNZ-363): immagini PNG in prospettiva, ricavate dal .livello coi pezzi di
gioco/dati/pezzi.json, senza il motore (che senza finestra non disegna).

Sono vedute SCHEMATICHE, non catture del gioco: ogni cella è un cubo pieno col colore del suo pezzo, ogni copia le scatole
che ha in pezzi.json (le scale il loro piano inclinato, gli alberi e le palme una chioma), gli edifici le loro celle. Servono
a giudicare le proporzioni, i volumi e il percorso; i materiali, la luce e i modelli veri si vedono solo giocando.

    python prova/vedute_livello.py <file.livello> <cartella> [nome ...]

Le vedute sono quelle di VEDUTE qui sotto, per la città babilonese (SNZ-363): dal fondo, dall'alto, dall'altare, al molo.
Scrive <cartella>/<nome>.png. Nessuna dipendenza oltre a Python.
"""
import json
import math
import os
import struct
import sys
import zlib

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GIOCO = os.path.join(RADICE, 'gioco')
PEZZI = {p['id']: p for p in json.load(open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8'))['entries']}

LARGO, ALTO = 960, 540

# Le vedute: nome, occhio (x, y, z), punto guardato, campo verticale in gradi.
VEDUTE = {
    'dal-fondo': ((44, 8, 143.5), (46, 16, 70), 72),
    'dall-alto': ((100, 105, 190), (46, 8, 72), 48),
    'dall-altare': ((60, 32, 19.5), (46, 10, 110), 66),
    'al-molo': ((83.5, 1.7, 134.5), (52, 12, 100), 70),
    # La città ricostruita sulla sagoma (SNZ-363, quarta tornata): dal fondo valle, dal molo, dall'alto, dalla piazza della gilda.
    'citta-dal-fondo': ((48, 1.7, 108), (48, 19, 50), 80),
    'citta-dal-molo': ((83.5, 1.7, 112.5), (50, 18, 70), 78),
    'citta-dall-alto': ((100, 80, 180), (48, 12, 65), 56),
    'citta-dall-alto-taverna': ((52, 60, 75), (52, 20, 55), 60),
    'citta-dalla-piazza': ((20.5, 23.2, 89.6), (64, 4, 104), 74),
    # Lo schizzo della sagoma sulla montagna (prova/sagoma_citta_montagna.py).
    'sagoma-dal-fondo': ((48, 1.7, 131), (48, 40, 60), 84),
    'sagoma-dal-molo': ((80, 1.7, 136), (44, 34, 70), 84),
    'sagoma-dall-alto': ((105, 75, 190), (46, 30, 55), 66),
}

COLORI = [
    ('bab_terrazza_bordo', '#cdb68a'), ('bab_terrazza', '#ddc89c'), ('bab_lastricato_bordo', '#bfae8a'), ('bab_lastricato', '#d9ccae'),
    ('bab_mosaico_fascia', '#c9a54a'), ('bab_mosaico', '#3a64b4'), ('bab_molo', '#8a6a4a'), ('bab_panchina', '#e6dbc2'),
    ('bab_fontana', '#7fc0d4'), ('bab_pietra_levigata', '#eee5d2'), ('bab_assi', '#9a7650'), ('bab_muro_fascia', '#3058a6'), ('bab_muro', '#c9b386'),
    ('bab_merli', '#e2cfa4'), ('bab_parapetto', '#ead9b2'), ('bab_portale', '#27468a'), ('bab_porta', '#3058a6'),
    ('bab_colonna', '#e9dcc0'), ('bab_ponte', '#d8c497'), ('bab_ruscello', '#55a3b8'), ('bab_cascata', '#9fd3df'),
    ('bab_braciere', '#cf9f45'), ('bab_anfora', '#c07b58'), ('bab_vas', '#c07b58'), ('bab_tenda', '#b04842'),
    ('bab_palma', '#715a40'), ('bab_felce', '#4c7b3a'), ('bab_cespuglio', '#c96690'), ('bab_rampicante', '#3f6c42'),
    ('bab_gradini', '#d4c096'), ('bab_muretto', '#e2cfa4'), ('bab_aiuola', '#6a4a30'), ('bab_ricadente', '#4f8a3a'),
    ('bab_cascata_verde', '#7fb35a'), ('bab_roccia', '#b49a6c'), ('bab_pieno', '#d9c59a'), ('bab_soletta', '#cdb68a'), ('bab_soffitto', '#ddc89c'), ('bab_prato', '#5f9a3e'),
    ('bab_siepe', '#3f7a34'), ('bab_cipresso', '#2f5e2e'), ('bab_alberello', '#5f7a3a'), ('bab_fiori', '#c96690'),
    ('contenimento', '#a8957a'), ('grotta_buio', '#2e2620'), ('vetta', '#8d8378'), ('crinale', '#6f7552'), ('laghetto', '#3b7fa0'), ('cascata', '#9fd3df'), ('terreno_erba', '#5a8c3e'),
    ('terreno_terra', '#8a6d4a'), ('sentiero', '#b49a72'), ('scalinata', '#d4c096'), ('muro_ala', '#c9b386'),
    ('muro_pietra_chiara', '#d6cdbb'), ('muro_intonaco', '#e0d2b4'), ('muro_legno', '#8a6a4a'), ('tetto', '#5a5f6e'),
    ('timpano', '#8a6a4a'), ('solaio', '#8a6a4a'), ('portale', '#5fd0d0'), ('fontana', '#cfc4b0'), ('pontile', '#8a6a4a'),
    ('albero', '#6b4f33'), ('montagna', '#8f8a80'), ('barile', '#7a5434'), ('bancone', '#7a5434'), ('tavolo', '#7a5434'),
    ('panca', '#7a5434'), ('baule', '#7a5434'), ('bacheca', '#7a5434'), ('scaffale', '#6a4a2a'), ('manichino', '#a08060'),
    ('stendardo', '#27468a'), ('limite', None), ('luce_', None), ('vetrina', '#a07040'), ('insegna', '#a07040'),
]
CHIOMA = '#4f8a3a'
CIELO_ALTO, CIELO_BASSO = (118, 166, 214), (214, 228, 236)
NEBBIA = (200, 214, 222)
SOLE = (-0.45, 0.8, 0.4)


def colore(pezzo):
    for prefisso, c in COLORI:
        if pezzo.startswith(prefisso):
            return None if c is None else tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))
    return (150, 150, 150)


def leggi(percorso):
    """Il .livello: la legenda, le celle {(x, s, z): pezzo}, le copie e gli edifici."""
    legenda, celle, copie, edifici = {}, {}, [], []
    parte, strato, riga = None, None, 0
    dim = (0, 0, 0)
    for linea in open(percorso, encoding='utf-8'):
        linea = linea.rstrip('\n')
        testo = linea.split('//')[0].rstrip()
        if parte == 'strato' and strato is not None:
            if testo == '':
                strato = None
                parte = None
                continue
            for x, c in enumerate(testo):
                if c != '.':
                    celle[(x, strato, riga)] = legenda[c]
            riga += 1
            continue
        if parte == 'giri':
            if testo == '':
                parte = None
            continue
        if not testo:
            continue
        parole = testo.split()
        if parole[0] == 'dimensioni':
            dim = tuple(int(v) for v in parole[1:4])
        elif parole[0] in ('legenda', 'copie', 'edifici', 'marcatori', 'semina'):
            parte = parole[0]
        elif parole[0] == 'strato':
            parte, strato, riga = 'strato', int(parole[1]), 0
        elif parole[0] == 'giri':
            parte = 'giri'
        elif parte == 'legenda':
            legenda[parole[0]] = parole[1]
        elif parte == 'copie':
            copie.append((parole[0], float(parole[1]), float(parole[2]), float(parole[3]), float(parole[4]),
                          float(parole[parole.index('scala') + 1]) if 'scala' in parole else 1.0))
        elif parte == 'edifici':
            edifici.append((parole[0], int(parole[1]), int(parole[2]), int(parole[3]),
                            int(parole[parole.index('quota') + 1]) if 'quota' in parole else 0))
    return dim, celle, copie, edifici


def gira(px, pz, gradi):
    q = round(gradi / 90) % 4
    return [(px, pz), (pz, -px), (-px, -pz), (-pz, px)][q]


def scatole(pezzo, x, y, z, gradi, scala):
    """Le scatole del pezzo nel mondo: (x0, y0, z0, x1, y1, z1, colore)."""
    p = PEZZI.get(pezzo)
    c = colore(pezzo)
    if p is None or c is None:
        return []
    fuori = []
    elenco = p.get('boxes') or ([] if ('ramp' in p or p.get('visual') and not p.get('boxes')) else [[-0.5, 0, -0.5, 0.5, 1, 0.5]])
    if 'model' in p and not p.get('boxes') and 'ramp' not in p:
        elenco = [[-0.5, 0, -0.5, 0.5, 1, 0.5]] if p.get('blocksWalk', True) or pezzo.startswith(('bab_terrazza', 'terreno', 'sentiero')) else [[-0.4, 0, -0.4, 0.4, 0.5, 0.4]]
    for b in elenco:
        a = gira(b[0] * scala, b[2] * scala, gradi)
        d = gira(b[3] * scala, b[5] * scala, gradi)
        fuori.append((x + min(a[0], d[0]), y + b[1] * scala, z + min(a[1], d[1]), x + max(a[0], d[0]), y + b[4] * scala, z + max(a[1], d[1]), c))
    if p.get('hides') or pezzo.startswith(('albero', 'pino')):
        r = (p.get('hides') or 1.5) * scala
        fuori.append((x - r, y + 2.6 * scala, z - r, x + r, y + 4.6 * scala, z + r, tuple(int(CHIOMA[i:i + 2], 16) for i in (1, 3, 5))))
    return fuori


# Le montagne lontane (SNZ-136), che non hanno scatole: piramidi con le misure di prova/genera_conca.py. x locale, distanza
# dietro la linea (verso +Z locale), alta, mezza larga; e da che frazione dell'altezza è neve.
LONTANE = {
    'vetta_alta': ([(0, 44, 58, 26), (-22, 40, 42, 20), (24, 38, 38, 18)], 0.62),
    'vetta_larga': ([(-12, 42, 46, 24), (16, 44, 44, 22)], 0.65),
    'crinale_a': ([(0, 14, 30, 18)], None), 'crinale_b': ([(0, 14, 28, 18)], None),
}


def lontana(pezzo, x, y, z, gradi, scala):
    """Le facce delle montagne lontane: per ogni cima quattro triangoli (un quadrilatero con un punto ripetuto)."""
    if pezzo not in LONTANE:
        return []
    cime, neve = LONTANE[pezzo]
    fuori = []
    for lx, dietro, alto, mezzo in cime:
        cx, cz = gira(lx * scala, dietro * scala, gradi)
        cx, cz, alto, mezzo = x + cx, z + cz, alto * scala, mezzo * scala
        strati = [(0, 1, colore(pezzo))]
        if neve:
            strati = [(0, neve, colore(pezzo)), (neve, 1, (236, 240, 244))]
        for da, a, c in strati:
            for (ax, az), (bx, bz) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
                m0, m1 = mezzo * (1 - da), mezzo * (1 - a)
                pts = [(cx + ax * m0, y + alto * da, cz + az * m0), (cx + bx * m0, y + alto * da, cz + bz * m0),
                       (cx + bx * m1, y + alto * a, cz + bz * m1), (cx + ax * m1, y + alto * a, cz + az * m1)]
                if a == 1:
                    pts[3] = pts[2]
                fuori.append((pts, normale(pts), c))
    return fuori


def rampa(pezzo, x, y, z, gradi):
    """Il piano inclinato di una scala: quattro punti, in senso orario visto dall'alto."""
    p = PEZZI.get(pezzo)
    if not p or 'ramp' not in p:
        return None
    x0, y0, z0, x1, y1, z1 = p['ramp']
    punti = [(x0, y1, z0), (x1, y1, z0), (x1, y0, z1), (x0, y0, z1)]
    fuori = []
    for px, py, pz in punti:
        gx, gz = gira(px, pz, gradi)
        fuori.append((x + gx, y + py, z + gz))
    return fuori, colore(pezzo)


def raccogli(percorso):
    """Facce da disegnare: liste di punti 3D col colore."""
    dim, celle, copie, edifici = leggi(percorso)
    pieni = dict(celle)
    for nome, ex, ez, giro, quota in edifici:
        d2, c2, cp2, _ = leggi(os.path.join(GIOCO, 'livelli', 'edifici', nome + '.livello'))
        w, _, dz = d2
        for (x, s, z), pezzo in c2.items():
            # Il giro di un edificio a quarti attorno al suo angolo: la cella più a nord-ovest resta in (ex, ez).
            q = (giro // 90) % 4
            gx, gz = [(x, z), (z, w - 1 - x), (w - 1 - x, dz - 1 - z), (dz - 1 - z, x)][q]
            pieni[(ex + gx, s + quota, ez + gz)] = pezzo
        for pezzo, x, y, z, gradi, scala in cp2:
            q = (giro // 90) % 4
            gx, gz = [(x, z), (z, w - x), (w - x, dz - z), (dz - z, x)][q]
            copie.append((pezzo, ex + gx, y + quota, ez + gz, gradi + giro, scala))
    facce = []
    lati = [((1, 0, 0), lambda x, y, z: [(x + 1, y, z), (x + 1, y, z + 1), (x + 1, y + 1, z + 1), (x + 1, y + 1, z)]),
            ((-1, 0, 0), lambda x, y, z: [(x, y, z + 1), (x, y, z), (x, y + 1, z), (x, y + 1, z + 1)]),
            ((0, 1, 0), lambda x, y, z: [(x, y + 1, z), (x + 1, y + 1, z), (x + 1, y + 1, z + 1), (x, y + 1, z + 1)]),
            ((0, 0, 1), lambda x, y, z: [(x + 1, y, z + 1), (x, y, z + 1), (x, y + 1, z + 1), (x + 1, y + 1, z + 1)]),
            ((0, 0, -1), lambda x, y, z: [(x, y, z), (x + 1, y, z), (x + 1, y + 1, z), (x, y + 1, z)])]
    for (x, s, z), pezzo in pieni.items():
        c = colore(pezzo)
        if c is None:
            continue
        p = PEZZI.get(pezzo, {})
        alto = 3 if pezzo in ('bab_muro', 'bab_muro_fascia') else 1
        for (nx, ny, nz), punti in lati:
            vicino = pieni.get((x + nx, s + ny, z + nz))
            if vicino and colore(vicino) is not None and ny == 0 and alto == 1:
                continue
            if ny == 1 and vicino and colore(vicino) is not None:
                continue
            pts = punti(x, s - 1, z)
            if alto == 3:
                pts = [(px, s - 1 + (py - (s - 1)) * 3, pz) for px, py, pz in pts]
            facce.append((pts, (nx, ny, nz), c))
        del p
    for pezzo, x, y, z, gradi, scala in copie:
        facce.extend(lontana(pezzo, x, y, z, gradi, scala))
        r = rampa(pezzo, x, y, z, gradi)
        if r:
            pts, c = r
            facce.append((pts, normale(pts), c))
        for x0, y0, z0, x1, y1, z1, c in scatole(pezzo, x, y, z, gradi, scala):
            for (nx, ny, nz), _ in lati:
                facce.append((faccia_scatola(x0, y0, z0, x1, y1, z1, nx, ny, nz), (nx, ny, nz), c))
    return dim, facce


def faccia_scatola(x0, y0, z0, x1, y1, z1, nx, ny, nz):
    if nx == 1:
        return [(x1, y0, z0), (x1, y0, z1), (x1, y1, z1), (x1, y1, z0)]
    if nx == -1:
        return [(x0, y0, z1), (x0, y0, z0), (x0, y1, z0), (x0, y1, z1)]
    if ny == 1:
        return [(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)]
    if nz == 1:
        return [(x1, y0, z1), (x0, y0, z1), (x0, y1, z1), (x1, y1, z1)]
    return [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)]


def normale(pts):
    (ax, ay, az), (bx, by, bz), (cx, cy, cz) = pts[0], pts[1], pts[2]
    ux, uy, uz, vx, vy, vz = bx - ax, by - ay, bz - az, cx - ax, cy - ay, cz - az
    n = (uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx)
    m = math.sqrt(sum(v * v for v in n)) or 1
    n = tuple(v / m for v in n)
    return n if n[1] >= 0 else tuple(-v for v in n)


def disegna(facce, occhio, guardato, campo):
    ex, ey, ez = occhio
    fx, fy, fz = (guardato[0] - ex, guardato[1] - ey, guardato[2] - ez)
    m = math.sqrt(fx * fx + fy * fy + fz * fz)
    f = (fx / m, fy / m, fz / m)
    r = (-f[2], 0, f[0])
    m = math.sqrt(r[0] ** 2 + r[2] ** 2)
    r = (r[0] / m, 0, r[2] / m)
    u = (r[1] * f[2] - r[2] * f[1], r[2] * f[0] - r[0] * f[2], r[0] * f[1] - r[1] * f[0])
    fuoco = (ALTO / 2) / math.tan(math.radians(campo) / 2)
    sole = SOLE
    ms = math.sqrt(sum(v * v for v in sole))
    sole = tuple(v / ms for v in sole)
    zbuf = [float('inf')] * (LARGO * ALTO)
    img = bytearray()
    for yy in range(ALTO):
        t = yy / ALTO
        c = tuple(int(CIELO_ALTO[i] * (1 - t) + CIELO_BASSO[i] * t) for i in range(3))
        img += bytes(c) * LARGO
    vicino = 0.2

    def proietta(p):
        dx, dy, dz = p[0] - ex, p[1] - ey, p[2] - ez
        return (dx * r[0] + dy * r[1] + dz * r[2], dx * u[0] + dy * u[1] + dz * u[2], dx * f[0] + dy * f[1] + dz * f[2])

    for pts, n, c in facce:
        # Le facce che guardano via dall'occhio non si vedono.
        cx = sum(p[0] for p in pts) / 4 - ex
        cy = sum(p[1] for p in pts) / 4 - ey
        cz = sum(p[2] for p in pts) / 4 - ez
        if n[0] * cx + n[1] * cy + n[2] * cz > 0 and len(set(pts)) == 4:
            continue
        cam = [proietta(p) for p in pts]
        if all(p[2] < vicino for p in cam):
            continue
        cam = taglia(cam, vicino)
        if len(cam) < 3:
            continue
        luce = 0.5 + 0.5 * max(0.0, n[0] * sole[0] + n[1] * sole[1] + n[2] * sole[2])
        dist = math.sqrt(cx * cx + cy * cy + cz * cz)
        nebbia = min(0.6, max(0.0, (dist - 60) / 260))
        col = tuple(int(min(255, c[i] * luce) * (1 - nebbia) + NEBBIA[i] * nebbia) for i in range(3))
        scr = [(LARGO / 2 + p[0] / p[2] * fuoco, ALTO / 2 - p[1] / p[2] * fuoco, p[2]) for p in cam]
        for i in range(1, len(scr) - 1):
            triangolo(scr[0], scr[i], scr[i + 1], col, zbuf, img)
    return img


def taglia(poligono, vicino):
    fuori = []
    for i, a in enumerate(poligono):
        b = poligono[(i + 1) % len(poligono)]
        if a[2] >= vicino:
            fuori.append(a)
        if (a[2] >= vicino) != (b[2] >= vicino):
            t = (vicino - a[2]) / (b[2] - a[2])
            fuori.append(tuple(a[k] + (b[k] - a[k]) * t for k in range(3)))
    return fuori


def triangolo(a, b, c, col, zbuf, img):
    minx = max(0, int(min(a[0], b[0], c[0])))
    maxx = min(LARGO - 1, int(max(a[0], b[0], c[0])) + 1)
    miny = max(0, int(min(a[1], b[1], c[1])))
    maxy = min(ALTO - 1, int(max(a[1], b[1], c[1])) + 1)
    if minx > maxx or miny > maxy:
        return
    area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    if abs(area) < 1e-9:
        return
    ia, ib, ic = 1 / a[2], 1 / b[2], 1 / c[2]
    pix = bytes(col)
    for y in range(miny, maxy + 1):
        py = y + 0.5
        riga = y * LARGO
        for x in range(minx, maxx + 1):
            px = x + 0.5
            w0 = ((b[0] - px) * (c[1] - py) - (b[1] - py) * (c[0] - px)) / area
            w1 = ((c[0] - px) * (a[1] - py) - (c[1] - py) * (a[0] - px)) / area
            w2 = 1 - w0 - w1
            if w0 < -1e-6 or w1 < -1e-6 or w2 < -1e-6:
                continue
            z = 1 / (w0 * ia + w1 * ib + w2 * ic)
            k = riga + x
            if z < zbuf[k]:
                zbuf[k] = z
                img[k * 3:k * 3 + 3] = pix


def png(img, percorso):
    righe = b''.join(b'\x00' + bytes(img[y * LARGO * 3:(y + 1) * LARGO * 3]) for y in range(ALTO))

    def pezzo(tipo, dati):
        return struct.pack('>I', len(dati)) + tipo + dati + struct.pack('>I', zlib.crc32(tipo + dati) & 0xffffffff)
    with open(percorso, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + pezzo(b'IHDR', struct.pack('>IIBBBBB', LARGO, ALTO, 8, 2, 0, 0, 0))
                + pezzo(b'IDAT', zlib.compress(righe, 9)) + pezzo(b'IEND', b''))


def main(argv):
    percorso, cartella = argv[:2]
    nomi = argv[2:] or list(VEDUTE)
    _, facce = raccogli(percorso)
    os.makedirs(cartella, exist_ok=True)
    for nome in nomi:
        occhio, guardato, campo = VEDUTE[nome]
        png(disegna(facce, occhio, guardato, campo), os.path.join(cartella, nome + '.png'))
        print(os.path.relpath(os.path.join(cartella, nome + '.png'), RADICE).replace(os.sep, '/'))


if __name__ == '__main__':
    main(sys.argv[1:])
