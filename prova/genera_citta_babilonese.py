"""La bozza della città babilonese sulla parete della montagna (SNZ-355): mockups/proposte/snz-355/citta_babilonese.livello.

È la pianta da approvare, non il livello finale (quello è la card 3, dopo l'approvazione): sei terrazze a quote di 3 m, dal fondo (0) alla
terrazza dell'altare (+15), collegate da scalinate larghe 10 m; il ruscello scende sul lato est dalla cascata in cima al lago in fondo, e due
ponti lo attraversano. Gli edifici sono solo i loro volumi (`muro_pietra_chiara`), gli speroni di roccia sono `montagna_corta`, i pezzi sono
quelli del catalogo di oggi al posto di quelli babilonesi (SNZ-357): l'elenco di ciò che serve è nelle righe `// serve`.

Il file sta fuori da gioco/livelli finché è una bozza: il gioco non lo carica. Le righe `// zona`, `// serve`, `// domanda` e `// sezione` sono
commenti, che il gioco ignora; le legge prova/anteprima_quote.py per scrivere la pianta della proposta.

    python prova/genera_citta_babilonese.py
"""
import os

QUI = os.path.dirname(os.path.abspath(__file__))
USCITA = os.path.join(QUI, '..', 'mockups', 'proposte', 'snz-355', 'citta_babilonese.livello')

LARGO, PROFONDO, STRATI = 96, 124, 26
FIANCO = 2                       # la roccia sui fianchi est e ovest, in celle
MONTE = 6                        # la parete della montagna a nord, in celle
MONTE_ALTO = 25                  # quanto sale la roccia dei fianchi e della montagna, in strati
MURA_ALTE = 5                    # le mura a valle (sud), in strati
PORTA = range(44, 50)            # le colonne della porta della città, nelle mura a sud: l'accesso all'hub
# Le terrazze: (prima riga a nord, ultima riga a sud, quota in metri). Da nord (in alto) a sud (in basso).
TERRAZZE = [(6, 21, 15), (22, 39, 12), (40, 59, 9), (60, 77, 6), (78, 97, 3), (98, 121, 0)]
RUSCELLO = range(72, 76)         # le colonne del ruscello, largo 4: scende da nord al lago
LAGO = (64, 100, 90, 116)        # x0, z0, x1, z1 del lago in fondo
# Le scalinate: (prima colonna, prima riga a nord, quota da cui partono). Due scalinate_larga affiancate: 10 m di larghezza, 6 di profondità.
SCALINATE = [(42, 98, 0), (26, 78, 3), (52, 60, 6), (22, 40, 9), (42, 22, 12)]
PONTI = [(72, 88, 3), (72, 32, 12)]   # (prima colonna, prima riga, quota) dei ponti sul ruscello, 4 × 4

