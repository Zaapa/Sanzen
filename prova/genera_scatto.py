"""Genera le animazioni del dash (SNZ-113) del corpo comune in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_scatto.py            riscrive `dash` e `dash_back`, e lascia il resto del file com'è
    python prova/genera_scatto.py --misure   stampa la posa a ogni campione, senza scrivere

`dash` è l'affondo di chi scatta in avanti: spinta sulla gamba dietro, corpo teso e basso con le braccia indietro, e il piede davanti che
pianta e frena. Vale anche di lato: il gioco gira bacino e gambe verso dove si va. `dash_back` è il balzo all'indietro: spinge con la punta,
le gambe restano davanti, e arriva piegato sul piede dietro. La gamba davanti è la sinistra, e il gioco specchia la posa quando è la destra.
Il tempo si allunga o si accorcia con la durata del dash di chi scatta. Gli angoli si danno a mano, l'altezza del bacino viene dalle suole:
qualche centimetro da terra a metà, sul pavimento all'inizio e alla fine (ARCHITETTURA §7.4). Solo libreria standard. Chi le
ritocca in Blockbench non usi più questo script: la sua versione vince.
"""

from __future__ import annotations

import argparse
import json
import math

from genera_accovacciata import animazione
from genera_corsa import FILE
from genera_salto import fra
from genera_scivolata import piu_basso, punti

CAMPIONI = 12  # 0,4 s: nel gioco dura quanto il dash
VOLO = 0.6  # di quanto le suole stanno da terra a metà, in pixel del modello: tre centimetri

# Per ogni osso i gradi (x, y, z) dal riposo, a ogni punto da 0 a 1, come in genera_salto.
DASH = {
    0.0: {
        "pelvis": (-20, 0, 0), "torso": (-10, 0, 0), "head": (22, 0, 0),
        "thigh_l": (66, 0, -3), "shin_l": (-66, 0, 0), "foot_l": (4, 0, 0),
        "thigh_r": (-14, 0, 3), "shin_r": (-14, 0, 0), "foot_r": (-34, 0, 0),
        "upper_arm_l": (-26, 0, -14), "forearm_l": (36, 0, 0), "upper_arm_r": (-10, 0, 14), "forearm_r": (44, 0, 0),
    },
    0.25: {
        "pelvis": (-30, 0, 0), "torso": (-12, 0, 0), "head": (28, 0, 0),
        "thigh_l": (84, 0, -4), "shin_l": (-60, 0, 0), "foot_l": (0, 0, 0),
        "thigh_r": (-24, 0, 4), "shin_r": (-12, 0, 0), "foot_r": (-44, 0, 0),
        "upper_arm_l": (-58, 0, -20), "forearm_l": (16, 0, 0), "upper_arm_r": (-52, 0, 20), "forearm_r": (20, 0, 0),
    },
    0.55: {
        "pelvis": (-26, 0, 0), "torso": (-11, 0, 0), "head": (26, 0, 0),
        "thigh_l": (80, 0, -4), "shin_l": (-42, 0, 0), "foot_l": (2, 0, 0),
        "thigh_r": (-18, 0, 4), "shin_r": (-32, 0, 0), "foot_r": (-40, 0, 0),
        "upper_arm_l": (-50, 0, -26), "forearm_l": (20, 0, 0), "upper_arm_r": (-44, 0, 26), "forearm_r": (24, 0, 0),
    },
    0.8: {
        "pelvis": (-8, 0, 0), "torso": (-6, 0, 0), "head": (10, 0, 0),
        "thigh_l": (62, 0, -5), "shin_l": (-46, 0, 0), "foot_l": (0, 0, 0),
        "thigh_r": (2, 0, 4), "shin_r": (-56, 0, 0), "foot_r": (-24, 0, 0),
        "upper_arm_l": (-14, 0, -34), "forearm_l": (34, 0, 0), "upper_arm_r": (-8, 0, 34), "forearm_r": (38, 0, 0),
    },
    1.0: {
        "pelvis": (-9, 0, 0), "torso": (-8, 0, 0), "head": (10, 0, 0),
        "thigh_l": (52, 0, -4), "shin_l": (-60, 0, 0), "foot_l": None,
        "thigh_r": (-4, 0, 4), "shin_r": (-64, 0, 0), "foot_r": (-10, 0, 0),
        "upper_arm_l": (4, 0, -22), "forearm_l": (36, 0, 0), "upper_arm_r": (8, 0, 22), "forearm_r": (40, 0, 0),
    },
}
DASH_BACK = {
    0.0: {
        "pelvis": (6, 0, 0), "torso": (-10, 0, 0), "head": (2, 0, 0),
        "thigh_l": (30, 0, -4), "shin_l": (-34, 0, 0), "foot_l": (-24, 0, 0),
        "thigh_r": (14, 0, 4), "shin_r": (-34, 0, 0), "foot_r": (-10, 0, 0),
        "upper_arm_l": (34, 0, -20), "forearm_l": (40, 0, 0), "upper_arm_r": (40, 0, 20), "forearm_r": (44, 0, 0),
    },
    0.25: {
        "pelvis": (14, 0, 0), "torso": (-14, 0, 0), "head": (-2, 0, 0),
        "thigh_l": (44, 0, -5), "shin_l": (-24, 0, 0), "foot_l": (-26, 0, 0),
        "thigh_r": (20, 0, 5), "shin_r": (-50, 0, 0), "foot_r": (-16, 0, 0),
        "upper_arm_l": (58, 0, -30), "forearm_l": (26, 0, 0), "upper_arm_r": (64, 0, 30), "forearm_r": (30, 0, 0),
    },
    0.55: {
        "pelvis": (10, 0, 0), "torso": (-15, 0, 0), "head": (2, 0, 0),
        "thigh_l": (52, 0, -5), "shin_l": (-32, 0, 0), "foot_l": (-22, 0, 0),
        "thigh_r": (8, 0, 5), "shin_r": (-50, 0, 0), "foot_r": (-16, 0, 0),
        "upper_arm_l": (50, 0, -36), "forearm_l": (26, 0, 0), "upper_arm_r": (56, 0, 36), "forearm_r": (30, 0, 0),
    },
    0.8: {
        "pelvis": (-8, 0, 0), "torso": (-14, 0, 0), "head": (12, 0, 0),
        "thigh_l": (60, 0, -5), "shin_l": (-48, 0, 0), "foot_l": (-6, 0, 0),
        "thigh_r": (6, 0, 5), "shin_r": (-46, 0, 0), "foot_r": (14, 0, 0),
        "upper_arm_l": (20, 0, -36), "forearm_l": (34, 0, 0), "upper_arm_r": (24, 0, 36), "forearm_r": (36, 0, 0),
    },
    1.0: {
        "pelvis": (-11, 0, 0), "torso": (-11, 0, 0), "head": (12, 0, 0),
        "thigh_l": (56, 0, -5), "shin_l": (-62, 0, 0), "foot_l": None,
        "thigh_r": (26, 0, 5), "shin_r": (-60, 0, 0), "foot_r": None,
        "upper_arm_l": (6, 0, -24), "forearm_l": (36, 0, 0), "upper_arm_r": (10, 0, 24), "forearm_r": (38, 0, 0),
    },
}


