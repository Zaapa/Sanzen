"""Genera l'animazione `run` del corpo comune (SNZ-111) dentro gioco/asset/modelli/base_animazioni.bbmodel.

    python prova/genera_corsa.py            riscrive `run`, e lascia il resto del file com'è
    python prova/genera_corsa.py --misure   stampa la posa a ogni campione, senza scrivere

Le gambe si ricavano dal punto che tocca terra: la punta del piede scorre all'indietro sempre alla stessa velocità,
così in gioco il piede non scivola (ARCHITETTURA §7.4). Fra un appoggio e l'altro nessun piede tocca: è ciò che la
distingue da una camminata veloce. Dura 0,8 s come le camminate, così i passi si corrispondono; il ritmo vero lo dà il
gioco, dalla velocità. Solo libreria standard. Chi la ritocca in Blockbench non usi più questo script: la sua versione vince.
"""

from __future__ import annotations

import argparse
import json
import math
import uuid
from pathlib import Path

FILE = Path(__file__).resolve().parent.parent / "gioco" / "asset" / "modelli" / "base_animazioni.bbmodel"
SPAZIO = uuid.UUID("6f1d3a52-5b0e-5c0b-9a57-0c5a11100111")

# Lo scheletro di base.bbmodel, in unità (1/16 m): anca, ginocchio, caviglia; e la suola, rispetto alla caviglia.
ANCA = 17.0
COSCIA = 7.0
STINCO = 8.0
SUOLA = -2.0
PUNTA = -5.0  # il davanti è -z

FPS = 30
CAMPIONI = 24  # 0,8 s
META = CAMPIONI // 2

# L'appoggio del piede sinistro: dal campione PRIMO, per APPOGGIO campioni. Al centro è quello della camminata, così
# passando dall'una all'altra le gambe sono già dalla parte giusta.
PRIMO = 2
APPOGGIO = 5
FALCATA = 90.0  # unità in un ciclo: 4,2 m alla scala del gioco
PUNTA_AVANTI = -10.0

# Gradi. Il bacino e il busto si inclinano insieme; la testa torna a guardare avanti.
BACINO = -10.0
BUSTO = -13.0
TESTA = 20.0


def ruota(gradi: float, y: float, z: float) -> tuple[float, float]:
    s, c = math.sin(math.radians(gradi)), math.cos(math.radians(gradi))
    return y * c - z * s, y * s + z * c



def quota_bacino(i: float) -> float:
    """Più basso a metà di ogni appoggio, più alto a metà di ogni volo: due volte per ciclo."""
    centro = PRIMO + APPOGGIO / 2
    return -1.45 - 0.95 * math.cos(2 * math.pi * (i - centro) / META)


def gamba_a_terra(i: float) -> tuple[float, float, float]:
    """Coscia, ginocchio e caviglia, in gradi dal riposo, col piede `i` campioni dopo l'arrivo a terra."""
    t = i / APPOGGIO
    punta_z = PUNTA_AVANTI + FALCATA * i / CAMPIONI
    tallone = -62.0 * max(0.0, (t - 0.3) / 0.7) ** 1.5
    dy, dz = ruota(tallone, SUOLA, PUNTA)
    caviglia_y, caviglia_z = -dy, punta_z - dz
    giu = ANCA + quota_bacino(PRIMO + i) - caviglia_y
    lungo = math.hypot(giu, caviglia_z)
    if lungo > COSCIA + STINCO:
        raise ValueError(f"al campione {i} la gamba dovrebbe essere lunga {lungo:.2f} unità")
    verso = math.degrees(math.atan2(-caviglia_z, giu))
    coscia = verso + math.degrees(math.acos((COSCIA**2 + lungo**2 - STINCO**2) / (2 * COSCIA * lungo)))
    ginocchio = math.degrees(math.acos((COSCIA**2 + STINCO**2 - lungo**2) / (2 * COSCIA * STINCO))) - 180.0
    return coscia, ginocchio, tallone - coscia - ginocchio


def spline(punti: list[tuple[float, float]], i: float) -> float:
    """Cubica periodica che passa per i punti, senza andare oltre (Fritsch-Carlson sulle pendenze)."""
    n = len(punti)
    x = [p[0] for p in punti] + [punti[0][0] + CAMPIONI]
    y = [p[1] for p in punti] + [punti[0][1]]
    m = [(y[k + 1] - y[k]) / (x[k + 1] - x[k]) for k in range(n)]
    pend = [0.0 if m[k - 1] * m[k] <= 0 else 2 * m[k - 1] * m[k] / (m[k - 1] + m[k]) for k in range(n)]
    pend.append(pend[0])
    while i < x[0]:
        i += CAMPIONI
    while i >= x[0] + CAMPIONI:
        i -= CAMPIONI
    k = max(j for j in range(n) if x[j] <= i)
    h = x[k + 1] - x[k]
    t = (i - x[k]) / h
    return ((1 + 2 * t) * (1 - t) ** 2 * y[k] + t * (1 - t) ** 2 * h * pend[k]
            + t * t * (3 - 2 * t) * y[k + 1] + t * t * (t - 1) * h * pend[k + 1])