# Le zone: numero, tipo, x0, z0, x1, z1 (comprese), altezza in strati (edifici e roccia), nome, nota.
# Tipi: edificio (volume chiuso), posto (lotto libero per dopo la MVP), slargo, verde (giardino), sospeso (giardino che si vede e non
# si raggiunge), roccia (sperone), acqua, ponte.
ZONE = [
    (1, 'edificio', 8, 98, 27, 106, 6, 'Taverna e locanda', 'la sala coi tavoli per mangiare e bere, il bancone dell\'oste (lo chef) che vende piatti e bevande; sopra almeno 4 letti (PA-36): si comincia e si rinasce qui finché non c\'è l\'hub'),
    (2, 'slargo', 34, 106, 60, 119, 0, 'Piazza della fontana', 'la fontana con l\'acqua che si muove e il posto dell\'orologio grande; ci si ritrova in gruppo'),
    (3, 'posto', 24, 110, 31, 118, 0, 'Mercante casuale', 'posto libero, dopo la MVP: un banco con la tenda rossa'),
    (4, 'slargo', 42, 120, 51, 121, 0, 'Porta della città', 'portale con le mattonelle blu e il simbolo alato: l\'accesso all\'hub personale'),
    (5, 'acqua', 64, 100, 90, 116, 0, 'Lago della cascata', 'qui finisce il ruscello'),
    (6, 'posto', 58, 104, 63, 112, 0, 'Pescatore', 'posto libero, dopo la MVP: un banco su un piccolo molo nel lago, dove si comprano pescato e canne da pesca'),
    (7, 'edificio', 4, 112, 20, 119, 5, 'Case del fondo', 'non accessibili: porte chiuse, luci alle finestre'),
    (8, 'edificio', 8, 78, 19, 84, 5, 'Bottega del fabbro', 'mercante blacksmith; piccola e funzionale: bottega e bancone, niente stanze; tenda rossa sul fronte'),
    (9, 'edificio', 40, 78, 51, 84, 5, 'Bottega dell\'erborista', 'mercante herbalist; piccola e funzionale: bottega e bancone, niente stanze; tenda rossa sul fronte'),
    (10, 'edificio', 56, 78, 67, 84, 5, 'Bottega del mercante', 'piccola: bottega e bancone; compra e vende ciò che gli altri non prendono (posto per ND-14)'),
    (11, 'slargo', 6, 86, 70, 95, 0, 'Il mercato', 'la strada delle botteghe, coi banchi e le tende'),
    (12, 'ponte', 72, 88, 75, 91, 0, 'Ponte ad arco del mercato', 'sul ruscello, verso l\'alchimista'),
    (13, 'edificio', 80, 78, 91, 84, 5, 'Alchimista', 'oltre il ponte: bottega e bancone, con l\'orto delle erbe davanti'),
    (14, 'verde', 78, 86, 92, 96, 0, 'Orto dell\'alchimista', 'aiuole, palme e fiori'),
    (15, 'verde', 6, 60, 19, 70, 0, 'Orto pensile', 'aiuole e palme; lo chef sta nella taverna (zona 1)'),
    (16, 'edificio', 21, 60, 34, 68, 7, 'Case delle corti', 'non accessibili'),
    (17, 'verde', 36, 66, 50, 76, 0, 'Giardino pensile', 'palme, felci e rampicanti; uno slargo per il gruppo a metà salita'),
    (18, 'sospeso', 78, 60, 92, 77, 0, 'Giardini sospesi', 'si vedono dal mercato e dalla gilda, non ci si va'),
    (19, 'edificio', 44, 40, 70, 51, 10, 'Gilda degli avventurieri', 'la struttura più grande: sagoma alta, portale blu; la sala coi tavoli e il bancone delle segretarie, la bacheca delle quest del dungeon, il deposito personale, l\'albero della classe'),
    (31, 'slargo', 33, 40, 43, 51, 0, 'Dojo della gilda', 'il cortile della gilda, coperto a metà: si cambia la classe, si provano le armi sui manichini e ci si sfida fra giocatori'),
    (20, 'slargo', 34, 52, 70, 59, 0, 'Piazza della gilda', 'si arriva dalla scalinata proprio davanti al portone'),
    (21, 'roccia', 4, 46, 15, 57, 8, 'Sperone di roccia', 'divide la gilda dalle case; i rampicanti scendono'),
    (22, 'roccia', 78, 40, 92, 59, 10, 'Sperone del ruscello', 'la roccia da cui scende il ruscello'),
    (23, 'edificio', 6, 22, 19, 30, 6, 'Case alte', 'non accessibili'),
    (24, 'posto', 56, 22, 69, 31, 0, 'Biblioteca', 'posto libero, dopo la MVP: piena di libri, coi tavoli e il bancone della bibliotecaria (tomi magici e bastoni)'),
    (25, 'ponte', 72, 32, 75, 35, 0, 'Ponte ad arco della torre', 'sul ruscello, verso la torre'),
    (26, 'edificio', 80, 22, 89, 29, 14, 'Torre', 'si vede da tutta la città; in cima il fuoco'),
    (27, 'slargo', 78, 30, 92, 39, 0, 'Belvedere', 'da qui si guarda giù sul mercato e sul lago'),
    (28, 'slargo', 28, 6, 66, 21, 0, 'Terrazza dell\'altare', 'molto mistica: l\'altare col portale del dungeon (ND-02) contro la parete, da cui si parte e si torna; il cerchio di bracieri, la luce del portale, la cascata accanto; il posto per l\'ordalia (DG-23)'),
    (29, 'roccia', 4, 6, 23, 17, 10, 'Parete ovest della cima', ''),
    (30, 'roccia', 78, 6, 92, 19, 10, 'Parete est della cima', ''),
]

