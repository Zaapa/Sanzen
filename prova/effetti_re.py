"""Gli effetti a cubetti del Re dei Lumi (SNZ-5): scintille, scie, polvere, fumo. Li scrive genera_re.py insieme al modello.

Ogni mossa ha il suo MultiMesh, `gioco/asset/effetti/re_<mossa>.tres`, con tutti i cubetti che nasceranno: da dove, quando, per quanto e verso dove. Li muove lo
shader `cubetti_mossa.tres`, che li mette dove devono stare all'istante `tempo`; `tempo` e il MultiMesh li dà l'AnimationPlayer `Lantern` della scena. Quindi
niente nasce e niente resta: cambiata la mossa, i suoi cubetti non ci sono più, e in pausa stanno fermi. I punti da cui partono (la lanterna, le candele, i
piedi, il mantello) si leggono dalle pose del modello: cambiata una mossa, gli effetti la seguono.

I valori di ogni cubetto, nel MultiMesh: la colonna X della matrice è la velocità (m/s), la Y l'accelerazione, la Z quanto resta indietro se il corpo
avanza (la Giravolta), l'origine dove nasce; il colore è lineare, con alfa 1 se fa luce da sé; i quattro valori liberi sono quando nasce, quanto vive, il lato
in metri e l'altezza da terra di dove nasce.
"""
import math
import os
import random
import re

import mosse_re
from creature import FPS, gira, matrice, mischia, piu

GIOCO = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gioco')
CARTELLA, SCENA = os.path.join(GIOCO, 'asset', 'effetti'), os.path.join(GIOCO, 'scenes', 'visual', 'goblin_king.tscn')
K = 0.75 / 16       # i metri di un'unità del modello, nella scena
FRENA = 3.0         # l'aria, come in cubetti_mossa.tres
AMBRA = (255, 184, 92), (255, 219, 140), (245, 140, 51)
ROSSO = (255, 41, 15), (255, 120, 64), (200, 20, 12)
AZZURRO = (64, 179, 255), (190, 232, 255), (36, 110, 245)
VERDE = (31, 204, 115), (150, 255, 190), (16, 150, 90)
POLVERE = (184, 168, 143), (160, 146, 126), (204, 190, 165)
PIETRA = (120, 122, 130), (92, 94, 104), (148, 148, 152)
FUMO = (104, 106, 116), (84, 86, 96), (128, 130, 138)
VENTO = (214, 226, 232), (186, 202, 212), (232, 240, 244)
CANDELE = (0, 66, -9), (-4, 63, -13), (4, 64, -13), (-4, 64, -5), (4, 63, -5)
LANTERNA = 9, 13.5, -36


def lineare(c):
    return tuple((v / 255 / 12.92) if v <= 10 else ((v / 255 + 0.055) / 1.055) ** 2.4 for v in c)


