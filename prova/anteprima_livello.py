"""L'anteprima di un luogo per la persona (SNZ-353): dal .livello, coi pezzi di gioco/dati/pezzi.json, tre piante in PNG e una pagina HTML
statica che le porta dentro (data:), per la proposta di design.

    python prova/anteprima_livello.py <file.livello> <cartella delle catture> <file .html> [--zoom x0 z0 x1 z1]

Le piante, viste dall'alto, un metro ogni PX pixel:
  - `insieme`: il pavimento schiarito dalla luce delle candele accese, la roccia scura, ciò che ferma in marrone, gli arredi che non fermano
    come segni, i marcatori come simboli; anche i marcatori scritti come commento in fondo al file (quelli del boss proposti per SNZ-40);
  - `trono`: lo stesso, ingrandito sul riquadro di --zoom (senza: 20 × 16 m attorno al marcatore `boss`, se c'è);
  - `luci_spente`: la luce che resta quando il Buio spegne le candele: quella d'ambiente, i marcatori `luce` e il lampione del Re acceso
    (LanternLight di goblin_king.tscn: forza 1,8, portata 7) al marcatore `boss`.
La luce è una stima per la persona, non quella del motore: ogni luce di un pezzo (`light` in pezzi.json, o `luce` della copia) schiarisce
a 1 m da terra con (1 − d / portata)², per la sua forza; sopra c'è la luce d'ambiente della scena del tema. Le ombre non ci sono.
La pagina non ha script né risorse esterne, e nomina il file col percorso dal repository.
"""
import base64
import html
import io
import json
import math
import os
import sys

from PIL import Image, ImageDraw

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GIOCO = os.path.join(RADICE, 'gioco')
PEZZI = {p['id']: p for p in json.load(open(os.path.join(GIOCO, 'dati', 'pezzi.json'), encoding='utf-8'))['entries']}
ROCCIA = ('grotta_parete', 'grotta_angolo', 'grotta_arco', 'grotta_cunicolo', 'grotta_discesa', 'grotta_fenditura')
AMBIENTE = 0.18             # quanto si vede senza nessuna luce, da 0 a 1
LAMPIONE = (1.8, 7.0, 1.6)  # forza, portata e altezza della luce del lampione del Re
SEGNI = [  # (inizio del nome, colore, forma)
    ('candela', (255, 214, 140), 'punto'), ('candele_gruppo', (255, 190, 90), 'tondo'), ('candelabro', (255, 170, 60), 'tondo'),
    ('cera_colata_terra', (236, 222, 190), 'macchia'), ('cera_colata_parete', (240, 230, 205), 'parete'), ('cera_mucchio', (226, 210, 170), 'quadro'),
    ('tappeto', (128, 70, 150), 'tappeto'), ('grotta_sassi', (150, 150, 150), 'punto'), ('sedia', (200, 150, 70), 'trono'),
]
MARCATI = {  # marcatore: (colore, forma, testo della legenda)
    'boss': ((250, 205, 60), 'corona', 'il Re dei Lumi (boss)'), 'rinforzo': ((90, 210, 90), 'freccia', "goblin dell'Editto (rinforzo)"),
    'chiusura': ((240, 120, 40), 'sbarra', "l'arco che si chiude (chiusura)"), 'portale_vittoria': ((90, 220, 230), 'anello', 'portale dopo la vittoria'),
    'uscita': ((60, 110, 230), 'uscita', 'uscita'), 'inizio': ((60, 200, 80), 'triangolo', 'inizio'),
    'distruttibile': ((160, 110, 60), 'quadro', 'distruttibile'), 'luce': ((255, 240, 160), 'stella', 'luce senza pezzo'),
    'nemico': ((220, 50, 50), 'tondo', 'nemico'), 'bottino': ((250, 220, 40), 'rombo', 'bottino'), 'portale': ((150, 60, 200), 'tondo', 'portale'),
}


def leggi(percorso):
    """La testa, gli strati, le copie (pezzo, x, y, z, gradi, scala, luce) e i marcatori, anche quelli scritti come commento dopo `marcatori`."""
    testa, strati, copie, marcatori, note = {}, {}, [], [], []
    parte, strato = None, None
    for riga in open(percorso, encoding='utf-8'):
        riga = riga.rstrip('\n')
        if riga.startswith('//'):
            parole = riga[2:].split()
            if parte == 'marcatori' and parole and parole[0] in MARCATI and len(parole) >= 4 and all(p.lstrip('-').isdigit() for p in parole[1:4]):
                marcatori.append(parole + ['proposto'])
            elif parte is None:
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
        elif parte == 'strato':
            strati[strato].append(riga)
        elif parte == 'copie':
            pezzo, x, y, z, g = parole[0], *map(float, parole[1:5])
            scala, luce = 1.0, None
            if 'scala' in parole:
                scala = float(parole[parole.index('scala') + 1])
            if 'luce' in parole:
                i = parole.index('luce')
                luce = (float(parole[i + 1]), float(parole[i + 2]))
            copie.append((pezzo, x, y, z, g, scala, luce))
        elif parte == 'marcatori':
            marcatori.append(parole)
    return testa, strati, copie, marcatori, note


