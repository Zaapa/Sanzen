"""L'anteprima di un luogo per una proposta di design (SNZ-33): la pianta vista dall'alto, ricavata dal .livello, in un HTML statico
con l'SVG in linea, in mockups/proposte/<chiave>.html. Nessuno script e nessuna risorsa esterna; il file d'origine si nomina col
percorso relativo al repository.

Lo strato 0 coi colori del terreno e dell'acqua; delle copie a terra le scatole di gioco/dati/pezzi.json (girate al quarto più
vicino, come fa il gioco), colorate per famiglia; gli alberi come chiome; i marcatori come simboli, con la legenda e i conti.
Crinali e vette, fuori dalla pianta, non si disegnano.

    python prova/anteprima_livello.py <file.livello> <chiave> [titolo]
"""
import html
import json
import os
import sys

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PX = 4  # pixel per metro

TERRENO = {'terreno_erba': '#86a356', 'terreno_terra': '#a7845a', 'sentiero': '#cdb07a', 'laghetto': '#3f78ad', 'laghetto_basso': '#5b93c4'}
FAMIGLIE = [  # (inizio del nome, colore, nome nella legenda)
    ('cascata', '#7fb3d8', 'cascata'), ('montagna_porta', '#6b4a2c', 'portone nella roccia'), ('montagna', '#5d5862', 'montagna e creste'),
    ('portale', '#8e5bd1', 'portale'), ('torre_guardia', '#8a4b3a', 'torre di guardia'), ('palizzata', '#7a5230', 'palizzata'),
    ('fuoco_campo', '#e8782a', 'fuoco'), ('torcia', '#f2b134', 'torce'), ('tenda', '#d9c08f', 'tende'), ('pino', '#2f5d3a', 'pini'),
    ('albero', '#c0602f', 'alberi'), ('cespuglio', '#5f7f3a', 'cespugli'), ('roccia', '#8b8790', 'rocce e massi'), ('massi', '#8b8790', 'rocce e massi'),
    ('frana', '#8b8790', 'rocce e massi'), ('pontile', '#9a6b3c', 'pontile'), ('sassi_laghetto', '#8b8790', 'rocce e massi'),
]
NASCOSTI = ('crinale', 'vetta', 'canne', 'ninfee')
MARCATORI = {  # voce: (forma, colore, nome)
    'portale': ('rombo', '#b07cff', 'portale (arrivo e ritorno)'), 'inizio': ('tondo', '#3ccf5a', 'inizio'),
    'ingresso_dungeon': ('stella', '#ff3b3b', 'ingresso del dungeon'), 'nemico': ('triangolo', '#e0262b', 'nemico (goblin)'),
    'nodo_minerale': ('quadro', '#9fb3c8', 'nodo di minerale'), 'nodo_erba': ('croce', '#b8f06a', 'nodo d\'erba'),
    'distruttibile': ('quadro', '#c98a45', 'distruttibile'), 'uscita': ('tondo', '#3a8ee8', 'uscita'), 'bottino': ('tondo', '#f2d230', 'bottino'),
}


def leggi(percorso):
    testa, legenda, strati, copie, marcatori = {}, {}, {}, [], []
    parte, strato = None, None
    for riga in open(percorso, encoding='utf-8'):
        riga = riga.split('//')[0].rstrip()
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
        elif parte == 'marcatori':
            voce = parole[0]
            nums = [p for p in parole[1:] if p.lstrip('-').isdigit()]
            if voce == 'uscita':
                nums = parole[2:5]
            marcatori.append((voce, int(nums[0]), int(nums[2])))
    return testa, legenda, strati, copie, marcatori


def scatole(voce, x, z, gradi, scala):
    quarto = round(gradi / 90) % 4
    fuori = []
    for x0, y0, z0, x1, y1, z1 in voce.get('boxes', [[-0.5, 0, -0.5, 0.5, 1, 0.5]]):
        if y0 * scala >= 1.8:
            continue
        angoli = []
        for a, b in ((x0, z0), (x1, z1)):
            a, b = a * scala, b * scala
            for _ in range(quarto):
                a, b = b, -a
            angoli.append((a, b))
        (a0, b0), (a1, b1) = angoli
        fuori.append((x + min(a0, a1), z + min(b0, b1), x + max(a0, a1), z + max(b0, b1)))
    return fuori


def simbolo(forma, colore, cx, cy, r=5):
    bordo = 'stroke="#1b1b1b" stroke-width="1.2"'
    if forma == 'tondo':
        return f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="{r}" fill="{colore}" {bordo}/>'
    if forma == 'quadro':
        return f'<rect x="{cx - r:.1f}" y="{cy - r:.1f}" width="{2 * r}" height="{2 * r}" fill="{colore}" {bordo}/>'
    if forma == 'rombo':
        return f'<polygon points="{cx:.1f},{cy - r - 2:.1f} {cx + r + 2:.1f},{cy:.1f} {cx:.1f},{cy + r + 2:.1f} {cx - r - 2:.1f},{cy:.1f}" fill="{colore}" {bordo}/>'
    if forma == 'triangolo':
        return f'<polygon points="{cx:.1f},{cy - r - 1:.1f} {cx + r + 1:.1f},{cy + r:.1f} {cx - r - 1:.1f},{cy + r:.1f}" fill="{colore}" {bordo}/>'
    if forma == 'croce':
        return (f'<rect x="{cx - r:.1f}" y="{cy - 2:.1f}" width="{2 * r}" height="4" fill="{colore}" {bordo}/>'
                f'<rect x="{cx - 2:.1f}" y="{cy - r:.1f}" width="4" height="{2 * r}" fill="{colore}" {bordo}/>')
    punti = []  # stella
    import math
    for j in range(10):
        rr = (r + 4) if j % 2 == 0 else (r - 1)
        a = math.pi / 2 + j * math.pi / 5
        punti.append(f'{cx + rr * math.cos(a):.1f},{cy - rr * math.sin(a):.1f}')
    return f'<polygon points="{" ".join(punti)}" fill="{colore}" {bordo}/>'


