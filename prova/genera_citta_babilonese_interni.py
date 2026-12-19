"""Gli interni della città babilonese (SNZ-363): la gilda degli avventurieri, la biblioteca, la taverna e le botteghe, come
edifici (gioco/livelli/edifici/citta_*.livello) che la città mette in quota sulle sue terrazze
(prova/genera_citta_babilonese_livello.py).

Muri di pietra babilonese (SNZ-357): `bab_muro` alto 3 m, sopra due file di `bab_muro_basso`, il tetto piano a 5 m di
`bab_soffitto` (segnaposto di SNZ-382), che da sotto ha la faccia: prima era `bab_terrazza`, aperta sul cielo da dentro.
La porta è un vano di 2 × 3 m nel muro a sud (l'uscita dell'edificio); davanti, in città, il portale blu.
Anche le botteghe (fabbro, erborista, alchimista, mercante) e la taverna, sull'impronta di quelle di SNZ-158 che sostituiscono.
Gli arredi sono quelli babilonesi di SNZ-373; per i mestieri restano i pezzi delle botteghe di prima. Si rilancia uguale:

    python prova/genera_citta_babilonese_interni.py
"""
import os

QUI = os.path.dirname(os.path.abspath(__file__))
EDIFICI = os.path.join(QUI, '..', 'gioco', 'livelli', 'edifici')
STRATI = 7


def edificio(nome, commento, largo, profondo, porta, arredi, marcatori, porta_larga=2, portico=False, merli=False, pavimento='bab_assi'):
    """Una sala sola di largo × profondo celle (i muri compresi), la porta di `porta_larga` celle dalla colonna `porta`.

    Senza portico la porta è nel muro a sud (l'ultima riga). Col portico (le botteghe, come quelle di SNZ-158 che sostituiscono)
    la prima riga è il lastricato davanti, la porta è nel muro a nord (la riga 1) e l'ultima riga resta vuota: la stessa impronta
    di 14 (o 21) × 16 celle, così la città non cambia le righe degli edifici.
    """
    pieno = {}
    z0, z1 = (1, profondo - 2) if portico else (0, profondo - 1)
    zporta = z0 if portico else z1
    for x in range(largo):
        if portico:
            pieno[(x, 0, 0)] = 'L'
        for z in range(z0, z1 + 1):
            pieno[(x, 0, z)] = 'P'
            pieno[(x, 6, z)] = 'K'   # il tetto piano: bab_soffitto, con la faccia anche da sotto (SNZ-363, foto 235356)
            if not (x in (0, largo - 1) or z in (z0, z1)):
                continue
            vano = z == zporta and porta <= x < porta + porta_larga
            if not vano:
                pieno[(x, 1, z)] = 'W'
            # Col portico la porta è dentro il luogo, e vuole 4 m come una stanza (LevelCheck): l'architrave è solo la fila in cima.
            if not (vano and portico):
                pieno[(x, 4, z)] = 'F'
            pieno[(x, 5, z)] = 'F'
    righe = ['sanzen-livello 1'] + [f'// {r}' for r in commento] + [
        '// Lo scrive prova/genera_citta_babilonese_interni.py: non si ritocca a mano.',
        f'nome {nome}', 'tipo edificio', f'dimensioni {largo} {STRATI} {profondo}', '',
        'legenda', 'K bab_soffitto', f'P {pavimento}', 'L bab_lastricato', 'W bab_muro', 'F bab_muro_basso', '']
    usati = {c for c in pieno.values()}
    righe = [r for r in righe if not (len(r) > 2 and r[1] == ' ' and r[0] in 'KPLWF' and r[0] not in usati)]
    for s in range(STRATI):
        if not any(k[1] == s for k in pieno):
            continue
        righe.append(f'strato {s}')
        for z in range(profondo):
            righe.append(''.join(pieno.get((x, s, z), '.') for x in range(largo)))
        righe.append('')
    righe.append('copie')
    righe.extend(arredi)
    if merli:
        righe.append('// I merli sul fronte, in cima al tetto piano.')
        for x in range(largo):
            righe.append(f'bab_merli {x + 0.5:g} 6 {z0 + 0.3:g} 0')
    righe.append('')
    righe.append('marcatori')
    if portico:
        righe.append(f'uscita nord {porta} 1 {z0} larga {porta_larga}')
    else:
        righe.append(f'uscita sud {porta} 1 {profondo - 1}' + (f' larga {porta_larga}' if porta_larga != 2 else ''))
    righe.extend(marcatori)
    with open(os.path.join(EDIFICI, nome + '.livello'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe) + '\n')
    print(f'gioco/livelli/edifici/{nome}.livello')


