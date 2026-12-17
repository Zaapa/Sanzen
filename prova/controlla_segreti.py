"""Il controllo delle zone segrete del dungeon (SNZ-226): per ogni tema di gioco/dati/biomi.json, ogni pezzo `secret` del suo gruppo.

Per ognuno, dal .livello (le celle di pavimento dello strato 0, i marcatori e le copie):
  - ha una sola uscita, e si attacca solo a una stanza normale (`neighbors` è ["room"] in gruppo.json);
  - ha almeno un punto `bottino`, e tutti stanno dietro una strettoia larga 2 celle (la fenditura): togliendo quelle due celle nessun
    bottino si raggiunge più dall'uscita, e nessuna cella da sola basta a chiudere la via. È la prova che la camera col premio è
    raggiungibile solo dal passaggio nascosto;
  - la fenditura è nascosta senza magie, in uno dei due modi del generatore (prova/genera_stanze_dungeon.py):
      'tenda'   una tenda di radici (`radici_pendenti`) o una cascata di cera (`cera_colata_parete*`) davanti alla fenditura, dalla parte
                dell'uscita;
      'spigolo' nessun punto della fenditura si vede dall'uscita: ogni raggio che entra dal vano dell'uscita (da qualunque punto di là) e
                arriva alla fenditura passa per la roccia. È il caso più sfavorevole, con la sola volta dell'uscita e niente davanti:
                attaccata alla stanza di là, con due volte schiena a schiena, se ne vede ancora meno.

    python prova/controlla_segreti.py

Esce con 1 se una zona segreta non passa, e dice perché.
"""
import json
import math
import os
import re
import sys
from collections import deque

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GIOCO = os.path.join(RADICE, 'gioco')
TENDE = ('radici_pendenti', 'cera_colata_parete', 'cera_colata_parete_alta')
PASSO = 0.05


def leggi(percorso):
    """Le celle di pavimento dello strato 0, le uscite (lato, x, z, larga), i punti bottino e le copie."""
    celle, uscite, bottino, copie, legenda = set(), [], [], [], {}
    sezione, strato, riga_z = None, None, 0
    larga = lunga = 0
    for riga in open(percorso, encoding='utf-8'):
        riga = riga.rstrip('\n')
        pulita = riga.split('//')[0].strip()
        if riga.startswith('dimensioni'):
            _, larga, _, lunga = riga.split()[:4]
            larga, lunga = int(larga), int(lunga)
            continue
        if sezione == 'strato' and pulita and re.fullmatch(r'[^\s]+', pulita) and not re.fullmatch(r'strato \d+', pulita) and len(pulita) == larga:
            if strato == 0:
                for x, c in enumerate(pulita):
                    if c != '.':
                        celle.add((x, riga_z))
            riga_z += 1
            continue
        if not pulita:
            continue
        m = re.fullmatch(r'strato (\d+)', pulita)
        if m:
            sezione, strato, riga_z = 'strato', int(m.group(1)), 0
            continue
        if re.fullmatch(r'[a-z]+', pulita):
            sezione = pulita
            continue
        parole = pulita.split()
        if sezione == 'legenda':
            legenda[parole[0]] = parole[1]
        elif sezione == 'copie':
            copie.append((parole[0], float(parole[1]), float(parole[2]), float(parole[3]), float(parole[4])))
        elif sezione == 'marcatori':
            if parole[0] == 'uscita':
                largo = int(parole[parole.index('larga') + 1]) if 'larga' in parole else 2
                uscite.append((parole[1], int(parole[2]), int(parole[4]), largo))
            elif parole[0] == 'bottino':
                bottino.append((int(parole[1]), int(parole[3])))
    return celle, uscite, bottino, copie, larga, lunga


def raggiungibili(celle, da, tolte=frozenset()):
    visti, coda = set(), deque(c for c in da if c in celle and c not in tolte)
    visti.update(coda)
    while coda:
        x, z = coda.popleft()
        for dx, dz in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            c = (x + dx, z + dz)
            if c in celle and c not in tolte and c not in visti:
                visti.add(c)
                coda.append(c)
    return visti


def celle_uscita(lato, x, z, largo):
    return [(x + i, z) if lato in ('nord', 'sud') else (x, z + i) for i in range(largo)]


def strettoia(celle, uscita, bottino):
    """La fenditura: le coppie di celle vicine che, tolte, staccano tutto il bottino dall'uscita. None se basta una cella sola."""
    chiude = lambda tolte: not (set(bottino) & raggiungibili(celle, uscita, tolte))
    if not chiude(frozenset()):
        if any(chiude(frozenset({c})) for c in celle if c not in uscita):
            return None
        coppie = [frozenset({c, (c[0] + dx, c[1] + dz)}) for c in celle for dx, dz in ((1, 0), (0, 1))
                  if (c[0] + dx, c[1] + dz) in celle and c not in uscita and (c[0] + dx, c[1] + dz) not in uscita]
        return [q for q in coppie if chiude(q)]
    return []


