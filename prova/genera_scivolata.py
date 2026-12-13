"""Genera l'animazione `slide` del corpo comune (SNZ-119) in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_scivolata.py            riscrive `slide`, e lascia il resto del file com'è
    python prova/genera_scivolata.py --misure   stampa la posa a ogni campione, senza scrivere

Una gamba tesa avanti sul tallone, l'altra piegata col ginocchio in su e il piede a terra, il busto indietro e girato sul fianco, una
mano verso terra e l'altro braccio avanti per l'equilibrio. Entrare e uscire dalla posa lo fa il gioco; qui c'è ciò che succede
intanto: si affonda, ci si assesta, e verso la fine ci si comincia a tirare su. Gli angoli si danno a mano, e l'altezza del bacino viene da
sé: il corpo si appoggia sul suo punto più basso e la mano sfiora terra, così niente entra nel pavimento (ARCHITETTURA §7.4). Dura quanto la scivolata di
parametri_provvisori.json, ma il gioco la allunga o l'accorcia se quella cambia. Solo libreria standard. Chi la ritocca in
Blockbench non usi più questo script: la sua versione vince.
"""

from __future__ import annotations

import argparse
import json
import uuid

from foglio_vestiti import MODELLI, applica, attorno, per, sposta
from genera_accovacciata import animazione, dolce
from genera_corsa import FILE

CAMPIONI = 24  # 0,8 s

# Quanto il corpo sta indietro rispetto a dove va il personaggio, in unità: la gamba tesa sporge, e contro un muro non ci entra.
INDIETRO = 5.0

# Gradi (x, y, z) rispetto al riposo: x positivo alza in avanti una gamba e piega indietro il bacino, z positivo inclina a sinistra.
AFFONDO = {
    "pelvis": (43, 0, 8), "torso": (-9, -8, 5), "head": (-25, 5, -8),
    "thigh_l": (51, 0, -5), "shin_l": (-5, 0, 0), "foot_l": (-16, 0, 0),
    "thigh_r": (82, 0, 8), "shin_r": (-88, 0, 0), "foot_r": (-37, 0, -8),
    "upper_arm_l": (-50, 0, -24), "forearm_l": (44, 0, 0), "hand_l": (24, 0, 0),
    "upper_arm_r": (46, 0, 26), "forearm_r": (44, 0, 0), "hand_r": (0, 0, 0),
}
# Verso la fine: il busto torna su, il piede piegato prende il peso.
RISALITA = {
    "pelvis": (27, 0, 5), "torso": (-12, -4, 3), "head": (-12, 3, -5),
    "thigh_l": (54, 0, -4), "shin_l": (-22, 0, 0), "foot_l": (-20, 0, 0),
    "thigh_r": (84, 0, 5), "shin_r": (-89, 0, 0), "foot_r": (-22, 0, -3),
    "upper_arm_l": (-46, 0, -22), "forearm_l": (30, 0, 0), "hand_l": (14, 0, 0),
    "upper_arm_r": (56, 0, 18), "forearm_r": (52, 0, 0), "hand_r": (0, 0, 0),
}
# Di quanto l'assestamento, dopo l'affondo, si discosta; sparisce prima della risalita.
ASSESTO = {"pelvis": (2, 0, 1), "torso": (2, 0, 0), "head": (-1, 0, 0), "upper_arm_r": (-9, 0, 5), "thigh_l": (-2, 0, 0)}

CORPO = MODELLI["base"]
BRACCIO = ("braccio_l", "giunto_gomito_l", "avambraccio_l", "giunto_polso_l", "mano_l")
SFIORA = 0.3  # unità fra la mano e terra: meno di un centimetro e mezzo


def matrici(ossa: dict) -> dict:
    """Osso -> matrice dal riposo alla posa, come nel gioco."""
    fatte = {}
    for osso, (padre, perno) in CORPO.ossa.items():
        qui = per(sposta(ossa[osso].get("position", (0, 0, 0))), attorno(ossa[osso]["rotation"], perno))
        fatte[osso] = per(fatte[padre], qui) if padre else qui
    return fatte


def punti(ossa: dict) -> dict[str, list]:
    """Cubo -> i suoi vertici nella posa."""
    qui, trovati = matrici(ossa), {}
    for nome, _, angoli, _ in CORPO.quadri:
        for p, pesi in angoli:
            q = [0.0, 0.0, 0.0]
            for osso, peso in pesi:
                if peso:
                    q = [a + b * peso for a, b in zip(q, applica(qui[osso], p))]
            trovati.setdefault(nome, []).append(q)
    return trovati


def piu_basso(ossa: dict, quali) -> float:
    return min(q[1] for cubo, trovati in punti(ossa).items() if quali(cubo) for q in trovati)


def posa(i: int) -> dict:
    t = i / CAMPIONI
    risale = dolce((t - 0.62) / 0.38)
    onda = dolce(t / 0.2) * (1 - dolce((t - 0.25) / 0.4))
    ossa = {}
    for osso, giu in AFFONDO.items():
        su, scarto = RISALITA[osso], ASSESTO.get(osso, (0, 0, 0))
        ossa[osso] = {"rotation": tuple(a + (b - a) * risale + s * onda for a, b, s in zip(giu, su, scarto))}
    ossa["pelvis"]["position"] = (0, 0, INDIETRO)
    ossa["pelvis"]["position"] = (0, -piu_basso(ossa, lambda cubo: cubo not in BRACCIO), INDIETRO)

    # La mano sfiora terra: il braccio si apre in fuori quanto serve.
    while piu_basso(ossa, lambda cubo: cubo in BRACCIO) < SFIORA:
        x, y, z = ossa["upper_arm_l"]["rotation"]
        ossa["upper_arm_l"]["rotation"] = (x, y, z - 0.25)
    return ossa


def main() -> None:
    leggi = argparse.ArgumentParser(description="Genera slide in base_animazioni.bbmodel.")
    leggi.add_argument("--misure", action="store_true", help="stampa le pose e non scrive")
    if leggi.parse_args().misure:
        for i in range(0, CAMPIONI + 1, 4):
            ossa = posa(i)
            cubi = punti(ossa)
            terra = ", ".join(f"{n} {min(q[1] for q in cubi[n]):.1f}" for n in ("bacino", "piede_l", "piede_r", "mano_l", "coscia_l", "stinco_l"))
            print(i, f"cima {max(q[1] for c in cubi.values() for q in c) * 0.75 / 16:.2f} m, avanti {-min(q[2] for c in cubi.values() for q in c) * 0.75 / 16:.2f} m, indietro {max(q[2] for c in cubi.values() for q in c) * 0.75 / 16:.2f} m; più bassi: {terra}")
        return
    modello = json.loads(FILE.read_text(encoding="utf-8"))
    # Non è un ciclo: `animazione` chiude tornando alla prima posa, e qui l'ultima è un'altra.
    nuova = animazione(modello, "slide", CAMPIONI, 2, posa, chiude=False)
    nuova["loop"] = "hold"
    altre = [a for a in modello["animations"] if a["name"] != "slide"]
    dopo = next(i for i, a in enumerate(altre) if a["name"] == "run") + 1
    modello["animations"] = [*altre[:dopo], nuova, *altre[dopo:]]
    with FILE.open("w", encoding="utf-8", newline="") as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent="\t", sort_keys=True, ensure_ascii=False))


if __name__ == "__main__":
    main()
