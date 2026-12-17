"""La pianta di una stanza del dungeon vista dall'alto, in PNG, per la persona (SNZ-242): dal .livello, coi pezzi di gioco/dati/pezzi.json.

Il pavimento chiaro, la roccia scura (le scatole delle pareti, girate come nel .livello), ciò che ferma chi cammina in marrone, il
cunicolo (la scatola di `limite` sopra il vano) a righe arancio; gli arredi che non fermano come segni piccoli, i marcatori come
simboli: nemico rosso, bottino giallo, distruttibile marrone, inizio verde, uscita blu, luce una stella, portale viola.

    python prova/pianta_stanze.py <cartella di uscita> <file.livello> [...]
"""
import json
import math
import os
import sys

from PIL import Image, ImageDraw

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GIOCO = os.path.join(RADICE, 'gioco')
PX = 14                     # pixel per metro
MARGINE = 20
LEGENDA = 230

PEZZI = {p['id']: p for p in json.load(open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8'))['entries']}
ROCCIA = ('grotta_parete', 'grotta_angolo', 'grotta_arco', 'grotta_cunicolo', 'grotta_discesa')
SEGNI = [  # (inizio del nome, colore, forma)
    ('funghi', (90, 220, 210), 'punto'), ('radici', (70, 110, 50), 'croce'), ('muschio', (110, 170, 80), 'punto'),
    ('pozza', (70, 120, 200), 'tondo'), ('grotta_sassi', (150, 150, 150), 'punto'), ('stalattiti', (200, 200, 220), 'croce'),
    ('ragnatela', (245, 245, 245), 'tela'), ('nido', (160, 80, 190), 'nido'), ('torcia', (255, 150, 40), 'tondo'),
    ('grotta_puntello', (200, 120, 40), 'croce'), ('baule', (230, 190, 40), 'quadro'), ('frana', (120, 90, 60), 'quadro'),
]


def leggi(percorso):
    testa, legenda, strati, copie, marcatori, note = {}, {}, {}, [], [], []
    parte, strato = None, None
    for riga in open(percorso, encoding='utf-8'):
        riga = riga.rstrip('\n')
        if riga.startswith('//'):
            note.append(riga[2:].strip())
            continue
        riga = riga.split('//')[0].rstrip()
        if not riga:
            continue
        parole = riga.split()
        if parole[0] in ('nome', 'tipo', 'ambiente', 'dimensioni', 'seme'):
            testa[parole[0]] = parole[1:]
        elif parole[0] in ('legenda', 'copie', 'marcatori', 'semina', 'edifici', 'giri'):
            parte = parole[0]
        elif parole[0] == 'strato':
            parte, strato = 'strato', int(parole[1])
            strati[strato] = []
        elif parte == 'legenda':
            legenda[parole[0]] = (parole[1], int(parole[2]) if len(parole) > 2 else 0)
        elif parte == 'strato':
            strati[strato].append(riga)
        elif parte == 'copie':
            copie.append((parole[0], *map(float, parole[1:5])))
        elif parte == 'marcatori':
            marcatori.append(parole)
    return testa, legenda, strati, copie, marcatori, note


def girata(box, gradi, x, z):
    q = round(gradi / 90) % 4
    x0, _, z0, x1, _, z1 = box
    punti = [(x0, z0), (x1, z1)]
    for _ in range(q):
        punti = [(b, -a) for a, b in punti]
    xs, zs = [a for a, _ in punti], [b for _, b in punti]
    return x + min(xs), z + min(zs), x + max(xs), z + max(zs)


def disegna(percorso, uscita):
    testa, legenda, strati, copie, marcatori, note = leggi(percorso)
    larga, _, lunga = map(int, testa['dimensioni'])
    w, h = larga * PX + 2 * MARGINE, lunga * PX + 2 * MARGINE + LEGENDA
    img = Image.new('RGB', (w, h), (24, 22, 26))
    d = ImageDraw.Draw(img)
    m = lambda x, z: (MARGINE + x * PX, MARGINE + z * PX)
    for k, riga in enumerate(strati.get(0, [])):
        for i, c in enumerate(riga):
            if c != '.':
                d.rectangle([m(i, k), m(i + 1, k + 1)], fill=(196, 182, 156))
    for i in range(larga + 1):
        d.line([m(i, 0), m(i, lunga)], fill=(60, 58, 62) if i % 4 else (80, 78, 84))
    for k in range(lunga + 1):
        d.line([m(0, k), m(larga, k)], fill=(60, 58, 62) if k % 4 else (80, 78, 84))
    # Prima la roccia, poi ciò che ferma, poi il cunicolo, poi i segni.
    for pezzo, x, y, z, g in copie:
        p = PEZZI.get(pezzo, {})
        if pezzo.startswith(ROCCIA):
            for box in p.get('boxes', [[-0.5, 0, -0.5, 0.5, 1, 0.5]]):
                if box[1] < 3 or pezzo.startswith('grotta_discesa'):
                    a, b, c, e = girata(box, g, x, z)
                    d.rectangle([m(a, b), m(c, e)], fill=(70, 66, 72))
    for pezzo, x, y, z, g in copie:
        p = PEZZI.get(pezzo, {})
        if pezzo.startswith(ROCCIA) or pezzo == 'limite' or pezzo.startswith('grotta_soffitto') or y > 1.5:
            continue
        if p.get('blocksWalk', True) and 'boxes' in p:
            for box in p['boxes']:
                a, b, c, e = girata(box, g, x, z)
                d.rectangle([m(a, b), m(c, e)], fill=(130, 92, 60), outline=(90, 62, 40))
    for pezzo, x, y, z, g in copie:
        if pezzo == 'limite':
            a, b = m(x - 0.5, z - 0.5)
            d.rectangle([a, b, a + PX, b + PX], fill=(196, 182, 156))
            for t in range(0, 2 * PX, 4):
                d.line([(a + max(0, t - PX), b + min(t, PX)), (a + min(t, PX), b + max(0, t - PX))], fill=(235, 130, 30), width=2)
    for pezzo, x, y, z, g in copie:
        for inizio, colore, forma in SEGNI:
            if pezzo.startswith(inizio):
                cx, cz = m(x, z)
                r = PX * (0.9 if forma == 'nido' else 0.3)
                if forma == 'punto':
                    d.ellipse([cx - 2, cz - 2, cx + 2, cz + 2], fill=colore)
                elif forma == 'tondo':
                    d.ellipse([cx - r, cz - r, cx + r, cz + r], fill=colore)
                elif forma == 'croce':
                    d.line([cx - r, cz - r, cx + r, cz + r], fill=colore, width=2)
                    d.line([cx - r, cz + r, cx + r, cz - r], fill=colore, width=2)
                elif forma == 'quadro':
                    d.rectangle([cx - r, cz - r, cx + r, cz + r], fill=colore)
                elif forma == 'nido':
                    d.ellipse([cx - r, cz - r, cx + r, cz + r], outline=colore, width=3)
                    d.ellipse([cx - r / 2, cz - r / 2, cx + r / 2, cz + r / 2], fill=colore)
                elif forma == 'tela':
                    for a in range(0, 360, 45):
                        d.line([cx, cz, cx + r * 1.6 * math.cos(math.radians(a)), cz + r * 1.6 * math.sin(math.radians(a))], fill=colore)
                break
    for parole in marcatori:
        voce = parole[0]
        if voce == 'uscita':
            i, _, k = map(int, parole[2:5])
            d.rectangle([m(i, k), m(i + 2 if parole[1] in ('nord', 'sud') else i + 1, k + 2 if parole[1] in ('est', 'ovest') else k + 1)], fill=(60, 110, 230))
            continue
        i, _, k = map(int, parole[1:4])
        cx, cz = m(i + 0.5, k + 0.5)
        r = PX * 0.42
        if voce == 'nemico':
            d.ellipse([cx - r, cz - r, cx + r, cz + r], fill=(220, 50, 50), outline=(255, 255, 255))
        elif voce == 'bottino':
            d.polygon([(cx, cz - r), (cx + r, cz), (cx, cz + r), (cx - r, cz)], fill=(250, 220, 40), outline=(60, 40, 0))
        elif voce == 'distruttibile':
            d.rectangle([cx - r * 0.8, cz - r * 0.8, cx + r * 0.8, cz + r * 0.8], fill=(160, 110, 60), outline=(255, 255, 255))
        elif voce == 'inizio':
            d.polygon([(cx, cz - r), (cx + r, cz + r), (cx - r, cz + r)], fill=(60, 200, 80))
        elif voce == 'portale':
            d.ellipse([cx - r, cz - r, cx + r, cz + r], fill=(150, 60, 200))
        elif voce == 'luce':
            d.text((cx - 3, cz - 6), '*', fill=(255, 240, 160))
    # La legenda.
    y = lunga * PX + 2 * MARGINE
    d.text((MARGINE, y), f'{testa["nome"][0]} - {" ".join(testa["tipo"])} - {larga} x {lunga} m', fill=(240, 240, 240))
    righe = [n for n in note if n.startswith('SNZ-242') or n.startswith('Cunicolo')][:3]
    for n, riga in enumerate(righe):
        d.text((MARGINE, y + 16 + 14 * n), riga[:int((w - 2 * MARGINE) / 6)], fill=(200, 200, 200))
    voci = [((220, 50, 50), 'nemico'), ((250, 220, 40), 'bottino'), ((160, 110, 60), 'distruttibile'), ((60, 200, 80), 'inizio'),
            ((60, 110, 230), 'uscita'), ((235, 130, 30), 'cunicolo (accovacciati)'), ((130, 92, 60), 'massi, rocce, frana'),
            ((160, 80, 190), 'nido'), ((245, 245, 245), 'ragnatela'), ((90, 220, 210), 'funghi'), ((70, 110, 50), 'radici'),
            ((110, 170, 80), 'muschio'), ((70, 120, 200), 'pozza'), ((255, 150, 40), 'torcia'), ((230, 190, 40), 'baule')]
    colonne = max(1, (w - 2 * MARGINE) // 150)
    for n, (colore, testo) in enumerate(voci):
        cx, cy = MARGINE + (n % colonne) * 150, y + 64 + (n // colonne) * 16
        d.rectangle([cx, cy + 2, cx + 10, cy + 12], fill=colore)
        d.text((cx + 14, cy), testo, fill=(220, 220, 220))
    nome = os.path.splitext(os.path.basename(percorso))[0]
    img.save(os.path.join(uscita, nome + '.png'), optimize=True)
    return nome


if __name__ == '__main__':
    os.makedirs(sys.argv[1], exist_ok=True)
    for f in sys.argv[2:]:
        print(disegna(f, sys.argv[1]))
