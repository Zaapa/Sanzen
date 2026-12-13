"""Genera le animazioni del salto (SNZ-118) del corpo comune in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_salto.py            riscrive `jump`, `leap` e `land`, e lascia il resto del file com'è
    python prova/genera_salto.py --misure   stampa la posa a ogni campione, senza scrivere

`jump` è il salto da fermi, a gambe unite; `leap` quello in corsa, una falcata con la gamba sinistra davanti (il gioco la specchia quando
davanti c'è la destra). In tutti e due il tempo non è quello dell'orologio ma il punto del volo: la prima posa è lo stacco, quella di
mezzo la cima, l'ultima i piedi che cercano terra; lo sceglie il gioco dalla velocità verticale. `land` è l'atterraggio: le ginocchia si
piegano e ci si raddrizza, e il gioco lo sfuma nella posa di chi sta fermo o corre. Gli angoli si danno a mano; a terra l'altezza del
bacino viene da sé, coi piedi piatti e sotto il corpo (ARCHITETTURA §7.4). Solo libreria standard. Chi le ritocca in Blockbench
non usi più questo script: la sua versione vince.
"""

from __future__ import annotations

import argparse
import json

from genera_accovacciata import animazione
from genera_corsa import FILE
from genera_scivolata import CORPO, piu_basso, punti

VOLO = 24  # 0,8 s: quanto un salto, così chi guarda il file la vede al suo ritmo
TERRA = 12  # 0,4 s

