"""Il controllo dei cunicoli delle stanze del dungeon (SNZ-242): in piedi non si passa, accovacciati sì.

Le misure del personaggio vengono dai dati: l'altezza in piedi e da accovacciati da gioco/dati/parametri_provvisori.json (`player.standHeight`,
`player.crouchHeight`), il raggio della capsula che urta da gioco/scenes/gameplay/player.tscn. Ciò che ferma il corpo sono le scatole dei
pezzi (gioco/dati/pezzi.json) che fermano chi cammina o la camera: il personaggio urta tutte e due (collision_mask).

Per ogni stanza di gioco/livelli/stanze (varianti comprese) che nelle note dichiara un cunicolo («Cunicolo (SNZ-242): le celle …»):
  1. sopra ogni cella del cunicolo la prima scatola sta fra l'altezza da accovacciati e quella in piedi;
  2. il vano è largo almeno quanto la capsula (due raggi e 10 cm), sotto l'altezza da accovacciati, per tutta la sua profondità;
  3. dall'inizio della stanza, a celle, chi è in piedi non entra nel cunicolo e chi è accovacciato sì, e ne esce dall'altra parte;
  4. ogni cella con un soffitto così basso è dichiarata (nessun cunicolo per sbaglio); i pezzi cunicolo_dritto e cunicolo_curva (SNZ-249) sono già
     un cunicolo: le loro celle non vanno dichiarate, e che si passino accovacciati lo cammina LevelCheck (core, LevelCrouchTests).
Scrive anche quanti metri fa risparmiare il cunicolo a chi lo passa accovacciato. In Roccia viva vuole almeno 4 stanze col cunicolo.

    python prova/controlla_cunicoli.py

Esce con 1 se un cunicolo non va.
"""
import glob
import json
import math
import os
import re
import sys
from collections import deque

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GIOCO = os.path.join(RADICE, 'gioco')
GIOCATORE = json.load(open(os.path.join(GIOCO, 'dati', 'parametri_provvisori.json'), encoding='utf-8'))['player']
IN_PIEDI, ACCOVACCIATO = GIOCATORE['standHeight'], GIOCATORE['crouchHeight']
_scena = open(os.path.join(GIOCO, 'scenes', 'gameplay', 'player.tscn'), encoding='utf-8').read()
RAGGIO = float(re.search(r'\[sub_resource type="CapsuleShape3D" id="CapsuleShape3D_player"\][^\[]*?radius = ([0-9.]+)', _scena).group(1))
PEZZI = {p['id']: p for p in json.load(open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8'))['entries']}
TOLLERANZA = 0.01
INTORNO = ((0, -1), (-1, 0), (0, 1), (1, 0))
STANZE_MINIME = 4
PEZZI_CUNICOLO = ('cunicolo_dritto', 'cunicolo_curva')     # blocchi di 4 × 4 m, col canale già basso


def scatole(pezzo, x, y, z, gradi, scala=1.0):
    """Le scatole che fermano il corpo, nel luogo: girate al quarto più vicino, come fa il gioco."""
    p = PEZZI[pezzo]
    if not p.get('blocksWalk', True) and not p.get('blocksCamera', True):
        return []
    fuori = []
    for x0, y0, z0, x1, y1, z1 in p.get('boxes', [[-0.5, 0, -0.5, 0.5, 1, 0.5]]):
        punti = [(x0 * scala, z0 * scala), (x1 * scala, z1 * scala)]
        for _ in range(round(gradi / 90) % 4):
            punti = [(b, -a) for a, b in punti]
        xs, zs = [a for a, _ in punti], [b for _, b in punti]
        fuori.append((x + min(xs), y + y0 * scala, z + min(zs), x + max(xs), y + y1 * scala, z + max(zs)))
    return fuori


def leggi(percorso):
    legenda, celle, box, note, marcatori, parte, strato = {}, set(), [], [], [], None, None
    blocchi = set()
    righe_strato = 0
    for riga in open(percorso, encoding='utf-8'):
        riga = riga.rstrip('\n')
        if riga.startswith('//'):
            note.append(riga[2:].strip())
            continue
        riga = riga.split('//')[0].rstrip()
        if not riga:
            continue
        parole = riga.split()
        if parole[0] in ('legenda', 'copie', 'marcatori', 'semina', 'edifici', 'giri'):
            parte = parole[0]
        elif parole[0] == 'strato':
            parte, strato, righe_strato = 'strato', int(parole[1]), 0
        elif parte == 'legenda':
            legenda[parole[0]] = (parole[1], int(parole[2]) if len(parole) > 2 else 0)
        elif parte == 'strato':
            for i, c in enumerate(riga):
                if c != '.':
                    pezzo, giro = legenda[c]
                    if strato == 0:
                        celle.add((i, righe_strato))
                    box += scatole(pezzo, i + 0.5, strato - 1, righe_strato + 0.5, giro)
                    if pezzo in PEZZI_CUNICOLO:
                        blocchi |= impronta(i + 0.5, righe_strato + 0.5)
            righe_strato += 1
        elif parte == 'copie':
            scala = float(parole[parole.index('scala') + 1]) if 'scala' in parole else 1.0
            box += scatole(parole[0], *map(float, parole[1:5]), scala=scala)
            if parole[0] in PEZZI_CUNICOLO:
                blocchi |= impronta(float(parole[1]), float(parole[3]))
        elif parte == 'marcatori':
            marcatori.append(parole)
    return celle, box, note, marcatori, blocchi


def impronta(x, z):
    """Le celle del blocco di 4 × 4 m di un pezzo cunicolo, col centro in x z."""
    return {(i, k) for i in range(math.floor(x - 2 + 1e-6), math.floor(x + 2 - 1e-6) + 1) for k in range(math.floor(z - 2 + 1e-6), math.floor(z + 2 - 1e-6) + 1)}


def dichiarate(note):
    fuori = []
    for n in note:
        trovato = re.match(r'Cunicolo \(SNZ-242\): le celle ([0-9 ,]+) \(x z', n)
        if trovato:
            fuori.append([tuple(map(int, c.split())) for c in trovato.group(1).split(',')])
    return fuori


def soffitto(box, i, k):
    """Quanto spazio c'è sopra il pavimento, nel mezzo della cella: il fondo della prima scatola sopra y = 0."""
    x, z = i + 0.5, k + 0.5
    return min([b[1] for b in box if b[0] < x < b[3] and b[2] < z < b[5] and b[4] > TOLLERANZA], default=float('inf'))


def raggiunte(celle, box, da, alto):
    """Le celle in cui si arriva da `da`, a lato a lato, con un corpo alto `alto`: con la distanza in celle."""
    libera = {c: soffitto(box, *c) >= alto - TOLLERANZA for c in celle}
    dist, coda = {da: 0}, deque([da])
    while coda:
        i, k = coda.popleft()
        for a, b in INTORNO:
            n = (i + a, k + b)
            if n in celle and libera[n] and n not in dist:
                dist[n] = dist[i, k] + 1
                coda.append(n)
    return dist


def larghezza(box, vano):
    """La larghezza libera del vano sotto l'altezza da accovacciati, per tutta la profondità: a passi di 5 cm."""
    xs, zs = [i for i, _ in vano], [k for _, k in vano]
    lungo_x = len(set(xs)) > 1                  # il vano si allunga in x: si passa in z
    a0, a1 = (min(xs), max(xs) + 1) if lungo_x else (min(zs), max(zs) + 1)
    p0, p1 = (min(zs), max(zs) + 1) if lungo_x else (min(xs), max(xs) + 1)
    meglio = corsa = 0
    for n in range(int((a1 - a0 + 2) * 20)):
        u = a0 - 1 + n / 20 + 0.025
        piena = any(((b[0] < u < b[3]) if lungo_x else (b[2] < u < b[5])) and ((b[2] < p1 and b[5] > p0) if lungo_x else (b[0] < p1 and b[3] > p0))
                    and b[1] < ACCOVACCIATO and b[4] > TOLLERANZA for b in box)
        corsa = 0 if piena else corsa + 1
        meglio = max(meglio, corsa)
    return meglio / 20


def controlla(percorso):
    celle, box, note, marcatori, blocchi = leggi(percorso)
    cunicoli = dichiarate(note)
    problemi, righe = [], []
    vano_tutto = {c for v in cunicoli for c in v}
    bassi = {c for c in celle if ACCOVACCIATO <= soffitto(box, *c) < IN_PIEDI and c not in blocchi}
    if bassi - vano_tutto:
        problemi.append(f'celle basse non dichiarate: {sorted(bassi - vano_tutto)[:6]}')
    inizio = next(tuple(map(int, (m[1], m[3]))) for m in marcatori if m[0] == 'inizio')
    in_piedi = raggiunte(celle, box, inizio, IN_PIEDI)
    giu = raggiunte(celle, box, inizio, ACCOVACCIATO)
    for vano in cunicoli:
        for c in vano:
            h = soffitto(box, *c)
            if not ACCOVACCIATO + TOLLERANZA < h < IN_PIEDI:
                problemi.append(f'cella {c}: soffitto a {h:.3f} m, atteso fra {ACCOVACCIATO} e {IN_PIEDI}')
            if c in in_piedi:
                problemi.append(f'cella {c}: ci si arriva in piedi')
            if c not in giu:
                problemi.append(f'cella {c}: accovacciati non ci si arriva')
        largo = larghezza(box, vano)
        if largo < 2 * RAGGIO + 0.1:
            problemi.append(f'vano {vano}: largo {largo:.2f} m, la capsula vuole {2 * RAGGIO + 0.1:.2f}')
        # Le due bocche: le celle accanto al vano, di là e di qua, lungo la direzione in cui si passa.
        xs = {i for i, _ in vano}
        passo = (0, 1) if len(xs) > 1 else (1, 0)
        c = vano[0]
        bocche = [(c[0] - passo[0], c[1] - passo[1]), (c[0] + passo[0], c[1] + passo[1])]
        if not all(b in giu for b in bocche):
            problemi.append(f'vano {vano}: accovacciati non si esce da tutte e due le parti')
            continue
        attorno = raggiunte(celle, box, bocche[0], IN_PIEDI).get(bocche[1])
        righe.append(f'cunicolo {vano}: soffitto {soffitto(box, *c):.3f} m, largo {largo:.2f} m, '
                     + (f'in piedi {attorno} m attorno, accovacciati 2 m' if attorno else 'in piedi di là non si arriva'))
    return cunicoli, problemi, righe


def main():
    print(f'il personaggio: in piedi {IN_PIEDI} m, accovacciato {ACCOVACCIATO} m, raggio {RAGGIO} m')
    stanze = sorted(glob.glob(os.path.join(GIOCO, 'livelli', 'stanze', '**', '*.livello'), recursive=True))
    male, con_cunicolo = 0, {}
    for percorso in stanze:
        cunicoli, problemi, righe = controlla(percorso)
        nome = os.path.relpath(percorso, RADICE).replace(os.sep, '/')
        gruppo = nome.split('/')[3]
        if cunicoli:
            con_cunicolo.setdefault(gruppo, set()).add(os.path.basename(percorso).split('_v')[0].replace('.livello', ''))
        if problemi:
            male += 1
            print(f'NO {nome}: ' + '; '.join(problemi))
        elif cunicoli:
            print(f'ok {nome}: ' + '; '.join(righe))
    stanze_rv = len(con_cunicolo.get('roccia_viva', ()))
    if stanze_rv < STANZE_MINIME:
        male += 1
        print(f'NO roccia_viva: {stanze_rv} stanze col cunicolo, ne servono almeno {STANZE_MINIME}')
    print(f'{len(stanze)} stanze, {sum(len(v) for v in con_cunicolo.values())} col cunicolo, {male} problemi')
    return 1 if male else 0


if __name__ == '__main__':
    sys.exit(main())
