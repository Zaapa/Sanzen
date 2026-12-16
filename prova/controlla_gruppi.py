"""La validazione dei gruppi di stanze del dungeon (SNZ-38), dai file: per ogni tema di gioco/dati/biomi.json, la cartella
gioco/livelli/stanze/<roomGroup>/ col suo gruppo.json e i .livello che nomina, con le stesse regole di RoomGroup.Problems
(core/Sanzen.Core/Rules/Dungeon/RoomGroup.cs, ARCHITETTURA §7.5) e i numeri di parametri.json, dungeon.floor.

È una copia in Python di quelle regole, finché il gioco non carica i gruppi da sé (una proposta di card per il Developer): se le regole
cambiano, va cambiata anche questa. Controlla anche che ogni variante d'arredo dichiarata abbia il suo file in varianti/ con la stessa
pianta (le stesse uscite e gli stessi punti).

    python prova/controlla_gruppi.py
"""
import json
import os
import re
import sys

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GIOCO = os.path.join(RADICE, 'gioco')
RUOLI = ['entrance', 'room', 'corridor', 'passage', 'boss', 'reward', 'secret']
CAMPI = {'id', 'role', 'neighbors', 'fight', 'apart', 'variants'}


def forma(percorso):
    """Le uscite (i lati) e i punti del .livello, come RoomShape; e i marcatori interi, per confrontare le varianti."""
    uscite, punti, marcatori, dentro = [], {'nemico': 0, 'bottino': 0, 'distruttibile': 0}, [], False
    for riga in open(percorso, encoding='utf-8'):
        riga = riga.split('//')[0].strip()
        if not riga:
            continue
        if re.fullmatch(r'[a-z]+', riga):
            dentro = riga == 'marcatori'
            continue
        if dentro:
            parole = riga.split()
            if parole[0] == 'uscita':
                uscite.append(parole[1])
            if parole[0] in punti:
                punti[parole[0]] += 1
            if parole[0] in ('uscita', 'nemico', 'bottino', 'distruttibile'):
                marcatori.append(riga)
    return uscite, punti, sorted(marcatori)


def problemi(nome, cartella, parametri):
    errori = []
    voci = json.load(open(os.path.join(cartella, 'gruppo.json'), encoding='utf-8'))['entries']
    pezzi = []
    for v in voci:
        if set(v) - CAMPI or v.get('role') not in RUOLI or any(r not in RUOLI for r in v.get('neighbors', [])) or 'neighbors' not in v:
            errori.append(f'{nome}/gruppo.json: voce non valida {v}')
            continue
        percorso = os.path.join(cartella, v['id'] + '.livello')
        if not os.path.exists(percorso):
            errori.append(f'{nome}/{v["id"]}.livello: manca')
            continue
        uscite, punti, marcatori = forma(percorso)
        pezzi.append(dict(v, uscite=uscite, punti=punti, fight=v.get('fight', False), apart=v.get('apart', []), variants=v.get('variants', 1)))
        for k in range(1, v.get('variants', 1)):
            altra = os.path.join(cartella, 'varianti', f'{v["id"]}_v{k}.livello')
            if not os.path.exists(altra):
                errori.append(f'{nome}/varianti/{v["id"]}_v{k}.livello: manca')
            elif forma(altra)[2] != marcatori:
                errori.append(f'{nome}/varianti/{v["id"]}_v{k}.livello: uscite o punti diversi da {v["id"]}')

    di = lambda ruolo: [p for p in pezzi if p['role'] == ruolo]
    for ripetuto in {p['id'] for p in pezzi if sum(q['id'] == p['id'] for q in pezzi) > 1}:
        errori.append(f'{nome}: {ripetuto} compare due volte')
    for ruolo in ('entrance', 'room', 'passage', 'boss', 'reward'):
        if not di(ruolo):
            errori.append(f'{nome}: nessun pezzo {ruolo}')
    if not any(not p['fight'] for p in di('room')):
        errori.append(f'{nome}: nessuna stanza senza combattimento')
    for p in pezzi:
        meno = 2 if p['role'] in ('room', 'corridor') else 1
        if len(p['uscite']) < meno:
            errori.append(f'{nome}: {p["id"]}: {len(p["uscite"])} uscite, ne servono almeno {meno}')
        if len(set(p['uscite'])) != len(p['uscite']):
            errori.append(f'{nome}: {p["id"]}: due uscite sullo stesso lato')
        if p['fight'] and p['punti']['nemico'] < 1:
            errori.append(f'{nome}: {p["id"]}: stanza di combattimento senza punti nemico')
        if p['role'] in ('reward', 'secret') and p['punti']['bottino'] < 1:
            errori.append(f'{nome}: {p["id"]}: vicolo senza punti bottino')
        if p['variants'] < 1:
            errori.append(f'{nome}: {p["id"]}: variants {p["variants"]}')

    f = parametri
    obbligate = f['deviationsMin'] > 0 or f['rooms'] > f['mainPathMax']
    piu_uscite = max((len(p['uscite']) for p in di('room')), default=0)
    deviazioni = max(f['deviationsMin'], 1 if obbligate else 0)
    if obbligate and f['mainPathMax'] * max(0, piu_uscite - 2) < deviazioni:
        errori.append(f'{nome}: {deviazioni} deviazioni obbligate e nessuna stanza con le uscite per ospitarle')

    confina = lambda a, b: b['role'] in a['neighbors'] and a['role'] in b['neighbors']
    corridoi = [c for c in di('corridor') if len(c['uscite']) >= 2]
    unisce = lambda da, a: any(confina(x, y) or any(confina(c, x) and confina(c, y) for c in corridoi) for x in di(da) for y in di(a))
    unioni = [('entrance', 'room'), ('room', 'passage'), ('room', 'boss')]
    if f['mainPathMin'] >= 2 or f['rooms'] > f['mainPathMax']:
        unioni.append(('room', 'room'))
    if obbligate or f['deviationsMax'] > 0:
        unioni.append(('room', 'reward'))
    if f['secretZones'] > 0 and di('secret'):
        unioni.append(('room', 'secret'))
    for da, a in unioni:
        if di(da) and di(a) and not unisce(da, a):
            errori.append(f'{nome}: nessun {da} si unisce a un {a}')
    return errori, len(pezzi)


def main():
    parametri = json.load(open(os.path.join(GIOCO, 'dati', 'parametri.json'), encoding='utf-8'))['dungeon']['floor']
    biomi = json.load(open(os.path.join(GIOCO, 'dati', 'biomi.json'), encoding='utf-8'))['entries']
    tutti = []
    for bioma in biomi:
        for tema in bioma.get('themes', []):
            gruppo = tema['roomGroup']
            cartella = os.path.join(GIOCO, 'livelli', 'stanze', gruppo)
            if not os.path.exists(os.path.join(cartella, 'gruppo.json')):
                tutti.append(f'{bioma["id"]}/{tema["id"]}: manca gioco/livelli/stanze/{gruppo}/gruppo.json')
                continue
            errori, quanti = problemi(gruppo, cartella, parametri)
            tutti += errori
            print(f'{"ok" if not errori else "NO"} {bioma["id"]}/{tema["id"]}: il gruppo {gruppo}, {quanti} pezzi, {len(errori)} problemi')
    for e in tutti:
        print('  ' + e)
    return 1 if tutti else 0


if __name__ == '__main__':
    sys.exit(main())
