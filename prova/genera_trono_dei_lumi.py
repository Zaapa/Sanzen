"""La sala del trono del Re dei Lumi (SNZ-353): l'arena del boss del tema «Cera», l'ultimo piano del primo dungeon.

La scrive in gioco/livelli/stanze/cera/cr_trono_dei_lumi.livello, al posto dell'arena specchiata di SNZ-38; la chiama
prova/genera_stanze_dungeon.py quando scrive il gruppo `cera`, e si lancia anche da sola:

    python prova/genera_trono_dei_lumi.py

La pianta (48 × 52 m, tipologia `arena`: lato 32-40, soffitto 10 m, il Salto del lampione tocca 6,53 m):
  - in mezzo un quadrato di 38 m, smussato agli angoli (34 m liberi da muro a muro), tutto libero e piano: lì si schiva la Giravolta e si salta l'anello di fuoco.
    Per terra solo ciò che non ferma: il tappeto viola dall'ingresso al trono e il cerchio di colate di cera dove passa l'anello;
  - a nord l'abside del trono, 14 × 7 m, col trono di cera contro la roccia, due candelabri alti ai lati, candele e colate;
  - dal soffitto pendono le colate di cera (SNZ-398): le lunghe nelle rientranze e negli angoli, le medie e le corte sopra il tappeto e l'abside;
  - a est e a ovest quattro rientranze di 6 × 3 m, buie, con una cascata di cera sul fondo: da lì l'Editto fa entrare i goblin;
  - a sud l'unica uscita, l'arco da cui si entra, con la grata sollevata che si chiude allo scontro; il portale verso la città (D-86) si apre dopo la vittoria
    davanti all'abside.
Ciò che ferma (candelabri, il trono, i distruttibili negli angoli, le colonne sugli spigoli) sta contro la roccia, a meno di 0,3 m dalla
parete: nessuna fessura in cui restare incastrati. La luce è delle candele, calda e rada (al più 8 entro 20 m, §7.6), senza ombre: il lampione del Re resta la luce
più viva della sala, e quando il Buio spegne le candele (il gruppo `buio`) resta solo la sua.

I marcatori del boss (SNZ-40) non li conosce ancora il lettore dei .livello (Core/Levels/LevelReader): finché BOSS_NEL_LETTORE è falso
stanno in fondo al file come commenti, con la sintassi proposta; il Developer che li fa leggere mette BOSS_NEL_LETTORE = True e rilancia.
"""
import math
import random

from genera_campioni import Livello
from genera_gallerie import posto, scava

# Vero quando Core/Levels conosce `boss`, `rinforzo`, `chiusura`, `portale_vittoria` e il `gruppo <nome>` in coda alle copie (SNZ-40).
BOSS_NEL_LETTORE = True

NOME = 'cr_trono_dei_lumi'
SEME = 3912
LARGA, LUNGA = 48, 52
NUCLEO = (5, 9, 43, 47)                 # il quadrato libero dell'arena, 38 m (34 coi suoi smussi)
ABSIDE = (17, 2, 31, 9)                 # l'abside del trono, 14 × 7 m
RIENTRANZE = [(2, 15, 5, 21), (2, 35, 5, 41), (43, 15, 46, 21), (43, 35, 46, 41)]
USCITA = 24                             # il mezzo dell'arco a sud
TRONO = (24.0, 2.0)                     # il mezzo del lato di roccia dietro il trono (x, linea z)
CENTRO = (24.0, 28.0)                   # il mezzo dell'arena
ANELLO = 9.0                            # il raggio del cerchio di cera sul pavimento
ALTO = 10                               # il soffitto della tipologia arena
GRUPPO_BUIO = 'buio'


def piu_vicino_al_muro(lato, linea, u, mezza):
    """Il posto di un pezzo che ferma, largo `mezza` dal mezzo, appoggiato alla roccia: a 0,05 m dalla linea della parete."""
    d = mezza + 0.05
    return {'nord': (u, linea + d), 'sud': (u, linea - d), 'ovest': (linea + d, u), 'est': (linea - d, u)}[lato]


