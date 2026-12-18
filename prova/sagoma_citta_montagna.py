"""La sagoma della città babilonese sulla montagna (SNZ-363, terza tornata): uno SCHIZZO per far approvare la forma alla
persona, prima di rifare il livello. Non è un livello del gioco: scrive un .livello di schizzo dove gli si dice (fuori da
gioco/livelli), e prova/vedute_livello.py ne fa le vedute.

    python prova/sagoma_citta_montagna.py <file.livello>

La forma (le richieste della persona del 18/12):
- la parete del monte, a conca, chiude la città a nord, a ovest e a est, e sale fino ai 31 m dei 32 strati; sopra, i pezzi di
  montagna di SNZ-136 ingranditi e, dietro l'altare, la vetta innevata. Niente muri dritti: ai lati scendono due speroni;
- mezza dentro: la gilda, la biblioteca, la taverna e le botteghe della roccia sono scavate nella parete, e dal fuori se ne
  vedono i portali e le file di finestre (qui le bocche scure);
- mezza fuori: le piazze sono a sbalzo nel vuoto, attaccate alla parete, a quote diverse (+10 il mercato, +15 ai lati, +20,
  l'altare a +26), rette da archi su pilastri o da mensole contro la parete; sotto si vede il vuoto fino al fondo valle;
- la cascata scende dalla cima lungo la parete fra le piazze; una scala lungo la parete porta dal mercato al fondo valle e
  al molo, sul fiume largo.
"""
import math
import os
import sys

LARGO, STRATI, PROFONDO = 96, 32, 150
CIELO = STRATI - 1
FIUME = (132, 145)


def rumore(x, z, passo, seme):
    """Rumore di valore liscio, da 0 a 1, deterministico."""
    def h(i, j):
        n = (i * 374761393 + j * 668265263 + seme * 1442695041) & 0xffffffff
        n = (n ^ (n >> 13)) * 1274126177 & 0xffffffff
        return ((n ^ (n >> 16)) & 0xffff) / 0xffff
    gx, gz = x / passo, z / passo
    i, j = int(math.floor(gx)), int(math.floor(gz))
    fx, fz = gx - i, gz - j
    fx, fz = fx * fx * (3 - 2 * fx), fz * fz * (3 - 2 * fz)
    a, b, c, d = h(i, j), h(i + 1, j), h(i, j + 1), h(i + 1, j + 1)
    return (a * (1 - fx) + b * fx) * (1 - fz) + (c * (1 - fx) + d * fx) * fz


def parete(x, s=0):
    """La riga della parete a quella quota: a conca, più avanti ai lati (gli speroni), irregolare; salendo si ritira
    (la roccia pende all'indietro), a balze."""
    d = (x + 0.5 - 48) / 48
    return int(74 + 50 * d ** 4 + 6 * (rumore(x, 0, 5, 21) - 0.5) - 0.7 * s - 4 * rumore(x, s, 4, 28))


# Le piazze sospese: x0, x1, quanto sporgono dalla parete, la quota, come stanno su ('archi' o 'mensole').
PIAZZE = [
    (26, 70, 26, 10, 'archi', 'il mercato'),
    (6, 30, 18, 15, 'mensole', 'la piazza della gilda'),
    (66, 90, 18, 15, 'mensole', 'la piazza della biblioteca'),
    (34, 62, 13, 20, 'archi', 'la piazza della taverna'),
    (41, 55, 9, 26, 'mensole', 'l\'altare'),
]
# Le facciate scavate: x0, x1, la quota del pavimento, quanto alte, e se hanno le finestre sopra.
FACCIATE = [(10, 24, 15, 6, 'gilda'), (72, 86, 15, 6, 'biblioteca'), (36, 46, 20, 5, 'taverna'), (52, 60, 20, 5, 'bottega'),
            (28, 34, 10, 4, 'bottega'), (62, 68, 10, 4, 'bottega'), (45, 51, 26, 5, 'portale')]


