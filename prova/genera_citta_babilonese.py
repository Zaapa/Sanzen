"""La bozza della città babilonese sulla parete della montagna (SNZ-355): mockups/proposte/snz-355/citta_babilonese.livello.

È la pianta da approvare, non il livello finale (quello è la card 3, dopo l'approvazione): sei terrazze a quote di 3 m, dal fondo (0) alla
terrazza dell'altare (+15), collegate da scalinate larghe 10 m che si alternano ai due lati del ruscello. Il ruscello scende in mezzo alla
città, dalla cascata in cima al fiume largo che chiude il fondo a valle e non si attraversa; un ponte lo scavalca a ogni terrazza. Gli
edifici sono solo i loro volumi (`muro_pietra_chiara`), gli speroni di roccia sono `montagna_corta`, i pezzi sono quelli del catalogo di
oggi al posto di quelli babilonesi (SNZ-357): l'elenco di ciò che serve è nelle righe `// serve`.

Il file sta fuori da gioco/livelli finché è una bozza: il gioco non lo carica. Le righe `// zona`, `// serve`, `// deciso`, `// domanda` e
`// sezione` sono commenti, che il gioco ignora; le legge prova/anteprima_quote.py per scrivere la pianta della proposta.

    python prova/genera_citta_babilonese.py
"""
import os

QUI = os.path.dirname(os.path.abspath(__file__))
USCITA = os.path.join(QUI, '..', 'mockups', 'proposte', 'snz-355', 'citta_babilonese.livello')

LARGO, PROFONDO, STRATI = 96, 138, 26
FIANCO = 2                       # la roccia sui fianchi est e ovest, in celle
MONTE = 6                        # la parete della montagna a nord, in celle
MONTE_ALTO = 25                  # quanto sale la roccia dei fianchi e della montagna, in strati
FIUME = (122, 135)               # le righe del fiume a valle: largo 14 m, chiude la città e non si attraversa
RIVA = 1                         # l'altra riva, bassa, dopo il fiume, in strati
GALLERIA = range(104, 108)       # le righe della galleria nel fianco ovest, al fondo: l'accesso all'hub personale
# Le terrazze: (prima riga a nord, ultima riga a sud, quota in metri). Da nord (in alto) a sud (in basso).
TERRAZZE = [(6, 21, 15), (22, 39, 12), (40, 59, 9), (60, 77, 6), (78, 97, 3), (98, 121, 0)]
RUSCELLO = range(46, 50)         # le colonne del ruscello, largo 4: scende in mezzo alla città, dalla cascata al fiume
# Le scalinate: (prima colonna, prima riga a nord, quota da cui partono). Due scalinate_larga affiancate: 10 m di larghezza, 6 di profondità.
# Si alternano a ovest (x 34-43) e a est (x 52-61) del ruscello: a ogni terrazza si passa il ponte.
SCALINATE = [(34, 98, 0), (52, 78, 3), (34, 60, 6), (52, 40, 9), (34, 22, 12)]
# I ponti sul ruscello, 4 × 4: (prima colonna, prima riga, quota). Al fondo sono due, uno per lato della piazza.
PONTI = [(46, 106, 0), (46, 114, 0), (46, 88, 3), (46, 68, 6), (46, 50, 9), (46, 30, 12), (46, 12, 15)]

