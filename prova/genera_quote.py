"""Il luogo di prova degli edifici a quote diverse (SNZ-143): gioco/livelli/prova/quote_campione.livello.

Da terra (0) tre rampe di strada salgono al terrapieno A (+3), dove sta una casa; dal terrapieno A una scalinata larga sale al
terrapieno B (+6), dove sta un'altra casa. Le case sono `edifici/casa`, messe con la quota. Ogni bordo da cui si cadrebbe ha un
parapetto; il bordo del luogo (B) è alto 10 m, così nasconde il vuoto anche a chi sta a +6.

    python prova/genera_quote.py
"""
import os

QUI = os.path.dirname(os.path.abspath(__file__))
USCITA = os.path.join(QUI, '..', 'gioco', 'livelli', 'prova', 'quote_campione.livello')

LARGO, PROFONDO, STRATI = 50, 60, 18
BORDO = 10                      # quanto è alto il bordo, in strati
A, B = 3, 6                     # le quote dei due terrapieni
SCALA_X = 6                     # la prima colonna delle rampe e della scalinata, larghe 5
RAMPE = [(0, 44), (1, 38), (2, 32)]   # (quota, prima riga a nord) delle tre rampe di strada, profonde 6
SCALINATA_Z = 20                # la prima riga a nord della scalinata, profonda 6: sale da A a B
CASA_A = (33, 12, A)            # x, z della cella più a nord-ovest, quota; girate di 180, con la porta a sud
CASA_B = (14, 1, B)
INIZIO = (8, 1, 55)


def quota(x, z):
    """La quota del piano su cui si cammina in quella colonna, o None per il bordo."""
    if x in (0, LARGO - 1) or z in (0, PROFONDO - 1):
        return None
    if z <= 19 and x <= 29:
        return B
    if z <= 31:
        return A
    return 0


def celle():
    pieno = {}
    for x in range(LARGO):
        for z in range(PROFONDO):
            pieno[(x, 0, z)] = 'e'
            alto = quota(x, z)
            if alto is None:
                for s in range(1, BORDO + 1):
                    pieno[(x, s, z)] = 'B'
                continue
            for s in range(1, alto):
                pieno[(x, s, z)] = 'C'
            if alto:
                pieno[(x, alto, z)] = 'K'
    # Sotto i muri d'ala delle rampe che non partono da terra, come in CityPiecesCheck (SNZ-157).
    for base, z0 in RAMPE:
        for x in (SCALA_X - 1, SCALA_X + 5):
            for z in range(z0, z0 + 6):
                for s in range(1, base + 1):
                    pieno[(x, s, z)] = 'C' if s < base else 'K'
    return pieno


def arrivi():
    """I lati da cui si arriva in cima a una rampa o alla scalinata: lì niente parapetto."""
    lati = set()
    for x in range(SCALA_X, SCALA_X + 5):
        lati.add(((x, RAMPE[-1][1] - 1), (x, RAMPE[-1][1])))
        lati.add(((x, SCALINATA_Z - 1), (x, SCALINATA_Z)))
    return lati


def parapetti():
    """Un parapetto su ogni lato da cui si cadrebbe: fra una colonna e la vicina più bassa."""
    righe = []
    liberi = arrivi()
    for x in range(LARGO):
        for z in range(PROFONDO):
            alto = quota(x, z)
            if not alto:
                continue
            for dx, dz in ((0, -1), (0, 1), (-1, 0), (1, 0)):
                vicino = quota(x + dx, z + dz)
                if vicino is None or vicino >= alto or ((x, z), (x + dx, z + dz)) in liberi:
                    continue
                if dz:
                    righe.append(f'parapetto {x + 0.5:g} {alto} {z + max(dz, 0)} 0')
                else:
                    righe.append(f'parapetto {x + max(dx, 0)} {alto} {z + 0.5:g} 90')
    return righe


def copie():
    righe = ['// Tre rampe di strada da terra a +3, coi muri d\'ala.']
    for base, z0 in RAMPE:
        righe.append(f'rampa_strada {SCALA_X + 0.5:g} {base} {z0 + 0.5:g} 0')
        righe.append(f'muro_ala_rampa {SCALA_X - 0.5:g} {base} {z0 + 0.5:g} 0')
        righe.append(f'muro_ala_rampa {SCALA_X + 5.5:g} {base} {z0 + 0.5:g} 0')
    righe.append('// La scalinata larga da +3 a +6, coi muri d\'ala.')
    righe.append(f'scalinata_larga {SCALA_X + 0.5:g} {A} {SCALINATA_Z + 0.5:g} 0')
    righe.append(f'muro_ala {SCALA_X - 0.5:g} {A} {SCALINATA_Z + 0.5:g} 0')
    righe.append(f'muro_ala {SCALA_X + 5.5:g} {A} {SCALINATA_Z + 0.5:g} 0')
    righe.append('// I parapetti sui bordi dei terrapieni.')
    righe.extend(parapetti())
    return righe


def testo():
    pieno = celle()
    righe = [
        'sanzen-livello 1',
        '// Gli edifici a quote diverse (SNZ-143): una casa a +3 e una a +6, collegate da una scalinata; da terra si sale con tre rampe di strada.',
        '// Lo scrive prova/genera_quote.py.',
        'nome quote_campione',
        'tipo regione',
        'ambiente aperto autunno',
        'seme 143',
        f'dimensioni {LARGO} {STRATI} {PROFONDO}',
        '',
        'legenda',
        'e terreno_erba',
        'B contenimento',
        'C contenimento',
        'K contenimento_cima',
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
    righe.append('edifici')
    for x, z, alto in (CASA_A, CASA_B):
        righe.append(f'casa {x} {z} 180 quota {alto}')
    righe.append('')
    righe.append('marcatori')
    righe.append('inizio {} {} {}'.format(*INIZIO))
    return '\n'.join(righe) + '\n'


if __name__ == '__main__':
    with open(USCITA, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo())