def gilda():
    largo, profondo, porta = 29, 14, 13
    a = ['// Il bancone delle segretarie, contro il muro a nord: tre banconi di pietra (3 m l\'uno) col davanti verso la porta.']
    for x in (12.5, 15.5, 18.5):
        a.append(f'bab_bancone {x:g} 0 3.5 180')
    a.append('// Dietro il bancone: gli scaffali con le pergamene, le casse.')
    for x in (11.5, 17.5):
        a.append(f'bab_scaffale {x:g} 0 1.5 180')
    a.append('bab_pergamene 14.5 0.875 3.5 0')
    a.append('// La segretaria (SNZ-369) dietro il bancone di mezzo, 0,8 m dietro il suo asse, rivolta verso la porta; respira con idle.')
    a.append('bab_segretaria 14.5 0 2.7 180')
    a.append('bab_cassa 21.6 0 1.6 10')
    a.append('// La bacheca degli annunci accanto al bancone, sul muro a nord (lo spazio per gli annunci davanti, libero).')
    a.append('bab_bacheca 7.5 0 1 180')
    a.append('bab_bacheca 4.5 0 1 180')
    a.append('// Il deposito personale: il baule grande contro il muro a nord-est (il marcatore `baule` lo apre), e le casse.')
    a.append('bab_baule_grande 25.5 0 1.6 180')
    a.append('bab_baule 23.5 0 1.5 180')
    a.append('bab_cassa 27.4 0 3.5 0')
    a.append('// I tavoli della sala, ai lati: tavoli lunghi con le panche, e due tavoli con le sedie.')
    for x in (2.5, 23.5):
        for z in (7, 10.5):
            a.append(f'bab_tavolo_lungo {x:g} 0 {z:g} 0')
            a.append(f'bab_panca {x:g} 0 {z - 0.75:g} 0')
            a.append(f'bab_panca {x:g} 0 {z + 0.75:g} 0')
    for x in (8.5, 19.5):
        a.append(f'bab_tavolo {x:g} 0 9.5 0')
        a.append(f'bab_sedia {x - 0.85:g} 0 9.5 270')
        a.append(f'bab_sedia {x + 0.85:g} 0 9.5 90')
        a.append(f'bab_candele {x:g} 0.75 9.5 0')
    a.append('// Il tappeto rosso davanti al bancone; gli stendardi e la mappa sui muri; i candelabri e i bracieri fanno luce.')
    a.append('bab_tappeto 13 0 6 0')
    a.append('stendardo_gilda 1 2.5 4.5 270')
    a.append('stendardo_gilda 28 2.5 4.5 90')
    a.append('mappa 21.5 2.6 0.95 0')
    for x in (10.5, 20.5):
        a.append(f'bab_candelabro {x:g} 0 4.5 0')
    for x, z in ((6.5, 12), (22.5, 12)):
        a.append(f'bab_braciere {x:g} 0 {z:g} 0')
    m = ['baule 25 1 1  // il deposito personale: il baule grande',
         'bacheca 6 1 1  // SNZ-368: E qui apre la bacheca degli incarichi, fra i due pezzi bab_bacheca',
         'bancone 15 1 4 guild_clerk  // SNZ-368: E qui, davanti al bancone di mezzo, si parla con la segretaria e si consegna']
    edificio('citta_gilda', [
        'La gilda degli avventurieri della città babilonese (SNZ-363): la sala coi tavoli, il bancone delle segretarie a nord,',
        'la bacheca degli annunci accanto, il deposito personale. Il dojo è il cortile a ovest, in città. 29 × 14 m, soffitto a 5 m.',
        'Gli arredi babilonesi di SNZ-373; il pavimento di pietra levigata (SNZ-376).'], largo, profondo, porta, a, m,
        pavimento='bab_pietra_levigata')