def scrivi(percorso):
    pieno = {}
    # La montagna: piena fino alla parete, alta fino al cielo con la cima irregolare; gli speroni scendono verso valle.
    for x in range(LARGO):
        zp = parete(x)
        for z in range(PROFONDO):
            if z < zp:
                alto = CIELO - int(4 * rumore(x, z, 6, 22))
                for s in range(0, alto + 1):
                    if z < parete(x, s):
                        pieno[(x, s, z)] = 'R'
                continue
            else:
                # Gli speroni ai lati, oltre il piede: scendono verso il fiume.
                lato = min(x, LARGO - 1 - x)
                fino = 10 - lato + 6 * (rumore(x, z, 5, 24) - 0.5)
                if fino <= 0 or z >= FIUME[0] - 1 + int(3 * rumore(x, z, 4, 25)):
                    continue
                alto = min(CIELO, int(4 + (CIELO - 4) * (1 - (z - zp) / (FIUME[0] - zp)) * (0.6 + 0.4 * rumore(x, z, 3, 26))))
            for s in range(0, alto + 1):
                pieno[(x, s, z)] = 'R'
    # Il fondo valle e il fiume, sotto.
    for x in range(LARGO):
        for z in range(PROFONDO):
            if (x, 0, z) in pieno:
                continue
            pieno[(x, 0, z)] = 'w' if FIUME[0] <= z <= FIUME[1] else 'e'
    # Le facciate scavate: il portale e le finestre rientrano di una cella, scuri; dentro, la sala nella roccia.
    for x0, x1, q, alto, nome in FACCIATE:
        for x in range(x0, x1 + 1):
            zp = parete(x, q)
            for s in range(q + 1, q + alto + 1):
                porta = (x - x0) % 4 in (1, 2) and s <= q + 3
                finestra = (x - x0) % 3 == 1 and s == q + alto - 1
                if porta or finestra:
                    for z in range(zp - 3, zp + 2):
                        pieno.pop((x, s, z), None)
                    pieno[(x, s, zp - 3)] = 'g'
    # Le piazze a sbalzo: la lastra, il bordo, e sotto gli archi o le mensole; sotto il resto è vuoto.
    for x0, x1, sporge, q, regge, _ in PIAZZE:
        for x in range(x0, x1 + 1):
            zp = parete(x, q)
            fuori = sporge - int(3 * rumore(x, 0, 4, 27)) if x in (x0, x1) else sporge
            for z in range(zp - 1, zp + fuori):
                for s in range(q + 1, CIELO + 1):
                    if pieno.get((x, s, z)) == 'R' and z >= zp - 1:
                        pieno.pop((x, s, z))
                pieno[(x, q, z)] = 'K'
                if z == zp + fuori - 1 or x in (x0, x1):
                    pieno[(x, q + 1, z)] = 'P'   # il parapetto
            zfine = zp + fuori - 1
            if regge == 'archi':
                # Pilastri ogni 6 colonne sul bordo fuori e a metà; fra l'uno e l'altro l'arco.
                for zz in (zfine, zp + fuori // 2):
                    passo = (x - x0) % 6
                    if passo == 0:
                        for s in range(0, q):
                            pieno[(x, s, zz)] = 'A'
                    else:
                        cala = {1: 3, 2: 1, 3: 1, 4: 1, 5: 3}[passo]
                        for s in range(q - cala, q):
                            pieno[(x, s, zz)] = 'A'
            else:
                # Le mensole: costole a triangolo contro la parete, ogni 4 colonne.
                if (x - x0) % 4 == 0:
                    for d in range(6):
                        for s in range(q - 6 + d, q):
                            pieno[(x, s, zp + d)] = 'A'
    # Le case sulle piazze: blocchi di muro col tetto piano, verso il bordo fuori.
    for x0, x1, sporge, q, _, nome in PIAZZE:
        if nome == "l'altare":
            continue
        for hx in range(x0 + 2, x1 - 4, 9):
            zp = parete(hx, q)
            for x in range(hx, hx + 5):
                for z in range(zp + sporge - 9, zp + sporge - 4):
                    for s in range(q + 1, q + 4 + (hx // 9) % 2):
                        pieno[(x, s, z)] = 'M'
    # La cascata: dalla cima lungo la parete, fra le piazze, fino al fondo valle.
    for s in range(1, CIELO + 1):
        for x in (47, 48):
            k = (x, s, parete(x, s))
            if k not in pieno:
                pieno[k] = 'a'
    # La scala lungo la parete a est del mercato: dal +10 al fondo valle.
    for i in range(10):
        x = 71 + i
        pieno[(x, 9 - i, parete(x, 9 - i))] = 'K'
        pieno[(x, 9 - i, parete(x, 9 - i) + 1)] = 'K'
    righe = ['sanzen-livello 1', '// Schizzo della sagoma (SNZ-363): lo scrive prova/sagoma_citta_montagna.py. Non è un livello del gioco.',
             'nome sagoma_citta', 'tipo citta', 'ambiente aperto autunno', f'dimensioni {LARGO} {STRATI} {PROFONDO}', '',
             'legenda', 'R contenimento', 'A bab_colonna', 'K bab_terrazza', 'P bab_parapetto', 'e terreno_erba', 'w laghetto',
             'a bab_cascata', 'g grotta_buio', 'M bab_muro_basso', '']
    # Solo la pelle: le celle con almeno una vicina vuota.
    pelle = {k: v for k, v in pieno.items() if any(
        (k[0] + dx, k[1] + ds, k[2] + dz) not in pieno for dx, ds, dz in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)))
        or k[0] in (0, LARGO - 1) or k[2] in (0, PROFONDO - 1)}
    for s in range(STRATI):
        if not any(k[1] == s for k in pelle):
            continue
        righe.append(f'strato {s}')
        for z in range(PROFONDO):
            righe.append(''.join(pelle.get((x, s, z), '.') for x in range(LARGO)))
        righe.append('')
    righe.append('copie')
    righe.append('// Sopra i 31 m il monte continua con le cime (solo da vedere): le creste sulla roccia, la vetta dietro l\'altare.')
    for x, z, giro, scala in ((12, 66, 180, 1.2), (30, 56, 180, 1.3), (66, 56, 180, 1.3), (84, 66, 180, 1.2),
                              (4, 96, 270, 1.1), (92, 96, 90, 1.1)):
        righe.append(f'vetta_larga {x} 0 {z} {giro} scala {scala:g}')
    righe.append('vetta_alta 48 0 56 180 scala 2.2')
    righe.append('vetta_larga -10 0 60 270 scala 1.4')
    righe.append(f'vetta_larga {LARGO + 10} 0 60 90 scala 1.4')
    righe.append('// Oltre il fiume la riva bassa e le montagne lontane.')
    for i, x in enumerate(range(0, LARGO + 1, 19)):
        righe.append(f'crinale_{"ab"[i % 2]} {x} 0 {PROFONDO - 1} 0')
    with open(percorso, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe) + '\n')


if __name__ == '__main__':
    scrivi(sys.argv[1])
    print(os.path.basename(sys.argv[1]))