class Mossa:
    """Una traccia di `Lantern`: le pose del modello che le stanno sotto, e i cubetti. I tempi sono in secondi, i punti in metri."""

    def __init__(self, m, nome, pose, dura):
        self.m, self.nome, self.pose, self.dura, self.cubi = m, nome, pose, dura, []
        self.caso = random.Random('re ' + nome)

    def dove(self, osso, punto, t):
        i = max(0.0, min(len(self.pose) - 1.0, t * FPS))
        giu = min(len(self.pose) - 2, int(i))
        a, b = (mosse_re.sul(self.m, self.pose[k], osso, punto) for k in (giu, giu + 1))
        return tuple(v * K for v in mischia(a, b, i - giu))

    def lanterna(self, t):
        return self.dove('weapon', LANTERNA, t)

    def candela(self, t):
        return self.dove('crown', self.caso.choice(CANDELE), t)

    def fra(self, a, b):
        return self.caso.uniform(a, b)

    def cubo(self, nasce, vita, lato, posto, verso, toni, luce, cade=0.0, resta=False):
        x, y, z = posto
        # Chi nasce vicino alla fine vive meno: all'ultimo istante non c'è più nessuno.
        vita = vita if self.nome in ('idle', 'walk') else min(vita, self.dura - nasce - 0.01)
        if vita > 0.06:
            self.cubi.append((verso, (0, -cade, 0), (0, 0, 1 if resta else 0), (x, max(y, lato / 2), z), (*lineare(self.caso.choice(toni)), 1 if luce else 0),
                              (nasce, vita, lato, max(y, lato / 2))))

    def sbuffo(self, t, posto, quanti, forza, toni, luce=True, su=0.5, lato=(0.04, 0.075), vita=(0.35, 0.7), cade=0.0, entro=0.06, **altro):
        """Tanti insieme, in tutte le direzioni e un po' in su."""
        for _ in range(quanti):
            a, alto, f = self.fra(0, math.tau), self.fra(-0.5, 1), forza * self.fra(0.5, 1)
            self.cubo(t + self.fra(0, entro), self.fra(*vita), self.fra(*lato), piu(posto, [self.fra(-0.07, 0.07) for _ in range(3)]),
                      (f * math.cos(a), f * alto * 0.7 + su, f * math.sin(a)), toni, luce, cade, **altro)

    def anello(self, t, posto, quanti, veloce, toni, luce, lato, vita, su=(0.2, 0.8), cade=0.0, largo=0.15, **altro):
        """Attorno a un punto del pavimento, verso fuori."""
        for k in range(quanti):
            a, v = math.tau * (k + self.fra(-0.4, 0.4)) / quanti, self.fra(*veloce)
            self.cubo(t + self.fra(0, 0.04), self.fra(*vita), self.fra(*lato), (posto[0] + largo * math.cos(a), self.fra(0.02, 0.1), posto[2] + largo * math.sin(a)),
                      (v * math.cos(a), self.fra(*su), v * math.sin(a)), toni, luce, cade, **altro)

    def brace(self, da, a, al_secondo, toni, chi=('lanterna', 'candela', 'candela'), **altro):
        """Le lucciole: salgono piano dal lampione e dalle candele, del colore del momento."""
        quante = round((a - da) * al_secondo)
        for k in range(quante):
            t = da + (k + self.fra(0, 1)) * (a - da) / quante
            x, y, z = getattr(self, chi[k % len(chi)])(t)
            self.cubo(t, self.fra(0.7, 1.4), self.fra(0.035, 0.06), (x + self.fra(-0.1, 0.1), y + 0.08, z + self.fra(-0.1, 0.1)),
                      (self.fra(-0.45, 0.45), self.fra(0.9, 2.0), self.fra(-0.45, 0.45)), toni, True, **altro)

    def scia(self, da, a, passo, dove, toni, lato, vita, luce=True, **altro):
        """Un cubetto ogni `passo` metri di strada di un punto."""
        strada, prima, t = 0.0, dove(da), da
        while t < a:
            t += 1 / 600
            qui = dove(t)
            strada += math.dist(prima, qui)
            prima = qui
            if strada >= passo:
                strada -= passo
                self.cubo(t, self.fra(*vita), self.fra(*lato), piu(qui, [self.fra(-0.04, 0.04) for _ in range(3)]), (self.fra(-0.2, 0.2), self.fra(-0.1, 0.3), self.fra(-0.2, 0.2)), toni, luce, **altro)

    def appoggi(self, da, a):
        """Quando e dove un piede torna a terra."""
        for lato in 'lr':
            basso = [self.m.basso(p, lambda o: o == 'foot_' + lato) for p in self.pose]
            for i in range(max(1, round(da * FPS)), min(len(basso), round(a * FPS) + 1)):
                if basso[i] < 0.12 <= basso[i - 1]:
                    x, _, z = self.dove('foot_' + lato, self.m.perni['foot_' + lato], i / FPS)
                    yield i / FPS, (x, 0.04, z)

    def passi(self, da, a, quanti, forza, **altro):
        for t, posto in self.appoggi(da, a):
            self.anello(t, posto, quanti, (forza * 0.5, forza), POLVERE, False, (0.05, 0.1), (0.3, 0.5), **altro)

    def fumo(self, da, a, quanti, dove, vita):
        """Un filo che sale ondeggiando."""
        for k in range(quanti):
            t = da + (a - da) * k / quanti
            self.cubo(t, vita * self.fra(0.85, 1), self.fra(0.05, 0.09), dove(t), (0.35 * math.sin(k * 1.1), self.fra(1.3, 1.9), 0.35 * math.cos(k * 1.1)), FUMO, False)


