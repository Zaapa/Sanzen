"""Gli interni della città babilonese (SNZ-363): la gilda degli avventurieri e la biblioteca, come edifici
(gioco/livelli/edifici/citta_gilda.livello e citta_biblioteca.livello) che la città mette in quota sulle sue terrazze
(prova/genera_citta_babilonese_livello.py).

Muri di pietra babilonese (SNZ-357): `bab_muro` alto 3 m, sopra due file di `bab_muro_basso`, il tetto piano di lastre a 5 m.
La porta è un vano di 2 × 3 m nel muro a sud (l'uscita dell'edificio); davanti, in città, il portale blu.
Gli arredi sono quelli di oggi (tavoli, panche, bancone, scaffali), segnaposto finché non arrivano quelli babilonesi:
le righe `// segnaposto` li dicono. Si rilancia uguale:

    python prova/genera_citta_babilonese_interni.py
"""
import os

QUI = os.path.dirname(os.path.abspath(__file__))
EDIFICI = os.path.join(QUI, '..', 'gioco', 'livelli', 'edifici')
STRATI = 7


def edificio(nome, commento, largo, profondo, porta, arredi, marcatori):
    """Una sala sola, largo × profondo, la porta di 2 celle a sud dalla colonna `porta`."""
    pieno = {}
    for x in range(largo):
        for z in range(profondo):
            pieno[(x, 0, z)] = 'K'
            pieno[(x, 6, z)] = 'K'
            bordo = x in (0, largo - 1) or z in (0, profondo - 1)
            if not bordo:
                continue
            vano = z == profondo - 1 and porta <= x <= porta + 1
            if not vano:
                pieno[(x, 1, z)] = 'W'
            pieno[(x, 4, z)] = 'F'
            pieno[(x, 5, z)] = 'F'
    righe = ['sanzen-livello 1'] + [f'// {r}' for r in commento] + [
        '// Lo scrive prova/genera_citta_babilonese_interni.py: non si ritocca a mano.',
        f'nome {nome}', 'tipo edificio', f'dimensioni {largo} {STRATI} {profondo}', '',
        'legenda', 'K bab_terrazza', 'W bab_muro', 'F bab_muro_basso', '']
    for s in range(STRATI):
        if not any(k[1] == s for k in pieno):
            continue
        righe.append(f'strato {s}')
        for z in range(profondo):
            righe.append(''.join(pieno.get((x, s, z), '.') for x in range(largo)))
        righe.append('')
    righe.append('copie')
    righe.extend(arredi)
    righe.append('')
    righe.append('marcatori')
    righe.append(f'uscita sud {porta} 1 {profondo - 1}')
    righe.extend(marcatori)
    with open(os.path.join(EDIFICI, nome + '.livello'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe) + '\n')
    print(f'gioco/livelli/edifici/{nome}.livello')


def gilda():
    largo, profondo, porta = 29, 14, 13
    a = ['// Il bancone delle segretarie, a U contro il muro a nord (segnaposto: bancone).']
    for x in range(10, 19):
        a.append(f'bancone {x + 0.5:g} 0 3.5 180')
    for z in (1, 2):
        a.append(f'bancone 9.5 0 {z + 0.5:g} 90')
        a.append(f'bancone 18.5 0 {z + 0.5:g} 270')
    a.append('// La bacheca degli annunci accanto al bancone, contro il muro a nord.')
    a.append('bacheca_incarichi 7.5 0 1.5 180')
    a.append('bacheca_incarichi 21.5 0 1.5 180')
    a.append('// Il deposito personale (segnaposto: il baule, che in città non si apre), contro il muro a nord-est.')
    a.append('baule 25.5 0 1.5 180')
    a.append('baule 26.5 0 1.5 180')
    a.append('// I tavoli della sala, contro i muri a ovest e a est, con le panche.')
    for z in (6, 10):
        a.append(f'tavolo 1.5 0 {z + 0.4:g} 0')
        a.append(f'panca 1.5 0 {z - 0.45:g} 0')
        a.append(f'panca 2.5 0 {z + 1.25:g} 180')
        a.append(f'tavolo 25.5 0 {z + 0.4:g} 0')
        a.append(f'panca 25.5 0 {z - 0.45:g} 0')
        a.append(f'panca 26.5 0 {z + 1.25:g} 180')
    a.append('// Gli stendardi e la mappa sui muri; i bracieri fanno luce.')
    a.append('stendardo_gilda 4.5 2.5 1 0')
    a.append('stendardo_gilda 24.5 2.5 12.9 180')
    a.append('mappa 14.5 2.6 0.95 0')
    for x, z in ((6.5, 8.5), (22.5, 8.5)):
        a.append(f'bab_braciere {x:g} 0 {z:g} 0')
    a.append('tappeto_blu 14 0 8 0')
    m = ['baule 25 1 1  // il deposito personale (segnaposto)']
    edificio('citta_gilda', [
        'La gilda degli avventurieri della città babilonese (SNZ-363): la sala coi tavoli, il bancone delle segretarie a nord,',
        'la bacheca degli annunci accanto, il deposito personale. Il dojo è il cortile a ovest, in città. 29 × 14 m, soffitto a 5 m.',
        'segnaposto: bancone, tavoli, panche e baule finché non ci sono gli arredi babilonesi.'], largo, profondo, porta, a, m)


def biblioteca():
    largo, profondo, porta = 14, 14, 6
    a = ['// Gli scaffali dei libri contro i muri (segnaposto: scaffale_alto_libri): a nord, a ovest e a est.']
    for x in (2.5, 5.5, 10.5):
        a.append(f'scaffale_alto_libri {x:g} 0 1.5 180')
    for z in (3.5, 6.5, 9.5):
        a.append(f'scaffale_alto_libri 1.5 0 {z:g} 270')
        a.append(f'scaffale_alto_libri 12.5 0 {z + 1:g} 90')
    a.append('// Il bancone della bibliotecaria (tomi magici e bastoni), al centro verso nord.')
    for x in range(6, 9):
        a.append(f'bancone {x + 0.5:g} 0 4.5 180')
    a.append('// Un tavolo di lettura.')
    a.append('tavolo 9.5 0 9.4 0')
    a.append('libri 10 0.75 9.4 30')
    a.append('candela 9.8 0.75 9.2 0')
    a.append('luce_lampada 7 3.6 7 0')
    edificio('citta_biblioteca', [
        'La biblioteca della città babilonese (SNZ-363): piena di libri, coi tavoli e il bancone della bibliotecaria, dove si',
        'compreranno tomi magici e bastoni. 14 × 14 m, soffitto a 5 m.',
        'segnaposto: scaffali, bancone e tavolo finché non ci sono gli arredi babilonesi.'], largo, profondo, porta, a, [])


if __name__ == '__main__':
    gilda()
    biblioteca()
