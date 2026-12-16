"""Guarda i vestiti addosso al corpo, senza il gioco e senza librerie (SNZ-120).

    python prova/foglio_vestiti.py                 il foglio di immagini, in build/prova-persona/foglio-vestiti.png
    python prova/foglio_vestiti.py --controlla     cerca la pelle che spunta: ogni abbinamento, in ogni animazione, da 10 lati
    python prova/foglio_vestiti.py --profilo       misura il profilo: bacino che sporge, braccia che entrano nel busto (fa parte di --controlla)
    --animazioni FILE                              un altro base_animazioni.bbmodel (per esempio di un ramo non ancora unito)

Piega i giunti come il gioco (ModelMeshBuilder: 4 fette, pesi 0, 0.25, 0.5, 0.75, 1) e disegna a texel netti, con la profondità.
"""
import argparse
import copy
import csv
import json
import math
import multiprocessing
import os
import struct
import sys
import zlib

from genera_ambienti import CARTELLA, LATI, Toppa, scrivi_png

RADICE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
DATI = os.path.join(RADICE, 'gioco', 'dati')


def leggi_json(*percorso):
    with open(os.path.join(*percorso), encoding='utf-8') as f:
        return json.load(f)


def leggi_png(percorso):
    """PNG a 8 bit, RGB o RGBA, senza interlacciamento: righe di colori; None dove è trasparente."""
    with open(percorso, 'rb') as f:
        d = f.read()
    i, dati = 8, b''
    while i < len(d):
        n, tipo = struct.unpack('>I4s', d[i:i + 8])
        corpo = d[i + 8:i + 8 + n]
        if tipo == b'IHDR':
            w, h, _, colore = struct.unpack('>IIBB', corpo[:10])
        elif tipo == b'IDAT':
            dati += corpo
        i += 12 + n
    dati, p = zlib.decompress(dati), {2: 3, 6: 4}[colore]
    righe, prima = [], bytearray(w * p)
    for y in range(h):
        filtro, riga = dati[y * (w * p + 1)], bytearray(dati[y * (w * p + 1) + 1:(y + 1) * (w * p + 1)])
        for x in range(w * p):
            a, b, c = riga[x - p] if x >= p else 0, prima[x], prima[x - p] if x >= p else 0
            if filtro == 4:
                q = a + b - c
                vicino = min((abs(q - a), 0, a), (abs(q - b), 1, b), (abs(q - c), 2, c))[2]
            else:
                vicino = (0, a, b, (a + b) // 2)[filtro]
            riga[x] = (riga[x] + vicino) & 255
        righe.append([tuple(riga[x * p:x * p + 3]) if p == 3 or riga[x * p + 3] else None for x in range(w)])
        prima = riga
    return righe


# ---- matrici: 3 righe di 4 -----------------------------------------------------------------------------------------

def per(a, b):
    return tuple(tuple(sum(a[i][k] * b[k][j] for k in range(3)) + (a[i][3] if j == 3 else 0) for j in range(4)) for i in range(3))


def applica(m, p):
    return tuple(m[i][0] * p[0] + m[i][1] * p[1] + m[i][2] * p[2] + m[i][3] for i in range(3))


def sposta(v):
    return ((1, 0, 0, v[0]), (0, 1, 0, v[1]), (0, 0, 1, v[2]))


def ruota(gradi):
    """Rz · Ry · Rx, come Blockbench e il gioco."""
    (cx, sx), (cy, sy), (cz, sz) = ((math.cos(math.radians(g)), math.sin(math.radians(g))) for g in gradi)
    return ((cz * cy, cz * sy * sx - sz * cx, cz * sy * cx + sz * sx, 0), (sz * cy, sz * sy * sx + cz * cx, sz * sy * cx - cz * sx, 0), (-sy, cy * sx, cy * cx, 0))


def attorno(gradi, perno):
    return per(per(sposta(perno), ruota(gradi)), sposta([-v for v in perno]))


# ---- modelli -----------------------------------------------------------------------------------------------------

# Angoli di ogni faccia visti da fuori: alto-sinistra, alto-destra, basso-destra, basso-sinistra (0 = from, 1 = to).
ANGOLI = {
    'north': ((1, 1, 0), (0, 1, 0), (0, 0, 0), (1, 0, 0)), 'south': ((0, 1, 1), (1, 1, 1), (1, 0, 1), (0, 0, 1)),
    'east': ((1, 1, 1), (1, 1, 0), (1, 0, 0), (1, 0, 1)), 'west': ((0, 1, 0), (0, 1, 1), (0, 0, 1), (0, 0, 0)),
    'up': ((0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1)), 'down': ((0, 0, 1), (1, 0, 1), (1, 0, 0), (0, 0, 0))}


class Modello:
    def __init__(self, nome):
        m = leggi_json(CARTELLA, nome + '.bbmodel')
        self.nome, self.texture = nome, leggi_png(os.path.join(CARTELLA, m['textures'][0]['relative_path']))
        gruppi = {g['uuid']: g for g in m['groups']}
        cubi = {e['uuid']: e for e in m['elements'] if e['type'] == 'cube'}
        self.bordi = []   # (cubo, osso, inizio, fine) dei lati di una faccia dove quella accanto non si disegna
        self.ossa, self.quadri = {}, []   # nome -> (padre, perno); (cubo, lato, [(punto, [(osso, peso)])] * 4, uv * 4)

        def scendi(nodo, padre):
            g = gruppi[nodo['uuid']]
            # Qui i capelli non cadono: le loro ossa stanno ferme con la testa.
            osso = 'head' if g['name'].startswith('hair_') else g['name']
            if osso == g['name']:
                self.ossa[osso] = (padre, g['origin'])
            for figlio in nodo['children']:
                if isinstance(figlio, dict):
                    scendi(figlio, g['name'])
                elif figlio in cubi:
                    self.aggiungi(cubi[figlio], osso, padre)
        for nodo in m['outliner']:
            scendi(nodo, None)

    def aggiungi(self, cubo, osso, padre):
        da, a = cubo['from'], cubo['to']
        gira = attorno(cubo.get('rotation') or (0, 0, 0), cubo['origin'])
        giunto = cubo['name'].startswith('giunto_')
        c_e = {lato for lato in LATI if cubo['faces'][lato]['texture'] is not None}
        for lato in c_e:
            for p, q in zip(ANGOLI[lato], ANGOLI[lato][1:] + ANGOLI[lato][:1]):
                if not any(p in ANGOLI[altra] and q in ANGOLI[altra] for altra in c_e - {lato}):
                    self.bordi.append((cubo['name'], osso, *(applica(gira, [da[i] + (a[i] - da[i]) * v for i, v in enumerate(e)]) for e in (p, q))))
        for lato in LATI:
            faccia = cubo['faces'][lato]
            if faccia['texture'] is None:
                continue
            u0, v0, u1, v1 = faccia['uv']
            fette = 4 if giunto and lato in ('north', 'south', 'east', 'west') else 1
            for f in range(fette):
                alto, basso = f / fette, (f + 1) / fette
                punti = []
                for x, y, z in ANGOLI[lato]:
                    if fette > 1:
                        y = 1 - alto if y else 1 - basso
                    p = applica(gira, [da[i] + (a[i] - da[i]) * q for i, q in enumerate((x, y, z))])
                    # I giunti del corpo pendono: in fondo sono del figlio, in cima del padre.
                    punti.append((p, [(osso, 1 - y), (padre, y)] if giunto else [(osso, 1)]))
                va, vb = v0 + (v1 - v0) * alto, v0 + (v1 - v0) * basso
                self.quadri.append((cubo['name'], lato, punti, ((u0, va), (u1, va), (u1, vb), (u0, vb))))


# Pose che il gioco non ha ancora, ai limiti delle giunture: i vestiti devono reggere anche queste (--controlla).
PROVE = {
    'accovacciata': {'pelvis': (-10, 0, 0), 'torso': (-15, 0, 0), 'thigh_l': (88, 0, -8), 'thigh_r': (88, 0, 8), 'shin_l': (-89, 0, 0), 'shin_r': (-89, 0, 0), 'foot_l': (12, 0, 0), 'foot_r': (12, 0, 0)},
    'salto': {'thigh_l': (70, 0, 0), 'shin_l': (-85, 0, 0), 'thigh_r': (-25, 0, 0), 'shin_r': (-40, 0, 0), 'foot_l': (-30, 0, 0), 'foot_r': (-35, 0, 0), 'upper_arm_l': (-40, 0, -60), 'upper_arm_r': (120, 0, 30)},
    'scivolata': {'pelvis': (45, 0, 0), 'torso': (-15, 10, 0), 'thigh_l': (45, 0, -10), 'shin_l': (-5, 0, 0), 'thigh_r': (85, 0, 12), 'shin_r': (-88, 0, 0), 'upper_arm_l': (-45, 0, -40), 'head': (-20, 0, 0)}}


class Animazioni:
    def __init__(self, percorso):
        m = leggi_json(percorso)
        nomi = {g['uuid']: g['name'] for g in m['groups']}
        self.tutte = {}
        for a in m['animations']:
            tracce = {}
            for uid, voce in a['animators'].items():
                for k in voce['keyframes']:
                    p = k['data_points'][0]
                    tracce.setdefault((nomi[uid], k['channel']), []).append((k['time'], [float(p[c]) for c in 'xyz'], k['interpolation']))
            self.tutte[a['name']] = (a['length'], {t: sorted(v, key=lambda k: k[0]) for t, v in tracce.items()})

    def aggiungi_prove(self):
        for nome, gradi in PROVE.items():
            self.tutte[nome] = 0, {(osso, 'rotation'): [(0, valore, 'linear')] for osso, valore in gradi.items()}

    def posa(self, nome, tempo, ossa):
        """Osso -> matrice che porta i punti dal riposo alla posa."""
        tracce = self.tutte[nome][1] if nome else {}
        matrici = {}
        for osso, (padre, perno) in ossa.items():
            gradi, passo = self.valore(tracce.get((osso, 'rotation')), tempo), self.valore(tracce.get((osso, 'position')), tempo)
            qui = per(sposta(passo), attorno(gradi, perno))
            matrici[osso] = per(matrici[padre], qui) if padre else qui
        return matrici

    @staticmethod
    def valore(chiavi, t):
        if not chiavi:
            return (0, 0, 0)
        if t <= chiavi[0][0]:
            return chiavi[0][1]
        for (t0, v0, come), (t1, v1, _) in zip(chiavi, chiavi[1:]):
            if t <= t1:
                q = 0 if come == 'step' and t < t1 else (t - t0) / (t1 - t0)
                return [x + (y - x) * q for x, y in zip(v0, v1)]
        return chiavi[-1][1]


# ---- disegno -------------------------------------------------------------------------------------------------------

LUCE = (-0.42, 0.72, -0.55)


def disegna(figura, matrici, giro, alto, w, h, scala, centro=18.0, colori=True, fianco=0):
    """La figura (modello, tinta) vista girata di `giro` gradi e dall'alto di `alto`. Senza `colori` dà i nomi dei cubi."""
    vista = per(ruota((alto, 0, 0)), ruota((0, 180 - giro, 0)))
    fondo = [-1e9] * (w * h)
    tela = [None] * (w * h)
    for modello, tinta in figura:
        for nome, _, punti, uv in modello.quadri:
            mondo = []
            for p, pesi in punti:
                q = [0.0, 0.0, 0.0]
                for osso, peso in pesi:
                    if peso:
                        for i, c in enumerate(applica(matrici[osso], p)):
                            q[i] += c * peso
                mondo.append(q)
            schermo = []
            for q in mondo:
                x, y, z = applica(vista, (q[0], q[1] - centro, q[2]))
                schermo.append((w / 2 + fianco + x * scala, h / 2 - y * scala, z))
            for ordine in ((0, 1, 2), (0, 2, 3)):
                a, b, c = (schermo[i] for i in ordine)
                area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
                if area <= 1e-6:
                    continue
                luce = 1.0
                if colori:
                    m0, m1, m2 = (mondo[i] for i in ordine)
                    e, f = [m1[i] - m0[i] for i in range(3)], [m2[i] - m0[i] for i in range(3)]
                    n = (f[1] * e[2] - f[2] * e[1], f[2] * e[0] - f[0] * e[2], f[0] * e[1] - f[1] * e[0])
                    lungo = math.sqrt(sum(v * v for v in n)) or 1
                    # La luce gira con chi guarda: ogni vista è chiara allo stesso modo.
                    nv = applica(vista, [v / lungo for v in n])
                    luce = 0.60 + 0.44 * max(0.0, nv[0] * LUCE[0] + nv[1] * LUCE[1] - nv[2] * LUCE[2])
                ua, ub, uc = (uv[i] for i in ordine)
                stesa(a, b, c, area, ua, ub, uc, modello.texture, tinta, luce, nome, fondo, tela, w, h, colori)
    return tela, fondo


def stesa(a, b, c, area, ua, ub, uc, texture, tinta, luce, nome, fondo, tela, w, h, colori):
    y0, y1 = max(0, math.ceil(min(a[1], b[1], c[1]) - 0.5)), min(h - 1, math.floor(max(a[1], b[1], c[1]) - 0.5))
    lati = ((a, b), (b, c), (c, a))
    dbx, dcx = (c[1] - a[1]) / area, -(b[1] - a[1]) / area    # quanto cambiano i pesi di b e c a ogni pixel
    dz = (b[2] - a[2]) * dbx + (c[2] - a[2]) * dcx
    du = (ub[0] - ua[0]) * dbx + (uc[0] - ua[0]) * dcx
    dv = (ub[1] - ua[1]) * dbx + (uc[1] - ua[1]) * dcx
    u_min, u_max = int(min(ua[0], ub[0], uc[0])), int(max(ua[0], ub[0], uc[0])) - 1
    v_min, v_max = math.floor(min(ua[1], ub[1], uc[1])), max(0, math.ceil(max(ua[1], ub[1], uc[1])) - 1)
    for y in range(y0, y1 + 1):
        yc = y + 0.5
        sinistra, destra = 1e9, -1e9
        for p, q in lati:
            if (p[1] <= yc < q[1]) or (q[1] <= yc < p[1]):
                x = p[0] + (yc - p[1]) / (q[1] - p[1]) * (q[0] - p[0])
                sinistra, destra = min(sinistra, x), max(destra, x)
        x0, x1 = max(0, math.ceil(sinistra - 0.5)), min(w - 1, math.ceil(destra - 0.5) - 1)
        if x0 > x1:
            continue
        px, py = x0 + 0.5 - a[0], yc - a[1]
        pb = (px * (c[1] - a[1]) - py * (c[0] - a[0])) / area
        pc = (py * (b[0] - a[0]) - px * (b[1] - a[1])) / area
        z = a[2] + (b[2] - a[2]) * pb + (c[2] - a[2]) * pc
        u = ua[0] + (ub[0] - ua[0]) * pb + (uc[0] - ua[0]) * pc
        v = ua[1] + (ub[1] - ua[1]) * pb + (uc[1] - ua[1]) * pc
        for i in range(y * w + x0, y * w + x1 + 1):
            if z > fondo[i]:
                if not colori:
                    fondo[i], tela[i] = z, nome
                else:
                    t = texture[min(v_max, max(v_min, int(v)))][min(u_max, max(u_min, int(u)))]
                    if t is not None:
                        t = tinta.get(t, t)
                        fondo[i], tela[i] = z, (t[0] * luce, t[1] * luce, t[2] * luce)
            z += dz
            u += du
            v += dv


# ---- che cosa si porta ---------------------------------------------------------------------------------------------

def esa(c):
    return tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))


