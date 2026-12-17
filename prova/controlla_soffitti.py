"""Il controllo delle fessure nel soffitto delle stanze scavate nella roccia (SNZ-38).

Dal pavimento di una stanza, coi cubi dei modelli della roccia (pareti, angoli, archi, lastre del soffitto e celle di pavimento,
letti dai loro .bbmodel e girati come nel .livello), lancia raggi verso l'alto, a più altezze e in più direzioni: un raggio che
arriva sopra la roccia del soffitto senza toccare niente è passato da una fessura, e da lì chi gioca vede il nero di fuori.
Un raggio che esce dalla pianta (dal vano di un'uscita) non conta. Gli arredi non contano: non sono roccia.

    python prova/controlla_soffitti.py [file.livello …]     (senza: le stanze di gioco/livelli/stanze, varianti comprese, e le gallerie di prova)

Esce con 1 se una stanza ha una fessura, e la scrive coi metri dall'angolo del luogo in cui il raggio è passato.
"""
import glob
import json
import math
import os
import sys
from concurrent.futures import ProcessPoolExecutor

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GIOCO = os.path.join(RADICE, 'gioco')
ROCCIA = {'grotta_parete_a', 'grotta_parete_b', 'grotta_parete_media', 'grotta_parete_corta', 'grotta_parete_cera', 'grotta_parete_nicchie',
          'grotta_angolo_dentro', 'grotta_angolo_fuori', 'grotta_arco', 'grotta_soffitto', 'grotta_pavimento', 'grotta_discesa',
          *(f'grotta_parete_{s}_{v}' for s in ('alta', 'arena') for v in ('a', 'b', 'media', 'corta')),
          *(f'grotta_{p}_{s}' for p in ('angolo_dentro', 'angolo_fuori', 'arco') for s in ('alto', 'arena')),
          'grotta_parete_cera_alta', 'grotta_parete_nicchie_alta', 'grotta_cunicolo_alto',     # il cunicolo di SNZ-242, se c'è
          'cunicolo_dritto', 'cunicolo_curva'}                # i blocchi di cunicolo (SNZ-249): il loro soffitto a 1,625 m è la roccia, non una fessura
ALTEZZE = (1.6, 3.5)                       # da dove si guarda: gli occhi, e una camera alta
SALITE = (15, 25, 40, 60, 90)              # gradi sopra l'orizzonte
GIRI = 24                                  # direzioni attorno