def gira(px, pz, gradi):
    """Un punto del pezzo girato attorno a Y come in Godot: x' = x cos + z sin, z' = −x sin + z cos."""
    a = math.radians(gradi)
    return px * math.cos(a) + pz * math.sin(a), -px * math.sin(a) + pz * math.cos(a)


def scatola(box, gradi, x, z, scala):
    x0, _, z0, x1, _, z1 = (v * scala for v in box)
    punti = [gira(a, b, gradi) for a in (x0, x1) for b in (z0, z1)]
    return x + min(p[0] for p in punti), z + min(p[1] for p in punti), x + max(p[0] for p in punti), z + max(p[1] for p in punti)


def luci_di(copie, marcatori, spente):
    """(x, y, z, forza, portata) di ogni luce: dei pezzi, se non `spente`, dei marcatori `luce` e, a luci spente, del lampione."""
    fuori = []
    if not spente:
        for pezzo, x, y, z, g, scala, luce in copie:
            l = PEZZI.get(pezzo, {}).get('light')
            if not l:
                continue
            ax, ay, az = (v * scala for v in l['at'])
            dx, dz = gira(ax, az, g)
            forza, portata = luce or (l['energy'], l['range'])
            fuori.append((x + dx, y + ay, z + dz, forza, portata))
    for parole in marcatori:
        if parole[0] == 'luce':
            fuori.append((int(parole[1]) + 0.5, int(parole[2]) - 0.5, int(parole[3]) + 0.5, float(parole[4]), float(parole[5])))
        if spente and parole[0] == 'boss':
            fuori.append((int(parole[1]) + 0.5, LAMPIONE[2], int(parole[3]) + 0.5, LAMPIONE[0], LAMPIONE[1]))
    return fuori


def luce_in(x, z, luci):
    v = AMBIENTE
    for lx, ly, lz, forza, portata in luci:
        d = math.dist((x, 1.0, z), (lx, ly, lz))
        if d < portata:
            v += 0.55 * forza * (1 - d / portata) ** 2
    return min(v, 1.0)