# ---- le mosse -----------------------------------------------------------------------------------------------------------------

def colora(q, toni):
    """Il colore cambia: uno sbuffo dal lampione e dalla corona."""
    q.sbuffo(0.02, q.lanterna(0.02), 14, 3.2, toni, vita=(0.3, 0.6))
    for _ in range(8):
        q.sbuffo(0.02, q.candela(0.02), 1, 2.0, toni)


def torna(q, t):
    q.sbuffo(t, q.lanterna(t), 10, 2.2, AMBRA)
    q.brace(t, q.dura - 0.3, 9, AMBRA)


def fermo(q):
    q.brace(0, q.dura, 10, AMBRA)


def cammina(q):
    q.brace(0, q.dura, 10, AMBRA)
    q.passi(0, q.dura - 0.4, 6, 2.0)


def colpito(q):
    q.sbuffo(0.02, q.dove('torso', (0, 42, -7), 0.02), 20, 6.0, AMBRA, vita=(0.2, 0.42), cade=7.0, su=1.0)
    q.brace(0.0, 0.2, 40, AMBRA, ('candela',))


def giravolta(q):
    colora(q, ROSSO)
    q.brace(0.1, 0.9, 18, ROSSO)
    q.scia(0.86, 2.42, 0.17, q.lanterna, ROSSO, (0.11, 0.17), (0.22, 0.32), resta=True)
    # Dalla lanterna che corre si staccano scintille, dritte per dove andava.
    for k in range(56):
        t = 0.95 + 1.2 * k / 56
        a, b = q.lanterna(t - 0.01), q.lanterna(t + 0.01)
        v = [(y - x) / 0.02 * 0.28 for x, y in zip(a, b)]
        q.cubo(t, q.fra(0.3, 0.55), q.fra(0.045, 0.08), b, (v[0], q.fra(0.5, 2.5), v[2]), ROSSO, True, 6.0, True)
    # Il mantello muove l'aria: cubetti chiari dall'orlo, trascinati dal giro.
    orlo = min(v[1] for _, _, otto in q.m.vertici({}, lambda o: o == 'cloak') for v in otto)
    for k in range(64):
        t, x = 0.98 + 1.25 * k / 64, q.fra(-9, 9)
        a, b = (q.dove('cloak', (x, orlo, q.m.perni['cloak'][2]), s) for s in (t - 0.01, t + 0.01))
        v = [(y - w) / 0.02 * 0.45 for w, y in zip(a, b)]
        q.cubo(t, q.fra(0.25, 0.42), q.fra(0.04, 0.075), (b[0], b[1] + q.fra(0, 0.5), b[2]), (v[0], q.fra(0, 0.5), v[2]), VENTO, False, 0.0, True)
    q.passi(0.9, 2.9, 9, 4.0, resta=True)
    for k in range(44):
        t, lato = 0.95 + 1.35 * k / 44, 'lr'[k % 2]
        x, _, z = q.dove('foot_' + lato, q.m.perni['foot_' + lato], t)
        a = q.fra(0, math.tau)
        q.cubo(t, q.fra(0.3, 0.5), q.fra(0.05, 0.1), (x, 0.05, z), (2.6 * math.cos(a), q.fra(0.3, 1.2), 2.6 * math.sin(a)), POLVERE, False, 1.5, True)
    torna(q, 2.6)