# Le zone: numero, tipo, x0, z0, x1, z1 (comprese), altezza in strati (edifici e roccia), nome, nota.
# Tipi: edificio (volume chiuso), posto (lotto libero per dopo la MVP), slargo, verde (giardino), roccia (sperone), acqua, ponte.
ZONE = [
    (1, 'edificio', 8, 98, 29, 106, 6, 'Taverna e locanda', 'la sala coi tavoli per mangiare e bere, il bancone dell\'oste (lo chef) che vende piatti e bevande; sopra almeno 4 letti (PA-36): si comincia e si rinasce qui finché non c\'è l\'hub'),
    (2, 'slargo', 30, 106, 66, 119, 0, 'Piazza della fontana', 'divisa in due dal ruscello, coi due ponti; la fontana con l\'acqua che si muove e il posto dell\'orologio grande; ci si ritrova in gruppo'),
    (3, 'posto', 10, 111, 19, 118, 0, 'Mercante casuale', 'posto libero, dopo la MVP: un banco con la tenda rossa'),
    (4, 'slargo', 2, 104, 7, 107, 0, 'Galleria verso l\'hub', 'nel fianco ovest della roccia, col portale blu e il simbolo alato: l\'accesso all\'hub personale'),
    (5, 'acqua', 0, 122, 95, 135, 0, 'Il fiume', 'largo e veloce, chiude la città a valle: non si attraversa; dall\'altra parte la riva bassa e le montagne lontane'),
    (6, 'posto', 72, 114, 81, 121, 0, 'Pescatore', 'posto libero, dopo la MVP: un banco sul piccolo molo nel fiume, dove si comprano pescato e canne da pesca'),
    (7, 'edificio', 68, 98, 90, 106, 5, 'Case del fondo', 'non accessibili: porte chiuse, luci alle finestre'),
    (8, 'edificio', 6, 78, 17, 84, 5, 'Bottega del fabbro', 'mercante blacksmith; piccola e funzionale: bottega e bancone, niente stanze; tenda rossa sul fronte'),
    (9, 'edificio', 20, 78, 31, 84, 5, 'Bottega dell\'erborista', 'mercante herbalist; piccola e funzionale: bottega e bancone, niente stanze; tenda rossa sul fronte'),
    (10, 'edificio', 64, 78, 75, 84, 5, 'Bottega del mercante', 'piccola: bottega e bancone; per ora vuota; compra e vende ciò che gli altri non prendono (ND-14)'),
    (13, 'edificio', 78, 78, 89, 84, 5, 'Alchimista', 'piccola: bottega e bancone, per ora vuota, con l\'orto delle erbe davanti'),
    (11, 'slargo', 4, 86, 78, 96, 0, 'Il mercato', 'la strada delle botteghe sui due lati del ruscello, coi banchi e le tende'),
    (14, 'verde', 80, 86, 92, 96, 0, 'Orto dell\'alchimista', 'aiuole, palme e fiori'),
    (15, 'verde', 4, 60, 18, 70, 0, 'Orto pensile', 'aiuole e palme'),
    (16, 'edificio', 20, 60, 31, 68, 7, 'Case delle corti', 'non accessibili'),
    (17, 'verde', 52, 66, 70, 76, 0, 'Giardino pensile', 'palme, felci e rampicanti sul ruscello; uno slargo per il gruppo a metà salita'),
    (18, 'verde', 76, 60, 92, 77, 0, 'Giardini delle cascatelle', 'il verde che scende verso il ruscello'),
    (19, 'edificio', 14, 40, 42, 51, 10, 'Gilda degli avventurieri', 'la struttura più grande: sagoma alta, portale blu; la sala coi tavoli e il bancone delle segretarie, la bacheca delle quest del dungeon, il deposito personale, l\'albero della classe'),
    (31, 'slargo', 4, 40, 13, 53, 0, 'Dojo della gilda', 'il cortile della gilda, coperto a metà: si cambia la classe, si provano le armi sui manichini e ci si sfida fra giocatori'),
    (20, 'slargo', 14, 52, 44, 59, 0, 'Piazza della gilda', 'si arriva dalla scalinata proprio davanti al portone'),
    (21, 'verde', 64, 48, 76, 58, 0, 'Terrazza delle palme', 'di fronte alla gilda, oltre il ruscello'),
    (22, 'roccia', 80, 40, 91, 55, 10, 'Sperone di roccia', 'divide le terrazze; i rampicanti scendono'),
    (23, 'edificio', 4, 22, 17, 30, 6, 'Case alte', 'non accessibili'),
    (24, 'posto', 19, 22, 31, 31, 0, 'Biblioteca', 'posto libero, dopo la MVP: piena di libri, coi tavoli e il bancone della bibliotecaria (tomi magici e bastoni)'),
    (26, 'edificio', 80, 22, 89, 29, 14, 'Torre', 'si vede da tutta la città; in cima il fuoco'),
    (27, 'slargo', 64, 30, 92, 39, 0, 'Belvedere', 'da qui si guarda giù sul ruscello, sul mercato e sul fiume'),
    (28, 'slargo', 26, 6, 76, 21, 0, 'Terrazza dell\'altare', 'molto mistica: la cascata scende dalla parete in mezzo, il ponte passa davanti all\'acqua e porta all\'altare col portale del dungeon (ND-02), da cui si parte e si torna; il cerchio di bracieri, la luce del portale; il posto per l\'ordalia (DG-23)'),
    (29, 'roccia', 4, 6, 23, 17, 10, 'Parete ovest della cima', ''),
    (30, 'roccia', 80, 6, 91, 19, 10, 'Parete est della cima', ''),
] + [(32 + i, 'ponte', x0, z0, x0 + 3, z0 + 3, 0, f'Ponte ad arco (+{q})', 'sul ruscello') for i, (x0, z0, q) in enumerate(PONTI)]