PELLE = [esa(c) for c in ('#d29e8e', '#cb9989', '#bf9081', '#b98b7d')]
CHIAVI = [esa(c) for c in ('#e8e8ec', '#d2d2d8', '#babac2', '#a0a0aa')]
TINTE = {v['id']: [esa(c) for c in v['tones']] for v in leggi_json(DATI, 'tinte.json')['entries']}
VESTITI = {v['id']: v for v in leggi_json(DATI, 'vestiti.json')['entries']}
MODELLI = {n: Modello(n) for n in ['base'] + [v['model'] for v in VESTITI.values() if v['model']]}
PARTI = ('hair', 'top', 'bottom', 'shoes')


def figura(pelle='skin_light', **scelte):
    """Corpo e vestiti coi loro colori: parte = id, o (id, tinta)."""
    f = [(MODELLI['base'], dict(zip(PELLE, TINTE[pelle])))]
    for parte in PARTI:
        scelta = scelte.get(parte)
        if scelta:
            quale, tinta = scelta if isinstance(scelta, tuple) else (scelta, VESTITI[scelta]['dye'])
            if VESTITI[quale]['model']:
                f.append((MODELLI[VESTITI[quale]['model']], dict(zip(CHIAVI, TINTE[tinta]))))
    return f


def nomi():
    """I nomi a schermo, in italiano, di vestiti e tinte."""
    with open(os.path.join(RADICE, 'gioco', 'testi', 'testi.csv'), encoding='utf-8') as f:
        righe = [r for r in csv.reader(f) if r and r[0].startswith(('wearable.', 'dye.'))]
    return {r[0].split('.')[1]: r[1] for r in righe}