def salto(q):
    stacco, piomba, batte = mosse_re.STACCO / FPS, mosse_re.PIOMBA / FPS, mosse_re.IMPATTO / FPS
    pianta, colmo = mosse_re.PIANTA / FPS, mosse_re.COLMO / FPS
    colora(q, AZZURRO)
    q.brace(0.1, pianta, 18, AZZURRO)

    def puntale(t):
        return q.dove('weapon', mosse_re.PUNTALE, t)
    q.anello(pianta, puntale(pianta), 10, (1.5, 3.5), POLVERE, False, (0.05, 0.1), (0.3, 0.5))
    q.sbuffo(pianta, puntale(pianta), 10, 3.5, AZZURRO, su=1.5, cade=7.0)
    # Lo stacco.
    q.anello(stacco, q.dove('pelvis', q.m.perni['pelvis'], stacco), 28, (3.0, 7.0), POLVERE, False, (0.08, 0.16), (0.45, 0.75), (0.4, 1.6), 1.0, 0.3)
    q.scia(stacco, colmo + 0.06, 0.12, q.lanterna, AZZURRO, (0.1, 0.16), (0.35, 0.5))
    q.scia(stacco, colmo, 0.2, lambda t: q.dove('pelvis', q.m.perni['pelvis'], t), POLVERE, (0.05, 0.1), (0.25, 0.4), False)
    # In cima la corona divampa.
    for _ in range(26):
        q.sbuffo(colmo, q.candela(colmo), 1, 3.0, AZZURRO, su=1.2, vita=(0.4, 0.8), entro=0.14)
    q.brace(colmo, piomba, 50, AZZURRO)
    # Cade: tre strisce.
    q.scia(piomba, batte, 0.085, q.lanterna, AZZURRO, (0.12, 0.2), (0.3, 0.45))
    q.scia(piomba, batte, 0.11, puntale, AZZURRO, (0.07, 0.12), (0.2, 0.35))
    q.scia(piomba, batte, 0.14, lambda t: q.dove('crown', CANDELE[0], t), AZZURRO, (0.06, 0.1), (0.25, 0.4))
    # Batte: schegge, polvere, e le fiammelle che si aprono ad anello.
    qui = puntale(batte)
    q.anello(batte, qui, 36, (3.0, 9.0), PIETRA, False, (0.07, 0.17), (0.8, 1.0), (3.0, 8.0), 14.0)
    q.anello(batte, qui, 40, (4.0, 9.0), POLVERE, False, (0.12, 0.24), (0.5, 0.9), (0.3, 1.6))
    q.anello(batte, qui, 44, (10.2, 10.8), AZZURRO, True, (0.13, 0.19), (0.9, 1.0), (0.2, 0.5))
    q.anello(batte + 0.03, qui, 28, (9.4, 10.0), AZZURRO[1:2], True, (0.06, 0.1), (0.8, 0.95), (0.9, 1.5))
    q.sbuffo(batte, qui, 22, 7.0, AZZURRO, su=3.0, cade=9.0, vita=(0.4, 0.8))
    torna(q, 2.45)


def editto(q):
    colora(q, VERDE)
    q.brace(0.1, 1.5, 22, VERDE)
    pianta = 17 / FPS
    piede, cima = q.dove('weapon', mosse_re.PUNTALE, pianta), q.lanterna(pianta)
    q.anello(pianta, piede, 12, (1.5, 3.5), POLVERE, False, (0.05, 0.1), (0.3, 0.5))
    # Due nastri salgono attorno al palo.
    for k in range(84):
        f, t = k / 84, pianta + 0.85 * k / 84
        a, largo = math.tau * 3 * f + math.pi * (k % 2), 0.5 - 0.15 * f
        x, y, z = mischia(piede, cima, f)
        q.cubo(t, q.fra(0.45, 0.6), q.fra(0.07, 0.11), (x + largo * math.cos(a), y, z + largo * math.sin(a)), (-1.6 * math.sin(a), 0.9, 1.6 * math.cos(a)), VERDE, True)
    q.sbuffo(1.3, q.lanterna(1.3), 26, 6.0, VERDE, vita=(0.4, 0.8))
    for _ in range(16):
        q.cubo(1.3 + q.fra(0, 0.08), q.fra(0.35, 0.6), q.fra(0.05, 0.08), q.dove('hand_l', q.m.perni['hand_l'], 1.32), (q.fra(-2, 2), q.fra(-0.5, 1.5), q.fra(-8, -4)), VERDE, True)
    torna(q, 1.85)


