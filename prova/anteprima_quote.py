"""L'anteprima di un luogo a quote diverse per la persona (SNZ-355): dal .livello, coi pezzi di gioco/dati/pezzi.json, una pagina HTML
statica con le figure in SVG nel documento, per la proposta di design.

    python prova/anteprima_quote.py <file.livello> <file .html>

Le figure:
  - la pianta dall'alto: ogni colonna col colore della quota su cui si cammina, l'acqua, la roccia, i volumi degli edifici, le
    scalinate, i parapetti, le zone numerate e il percorso più corto dalla prima `uscita` al `portale`;
  - la vista dal fondo: il prospetto da sud, ogni colonna alta quanto ciò che c'è sopra, quelle davanti coprono quelle dietro;
  - le sezioni di lato, una per ogni riga `// sezione <x> | <nome>`: il taglio della colonna x, da sud (a sinistra) a nord;
  - il profilo del percorso: la quota lungo la strada, coi metri e i secondi a passo e di corsa (player.moveSpeed e runSpeed).
Le righe di commento `// zona`, `// serve` e `// domanda` del file diventano le tabelle delle zone, dei pezzi da fare e delle domande.
Il percorso cammina sulle celle: si passa da una cella alla vicina (anche in diagonale, senza tagliare gli spigoli) se il salto di quota
è al più 0,6 m; una rampa (`ramp` in pezzi.json) sale lungo il suo verso; ciò che ferma, nell'altezza di chi cammina, chiude la cella.
Controlla anche che ogni simbolo della legenda e ogni pezzo delle copie stia nel catalogo, che i marcatori siano fra quelli noti e che
ogni zona aperta (slargo, verde, posto, ponte) si raggiunga dall’uscita: se no lo scrive ed esce con 1.
La pagina non ha script né risorse esterne, e nomina il file col percorso dal repository.
"""
import heapq
import html
import json
import math
import os
import sys

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GIOCO = os.path.join(RADICE, 'gioco')
PEZZI = {p['id']: p for p in json.load(open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8'))['entries']}
PASSO = json.load(open(os.path.join(GIOCO, 'dati', 'parametri_provvisori.json'), encoding='utf-8'))['player']
MARCATORI = {'uscita', 'luce', 'inizio', 'portale', 'ingresso_dungeon', 'nemico', 'bottino', 'distruttibile', 'nodo_minerale', 'nodo_erba',
             'lotto', 'letto', 'baule', 'grande_cassa', 'punto', 'boss', 'rinforzo', 'chiusura', 'portale_vittoria', 'mercante', 'struttura'}
PAVIMENTI = ('contenimento_cima', 'terreno', 'sentiero', 'pavimento', 'grotta_pavimento')
ACQUA = ('laghetto',)
SALTO = 0.6          # il salto di quota più grande fra due celle vicine, in metri
ALTEZZA = 1.8        # chi cammina, in metri
PX = 7               # pixel per metro nella pianta e nelle sezioni
APERTE = ('slargo', 'verde', 'posto', 'ponte')
# I toni delle quote, dal fondo alla cima: pietra color sabbia sempre più chiara.
TONI = ['#9c8461', '#ab9068', '#bb9d70', '#c9ab7b', '#d6b987', '#e2c794', '#ecd5a6', '#f3e2bb']
COLORI_ZONA = {'edificio': '#8a5a3c', 'posto': '#f0e6d0', 'slargo': '#fff3c4', 'verde': '#3e8a4a', 'roccia': '#5d5a62', 'acqua': '#3d7fc4',
               'ponte': '#ffd28a', 'sospeso': '#7fbf6a'}


def leggi(percorso):
    testa, legenda, strati, copie, marcatori, commenti = {}, {}, {}, [], [], []
    parte, strato = None, None
    for numero, riga in enumerate(open(percorso, encoding='utf-8'), 1):
        riga = riga.rstrip('\n')
        if riga.startswith('//'):
            if parte is None and 'nome' not in testa:
                commenti.append(riga[2:].strip())
            continue
        riga = riga.split('//')[0].rstrip()
        if not riga:
            continue
        parole = riga.split()
        if parole[0] in ('nome', 'tipo', 'ambiente', 'dimensioni', 'seme', 'sanzen-livello'):
            testa[parole[0]] = parole[1:]
        elif parole[0] in ('legenda', 'copie', 'marcatori', 'semina', 'edifici', 'giri'):
            parte = parole[0]
        elif parole[0] == 'strato':
            parte, strato = 'strato', int(parole[1])
            strati[strato] = []
        elif parte == 'legenda':
            legenda[parole[0]] = (parole[1], numero)
        elif parte == 'strato':
            strati[strato].append(riga)
        elif parte == 'copie':
            copie.append((parole[0], *map(float, parole[1:5]), numero))
        elif parte == 'marcatori':
            marcatori.append((parole, numero))
    return testa, legenda, strati, copie, marcatori, commenti


def gira(px, pz, gradi):
    """Un punto del pezzo girato attorno a Y come in Godot."""
    a = math.radians(gradi)
    return px * math.cos(a) + pz * math.sin(a), -px * math.sin(a) + pz * math.cos(a)


def scatola(box, gradi, x, z):
    punti = [gira(a, b, gradi) for a in (box[0], box[3]) for b in (box[2], box[5])]
    return x + min(p[0] for p in punti), z + min(p[1] for p in punti), x + max(p[0] for p in punti), z + max(p[1] for p in punti)


class Luogo:
    def __init__(self, percorso):
        self.testa, self.legenda, strati, self.copie, self.marcatori, self.commenti = leggi(percorso)
        self.larga, self.strati, self.lunga = map(int, self.testa['dimensioni'])
        self.colonne = {}
        for s, righe in strati.items():
            for z, riga in enumerate(righe):
                for x, c in enumerate(riga):
                    if c != '.':
                        self.colonne.setdefault((x, z), []).append((s, self.legenda[c][0] if c in self.legenda else '?'))
        for celle in self.colonne.values():
            celle.sort()
        self.zone = []
        self.serve, self.domande, self.sezioni, self.deciso = [], [], [], []
        for c in self.commenti:
            parole = c.split()
            if not parole:
                continue
            if parole[0] == 'zona':
                testa, nome, nota = (c[5:] + '||').split('|')[:3]
                n, tipo, x0, z0, x1, z1, alto = testa.split()
                self.zone.append((int(n), tipo, int(x0), int(z0), int(x1), int(z1), int(alto), nome.strip(), nota.strip()))
            elif parole[0] == 'deciso':
                self.deciso.append(c[7:].strip())
            elif parole[0] == 'serve':
                self.serve.append(c[6:].strip())
            elif parole[0] == 'domanda':
                self.domande.append([t.strip() for t in c[8:].split('|')])
            elif parole[0] == 'sezione':
                x, nome = c[8:].split('|')
                self.sezioni.append((int(x), nome.strip()))
        self.calcola()

    def calcola(self):
        """Per ogni colonna: la quota su cui si cammina (o None), che cosa è, e la cima di ciò che c'è sopra."""
        self.piano, self.tipo, self.sopra = {}, {}, {}
        for (x, z), celle in self.colonne.items():
            cima = max(s for s, _ in celle)
            self.sopra[(x, z)] = cima
            pav = [s for s, p in celle if p.startswith(PAVIMENTI)]
            acq = [s for s, p in celle if p.startswith(ACQUA)]
            if acq and (not pav or max(acq) > max(pav)):
                self.tipo[(x, z)] = 'acqua'
                self.piano[(x, z)] = max(acq)
                continue
            if not pav:
                self.tipo[(x, z)] = 'bordo'
                continue
            q = max(pav)
            sopra = [(s, p) for s, p in celle if s > q]
            self.piano[(x, z)] = q
            if any(s <= q + 2 for s, _ in sopra):
                self.tipo[(x, z)] = 'edificio' if any(p.startswith('muro') for _, p in sopra) else 'bordo'
            else:
                self.tipo[(x, z)] = 'verde' if dict(celle)[q].startswith('terreno') else 'pavimento'
        # Le rampe: l'altezza di ogni cella sotto una rampa, lungo il suo verso (sale verso il -z del pezzo).
        self.rampe = {}
        self.chiuse = set()
        for pezzo, x, y, z, g, _ in self.copie:
            p = PEZZI.get(pezzo, {})
            if 'ramp' in p:
                r = p['ramp']
                a, b, c, e = scatola(r, g, x, z)
                for i in range(math.floor(a), math.ceil(c)):
                    for k in range(math.floor(b), math.ceil(e)):
                        lx, lz = gira(i + 0.5 - x, k + 0.5 - z, -g)
                        if r[0] <= lx <= r[3] and r[2] <= lz <= r[5]:
                            self.rampe[(i, k)] = y + r[1] + (r[4] - r[1]) * (r[5] - lz) / (r[5] - r[2])
            elif p.get('blocksWalk', True) and 'boxes' in p:
                for box in p['boxes']:
                    a, b, c, e = scatola(box, g, x, z)
                    for i in range(math.floor(a), math.ceil(c)):
                        for k in range(math.floor(b), math.ceil(e)):
                            if a <= i + 0.5 <= c and b <= k + 0.5 <= e:
                                self.chiuse.add((i, k, y + box[1], y + box[4]))

    def altezza(self, i, k):
        """Dove si cammina nella cella, in metri, o None."""
        if (i, k) in self.rampe:
            h = self.rampe[(i, k)]
        elif self.tipo.get((i, k)) in ('pavimento', 'verde'):
            h = self.piano[(i, k)]
        else:
            return None
        for ci, ck, y0, y1 in self.chiuse_in(i, k):
            if y0 < h + ALTEZZA and y1 > h + 0.3:
                return None
        return h

    def chiuse_in(self, i, k):
        if not hasattr(self, '_chiuse'):
            self._chiuse = {}
            for ci, ck, y0, y1 in self.chiuse:
                self._chiuse.setdefault((ci, ck), []).append((ci, ck, y0, y1))
        return self._chiuse.get((i, k), [])

    def strada(self, da, a):
        """Il percorso più corto da `da` ad `a` (celle), coi metri; None se non si arriva."""
        dist, prima = {da: 0.0}, {}
        coda = [(0.0, da)]
        while coda:
            d, (i, k) = heapq.heappop(coda)
            if (i, k) == a:
                break
            if d > dist[(i, k)]:
                continue
            h = self.altezza(i, k)
            for di, dk in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
                v = (i + di, k + dk)
                hv = self.altezza(*v)
                if hv is None or abs(hv - h) > SALTO:
                    continue
                if di and dk and (self.altezza(i + di, k) is None or self.altezza(i, k + dk) is None):
                    continue
                nd = d + math.hypot(di, dk, hv - h)
                if nd < dist.get(v, 1e9):
                    dist[v], prima[v] = nd, (i, k)
                    heapq.heappush(coda, (nd, v))
        self.raggiunte = dist
        if a not in dist:
            return None, None
        celle = [a]
        while celle[-1] != da:
            celle.append(prima[celle[-1]])
        return celle[::-1], dist[a]


def tono(q, alto):
    return TONI[min(len(TONI) - 1, int(round(q / max(alto, 1) * (len(TONI) - 1))))]


def colore_colonna(L, x, z, alto_max):
    t = L.tipo.get((x, z))
    if t == 'acqua':
        return '#3d7fc4'
    if t == 'bordo':
        return '#3a363d'
    if t == 'edificio':
        return '#8a5a3c'
    if t == 'verde':
        return '#5e9a4e'
    if t == 'pavimento':
        return tono(L.piano[(x, z)], alto_max)
    return '#1b191d'


def righe_svg(colori, larga, lunga, px, ox, oy):
    """I rettangoli di una pianta, una riga alla volta, uniti dove il colore non cambia."""
    out = []
    for z in range(lunga):
        x = 0
        while x < larga:
            c = colori.get((x, z))
            fine = x
            while fine + 1 < larga and colori.get((fine + 1, z)) == c:
                fine += 1
            if c:
                out.append(f'<rect x="{ox + x * px}" y="{oy + z * px}" width="{(fine - x + 1) * px}" height="{px}" fill="{c}"/>')
            x = fine + 1
    return out


def pianta(L, strada, alto_max):
    m = 24
    w, h = L.larga * PX + 2 * m, L.lunga * PX + 2 * m
    colori = {(x, z): colore_colonna(L, x, z, alto_max) for x in range(L.larga) for z in range(L.lunga)}
    out = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" '
           f'aria-label="La pianta dall\'alto, il nord in alto"><rect width="{w}" height="{h}" fill="#141216"/>']
    out += righe_svg(colori, L.larga, L.lunga, PX, m, m)
    # Le scalinate: righe trasversali sulle celle delle rampe.
    for (i, k) in L.rampe:
        out.append(f'<rect x="{m + i * PX}" y="{m + k * PX}" width="{PX}" height="{PX}" fill="#efe3c8"/>'
                   f'<line x1="{m + i * PX}" y1="{m + k * PX + 1}" x2="{m + (i + 1) * PX}" y2="{m + k * PX + 1}" stroke="#7a6a50" stroke-width="1"/>')
    for pezzo, x, y, z, g, _ in L.copie:
        p = PEZZI.get(pezzo, {})
        if pezzo.startswith('parapetto'):
            a, b, c, e = scatola(p['boxes'][0], g, x, z)
            out.append(f'<rect x="{m + a * PX:.1f}" y="{m + b * PX:.1f}" width="{(c - a) * PX:.1f}" height="{(e - b) * PX:.1f}" fill="#f6f1e6"/>')
        elif pezzo.startswith('montagna') or pezzo.startswith('cascata'):
            for box in p.get('boxes', []):
                a, b, c, e = scatola(box, g, x, z)
                fondo = '#cfe6ff' if pezzo.startswith('cascata') else '#56525b'
                out.append(f'<rect x="{m + a * PX:.1f}" y="{m + b * PX:.1f}" width="{(c - a) * PX:.1f}" height="{(e - b) * PX:.1f}" '
                           f'fill="{fondo}" stroke="#2c2a2f" stroke-width="1"/>')
        elif pezzo.startswith('albero') or pezzo.startswith('palma'):
            out.append(f'<circle cx="{m + x * PX:.1f}" cy="{m + z * PX:.1f}" r="{PX * 1.1:.1f}" fill="#2f7a3a" stroke="#1d4f25"/>')
        elif pezzo.startswith('torcia') or pezzo.startswith('braciere'):
            out.append(f'<circle cx="{m + x * PX:.1f}" cy="{m + z * PX:.1f}" r="{PX * 0.5:.1f}" fill="#ff9a3c" stroke="#7a3a10"/>')
        elif pezzo in ('fontana', 'portale', 'pontile'):
            for box in p.get('boxes', [[-1, 0, -1, 1, 1, 1]])[:1] if pezzo != 'fontana' else [[-2.5, 0, -2.5, 2.5, 1, 2.5]]:
                a, b, c, e = scatola(box if pezzo != 'portale' else [-2, 0, -0.7, 2, 4, 0.7], g, x, z)
                fondo = {'fontana': '#9fd3ff', 'portale': '#8a3cc8', 'pontile': '#b07a40'}[pezzo]
                forma = 'ellipse' if pezzo == 'fontana' else 'rect'
                if forma == 'ellipse':
                    out.append(f'<ellipse cx="{m + x * PX:.1f}" cy="{m + z * PX:.1f}" rx="{2.5 * PX}" ry="{2.5 * PX}" fill="{fondo}" stroke="#2a5a80"/>')
                else:
                    out.append(f'<rect x="{m + a * PX:.1f}" y="{m + b * PX:.1f}" width="{(c - a) * PX:.1f}" height="{(e - b) * PX:.1f}" fill="{fondo}"/>')
    # Le zone, numerate.
    for n, tipo, x0, z0, x1, z1, *_ in L.zone:
        tratto = ' stroke-dasharray="5 3"' if tipo == 'posto' else ''
        out.append(f'<rect x="{m + x0 * PX}" y="{m + z0 * PX}" width="{(x1 - x0 + 1) * PX}" height="{(z1 - z0 + 1) * PX}" fill="none" '
                   f'stroke="{COLORI_ZONA.get(tipo, "#fff")}" stroke-width="2"{tratto}/>')
    if strada:
        punti = ' '.join(f'{m + (i + 0.5) * PX:.1f},{m + (k + 0.5) * PX:.1f}' for i, k in strada)
        out.append(f'<polyline points="{punti}" fill="none" stroke="#ff3d6e" stroke-width="3" stroke-linejoin="round" opacity="0.9"/>')
    for n, tipo, x0, z0, x1, z1, *_ in L.zone:
        cx, cz = m + (x0 + x1 + 1) / 2 * PX, m + (z0 + z1 + 1) / 2 * PX
        out.append(f'<circle cx="{cx:.1f}" cy="{cz:.1f}" r="10" fill="#141216" stroke="{COLORI_ZONA.get(tipo, "#fff")}" stroke-width="2"/>'
                   f'<text x="{cx:.1f}" y="{cz + 4:.1f}" font-size="11" text-anchor="middle" fill="#fff" font-family="sans-serif">{n}</text>')
    for parole, _ in L.marcatori:
        if parole[0] in ('inizio', 'portale', 'mercante', 'uscita'):
            i, k = int(parole[2 if parole[0] == 'uscita' else 1]), int(parole[4 if parole[0] == 'uscita' else 3])
            colore = {'inizio': '#3cc85a', 'portale': '#c070ff', 'mercante': '#ffd23c', 'uscita': '#3c78ff'}[parole[0]]
            out.append(f'<rect x="{m + i * PX - 1}" y="{m + k * PX - 1}" width="{PX + 2}" height="{PX + 2}" fill="{colore}" stroke="#fff"/>')
    # La scala e il nord.
    out.append(f'<line x1="{m}" y1="{h - 8}" x2="{m + 10 * PX}" y2="{h - 8}" stroke="#eee" stroke-width="2"/>'
               f'<text x="{m + 10 * PX + 6}" y="{h - 4}" font-size="11" fill="#eee" font-family="sans-serif">10 m</text>'
               f'<text x="{w - m}" y="{m - 8}" font-size="12" fill="#eee" text-anchor="end" font-family="sans-serif">nord ↑ (la montagna)</text>')
    out.append('</svg>')
    return '\n'.join(out)


def prospetto(L, alto_max):
    """La vista dal fondo: da sud, le colonne dietro prima, quelle davanti le coprono."""
    m = 24
    w, h = L.larga * PX + 2 * m, (L.strati + 2) * PX + 2 * m
    base = h - m
    out = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" '
           f'aria-label="La vista dal fondo, da sud verso la montagna"><rect width="{w}" height="{h}" fill="#20304a"/>']
    for z in range(L.lunga):
        x = 0
        while x < L.larga:
            def chiave(i):
                t = L.tipo.get((i, z))
                cima = L.sopra.get((i, z), 0) if t in ('edificio', 'bordo') else L.piano.get((i, z), 0)
                return cima, colore_colonna(L, i, z, alto_max)
            k = chiave(x)
            fine = x
            while fine + 1 < L.larga and chiave(fine + 1) == k:
                fine += 1
            cima, c = k
            y = base - (cima + 1) * PX
            out.append(f'<rect x="{m + x * PX}" y="{y}" width="{(fine - x + 1) * PX}" height="{base - y}" fill="{c}" stroke="#00000022"/>')
            x = fine + 1
        for pezzo, cx, cy, cz, g, _ in L.copie:
            if int(cz) == z and (pezzo.startswith('montagna') or pezzo.startswith('cascata') or pezzo.startswith('albero') or pezzo == 'portale'):
                box = PEZZI[pezzo].get('boxes', [[-1, 0, -1, 1, 3, 1]])[0]
                if pezzo.startswith('albero'):
                    box = [-1.2, 0, 0, 1.2, 4, 0]
                if pezzo == 'portale':
                    box = [-2, 0, 0, 2, 4, 0]
                a, _, c, _ = scatola(box, g, cx, cz)
                fondo = {'montagna': '#56525b', 'cascata': '#cfe6ff', 'albero': '#2f7a3a', 'portale': '#8a3cc8'}[pezzo.split('_')[0]]
                out.append(f'<rect x="{m + a * PX:.1f}" y="{base - (cy + box[4]) * PX:.1f}" width="{(c - a) * PX:.1f}" '
                           f'height="{(box[4] - box[1]) * PX:.1f}" fill="{fondo}" opacity="0.95"/>')
    out.append(f'<text x="{m}" y="{m - 6}" font-size="12" fill="#eee" font-family="sans-serif">ovest</text>'
               f'<text x="{w - m}" y="{m - 6}" font-size="12" fill="#eee" text-anchor="end" font-family="sans-serif">est</text></svg>')
    return '\n'.join(out)