def modelli():
    pezzi = json.load(open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8'))['entries']
    cubi = {}
    for p in pezzi:
        if p['id'] in ROCCIA:
            nome = p.get('model') or p.get('visual')
            d = json.load(open(os.path.join(GIOCO, 'asset', 'modelli', nome + '.bbmodel'), encoding='utf-8'))
            cubi[p['id']] = [(tuple(v / 16 for v in e['from']), tuple(v / 16 for v in e['to'])) for e in d['elements'] if e.get('type', 'cube') == 'cube']
    return cubi


def leggi(percorso):
    """Le copie e le celle di roccia: (pezzo, x, y, z, gradi, scala)."""
    righe = [r.split('//')[0].rstrip() for r in open(percorso, encoding='utf-8')]
    legenda, posti, dim, sezione, strato, riga_strato = {}, [], None, None, None, 0
    for r in righe:
        parole = r.split()
        if not parole:
            continue
        if parole[0] == 'dimensioni':
            dim = tuple(int(v) for v in parole[1:4])
        elif parole[0] in ('legenda', 'copie', 'marcatori', 'semina', 'edifici', 'giri'):
            sezione = parole[0]
        elif parole[0] == 'strato':
            sezione, strato, riga_strato = 'strato', int(parole[1]), 0
        elif sezione == 'legenda':
            legenda[parole[0]] = (parole[1], int(parole[2]) if len(parole) > 2 else 0)
        elif sezione == 'strato':
            for i, c in enumerate(parole[0]):
                if c != '.' and legenda[c][0] in ROCCIA:
                    posti.append((legenda[c][0], i + 0.5, strato - 1, riga_strato + 0.5, legenda[c][1], 1.0))
            riga_strato += 1
        elif sezione == 'copie' and parole[0] in ROCCIA:
            scala = float(parole[parole.index('scala') + 1]) if 'scala' in parole else 1.0
            posti.append((parole[0], float(parole[1]), float(parole[2]), float(parole[3]), float(parole[4]), scala))
    return dim, posti


def scatole(posti, cubi):
    """I cubi nel mondo, girati a quarti come fa il gioco (la scatola di un pezzo di traverso va al quarto più vicino)."""
    fuori = []
    for pezzo, x, y, z, gradi, scala in posti:
        q = round(gradi / 90) % 4
        for (a, b) in cubi[pezzo]:
            angoli = []
            for cx in (a[0], b[0]):
                for cz in (a[2], b[2]):
                    # Godot, attorno a Y: x' = x cos + z sen, z' = −x sen + z cos
                    rx, rz = [(cx, cz), (cz, -cx), (-cx, -cz), (-cz, cx)][q]
                    angoli.append((rx, rz))
            xs, zs = [p[0] for p in angoli], [p[1] for p in angoli]
            fuori.append((x + min(xs) * scala, y + a[1] * scala, z + min(zs) * scala, x + max(xs) * scala, y + b[1] * scala, z + max(zs) * scala))
    return fuori


def colpisce(o, d, s, tmax):
    t0, t1 = 0.0, tmax
    for i in range(3):
        if abs(d[i]) < 1e-12:
            if o[i] < s[i] or o[i] > s[i + 3]:
                return None
            continue
        a, b = (s[i] - o[i]) / d[i], (s[i + 3] - o[i]) / d[i]
        if a > b:
            a, b = b, a
        t0, t1 = max(t0, a), min(t1, b)
        if t0 > t1:
            return None
    return t0


def controlla(percorso):
    cubi = modelli()
    dim, posti = leggi(percorso)
    tutte = scatole(posti, cubi)
    # La cima della roccia: la più alta delle lastre del soffitto.
    k = 0
    cima = 0.0
    for pezzo, *_ in posti:
        n = len(cubi[pezzo])
        if pezzo == 'grotta_soffitto':
            cima = max(cima, max(s[4] for s in tutte[k:k + n]))
        k += n
    colonne = {}
    for s in tutte:
        for i in range(math.floor(s[0]), math.floor(s[3] - 1e-9) + 1):
            for j in range(math.floor(s[2]), math.floor(s[5] - 1e-9) + 1):
                colonne.setdefault((i, j), []).append(s)
    pavimento = sorted({(math.floor(x), math.floor(z)) for pezzo, x, y, z, *_ in posti if pezzo == 'grotta_pavimento' and y == -1})
    fessure = []
    for (ci, cj) in pavimento:
        for h in ALTEZZE:
            o = (ci + 0.5, h, cj + 0.5)
            for salita in SALITE:
                for g in range(GIRI if salita < 90 else 1):
                    a, e = math.radians(g * 360 / GIRI + 7.5), math.radians(salita)
                    d = (math.cos(e) * math.cos(a), math.sin(e), math.cos(e) * math.sin(a))
                    tcima = (cima + 0.01 - h) / d[1]
                    # Fin dove resta nella pianta.
                    tfuori = tcima
                    for i, lim in ((0, dim[0]), (2, dim[2])):
                        if d[i] > 1e-12:
                            tfuori = min(tfuori, (lim - o[i]) / d[i])
                        elif d[i] < -1e-12:
                            tfuori = min(tfuori, -o[i] / d[i])
                    # Le colonne di 1 m che il raggio attraversa, fino a tfuori.
                    viste, preso, t = set(), False, 0.0
                    passo = 0.25
                    while t <= tfuori + passo and not preso:
                        px, pz = o[0] + d[0] * t, o[2] + d[2] * t
                        for col in ((math.floor(px), math.floor(pz)),):
                            for dx in (-1, 0, 1):
                                for dz in (-1, 0, 1):
                                    c = (col[0] + dx, col[1] + dz)
                                    if c in viste:
                                        continue
                                    viste.add(c)
                                    for s in colonne.get(c, ()):
                                        if colpisce(o, d, s, tfuori) is not None:
                                            preso = True
                                            break
                                    if preso:
                                        break
                                if preso:
                                    break
                        t += passo
                    if not preso and tfuori >= tcima - 1e-9:
                        p = tuple(round(o[i] + d[i] * tcima, 1) for i in range(3))
                        fessure.append((o, salita, g * 360 // GIRI, p))
    return percorso, len(pavimento), fessure


def main():
    file = sys.argv[1:] or sorted(glob.glob(os.path.join(GIOCO, 'livelli', 'stanze', '*', '*.livello'))
                                  + glob.glob(os.path.join(GIOCO, 'livelli', 'stanze', '*', 'varianti', '*.livello'))
                                  + glob.glob(os.path.join(GIOCO, 'livelli', 'prova', 'galleria_*.livello')))
    rotte = 0
    with ProcessPoolExecutor() as fila:
        for percorso, celle, fessure in fila.map(controlla, file):
            nome = os.path.relpath(percorso, RADICE).replace('\\', '/')
            if fessure:
                rotte += 1
                punti = sorted({f[3] for f in fessure})
                print(f'FESSURE {nome}: {len(fessure)} raggi escono dal soffitto, da {len({f[0] for f in fessure})} punti; per esempio sopra {punti[:6]}')
            else:
                print(f'ok {nome}: {celle} celle, nessuna fessura')
    print(f'{len(file)} stanze, {rotte} con fessure')
    return 1 if rotte else 0


if __name__ == '__main__':
    sys.exit(main())