SERVE = [
    'terrazza_sabbia: la cima di una terrazza in pietra color sabbia, 1 × 1 m (al posto di contenimento_cima)',
    'contenimento_sabbia e contenimento_sabbia_fascia: il muro della terrazza, 1 × 1 m, liscio e con la fascia di mattonelle blu (al posto di contenimento)',
    'scalinata_sabbia: la scalinata larga 5 m e profonda 6, che sale 3 m (la rampa di scalinata_larga), coi suoi muri d\'ala',
    'parapetto_sabbia, parapetto_sabbia_lungo, parapetto_sabbia_angolo: le misure di parapetto, parapetto_lungo e parapetto_angolo',
    'ponte_arco: un ponte ad arco largo 4 m che scavalca 4 m di ruscello, coi parapetti',
    'ruscello (1 × 1 m, l\'acqua che scorre) e cascatella (larga 4 m, un salto di 3 m) che si incastrano; una cascata alta per la parete in cima',
    'portale_blu: il portale con le mattonelle blu, le decorazioni dorate e il simbolo alato, largo 6 m (porta della città e gilda)',
    'colonna_blu e fascia_blu: colonne e fasce di mattonelle smaltate per le facciate',
    'tenda_bottega: la tenda rossa sul fronte di una bottega, larga 6 m',
    'braciere: un braciere acceso con la sua luce (al posto della torcia)',
    'palma, palma_alta, felce, cespuglio_fiorito (rosa), rampicante (pende da un muro di 3 m), con più varianti',
    'vaso_grande: vasi e giare babilonesi per le terrazze',
    'per gli interni (card 3): bancone, tavoli e panche babilonesi, bacheca delle quest, manichini del dojo, scaffali di libri, il molo del pescatore',
    'altare mistico: cerchio di pietre incise, bracieri dalla fiamma fredda, rampicanti; il modello col portale è ND-02',
]

DOMANDE = [
    'Misura: sei terrazze di 3 m (dal fondo a +15), 96 × 124 m, scalinate larghe 10 m. Va bene, o la vuoi più alta? | Proposta: così; se serve più salita si aggiunge una terrazza in cima, senza cambiare il resto',
    'Le botteghe: oggi i mercanti sono il fabbro e l\'erborista. Teniamo loro due al mercato e aggiungiamo l\'alchimista (oltre il ponte) e un mercante generico come botteghe vuote? | Proposta: sì, i due mercanti di oggi e due botteghe in più, che si animano con le card dei mercanti',
    'Il lato a valle (sud): mura basse con la porta e la vista sulla valle e sulle montagne lontane, oppure la città chiusa in una gola? | Proposta: mura basse e la valle lontana, per la luce del tramonto',
    'Acqua: il ruscello scende sul lato est, con una piccola cascata a ogni terrazza, fino al lago in fondo; due ponti ad arco. Va bene sul lato, o la vuoi al centro dietro l\'altare? | Proposta: sul lato est, così la scalinata centrale resta libera per i gruppi',
]

SEZIONI = [(47, 'L\'asse delle scalinate centrali, dalla porta all\'altare'), (73, 'Il ruscello: le cascatelle da una terrazza all\'altra e il lago')]


def quota_di(z):
    for z0, z1, q in TERRAZZE:
        if z0 <= z <= z1:
            return q
    return None


def zona_in(x, z, tipi):
    for zona in ZONE:
        _, tipo, x0, z0, x1, z1, *_ = zona
        if tipo in tipi and x0 <= x <= x1 and z0 <= z <= z1:
            return zona
    return None


def bordo(x, z):
    """L'altezza della roccia o delle mura in quella colonna, o None se non è bordo."""
    if z >= PROFONDO - 2:
        return None if x in PORTA else MURA_ALTE
    if x < FIANCO or x >= LARGO - FIANCO or z < MONTE:
        return MONTE_ALTO
    return None


def acqua(x, z):
    """La quota dell'acqua in quella colonna (il piano su cui sta, uno sotto la terrazza), o None."""
    x0, z0, x1, z1 = LAGO
    if x0 <= x <= x1 and z0 <= z <= z1:
        return 0
    q = quota_di(z)
    if x in RUSCELLO and q is not None and z < z0 and not ponte(x, z):
        return max(q - 1, 0)
    return None


def ponte(x, z):
    return any(x0 <= x < x0 + 4 and z0 <= z < z0 + 4 for x0, z0, _ in PONTI)


def cima(x, z):
    """Dove si cammina in quella colonna, in metri, o None (bordo o acqua)."""
    if bordo(x, z) is not None or acqua(x, z) is not None:
        return None
    if z >= PROFONDO - 2:
        return 0
    return quota_di(z)


