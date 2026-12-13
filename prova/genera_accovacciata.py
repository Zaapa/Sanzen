"""Genera le animazioni `crouch_idle` e `crouch_walk` del corpo comune (SNZ-112) in gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_accovacciata.py            riscrive le due animazioni, e lascia il resto del file com'è
    python prova/genera_accovacciata.py --misure   stampa le pose a ogni campione, senza scrivere

Come genera_corsa.py: le gambe si ricavano da dove sta il piede, che a terra scorre all'indietro sempre alla stessa
velocità. Un ginocchio non passa i 90° (BendLimits): è ciò che decide quanto si può stare bassi, e il bacino sale un poco
quando un piede passa sotto di lui. Solo libreria standard. Chi le ritocca in Blockbench non usi più questo script.
"""

from __future__ import annotations

import argparse
import json
import math
import uuid

from genera_corsa import ANCA, CAMPIONI, COSCIA, FILE, FPS, META, PUNTA, STINCO, SUOLA, numero, ruota

SPAZIO = uuid.UUID("6f1d3a52-5b0e-5c0b-9a57-0c5a11200112")

# Gradi. Bacino e busto si piegano in avanti, la testa torna su quanto può: si guarda dove si va.
BACINO = -27.0
BUSTO = -14.5
TESTA = 30.0

# Da fermi: un piede un poco avanti e uno indietro, vicino a dove stavano in piedi. In unità (1/16 m).
FERMO_CAMPIONI = 72  # 2,4 s
FERMO_BACINO = -4.4
FERMO_Z = 0.6
FERMO_PIEDI = {"l": -2.4, "r": 3.2}

# Il passo: il piede sinistro arriva al campione PRIMO e resta a terra per APPOGGIO campioni, più di mezzo ciclo: ce n'è
# sempre almeno uno a terra. Il centro dell'appoggio è quello di walk e run.
APPOGGIO = 13
PRIMO = 4.5 - APPOGGIO / 2
PASSO = 34.0  # unità in un ciclo: 1,6 m alla scala del gioco
PASSO_Z = 1.2
PASSO_BACINO = -22.6  # un poco più dritto: la coscia che va avanti non passa i 90° dal bacino
ARRIVO = -6.9
BASSO, ALTO = -4.0, -3.2
TALLONE = -26.0
ALZATA = 1.1
PIEGATO = 10.75  # la gamba più corta, dall'anca alla caviglia, con un filo di margine sui 90° del ginocchio


def dolce(t: float) -> float:
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def gamba(caviglia_y: float, caviglia_z: float, bacino_y: float, bacino_z: float, piede: float) -> tuple[float, float, float]:
    """Coscia (rispetto a un bacino dritto), ginocchio e caviglia, in gradi, perché la caviglia stia lì col piede così inclinato."""
    giu, dietro = ANCA + bacino_y - caviglia_y, caviglia_z - bacino_z
    lungo = math.hypot(giu, dietro)
    if not math.hypot(COSCIA, STINCO) <= lungo <= COSCIA + STINCO:
        raise ValueError(f"la gamba dovrebbe essere lunga {lungo:.2f} unità: con la caviglia in y {caviglia_y:.2f}, z {caviglia_z:.2f} il ginocchio non ci arriva")
    verso = math.degrees(math.atan2(-dietro, giu))
    coscia = verso + math.degrees(math.acos((COSCIA**2 + lungo**2 - STINCO**2) / (2 * COSCIA * lungo)))
    ginocchio = math.degrees(math.acos((COSCIA**2 + STINCO**2 - lungo**2) / (2 * COSCIA * STINCO))) - 180.0
    return coscia, ginocchio, piede - coscia - ginocchio


def metti_gamba(ossa: dict, lato: str, angoli: tuple[float, float, float], bacino: float) -> None:
    coscia, ginocchio, caviglia = angoli
    ossa[f"thigh_{lato}"] = {"rotation": (coscia - bacino, 0, 0)}
    ossa[f"shin_{lato}"] = {"rotation": (ginocchio, 0, 0)}
    ossa[f"foot_{lato}"] = {"rotation": (caviglia, 0, 0)}


