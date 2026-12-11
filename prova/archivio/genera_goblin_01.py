"""ARCHIVIO (STILE-VOXEL 0.5, personaggi a 1/32 m): non più in uso, i file prodotti stanno in gioco/asset/voxel/archivio/.

Generatore dei .voxt del Goblin (stile 0.1, docs/STILE-VOXEL.md). Strumento dell'artista, non del gioco.

    python prova/genera_goblin.py gioco/asset/voxel
"""
import sys
from pathlib import Path

# ------------------------------------------------------------------ tavolozza comune (STILE-VOXEL §4)
PAL = {
    # pelle: 4 toni, dal più scuro (pieghe) al più chiaro (luce)
    "p": ("#3d5426", "pelle, pieghe"), "q": ("#55722f", "pelle scura"),
    "r": ("#6a8a38", "pelle"), "s": ("#83a347", "pelle chiara"),
    "o": ("#9c6b57", "orecchio interno"), "O": ("#7b4c43", "orecchio interno in ombra"),
    # cuoio
    "c": ("#3a271d", "cuoio scuro"), "d": ("#55382a", "cuoio"),
    "f": ("#714c30", "cuoio chiaro"), "h": ("#8c6538", "cuoio consumato"),
    # stoffa grezza (tunica)
    "t": ("#4a3a2b", "stoffa scura"), "u": ("#62503a", "stoffa"), "v": ("#7b6747", "stoffa chiara"),
    # sciarpa rossa
    "R": ("#5f1c1a", "sciarpa in ombra"), "S": ("#822822", "sciarpa"), "T": ("#a0352b", "sciarpa chiara"),
    # metallo
    "m": ("#3f4044", "ferro scuro"), "n": ("#66666a", "ferro"), "M": ("#8f8d88", "ferro chiaro"),
    "N": ("#c8c3b6", "filo della lama"), "z": ("#7a4826", "ruggine"),
    # ottone
    "y": ("#8a6a24", "ottone scuro"), "Y": ("#c79a34", "ottone"),
    # osso e bende
    "w": ("#ddd2b4", "zanne e osso"), "W": ("#b0a385", "osso in ombra"),
    "b": ("#b7aa88", "bende"), "B": ("#8e8266", "bende in ombra"),
    # legno
    "l": ("#4e3520", "legno scuro"), "L": ("#6d4a2b", "legno"),
    # accenti
    "E": ("#ffbf2e", "occhi (emissivo)"), "F": ("#fff1a6", "riflesso degli occhi (emissivo)"),
    "k": ("#1d1511", "bocca e cavità"), "x": ("#a8483c", "pittura di guerra e cicatrice"),
    # argilla del modello base (neutro, senza materiali)
    "g": ("#8a7a6d", "argilla nelle cavità"), "i": ("#b6a592", "argilla"),
    "j": ("#b1a08d", "argilla, variazione lieve"),
    "e": ("#d8d2c6", "bianco degli occhi"), "G": ("#7cc243", "occhi verdi"),
}
MAT = {
    "pelle": "qrs", "piega": "pq", "orecchio": "Oo", "cuoio": "cdfh", "stoffa": "tuv", "sciarpa": "RST",
    "ferro": "mnM", "lama": "nM", "ottone": "yY", "osso": "Ww", "bende": "Bb", "legno": "lL", 
}


