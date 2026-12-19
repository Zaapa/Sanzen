"""Le stanze di riposo del primo tema, «Roccia viva» (SNZ-172, DG-18): tre stanze in gioco/livelli/stanze/roccia_viva/, nel gruppo
`roccia_viva`, accanto a quelle di genera_stanze_dungeon.py, che ne aggiunge le voci al suo gruppo.json (`VOCI`).

Si riconoscono a colpo d'occhio (la scelta del game designer): un fuoco al centro (`fuoco_campo`, con la sua luce calda che tremola) e la
luce calda delle torce sui puntelli; attorno al fuoco le panche, la legna e i giacigli (pelli e paglia). Niente nemici, niente bottino né
distruttibili: è una stanza sicura.

I punti con nome (§7.5, `punto <x> <strato> <z> <nome>`), per chi fa la stanza di riposo e l'estrazione (DG-13, SNZ-171):
  - `estrazione`: il punto d'estrazione, accanto al fuoco, dalla parte opposta al primo vano;
  - `soglia_riposo`: uno per uscita, sulla prima cella della stanza a metà del vano (quella dell'`uscita` spostata di uno verso
    l'interno): la soglia che i nemici non passano. Un'uscita che il piano non usa la chiude il muro del tema, e il suo punto resta dentro.

Nel gruppo sono stanze normali (`role: room`) senza combattimento (`fight: false`): il compositore le sceglie come le altre stanze quiete, e
la stanza di riposo come parte a sé, una per piano, fuori dal percorso principale, è una card per il Developer (DG-13).

    python prova/genera_stanze_riposo.py
"""
import math
import random

from genera_stanze_dungeon import (Pianta, TIPOLOGIE, VICINI, arreda, controlla, conta_luci, interne, punti, sbreccia, vani)
from genera_campioni import Livello
from genera_gallerie import scava

# La luce del fuoco (gioco/scenes/visual/amb_fuoco_campo.tscn): conta fra le luci di §7.6.
TEMA = 'roccia_viva'
# nome: (tipologia, pianta, carattere degli arredi lungo le pareti, seme)
STANZE = {
    'rv_bivacco': ('piccola', Pianta(22, 22, (4, 4, 18, 18), {'nord': 11, 'sud': 11}, anse=[(18, 8, 20, 14)]), 'radici', 4101),
    'rv_focolare': ('piccola', Pianta(24, 22, (4, 4, 20, 18), {'ovest': 11, 'est': 11, 'sud': 12}, anse=[(8, 2, 15, 4)]), 'umida', 4102),
    'rv_rifugio': ('media', Pianta(26, 26, (4, 4, 22, 22), {'nord': 13, 'ovest': 13, 'est': 13}, anse=[(8, 22, 15, 24)]), 'funghi', 4103),
}
# Le voci di gruppo.json.
# SNZ-171: la parte «rest», una per piano fuori dal percorso, attaccata a una stanza del percorso.
VOCI = [{'id': nome, 'role': 'rest', 'neighbors': ['room'], 'fight': False} for nome in STANZE]


def mezzo_libero(p):
    """La cella del fuoco: quella del nucleo più vicina al suo mezzo con 4 m liberi attorno."""
    x0, z0, x1, z1 = p.nucleo
    mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
    larghe = interne(p.celle, 4)
    return min(larghe, key=lambda c: (math.dist((c[0] + 0.5, c[1] + 0.5), (mx, mz)), c))


def soglie(p):
    """Per ogni uscita, la prima cella della stanza a metà del vano: quella dell'`uscita` (scava), spostata di uno verso l'interno."""
    return [(lato, *{'nord': (m - 1, 1), 'sud': (m - 1, p.lunga - 2), 'ovest': (1, m - 1), 'est': (p.larga - 2, m - 1)}[lato])
            for lato, m in p.uscite.items()]