def anteprima(percorso, chiave, titolo):
    pezzi = {p['id']: p for p in json.load(open(os.path.join(RADICE, 'gioco', 'dati', 'pezzi.json'), encoding='utf-8'))['entries']}
    testa, legenda, strati, copie, marcatori = leggi(percorso)
    lx, _, lz = (int(v) for v in testa['dimensioni'][:3])
    w, h = lx * PX, lz * PX
    svg = [f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" aria-label="Pianta di {html.escape(testa["nome"][0])}">',
           f'<rect width="{w}" height="{h}" fill="#3a3a3a"/>']
    for k, riga in enumerate(strati.get(0, [])):  # il terreno, a strisce dello stesso pezzo
        i = 0
        while i < len(riga):
            j = i
            while j < len(riga) and riga[j] == riga[i]:
                j += 1
            if riga[i] != '.':
                pezzo = legenda[riga[i]]
                colore = TERRENO.get(pezzo, '#79a6cf' if pezzo.startswith('laghetto') else '#777')
                svg.append(f'<rect x="{i * PX}" y="{k * PX}" width="{(j - i) * PX}" height="{PX}" fill="{colore}"/>')
            i = j
    usate = {}
    for pezzo, x, y, z, gradi, scala in copie:
        if y > 1 or pezzo.startswith(NASCOSTI) or pezzo not in pezzi:
            continue
        famiglia = next((f for f in FAMIGLIE if pezzo.startswith(f[0])), None)
        colore, nome = (famiglia[1], famiglia[2]) if famiglia else ('#b5b5b5', 'altri pezzi')
        usate[nome] = colore
        voce = pezzi[pezzo]
        if pezzo.startswith(('pino', 'albero')):
            r = max(voce.get('hides', 1.2), 1.0) * PX
            svg.append(f'<circle cx="{x * PX:.1f}" cy="{z * PX:.1f}" r="{r:.1f}" fill="{colore}" fill-opacity="0.85"/>')
            continue
        caselle = scatole(voce, x, z, gradi, scala) if 'boxes' in voce else [(x - 0.6, z - 0.6, x + 0.6, z + 0.6)]
        for x0, z0, x1, z1 in caselle:
            svg.append(f'<rect x="{x0 * PX:.1f}" y="{z0 * PX:.1f}" width="{max(x1 - x0, 0.25) * PX:.1f}" height="{max(z1 - z0, 0.25) * PX:.1f}" fill="{colore}"/>')
    conti = {}
    for voce, i, k in marcatori:
        forma, colore, _ = MARCATORI.get(voce, ('tondo', '#ffffff', voce))
        conti[voce] = conti.get(voce, 0) + 1
        svg.append(simbolo(forma, colore, (i + 0.5) * PX, (k + 0.5) * PX))
    svg.append(f'<g fill="#ffffff" font-family="sans-serif" font-size="14"><text x="{w - 26}" y="22">N</text>'
               f'<polygon points="{w - 21},28 {w - 15},44 {w - 27},44" fill="#ffffff"/></g>')
    svg.append('</svg>')

    relativo = os.path.relpath(os.path.abspath(percorso), RADICE).replace(os.sep, '/')
    voci_pezzi = ''.join(f'<li><span class="q" style="background:{c}"></span>{html.escape(n)}</li>' for n, c in usate.items())
    voci_terreno = ''.join(f'<li><span class="q" style="background:{c}"></span>{n}</li>' for n, c in
                           (('prato', TERRENO['terreno_erba']), ('terra', TERRENO['terreno_terra']), ('sentiero', TERRENO['sentiero']), ('acqua', TERRENO['laghetto'])))
    voci_marcatori = ''.join(
        f'<li><svg width="18" height="18" viewBox="0 0 18 18">{simbolo(MARCATORI.get(v, ("tondo", "#fff", v))[0], MARCATORI.get(v, ("tondo", "#fff", v))[1], 9, 9, 5)}</svg>'
        f'{html.escape(MARCATORI.get(v, ("", "", v))[2])}: {n}</li>' for v, n in conti.items())
    note = [html.escape(r[2:].strip()) for r in open(percorso, encoding='utf-8') if r.startswith('//')]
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
<p>Pianta vista dall'alto di <code>{html.escape(relativo)}</code>: {lx} × {lz} m, 1 m = {PX} px, il nord in alto. Le macchie sono ciò che sta a terra
(le scatole che fermano, come le conta il gioco); crinali, vette, erba e fiori sparsi non si vedono qui.</p>
{''.join(f'<p class="n">{n}</p>' for n in note)}
<div class="pianta">
{''.join(svg)}
<div>
<h2>Marcatori</h2><ul>{voci_marcatori}</ul>
<h2>Terreno</h2><ul>{voci_terreno}</ul>
<h2>Pezzi</h2><ul>{voci_pezzi}</ul>
</div>
</div>
<p class="n">Scritta da prova/anteprima_livello.py: non si ritocca a mano.</p>
</body>
</html>
'''
    uscita = os.path.join(RADICE, 'mockups', 'proposte', chiave + '.html')
    with open(uscita, 'w', encoding='utf-8', newline='\n') as f:
        f.write(pagina)
    print(f'{os.path.relpath(uscita, RADICE)}: {len(pagina) // 1024} KB, marcatori {conti}')


if __name__ == '__main__':
    anteprima(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else f'La pianta di {os.path.basename(sys.argv[1])}')
