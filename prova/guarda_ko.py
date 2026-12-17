"""Disegna la posa a terra del KO (SNZ-211) in PNG, senza Blockbench né motore: i pezzi del corpo e della classe, dalle pose di genera_ko.

    python prova/guarda_ko.py CARTELLA          ko_idle e due istanti di ko_crawl, visti di lato, dall'alto e di tre quarti, per il guerriero e l'arciere

Il suolo è la riga in basso: ogni posa è già posata a terra (a_terra). Solo libreria standard (il PNG lo scrive zlib).
"""
from __future__ import annotations

import math
import struct
import sys
import zlib
from pathlib import Path

from genera_ko import ADDOSSO, GRUPPI, PADRI, mondo, tutte, vertici

COLORI = {'pelvis': (150, 110, 80), 'torso': (170, 130, 90), 'head': (230, 200, 170), 'thigh': (60, 90, 170), 'shin': (50, 160, 90),
          'foot': (200, 60, 60), 'upper_arm': (230, 170, 40), 'forearm': (200, 120, 30), 'hand': (240, 220, 120)}
VISTE = {'lato': (2, 1), 'alto': (0, 2), 'dietro': (0, 1)}      # gli assi (orizzontale, verticale) dello schermo; per `alto` la z va in giù sullo schermo


def colore(osso, chiaro):
    base = next((c for k, c in COLORI.items() if osso.startswith(k)), (128, 128, 128))
    return tuple(min(255, int(v * chiaro)) for v in base)


def facce(otto):
    # gli otto spigoli di `spigoli`: indici per le sei facce di un parallelepipedo (anche girato), ordinati per bit x,y,z
    return [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)]


def disegna(posa, cubi, vista, lato=360, scala=7.5):
    a, b = VISTE[vista]
    px = [[(235, 235, 235)] * lato for _ in range(lato)]
    cx = lato / 2
    suolo = lato - 40
    for x in range(lato):
        px[suolo][x] = (80, 80, 80)
    fl = []
    for osso, nome, otto in vertici(posa, cubi):
        for f in facce(otto):
            pts = [otto[i] for i in f]
            prof = sum(p[{'lato': 0, 'alto': 1, 'dietro': 2}[vista]] for p in pts) / 4
            n = len(pts)
            fl.append((prof if vista != 'dietro' else -prof, osso, pts))
    fl.sort(key=lambda t: t[0])
    for k, (prof, osso, pts) in enumerate(fl):
        chiaro = 0.75 + 0.25 * ((hash(str(round(prof, 1))) % 7) / 6)
        poli = [(cx + p[a] * scala, suolo - p[b] * scala if vista != 'alto' else lato / 2 + p[b] * scala) for p in pts]
        riempi(px, poli, colore(osso, chiaro))
    return px


def riempi(px, poli, c):
    ys = [p[1] for p in poli]
    for y in range(max(0, int(min(ys))), min(len(px), int(max(ys)) + 1)):
        xs = []
        for i in range(len(poli)):
            (x1, y1), (x2, y2) = poli[i], poli[(i + 1) % len(poli)]
            if (y1 <= y + 0.5 < y2) or (y2 <= y + 0.5 < y1):
                xs.append(x1 + (y + 0.5 - y1) * (x2 - x1) / (y2 - y1))
        xs.sort()
        for j in range(0, len(xs) - 1, 2):
            for x in range(max(0, int(xs[j])), min(len(px[0]), int(xs[j + 1]) + 1)):
                px[y][x] = c


def scrivi(percorso, px):
    h, w = len(px), len(px[0])
    righe = b''.join(b'\x00' + bytes(v for p in r for v in p) for r in px)
    def pezzo(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    Path(percorso).write_bytes(b'\x89PNG\r\n\x1a\n' + pezzo(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0)) + pezzo(b'IDAT', zlib.compress(righe, 9)) + pezzo(b'IEND', b''))


def affianca(immagini):
    return [sum((im[y] for im in immagini), []) for y in range(len(immagini[0]))]


def main():
    fuori = Path(sys.argv[1])
    fuori.mkdir(parents=True, exist_ok=True)
    pose = tutte()
    scelte = {'idle': pose['ko_idle'][0][0], 'strisciaA': pose['ko_crawl'][0][0], 'strisciaB': pose['ko_crawl'][0][12], 'strisciaC': pose['ko_crawl'][0][24],
              'strisciaD': pose['ko_crawl'][0][36]}
    for classe in ('guerriero', 'arciere'):
        cubi = GRUPPI['corpo'] + GRUPPI[f'{classe}: pezzi addosso']
        for nome, p in scelte.items():
            scrivi(fuori / f'ko_{nome}_{classe}.png', affianca([disegna(p, cubi, v) for v in ('lato', 'alto', 'dietro')]))


if __name__ == '__main__':
    main()
