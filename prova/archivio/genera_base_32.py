"""ARCHIVIO (STILE-VOXEL 0.5, personaggi a 1/32 m): non più in uso, i file prodotti stanno in gioco/asset/voxel/archivio/.

Generatore del modello base a blocchi e dei moduli (stile 0.5, docs/STILE-VOXEL.md §9-§10). Strumento
dell'artista.

    python prova/genera_base.py gioco/asset/voxel

Il base è un manichino a blocchi, come nel riferimento docs/fonti/stile/base-modulare-riferimento-chatgpt.webp:
testa grande quasi cubica e liscia, busto a blocco che scende dritto nel bacino, gambe che partono sotto il
busto, braccia e gambe a blocchi, piani grandi e smussi minimi. Ogni parte è un osso dello scheletro comune,
con l'origine sul pivot (il centro dell'articolazione). Le giunture hanno una sfera centrata sul pivot, che
nella posa neutra resta dentro i blocchi; oltre il pivot un osso porta solo la sua sfera, niente spigoli.

I moduli (mod_*.voxt) si montano sui punti di aggancio (socket) della testa, §10: il pivot di un modulo è il
centro in x, la base in y e il dietro in z (per le orecchie: il lato interno, la base e il centro in z).
Dopo la scrittura stampa la lista di controllo dei piani ampi (§9.5).
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from genera_goblin import Parte, h  # noqa: E402  (tavolozza comune)

VICINI = ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))


def pulisci(pieni, giri=2):
    """Toglie i voxel con un solo vicino (sporgenze) e riempie i vuoti con 5 o 6 vicini (buche)."""
    for _ in range(giri):
        via = {v for v in pieni if sum((v[0] + a, v[1] + b, v[2] + c) in pieni for a, b, c in VICINI) <= 1}
        pieni -= via
        candidati = {(v[0] + a, v[1] + b, v[2] + c) for v in pieni for a, b, c in VICINI} - pieni
        pieni |= {v for v in candidati
                  if sum((v[0] + a, v[1] + b, v[2] + c) in pieni for a, b, c in VICINI) >= 5}
    return pieni


def blocco(x, z, y, c=0, alto=0, basso=0, assi="xz"):
    """Un blocco a piani ampi fra gli strati (chiusi) x, y, z. 'c' smussa a 45° gli spigoli verticali;
    'alto' e 'basso' smussano a 45° gli spigoli in cima e in fondo, sui lati di 'assi'."""
    (x0, x1), (z0, z1), (y0, y1) = x, z, y

    def f(v):
        vx, vy, vz = v
        if not (x0 <= vx <= x1 and z0 <= vz <= z1 and y0 <= vy <= y1):
            return False
        ex, ez = min(vx - x0, x1 - vx), min(vz - z0, z1 - vz)
        r = max(alto - (y1 - vy), basso - (vy - y0), 0)
        rx, rz = (r if "x" in assi else 0), (r if "z" in assi else 0)
        return ex >= rx and ez >= rz and ex + ez >= c + min(rx, rz)
    return f


def giunto(r, c=(0, 0, 0)):
    """La sfera dell'articolazione, centrata su un punto della griglia."""
    return lambda v: sum((v[i] + 0.5 - c[i]) ** 2 for i in range(3)) <= r * r