def disegna(percorso, spente=False, zoom=None, px=14):
    testa, strati, copie, marcatori, _ = leggi(percorso)
    larga, _, lunga = map(int, testa['dimensioni'])
    x0, z0, x1, z1 = zoom or (0, 0, larga, lunga)
    margine = 16
    img = Image.new('RGB', (int((x1 - x0) * px) + 2 * margine, int((z1 - z0) * px) + 2 * margine), (18, 16, 20))
    d = ImageDraw.Draw(img)
    m = lambda x, z: (margine + (x - x0) * px, margine + (z - z0) * px)
    luci = luci_di(copie, marcatori, spente)
    pavimento = (196, 182, 156)
    passo = 0.5
    for k, riga in enumerate(strati.get(0, [])):
        for i, c in enumerate(riga):
            if c == '.' or not (x0 - 1 <= i <= x1 and z0 - 1 <= k <= z1):
                continue
            for a in (0, passo):
                for b in (0, passo):
                    v = luce_in(i + a + passo / 2, k + b + passo / 2, luci)
                    colore = tuple(int(c0 * v + (40 if n == 0 else 22 if n == 1 else 0) * v * v) for n, c0 in enumerate(pavimento))
                    d.rectangle([m(i + a, k + b), m(i + a + passo, k + b + passo)], fill=colore)
    for pezzo, x, y, z, g, scala, _ in copie:
        if pezzo.startswith(ROCCIA):
            for box in PEZZI.get(pezzo, {}).get('boxes', [[-0.5, 0, -0.5, 0.5, 1, 0.5]]):
                if box[1] < 3 or pezzo.startswith('grotta_discesa'):
                    a, b, c, e = scatola(box, g, x, z, scala)
                    d.rectangle([m(a, b), m(c, e)], fill=(62, 58, 66))
    for pezzo, x, y, z, g, scala, _ in copie:
        for inizio, colore, forma in SEGNI:
            if not pezzo.startswith(inizio):
                continue
            cx, cz = m(x, z)
            r = px * 0.3 * scala
            if forma == 'punto':
                d.ellipse([cx - px * 0.12, cz - px * 0.12, cx + px * 0.12, cz + px * 0.12], fill=colore)
            elif forma == 'tondo':
                d.ellipse([cx - r, cz - r, cx + r, cz + r], fill=colore, outline=(120, 70, 20))
            elif forma == 'macchia':
                d.ellipse([cx - px * 1.2, cz - px * 0.8, cx + px * 1.2, cz + px * 0.8], outline=colore, width=max(1, px // 7))
            elif forma == 'parete':
                a, b = gira(0, -0.4, g)
                ca, cb = gira(1.0, 0, g)
                d.line([m(x + a - ca, z + b - cb), m(x + a + ca, z + b + cb)], fill=colore, width=max(2, px // 4))
            elif forma == 'quadro':
                d.rectangle([cx - r, cz - r, cx + r, cz + r], fill=colore)
            elif forma == 'tappeto':
                a, b, c, e = scatola([-0.5, 0, -0.44, 2.5, 0, 1.44], g, x, z, scala)
                d.rectangle([m(a, b), m(c, e)], fill=None, outline=colore, width=max(1, px // 6))
            elif forma == 'trono':
                a, b, c, e = scatola([-0.3, 0, -0.3, 0.3, 1, 0.3], g, x, z, scala)
                d.rectangle([m(a, b), m(c, e)], fill=(150, 96, 40), outline=(250, 205, 60), width=max(2, px // 6))
            break
    for pezzo, x, y, z, g, scala, _ in copie:
        p = PEZZI.get(pezzo, {})
        if pezzo.startswith(ROCCIA) or pezzo in ('limite', 'sedia') or pezzo.startswith('grotta_soffitto') or y > 1.5:
            continue
        if p.get('blocksWalk', True) and 'boxes' in p:
            for box in p['boxes']:
                a, b, c, e = scatola(box, g, x, z, scala)
                d.rectangle([m(a, b), m(c, e)], outline=(130, 80, 40), width=max(1, px // 10))
    for parole in marcatori:
        voce = parole[0]
        colore, forma, _ = MARCATI.get(voce, ((255, 255, 255), 'tondo', voce))
        proposto = parole[-1] == 'proposto'
        if voce == 'uscita':
            i, _, k = map(int, parole[2:5])
            d.rectangle([m(i, k), m(i + 2 if parole[1] in ('nord', 'sud') else i + 1, k + 2 if parole[1] in ('est', 'ovest') else k + 1)], fill=colore)
            continue
        i, _, k = map(int, parole[1:4])
        cx, cz = m(i + 0.5, k + 0.5)
        r = px * (0.9 if proposto else 0.42)
        bordo = (255, 255, 255)
        if forma == 'corona':
            d.ellipse([cx - r, cz - r, cx + r, cz + r], fill=colore, outline=bordo, width=2)
            d.polygon([(cx - r * 0.6, cz + r * 0.3), (cx - r * 0.6, cz - r * 0.4), (cx - r * 0.3, cz), (cx, cz - r * 0.6), (cx + r * 0.3, cz),
                       (cx + r * 0.6, cz - r * 0.4), (cx + r * 0.6, cz + r * 0.3)], fill=(120, 70, 10))
        elif forma == 'freccia':
            verso = 1 if i < (x0 + x1) / 2 else -1
            d.polygon([(cx - verso * r, cz - r), (cx + verso * r, cz), (cx - verso * r, cz + r)], fill=colore, outline=bordo)
        elif forma == 'sbarra':
            d.rectangle([m(i - 1, k + 0.3), m(i + 3, k + 0.7)], fill=colore, outline=bordo)
        elif forma == 'anello':
            d.ellipse([cx - r * 2, cz - r * 2, cx + r * 2, cz + r * 2], outline=colore, width=max(3, px // 4))
        elif forma == 'triangolo':
            d.polygon([(cx, cz - r), (cx + r, cz + r), (cx - r, cz + r)], fill=colore)
        elif forma == 'quadro':
            d.rectangle([cx - r * 0.8, cz - r * 0.8, cx + r * 0.8, cz + r * 0.8], fill=colore, outline=bordo)
        elif forma == 'stella':
            for a in range(0, 180, 45):
                ca, sa = math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r
                d.line([cx - ca, cz - sa, cx + ca, cz + sa], fill=colore, width=2)
        elif forma == 'rombo':
            d.polygon([(cx, cz - r), (cx + r, cz), (cx, cz + r), (cx - r, cz)], fill=colore)
        else:
            d.ellipse([cx - r, cz - r, cx + r, cz + r], fill=colore)
    # La scala: 4 m.
    sx, sz = margine, img.height - margine / 2
    d.line([sx, sz, sx + 4 * px, sz], fill=(230, 230, 230), width=2)
    d.text((sx + 4 * px + 4, sz - 7), '4 m', fill=(230, 230, 230))
    return img, testa, copie, marcatori


def png(img):
    buf = io.BytesIO()
    img.save(buf, format='PNG', optimize=True)
    return buf.getvalue()


def zoom_del_boss(marcatori, larga, lunga):
    for parole in marcatori:
        if parole[0] == 'boss':
            i, k = int(parole[1]), int(parole[3])
            return max(0, i - 10), max(0, k - 8), min(larga, i + 10), min(lunga, k + 8)
    return None


def main(argv):
    percorso, cartella, pagina = argv[:3]
    zoom = tuple(map(int, argv[argv.index('--zoom') + 1:argv.index('--zoom') + 5])) if '--zoom' in argv else None
    relativo = os.path.relpath(os.path.abspath(percorso), RADICE).replace(os.sep, '/')
    os.makedirs(cartella, exist_ok=True)
    insieme, testa, copie, marcatori = disegna(percorso)
    larga, strati, lunga = map(int, testa['dimensioni'])
    zoom = zoom or zoom_del_boss(marcatori, larga, lunga)
    viste = [('insieme', 'La sala intera, con le candele accese', insieme)]
    if zoom:
        viste.append(('trono', 'Il trono e l\'abside, ingranditi', disegna(percorso, zoom=zoom, px=36)[0]))
    viste.append(('luci_spente', 'A luci spente: il Buio ha spento le candele, resta il lampione del Re', disegna(percorso, spente=True)[0]))
    dati = {}
    for nome, _, img in viste:
        dati[nome] = png(img)
        with open(os.path.join(cartella, nome + '.png'), 'wb') as f:
            f.write(dati[nome])
    _, _, _, _, note = leggi(percorso)
    conta = {}
    for pezzo, *_ in copie:
        conta[pezzo] = conta.get(pezzo, 0) + 1
    con_luce = sum(n for p, n in conta.items() if PEZZI.get(p, {}).get('light'))
    righe_marcatori = ''.join(f'<li><code>{html.escape(" ".join(p for p in parole if p != "proposto"))}</code>'
                              f'{" (proposto per SNZ-40, ancora commento nel file)" if parole[-1] == "proposto" else ""}</li>' for parole in marcatori)
    legenda = ''.join(f'<li><span class="m" style="background:rgb{c}"></span>{html.escape(t)}</li>' for c, _, t in MARCATI.values())
    legenda += ''.join(f'<li><span class="m" style="background:rgb{c}"></span>{html.escape(n)}</li>' for n, c, _ in SEGNI)
    figure = ''.join(f'<figure><img alt="{html.escape(t)}" src="data:image/png;base64,{base64.b64encode(dati[n]).decode()}"><figcaption>{html.escape(t)}'
                     f'</figcaption></figure>' for n, t, _ in viste)
    pezzi = ''.join(f'<li><code>{html.escape(p)}</code> × {n}</li>' for p, n in sorted(conta.items(), key=lambda v: -v[1]))
    titolo = f'{testa["nome"][0]}: {" ".join(testa["tipo"])}'
    testo = f'''<!doctype html>
<html lang="it"><head><meta charset="utf-8"><title>{html.escape(titolo)}</title>
<style>
body{{font-family:system-ui,sans-serif;background:#1a181c;color:#e8e2d8;margin:24px;max-width:1500px}}
h1{{font-size:22px}} h2{{font-size:17px;margin-top:28px}} code{{color:#ffd28a}}
figure{{display:inline-block;margin:0 16px 16px 0;vertical-align:top}} figure img{{max-width:100%;border:1px solid #444}}
figcaption{{font-size:13px;color:#bdb5a8}} ul{{columns:3;font-size:13px}} .m{{display:inline-block;width:11px;height:11px;margin-right:6px}}
p{{max-width:1100px;line-height:1.45}}
</style></head><body>
<h1>{html.escape(titolo)}</h1>
<p>Dal file <code>{html.escape(relativo)}</code>: {larga} × {lunga} m, {strati} strati, {len(copie)} copie, {con_luce} con una luce.
Piante viste dall'alto, il nord in alto; il pavimento è schiarito dalla luce stimata (non quella del motore: niente ombre).</p>
{''.join(f'<p>{html.escape(n)}</p>' for n in note)}
{figure}
<h2>Legenda</h2><ul>{legenda}</ul>
<h2>Marcatori</h2><ul>{righe_marcatori}</ul>
<h2>Pezzi</h2><ul>{pezzi}</ul>
<p>La scrive <code>prova/anteprima_livello.py</code> dal file del luogo.</p>
</body></html>
'''
    with open(pagina, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo)
    print(f'{relativo}: {", ".join(n for n, _, _ in viste)} in {cartella}, pagina {os.path.basename(pagina)} ({len(testo) // 1024} KB)')


if __name__ == '__main__':
    main(sys.argv[1:])