def posa_ferma(i: int) -> dict:
    """Il respiro: il bacino scende di un soffio e torna, coi piedi fermi."""
    respiro = 0.5 - 0.5 * math.cos(2 * math.pi * i / FERMO_CAMPIONI)
    y = FERMO_BACINO + 0.25 * (1 - respiro)
    ossa = {
        "pelvis": {"rotation": (BACINO, 0, 0), "position": (0, y, FERMO_Z)},
        "torso": {"rotation": (BUSTO + 1.5 * respiro, 0, 0)},
        "head": {"rotation": (TESTA - 1.5 * respiro, 0, 0)},
    }
    for lato, fuori in (("l", -1), ("r", 1)):
        ossa[f"upper_arm_{lato}"] = {"rotation": (50.0 + 2.0 * respiro, 0, (9.0 + respiro) * fuori)}
        ossa[f"forearm_{lato}"] = {"rotation": (58.0 + 2.0 * respiro, 0, 0)}
        ossa[f"hand_{lato}"] = {"rotation": (0, 0, 0)}
        metti_gamba(ossa, lato, gamba(-SUOLA, FERMO_PIEDI[lato], y, FERMO_Z, 0.0), BACINO)
    return ossa


def bacino_y(i: float) -> float:
    """Più alto a metà di ogni appoggio, quando l'altro piede passa; più basso coi piedi lontani."""
    onda = 0.5 + 0.5 * math.cos(2 * math.pi * (i - PRIMO - APPOGGIO / 2) / META)
    return BASSO + (ALTO - BASSO) * onda


def a_terra(dopo: float) -> tuple[float, float, float]:
    """Caviglia (y, z) e inclinazione del piede, `dopo` campioni dall'arrivo: la punta va all'indietro a velocità costante."""
    piede = TALLONE * dolce((dopo / APPOGGIO - 0.62) / 0.38)
    dy, dz = ruota(piede, SUOLA, PUNTA)
    return -dy, ARRIVO + PUNTA + PASSO * dopo / CAMPIONI - dz, piede


def piede(i: float) -> tuple[float, float, float]:
    dopo = (i - PRIMO) % CAMPIONI
    if dopo <= APPOGGIO:
        return a_terra(dopo)
    # In aria: da dove si stacca a dove arriva, radente; parte e arriva con la velocità che ha a terra.
    volo = CAMPIONI - APPOGGIO
    t = (dopo - APPOGGIO) / volo
    (y0, z0, p0), (y1, z1, p1) = a_terra(APPOGGIO), a_terra(0)
    (ya, za, _), (yb, zb, _) = a_terra(APPOGGIO - 0.01), a_terra(0.01)
    v0, v1 = (z0 - za) / 0.01 * volo, (zb - z1) / 0.01 * volo
    z = (2 * t**3 - 3 * t**2 + 1) * z0 + (t**3 - 2 * t**2 + t) * v0 + (3 * t**2 - 2 * t**3) * z1 + (t**3 - t**2) * v1
    inclinato = p0 + (p1 - p0) * dolce(t / 0.5) + 6.0 * math.sin(math.pi * dolce((t - 0.45) / 0.55))
    y = y0 + (y1 - y0) * dolce(t / 0.7) + ALZATA * math.sin(math.pi * t) ** 1.2
    # Il ginocchio non si chiude di più: sotto l'anca il piede passa radente.
    sotto = ANCA + bacino_y(i) - math.sqrt(max(0.0, PIEGATO**2 - (z - PASSO_Z) ** 2))
    return min(y, sotto), z, inclinato


def altezza_suola(y: float, inclinato: float) -> float:
    return y + min(ruota(inclinato, SUOLA, z)[0] for z in (PUNTA, 2.0))


def posa_passo(i: float) -> dict:
    onda = math.cos(2 * math.pi * (i - PRIMO) / CAMPIONI)  # 1 quando il piede sinistro arriva
    y = bacino_y(i)
    ossa = {
        "pelvis": {"rotation": (PASSO_BACINO, 0, 0), "position": (0, y, PASSO_Z)},
        "torso": {"rotation": (BUSTO, 3.0 * onda, 0)},
        "head": {"rotation": (TESTA - 1.5, -3.0 * onda, 0)},
    }
    for lato, verso, fuori in (("l", -onda, -1), ("r", onda, 1)):
        ossa[f"upper_arm_{lato}"] = {"rotation": (42.0 + 15.0 * verso, 0, 9.0 * fuori)}
        ossa[f"forearm_{lato}"] = {"rotation": (60.0 + 6.0 * verso, 0, 0)}
        ossa[f"hand_{lato}"] = {"rotation": (0, 0, 0)}
    for lato, campione in (("l", i), ("r", i + META)):
        cy, cz, inclinato = piede(campione)
        metti_gamba(ossa, lato, gamba(cy, cz, y, PASSO_Z, inclinato), PASSO_BACINO)
    return ossa


