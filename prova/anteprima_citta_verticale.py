"""L'anteprima di un luogo a più quote per una proposta di design (SNZ-310): ricavata dal .livello, in un HTML statico con gli SVG
in linea, in mockups/proposte/<chiave>.html. Nessuno script e nessuna risorsa esterna; il file d'origine si nomina col percorso
relativo al repository. Viene da prova/anteprima_livello.py (SNZ-33), con le quote:

- la pianta vista dall'alto, ogni colonna col colore della sua quota (la roccia grigia, più chiara più è alta), gli edifici col loro
  nome e la loro quota, le scatole delle copie (scalinate, parapetti, case, lanterne…), i marcatori e le scritte `// zona x z testo`;
- le sezioni nord-sud lungo le colonne chieste: celle, edifici e copie tagliati da quella colonna, con le quote;
- la vista dal fondo: tutto il luogo visto da sud, dal più lontano al più vicino, i lontani più chiari.

    python prova/anteprima_citta_verticale.py <file.livello> <chiave> [titolo] [--sezioni x,x,…]
"""
import html
import json
import os
import sys

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PX = 8            # pixel per metro nella pianta
PS = 6            # pixel per metro nelle sezioni
VS = 12           # pixel per metro nella vista dal fondo

TERRA = {'terreno_erba': '#86a356', 'terreno_terra': '#a7845a', 'sentiero': '#cdb07a'}
ACQUA = '#3f78ad'
QUOTE = ['#f1e2b3', '#e2bd72', '#c98f4f', '#a9b8d8', '#d4a5e0', '#e8e8e8']   # le quote calpestabili, da +1 in su, ogni 3 m un tono
FAMIGLIE = [  # (inizio del nome, colore, nome nella legenda)
    ('scalinata', '#f0d48a', 'scalinate e rampe'), ('rampa', '#f0d48a', 'scalinate e rampe'), ('muro_ala', '#7b6a5e', 'muri d\'ala'),
    ('parapetto', '#3b2f2a', 'parapetti'), ('cascata', '#7fb3d8', 'cascata'), ('pontile', '#9a6b3c', 'pontile'),
    ('portale', '#b07cff', 'portale (altare)'), ('casa_schiera', '#c46a4a', 'case'), ('torre', '#8a4b3a', 'torre'),
    ('fontana', '#9fd0f0', 'fontana'), ('lanterna', '#ffcf5a', 'lanterne e fuochi'), ('torcia', '#ffcf5a', 'lanterne e fuochi'),
]
MARCATORI = {'portale': ('#b07cff', 'portale'), 'inizio': ('#3ccf5a', 'inizio'), 'mercante': ('#ffb347', 'mercante'),
             'uscita': ('#3a8ee8', 'uscita')}


def leggi(percorso):
    testa, legenda, strati, copie, edifici, marcatori, zone = {}, {}, {}, [], [], [], []
    parte, strato = None, None
    for grezza in open(percorso, encoding='utf-8'):
        if grezza.startswith('// zona '):
            p = grezza[8:].split(None, 2)
            zone.append((float(p[0]), float(p[1]), p[2].strip()))
        riga = grezza.split('//')[0].rstrip()
        if not riga.strip():
            continue
        parole = riga.split()
        if parole[0] in ('legenda', 'copie', 'marcatori', 'semina', 'edifici', 'giri'):
            parte = parole[0]
        elif parole[0] == 'strato':
            parte, strato = 'strato', int(parole[1])
            strati[strato] = []
        elif parte is None:
            testa[parole[0]] = parole[1:]
        elif parte == 'legenda':
            legenda[parole[0]] = parole[1]
        elif parte == 'strato':
            strati[strato].append(riga.strip())
        elif parte == 'copie':
            copie.append((parole[0], float(parole[1]), float(parole[2]), float(parole[3]), float(parole[4]),
                          float(parole[parole.index('scala') + 1]) if 'scala' in parole else 1.0))
        elif parte == 'edifici':
            quota = int(parole[parole.index('quota') + 1]) if 'quota' in parole else 0
            edifici.append((parole[0], int(parole[1]), int(parole[2]), int(parole[3]), quota))
        elif parte == 'marcatori':
            voce = parole[0]
            nums = parole[2:5] if voce == 'uscita' else parole[1:4]
            marcatori.append((voce, int(nums[0]), int(nums[1]), int(nums[2])))
    return testa, legenda, strati, copie, edifici, marcatori, zone