SERVE = [
    'terrazza_sabbia: la cima di una terrazza in pietra color sabbia, 1 × 1 m (al posto di contenimento_cima)',
    'contenimento_sabbia e contenimento_sabbia_fascia: il muro della terrazza, 1 × 1 m, liscio e con la fascia di mattonelle blu (al posto di contenimento)',
    'scalinata_sabbia: la scalinata larga 5 m e profonda 6, che sale 3 m (la rampa di scalinata_larga), coi suoi muri d\'ala',
    'parapetto_sabbia, parapetto_sabbia_lungo, parapetto_sabbia_angolo: le misure di parapetto, parapetto_lungo e parapetto_angolo',
    'ponte_arco: un ponte ad arco largo 4 m che scavalca 4 m di ruscello, coi parapetti (sette ponti)',
    'ruscello (1 × 1 m, l\'acqua che scorre) e cascatella (larga 4 m, un salto di 3 m) che si incastrano; una cascata alta per la parete in cima',
    'fiume: l\'acqua larga e veloce del fondo (14 m), con la sua riva, e una riva bassa lontana dall\'altra parte',
    'molo: un piccolo molo di legno sul fiume, col banco del pescatore',
    'portale_blu: il portale con le mattonelle blu, le decorazioni dorate e il simbolo alato, largo 6 m (galleria dell\'hub e gilda)',
    'colonna_blu e fascia_blu: colonne e fasce di mattonelle smaltate per le facciate',
    'tenda_bottega: la tenda rossa sul fronte di una bottega, larga 6 m',
    'braciere: un braciere acceso con la sua luce (al posto della torcia)',
    'palma, palma_alta, felce, cespuglio_fiorito (rosa), rampicante (pende da un muro di 3 m), con più varianti',
    'vaso_grande: vasi e giare babilonesi per le terrazze',
    'per gli interni (card 3): bancone, tavoli e panche babilonesi, bacheca delle quest, manichini del dojo, scaffali di libri',
    'altare mistico: cerchio di pietre incise, bracieri dalla fiamma fredda, rampicanti; il modello col portale è ND-02',
]

DECISO = [
    'La misura: sei terrazze di 3 m, circa 150 m dalla porta all\'altare. «Va bene così»',
    'Le botteghe: fabbro ed erborista coi loro mercanti, più alchimista e mercante generico per ora vuoti. «Sì, come proposto»',
    'Il lato a valle: «fiume bello grande che non concede di oltrepassare». Al posto delle mura c\'è il fiume (zona 5), col molo del pescatore',
    'Il ruscello: «In mezzo alla città». Scende al centro, le scalinate si alternano ai due lati, un ponte a ogni terrazza',
]

DOMANDE = [
    'Con il fiume a valle non c\'è più la porta a sud: l\'accesso all\'hub passa in una galleria nella roccia del fianco ovest, accanto alla taverna. Va bene lì? | Proposta: sì, col portale blu all\'imbocco, così si vede dalla piazza',
    'Dall\'altra parte del fiume: una riva bassa con alberi e le montagne lontane, o solo l\'acqua e la valle che si perde nella foschia? | Proposta: la riva bassa con le palme e le montagne lontane, che chiudono la vista',
]

SEZIONI = [(38, 'Le scalinate del lato ovest, dal fiume all\'altare'), (47, 'Il ruscello in mezzo alla città: le cascatelle e i ponti'),
           (56, 'Le scalinate del lato est')]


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
    """L'altezza della roccia (o dell'altra riva) in quella colonna, o None se non è bordo."""
    if z > FIUME[1]:
        return RIVA
    if FIUME[0] <= z:
        return None
    if x < FIANCO and z in GALLERIA:
        return None
    if x < FIANCO or x >= LARGO - FIANCO or z < MONTE:
        return MONTE_ALTO
    return None


def ponte(x, z):
    return any(x0 <= x < x0 + 4 and z0 <= z < z0 + 4 for x0, z0, _ in PONTI)


def acqua(x, z):
    """La quota dell'acqua in quella colonna (il piano su cui sta, uno sotto la terrazza), o None."""
    if FIUME[0] <= z <= FIUME[1]:
        return 0
    q = quota_di(z)
    if x in RUSCELLO and q is not None and not ponte(x, z):
        return max(q - 1, 0)
    return None