def biblioteca():
    largo, profondo, porta = 14, 14, 6
    a = ['// Gli scaffali dei libri lungo i muri: a nord, a ovest e a est (due celle l\'uno).']
    for x in (2.5, 4.5, 10.5, 12.5):
        a.append(f'bab_scaffale_libri {x:g} 0 1.5 180')
    for z in (3.5, 6.5, 9.5):
        a.append(f'bab_scaffale_libri 1.5 0 {z:g} 270')
        a.append(f'bab_scaffale_libri 12.5 0 {z + 1:g} 90')
    a.append('// Il bancone della bibliotecaria (tomi magici e bastoni), al centro verso nord, coi libri e le candele.')
    a.append('bab_bancone 8.5 0 3.5 180')
    a.append('bab_libri 7.4 0.875 3.5 20')
    a.append('bab_candele 5.8 0.875 3.4 0')
    a.append('// Il tavolo lungo di lettura, con le sedie, i libri e le pergamene; il leggio; la corsia blu dalla porta.')
    a.append('bab_tavolo_lungo 6.5 0 8.5 0')
    for x in (6.5, 7.5):
        a.append(f'bab_sedia {x:g} 0 7.6 180')
        a.append(f'bab_sedia {x:g} 0 9.4 0')
    a.append('bab_libri 6.6 0.75 8.5 70')
    a.append('bab_candele 7.6 0.75 8.4 0')
    a.append('bab_pergamene 3 0 11.5 0')
    a.append('bab_leggio 10 0 7 300')
    a.append('bab_tappeto_blu 6 0 11.5 0')
    for x, z in ((3.5, 6), (10.5, 11.5)):
        a.append(f'bab_candelabro {x:g} 0 {z:g} 0')
    edificio('citta_biblioteca', [
        'La biblioteca della città babilonese (SNZ-363): piena di libri, coi tavoli e il bancone della bibliotecaria, dove si',
        'compreranno tomi magici e bastoni. 14 × 14 m, soffitto a 5 m. Gli arredi babilonesi di SNZ-373; la pietra levigata di SNZ-376.'],
        largo, profondo, porta, a, [], pavimento='bab_pietra_levigata')


# Le botteghe: 14 × 16 celle come quelle di SNZ-158 (prova/genera_botteghe.py) che sostituiscono, coi muri babilonesi.
# Il portico è la riga 0; la porta di 4 celle (da x 5) nel muro a nord; l'interno 12 × 12 (x 1-12, z 2-13); il banco di
# 6 m a z 9,4, il mercante dietro, in (7, 10). Arredi babilonesi di SNZ-373 e, per i mestieri, i pezzi delle botteghe di prima.
BANCO = ['// Il banco del mercante: tre banchi di pietra (2 m l\'uno), il mercante dietro.',
         'bab_banco_negozio 4.5 0 9.4 0', 'bab_banco_negozio 6.5 0 9.4 0', 'bab_banco_negozio 8.5 0 9.4 0']


def vetrine():
    return ['// Le vetrine ai lati della porta, la luce, il tappeto davanti al banco.',
            'bab_vetrina 1.5 0 3 0', 'bab_vetrina 10.5 0 3 0',
            'bab_candelabro 2 0 11.5 0', 'bab_candelabro 12 0 11.5 0', 'bab_tappeto 5.5 0 5.5 0']


