"""La bozza della città verticale nella roccia (SNZ-310): gioco/livelli/citta_verticale/citta_verticale.livello.

La città sale verso nord, nella parete della montagna, in cinque quote collegate da scalinate larghe che vanno a zig-zag:

    fondo (0)      l'accesso all'hub, la piazza con la fontana e l'orologio, il lago con la cascata (il pescatore), la locanda
    cengia (+3)    le due botteghe coi mercanti, il fabbro e l'erborista
    terrazzo (+6)  la gilda degli avventurieri con la sua torre, il posto dello chef
    balconata (+9) divisa in due da un crepaccio: a est le case, a ovest il posto della biblioteca; le unisce un ponte
    altare (+12)   in cima, l'altare col portale del dungeon

È una bozza coi pezzi che esistono già, come segnaposto: i terrapieni sono `contenimento`, la parete è un bordo di `contenimento`,
il ponte è una lastra di `contenimento_cima`, le botteghe sono gli edifici della città grande (SNZ-158), la gilda è `citta_bottega`
con `torre_guardia`, la locanda (SNZ-325) è `citta_taverna`, l'altare (SNZ-312) è il `portale` di oggi. I pezzi nuovi che li
sostituiranno sono nella lista di SNZ-310 (RAPPORTO.md).
Il luogo è di `tipo regione` finché è una bozza: così non entra fra i luoghi del gioco (PlaceMap) e la città di oggi resta l'unica.

Le righe `// zona <x> <z> <testo>` sono le scritte della pianta, per prova/anteprima_citta_verticale.py.

    python prova/genera_citta_verticale.py
"""
import os

QUI = os.path.dirname(os.path.abspath(__file__))
USCITA = os.path.join(QUI, '..', 'gioco', 'livelli', 'citta_verticale', 'citta_verticale.livello')

LARGO, PROFONDO, STRATI = 64, 100, 20
BORDO = 16                       # il bordo e la roccia: 4 m sopra la quota più alta (+12)

ALTARE, BALCONATA, TERRAZZO, CENGIA, FONDO = 12, 9, 6, 3, 0
FASCE = [(1, 12, ALTARE), (13, 30, BALCONATA), (31, 52, TERRAZZO), (53, 74, CENGIA), (75, 98, FONDO)]
PIAZZA_ALTARE_X = (12, 45)       # fuori, alla quota dell'altare, è roccia
CREPACCIO_X = (25, 30)           # le colonne del crepaccio della balconata, col fondo a +3; a sud lo chiude la roccia
PONTE_Z = (21, 24)               # le righe del ponte, a +9, sopra il crepaccio
LAGO = (4, 19, 80, 95)           # x0, x1, z0, z1 del lago; a ovest, nella roccia, la cascata
PONTILE = (12, 80)               # l'origine del pontile, sulla riva nord, verso sud
PIAZZA = (22, 45, 76, 97)        # la piazza del fondo, di sentiero

# Le scalinate larghe (5 × 6 celle, 3 m): la prima colonna, la prima riga (quella in cima) e la quota da cui partono.
SCALINATE = [(36, 75, FONDO), (4, 53, CENGIA), (50, 31, TERRAZZO), (18, 13, BALCONATA)]

# Gli edifici: nome, x e z della cella più a nord-ovest, gradi, quota, larghezza e profondità una volta girati, il lato del retro.
# Il retro di un edificio è una fila senza pavimento sotto la gronda: la si riempie di roccia fino alla gronda, così fra il muro
# e la parete non resta un vicolo di 1 m in cui incastrarsi.
EDIFICI = [
    ('citta_fabbro', 16, 53, 180, CENGIA, 14, 16, 'nord'),
    ('citta_erborista', 44, 53, 180, CENGIA, 14, 16, 'nord'),
    ('citta_bottega', 24, 31, 180, TERRAZZO, 14, 16, 'nord'),   # la gilda, segnaposto
    ('citta_taverna', 47, 78, 90, FONDO, 16, 21, 'est'),         # la locanda (SNZ-325), segnaposto
]
GRONDA = 5                       # il retro pieno fino a quota + 5: la gronda sta nello strato quota + 6


def forma():
    """Per ogni colonna: ('passo', quota) dove si cammina, ('roccia', altezza) dove è pieno."""
    colonne = {}
    for x in range(LARGO):
        for z in range(PROFONDO):
            if x in (0, LARGO - 1) or z in (0, PROFONDO - 1):
                colonne[(x, z)] = ('roccia', BORDO)
                continue
            quota = next(q for z0, z1, q in FASCE if z0 <= z <= z1)
            if quota == ALTARE and not PIAZZA_ALTARE_X[0] <= x <= PIAZZA_ALTARE_X[1]:
                colonne[(x, z)] = ('roccia', BORDO)
            elif quota == BALCONATA and CREPACCIO_X[0] <= x <= CREPACCIO_X[1]:
                if z == 30:
                    colonne[(x, z)] = ('roccia', BORDO)
                elif PONTE_Z[0] <= z <= PONTE_Z[1]:
                    colonne[(x, z)] = ('ponte', BALCONATA)
                else:
                    colonne[(x, z)] = ('passo', CENGIA)
            elif quota == FONDO and x <= LAGO[0] - 1 and LAGO[2] <= z <= LAGO[3]:
                colonne[(x, z)] = ('roccia', BORDO)
            else:
                colonne[(x, z)] = ('passo', quota)
    for _, x0, z0, gradi, quota, largo, profondo, retro in EDIFICI:
        fila = [(x, z0) for x in range(x0, x0 + largo)] if retro == 'nord' else [(x0 + largo - 1, z) for z in range(z0, z0 + profondo)]
        for cella in fila:
            colonne[cella] = ('roccia', quota + GRONDA)
    return colonne