def costruisci(nome, commento, seme, forme, colori=(), simmetrica=True, variazione=True, pulizia=True,
               limite=20):
    """forme: predicati sui voxel (x, y, z) interi, attorno al pivot; colori: (predicato, simbolo).

    Il tono è uno, 'i', con una variazione lieve ('j', quasi uguale) a chiazze di 4 voxel."""
    pieni = {(x, y, z) for x in range(-limite, limite) for y in range(-limite, limite)
             for z in range(-limite, limite) if any(f((x, y, z)) for f in forme)}
    if pulizia:
        pieni = pulisci(pieni)
    if simmetrica:  # simmetria destra-sinistra attorno a x = 0
        pieni = {v for v in pieni if (-1 - v[0], v[1], v[2]) in pieni}
    xs, ys, zs = zip(*pieni)
    mn = (min(xs), min(ys), min(zs))
    dim = (max(xs) - mn[0] + 1, max(ys) - mn[1] + 1, max(zs) - mn[2] + 1)
    parte = Parte(nome, dim, (-mn[0], -mn[1], -mn[2]), seme, commento)
    for v in pieni:
        sim = next((s for f, s in colori if f(v)), None)
        if sim is None:
            ax = v[0] if v[0] >= 0 else -1 - v[0]  # la variazione è simmetrica anche lei
            sim = "j" if variazione and h(seme, ax // 4, v[1] // 4, v[2] // 4) < 0.3 else "i"
        parte.s(v[0] - mn[0], v[1] - mn[1], v[2] - mn[2], sim)
    return parte


def disegno(righe, colori):
    """Un modulo piccolo disegnato a strati: righe[z][y dall'alto] = stringa in x; '.' è vuoto."""
    voxel = {}
    for z, strato in enumerate(righe):
        alto = len(strato) - 1
        for r, riga in enumerate(strato):
            for x, s in enumerate(riga):
                if s != ".":
                    voxel[(x, alto - r, z)] = colori.get(s, s)
    return voxel


def modulo(nome, commento, voxel, pivot, seme=200):
    """Un modulo da un dizionario (x, y, z) -> simbolo, col pivot nelle sue coordinate."""
    xs, ys, zs = zip(*voxel)
    mn = (min(xs), min(ys), min(zs))
    dim = (max(xs) - mn[0] + 1, max(ys) - mn[1] + 1, max(zs) - mn[2] + 1)
    parte = Parte(nome, dim, (pivot[0] - mn[0], pivot[1] - mn[1], pivot[2] - mn[2]), seme, commento)
    for (x, y, z), s in voxel.items():
        parte.s(x - mn[0], y - mn[1], z - mn[2], s)
    return parte


# ------------------------------------------------------------------ le ossa del base
#
# Misure in voxel a 1/32 m. Mondo: suolo 0, caviglia 3, ginocchio 10, anca 19, vita 24, spalla 35,
# collo 38, cima della testa 52. Le coordinate qui sotto sono rispetto al pivot di ogni osso.

def pelvis():
    return costruisci("base_pelvis", "Modello base: bacino (pelvis), radice dello scheletro: un blocco 14 × 5 × 8, "
                      "largo e profondo quanto il busto, senza sporgenze; pivot al centro fra le anche, alla loro "
                      "altezza (anche a x = ±4).", 101, [
        blocco((-7, 6), (-4, 3), (0, 4), c=1),
    ])


def torso():
    return costruisci("base_torso", "Modello base: busto (torso), un blocco 14 × 14 × 8 che scende dritto nel bacino; "
                      "il petto sporge di 1 sopra la linea del ventre. Pivot alla vita; spalle a (±10, 11, 0), "
                      "collo a (0, 14, 0).", 103, [
        blocco((-7, 6), (-4, 3), (0, 5), c=1),           # ventre
        blocco((-7, 6), (-4, 4), (6, 13), c=1),          # petto
        giunto(3.5), giunto(3, (0, 14, 0)),
    ])


def head():
    return costruisci("base_head", "Modello base: testa neutra (head), un blocco 14 × 14 × 14 liscio con gli spigoli "
                      "smussati di 1, senza tratti: occhi, naso, bocca e orecchie sono moduli (socket in "
                      "STILE-VOXEL §10.1). Pivot alla base del collo.", 107, [
        blocco((-7, 6), (-7, 6), (0, 13), c=1, alto=1),
        giunto(3),
    ])


def upper_arm():
    return costruisci("base_upper_arm", "Modello base: braccio (upper_arm), blocco 6 × 9 × 6; la spalla sta 3 strati "
                      "sopra il pivot, con lo spigolo in cima smussato di 1. Pivot al centro della spalla; gomito a "
                      "(0, -6, 0).", 109, [
        blocco((-3, 2), (-3, 2), (-6, 2), c=1, alto=1),
        giunto(3),
    ])


def forearm():
    return costruisci("base_forearm", "Modello base: avambraccio (forearm), blocco 6 × 5 × 5; pivot al centro del "
                      "gomito, polso a (0, -5, 0).", 113, [
        blocco((-3, 2), (-3, 1), (-5, -1), c=1),
        giunto(2.5),
    ])


def hand():
    return costruisci("base_hand", "Modello base: mano (hand), blocco 6 × 4 × 4 col fondo smussato di 1; pivot al "
                      "centro del polso, punta delle dita a -4.", 127, [
        blocco((-3, 2), (-2, 1), (-4, -1), c=1, basso=1),
        giunto(2),
    ])


def thigh():
    return costruisci("base_thigh", "Modello base: coscia (thigh), blocco 6 × 9 × 6 che parte sotto il bacino; pivot "
                      "al centro dell'anca, ginocchio a (0, -9, 0).", 131, [
        blocco((-3, 2), (-3, 2), (-9, -1), c=1),
        giunto(3),
    ])


def shin():
    return costruisci("base_shin", "Modello base: gamba (shin), blocco 6 × 7 × 5, arretrata di 1 sul davanti rispetto "
                      "alla coscia (si legge il ginocchio); pivot al centro del ginocchio, caviglia a (0, -7, 0).",
                      137, [
        blocco((-3, 2), (-3, 1), (-7, -1), c=1),
        giunto(2.5),
    ])


def foot():
    return costruisci("base_foot", "Modello base: piede (foot), pianta 6 × 2 × 9 e collo del piede 6 × 1 × 6; pivot "
                      "al centro della caviglia, 3 voxel sopra la suola.", 139, [
        blocco((-3, 2), (-3, 5), (-3, -2), c=1),
        blocco((-3, 2), (-3, 2), (-1, -1), c=1),
        giunto(2),
    ])


# ------------------------------------------------------------------ i moduli

def testa_muso():
    return costruisci("mod_testa_muso", "Modulo, forma di testa: cranio 14 × 11 × 13 e muso 10 × 5 × 14 che sporge "
                      "di 3 sul davanti (goblin, bestie); sostituisce head. Pivot alla base del collo; socket in "
                      "STILE-VOXEL §10.1.", 151, [
        blocco((-7, 6), (-7, 5), (3, 13), c=1, alto=1),  # cranio
        blocco((-5, 4), (-5, 8), (0, 4), c=1),           # muso
        giunto(3),
    ])


OCCHI = {
    "chiaro": ("e k", [["ee", "ke"]], "occhio chiaro con la pupilla in basso verso il naso"),
    "luminoso": ("E F", [["FE", "EE"]], "occhio giallo emissivo, col riflesso verso il naso"),
    "verde": ("G k", [["GG", "kG"]], "occhio verde con la pupilla"),
}


def moduli():
    out = [testa_muso()]
    for nome, (_, righe, desc) in OCCHI.items():
        out.append(modulo(f"mod_occhio_{nome}", f"Modulo, socket occhio: {desc}, 2 × 2 a filo della faccia; "
                          "scritto per l'occhio sinistro, il destro è a specchio. Pivot: centro in x, base, dietro.",
                          disegno(righe, {}), (1, 0, 0)))
    out.append(modulo("mod_naso_piccolo", "Modulo, socket naso: naso piccolo 2 × 2 che sporge di 1. Pivot: centro in "
                      "x, base, dietro.", disegno([["ii", "ii"]], {}), (1, 0, 0)))
    out.append(modulo("mod_naso_uncino", "Modulo, socket naso: naso lungo a uncino 2 × 4 che sporge di 3 e piega in "
                      "giù (goblin). Pivot: centro in x, base, dietro.",
                      disegno([["ii", "ii", "ii", ".."], ["..", "ii", "ii", "ii"], ["..", "..", "ii", "ii"]], {}),
                      (1, 0, 0)))
    out.append(modulo("mod_bocca_linea", "Modulo, socket bocca: bocca chiusa, una riga scura di 4 a filo. Pivot: "
                      "centro in x, base, dietro.", disegno([["kkkk"]], {}), (2, 0, 0)))
    out.append(modulo("mod_bocca_aperta", "Modulo, socket bocca: bocca aperta 6 × 2 col labbro inferiore che sporge "
                      "di 1. Pivot: centro in x, base, dietro.",
                      disegno([["ikkkki", "iikkii"], ["......", ".iiii."]], {}), (3, 0, 0)))
    out.append(modulo("mod_bocca_zanne", "Modulo, socket bocca: bocca larga 6 con la mascella che sporge di 1 e due "
                      "zanne 1 × 2 che salgono ai lati (goblin, orchi). Pivot: centro in x, base, dietro.",
                      disegno([["......", "......", "ikkkki"], ["w....w", "w....w", "iiiiii"]], {}), (3, 0, 0)))
    out.append(modulo("mod_orecchio_umano", "Modulo, socket orecchio: orecchio 1 × 4 × 2 con la cavità; scritto per il "
                      "sinistro, il destro è a specchio. Pivot: lato interno, base, centro in z.",
                      {(0, y, z): ("g" if (y in (1, 2) and z == 1) else "i") for y in range(4) for z in range(2)},
                      (0, 0, 1)))
    punta = {}
    for i in range(10):  # orecchio a punta: in fuori, in su di ~1 ogni 2 e indietro di ~1 ogni 2
        yc, mezza, dietro = 2.0 + i * 0.5, max(0.5, 2.6 - i * 0.28), round(i * 0.45)
        y0, y1 = round(yc - mezza), round(yc + mezza)
        for y in range(y0, y1 + 1):
            for z in (0, 1):
                interno = z == 1 and y0 < y < y1 and 1 <= i <= 6
                punta[(i, y, z - dietro)] = "o" if interno else "i"
    out.append(modulo("mod_orecchio_punta", "Modulo, socket orecchio: orecchio lungo a punta (goblin), 10 in fuori, "
                      "che sale e va indietro, interno rosato sul davanti; scritto per il sinistro, il destro è a "
                      "specchio. Pivot: lato interno, base, centro in z.", punta, (0, 0, 1)))
    return out


if __name__ == "__main__":
    for parte in (pelvis(), torso(), head(), upper_arm(), forearm(), hand(), thigh(), shin(), foot()):
        parte.scrivi(sys.argv[1])
    for parte in moduli():
        parte.scrivi(sys.argv[1])
    import anteprima_voxt  # la lista di controllo dei piani ampi (STILE-VOXEL §9.5)
    anteprima_voxt.controlla_piani(sorted(Path(sys.argv[1]).glob("base_*.voxt")))