def misure_edificio(nome):
    for cartella, _, file in os.walk(os.path.join(RADICE, 'gioco', 'livelli')):
        for f in file:
            if f == nome + '.livello':
                for riga in open(os.path.join(cartella, f), encoding='utf-8'):
                    if riga.startswith('dimensioni'):
                        return tuple(int(v) for v in riga.split()[1:4])
    return (1, 1, 1)


def scatole(voce, x, y, z, gradi, scala):
    """Le scatole di una copia nel luogo: (x0, y0, z0, x1, y1, z1), girate al quarto più vicino come fa il gioco."""
    quarto = round(gradi / 90) % 4
    fuori = []
    for x0, y0, z0, x1, y1, z1 in voce.get('boxes', [[-0.5, 0, -0.5, 0.5, 1, 0.5]]):
        angoli = []
        for a, b in ((x0, z0), (x1, z1)):
            a, b = a * scala, b * scala
            for _ in range(quarto):
                a, b = b, -a
            angoli.append((a, b))
        (a0, b0), (a1, b1) = angoli
        fuori.append((x + min(a0, a1), y + y0 * scala, z + min(b0, b1), x + max(a0, a1), y + y1 * scala, z + max(b0, b1)))
    if 'ramp' in voce:
        x0, y0, z0, x1, y1, z1 = voce['ramp']
        angoli = []
        for a, b in ((x0, z0), (x1, z1)):
            for _ in range(quarto):
                a, b = b, -a
            angoli.append((a, b))
        (a0, b0), (a1, b1) = angoli
        fuori.append((x + min(a0, a1), y + y0, z + min(b0, b1), x + max(a0, a1), y + y1, z + max(b0, b1)))
    return fuori


def scurisci(colore, quanto):
    r, g, b = (int(colore[i:i + 2], 16) for i in (1, 3, 5))
    if quanto >= 0:
        r, g, b = (int(c + (235 - c) * quanto) for c in (r, g, b))
    else:
        r, g, b = (int(c * (1 + quanto)) for c in (r, g, b))
    return f'#{r:02x}{g:02x}{b:02x}'


def colonne(legenda, strati, lx, lz):
    """Per ogni colonna (x, z): (strato più alto pieno, pezzo, tipo), il tipo 'roccia', 'acqua', 'terra' o 'passo'."""
    cima = {}
    for s in sorted(strati):
        for z, riga in enumerate(strati[s]):
            for x, c in enumerate(riga):
                if c != '.':
                    cima[(x, z)] = (s, legenda[c])
    tipi = {}
    for (x, z), (s, pezzo) in cima.items():
        if pezzo == 'contenimento':
            tipo = 'roccia'
        elif pezzo.startswith('laghetto') and pezzo not in ('laghetto_riva', 'laghetto_riva_sassi', 'laghetto_angolo', 'laghetto_punta'):
            tipo = 'acqua'
        elif s == 0:
            tipo = 'terra'
        else:
            tipo = 'passo'
        tipi[(x, z)] = (s, pezzo, tipo)
    return tipi