def sezione(L, x, alto_max):
    """Il taglio della colonna x, da sud (a sinistra) a nord (a destra); dietro, in grigio, la sagoma più alta di tutte le colonne."""
    m = 24
    w, h = L.lunga * PX + 2 * m, (L.strati + 2) * PX + 2 * m
    base = h - m
    X = lambda z: m + (L.lunga - 1 - z) * PX
    out = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" '
           f'aria-label="La sezione alla colonna {x}"><rect width="{w}" height="{h}" fill="#20304a"/>']
    for z in range(L.lunga):
        alta = max((L.sopra.get((i, z), 0) for i in range(L.larga)), default=0)
        out.append(f'<rect x="{X(z)}" y="{base - (alta + 1) * PX}" width="{PX}" height="{(alta + 1) * PX}" fill="#3b4558"/>')
    for z in range(L.lunga):
        for s, p in L.colonne.get((x, z), []):
            if p.startswith(ACQUA):
                c = '#3d7fc4'
            elif p.startswith('muro'):
                c = '#8a5a3c'
            elif p.startswith(PAVIMENTI):
                c = '#5e9a4e' if p.startswith('terreno') and s > 0 else tono(s, alto_max)
            else:
                c = '#6c6156' if L.tipo.get((x, z)) != 'bordo' else '#3a363d'
            out.append(f'<rect x="{X(z)}" y="{base - (s + 1) * PX}" width="{PX}" height="{PX}" fill="{c}"/>')
    for pezzo, cx, cy, cz, g, _ in L.copie:
        p = PEZZI.get(pezzo, {})
        if 'ramp' in p:
            r = p['ramp']
            a, b, c, e = scatola(r, g, cx, cz)
            if a <= x + 0.5 <= c:
                # Sale verso nord: in basso a sud (z grande), in alto a nord.
                pts = [(X(e - 1) + PX, base - (cy + 1) * PX), (X(b), base - (cy + r[4] + 1) * PX), (X(b), base - (cy + 1) * PX)]
                out.append('<polygon points="' + ' '.join(f'{u:.1f},{v:.1f}' for u, v in pts) + '" fill="#efe3c8" stroke="#7a6a50"/>')
        elif pezzo.startswith(('montagna', 'cascata', 'portale', 'albero', 'torcia')):
            box = p.get('boxes', [[-1, 0, -1, 1, 1, 1]])[0]
            if pezzo.startswith('albero'):
                box = [-1.2, 0, -1.2, 1.2, 4, 1.2]
            if pezzo == 'portale':
                box = [-2, 0, -0.7, 2, 4, 0.7]
            a, b, c, e = scatola(box, g, cx, cz)
            if a <= x + 0.5 <= c:
                fondo = {'montagna': '#56525b', 'cascata': '#cfe6ff', 'albero': '#2f7a3a', 'portale': '#8a3cc8', 'torcia': '#ff9a3c'}[pezzo.split('_')[0]]
                out.append(f'<rect x="{X(e - 0.5) + PX / 2:.1f}" y="{base - (cy + box[4] + 1) * PX:.1f}" width="{(e - b) * PX:.1f}" '
                           f'height="{(box[4] - box[1]) * PX:.1f}" fill="{fondo}"/>')
    # Una persona alta 1,8 m, per la misura, sulla piazza in fondo.
    zp = max((z for z in range(L.lunga) if L.tipo.get((x, z)) in ('pavimento', 'verde')), default=L.lunga - 12)
    hp = L.piano.get((x, zp), 0)
    out.append(f'<rect x="{X(zp) + 2}" y="{base - (hp + 1) * PX - 1.8 * PX:.1f}" width="{PX * 0.5:.1f}" height="{1.8 * PX:.1f}" fill="#ff3d6e"/>')
    out.append(f'<text x="{m}" y="{m - 6}" font-size="12" fill="#eee" font-family="sans-serif">sud (il fondo)</text>'
               f'<text x="{w - m}" y="{m - 6}" font-size="12" fill="#eee" text-anchor="end" font-family="sans-serif">nord (la montagna)</text>')
    for q in range(0, alto_max + 1, 3):
        y = base - (q + 1) * PX
        out.append(f'<text x="{w - 4}" y="{y + 4}" font-size="10" fill="#9fb0c8" text-anchor="end" font-family="sans-serif">+{q}</text>')
    out.append('</svg>')
    return '\n'.join(out)