def buio(q):
    soffio, spento = mosse_re.SOFFIO / FPS, mosse_re.BUIO / FPS
    q.brace(0, soffio - 0.1, 10, AMBRA)
    for _ in range(18):
        x, y, z = q.candela(soffio)
        q.cubo(soffio + q.fra(0, 0.08), q.fra(0.25, 0.5), q.fra(0.04, 0.07), (x, y, z), (q.fra(-1.5, 1.5), q.fra(0, 2), q.fra(-7, -3)), AMBRA, True)
    for c in CANDELE:
        q.fumo(soffio + 0.04, soffio + 0.65, 8, lambda t: q.dove('crown', c, t), 0.7)
    q.sbuffo(spento, q.lanterna(spento), 12, 2.5, AMBRA, vita=(0.2, 0.4))
    q.fumo(spento + 0.02, spento + 0.3, 9, q.lanterna, 0.56)


def riaccende(toni):
    def fa(q):
        luce, fuoco = mosse_re.TORNA_LUCE / FPS, mosse_re.TORNA_FUOCO / FPS
        q.sbuffo(luce, q.lanterna(luce), 26, 5.0, toni, lato=(0.05, 0.09))
        for _ in range(32):
            q.sbuffo(fuoco, q.candela(fuoco), 1, 3.6, toni, su=1.6, vita=(0.35, 0.6))
        q.brace(luce, q.dura - 0.3, 14, toni)
    return fa


def inciampo(q):
    q.sbuffo(0.02, q.lanterna(0.02), 6, 2.0, ROSSO)
    q.sbuffo(0.3, q.lanterna(0.3), 10, 2.2, AMBRA)
    q.anello(7 / FPS, q.dove('foot_l', q.m.perni['foot_l'], 0.1), 12, (1.5, 3.5), POLVERE, False, (0.06, 0.12), (0.35, 0.6))
    q.passi(0.3, 2.0, 8, 2.6)
    for t, quante in ((14 / FPS, 9), (23 / FPS, 5), (32 / FPS, 5), (53 / FPS, 9)):
        for _ in range(quante):
            q.sbuffo(t, q.candela(t), 1, 2.4, AMBRA, cade=3.0, su=1.0)
    q.brace(0.4, q.dura - 0.3, 8, AMBRA)


def muore(q):
    for _ in range(10):
        q.sbuffo(0.05, q.candela(0.05), 1, 3.0, AMBRA, cade=4.0, su=1.0)
    for c in CANDELE:
        q.fumo(0.42, 1.0, 5, lambda t: q.dove('crown', c, t), 0.7)
    # Il corpo a terra a 0,83 s, dai talloni alla testa; il lampione a 0,97.
    for osso in ('thigh_l', 'pelvis', 'torso', 'head'):
        q.anello(25 / FPS, q.dove(osso, q.m.perni[osso], 25 / FPS), 10, (2.0, 4.5), POLVERE, False, (0.08, 0.15), (0.45, 0.75), (0.3, 1.2), 0.8, 0.3)
    cade = 29 / FPS
    q.anello(cade, q.lanterna(cade), 10, (1.5, 3.0), POLVERE, False, (0.06, 0.1), (0.35, 0.6))
    q.sbuffo(cade, q.lanterna(cade), 22, 5.0, AMBRA, su=2.5, cade=8.0, vita=(0.4, 0.8))
    q.brace(1.0, 1.5, 16, AMBRA, ('lanterna',))
    q.fumo(1.3, 2.2, 14, q.lanterna, 0.75)