# Per ogni osso i gradi (x, y, z) dal riposo, a ogni punto da 0 a 1: x positivo alza in avanti un arto, tende il piede se negativo
# e piega indietro bacino e busto; z in fuori è negativo a sinistra e positivo a destra.
JUMP = {
    0.0: {
        "pelvis": (1, 0, 0), "torso": (5, 0, 0), "head": (6, 0, 0),
        "thigh_l": (-5, 0, -2), "shin_l": (-4, 0, 0), "foot_l": (-40, 0, 0),
        "thigh_r": (-7, 0, 2), "shin_r": (-6, 0, 0), "foot_r": (-42, 0, 0),
        "upper_arm_l": (66, 0, -18), "forearm_l": (34, 0, 0), "upper_arm_r": (72, 0, 18), "forearm_r": (38, 0, 0),
    },
    0.25: {
        "pelvis": (-3, 0, 0), "torso": (-2, 0, 0), "head": (4, 0, 0),
        "thigh_l": (36, 0, -4), "shin_l": (-54, 0, 0), "foot_l": (-14, 0, 0),
        "thigh_r": (22, 0, 4), "shin_r": (-44, 0, 0), "foot_r": (-16, 0, 0),
        "upper_arm_l": (64, 0, -34), "forearm_l": (34, 0, 0), "upper_arm_r": (70, 0, 34), "forearm_r": (38, 0, 0),
    },
    0.5: {
        "pelvis": (-6, 0, 0), "torso": (-8, 0, 0), "head": (2, 0, 0),
        "thigh_l": (62, 0, -6), "shin_l": (-82, 0, 0), "foot_l": (4, 0, 0),
        "thigh_r": (44, 0, 6), "shin_r": (-70, 0, 0), "foot_r": (6, 0, 0),
        "upper_arm_l": (38, 0, -52), "forearm_l": (34, 0, 0), "upper_arm_r": (42, 0, 52), "forearm_r": (38, 0, 0),
    },
    0.78: {
        "pelvis": (-4, 0, 0), "torso": (-8, 0, 0), "head": (-4, 0, 0),
        "thigh_l": (34, 0, -6), "shin_l": (-44, 0, 0), "foot_l": (-6, 0, 0),
        "thigh_r": (27, 0, 6), "shin_r": (-42, 0, 0), "foot_r": (-8, 0, 0),
        "upper_arm_l": (20, 0, -50), "forearm_l": (36, 0, 0), "upper_arm_r": (22, 0, 50), "forearm_r": (38, 0, 0),
    },
    1.0: {
        "pelvis": (-3, 0, 0), "torso": (-7, 0, 0), "head": (-6, 0, 0),
        "thigh_l": (20, 0, -5), "shin_l": (-25, 0, 0), "foot_l": (4, 0, 0),
        "thigh_r": (17, 0, 5), "shin_r": (-24, 0, 0), "foot_r": (4, 0, 0),
        "upper_arm_l": (12, 0, -44), "forearm_l": (34, 0, 0), "upper_arm_r": (12, 0, 44), "forearm_r": (34, 0, 0),
    },
}
LEAP = {
    0.0: {
        "pelvis": (-6, 0, 0), "torso": (-2, 7, 0), "head": (4, -7, 0),
        "thigh_l": (56, 0, -2), "shin_l": (-66, 0, 0), "foot_l": (-14, 0, 0),
        "thigh_r": (-22, 0, 2), "shin_r": (-8, 0, 0), "foot_r": (-44, 0, 0),
        "upper_arm_l": (-44, 0, -10), "forearm_l": (70, 0, 0), "upper_arm_r": (56, 0, 10), "forearm_r": (74, 0, 0),
    },
    0.3: {
        "pelvis": (-7, 0, 0), "torso": (-5, 8, 0), "head": (3, -8, 0),
        "thigh_l": (64, 0, -3), "shin_l": (-54, 0, 0), "foot_l": (-14, 0, 0),
        "thigh_r": (-30, 0, 3), "shin_r": (-34, 0, 0), "foot_r": (-40, 0, 0),
        "upper_arm_l": (-46, 0, -22), "forearm_l": (58, 0, 0), "upper_arm_r": (58, 0, 20), "forearm_r": (64, 0, 0),
    },
    0.55: {
        "pelvis": (-7, 0, 0), "torso": (-8, 7, 0), "head": (1, -7, 0),
        "thigh_l": (60, 0, -4), "shin_l": (-40, 0, 0), "foot_l": (-8, 0, 0),
        "thigh_r": (-28, 0, 4), "shin_r": (-54, 0, 0), "foot_r": (-34, 0, 0),
        "upper_arm_l": (-32, 0, -34), "forearm_l": (48, 0, 0), "upper_arm_r": (44, 0, 30), "forearm_r": (54, 0, 0),
    },
    0.8: {
        "pelvis": (-6, 0, 0), "torso": (-8, 4, 0), "head": (-2, -4, 0),
        "thigh_l": (44, 0, -4), "shin_l": (-24, 0, 0), "foot_l": (0, 0, 0),
        "thigh_r": (-14, 0, 3), "shin_r": (-58, 0, 0), "foot_r": (-24, 0, 0),
        "upper_arm_l": (-20, 0, -32), "forearm_l": (46, 0, 0), "upper_arm_r": (30, 0, 30), "forearm_r": (50, 0, 0),
    },
    1.0: {
        "pelvis": (-5, 0, 0), "torso": (-7, 2, 0), "head": (-3, -2, 0),
        "thigh_l": (32, 0, -3), "shin_l": (-20, 0, 0), "foot_l": (2, 0, 0),
        "thigh_r": (2, 0, 2), "shin_r": (-54, 0, 0), "foot_r": (-16, 0, 0),
        "upper_arm_l": (-12, 0, -24), "forearm_l": (48, 0, 0), "upper_arm_r": (22, 0, 24), "forearm_r": (52, 0, 0),
    },
}
# Il piede sta piatto: il suo angolo è quello che manca (None).
LAND = {
    0.0: JUMP[1.0],
    0.28: {
        "pelvis": (-12, 0, 0), "torso": (-13, 0, 0), "head": (12, 0, 0),
        "thigh_l": (62, 0, -6), "shin_l": (-78, 0, 0), "foot_l": None,
        "thigh_r": (56, 0, 6), "shin_r": (-74, 0, 0), "foot_r": None,
        "upper_arm_l": (-16, 0, -30), "forearm_l": (34, 0, 0), "upper_arm_r": (-12, 0, 30), "forearm_r": (36, 0, 0),
    },
    0.5: {
        "pelvis": (-9, 0, 0), "torso": (-10, 0, 0), "head": (9, 0, 0),
        "thigh_l": (48, 0, -5), "shin_l": (-62, 0, 0), "foot_l": None,
        "thigh_r": (44, 0, 5), "shin_r": (-59, 0, 0), "foot_r": None,
        "upper_arm_l": (-8, 0, -20), "forearm_l": (28, 0, 0), "upper_arm_r": (-6, 0, 20), "forearm_r": (30, 0, 0),
    },
    1.0: {
        "pelvis": (0, 0, 0), "torso": (0, 0, 0), "head": (0, 0, 0),
        "thigh_l": (5, 0, -2), "shin_l": (-10, 0, 0), "foot_l": None,
        "thigh_r": (5, 0, 2), "shin_r": (-10, 0, 0), "foot_r": None,
        "upper_arm_l": (3, 0, -6), "forearm_l": (12, 0, 0), "upper_arm_r": (3, 0, 6), "forearm_r": (12, 0, 0),
    },
}