def in_cima(ossa: dict) -> float:
    """Il punto più alto della testa, in metri alla scala del gioco."""
    p, b, t = (ossa[osso]["rotation"][0] for osso in ("pelvis", "torso", "head"))
    y = ANCA + ossa["pelvis"]["position"][1] + ruota(p, 2, 0)[0] + ruota(p + b, 9, 0)[0]
    return (y + max(ruota(p + b + t, 8, z)[0] for z in (-4, 4))) * 0.75 / 16


def animazione(modello: dict, nome_animazione: str, campioni: int, ogni: int, posa, chiude: bool = True) -> dict:
    """Le chiavi della posa, ogni tanti campioni; un ciclo finisce dov'è cominciato, il resto dove arriva."""
    esempio = next(a for a in modello["animations"] if a["name"] == "walk")
    pose = [posa(i) for i in range(0, campioni, ogni)] + [posa(0 if chiude else campioni)]
    animatori = {}
    for identita, osso in esempio["animators"].items():
        nome = osso["name"]
        chiavi = []
        for canale in ("rotation", "position"):
            if canale not in pose[0][nome]:
                continue
            valori = [tuple(numero(v) for v in p[nome][canale]) for p in pose]
            if len(set(valori)) == 1:
                valori = valori[:1]
            for i, (x, y, z) in enumerate(valori):
                chiavi.append({
                    "channel": canale, "color": -1, "data_points": [{"x": x, "y": y, "z": z}], "interpolation": "linear",
                    "time": round(i * ogni / FPS, 4), "uuid": str(uuid.uuid5(SPAZIO, f"{nome_animazione}/{nome}/{canale}/{i}")),
                })
        animatori[identita] = {"keyframes": chiavi, "name": nome, "type": "bone"}
    return {**esempio, "animators": animatori, "length": round(campioni / FPS, 4), "name": nome_animazione, "uuid": str(uuid.uuid5(SPAZIO, nome_animazione))}


# Nome, quanti campioni dura, ogni quanti una chiave, e la posa.
ANIMAZIONI = [("crouch_idle", FERMO_CAMPIONI, 6, posa_ferma), ("crouch_walk", CAMPIONI, 1, posa_passo)]


def main() -> None:
    leggi = argparse.ArgumentParser(description="Genera crouch_idle e crouch_walk in base_animazioni.bbmodel.")
    leggi.add_argument("--misure", action="store_true", help="stampa le pose e non scrive")
    if leggi.parse_args().misure:
        for nome, campioni, _, posa in ANIMAZIONI:
            for i in range(0, campioni, campioni // 24):
                ossa = posa(i)
                gambe = "  ".join("%s coscia %.0f ginocchio %.0f piede %.0f" % (lato, *(ossa[f"{osso}_{lato}"]["rotation"][0] for osso in ("thigh", "shin", "foot"))) for lato in "lr")
                extra = "  caviglia sx y %.2f z %.2f, suola a %.2f" % (*piede(i)[:2], altezza_suola(piede(i)[0], piede(i)[2])) if nome == "crouch_walk" else ""
                print(nome, i, f"bacino {ossa['pelvis']['position'][1]:.2f} cima {in_cima(ossa):.3f} m ", gambe, extra)
        return
    modello = json.loads(FILE.read_text(encoding="utf-8"))
    nuove = [animazione(modello, *una) for una in ANIMAZIONI]
    nomi = {a["name"] for a in nuove}
    altre = [a for a in modello["animations"] if a["name"] not in nomi]
    dopo = next(i for i, a in enumerate(altre) if a["name"] == "run") + 1
    modello["animations"] = [*altre[:dopo], *nuove, *altre[dopo:]]
    with FILE.open("w", encoding="utf-8", newline="") as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent="\t", sort_keys=True, ensure_ascii=False))


if __name__ == "__main__":
    main()