def profilo(L, strada):
    """La quota lungo il percorso, coi metri."""
    m, sx, sy = 36, 3.0, 10.0
    lungo, punti, d = 0.0, [], 0.0
    for j, (i, k) in enumerate(strada):
        if j:
            pi, pk = strada[j - 1]
            d += math.hypot(i - pi, k - pk)
        punti.append((d, L.altezza(i, k)))
    lungo = d
    alto = max(h for _, h in punti)
    w, h = int(lungo * sx) + 2 * m, int(alto * sy) + 2 * m + 20
    base = h - m
    out = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" '
           f'aria-label="Il profilo del percorso"><rect width="{w}" height="{h}" fill="#1d2027"/>']
    for q in range(0, int(alto) + 1, 3):
        y = base - q * sy
        out.append(f'<line x1="{m}" y1="{y}" x2="{w - m}" y2="{y}" stroke="#333a46"/>'
                   f'<text x="{m - 6}" y="{y + 4}" font-size="10" fill="#9fb0c8" text-anchor="end" font-family="sans-serif">+{q}</text>')
    for t in range(0, int(lungo) + 1, 25):
        out.append(f'<text x="{m + t * sx}" y="{base + 16}" font-size="10" fill="#9fb0c8" text-anchor="middle" font-family="sans-serif">{t} m</text>')
    out.append('<polyline points="' + ' '.join(f'{m + a * sx:.1f},{base - b * sy:.1f}' for a, b in punti) +
               '" fill="none" stroke="#ff3d6e" stroke-width="2.5"/>')
    out.append('</svg>')
    return '\n'.join(out), punti