NOMI = nomi()


def di(parte):
    return [i for i, v in VESTITI.items() if v['part'] == parte]


# ---- il controllo ------------------------------------------------------------------------------------------------

# La pelle che si deve vedere: testa, collo e mani; ogni altra è da coprire, tolto ciò che un vestito lascia scoperto apposta.
SCOPERTI = ('testa', 'collo', 'mano_l', 'mano_r', 'giunto_polso_l', 'giunto_polso_r')
APPOSTA = {'vest': ('giunto_gomito_l', 'giunto_gomito_r')}


def controlla(lavoro):
    sopra, sotto, scarpe, percorso = lavoro
    animazioni, trovati = Animazioni(percorso), {}
    animazioni.aggiungi_prove()
    capi = figura(top=sopra, bottom=sotto, shoes=scarpe)
    ammessi = SCOPERTI + APPOSTA.get(sopra, ())
    pelle = {q[0] for q in MODELLI['base'].quadri}
    vestiti = {q[0] for m, _ in capi[1:] for q in m.quadri}
    # Un guscio porta il nome del suo pezzo del corpo: qui si distinguono.
    corpo = Modello('base')
    corpo.quadri = [('pelle ' + n, *resto) for n, *resto in corpo.quadri]
    capi[0] = (corpo, {})
    assert pelle & vestiti
    for nome, (lunga, _) in animazioni.tutte.items():
        for passo in range(13 if lunga else 1):
            tempo = lunga * passo / 12
            matrici = animazioni.posa(nome, tempo, corpo.ossa)
            for giro, alto in [(g, 12) for g in range(0, 360, 45)] + [(150, 50), (20, -20)]:
                tela, _ = disegna(capi, matrici, giro, alto, 150, 150, 3.0, colori=False)
                for pezzo in tela:
                    if pezzo and pezzo.startswith('pelle ') and pezzo[6:] not in ammessi:
                        chi = trovati.setdefault((nome, pezzo[6:]), {})
                        chi[tempo, giro] = chi.get((tempo, giro), 0) + 1
    return sopra, sotto, scarpe, trovati