MOSSE = {'idle': ('idle', fermo), 'walk': ('walk', cammina), 'hit': ('hit', colpito), 'attack_sweep': ('attack_sweep', giravolta), 'attack_vault': ('attack_vault', salto),
         'attack_edict_summon': ('attack_edict', editto), 'blow_out': ('blow_out', buio), 'relight': ('relight', riaccende(AMBRA)), 'relight_sweep': ('relight', riaccende(ROSSO)),
         'relight_vault': ('relight', riaccende(AZZURRO)), 'relight_summon': ('relight', riaccende(VERDE)), 'stumble': ('stumble', inciampo), 'death': ('death', muore)}


# ---- scrivere -----------------------------------------------------------------------------------------------------------------

def numeri(cubo):
    veloce, cade, resta, posto, colore, altro = cubo
    righe = [v for k in range(3) for v in (veloce[k], cade[k], resta[k], posto[k])]
    return ', '.join(f'{round(v, 3) + 0:g}' for v in (*righe, *colore, *altro))


def insieme(q):
    """Quanti se ne vedono al più nello stesso istante."""
    return max(sum(0 <= t / 60 - c[5][0] < c[5][1] for c in q.cubi) for t in range(round(q.dura * 60)))


def tracce(testo, nome, dura):
    """Le ultime due tracce di un'animazione di `Lantern`: quale MultiMesh, e a che istante."""
    comincia = testo.index(f'[sub_resource type="Animation" id="Animation_{nome}"]')
    finisce = testo.index('\n[', comincia)
    corpo = re.split(r'\ntracks/4/', testo[comincia:finisce])[0].rstrip('\n')

    def traccia(k, proprieta, tempi, valori, salta):
        return (f'tracks/{k}/type = "value"\ntracks/{k}/imported = false\ntracks/{k}/enabled = true\ntracks/{k}/path = NodePath("Effects:{proprieta}")\ntracks/{k}/interp = 1\n'
                f'tracks/{k}/loop_wrap = {"false" if k == 5 else "true"}\ntracks/{k}/keys = {{\n"times": PackedFloat32Array({tempi}),\n"transitions": PackedFloat32Array({", ".join("1" for _ in valori)}),\n'
                f'"update": {salta},\n"values": [{", ".join(valori)}]\n}}')
    corpo += '\n' + traccia(4, 'multimesh', '0', [f'ExtResource("cubi_{nome}")'], 1) + '\n' + traccia(5, 'instance_shader_parameters/tempo', f'0, {dura:g}', ['0.0', f'{dura:.3f}'], 0) + '\n'
    return testo[:comincia] + corpo + testo[finisce:]


def scrivi(m, animazioni):
    film = {n: p for n, p, _ in animazioni}
    with open(SCENA, encoding='utf-8') as f:
        testo = f.read()
    os.makedirs(CARTELLA, exist_ok=True)
    for nome, (quale, fa) in MOSSE.items():
        dura = float(re.search(rf'id="Animation_{nome}"\]\nresource_name = "{nome}"\nlength = ([\d.]+)', testo).group(1))
        q = Mossa(m, nome, film[quale], dura)
        fa(q)
        if nome == 'idle':
            # È un ciclo: chi vive a cavallo della fine c'è anche all'inizio.
            q.cubi += [(*c[:5], (c[5][0] - dura, *c[5][1:])) for c in q.cubi if c[5][0] + c[5][1] > dura]
        with open(os.path.join(CARTELLA, f're_{nome}.tres'), 'w', encoding='utf-8', newline='\n') as f:
            f.write('[gd_resource type="MultiMesh" load_steps=2 format=3]\n\n[ext_resource type="BoxMesh" path="res://asset/effetti/cubetto.tres" id="1_cubo"]\n\n[resource]\n'
                    f'transform_format = 1\nuse_colors = true\nuse_custom_data = true\ninstance_count = {len(q.cubi)}\nmesh = ExtResource("1_cubo")\n'
                    f'buffer = PackedFloat32Array({", ".join(numeri(c) for c in q.cubi)})\n')
        testo = tracce(testo, nome, dura)
        print(f'     effetti, {nome}: {len(q.cubi)} cubetti, al più {insieme(q)} insieme')
    with open(SCENA, 'w', encoding='utf-8', newline='\n') as f:
        f.write(testo)