def posa(pose: dict):
    def a(i: int) -> dict:
        t = i / CAMPIONI
        ossa = fra(pose, t)
        alto = VOLO * math.sin(math.pi * min(1, t / 0.8)) if t < 0.8 else 0
        ossa["pelvis"]["position"] = (0, alto - piu_basso(ossa, lambda cubo: True), 0)
        return ossa
    return a


ANIMAZIONI = (("dash", posa(DASH)), ("dash_back", posa(DASH_BACK)))


def main() -> None:
    leggi = argparse.ArgumentParser(description="Genera dash e dash_back in base_animazioni.bbmodel.")
    leggi.add_argument("--misure", action="store_true", help="stampa le pose e non scrive")
    if leggi.parse_args().misure:
        for nome, una in ANIMAZIONI:
            for i in range(0, CAMPIONI + 1, 2):
                cubi, ossa = punti(una(i)), una(i)
                print(nome, i, f"cima {max(q[1] for c in cubi.values() for q in c) * 0.75 / 16:.2f} m; bacino {ossa['pelvis']['position'][1] * 0.75 / 16:.2f}, {ossa['pelvis']['position'][2] * 0.75 / 16:.2f}; suole " + ", ".join(f"{min(q[1] for q in cubi[n]) * 0.75 / 16:.2f}" for n in ("piede_l", "piede_r")))
        return
    modello = json.loads(FILE.read_text(encoding="utf-8"))
    altre = [a for a in modello["animations"] if a["name"] not in {nome for nome, _ in ANIMAZIONI}]
    dopo = next(i for i, a in enumerate(altre) if a["name"] == "slide") + 1
    nuove = []
    for nome, una in ANIMAZIONI:
        nuova = animazione(modello, nome, CAMPIONI, 1, una, chiude=False)
        nuova["loop"] = "hold"  # non è un ciclo: l'ultima posa è un'altra
        nuove.append(nuova)
    modello["animations"] = [*altre[:dopo], *nuove, *altre[dopo:]]
    with FILE.open("w", encoding="utf-8", newline="") as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent="\t", sort_keys=True, ensure_ascii=False))


if __name__ == "__main__":
    main()