def facciata(mestiere, anfore=(3.5, 10.5)):
    return [f'// La facciata: l\'insegna del mestiere sopra la porta e quella appesa; le anfore sul portico.',
            f'insegna_porta_{mestiere} 7 4 1 0', f'insegna_bottega_{mestiere} 10.5 2.75 0.5 0',
            f'bab_anfora {anfore[0]:g} 0 0.5 0', f'bab_anfora {anfore[1]:g} 0 0.5 0']


def bottega(nome, mestiere, mercante, descrizione, arredi):
    """`mercante` è il suo nome in mercanti.json; con `?` davanti non c'è ancora, e il marcatore resta un commento."""
    marcatori = [f'mercante 7 1 10 {mercante}'] if not mercante.startswith('?') else [
        f'// mercante 7 1 10 {mercante[1:]}   (quando mercanti.json lo conosce, diventa un marcatore)']
    edificio(nome, [descrizione, 'Piccola e da negozio, senza stanze: 14 × 14 m, l\'interno di 12 × 12, soffitto a 5 m, la porta di 4 m.',
                    'Gli arredi babilonesi di SNZ-373; per il mestiere, i pezzi delle botteghe di SNZ-158.'],
             14, 16, 5, BANCO + vetrine() + facciata(mestiere) + arredi, marcatori, porta_larga=4, portico=True, merli=True)


def botteghe():
    bottega('citta_fabbro', 'fabbro', 'blacksmith', 'La bottega del fabbro della città babilonese (SNZ-363).', [
        '// La forgia contro il muro di fondo, col mantice, la vasca e l\'incudine; le rastrelliere delle armi a ovest.',
        'forgia 6 0 12.95 0', 'mantice 9.1 0 13.55 0', 'vasca 11.4 0 13.6 0', 'incudine 9.4 0 12.2 0',
        'scaffale_alto_ferri 1.5 0 13.5 0', 'scaffale_alto_ferri 3.5 0 13.5 0',
        'bab_rastrelliera 1.5 0 5.5 270', 'bab_rastrelliera 1.5 0 8 270', 'mola 12 0 6 0', 'bab_cassa 12.4 0 8.4 0',
        'bab_baule 12.5 0 11.5 90'])
    bottega('citta_erborista', 'erborista', 'herbalist', 'La bottega dell\'erborista della città babilonese (SNZ-363).', [
        '// Gli scaffali dei vasi e lo speziale contro il muro di fondo; le piante e le giare ai lati; il banco da lavoro.',
        'bab_scaffale_vasi 1.5 0 13.5 0', 'bab_scaffale_vasi 3.5 0 13.5 0', 'speziale 5.5 0 13.5 0',
        'bab_scaffale_vasi 7.5 0 13.5 0', 'bab_scaffale_vasi 9.5 0 13.5 0', 'giare 11.6 0 13 0',
        'banco_lavoro 1.45 0 5.5 270', 'pentola_fumante 1.45 0.9375 6.8 270', 'pianta_alta 1.4 0 8.4 270',
        'scaffale_pozioni 12.5 0 5.5 90', 'pianta_vaso 12.6 0 7.9 90', 'giare 12.5 0 11.3 90'])
    bottega('citta_alchimista', 'alchimista', '?alchemist', 'La bottega dell\'alchimista della città babilonese (SNZ-363).', [
        '// Gli scaffali dei libri e dei vasi, il banco d\'alchimia e l\'alambicco contro il muro di fondo; il calderone.',
        'bab_scaffale_libri 1.5 0 13.5 0', 'bab_scaffale_vasi 3.5 0 13.5 0', 'banco_alchimia 5.9 0 13 0',
        'alambicco 9.95 0 13.05 0', 'calderone 2.4 0 6 15', 'scaffale_pozioni 12.5 0 5.5 90', 'astrolabio 12.6 0 8.2 90',
        'bab_leggio 1.6 0 8.6 270', 'bab_baule 12.5 0 11.5 90'])
    bottega('citta_bottega', 'bottega', '?general', 'La bottega del mercante della città babilonese (SNZ-363).', [
        '// La merce contro il muro di fondo: gli scaffali, le botti, la merce ammassata; casse, sacchi e botti ai lati.',
        'bab_scaffale_vasi 1.5 0 13.5 0', 'bab_scaffale 3.5 0 13.5 0', 'bab_botti 6 0 13.4 0', 'merce_ammassata 9.5 0 13 0',
        'bab_scaffale 11.5 0 13.5 0', 'bab_cassa 1.5 0 6 0', 'sacchi 1.5 0 7.2 0', 'bab_botte 1.5 0 8.4 0',
        'bab_botte 12.4 0 6 0', 'bab_cassa 12.4 0 7.2 0', 'bab_baule 12.5 0 11.5 90'])