def riposo(nome, tipo, p, carattere, seme):
    alto = TIPOLOGIE[tipo]['ceiling']
    note = [f'SNZ-172: una stanza di riposo, tema «Roccia viva», tipologia {tipo}. La scrive prova/genera_stanze_riposo.py.',
            'Un fuoco al centro e la luce calda delle torce; niente nemici, bottino né distruttibili.',
            'Punti con nome: «estrazione» (il punto d\'estrazione) e «soglia_riposo» (uno per uscita, la soglia che i nemici non passano).',
            f'Si apre coi comandi di prova: --luogo={nome}.']
    s = Livello(f'stanze/{TEMA}', nome, f'stanza {tipo}', (0, 0, p.larga, p.lunga), note, testa=(f'ambiente chiuso {TEMA}', f'seme {seme}'))
    s.strati = alto + 2
    sbreccia(p, tipo, seme * 13 + 5)
    lato = controlla(nome, p.celle, tipo)
    tratti = scava(s, p.celle, dict(p.uscite), alto=alto, parete4=lambda n: 'grotta_parete_a' if n % 2 else 'grotta_parete_b')

    # Il fuoco al centro e, attorno, ciò che ci sta chi riposa: il cerchio di 4 m resta fuori dagli arredi di parete.
    fi, fk = mezzo_libero(p)
    fx, fz = fi + 0.5, fk + 0.5
    attorno = {(i, k) for i, k in p.celle if math.dist((i + 0.5, k + 0.5), (fx, fz)) <= 4.5}
    p.vietate = set(attorno)
    _, _, _, inizio = punti(p, random.Random(seme), 0, 0, 0)
    vx, vz = vani(p)[0]
    verso = math.atan2(fz - vz, fx - vx)                     # dal primo vano al fuoco
    s.copia('fuoco_campo', (fx, 0, fz, 0))
    rng = random.Random(seme * 7)
    # Due panche e la legna sul cerchio di 3 m, i giacigli fra l'una e l'altra; l'estrazione oltre il fuoco, dalla parte opposta al vano.
    for quarto, pezzo in ((0.5, 'panca'), (-0.5, 'panca'), (1.0, 'legna')):
        a = verso + math.pi * quarto
        x, z = fx + math.cos(a) * 3, fz + math.sin(a) * 3
        s.copia(pezzo, (round(x * 16) / 16, 0, round(z * 16) / 16, round(-math.degrees(a) + 90) % 360))
    for quarto in (0.25, -0.25, 0.75, -0.75):
        a = verso + math.pi * quarto
        x, z = fx + math.cos(a) * 2.6, fz + math.sin(a) * 2.6
        s.copia('pelle' if quarto > 0 else 'paglia', (round(x * 16) / 16, 0, round(z * 16) / 16, rng.choice((0, 90, 180, 270))))
    ex, ez = math.floor(fx + math.cos(verso) * 2.5), math.floor(fz + math.sin(verso) * 2.5)
    assert (ex, ez) in p.celle, f'{nome}: estrazione fuori pianta'

    luci = arreda(s, p, tratti, TEMA, rng, alto, 2 if tipo == 'piccola' else 3, attorno, False, carattere)
    luci.append((fx, fz))
    peggio = conta_luci(nome, p.celle, luci)

    s.marca('inizio', inizio[0], 0, inizio[1])
    s.marca('punto', ex, 0, ez, ' estrazione')
    for _, i, k in soglie(p):
        assert (i, k) in p.celle, f'{nome}: soglia fuori pianta'
        s.marca('punto', i, 0, k, ' soglia_riposo')
    s.scrivi()
    print(f'{nome}: lato {lato} m, {len(luci)} luci col fuoco (al più {peggio} entro 20 m), fuoco in {fi} {fk}, estrazione in {ex} {ez}')


if __name__ == '__main__':
    for nome, (tipo, pianta, carattere, seme) in STANZE.items():
        riposo(nome, tipo, pianta, carattere, seme)