def controllo(percorso):
    lavori = [(a, b, c, percorso) for a in di('top') for b in di('bottom') for c in di('shoes')]
    male = 0
    with multiprocessing.Pool(max(1, (os.cpu_count() or 4) - 4)) as gruppo:
        for sopra, sotto, scarpe, trovati in gruppo.imap(controlla, lavori):
            # Nove pixel sono un texel: meno di uno non si nota, e nasce dai bordi del disegno.
            gravi = {k: v for k, v in trovati.items() if max(v.values()) >= 9}
            male += bool(gravi)
            print(sopra, sotto, scarpe, 'bene' if not gravi else '')
            for (nome, pezzo), dove in sorted(gravi.items()):
                (tempo, giro), quanti = max(dove.items(), key=lambda v: v[1])
                print(f'    {nome}: {pezzo}, {quanti / 9:.1f} texel a {tempo:.2f} s, visto da {giro} gradi ({len(dove)} viste)')
    print('pelle che spunta:', 'nessuna' if not male else f'{male} abbinamenti')
    return male


# ---- il profilo --------------------------------------------------------------------------------------------------

# Di quanto può crescere, in unità, ogni misura rispetto al corpo nudo nella stessa posa (SNZ-120: «il culone», «rettangoloso»):
# uno strato solo, mezza unità, e un decimo per come girano i pezzi.
LIMITI = {
    'dietro, oltre il busto': 0.6,    # il bacino sporge di dietro più del petto
    'dietro, oltre le cosce': 0.6,
    'fianchi, oltre il busto': 0.6,   # il bacino è più largo del petto
    'fianchi, oltre le cosce': 0.6,
    'spigolo della spalla': 1.0}      # quanto la cima della spalla, sopra la larghezza del petto, ne esce: un cubetto, non una lama
