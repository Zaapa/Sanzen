"""Il luogo di prova tipologie_campione (SNZ-169, DG-24): le tipologie delle stanze del dungeon da provare in gioco.

Per ogni tipologia di gioco/dati/tipologie_stanze.json, salvo `prova`, due varianti: la più piccola (lato `sideMin`, corridoio
`corridorMin`) e la più grande (lato `sideMax`, corridoio `corridorMax`), col soffitto della tipologia. Ognuna è una stanza
quadrata, col suo corridoio che parte dalla galleria e una porta di `passageWidth` × `passageHeight` (oggi la sola del catalogo,
stipiti e architrave, 2 × 3 m). Sul pavimento della stanza, appena dentro la porta, il cartello: tipologia, lato, corridoio e
soffitto, scritti con copie piccole di `sentiero`, che si leggono entrando. Nelle stanze i marcatori `nemico`, fino a 20
nell'arena più grande: per ora i nemici li fa comparire il comando di prova G.

Il luogo è di `tipo prova`, al chiuso: una stanza del dungeon ha una tipologia sola, e qui ci sono tutte. Le misure vengono dai
dati, quindi dopo una scelta della persona basta rilanciare:

    python prova/genera_tipologie.py
"""
import json
import os

from genera_campioni import GIOCO, SIMBOLI, Livello

SIMBOLI.update({'soffitto_pietra_scura': 'k', 'stipite_pietra_scura': 'S', 'architrave_pietra_scura': 'A'})

GALLERIA = 8         # la larghezza della galleria da cui partono i corridoi
GALLERIA_ALTA = 6    # il suo soffitto
CORRIDOIO = 10       # la lunghezza di ogni corridoio, dalla galleria alla porta
FRA = 4              # le celle fra due stanze, muri compresi
PIXEL = 0.25         # il lato di un punto delle lettere, in metri
TORCE = 8            # una torcia ogni tanti metri di muro
NEMICI = {'piccola': (3, 4), 'media': (5, 6), 'grande': (8, 10), 'arena': (12, 20)}

# Le lettere, 3 × 5 punti, dall'alto.
LETTERE = {
    'A': ['###', '#.#', '###', '#.#', '#.#'], 'C': ['###', '#..', '#..', '#..', '###'], 'D': ['##.', '#.#', '#.#', '#.#', '##.'],
    'E': ['###', '#..', '##.', '#..', '###'], 'F': ['###', '#..', '##.', '#..', '#..'], 'G': ['###', '#..', '#.#', '#.#', '###'],
    'I': ['###', '.#.', '.#.', '.#.', '###'], 'L': ['#..', '#..', '#..', '#..', '###'], 'M': ['#.#', '###', '###', '#.#', '#.#'],
    'N': ['##.', '#.#', '#.#', '#.#', '#.#'], 'O': ['###', '#.#', '#.#', '#.#', '###'], 'P': ['###', '#.#', '###', '#..', '#..'],
    'R': ['##.', '#.#', '##.', '#.#', '#.#'], 'S': ['###', '#..', '###', '..#', '###'], 'T': ['###', '.#.', '.#.', '.#.', '.#.'],
    ' ': ['...'] * 5,
    '0': ['###', '#.#', '#.#', '#.#', '###'], '1': ['.#.', '##.', '.#.', '.#.', '###'], '2': ['###', '..#', '###', '#..', '###'],
    '3': ['###', '..#', '.##', '..#', '###'], '4': ['#.#', '#.#', '###', '..#', '..#'], '5': ['###', '#..', '###', '..#', '###'],
    '6': ['###', '#..', '###', '#.#', '###'], '7': ['###', '..#', '..#', '..#', '..#'], '8': ['###', '#.#', '###', '#.#', '###'],
    '9': ['###', '#.#', '###', '..#', '###'],
}


def varianti():
    with open(os.path.join(GIOCO, 'dati', 'tipologie_stanze.json'), encoding='utf-8') as f:
        voci = [v for v in json.load(f)['entries'] if v['id'] != 'prova']
    return [dict(tipo=v['id'], lato=v[lato], corridoio=v[corr], alto=int(v['ceiling']), porta=(v['passageWidth'], v['passageHeight']), nemici=NEMICI.get(v['id'], (4, 6))[quale])
            for v in voci for quale, (lato, corr) in enumerate((('sideMin', 'corridorMin'), ('sideMax', 'corridorMax')))]


def disponi(fila, x0):
    """Le varianti di una fila da ovest a est: la x dell'angolo nord-ovest dell'interno di ogni stanza."""
    for v in fila:
        v['x'] = x0
        x0 += v['lato'] + FRA
    return x0 - FRA


