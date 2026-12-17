"""Le gallerie di prova dei due temi del primo dungeon (SNZ-38, proposta per la persona): una stanza media di «Roccia viva»
(piani 1-5) e una di «Cera» (piani 6-10), fatte coi pezzi della grotta che ci sono già (ARCHITETTURA §7.5, «Gli interni nella roccia»).

Non sono stanze squadrate ma gallerie: una pianta di celle, unione di rettangoli, con le rientranze, le anse e un lobo verso ogni
uscita; le pareti, gli angoli e gli archi li mette lo script lungo il bordo. La tipologia `media` vuole 6 m di soffitto: le lastre stanno
a 2 m (6 m liberi sotto) e pareti, angoli e archi sono quelli alti 7 m di SNZ-187, che arrivano a filo della cima delle lastre (niente fessure).

Ciò che i pezzi di oggi non hanno (muschio, radici, funghi luminosi, pozze, stalattiti; colate, candele grandi, candelabri, pareti
incrostate) lo fa per ora qualcosa che c'è: le luci verdi stanno dove andranno i funghi, le candele grandi sono candele più grandi.

    python prova/genera_gallerie.py
"""
from genera_campioni import Livello
import genera_grotta_luogo  # noqa: F401  (il simbolo di grotta_pavimento)

ALTO = 6             # il soffitto della tipologia media
LATI = {'sud': 0, 'est': 90, 'nord': 180, 'ovest': 270}
INTORNO = ((0, -1), (-1, 0), (0, 1), (1, 0))


def rettangoli(*rr):
    return {(i, k) for x0, z0, x1, z1 in rr for i in range(x0, x1) for k in range(z0, z1)}


def quadrati(celle, lato):
    """Le celle che stanno in un quadrato libero di quel lato (come LevelCheck.Squares)."""
    dentro = set()
    for (x, z) in celle:
        q = {(x + i, z + k) for i in range(lato) for k in range(lato)}
        if q <= celle:
            dentro |= q
    return dentro


def piu_grande(celle):
    lati, meglio = {}, 0
    for (x, z) in sorted(celle, key=lambda c: -(c[0] + c[1])):
        v = 1 + min(lati.get((x + 1, z), 0), lati.get((x, z + 1), 0), lati.get((x + 1, z + 1), 0))
        lati[x, z] = v
        meglio = max(meglio, v)
    return meglio


def controlla(nome, celle):
    """Le misure della tipologia media, prima di scrivere: lato 16-24, ogni cella in un quadrato di 6, corridoi al più 8."""
    lato = piu_grande(celle)
    strette = celle - quadrati(celle, 6)
    corridoi = celle - quadrati(celle, 16)
    assert 16 <= lato <= 24, f'{nome}: lato {lato}'
    assert not strette, f'{nome}: celle strette {sorted(strette)[:8]}'
    assert piu_grande(corridoi) <= 8, f'{nome}: corridoio {piu_grande(corridoi)}'
    print(f'{nome}: lato {lato} m, {len(celle)} celle, corridoi fino a {piu_grande(corridoi)} m')


def posto(lato, linea, u, y=0):
    return (u, y, linea, LATI[lato]) if lato in ('sud', 'nord') else (linea, y, u, LATI[lato])


# Le pareti alte (SNZ-187): un pezzo solo, dal pavimento alla cima della lastra del soffitto (posata ad `alto` − 4), al posto delle file
# sovrapposte di prima, che lasciavano le fessure. 7 m per il soffitto di 6, 11 m per quello di 10 (l'arena).
ALTE = {
    6: {'grotta_parete_a': 'grotta_parete_alta_a', 'grotta_parete_b': 'grotta_parete_alta_b', 'grotta_parete_media': 'grotta_parete_alta_media',
        'grotta_parete_corta': 'grotta_parete_alta_corta', 'grotta_angolo_dentro': 'grotta_angolo_dentro_alto', 'grotta_angolo_fuori': 'grotta_angolo_fuori_alto',
        'grotta_arco': 'grotta_arco_alto', 'grotta_parete_cera': 'grotta_parete_cera_alta', 'grotta_parete_nicchie': 'grotta_parete_nicchie_alta'},
    10: {'grotta_parete_a': 'grotta_parete_arena_a', 'grotta_parete_b': 'grotta_parete_arena_b', 'grotta_parete_media': 'grotta_parete_arena_media',
         'grotta_parete_corta': 'grotta_parete_arena_corta', 'grotta_angolo_dentro': 'grotta_angolo_dentro_arena', 'grotta_angolo_fuori': 'grotta_angolo_fuori_arena',
         'grotta_arco': 'grotta_arco_arena', 'grotta_parete_cera': 'grotta_parete_arena_a', 'grotta_parete_nicchie': 'grotta_parete_arena_b'},
}