# Ciò che si vede, da dieci lati. Il braccio che sta dentro il petto, coperto, non conta: conta una lama, o un buco.
LIMITI_A_VISTA = {
    'bordi di foglio in vista': 0.5,   # unità di bordo libero a spalle, busto, vita, falda e anche
    'panno sopra la cintura': 1.0}     # texel di pantaloni fra la parte sopra e la cintura
ISTANTI = 25
VISTE = [(g, 12) for g in range(0, 360, 45)] + [(150, 50), (20, -20)]


def punti_di(modelli, prendi):
    """I punti, al più a mezza unità uno dall'altro, delle facce di `modelli`: (a riposo, [(osso, peso)]) di ciò che `prendi(osso, y)` accetta."""
    trovati = {}
    for modello in modelli:
        for _, _, ((p0, w0), (p1, w1), (p2, w2), (p3, w3)), _ in modello.quadri:
            osso = w0[0][0]
            n, m = (max(1, math.ceil(2 * math.dist(p0, p) - 1e-6)) for p in (p1, p3))
            for i in range(n + 1):
                for j in range(m + 1):
                    p = [a + (b - a) * i / n + (c - a) * j / m for a, b, c in zip(p0, p1, p3)]
                    if prendi(osso, p[1]):
                        pesi = w0 if j == 0 else w3 if j == m else [(o, a + (b - a) * j / m) for (o, a), (_, b) in zip(w0, w3)]
                        trovati[tuple(round(v, 4) for v in p), osso] = [(o, q) for o, q in pesi if q]
    return [(p, pesi) for (p, _), pesi in trovati.items()]


def inversa(m):
    """Di una matrice che gira e sposta, e basta."""
    g = [[m[j][i] for j in range(3)] for i in range(3)]
    return tuple((*g[i], -sum(g[i][k] * m[k][3] for k in range(3))) for i in range(3))


class Profilo:
    """Le misure di una figura, posa per posa. Le zone si prendono a riposo: il petto da y 22, il bacino da 15 a 20, le cosce sotto 14."""

    def __init__(self, modelli):
        self.petto = punti_di(modelli, lambda osso, y: osso == 'torso' and 22 <= y <= 27.5)
        self.bacino = punti_di(modelli, lambda osso, y: osso in ('torso', 'pelvis', 'thigh_l', 'thigh_r') and 15 < y <= 20)
        self.cosce = punti_di(modelli, lambda osso, y: osso in ('thigh_l', 'thigh_r') and y <= 14)
        self.braccia = punti_di(modelli, lambda osso, y: osso.startswith('upper_arm') and y >= 23.5)
        self.largo = max(abs(p[0]) for p, _ in self.petto)
        # Sul filo dei fianchi: il colletto e i lacci, in mezzo, non contano.
        spalle = [p for p, _ in self.petto if abs(p[0]) > self.largo - 0.1]
        self.davanti, self.dietro = min(p[2] for p in spalle), max(p[2] for p in spalle)

    def misure(self, matrici):
        def visti(osso, punti):
            verso = inversa(matrici[osso])
            usate = {o: per(verso, m) for o, m in matrici.items()}
            for p, pesi in punti:
                dove = [0.0, 0.0, 0.0]
                for o, peso in pesi:
                    dove = [d + peso * v for d, v in zip(dove, applica(usate[o], p))]
                yield p, dove
        petto, bacino, cosce = ([(abs(q[0]), q[2]) for _, q in visti('pelvis', punti)] for punti in (self.petto, self.bacino, self.cosce))
        m = dict.fromkeys(LIMITI, 0.0)
        for come, asse in (('fianchi', 0), ('dietro', 1)):
            m[come + ', oltre il busto'] = max(p[asse] for p in bacino) - max(p[asse] for p in petto)
            m[come + ', oltre le cosce'] = max(p[asse] for p in bacino) - max(p[asse] for p in cosce)
        for p, (x, y, z) in visti('torso', self.braccia):
            dentro = self.largo - abs(x) if x * p[0] > 0 else self.largo + abs(x)
            if dentro <= 0.25:   # sul filo del fianco non si vede
                continue
            fuori = max(y - 27.5, z - self.dietro, self.davanti - z)
            m['spigolo della spalla'] = max(m['spigolo della spalla'], fuori)
        return m


def distanza(p, a, b, c, d):
    """Dal punto al rettangolo a b c d."""
    u, v, w = ([x - y for x, y in zip(q, a)] for q in (b, d, p))
    resto = w
    for lato in (u, v):
        lungo = sum(x * x for x in lato) or 1
        quanto = min(1, max(0, sum(x * y for x, y in zip(w, lato)) / lungo))
        resto = [x - quanto * y for x, y in zip(resto, lato)]
    return math.sqrt(sum(x * x for x in resto))


def bordi_aperti(modello):
    """I punti dei bordi liberi, uno ogni quarto di unità, tolti quelli che toccano la faccia di un altro cubo dello stesso osso."""
    trovati = []
    for cubo, osso, p, q in modello.bordi:
        if not osso.startswith(('torso', 'pelvis', 'upper_arm', 'thigh')):
            continue
        vicini = [[v for v, _ in punti] for nome, _, punti, _ in modello.quadri if nome != cubo and punti[0][1][0][0] == osso]
        n = round(4 * math.dist(p, q))
        for i in range(n):
            x = [a + (b - a) * (i + 0.5) / n for a, b in zip(p, q)]
            if all(distanza(x, *v) > 0.02 for v in vicini):
                trovati.append((cubo, osso, x))
    return trovati