def h(*a):
    v = 2166136261
    for c in a:
        v = ((v ^ (c & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
        v ^= v >> 13
    return (v & 0xFFFF) / 0xFFFF


class Parte:
    def __init__(self, nome, dim, pivot, seme, commento):
        self.nome, self.dim, self.pivot, self.seme, self.commento = nome, dim, pivot, seme, commento
        self.v = {}  # (x,y,z) -> ("m", materiale, spinta) | ("s", simbolo)

    def ok(self, x, y, z):
        X, Y, Z = self.dim
        return 0 <= x < X and 0 <= y < Y and 0 <= z < Z

    def m(self, x, y, z, mat, spinta=0.0):
        if self.ok(x, y, z):
            self.v[(x, y, z)] = ("m", mat, spinta)

    def s(self, x, y, z, sim):
        if self.ok(x, y, z):
            self.v[(x, y, z)] = ("s", sim)

    def box(self, x0, x1, y0, y1, z0, z1, mat, spinta=0.0, smussa=False):
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                for z in range(z0, z1 + 1):
                    if smussa:
                        bx = x in (x0, x1); by = y in (y0, y1); bz = z in (z0, z1)
                        if bx + by + bz >= 2:
                            continue
                    self.m(x, y, z, mat, spinta)

    def via(self, x, y, z):
        self.v.pop((x, y, z), None)

    def tono(self, x, y, z, mat, spinta):
        toni = MAT[mat]
        n = len(toni)
        Y = self.dim[1]
        macchia = h(self.seme, x // 2, y // 2, z // 2)  # chiazze di 2 voxel
        grana = h(self.seme + 7, x, y, z)
        val = 0.6 * macchia + 0.4 * grana + 0.18 * (y / max(1, Y - 1) - 0.5) + spinta
        i = int(val * n)
        return toni[max(0, min(n - 1, i))]

    def scrivi(self, cartella):
        X, Y, Z = self.dim
        sim = {}
        for (x, y, z), d in self.v.items():
            sim[(x, y, z)] = d[1] if d[0] == "s" else self.tono(x, y, z, d[1], d[2])
        usati = [k for k in PAL if k in set(sim.values())]
        out = ["sanzen-voxt 1",
               "// Formato v1 nell'ipotesi minima (la sintassi la fissa T-060; docs/ARCHITETTURA.md 7.4):",
               "// x verso destra guardando il modello di fronte, y in alto, z verso il davanti (il modello guarda +z);",
               "// in ogni strato le righe vanno da z = 0 (dietro) a z = max (davanti); '.' è il vuoto.",
               "// Stile (docs/STILE-VOXEL.md): personaggi e oggetti tenuti in mano a 1 voxel = 1/32 m (decisione",
               "// dell'utente, da recepire in ARCHITETTURA 7.4); tavolozza comune; '(emissivo)' nel nome = emissivo.",
               f"// {self.commento}",
               f"nome {self.nome}", f"dimensioni {X} {Y} {Z}", "pivot %d %d %d" % self.pivot, "tavolozza"]
        out += [f"{k} {PAL[k][0]} {PAL[k][1]}" for k in usati]
        for y in range(Y):
            out.append(f"strato {y}")
            for z in range(Z):
                out.append("".join(sim.get((x, y, z), ".") for x in range(X)))
        (Path(cartella) / f"{self.nome}.voxt").write_text("\n".join(out) + "\n", encoding="utf-8", newline="\n")
        print(self.nome, self.dim, len(self.v))


# ------------------------------------------------------------------ gamba
def gamba():
    g = Parte("goblin_gamba", (6, 12, 8), (3, 12, 4), 11,
              "Goblin e Goblin Veterano: gamba con stivale (montata due volte); pivot all'anca.")
    # stivale: suola, piede con punta in avanti, risvolto
    g.box(0, 5, 0, 0, 0, 7, "cuoio", -0.35)
    g.box(0, 5, 1, 2, 0, 7, "cuoio", 0.0)
    for x in (0, 5):
        g.via(x, 2, 7)
    g.box(0, 5, 3, 4, 1, 6, "cuoio", 0.25)
    for x, z in ((0, 1), (5, 1), (0, 6), (5, 6)):
        g.via(x, 4, z)
    # stinco con bende, ginocchio, coscia
    g.box(1, 4, 5, 6, 2, 5, "pelle")
    g.box(1, 4, 7, 7, 2, 5, "bende")
    for x in (1, 4):
        g.m(x, 7, 5, "bende", -0.3)
    g.box(1, 4, 8, 11, 2, 5, "pelle", 0.05)
    g.box(1, 4, 9, 9, 2, 5, "cuoio", -0.1)  # laccio
    g.s(2, 9, 5, "h")
    return g


# ------------------------------------------------------------------ braccio
def braccio():
    b = Parte("goblin_braccio", (6, 15, 6), (3, 13, 3), 23,
              "Goblin e Goblin Veterano: braccio con spallina, bracciale e mano grande (montato due volte); pivot alla spalla.")
    b.box(0, 5, 12, 13, 0, 5, "cuoio", 0.2, smussa=True)    # spallina
    b.box(1, 4, 14, 14, 1, 4, "cuoio", 0.3)
    b.box(1, 4, 11, 11, 1, 4, "cuoio", -0.3)
    b.box(1, 4, 7, 11, 1, 4, "pelle", 0.05)                 # braccio
    b.box(1, 4, 9, 9, 1, 4, "bende")                        # benda
    b.box(1, 4, 4, 6, 1, 4, "pelle")                        # avambraccio
    b.box(0, 5, 4, 5, 1, 4, "cuoio", 0.0)                   # bracciale
    b.s(0, 5, 2, "h"); b.s(5, 5, 3, "h")
    b.box(0, 5, 0, 3, 0, 5, "pelle", 0.0, smussa=True)      # mano a pugno
    for x in (1, 2, 3, 4):                                  # nocche
        b.m(x, 2, 5, "pelle", 0.3 if x % 2 else 0.1)
        b.m(x, 1, 5, "pelle", -0.25)
    b.s(2, 3, 5, "p"); b.s(3, 3, 5, "p")
    return b


# ------------------------------------------------------------------ testa
def testa(veterano=False):
    nome = "goblin_veteran_testa" if veterano else "goblin_testa"
    com = ("Goblin Veterano: testa con elmo di ferro cornuto, cicatrice sull'occhio destro, pittura di guerra, orecchio sinistro "
           "intaccato; pivot alla base del collo." if veterano else
           "Goblin: testa grande, orecchie lunghe a punta, occhi gialli emissivi, zanne dal labbro inferiore; pivot alla base del collo.")
    t = Parte(nome, (30, 18 if veterano else 13, 14), (15, 0, 6), 37 if veterano else 31, com)
    cx0, cx1 = 9, 20
    # cranio smussato
    t.box(cx0, cx1, 1, 12, 1, 11, "pelle", 0.0, smussa=True)
    t.box(cx0 + 1, cx1 - 1, 12, 12, 2, 10, "pelle", 0.1)
    # mascella e mento (prognatismo)
    t.box(cx0 + 1, cx1 - 1, 0, 2, 3, 12, "pelle", -0.05, smussa=True)
    # collo
    t.box(12, 17, 0, 0, 3, 8, "piega", 0.0)
    # arcata sopracciliare
    t.box(cx0 + 1, cx1 - 1, 8, 8, 12, 12, "pelle", -0.25)
    for x in (cx0 + 1, cx1 - 1):
        t.m(x, 9, 12, "pelle", -0.1)
    # orbite e occhi
    for ex in (11, 17):
        t.box(ex - 1, ex + 2, 5, 7, 11, 11, "piega", -0.2)
        t.s(ex, 6, 11, "E"); t.s(ex + 1, 6, 11, "E"); t.s(ex, 7, 11, "E"); t.s(ex + 1, 7, 11, "E")
        t.s(ex + (1 if ex < 15 else 0), 7, 11, "F")
    # naso a uncino
    t.box(14, 15, 5, 7, 12, 12, "pelle", 0.15)
    t.box(14, 15, 5, 5, 13, 13, "pelle", 0.0)
    t.s(14, 4, 12, "p"); t.s(15, 4, 12, "p")
    # bocca e zanne
    for x in range(12, 18):
        t.s(x, 3, 12, "k" if 13 <= x <= 16 else "p")
    t.box(cx0 + 1, cx1 - 1, 1, 2, 13, 13, "pelle", -0.1, smussa=False)
    for x in (cx0 + 1, cx1 - 1):
        t.via(x, 1, 13); t.via(x, 2, 13)
    for zx in (11, 18):
        t.s(zx, 3, 13, "w"); t.s(zx, 4, 13, "w"); t.s(zx, 2, 13, "W")
    # guance
    for x in (10, 11, 18, 19):
        t.m(x, 4, 12, "pelle", 0.2)
    # orecchie: lunghe, verso l'esterno e un po' in alto, interno rosato sul davanti
    for lato in (-1, 1):
        for i in range(10):
            x = (cx0 - 1 - i) if lato < 0 else (cx1 + 1 + i)
            yc = 7.0 + i * 0.45
            mezza = max(0.5, 3.0 - i * 0.3)
            y0, y1 = round(yc - mezza), round(yc + mezza)
            if veterano and lato > 0 and i in (5, 6):
                y1 -= 2  # intaccatura
            for y in range(y0, y1 + 1):
                indietro = round(i * 0.45)  # l'orecchio va anche all'indietro
                for z in (5, 6, 7):
                    if z == 5 and i > 6:
                        continue
                    t.m(x, y, z - indietro, "pelle", 0.05 - 0.02 * i)
                if y0 < y < y1 and 1 <= i < 7 and abs(y - yc) < mezza - 0.6:
                    t.s(x, y, 7 - indietro, "o" if (y + i) % 3 else "O")
            t.m(x, y0, 7 - indietro, "pelle", -0.3)
        # attacco dell'orecchio sul cranio
        bx = cx0 - 1 if lato < 0 else cx1 + 1
        t.box(bx, bx, 6, 8, 5, 7, "pelle", -0.15)
    # verruche e macchie
    for (x, y, z) in ((12, 10, 11), (18, 9, 11), (20, 6, 9), (9, 8, 5)):
        if (x, y, z) in t.v:
            t.s(x, y, z, "q")
    if veterano:
        # elmo di ferro: calotta sopra l'arcata, borchie, corna d'osso
        for y in range(9, 15):
            r = 0 if y < 13 else (1 if y == 13 else 3)
            t.box(cx0 - 1 + r, cx1 + 1 - r, y, y, 0 + r, 12 - r, "ferro", 0.1)
            if y < 12:
                t.box(cx0 + r, cx1 - r, y, y, 1 + r, 11 - r, "ferro")  # pieno dentro
        t.box(cx0 - 1, cx1 + 1, 9, 9, 0, 12, "ferro", -0.25)  # bordo
        for x in range(cx0 - 1, cx1 + 2, 3):
            t.s(x, 10, 12, "M")
        t.box(14, 15, 9, 13, 13, 13, "ferro", 0.1)  # nasale
        for lato in (-1, 1):
            x0 = cx0 - 1 if lato < 0 else cx1 + 1
            for i, (ddx, ddy) in enumerate(((0, 0), (1, 0), (1, 1), (2, 1), (2, 2), (2, 3), (2, 4), (1, 5))):
                for z in (4, 5, 6) if i < 4 else (5, 6) if i < 6 else (5,):
                    t.s(x0 + lato * ddx, 12 + ddy, z, "w" if i > 2 else "W")
                    if i < 4:
                        t.s(x0 + lato * (ddx + 1), 12 + ddy, z, "W")
        # cicatrice sull'occhio destro (a sinistra di chi guarda): l'occhio è spento
        for (x, y) in ((10, 9), (11, 8), (11, 7), (12, 6), (12, 5), (13, 4)):
            t.s(x, y, 12 if y == 8 else 11, "x")
        t.s(11, 6, 11, "k"); t.s(12, 7, 11, "k")
        # pittura di guerra sulla guancia sinistra
        for x in (17, 18, 19):
            t.s(x, 4, 12, "x")
        t.s(19, 5, 11, "x")
    return t


# ------------------------------------------------------------------ corpo
def corpo(veterano=False):
    nome = "goblin_veteran_corpo" if veterano else "goblin_corpo"
    com = ("Goblin Veterano: busto con corazza di cuoio e piastre di ferro, sciarpa rossa, cintura con fibbia; pivot all'anca."
           if veterano else
           "Goblin: busto curvo con tunica di stoffa a orlo stracciato, sciarpa rossa sul petto, cintura con fibbia; pivot all'anca.")
    c = Parte(nome, (14, 17, 11), (7, 4, 4), 53 if veterano else 47, com)
    # coordinate locali: x 0..13 (scena -7..6), y 0..16 (scena 8..24), z 0..10 (scena -4..6)
    # tunica a gonna attorno alle cosce, orlo stracciato
    for y in range(0, 4):
        for x in range(0, 14):
            for z in range(1, 7):
                bordo = x in (0, 13) or z in (1, 6)
                if not bordo:
                    continue
                if y == 0 and h(5, x, z) < 0.45:
                    continue
                if y == 1 and h(6, x, z) < 0.15:
                    continue
                c.m(x, y, z, "stoffa", -0.15)
    # pancia e vita
    c.box(1, 12, 4, 9, 1, 6, "stoffa" if not veterano else "cuoio")
    # cintura e fibbia
    c.box(0, 13, 4, 5, 0, 7, "cuoio", -0.15)
    for z in (0, 7):
        for x in (0, 13):
            c.via(x, 4, z); c.via(x, 5, z)
    for x in range(5, 9):
        for y in range(3, 7):
            bordo = x in (5, 8) or y in (3, 6)
            c.s(x, y, 8, ("Y" if (x + y) % 3 else "y") if bordo else "c")
    # petto, curvo in avanti
    c.box(0, 13, 10, 14, 2, 8, "stoffa" if not veterano else "cuoio", 0.05, smussa=True)
    c.box(1, 12, 9, 10, 1, 7, "stoffa" if not veterano else "cuoio", -0.1)
    # strappi della tunica che lasciano vedere la pelle
    if not veterano:
        for (x, y, z) in ((1, 7, 6), (2, 7, 6), (2, 8, 6), (12, 11, 8), (11, 12, 8), (0, 12, 5), (13, 11, 4)):
            c.m(x, y, z, "pelle", 0.1)
        # bandoliera di cuoio in diagonale
        for i in range(10):
            x, y = 2 + i, 6 + i
            for z in (8, 9) if y >= 10 else (7,):
                if (x, y, z) in c.v or z == 7:
                    c.m(x, y, z, "cuoio", 0.1)
    else:
        # piastre di ferro sul petto, con ribattini
        for (x0, x1, y0, y1) in ((2, 5, 10, 13), (8, 11, 10, 13), (4, 9, 6, 8)):
            c.box(x0, x1, y0, y1, 9 if y0 >= 10 else 7, 9 if y0 >= 10 else 7, "ferro", 0.1)
            c.s(x0, y1, 9 if y0 >= 10 else 7, "M"); c.s(x1, y1, 9 if y0 >= 10 else 7, "M")
        # cinghie sulle spalle
        for y in range(9, 15):
            c.s(3, y, 1, "c"); c.s(10, y, 1, "c")
    # collo
    c.box(5, 8, 15, 16, 3, 6, "pelle", -0.2)
    # sciarpa: anello largo attorno al collo e alle spalle
    for y in range(13, 17):
        for x in range(0, 14):
            for z in range(1, 11):
                dx, dz = abs(x - 6.5), abs(z - 5.5)
                if y == 16 and (dx > 4.5 or dz > 3.5):
                    continue
                anello = (dx > 4.5 or dz > 3.5) if y < 16 else (dx > 2.5 or dz > 1.5)
                if not anello:
                    continue
                if y == 13 and z < 8:
                    continue
                c.m(x, y, z, "sciarpa", 0.1 if y >= 15 else -0.1)
    # punta della sciarpa sul petto
    for i, y in enumerate(range(12, 7, -1)):
        for x in range(2 + i, 12 - i):
            c.m(x, y, 9, "sciarpa", -0.05 * i)
    for x in range(1, 13):
        c.m(x, 12, 10, "sciarpa", 0.15)
    # coda della sciarpa dietro
    for y in range(8, 15):
        c.m(10, y, 0, "sciarpa", -0.2)
        if y > 10:
            c.m(11, y, 0, "sciarpa", -0.1)
    if veterano:
        for x in range(0, 14, 2):
            if (x, 15, 1) in c.v:
                c.s(x, 15, 1, "R")
    return c


# ------------------------------------------------------------------ armi
def lama():
    a = Parte("goblin_lama", (4, 9, 18), (2, 2, 3), 61,
              "Goblin: lama ricurva a mannaia, guardia d'ottone, impugnatura fasciata; pivot al centro della presa.")
    # impugnatura lungo z, pomo dietro
    a.box(1, 2, 1, 2, 0, 5, "cuoio", 0.0)
    a.box(1, 2, 1, 2, 0, 0, "ottone")
    for z in (1, 3, 5):
        a.m(1, 1, z, "cuoio", -0.4); a.m(2, 2, z, "cuoio", -0.4)
    # guardia
    a.box(0, 3, 0, 3, 6, 6, "ottone", 0.1)
    # lama: dorso in alto, filo in basso, si allarga e si incurva verso l'alto in punta
    for k in range(11):
        z = 7 + k
        basso = 0 if k < 8 else k - 7
        alto = 3 if k < 2 else (4 if k < 5 else (5 if k < 8 else 6 + (k - 8)))
        if k == 10:
            basso, alto = 4, 7
        for y in range(basso, min(alto, 8) + 1):
            filo = y == basso
            for x in (1, 2):
                if filo:
                    a.s(x, y, z, "N")
                elif h(9, x, y, z) < 0.12:
                    a.s(x, y, z, "z")
                else:
                    a.m(x, y, z, "lama", 0.1 if y == alto else 0.0)
    for (y, z) in ((0, 10), (0, 13)):  # tacche nel filo
        a.via(1, y, z); a.via(2, y, z)
    return a


def ascia():
    a = Parte("goblin_veteran_ascia", (4, 15, 22), (2, 6, 3), 67,
              "Goblin Veterano: ascia da guerra, manico di legno fasciato, testa di ferro con becco; pivot al centro della presa.")
    a.box(1, 2, 5, 6, 0, 17, "legno")
    for z in range(0, 6):
        a.m(1, 5 + (z % 2), z, "cuoio", -0.1)
    a.box(1, 2, 5, 6, 0, 0, "ferro", -0.2)
    # testa: lama in basso a mezzaluna, becco in alto
    for z in range(14, 21):
        k = z - 14
        giu = 0 if 1 <= k <= 5 else 2
        su = 10 + (1 if 2 <= k <= 4 else 0)
        for y in range(giu, su + 1):
            if 7 <= y <= 9 and k > 2:
                continue
            if y > 9 and k > 4:
                continue
            for x in (1, 2):
                if k == 6 or y == giu:
                    a.s(x, y, z, "N")
                elif h(4, x, y, z) < 0.1:
                    a.s(x, y, z, "z")
                else:
                    a.m(x, y, z, "ferro", 0.1)
    a.box(0, 3, 4, 7, 14, 15, "ferro", -0.15)  # occhio dell'ascia
    for z in (14, 15):
        a.s(0, 7, z, "M"); a.s(3, 7, z, "M")
    a.box(1, 2, 11, 14, 15, 16, "ferro", 0.2)  # becco verso l'alto
    a.s(1, 14, 16, "N"); a.s(2, 14, 16, "N")
    return a


def spallaccio():
    s = Parte("goblin_veteran_spallaccio", (8, 6, 8), (4, 0, 4), 71,
              "Goblin Veterano: spallaccio di ferro a tre lame con ribattini (spalla sinistra); pivot sotto il centro.")
    for y in range(6):
        r = 0 if y < 3 else y - 2
        for x in range(r, 8 - r):
            for z in range(r, 8 - r):
                guscio = x in (r, 7 - r) or z in (r, 7 - r) or y == 5 or (y >= 3 and (x in (r, 7 - r) or z in (r, 7 - r)))
                if y >= 3:
                    guscio = True
                if guscio:
                    s.m(x, y, z, "ferro", -0.15 if y in (0, 2) else 0.05)
    for (x, y, z) in ((0, 1, 2), (0, 1, 5), (2, 1, 7), (5, 1, 7), (2, 1, 0), (5, 1, 0), (7, 1, 2), (7, 1, 5)):
        s.s(x, y, z, "M")
    s.s(3, 5, 3, "M"); s.s(4, 5, 4, "z"); s.s(1, 2, 6, "z")
    return s


if __name__ == "__main__":
    cart = sys.argv[1]
    for p in (gamba(), braccio(), testa(), corpo(), lama(),
              testa(True), corpo(True), ascia(), spallaccio()):
        p.scrivi(cart)
