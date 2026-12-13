"""Il luogo di prova grotta_campione (SNZ-136): le stanze scavate della pianta approvata, coi pezzi di genera_grotta.py, che lo chiama.

Le misure vengono dalla pianta: x verso est e z verso sud, in metri, con l'angolo nord-ovest della cucina in x = 0. La casa comune è
quella di SNZ-24 girata di 180 gradi: il suo muro di fondo sta fra z = 12 e 13, e i due vani verso la roccia in x 6-8 e 12-14.
"""
from genera_campioni import SIMBOLI, Livello
from genera_conca_luogo import metti_laghetto

SIMBOLI.update({'grotta_pavimento': 'g'})

# Dove guarda una parete: i gradi, e il posto a `u` metri lungo la linea.
LATI = {'sud': 0, 'est': 90, 'nord': 180, 'ovest': 270}


def posto(lato, linea, u):
    return (u, 0, linea, LATI[lato]) if lato in ('sud', 'nord') else (linea, 0, u, LATI[lato])


def parete(s, lato, linea, da, a, vani=()):
    """Una parete da `da` ad `a` lungo la linea; in ogni vano, dato dal suo inizio, un arco, che prende un metro per parte."""
    u, quanti = da, 0
    for vano in [*sorted(vani), None]:
        fine = a if vano is None else vano - 1
        while u < fine:
            largo, pezzo = next((m, p) for m, p in ((4, 'grotta_parete_a' if (quanti + int(linea)) % 2 else 'grotta_parete_b'), (2, 'grotta_parete_media'), (1, 'grotta_parete_corta')) if u + m <= fine)
            s.copia(pezzo, posto(lato, linea, u + largo / 2))
            u, quanti = u + largo, quanti + 1
        if vano is not None:
            s.copia('grotta_arco', posto(lato, linea, vano + 1))
            u = vano + 3


def stanza(s, x0, z0, x1, z1, senza=()):
    """Il pavimento e il soffitto di una stanza: le lastre sono di 4 m, e dove avanza un metro si sovrappongono."""
    for i in range(x0, x1):
        for k in range(z0, z1):
            if (i, k) not in senza:
                s.cella('grotta_pavimento', i, -1, k)

    def mezzi(a, b):
        return [*range(a + 2, b - 1, 4)] + ([b - 2] if (b - a) % 4 else [])
    for j, z in enumerate(mezzi(z0, z1)):
        for i, x in enumerate(mezzi(x0, x1)):
            s.copia('grotta_soffitto', (x, 0, z, 90 * ((i + 2 * j + x0) % 4)))


def torcia(s, lato, linea, u):
    """Un puntello con la sua torcia, a 1,6 m da terra."""
    s.copia('grotta_puntello', posto(lato, linea, u))
    dentro = -0.625 if lato in ('sud', 'est') else 0.625
    x, _, z, g = posto(lato, linea + dentro, u)
    s.copia('torcia', (x, 1.6, z, g))