def angoli(pose: dict, osso: str, punto: float) -> tuple[float, float, float]:
    valore = pose[punto].get(osso, (0, 0, 0))
    if valore is not None:
        return valore
    lato = osso[-1]
    return -sum(pose[punto][altro][0] for altro in ("pelvis", f"thigh_{lato}", f"shin_{lato}")), 0, -pose[punto][f"thigh_{lato}"][2]


def fra(pose: dict, t: float) -> dict:
    """La posa a t, fra quelle date: una curva che passa da tutte senza spigoli (Hermite, le tangenti dalle due vicine)."""
    punti_dati = sorted(pose)
    ossa = {}
    for osso in CORPO.ossa:
        valori = [angoli(pose, osso, p) for p in punti_dati]
        pendenze = []
        for i in range(len(valori)):
            a, b = max(0, i - 1), min(len(valori) - 1, i + 1)
            pendenze.append([(y - x) / (punti_dati[b] - punti_dati[a]) for x, y in zip(valori[a], valori[b])])
        i = next((i for i in range(len(punti_dati) - 1) if t <= punti_dati[i + 1]), len(punti_dati) - 2)
        largo = punti_dati[i + 1] - punti_dati[i]
        s = (t - punti_dati[i]) / largo
        h = (2 * s**3 - 3 * s**2 + 1, (s**3 - 2 * s**2 + s) * largo, -2 * s**3 + 3 * s**2, (s**3 - s**2) * largo)
        ossa[osso] = {"rotation": tuple(h[0] * a + h[1] * m + h[2] * b + h[3] * n for a, m, b, n in zip(valori[i], pendenze[i], valori[i + 1], pendenze[i + 1]))}
    ossa["pelvis"]["position"] = (0, 0, 0)
    return ossa


def posa_jump(i: int) -> dict:
    return fra(JUMP, i / VOLO)


def posa_leap(i: int) -> dict:
    return fra(LEAP, i / VOLO)


def mezzo_piede(ossa: dict) -> float:
    cubi = punti(ossa)
    return sum(q[2] for lato in "lr" for q in cubi[f"piede_{lato}"]) / sum(len(cubi[f"piede_{lato}"]) for lato in "lr")


FERMO = mezzo_piede({osso: {"rotation": (0, 0, 0)} for osso in CORPO.ossa})


def posa_land(i: int) -> dict:
    ossa = fra(LAND, i / TERRA)
    ossa["pelvis"]["position"] = (0, -piu_basso(ossa, lambda cubo: True), FERMO - mezzo_piede(ossa))
    return ossa


ANIMAZIONI = (("jump", VOLO, posa_jump), ("leap", VOLO, posa_leap), ("land", TERRA, posa_land))


def main() -> None:
    leggi = argparse.ArgumentParser(description="Genera jump, leap e land in base_animazioni.bbmodel.")
    leggi.add_argument("--misure", action="store_true", help="stampa le pose e non scrive")
    if leggi.parse_args().misure:
        for nome, campioni, posa in ANIMAZIONI:
            for i in range(0, campioni + 1, 3):
                cubi = punti(posa(i))
                print(nome, i, f"cima {max(q[1] for c in cubi.values() for q in c) * 0.75 / 16:.2f} m; suole " + ", ".join(f"{min(q[1] for q in cubi[n]) * 0.75 / 16:.2f}" for n in ("piede_l", "piede_r")))
        return
    modello = json.loads(FILE.read_text(encoding="utf-8"))
    altre = [a for a in modello["animations"] if a["name"] not in {nome for nome, _, _ in ANIMAZIONI}]
    dopo = next(i for i, a in enumerate(altre) if a["name"] == "slide") + 1
    nuove = []
    for nome, campioni, posa in ANIMAZIONI:
        # Non sono cicli: l'ultima posa è un'altra.
        nuova = animazione(modello, nome, campioni, 2 if campioni == VOLO else 1, posa, chiude=False)
        nuova["loop"] = "hold"
        nuove.append(nuova)
    modello["animations"] = [*altre[:dopo], *nuove, *altre[dopo:]]
    with FILE.open("w", encoding="utf-8", newline="") as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent="\t", sort_keys=True, ensure_ascii=False))


if __name__ == "__main__":
    main()
