"""Il controllo che rigenerare le stanze del dungeon non cambia i file (SNZ-401).

Chi ritocca a mano un .livello scritto da prova/genera_stanze_dungeon.py perde il ritocco alla prossima rigenerazione (SNZ-261: la riga
baule). Questo controllo salva i file di gioco/livelli/stanze/, lancia il generatore, li confronta e li rimette com'erano, anche se il
confronto fallisce. Esce con 1 e dice quali file sono cambiati, comparsi o spariti.

    python prova/controlla_rigenerazione.py
"""
import os
import subprocess
import sys

RADICE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
STANZE = os.path.join(RADICE, 'gioco', 'livelli', 'stanze')


def leggi():
    """Tutti i file di STANZE: percorso relativo -> byte."""
    out = {}
    for cartella, _, nomi in os.walk(STANZE):
        for nome in nomi:
            percorso = os.path.join(cartella, nome)
            with open(percorso, 'rb') as f:
                out[os.path.relpath(percorso, STANZE).replace(os.sep, '/')] = f.read()
    return out


def main():
    prima = leggi()
    ambiente = {k: v for k, v in os.environ.items() if k not in ('BROTEAM_URL', 'BROTEAM_MACHINE_KEY')}
    try:
        corsa = subprocess.run([sys.executable, os.path.join(RADICE, 'prova', 'genera_stanze_dungeon.py')], cwd=RADICE, env=ambiente,
                               stdout=subprocess.DEVNULL, stderr=subprocess.PIPE, text=True, creationflags=0x08000000 if os.name == 'nt' else 0)
        dopo = leggi()
    finally:
        for percorso in set(leggi()) - set(prima):
            os.remove(os.path.join(STANZE, percorso))
        for percorso, dati in prima.items():
            with open(os.path.join(STANZE, percorso), 'wb') as f:
                f.write(dati)
    if corsa.returncode != 0:
        print('FALLITO: il generatore è uscito con', corsa.returncode)
        print(corsa.stderr[-2000:])
        return 1
    diversi = sorted(p for p in prima if p in dopo and prima[p] != dopo[p])
    nuovi = sorted(set(dopo) - set(prima))
    spariti = sorted(set(prima) - set(dopo))
    for etichetta, elenco in (('cambiati', diversi), ('nuovi', nuovi), ('spariti', spariti)):
        for p in elenco:
            print(f'{etichetta}: {p}')
    if diversi or nuovi or spariti:
        print(f'FALLITO: rigenerare cambia {len(diversi) + len(nuovi) + len(spariti)} file; il ritocco a mano va nel generatore.')
        return 1
    print(f'OK: rigenerare le stanze lascia identici i {len(prima)} file.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