def col_panno_in_vista(modello):
    """Il bacino riga per riga: ciò che sta sopra la cintura, o in cima al bacino, e prende la tinta, si chiama 'panno'."""
    quadri = []
    for nome, lato, (p0, p1, p2, p3), uv in modello.quadri:
        righe = modello.texture[int(uv[0][1]):int(uv[2][1])]
        tinte = [any(c in CHIAVI for c in riga[int(uv[0][0]):int(uv[2][0])]) for riga in righe]
        if not nome.startswith('bacino') or lato == 'down' or not any(tinte):
            quadri.append((nome, lato, (p0, p1, p2, p3), uv))
        elif lato == 'up':
            quadri.append(('panno', lato, (p0, p1, p2, p3), uv))
        else:
            prima = tinte.index(False) if False in tinte else len(tinte)
            for i in range(len(tinte)):
                su, giu = i / len(tinte), (i + 1) / len(tinte)
                angoli = [([a + (b - a) * t for a, b in zip(x[0], y[0])], x[1]) for x, y, t in ((p0, p3, su), (p1, p2, su), (p1, p2, giu), (p0, p3, giu))]
                quadri.append(('panno' if i < prima else nome, lato, angoli, uv))
    rifatto = copy.copy(modello)
    rifatto.quadri = quadri
    return rifatto


def a_vista(corpo, sopra, sotto, bordi, matrici):
    """Le misure di LIMITI_A_VISTA in una posa: (quanto, da che lato, quale cubo) della vista peggiore."""
    peggio = {che: (0.0, None, '') for che in LIMITI_A_VISTA}
    w, scala, centro = 150, 3.0, 18.0
    nel_mondo = [(cubo, applica(matrici[osso], x)) for cubo, osso, x in bordi]
    for giro, alto in VISTE:
        tela, fondo = disegna([(m, {}) for m in (corpo, sopra, sotto)], matrici, giro, alto, w, w, scala, centro, colori=False)
        vista = per(ruota((alto, 0, 0)), ruota((0, 180 - giro, 0)))
        chi = {}
        for cubo, (x, y, z) in nel_mondo:
            x, y, z = applica(vista, (x, y - centro, z))
            # I quattro pixel attorno: ciò che ne copre uno copre anche un bordo che gli sta sul filo.
            i, j = math.floor(w / 2 + x * scala - 0.5), math.floor(w / 2 - y * scala - 0.5)
            if 0 <= i < w - 1 and 0 <= j < w - 1 and all(z > fondo[k * w + h] - 0.03 for k in (j, j + 1) for h in (i, i + 1)):
                chi[cubo] = chi.get(cubo, 0) + 0.25
        for che, quanto, cubo in (('bordi di foglio in vista', sum(chi.values()), max(chi, key=chi.get, default='')),
                                  ('panno sopra la cintura', tela.count('panno') / scala ** 2, 'bacino')):
            if quanto > peggio[che][0]:
                peggio[che] = quanto, (giro, alto), cubo
    return peggio


def misura(lavoro):
    sopra, sotto, percorso = lavoro
    animazioni, peggio = Animazioni(percorso), {}
    animazioni.aggiungi_prove()
    nudo = Profilo([MODELLI['base']])
    capi = [MODELLI[VESTITI[v]['model']] for v in (sopra, sotto)]
    vestito, bordi = Profilo(capi), [b for capo in capi for b in bordi_aperti(capo)]
    capi[1] = col_panno_in_vista(capi[1])
    visto = {che: (0.0, None, '', 'idle', 0.0) for che in LIMITI_A_VISTA}
    for nome, (lunga, _) in animazioni.tutte.items():
        for passo in range(ISTANTI if lunga else 1):
            tempo = lunga * passo / (ISTANTI - 1)
            matrici = animazioni.posa(nome, tempo, MODELLI['base'].ossa)
            prima, dopo = nudo.misure(matrici), vestito.misure(matrici)
            # A gamba alzata la coscia va in avanti: il confronto col bacino vale a gambe quasi dritte.
            dritte = all(per(inversa(matrici['pelvis']), matrici[o])[1][1] > 0.9 for o in ('thigh_l', 'thigh_r'))
            for che in LIMITI:
                if che.endswith('cosce') and not dritte:
                    continue
                quanto = dopo[che] - prima[che]
                if che not in peggio or quanto > peggio[che][0] + 1e-6:
                    peggio[che] = quanto, dopo[che], nome, tempo
            if passo % 2 == 0:
                for che, trovato in a_vista(MODELLI['base'], *capi, bordi, matrici).items():
                    if trovato[0] > visto[che][0]:
                        visto[che] = *trovato, nome, tempo
    return sopra, sotto, peggio, visto