def tappe(L, strada):
    """I metri del percorso su ogni quota (le scalinate contano con la quota da cui partono)."""
    per, d = {}, 0.0
    for j in range(1, len(strada)):
        (pi, pk), (i, k) = strada[j - 1], strada[j]
        q = int(L.altezza(pi, pk) // 3 * 3)
        per[q] = per.get(q, 0.0) + math.hypot(i - pi, k - pk)
    return per


def main(argv):
    percorso, pagina = argv[:2]
    relativo = os.path.relpath(os.path.abspath(percorso), RADICE).replace(os.sep, '/')
    L = Luogo(percorso)
    errori = []
    for c, (p, n) in L.legenda.items():
        if p not in PEZZI:
            errori.append(f'{relativo}:{n} · il pezzo {p} non è nel catalogo')
    for pezzo, *_, n in L.copie:
        if pezzo not in PEZZI:
            errori.append(f'{relativo}:{n} · il pezzo {pezzo} non è nel catalogo')
    for parole, n in L.marcatori:
        if parole[0] not in MARCATORI:
            errori.append(f'{relativo}:{n} · marcatore sconosciuto {parole[0]}')
    uscita = next((p for p, _ in L.marcatori if p[0] == 'uscita'), None)
    portale = next((p for p, _ in L.marcatori if p[0] == 'portale'), None)
    inizio = next((p for p, _ in L.marcatori if p[0] == 'inizio'), None)
    # La prima cella dentro il luogo, accanto alla prima cella dell'uscita.
    if uscita:
        ux, uz = int(uscita[2]), int(uscita[4])
        da = {'sud': (ux + 1, uz - 1), 'nord': (ux + 1, uz + 1), 'ovest': (ux + 1, uz + 1), 'est': (ux - 1, uz + 1)}[uscita[1]]
    else:
        da = (int(inizio[1]), int(inizio[3]))
    a = (int(portale[1]), int(portale[3]))
    strada, metri = L.strada(da, a)
    raggiunte = L.raggiunte
    alto_max = max(L.piano.get(c, 0) for c in L.piano if L.tipo.get(c) in ('pavimento', 'verde'))
    if strada is None:
        errori.append(f'{relativo} · dal punto {da} il portale {a} non si raggiunge')
    da_inizio = L.strada((int(inizio[1]), int(inizio[3])), a)[1] if inizio else None
    L.strada(da, (-1, -1))
    tutte = L.raggiunte
    for n, tipo, x0, z0, x1, z1, _, nome, _ in L.zone:
        if tipo in APERTE and not any((i, k) in tutte for i in range(x0, x1 + 1) for k in range(z0, z1 + 1)):
            errori.append(f'{relativo} · la zona {n} ({nome}) non si raggiunge dall’uscita')
    for e in errori:
        print(e)
    figure = [('La pianta dall\'alto, il nord in alto: i colori della pietra schiariscono salendo; in rosa il percorso più corto dall\'uscita '
               '(la prima del file) all\'altare; i numeri sono le zone (tabella sotto).', pianta(L, strada, alto_max)),
              ('La vista dal fondo: il prospetto da sud, come la si vede dal fondo (le colonne davanti coprono quelle dietro; '
               'il verde scuro sono le palme, il viola il portale).', prospetto(L, alto_max))]
    for x, nome in L.sezioni:
        figure.append((f'Sezione di lato alla colonna x = {x}: {nome}. Da sud (a sinistra) a nord; in grigio dietro, la sagoma più alta '
                       f'della città; in rosa una persona di 1,8 m.', sezione(L, x, alto_max)))
    if strada:
        svg, _ = profilo(L, strada)
        figure.append(('Il profilo del percorso dall’uscita all’altare: i metri camminati e la quota.', svg))
    tempo = lambda v: f'{metri / v:.0f} s' if metri else '—'
    righe_tappe = ''
    if strada:
        for q, d in sorted(tappe(L, strada).items()):
            righe_tappe += f'<tr><td>+{q} m</td><td>{d:.0f} m</td></tr>'
    zone = ''.join(f'<tr><td>{n}</td><td>{html.escape(tipo)}</td><td>+{L.piano.get((x0, z0), L.piano.get((x1, z1), 0))} m</td>'
                   f'<td>{x1 - x0 + 1} × {z1 - z0 + 1} m</td><td><b>{html.escape(nome)}</b></td><td>{html.escape(nota)}</td></tr>'
                   for n, tipo, x0, z0, x1, z1, _, nome, nota in L.zone)
    serve = ''.join(f'<li>{html.escape(s)}</li>' for s in L.serve)
    domande = ''.join(f'<li>{html.escape(d[0])}<br><i>{html.escape(d[1] if len(d) > 1 else "")}</i></li>' for d in L.domande)
    nota = ''.join(f'<p>{html.escape(c)}</p>' for c in L.commenti if c and c.split()[0] not in ('zona', 'serve', 'domanda', 'sezione', 'deciso'))
    deciso = ''.join(f'<li>{html.escape(d)}</li>' for d in L.deciso)
    corpo = ''.join(f'<figure>{svg}<figcaption>{html.escape(t)}</figcaption></figure>' for t, svg in figure)
    titolo = f'{L.testa["nome"][0]}: la pianta a quote'
    testo = f'''<!doctype html>
<html lang="it"><head><meta charset="utf-8"><title>{html.escape(titolo)}</title>
<style>
body{{font-family:system-ui,sans-serif;background:#15171c;color:#e8e6e1;margin:24px;max-width:1500px}}
h1{{font-size:21px}} h2{{font-size:16px;margin-top:28px}} p,li{{max-width:100ch;color:#cfcac0;line-height:1.45}} code{{color:#ffd28a}}
figure{{margin:0 0 22px 0}} figure svg{{max-width:100%;height:auto;border:1px solid #333}} figcaption{{font-size:13px;color:#bdb5a8;max-width:100ch}}
table{{border-collapse:collapse;font-size:13px}} td,th{{border-bottom:1px solid #333;padding:4px 8px;text-align:left;vertical-align:top}}
</style></head><body>
<h1>{html.escape(titolo)}</h1>
<p>Dal file <code>{html.escape(relativo)}</code>: {L.larga} × {L.lunga} m, {L.strati} strati, {len(L.copie)} copie.</p>
{nota}
<p><b>Il percorso dall’uscita all’altare:</b> {f"{metri:.0f} m, circa {tempo(PASSO['moveSpeed'])} a passo e {tempo(PASSO['runSpeed'])} di corsa" if metri else "non si arriva"}
{f"; dalla locanda (inizio) {da_inizio:.0f} m" if da_inizio else ""}.</p>
{corpo}
<h2>Metri del percorso per quota</h2><table><tr><th>Quota</th><th>Metri</th></tr>{righe_tappe}</table>
<h2>Le zone</h2><table><tr><th>#</th><th>Tipo</th><th>Quota</th><th>Misura</th><th>Nome</th><th>Nota</th></tr>{zone}</table>
<h2>I pezzi babilonesi che servono (SNZ-357)</h2><ul>{serve}</ul>
{f"<h2>Già deciso dalla persona</h2><ul>{deciso}</ul>" if deciso else ""}
<h2>Domande per la persona</h2><ol>{domande}</ol>
<h2>Controlli</h2><p>{"Nessun errore: ogni pezzo è nel catalogo, i marcatori sono noti, ogni zona aperta si raggiunge dall’uscita." if not errori else "<br>".join(html.escape(e) for e in errori)}</p>
<p>La scrive <code>prova/anteprima_quote.py</code> dal file del luogo.</p>
</body></html>
'''
    with open(pagina, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo)
    print(f'{relativo}: percorso {metri:.0f} m' if metri else f'{relativo}: nessun percorso', f'pagina {os.path.basename(pagina)} ({len(testo) // 1024} KB)')
    return 1 if errori else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