# Il volo: campioni dopo l'arrivo a terra, e per ognuno coscia, ginocchio e piede (questo rispetto al mondo). Il tallone sale verso il gluteo, il
# ginocchio passa davanti piegato, poi lo stinco si apre e il piede torna indietro già prima di toccare.
VOLO = [
    (7.5, -24.0, -66.0, -78.0), (10.0, 8.0, -88.0, -50.0), (12.0, 38.0, -88.0, -20.0), (14.5, 64.0, -86.0, -2.0), (17.5, 73.0, -72.0, 2.0), (20.5, 63.0, -46.0, 6.0),
]


def gamba(i: float) -> tuple[float, float, float]:
    """La gamba sinistra al campione `i` del ciclo, in gradi rispetto a un bacino dritto."""
    dopo = (i - PRIMO) % CAMPIONI
    if dopo <= APPOGGIO:
        return gamba_a_terra(dopo)
    terra = [(float(k), gamba_a_terra(k)) for k in range(APPOGGIO + 1)]
    coscia = spline([(k, v[0]) for k, v in terra] + [(v[0], v[1]) for v in VOLO], dopo)
    ginocchio = spline([(k, v[1]) for k, v in terra] + [(v[0], v[2]) for v in VOLO], dopo)
    piede = spline([(k, sum(v)) for k, v in terra] + [(v[0], v[3]) for v in VOLO], dopo)
    return coscia, ginocchio, piede - coscia - ginocchio


def posa(i: int) -> dict[str, dict[str, tuple[float, float, float]]]:
    ossa: dict[str, dict[str, tuple[float, float, float]]] = {}
    ossa["pelvis"] = {"rotation": (BACINO, 0, 0), "position": (0, quota_bacino(i), 0)}

    # Le braccia vanno con la gamba opposta: il gomito resta piegato, e si apre un po' quando va dietro.
    centro = PRIMO + APPOGGIO / 2
    onda = math.cos(2 * math.pi * (i - centro + 1.5) / CAMPIONI)  # 1 quando il piede sinistro arriva
    ossa["torso"] = {"rotation": (BUSTO, 6.0 * onda, 0)}
    ossa["head"] = {"rotation": (TESTA, -6.0 * onda, 0)}
    for lato, verso, fuori in (("l", -onda, -1), ("r", onda, 1)):
        ossa[f"upper_arm_{lato}"] = {"rotation": (10.0 + 48.0 * verso, 0, 7.0 * fuori)}
        ossa[f"forearm_{lato}"] = {"rotation": (78.0 + 9.0 * verso, 0, 0)}
        ossa[f"hand_{lato}"] = {"rotation": (0, 0, 0)}
    for lato, campione in (("l", i), ("r", i + META)):
        coscia, ginocchio, caviglia = gamba(campione)
        ossa[f"thigh_{lato}"] = {"rotation": (coscia - BACINO, 0, 0)}
        ossa[f"shin_{lato}"] = {"rotation": (ginocchio, 0, 0)}
        ossa[f"foot_{lato}"] = {"rotation": (caviglia, 0, 0)}
    return ossa


def numero(valore: float) -> str:
    return f"{round(valore, 2) + 0.0:g}"


def animazione(modello: dict) -> dict:
    esempio = next(a for a in modello["animations"] if a["name"] == "walk")
    pose = [posa(i) for i in range(CAMPIONI)] + [posa(0)]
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
                    "time": round(i / FPS, 4), "uuid": str(uuid.uuid5(SPAZIO, f"{nome}/{canale}/{i}")),
                })
        animatori[identita] = {"keyframes": chiavi, "name": nome, "type": "bone"}
    return {**esempio, "animators": animatori, "name": "run", "uuid": str(uuid.uuid5(SPAZIO, "run"))}


def main() -> None:
    leggi = argparse.ArgumentParser(description="Genera l'animazione run in base_animazioni.bbmodel.")
    leggi.add_argument("--misure", action="store_true", help="stampa la posa e non scrive")
    if leggi.parse_args().misure:
        for i in range(CAMPIONI):
            print(i, f"bacino {quota_bacino(i):.2f}", "coscia %.1f ginocchio %.1f caviglia %.1f" % gamba(i))
        return
    modello = json.loads(FILE.read_text(encoding="utf-8"))
    nuova = animazione(modello)
    altre = [a for a in modello["animations"] if a["name"] != "run"]
    dopo = next(i for i, a in enumerate(altre) if a["name"] == "walk") + 1
    modello["animations"] = [*altre[:dopo], nuova, *altre[dopo:]]
    with FILE.open("w", encoding="utf-8", newline="") as uscita:  # la forma di verifica_modelli
        uscita.write(json.dumps(modello, indent="\t", sort_keys=True, ensure_ascii=False))


if __name__ == "__main__":
    main()