def profilo(percorso):
    lavori = [(a, b, percorso) for a in di('top') for b in di('bottom')]
    male = 0
    with multiprocessing.Pool(min(len(lavori), max(1, (os.cpu_count() or 4) - 4))) as gruppo:
        for sopra, sotto, peggio, visto in gruppo.imap(misura, lavori):
            print(sopra, sotto)
            for che, (quanto, vestito, nome, tempo) in peggio.items():
                troppo = quanto > LIMITI[che] + 0.01
                male += troppo
                print(f'    {"MALE" if troppo else "bene"} {che}: {quanto:+.2f} sul corpo nudo (limite {LIMITI[che]}), {vestito:.2f} in tutto: {nome} a {tempo:.2f} s')
            for che, (quanto, vista, cubo, nome, tempo) in visto.items():
                troppo = quanto > LIMITI_A_VISTA[che]
                male += troppo
                print(f'    {"MALE" if troppo else "bene"} {che}: {quanto:.2f} (limite {LIMITI_A_VISTA[che]})' + (f', {cubo}: {nome} a {tempo:.2f} s, visto da {vista}' if quanto else ''))
    print('profilo:', 'pulito' if not male else f'{male} misure oltre il limite')
    return male


# ---- il foglio ---------------------------------------------------------------------------------------------------

LETTERE = {
    'a': '010101111101101', 'b': '110101110101110', 'c': '011100100100011', 'd': '110101101101110', 'e': '111100110100111',
    'f': '111100110100100', 'g': '011100101101011', 'h': '101101111101101', 'i': '111010010010111', 'j': '001001001101010',
    'k': '101101110101101', 'l': '100100100100111', 'm': '101111111101101', 'n': '110101101101101', 'o': '010101101101010',
    'p': '110101110100100', 'q': '010101101110011', 'r': '110101110101101', 's': '011100010001110', 't': '111010010010010',
    'u': '101101101101111', 'v': '101101101101010', 'w': '101101111111101', 'x': '101101010101101', 'y': '101101010010010',
    'z': '111001010100111', '1': '010110010010111', '2': '110001010100111', '3': '110001010001110', '4': '101101111001001',
    '5': '111100110001110', '6': '011100111101111', ',': '000000000010100', '+': '000010111010000', '-': '000000111000000'}
SFONDO, RIQUADRO, SCRITTA, TITOLO = (38, 34, 33), (60, 54, 51), (214, 203, 186), (240, 190, 110)


