"""Genera i gesti con cui si estrae l'arma, del corpo comune, in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_estrazione.py            riscrive `draw_hip_back` e `draw_back`, e lascia il resto del file com'è

`draw_hip_back` porta la mano destra all'elsa, al fianco sinistro, e la sinistra dietro la schiena, allo scudo; `draw_back` solo la sinistra
dietro la schiena, all'arco. A metà le mani sono sull'arma, e lì passa di mano; riporre è lo stesso gesto all'indietro. Contano solo busto e
braccia: il gioco li mette sopra ciò che le gambe stanno facendo, entrando e uscendo da solo, e lo allunga o lo accorcia a `combat.drawSeconds`
(ARCHITETTURA §7.4, «Le armi riposte»). Solo libreria standard. Chi le ritocca in Blockbench non usi più questo script.
"""
import json

from genera_accovacciata import animazione
from genera_corsa import FILE
from genera_salto import fra

CAMPIONI = 9  # 0,3 s

# Gradi (x, y, z) dal riposo, a ogni punto del gesto da 0 a 1, come in genera_salto.
SINISTRA = {
    0.0: {"upper_arm_l": (-8, -6, -22), "forearm_l": (26, -10, 18), "hand_l": (0, 0, 0)},
    0.5: {"upper_arm_l": (-34, -22, -17), "forearm_l": (0, -38, 66), "hand_l": (0, 0, 24)},
    0.75: {"upper_arm_l": (-18, -8, -40), "forearm_l": (22, -14, 30), "hand_l": (0, 0, 8)},
    1.0: {"upper_arm_l": (14, 0, -20), "forearm_l": (40, 0, 4), "hand_l": (0, 0, 0)},
}
DESTRA = {
    0.0: {"upper_arm_r": (34, 8, 4), "forearm_r": (40, 14, -10), "hand_r": (0, 0, 0)},
    0.5: {"upper_arm_r": (72, 20, 6), "forearm_r": (4, 28, -28), "hand_r": (0, 0, -26)},
    0.75: {"upper_arm_r": (66, 2, 8), "forearm_r": (30, 10, -6), "hand_r": (0, 0, -8)},
    1.0: {"upper_arm_r": (30, 0, 12), "forearm_r": (36, 0, 0), "hand_r": (0, 0, 0)},
}


def gesto(giro: float, *braccia: dict) -> dict:
    """Le braccia insieme, col busto che si gira di `giro` gradi verso l'arma, la testa no, e torna."""
    pose = {}
    for punto, quanto in ((0.0, 0.3), (0.5, 1.0), (0.75, 0.2), (1.0, 0.0)):
        pose[punto] = {"torso": (0, giro * quanto, 0), "head": (0, -giro * quanto, 0)}
        for braccio in braccia:
            pose[punto].update(braccio[punto])
    return pose


ANIMAZIONI = (("draw_hip_back", gesto(13, SINISTRA, DESTRA)), ("draw_back", gesto(-9, SINISTRA)))


def main() -> None:
    modello = json.loads(FILE.read_text(encoding="utf-8"))
    nomi = [nome for nome, _ in ANIMAZIONI]
    altre = [a for a in modello["animations"] if a["name"] not in nomi]
    nuove = []
    for nome, pose in ANIMAZIONI:
        # Le ossa che il gesto non usa restano senza chiavi: nel gioco le muove ciò che il personaggio sta facendo.
        nuova = animazione(modello, nome, CAMPIONI, 1, lambda i, pose=pose: {o: v if o in pose[0.0] else {} for o, v in fra(pose, i / CAMPIONI).items()}, chiude=False)
        nuova["loop"] = "hold"
        nuove.append(nuova)
    modello["animations"] = [*altre, *nuove]
    with FILE.open("w", encoding="utf-8", newline="") as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent="\t", sort_keys=True, ensure_ascii=False))


if __name__ == "__main__":
    main()