def si_vede(celle, lato, x, z, largo, larga, lunga, bersagli):
    """Se un raggio entra dal vano dell'uscita e arriva a una delle celle bersaglio restando nel pavimento."""
    # Il bordo esterno del vano: chi sta di là vede dentro solo da lì, e oltre il bordo c'è spazio aperto.
    if lato == 'sud':
        bordo = [(x + t, z + 1.0) for t in frange(0, largo)]
    elif lato == 'nord':
        bordo = [(x + t, z) for t in frange(0, largo)]
    elif lato == 'est':
        bordo = [(x + 1.0, z + t) for t in frange(0, largo)]
    else:
        bordo = [(x, z + t) for t in frange(0, largo)]
    punti = [(i + a, k + b) for i, k in bersagli for a in frange(0.05, 0.95, 0.1) for b in frange(0.05, 0.95, 0.1)]
    for sx, sz in bordo:
        for tx, tz in punti:
            lungo = math.hypot(tx - sx, tz - sz)
            n = max(1, int(lungo / PASSO))
            libero = True
            for j in range(1, n):
                px, pz = sx + (tx - sx) * j / n, sz + (tz - sz) * j / n
                if (math.floor(px), math.floor(pz)) not in celle:
                    libero = False
                    break
            if libero:
                return (sx, sz), (tx, tz)
    return None


def frange(a, b, passo=PASSO):
    n = int(round((b - a) / passo))
    return [a + passo * i for i in range(n + 1)]


def controlla(gruppo, voce, cartella):
    errori, nome = [], voce['id']
    celle, uscite, bottino, copie, larga, lunga = leggi(os.path.join(cartella, nome + '.livello'))
    if voce.get('neighbors') != ['room']:
        errori.append(f'{gruppo}/{nome}: neighbors {voce.get("neighbors")}, la zona segreta si attacca solo a una stanza normale (["room"])')
    if len(uscite) != 1:
        return errori + [f'{gruppo}/{nome}: {len(uscite)} uscite, ne serve una sola'], None
    if not bottino:
        return errori + [f'{gruppo}/{nome}: nessun punto bottino'], None
    lato, x, z, largo = uscite[0]
    uscita = celle_uscita(lato, x, z, largo)
    fuori = [b for b in bottino if b not in raggiungibili(celle, uscita)]
    if fuori:
        return errori + [f'{gruppo}/{nome}: bottino che dall\'uscita non si raggiunge {fuori}'], None
    colli = strettoia(celle, uscita, bottino)
    if colli is None:
        return errori + [f'{gruppo}/{nome}: una cella sola chiude la via al premio: il passaggio è più stretto di 2 m'], None
    if not colli:
        return errori + [f'{gruppo}/{nome}: il premio si raggiunge senza passare da una fenditura'], None
    # La fenditura è la coppia con la roccia da tutti e due i fianchi: le celle appena prima e appena dopo, che pure chiudono la via, no.
    def fianchi_di_roccia(q):
        (ax, az), (bx, bz) = sorted(q)
        return ((ax - 1, az) not in celle and (bx + 1, bz) not in celle) if az == bz else ((ax, az - 1) not in celle and (bx, bz + 1) not in celle)
    porte = [q for q in colli if fianchi_di_roccia(q)]
    if not porte:
        return errori + [f'{gruppo}/{nome}: la via al premio si stringe a 2 celle, ma non in una fenditura nella roccia'], None
    porta = min(porte, key=lambda q: min(math.dist(c, b) for c in q for b in bottino))
    cx = sum(c[0] + 0.5 for c in porta) / 2
    cz = sum(c[1] + 0.5 for c in porta) / 2
    tende = [c for c in copie if c[0] in TENDE and abs(c[1] - cx) <= 1.0 and abs(c[3] - cz) <= 1.0]
    visto = si_vede(celle, lato, x, z, largo, larga, lunga, porta)
    if tende:
        modo = 'tenda'
    elif visto is None:
        modo = 'spigolo'
    else:
        da, a = visto
        return errori + [f'{gruppo}/{nome}: la fenditura {sorted(porta)} si vede dall\'uscita (da {da[0]:.2f} {da[1]:.2f} a {a[0]:.2f} {a[1]:.2f}) '
                         'e non ha una tenda di radici o di cera davanti'], None
    return errori, (modo, sorted(porta), len(bottino))


def main():
    biomi = json.load(open(os.path.join(GIOCO, 'dati', 'biomi.json'), encoding='utf-8'))['entries']
    tutti, quante = [], 0
    for bioma in biomi:
        for tema in bioma.get('themes', []):
            gruppo = tema['roomGroup']
            cartella = os.path.join(GIOCO, 'livelli', 'stanze', gruppo)
            voci = [v for v in json.load(open(os.path.join(cartella, 'gruppo.json'), encoding='utf-8'))['entries'] if v['role'] == 'secret']
            modi = set()
            for voce in voci:
                errori, esito = controlla(gruppo, voce, cartella)
                tutti += errori
                quante += 1
                if esito:
                    modo, porta, punti = esito
                    modi.add(modo)
                    print(f'{"ok" if not errori else "NO"} {gruppo}/{voce["id"]}: fenditura {porta}, nascosta «{modo}», {punti} bottino solo di là')
            if len(voci) < 2:
                tutti.append(f'{gruppo}: {len(voci)} zone segrete, ne servono almeno 2')
            if len(modi) < 2 and voci:
                tutti.append(f'{gruppo}: le zone segrete si scoprono in un modo solo ({", ".join(sorted(modi))})')
    for e in tutti:
        print('  ' + e)
    print(f'{quante} zone segrete, {len(tutti)} problemi')
    return 1 if tutti else 0


if __name__ == '__main__':
    sys.exit(main())