def cima(x, z):
    """Dove si cammina in quella colonna, in metri, o None (bordo o acqua)."""
    if bordo(x, z) is not None or acqua(x, z) is not None:
        return None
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
            verde = zona_in(x, z, ('verde',))
            if ponte(x, z) and q > 0:
                # Il ponte: l'impalcato alla quota della terrazza, l'acqua sotto.
                for s in range(0, q - 1):
                    pieno[(x, s, z)] = 'C'
                pieno[(x, q - 1, z)] = 'w'
                pieno[(x, q, z)] = 'K'
                continue
            # Al fondo il ponte è per ora un passaggio pieno sul ruscello (sotto non c'è uno strato per l'acqua): lo farà ponte_arco.
            for s in range(0, q):
                pieno[(x, s, z)] = 'C'
            if q == 0:
                pieno[(x, 0, z)] = 'K' if ponte(x, z) else 'e' if verde else 'v'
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
    righe.append('// La cascata scende dalla parete in cima, in mezzo, nel ruscello.')
    righe.append(f'cascata_stretta {RUSCELLO[0] + 2} 15 {MONTE - 4} 0')
    righe.append('// La fontana della piazza, il molo del pescatore sul fiume.')
    righe.append('fontana 38 0 113 0')
    righe.append(f'pontile 76.5 0 {FIUME[0]} 0')
    righe.append('// L\'altare: il portale contro la parete a est della cascata, i bracieri (per ora torce su palo) in cerchio e lungo la salita.')
    righe.append('portale 64 15 7.7 180')
    for x, y, z in ((58, 15, 9), (70, 15, 9), (58, 15, 16), (70, 15, 16), (33.5, 12, 28.5), (44.5, 12, 28.5), (51.5, 9, 46.5), (62.5, 9, 46.5),
                    (33.5, 6, 66.5), (44.5, 6, 66.5), (51.5, 3, 84.5), (62.5, 3, 84.5), (33.5, 0, 104.5), (44.5, 0, 104.5), (8.5, 0, 103.5)):
        righe.append(f'torcia_palo {x:g} {y} {z:g} 0')
    righe.append('// I manichini del dojo della gilda.')
    for x, z in ((6.5, 42.5), (9.5, 42.5), (12.5, 42.5)):
        righe.append(f'manichino_allenamento {x:g} 9 {z:g} 180')
    righe.append('// Le palme dei giardini (per ora alberi d\'arancio).')
    for x, y, z in ((56, 6, 70), (62, 6, 74), (68, 6, 68), (84, 3, 90), (89, 3, 94), (82, 6, 66), (88, 6, 72), (34, 0, 109), (62, 0, 117),
                    (30, 15, 12), (74, 15, 18), (68, 12, 36), (88, 12, 34), (68, 9, 52), (74, 9, 56), (8, 6, 64), (14, 6, 68)):
        righe.append(f'albero_arancio {x} {y} {z} 0')
    righe.append('// Parapetti su ogni bordo da cui si cadrebbe, anche lungo il ruscello e sui ponti.')
    righe.extend(parapetti())
    righe.append('// La galleria verso l\'hub è chiusa sul bordo da un limite, finché il viaggio non c\'è.')
    for z in GALLERIA:
        righe.append(f'limite 0 0 {z + 0.5:g} 90')
    return righe


def testo():
    pieno = celle()
    righe = [
        'sanzen-livello 1',
        '// La città babilonese sulla parete della montagna (SNZ-355): la BOZZA della pianta, da approvare prima di costruire il livello.',
        '// Sei terrazze a quote di 3 m, dal fondo (0) all\'altare (+15); scalinate larghe 10 m ai due lati del ruscello, che scende in mezzo alla città fino al fiume.',
        '// Revisione 2: il fiume a valle al posto delle mura, il ruscello in mezzo, sette ponti, la galleria dell\'hub nel fianco ovest.',
        '// Gli edifici sono solo volumi, i pezzi sono quelli di oggi al posto di quelli babilonesi (SNZ-357). Lo scrive prova/genera_citta_babilonese.py.',
    ]
    for zona in ZONE:
        n, tipo, x0, z0, x1, z1, alto, nome, nota = zona
        righe.append(f'// zona {n} {tipo} {x0} {z0} {x1} {z1} {alto} | {nome} | {nota}')
    for voce in SERVE:
        righe.append(f'// serve {voce}')
    for voce in DECISO:
        righe.append(f'// deciso {voce}')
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
    righe.append(f'uscita ovest 0 1 {GALLERIA[0]} larga 4  // la galleria nel fianco ovest: l\'accesso all\'hub personale')
    righe.append('inizio 18 1 108  // davanti alla taverna e locanda')
    righe.append('portale 64 16 10  // davanti al portale, sulla terrazza dell\'altare')
    righe.append('mercante 11 4 86 blacksmith  // il fabbro, sul fronte della bottega')
    righe.append('mercante 25 4 86 herbalist  // l\'erborista, sul fronte della bottega')
    return '\n'.join(righe) + '\n'


if __name__ == '__main__':
    os.makedirs(os.path.dirname(USCITA), exist_ok=True)
    with open(USCITA, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo())
    print(os.path.relpath(USCITA, os.path.join(QUI, '..')).replace(os.sep, '/'))