class Foglio:
    def __init__(self, w):
        self.w, self.righe, self.y = w, [], 0

    def spazio(self, h):
        while len(self.righe) < self.y + h:
            self.righe.append([SFONDO] * self.w)

    def scrivi(self, x, y, testo, colore=SCRITTA, grande=2):
        for lettera in testo.lower():
            for i, acceso in enumerate(LETTERE.get(lettera, '0' * 15)):
                if acceso == '1':
                    for j in range(grande):
                        riga = self.righe[y + (i // 3) * grande + j]
                        riga[x + (i % 3) * grande:x + (i % 3 + 1) * grande] = [colore] * grande
            x += 4 * grande

    def sezione(self, testo):
        self.y += 14
        self.spazio(40)
        self.scrivi(16, self.y, testo, TITOLO, 4)
        self.y += 34

    def fila(self, celle, h):
        """celle: (didascalia, larghezza, [(punti, larghezza)] già disegnate)."""
        self.spazio(h + 30)
        x = 16
        for testo, largo, immagini in celle:
            for j in range(h):
                self.righe[self.y + j][x:x + largo] = [RIQUADRO] * largo
            dove = x
            for punti, w in immagini:
                for j in range(h):
                    riga = self.righe[self.y + j]
                    for i in range(w):
                        if punti[j * w + i] is not None:
                            riga[dove + i] = punti[j * w + i]
                dove += w
            self.scrivi(x + 4, self.y + h + 7, testo)
            x += largo + 12
        self.y += h + 26


def ritratto(lavoro):
    """Una figura, disegnata al triplo e rimpicciolita: i bordi non seghettano."""
    scelte, (nome, tempo), giro, alto, w, h, scala, centro, percorso, fianco = lavoro
    animazioni = Animazioni(percorso)
    capi = figura(**scelte)
    n = 3
    tela, _ = disegna(capi, animazioni.posa(nome, tempo, MODELLI['base'].ossa), giro, alto, w * n, h * n, scala * n, centro, fianco=fianco * n)
    punti = []
    for y in range(h):
        for x in range(w):
            somma, quanti = [0, 0, 0], 0
            for j in range(n):
                for i in range(n):
                    c = tela[(y * n + j) * w * n + x * n + i] or RIQUADRO
                    somma = [s + v for s, v in zip(somma, c)]
                    quanti += 1
            punti.append(tuple(min(255, round(s / quanti)) for s in somma))
    return punti, w


FERMO = ('idle', 0.0)
ABBINAMENTI = (
    ('contadino', dict(pelle='skin_light', hair='hair_short', top='shirt', bottom='trousers', shoes='low_shoes')),
    ('viandante', dict(pelle='skin_amber', hair=('hair_long', 'hair_chestnut'), top=('tunic', 'cloth_green'), bottom=('trousers', 'cloth_brown'), shoes='boots')),
    ('cacciatrice', dict(pelle='skin_clay', hair=('hair_braid', 'hair_red'), top=('vest', 'cloth_brown'), bottom=('shorts', 'cloth_green'), shoes=('boots', 'cloth_brown'))),
    ('montanaro', dict(pelle='skin_brown', hair=('hair_short', 'hair_black'), top=('shirt', 'cloth_linen'), bottom=('kilt', 'cloth_red'), shoes=('boots', 'cloth_brown'))),
    ('locandiera', dict(pelle='skin_light', hair=('hair_long', 'hair_blond'), top=('vest', 'cloth_red'), bottom=('kilt', 'cloth_blue'), shoes=('low_shoes', 'cloth_red'))),
    ('monaco', dict(pelle='skin_dark', hair='hair_none', top=('tunic', 'cloth_ochre'), bottom=('shorts', 'cloth_linen'), shoes=('low_shoes', 'cloth_brown'))))
def foglio(percorso, uscita):
    animazioni = Animazioni(percorso).tutte
    sezioni = []    # (titolo, altezza, [(didascalia, [lavoro…])])

    def lavoro(scelte, posa=FERMO, giro=35, alto=14, w=150, h=290, scala=6.8, centro=18.5, fianco=0):
        return scelte, posa, giro, alto, w, h, scala, centro, percorso, fianco
    for titolo, parte, h, scala, centro in (
            ('capelli', 'hair', 210, 9, 29.5), ('sopra', 'top', 230, 9, 20.5), ('sotto', 'bottom', 200, 9, 11), ('scarpe', 'shoes', 170, 10, 6)):
        celle = [(NOMI[i], [lavoro({'pelle': 'skin_clay', parte: i}, giro=g, w=150 if parte != 'top' else 200, h=h, scala=scala, centro=centro) for g in (30, 100, 210)]) for i in di(parte)]
        # Le celle della parte sopra sono larghe 600: ne stanno tre in una fila (SNZ-164: con la quarta la fila usciva dal foglio).
        quante = 3 if parte == 'top' else 4
        for k in range(0, len(celle), quante):
            sezioni.append((titolo if k == 0 else None, h, celle[k:k + quante]))
    sezioni.append(('abbinamenti, davanti e dietro', 290, [(n, [lavoro(s, giro=g) for g in (25, 205)]) for n, s in ABBINAMENTI]))
    corsa = 'run' if 'run' in animazioni else 'walk'
    for titolo, (nome, quando), giro in (
            ('corsa', (corsa, 0.25), 70), ('corsa, da dietro', (corsa, 0.65), 230), ('camminata', ('walk', 0.3), 110),
            ('accovacciati', ('crouch_idle', 0.0), 50), ('accovacciati, di lato', ('crouch_idle', 1.2), 90), ('accovacciati, camminando', ('crouch_walk', 0.1), 60), ('accovacciati, camminando, da dietro', ('crouch_walk', 0.5), 220),
            ('pugno', ('jab_right', 0.1333), 50), ('morte', ('death', 1.2), 60)):
        if nome not in animazioni:
            continue
        posa = nome, animazioni[nome][0] if nome == 'death' else quando
        sezioni.append((titolo, 270, [(n, [lavoro(s, posa, giro, w=300, h=270, scala=6.5, centro=17, alto=14) if nome != 'death' else lavoro(s, posa, giro, w=300, h=270, scala=6, centro=6, alto=35, fianco=-60)]) for n, s in ABBINAMENTI]))
    tinte = leggi_json(DATI, 'tinte.json')['entries']
    vestito = dict(top='tunic', bottom='trousers', shoes='low_shoes')
    sezioni.append(('le tinte dei vestiti', 290, [(NOMI[t['id']], [lavoro({k: (v, t['id']) for k, v in (vestito if i % 2 else dict(top='vest', bottom='kilt', shoes='boots')).items()}) for i in (0, 1)])
                                                   for t in tinte if t['use'] == 'cloth']))
    sezioni.append(('le tinte dei capelli', 170, [(NOMI[t['id']], [lavoro(dict(hair=(c, t['id'])), giro=g, h=170, scala=9, centro=30) for c, g in (('hair_short', 30), ('hair_braid', 140))])
                                                   for t in tinte if t['use'] == 'hair']))
    sezioni.append(('le tinte della pelle', 290, [(NOMI[t['id']], [lavoro(dict(pelle=t['id'], hair='hair_short')), lavoro(dict(pelle=t['id'], hair='hair_short', top='vest', bottom='trousers', shoes='low_shoes'))])
                                                   for t in tinte if t['use'] == 'skin']))
    lavori = [v for _, _, celle in sezioni for _, quali in celle for v in quali]
    with multiprocessing.Pool(max(1, (os.cpu_count() or 4) - 4)) as gruppo:
        fatti = iter(gruppo.map(ritratto, lavori, chunksize=1))
    f = Foglio(32 + 6 * 300 + 5 * 12)
    for titolo, h, celle in sezioni:
        if titolo:
            f.sezione(titolo)
        f.fila([(n, sum(v[4] for v in quali), [next(fatti) for _ in quali]) for n, quali in celle], h)
    f.spazio(10)
    tela = Toppa(f.w, len(f.righe), None)
    tela.p = f.righe
    os.makedirs(os.path.dirname(uscita), exist_ok=True)
    scrivi_png(uscita, tela)
    print(uscita, f.w, 'x', len(f.righe))


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('--controlla', action='store_true')
    p.add_argument('--profilo', action='store_true')
    p.add_argument('--animazioni', default=os.path.join(CARTELLA, 'base_animazioni.bbmodel'))
    p.add_argument('--uscita', default=os.path.join(RADICE, 'build', 'prova-persona', 'foglio-vestiti.png'))
    scelte = p.parse_args()
    if scelte.controlla or scelte.profilo:
        male = profilo(scelte.animazioni)
        sys.exit(1 if scelte.controlla and controllo(scelte.animazioni) or male else 0)
    foglio(scelte.animazioni, scelte.uscita)