def quota_passo(colonne, cella):
    voce = colonne.get(cella)
    return voce[1] if voce and voce[0] in ('passo', 'ponte') else None


def terra(x, z):
    """Il pezzo dello strato 0 del fondo."""
    x0, x1, z0, z1 = LAGO
    if x0 <= x <= x1 and z0 <= z <= z1:
        nord, sud, est = z == z0, z == z1, x == x1
        if nord and est:
            return 'a'           # angolo: terra a nord e a est
        if sud and est:
            return 'A'           # angolo: terra a sud e a est
        if nord:
            return 'n'
        if sud:
            return 's'
        if est:
            return 'r'
        px, pz = PONTILE
        if px - 1 <= x <= px + 1 and pz + 1 <= z <= pz + 3:
            return 'b'           # sotto il pontile si cammina nell'acqua bassa
        return 'l'
    if PIAZZA[0] <= x <= PIAZZA[1] and PIAZZA[2] <= z <= PIAZZA[3]:
        return 'v'
    return 'e'


def celle(colonne):
    pieno = {}
    for (x, z), (tipo, alto) in colonne.items():
        if tipo == 'roccia':
            pieno[(x, 0, z)] = 'C'
            for s in range(1, alto + 1):
                pieno[(x, s, z)] = 'B' if alto == BORDO else ('C' if s < alto else 'K')
        elif tipo == 'ponte':
            for s in range(0, CENGIA):
                pieno[(x, s, z)] = 'C'
            pieno[(x, CENGIA, z)] = 'K'
            pieno[(x, alto, z)] = 'K'
        elif alto == FONDO:
            pieno[(x, 0, z)] = terra(x, z)
        else:
            for s in range(0, alto):
                pieno[(x, s, z)] = 'C'
            pieno[(x, alto, z)] = 'K'
    return pieno


def arrivi():
    """I lati da cui si arriva in cima a una scalinata: lì niente parapetto."""
    return {((x, z0 - 1), (x, z0)) for x0, z0, _ in SCALINATE for x in range(x0, x0 + 5)}


def parapetti(colonne):
    """Un parapetto su ogni lato da cui si cadrebbe: fra una colonna in cui si cammina e la vicina più bassa."""
    righe = []
    liberi = arrivi()
    for x in range(LARGO):
        for z in range(PROFONDO):
            alto = quota_passo(colonne, (x, z))
            if not alto:
                continue
            for dx, dz in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                vicino = quota_passo(colonne, (x + dx, z + dz))
                if vicino is None or vicino >= alto or ((x, z), (x + dx, z + dz)) in liberi:
                    continue
                if dz:
                    righe.append(f'parapetto {x + 0.5:g} {alto} {z + max(dz, 0)} 0')
                else:
                    righe.append(f'parapetto {x + max(dx, 0)} {alto} {z + 0.5:g} 90')
    return righe