def pianta():
    celle = set()
    x0, z0, x1, z1 = NUCLEO
    celle |= {(i, k) for i in range(x0, x1) for k in range(z0, z1)}
    # Gli angoli smussati di 2 m, come le altre stanze.
    for cx, cz in ((x0, z0), (x1 - 2, z0), (x0, z1 - 2), (x1 - 2, z1 - 2)):
        celle -= {(cx + a, cz + b) for a in range(2) for b in range(2)}
    a0, b0, a1, b1 = ABSIDE
    celle |= {(i, k) for i in range(a0, a1) for k in range(b0, b1)}
    for a0, b0, a1, b1 in RIENTRANZE:
        celle |= {(i, k) for i in range(a0, a1) for k in range(b0, b1)}
    # Il lobo dell'uscita, largo 7, fino all'ultima fila (come Pianta di genera_stanze_dungeon).
    celle |= {(i, k) for i in range(USCITA - 4, USCITA + 3) for k in range(z1 - 1, LUNGA - 1)}
    return celle


def scrivi():
    # Importato qui: genera_stanze_dungeon importa questo modulo quando scrive il gruppo `cera`.
    from genera_stanze_dungeon import conta_luci, controlla

    celle = pianta()
    lato = controlla(NOME, celle, 'arena')
    note = ['SNZ-353: la sala del trono del Re dei Lumi, l\'arena del boss del tema «Cera» (l\'ultimo piano). La scrive prova/genera_trono_dei_lumi.py.',
            f'Si apre coi comandi di prova: --luogo={NOME}, o «vai {NOME}» nella console.',
            'In mezzo 34 m liberi e piani; a nord l\'abside col trono; a est e a ovest le quattro rientranze dei goblin dell\'Editto; a sud l\'unico arco.']
    s = Livello('stanze/cera', NOME, 'stanza_boss arena', (0, 0, LARGA, LUNGA), note, testa=('ambiente chiuso cera', f'seme {SEME}'))
    s.strati = ALTO + 2
    rng = random.Random(SEME)
    tratti = scava(s, celle, {'sud': USCITA}, alto=ALTO, parete4=lambda n: 'grotta_parete_cera' if n % 2 else 'grotta_parete_a')

    luci = []           # (x, z) di ogni luce, per il conto di §7.6
    buio = []           # le copie con luce del gruppo del Buio: (pezzo, x, y, z, gradi, coda)

    def lume(pezzo, x, z, g, scala=None, luce=None, y=0.0):
        coda = (f' scala {scala:g}' if scala else '') + (f' luce {luce[0]:g} {luce[1]:g}' if luce else '')
        if BOSS_NEL_LETTORE:
            coda += f' gruppo {GRUPPO_BUIO}'
        s.copia(pezzo, (x, y, z, g), coda=coda)
        luci.append((x, z))
        buio.append((pezzo, x, z))

    # ---- L'abside del trono ----------------------------------------------------------------------------------------------------------
    tx, tlinea = TRONO
    # Il trono di cera (SNZ-354), alto 3,4 m, con la pedana nella pozza: contro la roccia, guarda a sud. Non ha una luce sua.
    s.copia('trono_cera', (tx, 0, tlinea, 180))
    # Due candelabri alti ai lati del trono, contro la roccia di fondo.
    for dx in (-3.5, 3.5):
        x, z = piu_vicino_al_muro('nord', tlinea, tx + dx, 0.25 * 1.6)
        lume('candelabro_cera', x, z, 0, scala=1.6, luce=(1.4, 8))
    # Le colate sulla roccia dietro il trono e ai lati dell'abside, e le candele spente ai piedi.
    a0, b0, a1, b1 = ABSIDE
    for u in (tx - 5, tx + 5):
        s.copia('cera_colata_parete_alta', posto('nord', b0, u))
    for lato_a, linea_a in (('ovest', a0), ('est', a1)):
        s.copia('cera_colata_parete_alta', posto(lato_a, linea_a, b0 + 3.5))
    for dx, dz in ((-1.9, 0.6), (-1.6, 1.3), (-2.3, 1.5), (1.9, 0.6), (1.6, 1.3), (2.3, 1.5), (-0.9, 2.6), (0.9, 2.6), (-5.6, 0.7), (5.6, 0.7),
                   (-6.2, 1.4), (6.2, 1.4), (-6.3, 4.0), (6.3, 4.0)):
        s.copia('candela', (tx + dx, 0, tlinea + dz, rng.randrange(4) * 90))
    for dx in (-6.0, 6.0):
        s.copia('cera_mucchio', (tx + dx, 0, tlinea + 2.6, 90 if dx < 0 else 270))

    # ---- Il tappeto, dall'arco al trono ---------------------------------------------------------------------------------------------
    # tappeto_viola è 3 × 1,9 m con l'origine a un capo: girato di 90° va da z − 2,5 a z + 0,5 e da x − 0,44 a x + 1,44.
    z = tlinea + 3.0
    while z + 3 <= LUNGA - 4:
        s.copia('tappeto_viola', (tx - 0.5, 0, z + 2.5, 90))
        z += 3.0

    # ---- Il cerchio dell'anello di fuoco -----------------------------------------------------------------------------------------------
    cx, cz = CENTRO
    for n in range(12):
        a = 2 * math.pi * n / 12 + math.pi / 12
        s.copia('cera_colata_terra', (round(cx + ANELLO * math.cos(a), 2), 0, round(cz + ANELLO * math.sin(a), 2), (n * 30 + 90) % 360))

    # ---- Le luci lungo la roccia dell'arena ----------------------------------------------------------------------------------------
    x0, z0, x1, z1 = NUCLEO
    # Più forti e più lontane di quelle di base (portata 8-10 m invece di 5-6): poche, ma la sala è grande. Il mezzo resta in penombra.
    for pezzo, lato_p, linea, u, g in (('candele_gruppo', 'ovest', x0, 28.0, 270), ('candele_gruppo', 'est', x1, 28.0, 90),
                                       ('candelabro_cera', 'nord', z0, 10.0, 0), ('candelabro_cera', 'nord', z0, 38.0, 0),
                                       ('candelabro_cera', 'sud', z1, 10.0, 180), ('candelabro_cera', 'sud', z1, 38.0, 180)):
        mezza = 0.375 if pezzo == 'candele_gruppo' else 0.25
        x, z = piu_vicino_al_muro(lato_p, linea, u, mezza)
        lume(pezzo, x, z, g, luce=(1.6, 10) if pezzo == 'candele_gruppo' else (1.3, 8))

    # ---- Le colonne: incorniciano l'abside e le rientranze, sullo spigolo della roccia (un quarto sporge, niente fessure) ---------------
    a0, b0, a1, b1 = ABSIDE
    spigoli = [(a0, b1), (a1, b1)] + [(a1 if a0 < x0 else a0, b) for a0, b0, a1, b1 in RIENTRANZE for b in (b0, b1)]
    for sx, sz in spigoli:
        s.copia('colonna', (sx, 0, sz, 0))

    # ---- Le rientranze dei goblin: buie, con la cascata di cera sul fondo e i mucchi ai lati -------------------------------------------
    for a0, b0, a1, b1 in RIENTRANZE:
        fondo, linea_f = ('ovest', a0) if a0 < x0 else ('est', a1)
        mezzo = (b0 + b1) / 2
        s.copia('cera_colata_parete_alta', posto(fondo, linea_f, mezzo))
        verso = 1 if fondo == 'ovest' else -1
        for dz in (-2.4, 2.4):
            s.copia('cera_mucchio', (linea_f + verso * 0.8, 0, mezzo + dz, 90 if fondo == 'ovest' else 270))
            s.copia('candela', (linea_f + verso * 1.7, 0, mezzo + dz * 0.8, 0))

    # ---- Le colate e i mucchi sulle pareti dell'arena, fuori dalle luci ---------------------------------------------------------------
    occupati = luci[:]
    for pezzo, lato_p, linea, u, largo in tratti:
        if largo < 2:
            continue
        if lato_p in ('ovest', 'est') and linea not in (x0, x1):
            continue
        if lato_p in ('nord', 'sud') and linea not in (z0, z1):
            continue
        px, _, pz, _ = posto(lato_p, linea, u)
        if any(math.dist((px, pz), q) < 2.5 for q in occupati):
            continue
        if rng.random() < 0.8:
            s.copia('cera_colata_parete_alta', posto(lato_p, linea, u))
        if rng.random() < 0.7:
            # Un mucchio di cera ai piedi della roccia, e sopra un ciuffo di candele spente (non fermano: niente fessure).
            dentro = 0.7 if lato_p in ('nord', 'ovest') else -0.7
            scarto = rng.uniform(-1.2, 1.2)
            mx, mz = (px + scarto, pz + dentro) if lato_p in ('nord', 'sud') else (px + dentro, pz + scarto)
            s.copia('cera_mucchio', (round(mx, 2), 0, round(mz, 2), posto(lato_p, linea, u)[3]))
            for _ in range(rng.randrange(2, 5)):
                s.copia('candela', (round(mx + rng.uniform(-0.6, 0.6), 2), 0.3, round(mz + rng.uniform(-0.4, 0.4), 2), rng.randrange(4) * 90))
        occupati.append((px, pz))

    # ---- La grata dell'arco: per ora solo quella sollevata, che non ferma (SNZ-398). La chiusa, `cancello_arena`, la scambia il codice
    # allo scontro (SNZ-399): posata qui chiuderebbe l'unica uscita.
    s.copia('cancello_arena_aperto', (USCITA, 0, LUNGA - 1, 0))

    # ---- Le colate dal soffitto (SNZ-398), appese a ALTO, fuori dal cerchio dell'anello. Non fanno luce né ombra e non fermano.
    # Le lunghe (5 m sotto il soffitto, fino a 5 m da terra) nelle rientranze e negli angoli smussati, lontano da dove si salta;
    # le medie (2,8 m) e le corte (1,3 m) sopra il tappeto e l'abside.
    colate = [('cera_stalattiti_lunghe', ((a0 + a1) / 2, (b0 + b1) / 2)) for a0, b0, a1, b1 in RIENTRANZE]
    colate += [('cera_stalattiti_lunghe', p) for p in ((x0 + 3.0, z0 + 3.0), (x1 - 3.0, z0 + 3.0), (x0 + 3.0, z1 - 3.0), (x1 - 3.0, z1 - 3.0))]
    colate += [('cera_stalattiti', p) for p in ((tx - 4.5, tlinea + 3.5), (tx + 4.5, tlinea + 3.5), (tx - 3.0, 13.0), (tx + 3.0, 15.5),
                                                 (tx - 3.0, 41.0), (tx + 3.0, 44.5))]
    colate += [('cera_stalattiti_corte', p) for p in ((tx - 1.5, tlinea + 5.0), (tx + 1.5, tlinea + 5.5), (tx + 2.0, 11.0), (tx - 2.0, 16.5),
                                                       (tx + 2.0, 39.5), (tx - 2.0, 46.0))]
    for pezzo, (px, pz) in colate:
        assert math.dist((px, pz), (cx, cz)) > ANELLO + 1.5, f'{NOME}: {pezzo} in ({px}, {pz}) sopra il cerchio dell\'anello'
        s.copia(pezzo, (px, ALTO, pz, rng.randrange(4) * 90))

    # ---- La luce dell'ingresso e i marcatori ---------------------------------------------------------------------------------------
    s.marca('luce', USCITA, 0, LUNGA - 5, ' 0.45 8')
    peggio = conta_luci(NOME, celle, luci + [(USCITA + 0.5, LUNGA - 4.5)])
    s.marca('inizio', USCITA - 1, 0, LUNGA - 8)
    # I distruttibili negli angoli, a filo di due pareti: negli angoli di fondo dell'abside e in quelli dietro gli smussi a sud.
    a0, b0, a1, b1 = ABSIDE
    for i, k in ((a0, b0), (a1 - 1, b0), (x0 + 2, z1 - 1), (x1 - 3, z1 - 1)):
        s.marca('distruttibile', i, 0, k)

    # I marcatori del boss (SNZ-40), con la sintassi proposta. Le coordinate sono celle, lo strato è quello in cui si cammina (1).
    boss = [f'boss {int(tx)} 1 {int(tlinea) + 6} 0',                               # davanti al trono, guarda a sud verso l'arco
            *(f'rinforzo {(a0 + a1) // 2} 1 {(b0 + b1) // 2}' for a0, b0, a1, b1 in RIENTRANZE),
            f'chiusura {USCITA - 1} 1 {LUNGA - 1}',                                # il vano dell'arco da cui si entra, largo 2 come `uscita`
            f'portale_vittoria {int(cx)} 1 {int(tlinea) + 11}']                     # davanti all'abside, dopo la vittoria
    if BOSS_NEL_LETTORE:
        s.marcatori += boss
    else:
        s.marcatori += ['', '// SNZ-40: i marcatori del boss, proposti dal level designer (SNZ-353). Il lettore non li conosce ancora: li accende',
                        '// BOSS_NEL_LETTORE in prova/genera_trono_dei_lumi.py. boss <x> <strato> <z> [gradi]: dove compare il Re; rinforzo: dove',
                        '// l\'Editto fa entrare i goblin; chiusura: il vano che si sbarra allo scontro (largo 2 come uscita); portale_vittoria: dove',
                        '// si apre il portale verso la città dopo la vittoria.',
                        *('// ' + r for r in boss),
                        f'// Il gruppo di luci «{GRUPPO_BUIO}», che il Buio spegne: tutte le copie con luce di questa stanza ({len(buio)}); la luce',
                        '// dell\'ingresso (il marcatore luce) no. Con il lettore pronto ogni copia porta in coda «gruppo buio».']
    s.scrivi()
    print(f'   lato {lato} m, {len(luci)} luci del Buio (al più {peggio} entro 20 m)')
    return {'exits': 1}


if __name__ == '__main__':
    scrivi()