def celle():
    pieno = {}
    for x in range(LARGO):
        for z in range(PROFONDO):
            alto = bordo(x, z)
            if alto is not None:
                for s in range(0, alto + 1):
                    pieno[(x, s, z)] = 'B'
                continue
            w = acqua(x, z)
            if w is not None:
                for s in range(0, w):
                    pieno[(x, s, z)] = 'C'
                pieno[(x, w, z)] = 'w'
                continue
            q = cima(x, z)
            verde = zona_in(x, z, ('verde', 'sospeso'))
            if ponte(x, z):
                # Il ponte: l'impalcato alla quota della terrazza, l'acqua sotto.
                for s in range(0, q - 1):
                    pieno[(x, s, z)] = 'C'
                pieno[(x, q - 1, z)] = 'w'
                pieno[(x, q, z)] = 'K'
                continue
            for s in range(0, q):
                pieno[(x, s, z)] = 'C'
            if q == 0:
                pieno[(x, 0, z)] = 'e' if verde else 'v'
            else:
                pieno[(x, q, z)] = 'g' if verde else 'K'
            casa = zona_in(x, z, ('edificio',))
            if casa:
                for s in range(q + 1, q + 1 + casa[6]):
                    pieno[(x, s, z)] = 'M'
    return pieno


def arrivi():
    """I lati da cui si arriva in cima a una scalinata: lì niente parapetto."""
    lati = set()
    for x0, z0, _ in SCALINATE:
        for x in range(x0, x0 + 10):
            lati.add(((x, z0 - 1), (x, z0)))
    return lati


def piena(x, z):
    """Se sulla colonna c'è un volume (un edificio): i suoi lati sono muri, non bordi da cui si cade."""
    return zona_in(x, z, ('edificio',)) is not None


def parapetti():
    """Un parapetto su ogni lato da cui si cadrebbe: fra una colonna e la vicina più bassa (anche l'acqua del ruscello)."""
    righe = []
    liberi = arrivi()
    for x in range(LARGO):
        for z in range(PROFONDO):
            alto = cima(x, z)
            if not alto or piena(x, z):
                continue
            for dx, dz in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                vx, vz = x + dx, z + dz
                if bordo(vx, vz) is not None or ((x, z), (vx, vz)) in liberi:
                    continue
                vicino = cima(vx, vz)
                if vicino is None:
                    vicino = acqua(vx, vz)
                if vicino is None or vicino >= alto:
                    continue
                if dz:
                    righe.append(f'parapetto {x + 0.5:g} {alto} {z + max(dz, 0)} 0')
                else:
                    righe.append(f'parapetto {x + max(dx, 0)} {alto} {z + 0.5:g} 90')
    return righe