def copie(colonne):
    righe = ['// Le scalinate larghe, a zig-zag su per la parete, coi muri d\'ala.']
    for x0, z0, base in SCALINATE:
        righe.append(f'scalinata_larga {x0 + 0.5:g} {base} {z0 + 0.5:g} 0')
        righe.append(f'muro_ala {x0 - 0.5:g} {base} {z0 + 0.5:g} 0')
        righe.append(f'muro_ala {x0 + 5.5:g} {base} {z0 + 0.5:g} 0')
    righe.append('// I parapetti sui bordi delle quote, del crepaccio e del ponte.')
    righe.extend(parapetti(colonne))
    px, pz = PONTILE
    righe += [
        '// Il fondo: la cascata nella roccia a ovest, il lago col pontile del pescatore, la fontana in mezzo alla piazza.',
        f'cascata {LAGO[0]} 0 88 270',
        f'pontile {px} 0 {pz} 0',
        'barile 14.6 0 78.4 30',
        'cesto 15.6 0 78.6 10',
        'fontana 31 0 87 0',
        '// Il mercante casuale: un carretto sulla piazza, accanto all\'ingresso.',
        'carrello 25 0 92 200',
        'sacchi 24 0 93.6 15',
        'cesto 26.4 0 93.8 60',
        '// Le case del fondo, con la schiena contro la cengia.',
        'casa_schiera_7 25.5 0 80.5 0',
        'casa_schiera_6 32 0 80.5 0',
        'lanterna_strada 21.5 0 85.5 0',
        'lanterna_strada 44.5 0 82.5 0',
        'lanterna_strada 28.5 0 97.5 0',
        'lanterna_strada 34.5 0 97.5 0',
        '// La cengia delle botteghe.',
        'lanterna_strada 12.5 3 73.2 0',
        'lanterna_strada 33.5 3 73.2 0',
        'lanterna_strada 60.5 3 73.2 0',
        'panca 33.2 3 63 90',
        'pianta_vaso 31.5 3 69.6 20',
        'pianta_alta 42.4 3 69.6 70',
        '// Il terrazzo della gilda: la torre accanto alla sala, l\'insegna e lo stendardo, la bacheca degli incarichi.',
        'torre_guardia 42 6 39 0',
        'insegna_gilda 31 6 47.4 0',
        'stendardo_gilda 39 6 39.3 0',
        'bacheca_incarichi 21 6 48 0',
        'casa_schiera_7 59.5 6 36.5 0',
        'lanterna_strada 22.5 6 51.2 0',
        'lanterna_strada 46.5 6 51.2 0',
        '// La balconata: le case a est, il ponte sul crepaccio.',
        'casa_schiera_8 50 9 18.5 0',
        'casa_schiera_6 58 9 18.5 0',
        'lanterna_strada 23.5 9 20.3 0',
        'lanterna_strada 31.5 9 25.7 0',
        'lanterna_strada 40.5 9 29.2 0',
        'pianta_vaso 44.5 9 22.5 40',
        'panca 41 9 15 0',
        '// L\'altare in cima, col portale del dungeon (segnaposto del modello di SNZ-312), fra due fuochi.',
        'portale 29 12 2.7 180',
        'torcia_palo 25.5 12 3.5 0',
        'torcia_palo 32.5 12 3.5 0',
        'panca 40 12 8 90',
        'panca 16 12 8 90',
    ]
    return righe


def zone():
    """Le scritte della pianta: x, z, testo."""
    return [
        (31, 95, 'accesso all\'hub (sul bordo sud)'),
        (31, 90, 'piazza e fontana'),
        (35, 93, 'orologio, 4 × 4 m libero'),
        (25, 91, 'mercante casuale (posto libero)'),
        (12, 88, 'lago, cascata e pescatore (posto libero)'),
        (54, 88, 'locanda (SNZ-325, posto)'),
        (23, 60, 'fabbro'),
        (51, 60, 'erborista'),
        (31, 38, 'gilda degli avventurieri'),
        (15, 38, 'chef (posto libero)'),
        (8, 21, 'biblioteca (posto libero)'),
        (27, 22, 'ponte'),
        (27, 16, 'crepaccio'),
        (52, 25, 'case'),
        (29, 7, 'altare e portale (SNZ-312)'),
    ]


def testo():
    colonne = forma()
    pieno = celle(colonne)
    righe = [
        'sanzen-livello 1',
        '// La città verticale nella roccia (SNZ-310), bozza coi pezzi di oggi come segnaposto: cinque quote nella parete, da 0 a +12,',
        '// unite da scalinate a zig-zag e da un ponte sul crepaccio; in cima l\'altare col portale. Di tipo regione finché è una bozza.',
        '// La scrive prova/genera_citta_verticale.py.',
    ]
    righe += [f'// zona {x} {z} {scritta}' for x, z, scritta in zone()]
    righe += [
        'nome citta_verticale',
        'tipo regione',
        'ambiente aperto autunno',
        'seme 310',
        f'dimensioni {LARGO} {STRATI} {PROFONDO}',
        '',
        'legenda',
        'e terreno_erba',
        'v sentiero',
        'B contenimento',
        'C contenimento',
        'K contenimento_cima',
        'l laghetto',
        'b laghetto_basso',
        'n laghetto_riva 0',
        's laghetto_riva 180',
        'r laghetto_riva 270',
        'a laghetto_angolo 270',
        'A laghetto_angolo 180',
        '',
    ]
    for s in range(STRATI):
        if not any(chiave[1] == s for chiave in pieno):
            continue
        righe.append(f'strato {s}')
        for z in range(PROFONDO):
            righe.append(''.join(pieno.get((x, s, z), '.') for x in range(LARGO)))
        righe.append('')
    righe.append('semina')
    righe.append('erba_alta 0.4 su terreno_erba')
    righe.append('foglie_a_terra 0.1 su terreno_erba sentiero')
    righe.append('fiore_bianco 0.03 su terreno_erba')
    righe.append('fiore_viola 0.03 su terreno_erba')
    righe.append('')
    righe.append('edifici')
    for nome, x0, z0, gradi, quota, *_ in EDIFICI:
        righe.append(f'{nome} {x0} {z0} {gradi} quota {quota}' if quota else f'{nome} {x0} {z0} {gradi}')
    righe.append('')
    righe.append('copie')
    righe.extend(copie(colonne))
    righe.append('')
    righe.append('marcatori')
    righe.append('inizio 44 1 88  // davanti alla porta della locanda: si comincia in città')
    righe.append('portale 28 13 4  // davanti al portale, sulla terrazza dell\'altare')
    return '\n'.join(righe) + '\n'


if __name__ == '__main__':
    os.makedirs(os.path.dirname(USCITA), exist_ok=True)
    with open(USCITA, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo())