def taverna():
    largo, porta = 21, 8
    a = ['// Il bancone dell\'oste, di legno, a 7 m dalla porta; i boccali sopra; dietro, le botti e la cucina.']
    for x in (6.5, 9.5, 12.5):
        a.append(f'bab_bancone_legno {x:g} 0 9.4 0')
    for x in (7.2, 11.3, 13.6):
        a.append(f'bab_boccali {x:g} 0.875 9.4 {int(x * 40) % 360}')
    for x in (1.5, 3.5, 15.5, 17.5):
        a.append(f'bab_botti {x:g} 0 13.4 0')
    a.append('bab_tavolo 9.5 0 13 0')
    a.append('pentola_fumante 9.5 0.75 13 0')
    a.append('bab_botte 7.5 0 12.6 0')
    a.append('bab_botte 11.6 0 12.6 0')
    a.append('// I tavoli: tavoli lunghi con le panche ai due lati della sala, tavoli tondi con gli sgabelli, i cuscini.')
    for x in (1.5, 18.5):
        for z in (3.5, 7):
            a.append(f'bab_tavolo_lungo {x:g} 0 {z:g} 0')
            a.append(f'bab_panca {x:g} 0 {z - 0.75:g} 0')
            a.append(f'bab_panca {x:g} 0 {z + 0.75:g} 0')
            a.append(f'bab_boccali {x + 0.5:g} 0.75 {z:g} 0')
            a.append(f'bab_candele {x:g} 0.75 {z:g} 0')
    for x in (6.5, 14.5):
        a.append(f'bab_tavolo {x:g} 0 4.5 0')
        a.append(f'bab_candele {x:g} 0.75 4.5 0')
        for dx, dz in ((-0.85, 0), (0.85, 0), (0, 0.85)):
            a.append(f'bab_sgabello {x + dx:g} 0 {4.5 + dz:g} 0')
    a.append('bab_cuscini 4.2 0 7.6 0')
    a.append('// Il camino a ovest; il tappeto davanti al bancone. Le luci sono le candele sui tavoli.')
    a.append('camino 1.5 0 9 270')
    a.append('bab_tappeto 9 0 6 0')
    a += facciata('taverna', (3.5, 17.5))
    edificio('citta_taverna', [
        'La taverna della città babilonese (SNZ-363): i tavoli dove mangiare e bere, il bancone dell\'oste, le botti.',
        '21 × 14 m, l\'interno di 19 × 12, soffitto a 5 m, la porta di 5 m. Gli arredi babilonesi di SNZ-373.'],
        largo, 16, porta, a, ['// mercante 10 1 10 innkeeper   (quando mercanti.json lo conosce, diventa un marcatore)'],
        porta_larga=5, portico=True, merli=True)


if __name__ == '__main__':
    gilda()
    biblioteca()
    botteghe()
    taverna()