def copie():
    righe = ['// Le scalinate: due scalinate_larga affiancate (10 m), coi muri d\'ala; salgono verso nord.']
    for x0, z0, base in SCALINATE:
        for dx in (0, 5):
            righe.append(f'scalinata_larga {x0 + dx + 0.5:g} {base} {z0 + 0.5:g} 0')
        righe.append(f'muro_ala {x0 - 0.5:g} {base} {z0 + 0.5:g} 0')
        righe.append(f'muro_ala {x0 + 10.5:g} {base} {z0 + 0.5:g} 0')
    righe.append('// Gli speroni di roccia: montagna_corta (4 × 4 m, alta 10), dal fondo della loro terrazza.')
    for _, tipo, x0, z0, x1, z1, *_ in ZONE:
        if tipo != 'roccia':
            continue
        q = quota_di(z0)
        for x in range(x0, x1 + 1 - 3, 4):
            for z in range(z0, z1 + 1 - 3, 4):
                righe.append(f'montagna_corta {x + 2} {q} {z} 0')
    righe.append('// La cascata scende dalla parete in cima nel ruscello.')
    righe.append(f'cascata_stretta {RUSCELLO[0] + 2} 15 {MONTE - 4} 0')
    righe.append('// La fontana della piazza, il pontile del pescatore.')
    righe.append('fontana 47 0 112 0')
    righe.append('pontile 62.5 0 106 90')
    righe.append('// L\'altare: il portale contro la parete, i bracieri (per ora torce su palo) ai lati e lungo la salita.')
    righe.append('portale 47 15 7.7 180')
    for x, y, z in ((41, 15, 9), (53, 15, 9), (41, 15, 16), (53, 15, 16), (40.5, 12, 28.5), (53.5, 12, 28.5), (51.5, 9, 55.5), (62.5, 9, 55.5),
                    (25.5, 3, 84.5), (36.5, 3, 84.5), (40.5, 0, 104.5), (53.5, 0, 104.5), (42.5, 0, 119.5), (51.5, 0, 119.5)):
        righe.append(f'torcia_palo {x:g} {y} {z:g} 0')
    righe.append('// I manichini del dojo della gilda.')
    for x, z in ((35.5, 42.5), (38.5, 42.5), (41.5, 42.5)):
        righe.append(f'manichino_allenamento {x:g} 9 {z:g} 180')
    righe.append('// Le palme dei giardini (per ora alberi d\'arancio).')
    for x, y, z in ((39, 6, 68), (47, 6, 70), (43, 6, 74), (82, 3, 90), (88, 3, 93), (84, 6, 66), (88, 6, 72), (36, 0, 108), (58, 0, 116),
                    (30, 15, 12), (64, 15, 12), (82, 12, 36), (90, 12, 33)):
        righe.append(f'albero_arancio {x} {y} {z} 0')
    righe.append('// Parapetti su ogni bordo da cui si cadrebbe, anche lungo il ruscello e sui ponti.')
    righe.extend(parapetti())
    righe.append('// La porta della città è chiusa sul bordo da un limite, finché il viaggio verso l\'hub non c\'è.')
    for x in PORTA:
        righe.append(f'limite {x + 0.5:g} 0 {PROFONDO} 0')
    return righe


def testo():
    pieno = celle()
    righe = [
        'sanzen-livello 1',
        '// La città babilonese sulla parete della montagna (SNZ-355): la BOZZA della pianta, da approvare prima di costruire il livello.',
        '// Sei terrazze a quote di 3 m, dal fondo (0) all\'altare (+15); scalinate larghe 10 m; il ruscello a est, dalla cascata al lago.',
        '// Gli edifici sono solo volumi, i pezzi sono quelli di oggi al posto di quelli babilonesi (SNZ-357). Lo scrive prova/genera_citta_babilonese.py.',
    ]
    for zona in ZONE:
        n, tipo, x0, z0, x1, z1, alto, nome, nota = zona
        righe.append(f'// zona {n} {tipo} {x0} {z0} {x1} {z1} {alto} | {nome} | {nota}')
    for voce in SERVE:
        righe.append(f'// serve {voce}')
    for voce in DOMANDE:
        righe.append(f'// domanda {voce}')
    for x, nome in SEZIONI:
        righe.append(f'// sezione {x} | {nome}')
    righe += [
        'nome citta_babilonese',
        'tipo citta',
        'ambiente aperto autunno',
        'seme 355',
        f'dimensioni {LARGO} {STRATI} {PROFONDO}',
        '',
        'legenda',
        'B contenimento',
        'C contenimento',
        'K contenimento_cima',
        'M muro_pietra_chiara',
        'v sentiero',
        'e terreno_erba',
        'g terreno_erba',
        'w laghetto',
        '',
    ]
    for s in range(STRATI):
        if not any(chiave[1] == s for chiave in pieno):
            continue
        righe.append(f'strato {s}')
        for z in range(PROFONDO):
            righe.append(''.join(pieno.get((x, s, z), '.') for x in range(LARGO)))
        righe.append('')
    righe.append('copie')
    righe.extend(copie())
    righe.append('')
    righe.append('marcatori')
    righe.append(f'uscita sud {PORTA[1]} 1 {PROFONDO - 1} larga 4  // la porta della città: l\'accesso all\'hub personale')
    righe.append('inizio 18 1 109  // davanti alla locanda')
    righe.append('portale 47 16 10  // davanti al portale, sulla terrazza dell\'altare')
    righe.append('mercante 12 4 87 blacksmith  // il fabbro, sul fronte della bottega')
    righe.append('mercante 44 4 87 herbalist  // l\'erborista, sul fronte della bottega')
    return '\n'.join(righe) + '\n'


if __name__ == '__main__':
    os.makedirs(os.path.dirname(USCITA), exist_ok=True)
    with open(USCITA, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo())
    print(os.path.relpath(USCITA, os.path.join(QUI, '..')).replace(os.sep, '/'))