def colore_colonna(s, pezzo, tipo):
    if tipo == 'roccia':
        return scurisci('#5d5862', min(s / 40, 0.35))
    if tipo == 'acqua':
        return ACQUA
    if tipo == 'terra':
        return TERRA.get(pezzo, '#8fb3d0' if pezzo.startswith('laghetto') else '#8a8a8a')
    return QUOTE[min((s - 1) // 3, len(QUOTE) - 1)]


def scritta(x, y, testo, misura=12, colore='#ffffff', ancora='middle'):
    t = html.escape(testo)
    return (f'<text x="{x:.1f}" y="{y:.1f}" font-size="{misura}" text-anchor="{ancora}" fill="{colore}" stroke="#1b1b1b" '
            f'stroke-width="3" paint-order="stroke" font-family="sans-serif">{t}</text>')


def pianta(dati, pezzi):
    testa, legenda, strati, copie, edifici, marcatori, zone = dati
    lx, _, lz = (int(v) for v in testa['dimensioni'][:3])
    tipi = colonne(legenda, strati, lx, lz)
    w, h = lx * PX, lz * PX
    svg = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" aria-label="Pianta dall\'alto di {html.escape(testa["nome"][0])}">',
           f'<rect width="{w}" height="{h}" fill="#2b2b2b"/>']
    for z in range(lz):  # a strisce dello stesso colore
        x = 0
        while x < lx:
            colore = colore_colonna(*tipi[(x, z)]) if (x, z) in tipi else None
            fine = x + 1
            while fine < lx and (fine, z) in tipi and colore_colonna(*tipi[(fine, z)]) == colore:
                fine += 1
            if colore:
                svg.append(f'<rect x="{x * PX}" y="{z * PX}" width="{(fine - x) * PX}" height="{PX}" fill="{colore}"/>')
            x = fine
    # i salti di quota: una riga scura dove la colonna accanto è più bassa
    for (x, z), (s, _, tipo) in tipi.items():
        for dx, dz in ((1, 0), (0, 1)):
            altro = tipi.get((x + dx, z + dz))
            if altro and altro[0] != s:
                if dx:
                    svg.append(f'<line x1="{(x + 1) * PX}" y1="{z * PX}" x2="{(x + 1) * PX}" y2="{(z + 1) * PX}" stroke="#1b1b1b" stroke-width="1"/>')
                else:
                    svg.append(f'<line x1="{x * PX}" y1="{(z + 1) * PX}" x2="{(x + 1) * PX}" y2="{(z + 1) * PX}" stroke="#1b1b1b" stroke-width="1"/>')
    for nome, x, z, gradi, quota in edifici:
        larghezza, strati_e, profondita = misure_edificio(nome)
        if gradi % 180:
            larghezza, profondita = profondita, larghezza
        svg.append(f'<rect x="{x * PX}" y="{z * PX}" width="{larghezza * PX}" height="{profondita * PX}" fill="#7a4f37" stroke="#2a1a12" stroke-width="2"/>')
        svg.append(scritta((x + larghezza / 2) * PX, (z + profondita / 2) * PX + 4, f'{nome} +{quota}', 11))
    usate = {}
    for pezzo, x, y, z, gradi, scala in copie:
        if pezzo not in pezzi:
            continue
        famiglia = next((f for f in FAMIGLIE if pezzo.startswith(f[0])), None)
        colore, nome = (famiglia[1], famiglia[2]) if famiglia else ('#d8d8d8', 'altri pezzi')
        usate[nome] = colore
        voce = pezzi[pezzo]
        caselle = scatole(voce, x, y, z, gradi, scala) if ('boxes' in voce or 'ramp' in voce) else [(x - 0.4, y, z - 0.4, x + 0.4, y + 1, z + 0.4)]
        for x0, _, z0, x1, _, z1 in caselle:
            svg.append(f'<rect x="{x0 * PX:.1f}" y="{z0 * PX:.1f}" width="{max(x1 - x0, 0.3) * PX:.1f}" height="{max(z1 - z0, 0.3) * PX:.1f}" fill="{colore}"/>')
        if pezzo.startswith(('scalinata', 'rampa')):
            # la freccia sale verso dove la scala arriva
            x0, _, z0, x1, _, z1 = caselle[-1]
            cx = (x0 + x1) / 2 * PX
            svg.append(f'<line x1="{cx:.1f}" y1="{(z1 - 0.6) * PX:.1f}" x2="{cx:.1f}" y2="{(z0 + 0.8) * PX:.1f}" stroke="#1b1b1b" stroke-width="2"/>'
                       f'<polygon points="{cx - 5:.1f},{(z0 + 1.6) * PX:.1f} {cx + 5:.1f},{(z0 + 1.6) * PX:.1f} {cx:.1f},{(z0 + 0.4) * PX:.1f}" fill="#1b1b1b"/>')
    for voce, x, s, z in marcatori:
        colore = MARCATORI.get(voce, ('#ffffff', voce))[0]
        svg.append(f'<circle cx="{(x + 0.5) * PX}" cy="{(z + 0.5) * PX}" r="6" fill="{colore}" stroke="#1b1b1b" stroke-width="1.5"/>')
    for x, z, testo in zone:
        svg.append(scritta(x * PX, z * PX, testo, 13, '#fff6d8'))
    svg.append(f'<g fill="#ffffff" font-family="sans-serif" font-size="14"><text x="{w - 26}" y="22">N</text>'
               f'<polygon points="{w - 21},28 {w - 15},44 {w - 27},44" fill="#ffffff"/></g>')
    svg.append('</svg>')
    quote = sorted({s for s, _, t in tipi.values() if t == 'passo'})
    return ''.join(svg), usate, quote


def tagli(dati, pezzi, colonna):
    """Che cosa taglia la colonna x = colonna: (z0, y0, z1, y1, colore), dal pavimento in su."""
    testa, legenda, strati, copie, edifici, _, _ = dati
    pezzi_taglio = []
    for s, righe in strati.items():
        for z, riga in enumerate(righe):
            c = riga[colonna] if colonna < len(riga) else '.'
            if c == '.':
                continue
            pezzo = legenda[c]
            tipo = 'acqua' if pezzo in ('laghetto', 'laghetto_basso') else ('roccia' if pezzo == 'contenimento' else 'passo')
            colore = {'acqua': ACQUA, 'roccia': '#5d5862', 'passo': '#cdb487'}[tipo]
            if s == 0 and pezzo in TERRA:
                colore = TERRA[pezzo]
            pezzi_taglio.append((z, s - 1, z + 1, s, colore))
    for nome, x, z, gradi, quota in edifici:
        larghezza, strati_e, profondita = misure_edificio(nome)
        if gradi % 180:
            larghezza, profondita = profondita, larghezza
        if x <= colonna < x + larghezza:
            pezzi_taglio.append((z + 1, quota, z + profondita - 1, quota + strati_e - 2, '#7a4f37'))
    for pezzo, x, y, z, gradi, scala in copie:
        if pezzo not in pezzi or pezzo.startswith('parapetto'):
            continue
        famiglia = next((f for f in FAMIGLIE if pezzo.startswith(f[0])), None)
        colore = famiglia[1] if famiglia else '#d8d8d8'
        voce = pezzi[pezzo]
        for x0, y0, z0, x1, y1, z1 in scatole(voce, x, y, z, gradi, scala):
            if x0 <= colonna + 0.5 <= x1:
                pezzi_taglio.append((z0, y0, z1, y1, colore))
    return pezzi_taglio


def sezione(dati, pezzi, colonna):
    testa = dati[0]
    _, ly, lz = (int(v) for v in testa['dimensioni'][:3])
    alto = ly + 2
    w, h = lz * PS + 40, alto * PS + 30
    base = alto * PS
    svg = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" aria-label="Sezione nord-sud lungo x = {colonna}">',
           f'<rect width="{w}" height="{h}" fill="#bcd3e6"/>']
    for quota in range(0, ly + 1, 3):
        y = base - quota * PS
        svg.append(f'<line x1="0" y1="{y}" x2="{lz * PS}" y2="{y}" stroke="#8aa3b8" stroke-width="1" stroke-dasharray="4 4"/>')
        svg.append(scritta(lz * PS + 4, y + 4, f'+{quota}', 11, '#1b1b1b', 'start').replace('stroke="#1b1b1b"', 'stroke="#bcd3e6"'))
    for z0, y0, z1, y1, colore in sorted(tagli(dati, pezzi, colonna), key=lambda t: t[4] == '#7a4f37'):
        svg.append(f'<rect x="{z0 * PS:.1f}" y="{base - y1 * PS:.1f}" width="{max(z1 - z0, 0.3) * PS:.1f}" height="{max(y1 - y0, 0.2) * PS:.1f}" fill="{colore}"/>')
    svg.append(scritta(6, h - 8, 'nord', 12, '#ffffff', 'start'))
    svg.append(scritta(lz * PS - 6, h - 8, 'sud', 12, '#ffffff', 'end'))
    svg.append('</svg>')
    return ''.join(svg)