def scava(s, celle, porte, alto=ALTO, parete4=None, cunicoli=()):
    """Pavimento, pareti alte, angoli, archi e soffitto attorno a una pianta. `porte`: lato -> il mezzo del vano, sulla linea del bordo.
    `parete4(n)` sceglie il pezzo dei tratti di 4 m (di base le due pareti della grotta, a turno). Restituisce i tratti di parete a terra,
    (pezzo, lato, linea, mezzo, largo), dove si posano gli arredi da parete.
    `cunicoli` (SNZ-242): (lato, linea, mezzo, pezzo), un passaggio basso attraverso 1 m di roccia fra due parti della pianta. Il pezzo,
    largo 4 m come un arco, sta sulla linea del lato `lato`; sulla linea di fronte, dall'altra parte della roccia, quei 4 m restano
    senza parete (il dietro del pezzo fa da parete), e sul pavimento del vano vanno due celle di grotta_pavimento."""
    alta = ALTE[alto].get
    tratti_posati = []
    for i, k in celle:
        s.cella('grotta_pavimento', i, -1, k)

    # I tratti di bordo: per ogni lato e linea, le celle (lungo la linea) che hanno la roccia da quella parte.
    tratti = {}
    for i, k in celle:
        for lato, (a, b) in zip(('nord', 'ovest', 'sud', 'est'), INTORNO):
            if (i + a, k + b) not in celle:
                linea = {'nord': k, 'sud': k + 1, 'ovest': i, 'est': i + 1}[lato]
                tratti.setdefault((lato, linea), set()).add(i if lato in ('nord', 'sud') else k)

    archi = {}
    for lato, mezzo in porte.items():
        linea = next(l for (la, l) in tratti if la == lato and mezzo - 2 in tratti[la, l] and mezzo + 1 in tratti[la, l]
                     and l in ((1,) if lato in ('nord', 'ovest') else (s.lati[2] - 1, s.lati[3] - 1)))
        archi[lato, linea] = mezzo

    # I vani di 4 m di ogni linea: (inizio, pezzo); None è il dietro di un cunicolo, senza niente.
    aperture = {}
    for (lato, linea), mezzo in archi.items():
        aperture.setdefault((lato, linea), []).append((mezzo - 2, alta('grotta_arco')))
    for lato, linea, mezzo, pezzo in cunicoli:
        aperture.setdefault((lato, linea), []).append((mezzo - 2, pezzo))
        di_fronte = {'est': 'ovest', 'ovest': 'est', 'nord': 'sud', 'sud': 'nord'}[lato]
        aperture.setdefault((di_fronte, linea + (1 if lato in ('est', 'sud') else -1)), []).append((mezzo - 2, None))
        for d in (-1, 0):
            i, k = (mezzo + d, linea if lato == 'sud' else linea - 1) if lato in ('nord', 'sud') else (linea if lato == 'est' else linea - 1, mezzo + d)
            s.cella('grotta_pavimento', i, -1, k)

    pezzi = 0
    for (lato, linea), us in sorted(tratti.items()):
        us = sorted(us)
        corse, inizio = [], us[0]
        for a, b in zip(us, us[1:] + [None]):
            if b != a + 1:
                corse.append((inizio, a + 1))
                inizio = b
        for da, a in corse:
            vani = sorted(v for v in aperture.get((lato, linea), []) if da <= v[0] and v[0] + 4 <= a)
            u = da
            for vano in [*vani, None]:
                fine = a if vano is None else vano[0]
                while u < fine:
                    quattro = parete4(pezzi + linea) if parete4 else ('grotta_parete_a' if (pezzi + linea) % 2 else 'grotta_parete_b')
                    largo, pezzo = next((m, p) for m, p in ((4, quattro), (2, 'grotta_parete_media'), (1, 'grotta_parete_corta')) if u + m <= fine)
                    pezzo = alta(pezzo)
                    s.copia(pezzo, posto(lato, linea, u + largo / 2))
                    tratti_posati.append((pezzo, lato, linea, u + largo / 2, largo))
                    u, pezzi = u + largo, pezzi + 1
                if vano is not None:
                    if vano[1]:
                        s.copia(vano[1], posto(lato, linea, vano[0] + 2))
                    u = vano[0] + 4

    # Il pavimento nei vani e le uscite.
    for (lato, linea), mezzo in archi.items():
        for d in (-1, 0):
            i, k = (mezzo + d, linea - 1 if lato == 'nord' else linea) if lato in ('nord', 'sud') else (linea - 1 if lato == 'ovest' else linea, mezzo + d)
            s.cella('grotta_pavimento', i, -1, k)
        i, k = (mezzo - 1, linea - 1 if lato == 'nord' else linea) if lato in ('nord', 'sud') else (linea - 1 if lato == 'ovest' else linea, mezzo - 1)
        s.marca(f'uscita {lato}', i, 0, k)

    # Gli angoli, dove i quattro quadrati attorno a un punto ne hanno uno solo di pianta (dentro) o tre (fuori).
    vicino_arco = {(mezzo + d, linea) if lato in ('nord', 'sud') else (linea, mezzo + d) for (lato, linea), mezzo in archi.items() for d in (-2, 2)}
    xs, zs = [i for i, _ in celle], [k for _, k in celle]
    for x in range(min(xs), max(xs) + 2):
        for z in range(min(zs), max(zs) + 2):
            q = {'no': (x - 1, z - 1) in celle, 'ne': (x, z - 1) in celle, 'so': (x - 1, z) in celle, 'se': (x, z) in celle}
            pieni = [c for c, v in q.items() if v]
            if len(pieni) == 1 and (x, z) not in vicino_arco:
                g = {'no': 0, 'so': 90, 'se': 180, 'ne': 270}[pieni[0]]
                s.copia(alta('grotta_angolo_dentro'), (x, 0, z, g))
            elif len(pieni) == 3:
                roccia = next(c for c, v in q.items() if not v)
                g = {'se': 0, 'ne': 90, 'no': 180, 'so': 270}[roccia]
                s.copia(alta('grotta_angolo_fuori'), (x, 0, z, g))

    # Il soffitto, a lastre di 4 m dove c'è pianta sotto, a 2 m: 6 m liberi.
    for x in range(min(xs), max(xs) + 1, 4):
        for z in range(min(zs), max(zs) + 1, 4):
            if any((x + a, z + b) in celle for a in range(4) for b in range(4)):
                s.copia('grotta_soffitto', (x + 2, alto - 4, z + 2, 90 * ((x // 4 + 2 * (z // 4)) % 4)))
    return tratti_posati


def torcia(s, lato, linea, u):
    """Un puntello con la sua torcia, a 1,6 m da terra."""
    s.copia('grotta_puntello', posto(lato, linea, u))
    dentro = -0.625 if lato in ('sud', 'est') else 0.625
    x, _, z, g = posto(lato, linea + dentro, u)
    s.copia('torcia', (x, 1.6, z, g))


def punti(s, nemici, bottino, distruttibili, inizio):
    s.marca('inizio', *inizio)
    for i, k in nemici:
        s.marca('nemico', i, 0, k)
    for i, k in bottino:
        s.marca('bottino', i, 0, k)
    for i, k in distruttibili:
        s.marca('distruttibile', i, 0, k)


# ---- Roccia viva: una caverna umida, larga, con le anse ------------------------------------------------------------------------------------

def roccia_viva():
    s = Livello('prova', 'galleria_roccia_campione', 'stanza media', (0, 0, 28, 28), [
        'Proposta di SNZ-38: una galleria media del tema «Roccia viva» (piani 1-5 del primo dungeon), coi pezzi della grotta di oggi.',
        'Le luci verdi stanno dove andranno i funghi luminosi; muschio, radici, pozze e stalattiti mancano al catalogo.',
        'Si apre coi comandi di prova: --luogo=galleria_roccia_campione. La scrive prova/genera_gallerie.py.'],
        testa=('ambiente chiuso cripta', 'seme 38'))
    s.strati = 8
    celle = rettangoli(
        (4, 5, 22, 23),      # il cuore della galleria, 18 × 18
        (6, 4, 20, 5), (5, 23, 20, 24),
        (10, 1, 18, 4),      # verso nord
        (11, 24, 18, 27),    # verso sud
        (1, 9, 4, 17),       # verso ovest
        (22, 11, 27, 18),    # verso est
        (22, 5, 25, 11),     # l'ansa a nord-est
        (2, 17, 4, 23),      # l'ansa a sud-ovest
    )
    celle -= rettangoli((4, 5, 6, 7), (20, 21, 22, 23))
    controlla(s.nome, celle)
    scava(s, celle, {'nord': 14, 'sud': 14, 'ovest': 13, 'est': 15})

    # La luce: due torce agli ingressi, tre chiazze verdi dove andranno i funghi.
    torcia(s, 'nord', 4, 8)
    torcia(s, 'sud', 24, 19)
    s.copia('luce_verde', (23.5, 0.6, 6.5, 0), (2.8, 0.6, 21.2, 0), (13, 0.6, 11.4, 0))
    s.marca('luce', 19, 0, 15, ' 0.6 9')
    # La roccia viva: sassi lungo le pareti (i massi del catalogo, alti 1,3 m, farebbero un piano in più: mancano quelli bassi).
    s.copia('grotta_sassi', (4.3, 0, 8.5, 270), (21.7, 0, 13, 90), (9, 0, 22.7, 0), (16.5, 0, 4.3, 180), (24.7, 0, 9.6, 90), (2.3, 0, 19.5, 270))

    punti(s, nemici=[(8, 9), (18, 9), (9, 17), (17, 18), (23, 7)], bottino=[(3, 21)], distruttibili=[(5, 13), (20, 17), (15, 25)], inizio=(14, 0, 25))
    s.scrivi()


# ---- Cera: una sala lunga, con le nicchie delle candele ----------------------------------------------------------------------------------

def cera():
    s = Livello('prova', 'galleria_cera_campione', 'stanza media', (0, 0, 28, 28), [
        'Proposta di SNZ-38: una galleria media del tema «Cera» (piani 6-10 del primo dungeon), coi pezzi della grotta di oggi.',
        'Le candele grandi sono candele più grandi; colate, candelabri e pareti incrostate mancano al catalogo.',
        'Si apre coi comandi di prova: --luogo=galleria_cera_campione. La scrive prova/genera_gallerie.py.'],
        testa=('ambiente chiuso cripta', 'seme 39'))
    s.strati = 8
    celle = rettangoli(
        (6, 3, 23, 25),      # la sala lunga, 17 × 22
        (11, 1, 18, 3),      # verso nord
        (10, 25, 17, 27),    # verso sud
        (1, 10, 6, 16),      # verso ovest
        (23, 13, 27, 20),    # verso est
        (2, 18, 6, 24),      # la nicchia dell'altare, a sud-ovest
        (23, 4, 26, 10),     # la nicchia a nord-est
    )
    celle -= rettangoli((6, 3, 8, 5), (21, 23, 23, 25), (6, 16, 7, 18))
    controlla(s.nome, celle)
    scava(s, celle, {'nord': 15, 'sud': 14, 'ovest': 13, 'est': 17})

    # Le candele: grappoli a terra e sui sassi, le grandi davanti all'altare; ogni grappolo ha la sua luce calda.
    grappoli = [(3.2, 20.8, 'altare'), (24.8, 5.2, ''), (8, 10.2, ''), (21.5, 11, ''), (8.4, 22.6, ''), (18.2, 4.6, '')]
    for x, z, che in grappoli:
        for n, (dx, dz, scala) in enumerate(((0, 0, 1.6), (0.35, 0.2, 1.2), (-0.3, 0.25, 1), (0.15, -0.35, 0.8), (-0.2, -0.25, 1.3))):
            s.copia('candela', (x + dx, 0, z + dz, 37 * n), coda=f' scala {scala:g}')
        s.copia('luce_tavolo', (x, 0.8, z, 0))
    for x, z, scala in ((2.6, 19.2, 3), (2.6, 22.6, 3), (4.4, 20.9, 2.4)):
        s.copia('candela', (x, 0, z, 15), coda=f' scala {scala:g}')
    s.copia('grotta_sassi', (6.3, 0, 7.5, 270), (22.7, 0, 16.5, 90), (13, 0, 24.7, 0), (24.5, 0, 9.7, 0))
    s.marca('luce', 14, 0, 13, ' 0.5 10')

    punti(s, nemici=[(10, 8), (19, 8), (10, 19), (19, 20), (15, 14)], bottino=[(3, 21)], distruttibili=[(21, 15), (8, 13), (16, 23)], inizio=(13, 0, 25))
    s.scrivi()


if __name__ == '__main__':
    roccia_viva()
    cera()