def luogo(triangoli):
    s = Livello('prova', 'grotta_campione', 'edificio', (-2, -1, 46, 28), [
        'Le stanze scavate nella montagna (SNZ-136), sulla pianta approvata: dispensa, cucina, armi e trofei, sorgente calda, un pezzo della sala e, fuori,',
        'il laghetto con la cascata. Serve a guardare i pezzi: gli arredi sono pochi e provvisori. Si monta come dice ARCHITETTURA §7.5, «Gli interni nella roccia».',
        'La scrive prova/genera_grotta.py.'])
    s.strati = 16

    # ---- le stanze
    stanza(s, 1, 0, 6, 4)
    stanza(s, 0, 5, 8, 11)
    stanza(s, 11, 3, 20, 11, {(11, 3)})
    vasca = {(i, k) for i in range(24, 30) for k in range(1, 5)}
    stanza(s, 22, 1, 30, 8, vasca)
    s.copia('grotta_sorgente', (27, 0, 3, 0))
    for i, k in [(i, 4) for i in (2, 3)] + [(i, 11) for i in (6, 7, 12, 13)] + [(i, k) for i in (20, 21) for k in (6, 7)] + [(i, k) for i in (23, 24) for k in (8, 9, 10)] + [(27, 8), (28, 8)]:
        s.cella('grotta_pavimento', i, -1, k)
    for i, k in [(i, k) for i in range(22, 30) if i not in (23, 24) for k in (9, 10)]:  # sotto lo sbocco, dove la roccia arretra, e davanti alla fenditura
        s.cella('terreno_terra', i, -1, k, 0)
    # La dispensa: a sud le fa da parete il dietro dell'arco della cucina, che copre x 1-5.
    parete(s, 'nord', 0, 1, 6)
    parete(s, 'ovest', 1, 0, 4)
    parete(s, 'est', 6, 0, 4)
    parete(s, 'sud', 4, 5, 6)
    # La cucina.
    parete(s, 'nord', 5, 0, 8, (2,))
    parete(s, 'ovest', 0, 5, 11)
    parete(s, 'est', 8, 5, 11)
    parete(s, 'sud', 11, 0, 8, (6,))
    # Armi e trofei, con lo spigolo che rientra a nord-ovest.
    parete(s, 'nord', 3, 12, 20)
    parete(s, 'ovest', 12, 3, 4)
    parete(s, 'nord', 4, 11, 12)
    parete(s, 'ovest', 11, 4, 11)
    parete(s, 'est', 20, 3, 11, (6,))
    parete(s, 'sud', 11, 11, 20, (12,))
    # La sorgente calda: un arco porta alle armi, uno fuori, e nel terzo c'è la fenditura.
    parete(s, 'nord', 1, 22, 30)
    parete(s, 'ovest', 22, 1, 8, (6,))
    parete(s, 'est', 30, 1, 8)
    parete(s, 'sud', 8, 22, 30, (23, 27))
    s.copia('grotta_fenditura', (28, 0, 8, 0))
    # Gli angoli; non dove un arco arriva fino all'angolo.
    for x, z, g in ((1, 0, 180), (6, 0, 90), (1, 4, 270), (6, 4, 0), (0, 5, 180), (8, 5, 90), (0, 11, 270), (12, 3, 180), (20, 3, 90), (11, 4, 180), (11, 11, 270), (20, 11, 0),
                    (22, 1, 180), (30, 1, 90), (30, 8, 0)):
        s.copia('grotta_angolo_dentro', (x, 0, z, g))
    s.copia('grotta_angolo_fuori', (12, 0, 4, 180))

    # ---- il legno e le luci
    torcia(s, 'ovest', 0, 8)
    torcia(s, 'est', 8, 8)
    s.copia('grotta_trave', (4, 0, 8, 0))
    s.copia('grotta_puntello', posto('nord', 0, 3.5))
    s.copia('grotta_trave', (3.5, 0, 2, 90))
    torcia(s, 'est', 6, 2)
    for x in (14, 17.5):
        torcia(s, 'nord', 3, x)
        s.copia('grotta_trave', (x, 0, 5, 90), (x, 0, 9, 90))
    s.copia('grotta_puntello', posto('sud', 11, 17.5))
    torcia(s, 'ovest', 11, 8)
    torcia(s, 'est', 20, 10)
    torcia(s, 'ovest', 22, 3)
    torcia(s, 'est', 30, 6)
    s.copia('grotta_sassi', (0.2, 0, 10.2, 270), (7.2, 0, 4.9 + 0.2, 180), (19.2, 0, 3.1, 180), (11.1, 0, 10, 270), (22.1, 0, 4.7, 270), (5.8, 0, 3.2, 90), (29.9, 0, 7.1, 90))

    # ---- qualche arredo, per la misura
    s.copia('scaffale', (2.1, 0, 0.5, 180), (5.6, 0, 0.5, 180))
    s.copia('barile', (1.5, 0, 3.5, 0))
    s.copia('tavolo', (3.4, 0, 8, 0))
    s.copia('panca', (3.4, 0, 9, 0))
    s.copia('credenza', (6.9, 0, 5.5, 180))
    s.copia('legna', (0.6, 0, 6.1, 270))
    s.copia('rastrelliera', (11.6, 0, 6, 270))
    s.copia('manichino', (19.4, 0, 3.6, 90))
    s.copia('tavolo', (15.6, 0, 6.8, 0))
    s.copia('panca', (22.6, 0, 1.8, 270))

    # ---- il pezzo di sala, col muro di fondo della casa comune
    vani = {6, 7, 12, 13}
    for i in range(-1, 21):
        for y, pezzo in ((0, 'muro_pietra_chiara'), (1, 'muro_intonaco'), (2, 'muro_intonaco'), (3, 'muro_legno'), (4, 'muro_legno')):
            if i not in vani or y > 2:
                s.cella(pezzo, i, y, 12)
        if i in vani:
            s.cella('solaio_legno', i, -1, 12)
    for i in range(5, 15):
        for k in range(13, 18):
            s.cella('solaio_legno', i, -1, k)
            s.cella('solaio_legno', i, 4, k)
    for i, k in [(i, 18) for i in range(4, 16)] + [(i, k) for i in (4, 15) for k in range(13, 18)]:
        for y in range(5):
            s.cella('muro_pietra_chiara' if y == 0 else 'muro_intonaco' if y < 3 else 'muro_legno', i, y, k)
    s.copia('porta_telaio', (6.5, 0, 13.05, 0), (12.5, 0, 13.05, 0))
    s.copia('lampada_soffitto', (10, 2.1, 15.5, 30))
    s.copia('luce_lampada', (10, 2.6, 15.5, 0), coda=' luce 1.8 8')
    # Il fianco della casa, che fuori entra nella montagna.
    for k in range(13, 27):
        for y in range(5):
            s.cella('muro_pietra_chiara' if y == 0 else 'muro_intonaco' if y < 3 else 'muro_legno', 20, y, k)

    # ---- fuori: il laghetto, la cascata e la montagna attorno
    acqua = {(i, k) for k in range(11, 18) for i in range(27, 39)} | {(i, k) for k in range(18, 20) for i in range(30, 37)}
    metti_laghetto(s, acqua, lambda i, k: k < 11)
    for k in range(7, 28):
        for i in range(21, 46):
            if (i, k) in acqua or (i, -1, k) in s.celle or (k < 11 and i < 30) or (k < 12 and i < 22):
                continue
            s.cella('sentiero' if 22 < i < 26 and k < 20 and (i * 5 + k * 3) % 7 else 'terreno_terra' if i < 27 and (i * 3 + k * 5) % 4 == 0 else 'terreno_erba', i, -1, k, 0)
    s.copia('montagna_sbocco', (26, 0, 11, 180))
    s.copia('cascata_stretta', (34, 0, 11, 180))
    s.copia('montagna_angolo_dentro', (42, 0, 11, 90), (42, 0, 23, 0))
    s.copia('montagna_corta', (42, 0, 17, 90))
    s.copia('montagna_b', (34, 0, 23, 0))
    s.copia('montagna_a', (26, 0, 23, 0))
    s.copia('montagna_giunto', (21.5, 0, 11, 180), (21.5, 0, 23, 0))
    # Sopra le stanze la montagna ricomincia a 5 m, sul filo del muro di fondo della casa.
    s.copia('montagna_c', (18, 5, 11, 180), (2, 5, 11, 180))
    s.copia('montagna_a', (10, 5, 11, 180))
    s.copia('canne', (27.6, 0, 12.4, 0), (28.3, 0, 17.5, 80), (38.4, 0, 12.6, 200))
    s.copia('sassi_laghetto', (30.6, 0, 11.9, 40), (28.4, 0, 18.9, 160))
    s.copia('pino', (40, 0, 20.4, 30))
    s.copia('cespuglio', (23, 0, 21.4, 60), (39.6, 0, 14.6, 0))

    s.marca('inizio', 10, 0, 15)
    s.marca('uscita sud', 23, 0, 9, '  // la porta sul laghetto: qui finisce il passaggio fra due stanze, largo 2 m e profondo al più 2')
    s.scrivi()

    dentro = {}
    for pezzo, *_ in s.copie:
        if pezzo.startswith('grotta'):
            dentro[pezzo[7:]] = dentro.get(pezzo[7:], 0) + triangoli[pezzo]
    dentro['pavimento'] = triangoli['grotta_pavimento'] * sum(p == 'grotta_pavimento' for p, _ in s.celle.values())
    print('grotta di prova, triangoli degli interni di roccia:', sum(dentro.values()), dentro)