def vista_dal_fondo(dati, pezzi):
    """Tutto il luogo visto da sud: si disegna da nord (lontano) a sud (vicino), i lontani più chiari."""
    testa, legenda, strati, copie, edifici, _, _ = dati
    lx, ly, lz = (int(v) for v in testa['dimensioni'][:3])
    tipi = colonne(legenda, strati, lx, lz)
    alto = ly + 2
    w, h = lx * VS, alto * VS + 10
    base = alto * VS
    forme = []  # (z vicino, x0, y0, x1, y1, colore)
    for z in range(lz - 1):  # il bordo sud, il più vicino, è tolto: coprirebbe tutto
        x = 0
        while x < lx:
            if (x, z) not in tipi:
                x += 1
                continue
            s, pezzo, tipo = tipi[(x, z)]
            fine = x + 1
            while fine < lx and (fine, z) in tipi and tipi[(fine, z)][0] == s and colore_colonna(*tipi[(fine, z)]) == colore_colonna(s, pezzo, tipo):
                fine += 1
            forme.append((z + 1, x, -1, fine, s, colore_colonna(s, pezzo, tipo)))
            x = fine
    for nome, x, z, gradi, quota in edifici:
        larghezza, strati_e, profondita = misure_edificio(nome)
        if gradi % 180:
            larghezza, profondita = profondita, larghezza
        forme.append((z + profondita - 0.5, x, quota, x + larghezza, quota + strati_e - 2, '#7a4f37'))
    for pezzo, x, y, z, gradi, scala in copie:
        if pezzo not in pezzi:
            continue
        famiglia = next((f for f in FAMIGLIE if pezzo.startswith(f[0])), None)
        colore = famiglia[1] if famiglia else '#d8d8d8'
        for x0, y0, z0, x1, y1, z1 in scatole(pezzi[pezzo], x, y, z, gradi, scala):
            forme.append((z1, x0, y0, x1, y1, colore))
    svg = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" aria-label="Vista dal fondo, da sud">',
           f'<rect width="{w}" height="{h}" fill="#bcd3e6"/>']
    for zv, x0, y0, x1, y1, colore in sorted(forme, key=lambda f: f[0]):
        lontano = max(0.0, 1 - zv / lz) * 0.45
        svg.append(f'<rect x="{x0 * VS:.1f}" y="{base - y1 * VS:.1f}" width="{max(x1 - x0, 0.3) * VS:.1f}" height="{max(y1 - y0, 0.2) * VS:.1f}" '
                   f'fill="{scurisci(colore, lontano)}"/>')
    svg.append(scritta(6, 16, 'ovest (il bordo sud è tolto)', 12, '#ffffff', 'start'))
    svg.append(scritta(w - 6, 16, 'est', 12, '#ffffff', 'end'))
    svg.append('</svg>')
    return ''.join(svg)