def luogo():
    tutte = varianti()
    nord, sud = tutte[:len(tutte) // 2], tutte[len(tutte) // 2:]
    larga = max(disponi(nord, 2), disponi(sud, 2)) + 2
    profonda_nord = max(v['lato'] for v in nord)
    porta_nord = 1 + profonda_nord                       # la fila di muro con le porte delle stanze a nord
    galleria = porta_nord + 1 + CORRIDOIO                # la prima fila della galleria
    porta_sud = galleria + GALLERIA + CORRIDOIO           # la fila di muro con le porte delle stanze a sud
    fondo = porta_sud + 1 + max(v['lato'] for v in sud) + 1

    s = Livello('prova', 'tipologie_campione', 'prova', (0, 0, larga, fondo), [
        'Le tipologie delle stanze del dungeon da provare in gioco (SNZ-169, DG-24): per ognuna la variante più piccola e la più grande,',
        'con le misure di gioco/dati/tipologie_stanze.json, il corridoio, la porta, il cartello sul pavimento e i marcatori dei nemici.',
        'È un luogo di prova al chiuso perché una stanza ha una tipologia sola. Si apre coi comandi di prova: --luogo=tipologie_campione.',
        'La scrive prova/genera_tipologie.py, dai dati: chi la ritocca a mano riporta il ritocco lì.'],
        testa=('ambiente chiuso cripta', 'seme 169'))

    alto = {}      # le celle in cui si cammina sotto un soffitto, con la sua altezza
    porte = {}     # le celle del vano di una porta, nella fila di muro
    stipiti = []   # la cella del primo stipite di ogni porta, con la sua fila di muro

    def area(x0, z0, x1, z1, h):
        for i in range(x0, x1):
            for k in range(z0, z1):
                alto[i, k] = max(alto.get((i, k), 0), h)

    area(1, galleria, larga - 1, galleria + GALLERIA, GALLERIA_ALTA)
    for v, a_nord in [(v, True) for v in nord] + [(v, False) for v in sud]:
        lato, corr, x = v['lato'], v['corridoio'], v['x']
        mezzo = x + lato // 2
        cx = mezzo - corr // 2
        fila = porta_nord if a_nord else porta_sud
        if a_nord:
            v['z'] = porta_nord - lato
            area(cx, porta_nord + 1, cx + corr, galleria, v['alto'])
        else:
            v['z'] = porta_sud + 1
            area(cx, galleria + GALLERIA, cx + corr, porta_sud, v['alto'])
        area(x, v['z'], x + lato, v['z'] + lato, v['alto'])
        largo = v['porta'][0]
        assert v['porta'] == (2, 3), f"{v['tipo']}: il catalogo ha solo la porta di 2 × 3 m (stipiti e architrave lunga 4)"
        primo = mezzo - largo // 2 - 1
        stipiti.append((primo, fila, largo))
        for i in range(primo + 1, primo + 1 + largo):
            porte[i, fila] = True
        v['a_nord'] = a_nord

    # Il pavimento e il soffitto.
    for (i, k), h in alto.items():
        s.cella('pavimento_pietra_scura', i, -1, k)
        s.cella('soffitto_pietra_scura', i, h, k)
    for (i, k) in porte:
        s.cella('pavimento_pietra_scura', i, -1, k)

    # Le porte: due stipiti alti 3 m, l'architrave sopra, poi il muro fino al soffitto più alto accanto.
    vani = set()
    for primo, fila, largo in stipiti:
        h = max(alto.get((i, k), 0) for i in range(primo, primo + largo + 2) for k in (fila - 1, fila + 1))
        s.cella('stipite_pietra_scura', primo, 0, fila, 0)
        s.cella('stipite_pietra_scura', primo + largo + 1, 0, fila, 0)
        s.cella('architrave_pietra_scura', primo, 3, fila, 0)
        for i in range(primo, primo + largo + 2):
            vani.add((i, fila))
            for y in range(4, h):
                s.cella('muro_pietra_scura', i, y, fila)

    # I muri: ogni cella accanto a dove si cammina, fino al soffitto più alto che tocca.
    vicini = [(a, b) for a in (-1, 0, 1) for b in (-1, 0, 1) if a or b]
    muri = {}
    for (i, k), h in alto.items():
        for a, b in vicini:
            c = (i + a, k + b)
            if c not in alto and c not in vani:
                muri[c] = max(muri.get(c, 0), h)
    for (i, k), h in muri.items():
        for y in range(h):
            s.cella('muro_pietra_scura', i, y, k)
    # Dove un soffitto è più basso di quello accanto, il muro chiude il salto sopra di lui.
    for (i, k), h in alto.items():
        sopra = max((alto.get((i + a, k + b), 0) for a, b in vicini), default=0)
        for y in range(h + 1, sopra):
            s.cella('muro_pietra_scura', i, y, k)

    # Le torce, sui muri lunghi della galleria e su quelli delle stanze.
    def torce_lungo(lato, linea, da, a):
        for u in range(da + TORCE // 2, a - 1, TORCE):
            if lato == 'nord':
                s.copia('torcia', (u + 0.5, 1.5, linea + 0.5, 180))
            elif lato == 'sud':
                s.copia('torcia', (u + 0.5, 1.5, linea - 0.5, 0))
            elif lato == 'ovest':
                s.copia('torcia', (linea + 0.5, 1.5, u + 0.5, 270))
            else:
                s.copia('torcia', (linea - 0.5, 1.5, u + 0.5, 90))

    aperti_n = [(v['x'] + v['lato'] // 2 - v['corridoio'] // 2, v['x'] + v['lato'] // 2 + v['corridoio'] - v['corridoio'] // 2) for v in nord]
    aperti_s = [(v['x'] + v['lato'] // 2 - v['corridoio'] // 2, v['x'] + v['lato'] // 2 + v['corridoio'] - v['corridoio'] // 2) for v in sud]
    for u in range(1 + TORCE // 2, larga - 2, TORCE):
        if not any(a - 1 <= u <= b for a, b in aperti_n):
            s.copia('torcia', (u + 0.5, 1.5, galleria + 0.5, 180))
        if not any(a - 1 <= u <= b for a, b in aperti_s):
            s.copia('torcia', (u + 0.5, 1.5, galleria + GALLERIA - 0.5, 0))
    for v in tutte:
        x, z, lato = v['x'], v['z'], v['lato']
        torce_lungo('ovest', x, z, z + lato)
        torce_lungo('est', x + lato, z, z + lato)
        if v['a_nord']:
            torce_lungo('nord', z, x, x + lato)
        else:
            torce_lungo('sud', z + lato, x, x + lato)

    # Il cartello sul pavimento, dritto per chi entra dalla porta.
    for v in tutte:
        righe = [v['tipo'].upper(), f"LATO {v['lato']}", f"CORR {v['corridoio']}", f"SOFF {v['alto']}"]
        cartello(s, v, righe)

    # I marcatori: l'inizio a ovest nella galleria, i nemici nella metà lontana di ogni stanza.
    s.marca('inizio', 3, 0, galleria + GALLERIA // 2)
    for v in tutte:
        x, z, lato, quanti = v['x'], v['z'], v['lato'], v['nemici']
        colonne = min(quanti, 5)
        file = (quanti + colonne - 1) // colonne
        for n in range(quanti):
            i = x + 2 + (lato - 4) * (n % colonne) // max(1, colonne - 1)
            fila = n // colonne
            k = (z + 2 + 2 * fila) if v['a_nord'] else (z + lato - 3 - 2 * fila)
            s.marca('nemico', i, 0, k)
        assert 1 + 2 * file <= lato - 2 - 7 * PIXEL * 4 + 2 * PIXEL, f"{v['tipo']} {lato}: i nemici arrivano al cartello"

    s.strati = max(alto.values()) + 2
    s.scrivi()
    for v in tutte:
        print(f"  {v['tipo']} {v['lato']} × {v['lato']} m, corridoio {v['corridoio']} m, soffitto {v['alto']} m, {v['nemici']} nemici, a {'nord' if v['a_nord'] else 'sud'}, x {v['x']}")


def cartello(s, v, righe):
    """Le righe, a lettere di 3 × 5 punti, sul pavimento 2 m dentro la porta; chi entra le legge dritte."""
    passo, riga_alta = 4 * PIXEL, 7 * PIXEL
    larga = max(len(r) for r in righe) * passo - PIXEL
    mezzo = v['x'] + v['lato'] / 2
    for n, testo in enumerate(righe):
        for c, lettera in enumerate(testo):
            for r, punti in enumerate(LETTERE[lettera]):
                for p, punto in enumerate(punti):
                    if punto != '#':
                        continue
                    # In metri dal cartello: a destra di chi legge, e verso la porta (dall'alto della prima riga in giù).
                    u = -larga / 2 + c * passo + (p + 0.5) * PIXEL
                    w = (len(righe) - n - 1) * riga_alta + (4 - r + 0.5) * PIXEL
                    if v['a_nord']:   # si entra verso nord: la destra è a est, la porta a sud
                        x, z = mezzo + u, v['z'] + v['lato'] - 2 - w
                    else:             # si entra verso sud: la destra è a ovest, la porta a nord
                        x, z = mezzo - u, v['z'] + 2 + w
                    s.copia('sentiero', (x, 1 / 16 - PIXEL, z, 0), coda=f' scala {PIXEL:g}')


if __name__ == '__main__':
    luogo()