def anteprima(percorso, chiave, titolo, sezioni):
    pezzi = {p['id']: p for p in json.load(open(os.path.join(RADICE, 'gioco', 'dati', 'pezzi.json'), encoding='utf-8'))['entries']}
    dati = leggi(percorso)
    testa = dati[0]
    lx, ly, lz = (int(v) for v in testa['dimensioni'][:3])
    disegno, usate, quote = pianta(dati, pezzi)
    relativo = os.path.relpath(os.path.abspath(percorso), RADICE).replace(os.sep, '/')
    voci_quote = ''.join(f'<li><span class="q" style="background:{QUOTE[min((q - 1) // 3, len(QUOTE) - 1)]}"></span>+{q} m</li>' for q in quote)
    voci_altro = ''.join(f'<li><span class="q" style="background:{c}"></span>{html.escape(n)}</li>' for n, c in
                         [('a terra (prato, sentiero)', TERRA['terreno_erba']), ('acqua', ACQUA), ('roccia e parete', '#5d5862'),
                          ('edificio (segnaposto)', '#7a4f37')] + list(usate.items()))
    voci_marcatori = ''.join(f'<li><span class="q" style="background:{MARCATORI.get(v, ("#fff", v))[0]};border-radius:50%"></span>'
                             f'{html.escape(MARCATORI.get(v, ("", v))[1])} (+{s - 1} m)</li>' for v, _, s, _ in dati[5])
    note = [html.escape(r[2:].strip()) for r in open(percorso, encoding='utf-8') if r.startswith('//') and not r.startswith('// zona ')]
    tavole = ''.join(f'<h2>Sezione nord-sud lungo x = {c}</h2>\n{sezione(dati, pezzi, c)}\n' for c in sezioni)
    pagina = f'''<!DOCTYPE html>
<html lang="it">
<head>
<meta charset="utf-8">
<title>{html.escape(titolo)}</title>
<style>
body {{ font-family: sans-serif; background: #1f1f22; color: #eee; margin: 24px; }}
.pianta {{ display: flex; gap: 24px; align-items: flex-start; flex-wrap: wrap; }}
ul {{ list-style: none; padding: 0; margin: 0 0 16px 0; }}
li {{ display: flex; align-items: center; gap: 8px; margin: 3px 0; }}
.q {{ display: inline-block; width: 14px; height: 14px; border: 1px solid #111; }}
p.n {{ color: #bbb; max-width: 900px; }}
</style>
</head>
<body>
<h1>{html.escape(titolo)}</h1>
<p>Ricavata da <code>{html.escape(relativo)}</code>: {lx} × {lz} m in pianta, {ly} m d'altezza; nella pianta 1 m = {PX} px, il nord in alto.
Ogni colonna ha il colore della sua quota; le righe scure sono i salti di quota. Gli edifici e le copie sono quelli di oggi, segnaposto
dei pezzi nuovi.</p>
{''.join(f'<p class="n">{n}</p>' for n in note)}
<div class="pianta">
{disegno}
<div>
<h2>Quote calpestabili</h2><ul>{voci_quote}</ul>
<h2>Marcatori</h2><ul>{voci_marcatori}</ul>
<h2>Pianta</h2><ul>{voci_altro}</ul>
</div>
</div>
<h2>Vista dal fondo, da sud</h2>
{vista_dal_fondo(dati, pezzi)}
{tavole}
<p class="n">Scritta da prova/anteprima_citta_verticale.py: non si ritocca a mano.</p>
</body>
</html>
'''
    uscita = os.path.join(RADICE, 'mockups', 'proposte', chiave + '.html')
    with open(uscita, 'w', encoding='utf-8', newline='\n') as f:
        f.write(pagina)
    print(f'{os.path.relpath(uscita, RADICE)}: {len(pagina) // 1024} KB')


if __name__ == '__main__':
    argomenti = [a for a in sys.argv[1:] if not a.startswith('--sezioni')]
    scelte = next((a.split('=', 1)[1] for a in sys.argv[1:] if a.startswith('--sezioni=')), '38')
    anteprima(argomenti[0], argomenti[1], argomenti[2] if len(argomenti) > 2 else f'La pianta di {os.path.basename(argomenti[0])}',
              [int(c) for c in scelte.split(',')])
