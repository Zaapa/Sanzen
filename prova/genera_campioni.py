"""Monta coi pezzi amb_* gli edifici di SNZ-109, la piazza campione che li mostra, e le scene della forgia e del camino.

Gli edifici e la piazza sono file .livello (docs/ARCHITETTURA.md §7.5): questo script scrive gioco/livelli/edifici/bottega_fabbro,
bottega_erborista, fucina, laboratorio e casa, e gioco/livelli/prova/piazza_campione. Chi ritocca a mano uno di quei file riporta il ritocco qui, o la
prossima volta si perde.

Un edificio si disegna in metri suoi: la porta è a −Z, l'angolo dei muri è in (0, 0), la cella (i, k) ha il centro in
(i + 0,5, k + 0,5) e si cammina a y = 0. Portici, gronde e camini stanno dove le coordinate sono negative.

    python prova/genera_campioni.py
"""
import math
import os
import random
import re

from genera_arredi import ALZATA

GIOCO = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'gioco')


def n(v):
    return f'{round(v, 4) + 0:g}'


# ---- i .livello -----------------------------------------------------------------------------------------------

# Il simbolo di ogni pezzo che sta nelle celle; girato, prende la prima lettera libera.
SIMBOLI = {'muro_pietra_chiara': 'c', 'muro_intonaco': 'i', 'muro_legno': 'l', 'solaio_legno': 's', 'sentiero': 'v', 'finestra': 'f', 'finestra_alta': 'a', 'tetto': 't', 'tetto_ardesia': 't',
           'tetto_verde': 't', 'tetto_bruno': 't', 'tetto_rosso': 't', 'tetto_viola': 't', 'vetrata': 'x', 'muro_pietra_scura': 'q', 'pavimento_pietra_scura': 'h', 'pilastro_legno': 'p', 'trave': 'r', 'comignolo': 'C', 'terreno_erba': 'e', 'terreno_terra': 'm', 'limite': 'X'}
LIBERE = 'TAFGDEBHILMNOPQRSUVWYZbdhjkoquwyz0123456789'


class Livello:
    """Un file .livello. `lati`: da dove a dove va in pianta, (x0, z0, x1, z1), nelle coordinate di chi disegna."""

    def __init__(self, cartella, nome, tipo, lati, note, testa=()):
        self.cartella, self.nome, self.tipo, self.lati, self.note, self.testa = cartella, nome, tipo, lati, note, testa
        self.celle, self.copie, self.semine, self.edifici, self.marcatori = {}, [], [], [], []
        self.piano = 0  # l'altezza a cui si posa ciò che segue
        self.strati = 0  # quanti strati almeno: servono a un luogo senza celle sopra il terreno

    def cella(self, pezzo, i, y, k, giro=None):
        """Un pezzo in una cella; se è presa, diventa una copia nello stesso posto. Senza `giro` decide il seme del luogo."""
        if (i, y, k) in self.celle:
            self.copia(pezzo, (i + 0.5, y, k + 0.5, giro or 0))
        else:
            self.celle[i, y, k] = (pezzo, None if giro is None else giro % 360)

    def copia(self, pezzo, *posti, coda=''):
        """Pezzi al centimetro: x, y dal piano, z, gradi."""
        self.copie += [(pezzo, x, y + self.piano, z, g % 360, coda) for x, y, z, g in posti]

    def marca(self, voce, i, y, k, coda=''):
        self.marcatori.append(f'{voce} {i - self.lati[0]} {y + 1} {k - self.lati[1]}{coda}')

    def scrivi(self):
        x0, z0, x1, z1 = self.lati
        alto = max(self.strati, max(y for _, y, _ in self.celle) + 2)
        simboli = {}
        for voce in sorted(set(self.celle.values()), key=lambda v: (v[0], v[1] or 0)):
            preso = SIMBOLI[voce[0]]
            simboli[voce] = preso if preso not in simboli.values() else next(c for c in LIBERE if c not in simboli.values() and c not in SIMBOLI.values())
        righe = ['sanzen-livello 1', *('// ' + r for r in self.note), f'nome {self.nome}', f'tipo {self.tipo}', *self.testa, f'dimensioni {x1 - x0} {alto} {z1 - z0}', '', 'legenda']
        righe += [f'{c} {pezzo}' + (f' {giro}' if giro else '') for (pezzo, giro), c in simboli.items()]
        for strato in range(alto):
            griglia = [['.'] * (x1 - x0) for _ in range(z1 - z0)]
            for (i, y, k), voce in self.celle.items():
                assert x0 <= i < x1 and z0 <= k < z1, f'{self.nome}: {voce} in {(i, y, k)} è fuori dalla pianta'
                if y == strato - 1:
                    griglia[k - z0][i - x0] = simboli[voce]
            if any(c != '.' for riga in griglia for c in riga):
                righe += ['', f'strato {strato}', *(''.join(riga) for riga in griglia)]
        if self.semine:
            righe += ['', 'semina', *self.semine]
        if self.edifici:
            righe += ['', 'edifici', *(f'{nome} {x - x0} {z - z0} {gradi}' for nome, x, z, gradi in self.edifici)]
        if self.copie:
            righe += ['', 'copie', *(f'{pezzo} {n(x - x0)} {n(y)} {n(z - z0)} {n(g)}{coda}' for pezzo, x, y, z, g, coda in self.copie)]
        righe += ['', 'marcatori', *self.marcatori]
        with open(os.path.join(GIOCO, 'livelli', self.cartella, self.nome + '.livello'), 'w', encoding='utf-8', newline='\n') as f:
            f.write('\n'.join(righe) + '\n')
        print(f'{self.nome}: {x1 - x0} × {alto} × {z1 - z0} celle, {len(self.celle)} piene, {len(self.copie)} copie')


def posto_finestra(lato_muro, lato, primo):
    """Dove sta una finestra di due celle in un edificio quadrato di `lato_muro` celle: la cella in cui si posa, il giro del
    pezzo, che guarda fuori a −Z, e le due celle di muro di cui prende il posto, da `primo` in su."""
    ultima = lato_muro - 1
    i, k, gradi = {'davanti': (primo, 0, 0), 'dietro': (primo + 1, ultima, 180), 'sinistra': (0, primo + 1, 90), 'destra': (ultima, primo, 270)}[lato]
    return i, k, gradi, [(primo + d, 0 if lato == 'davanti' else ultima) if lato in ('davanti', 'dietro') else (0 if lato == 'sinistra' else ultima, primo + d) for d in (0, 1)]


class Edificio(Livello):
    """Un edificio quadrato di `lato` celle."""

    def __init__(self, nome, lato, lati, note):
        super().__init__('edifici', nome, 'edificio', lati, [*note, 'Lo scrive prova/genera_campioni.py.'])
        self.lato, self.vani = lato, set()

    def finestra(self, lato, primo, y, pezzo='finestra', basso=0.0):
        i, k, giro, occupa = posto_finestra(self.lato, lato, primo)
        self.vani |= {(a, y + d, b) for a, b in occupa for d in (0, 1)}
        self.cella(pezzo, i, y, k, giro)
        self.copia('finestra_vetro', (i + 0.5, y + basso, k + 0.5, giro))

    def porta(self, primo):
        """Il telaio nel vano di due celle, le ante aperte in fuori, e il marcatore."""
        self.copia('porta_telaio', (primo + 0.5, 0, 0.5, 0))
        self.copia('porta_anta', *((primo + 0.5 + cardine / 16, 0, 0.5, 90) for cardine in (-5, 21)))
        self.marca('uscita nord', primo, 0, 0)

    def vetro(self, i, y, k, giro):
        """Una cella di vetrata col suo vetro; l'esterno è a −Z."""
        self.cella('vetrata', i, y, k, giro)
        self.copia('vetrata_vetro', (i + 0.5, y, k + 0.5, giro))

    def lampada(self, x, y, z, catene, luce, pezzo='luce_lampada'):
        """Una lampada appesa, con le catene che servono per arrivare in alto, e la sua luce: forza e portata. In una stanza piccola `luce_camera`, che si spegne a 9 m."""
        self.copia('lampada_soffitto', (x, y, z, 25 * x))
        self.copia('catena', *((x, y + 1.9 + 1.125 * j, z, 0) for j in range(catene)))
        if luce:
            self.copia(pezzo, (x, y, z, 0), coda=f' luce {luce}')

    def muro(self, quale, i, y, k):
        """Una cella di muro, se lì non c'è una finestra."""
        if (i, y, k) not in self.vani:
            self.cella(quale, i, y, k)

    def perimetro(self):
        return [(i, k) for i in range(self.lato) for k in range(self.lato) if i in (0, self.lato - 1) or k in (0, self.lato - 1)]


# Dove si cammina su un soppalco, in metri: la scala ci arriva con 18 gradini. Sotto restano 4,1 m.
SOPPALCO = 18 * ALZATA / 16


def bottega_fabbro():
    """14 × 14 celle, l'interno di 12 × 12 aperto fino al tetto, con la camera su un soppalco sopra l'ingresso: si entra
    sotto, poi la stanza si apre fino alle capriate. Portico, canna fumaria di pietra sul retro, tetto d'ardesia con le capriate a vista."""
    e = Edificio('bottega_fabbro', 14, (-1, -3, 15, 15), ['La bottega del fabbro (SNZ-109), approvata dalla persona: si entra sotto il soppalco, dove dorme.'])
    lato, alto, colmo = 14, 7, 11
    for quale, primo in (('davanti', 2), ('davanti', 10), ('sinistra', 2), ('sinistra', 10), ('destra', 9), ('dietro', 2), ('dietro', 11)):
        e.finestra(quale, primo, 1)
    for quale, primo in (('davanti', 2), ('davanti', 10), ('sinistra', 2), ('sinistra', 6), ('sinistra', 10), ('destra', 6), ('dietro', 2), ('dietro', 8)):
        e.finestra(quale, primo, 5, 'finestra_alta', 0.5)  # il davanzale a 1 m dal soppalco
    for i in range(1, lato - 1):
        for k in range(1, lato - 1):
            # Assi dove si vive e si vende, pietra dove si batte il ferro.
            e.cella('muro_pietra_chiara' if i >= 7 and k >= 6 else 'solaio_legno', i, -1, k)
    for i, k in e.perimetro():
        angolo, vano = i in (0, 13) and k in (0, 13), k == 0 and i in (6, 7)
        e.cella('solaio_legno' if vano else 'muro_pietra_chiara', i, -1, k)
        for y in range(3 if vano else 0, alto):
            palo = angolo or y == 4 or y == 3 and 5 <= i <= 8 and k == 0 or k == 0 and i in (5, 8) or k == 13 and i in (5, 8) or i in (0, 13) and k in (5, 8)
            e.muro('muro_pietra_chiara' if y < 2 or angolo and y < 3 else 'muro_legno' if palo else 'muro_intonaco', i, y, k)
    # Il tetto: quattro falde di 2 m per parte, coi timpani che chiudono fra muro e falda; una falda in più sopra il portico.
    for i in range(-1, lato + 1):
        for j in range(4):
            for k, giro in ((2 * j - 1, 0), (lato - 2 * j, 180)):
                e.cella('tetto_ardesia', i, alto + j, k, giro)
                if i in (0, lato - 1) or j == 0 and 0 <= i < lato:
                    e.copia('timpano_legno', (i + 0.5, alto + j, k + 0.5, giro))
        e.copia('tetto_ardesia_colmo', (i + 0.5, colmo, lato / 2, 0))
    for i in (0, lato - 1):
        for j in range(4):
            for k in range(2 * j + 1, lato - 1 - 2 * j):
                e.cella('muro_legno', i, alto + j, k)
    for i in range(3, 11):
        e.cella('tetto_ardesia', i, 4, -3, 0)
        e.cella('trave', i, 3, -3, 0)
        for k in (-3, -2, -1):
            e.cella('sentiero', i, -1, k)
    for i in (3, 10):
        for y in range(4):
            e.cella('pilastro_legno', i, y, -3, 0)
    # La canna fumaria fuori, sul retro: tre celle larga in basso, una in alto.
    for y in range(colmo):
        for i in (4, 5, 6) if y < 4 else (5,):
            e.cella('muro_pietra_chiara', i, y, lato)
    e.cella('comignolo', 5, colmo, lato, 0)
    # Il soppalco: tutto il muro della porta per cinque celle, meno l'arrivo della scala, che sale lungo il muro sinistro dal
    # fondo verso l'ingresso.
    orlo, cima_scala = 6, 4
    e.copia('soppalco', *((i + 0.5, SOPPALCO - 1, k + 0.5, 90) for i in range(1, 13) for k in range(1, orlo) if i > 2 or k < cima_scala))
    e.copia('ringhiera', *((i + 0.5, SOPPALCO, orlo - 0.1, 0) for i in range(3, 13)), *((3.1, SOPPALCO, k + 0.5, 90) for k in range(cima_scala, orlo)))
    for pezzo in ('scala', 'scala_parapetto'):
        e.copia(pezzo, (1.5, 0, cima_scala + 0.5, 0))
    e.copia('capriata', *((i, alto, lato / 2, 90) for i in (3.5, 7, 10.5)))
    e.porta(6)
    e.copia('insegna_fabbro', (9.8, 1.8, -2.5, 90))
    sotto = SOPPALCO - 6 / 16
    e.copia('colonna', (5.3, 0, orlo - 0.75, 0), (9.7, 0, orlo - 0.75, 0))

    # A sinistra di chi guarda la pianta: la tavola sotto il soppalco, fra due finestre; il deposito nel sottoscala; la cucina in
    # fondo, col banco sotto la finestra e il camino accanto.
    e.copia('camino', (4.5, 0, 12.5, 0))
    e.copia('camino_canna', *((4.5, 5 + 1.375 * i, 12.5, 0) for i in range(2)))
    e.copia('tavolo', (2.6, 0, 2.5, 0))
    e.copia('panca', (2.6, 0, 1.65, 2))
    e.copia('sedia', (2.5, 0, 3.35, 8), (3.7, 0, 3.4, -14))
    e.copia('sgabello', (1.6, 0, 2.5, 12), (5.7, 0, 9.3, 35))
    e.copia('scaffale', (5.4, 0, 1.5, 180))
    e.copia('bancone', *((i + 0.5, 0, 12.5, 0) for i in (1, 2, 3)))
    e.copia('barile', (2.45, 0, 4.75, 25), (2.5, 0, 5.75, 70), (1.5, 0, 5.2, 5), (1.5, 0, 6.2, 40))
    e.copia('sacchi', (1.55, 0, 7.1, 15))
    e.copia('legna', (2.5, 0, 7.0, -90))
    e.copia('pelle', (5.5, 0, 10.6, 0))
    e.copia('pane', (3.0, 0.75, 2.45, 10), (3.4, 0.9375, 12.4, 160))
    e.copia('tazza', (2.45, 0.75, 2.7, 30), (3.75, 0.75, 2.65, 160), (3.5, 0.75, 2.2, 250), (9.95, 0.9375, 3.35, 80), (2.2, 0.9375, 12.3, 200))
    e.copia('candela', (2.4, 0.75, 2.35, 0), (1.6, 0.9375, 12.5, 0))
    e.copia('secchio', (3.5, 0, 11.6, 60), (7.9, 0, 8.7, 25))
    e.copia('tappeto_rosso', (7.5, 0, 2.3, -90))
    # Davanti a destra vende: il bancone, le armi in mostra sui muri, l'armatura.
    e.copia('bancone', *((9.7, 0, 1.5 + i, 90) for i in range(4)))
    e.copia('rastrelliera', (12.5, 0, 4.4, 90))
    e.copia('manichino', (12.4, 0, 7.05, 82), (12.35, 0, 1.75, 130))
    e.copia('scudo', (12.5, 2.6, 4.0, 90), (12.5, 2.5, 5.9, 90), (9.2, 2.5, 1.5, 180))
    e.copia('spada', (9.65, 0.9375, 2.5, 84))
    e.copia('elmo', (9.75, 0.9375, 4.4, 110))
    e.copia('lampada_tavolo', (9.65, 0.9375, 1.4, 10))
    e.copia('arazzo', (12.5, 2.6, 8.1, 90), (11.5, 4.6, 12.5, 0), (7.25, 4.6, 12.5, 0))
    # Dietro a destra lavora, sul pavimento di pietra.
    e.copia('incudine', (8.6, 0, 8.2, -160))
    e.copia('vasca', (12.45, 0, 10.5, 90))
    e.copia('mola', (9.35, 0, 10.3, 4))
    e.copia('botte_lance', (12.5, 0, 8.1, 0))
    e.copia('attrezzi', (12.5, 1.4, 12.5, 90))
    e.copia('lingotti', (9.5, 0, 7.5, 35), (9.75, 0.9375, 3.8, 95))

    # Sul soppalco dorme: si arriva a sinistra, accanto alla finestra; il letto in mezzo, sopra la porta, fra guardaroba e comodino.
    e.piano = SOPPALCO
    e.copia('letto_grande', (7.6, 0, 1.5, 0))
    e.copia('comodino', (9.1, 0, 1.55, 180))
    e.copia('armadio', (5.6, 0, 1.6, 180))
    e.copia('baule', (11.1, 0, 1.6, 180))
    e.copia('specchio', (12.5, 0, 3.2, 75))
    e.copia('sgabello', (1.6, 0, 1.7, 20))
    e.copia('tappeto_blu', (7.6, 0, 4.2, 4))
    e.copia('lampada_tavolo', (9.2, 0.6875, 1.45, 20))
    e.copia('libri', (11.1, 0.75, 1.65, 170))
    e.copia('quadro', (7.6, 1.5, 1.5, 180), (9.2, 1.5, 1.5, 180))
    e.copia('candela', (1.6, 0.5, 1.7, 0))
    e.copia('luce_lampada', (7.5, 2, 3.2, 0), coda=' luce 1.3 6.5')
    e.piano = 0
    e.marca('baule', 11, math.floor(SOPPALCO), 1)
    # Fuori, sotto il portico: legna e barili.
    e.copia('legna', (3.6, 0, -0.55, 0), (4.6, 0, -0.5, 0))
    e.copia('barile', (9.2, 0, -0.6, 12), (10.1, 0, -0.65, 40))
    # Le luci: il fuoco del camino fa ombra, le altre no. Due lampade pendono dalle capriate dove la stanza è alta e fanno una luce
    # sola; una terza sta sotto il soppalco, sull'ingresso: nessuna passa per dove c'è la testa di chi è di sopra.
    e.copia('lampada_soffitto', (10.5, 3.6, 8.8, 12), (7, 3.6, 8.8, 40), (7, sotto - 1.75, 3.2, 20))
    e.copia('catena', *((i, 5.5 + 1.125 * j, 8.8, 0) for i in (7, 10.5) for j in range(3)))
    e.copia('luce_lampada', (8.75, 3.6, 8.8, 0))
    e.copia('luce_lampada', (7.5, 2.7, 3.2, 0), coda=' luce 1.5 6.5')
    e.scrivi()


def bottega_erborista():
    """14 × 14 celle col colmo che va verso il fondo: a sinistra la falda di tegole verdi; a destra, sotto il colmo, un muro dritto con
    una fila di finestre, e da lì in giù la volta di vetro della serra. Davanti una pergola; in fondo a sinistra la camera, dietro
    una tenda."""
    e = Edificio('bottega_erborista', 14, (-1, -3, 15, 15), ["La bottega dell'erborista (SNZ-109): a sinistra si vende, a destra la serra, in fondo a sinistra la camera dietro la tenda."])
    lato, alto, serra = 14, 5, 8
    for quale, primo in (('davanti', 2), ('sinistra', 4), ('sinistra', 10), ('dietro', 4)):
        e.finestra(quale, primo, 1)
    for i in range(1, lato - 1):
        for k in range(1, lato - 1):
            e.cella('sentiero' if i >= serra else 'solaio_legno', i, -1, k)
    for i, k in e.perimetro():
        angolo, vano = i in (0, 13) and k in (0, 13), k == 0 and i in (6, 7)
        e.cella('solaio_legno' if vano else 'muro_pietra_chiara', i, -1, k)
        for y in range(3 if vano else 0, alto):
            if y == 0:
                e.cella('muro_pietra_chiara', i, y, k)
            elif i <= serra:
                palo = angolo or y == 4 or vano or k in (0, 13) and i in (5, serra) or i == 0 and k in (6, 9)
                e.muro('muro_legno' if palo else 'muro_intonaco', i, y, k)
    # Il tetto: quattro falde di 2 m, tutte a sinistra del colmo.
    for k in range(-1, lato + 1):
        for j in range(4):
            e.cella('tetto_verde', 2 * j - 1, alto + j, k, 90)
            if k in (0, lato - 1) or j == 0 and 0 <= k < lato:
                e.copia('timpano_legno', (2 * j - 0.5, alto + j, k + 0.5, 90))
        e.copia('tetto_verde_colmo', (lato / 2, alto + 4, k + 0.5, 90))
    for k in (0, lato - 1):
        for j in range(4):
            for i in range(2 * j + 1, 7 if j else serra + 1):
                e.cella('muro_legno' if i in (5, 6, serra) else 'muro_intonaco', i, alto + j, k)
    # Il muro sotto il colmo: lo regge una trave che va da un frontone all'altro, e le sue finestre danno luce alla bottega.
    for primo in (1, 4, 8, 11):
        e.cella('finestra_alta', 6, alto + 1, primo, 270)
        e.copia('finestra_vetro', (6.5, alto + 1.5, primo + 0.5, 270))
    for k in range(1, lato - 1):
        e.cella('muro_legno', 6, alto, k)
        e.copia('trave', *((6.8, y, k + 0.5, 90) for y in (alto + 2.375, alto + 2.5)))
        if k in (3, 6, 7, 10):
            for y in (alto + 1, alto + 2):
                e.cella('muro_legno', 6, y, k)
    e.copia('mezza_capriata', *((lato / 2, alto, k, 0) for k in (3.5, 7, 10.5)))
    # La serra: quattro campate fra cinque archi, e ai capi due vetrate che seguono la curva. Ciò che ferma sta in serra_corpo.
    for k in (1.75, 5.25, 8.75, 12.25):
        e.copia('serra_volta', (13.5, 0, k, 270))
        e.copia('serra_volta_vetro', (13.5, 0, k, 270))
    e.copia('serra_arco', *((13.5, 0, k, 270) for k in (0.1, 3.5, 7, 10.5, 13.9)))
    for k in (0.1, 13.9):
        e.copia('serra_testa', (13.5, 0, k, 270))
        e.copia('serra_testa_vetro', (13.5, 0, k, 270))
    e.copia('serra_corpo', (13.5, 0, 7, 270))
    e.porta(6)
    # La canna fumaria a sinistra, dietro il camino.
    for y in range(8):
        for k in (6, 7, 8) if y < 3 else (7,):
            e.cella('muro_pietra_chiara', -1, y, k)
    e.cella('comignolo', -1, 8, 7, 0)
    # La pergola sopra l'ingresso, coi vasi ai lati; fiori sotto la finestra, rampicanti sull'intonaco.
    for i in range(4, 10):
        e.copia('trave', (i + 0.5, 2.375, -2.5, 0))
        for k in (-3, -2, -1):
            e.cella('sentiero', i, -1, k)
            e.copia('pergola', (i + 0.5, 3.375, k + 0.5, 180 * ((i + k) % 2)))
    for i in (4, 9):
        for y in range(3):
            e.cella('pilastro_legno', i, y, -3, 0)
    e.copia('fioriera', (2.5, 0.5, -0.5, 0))
    e.copia('edera', (0.8, 0.3, -0.5, 0), (0.9, 2.1, -0.5, 0), (4.7, 1.2, -0.5, 0), (-0.5, 0.4, 2.2, 270), (-0.5, 0.2, 10.2, 270), (-0.5, 2.0, 9.5, 270))
    e.copia('pianta_vaso', (5.2, 0, -0.6, 20), (8.8, 0, -0.6, 60))
    e.copia('cesto', (9.5, 0, -0.75, 15))
    e.copia('insegna_erborista', (8.5, 4.2, -0.5, 0))

    # A sinistra vende: la cassettiera al muro, il bancone davanti, i mazzi a seccare sopra; poi il camino.
    e.copia('speziale', (1.5, 0, 1.7, 270))
    e.copia('bancone', *((4.4, 0, 1.5 + i, 270) for i in range(3)))
    e.copia('mazzi_erbe', (1.3, 2.8, 1.7, 270), (1.3, 3.1, 4.1, 270), (4.0, 4.5, 3.5, 0), (8.4, 4.0, 3.5, 0))
    e.copia('catena', (4.5, 5.5, 3.5, 0), (8.9, 4.95, 3.5, 0))
    e.copia('bilancia', (4.4, 0.9375, 2.2, 100))
    e.copia('mortaio', (4.35, 0.9375, 3.2, 70))
    e.copia('candela', (4.3, 0.9375, 1.35, 0))
    e.copia('tappeto_rosso', (7.4, 0, 3.2, -90))
    e.copia('camino', (1.5, 0, 6.4, 270))
    e.copia('camino_canna', (1.49, 4.55, 6.4, 270))
    e.copia('sgabello', (3.1, 0, 7.4, 30))
    e.copia('pelle', (4.3, 0, 7.0, 80))

    # A destra la serra: semenzai lungo i vetri e in mezzo, con due metri di vialetto; in fondo il tavolo dove si rinvasa.
    # La pianta in fondo sta a un metro dal tavolo: a 75 cm (SNZ-265) lì fra i due si cadeva saltando, e a piedi non se ne usciva.
    e.copia('pianta_alta', (12.2, 0, 1.9, 20), (12.45, 0, 12.2, 70))
    e.copia('semenzaio', (12.5, 0, 4.7, 90), (12.5, 0, 7.0, 90), (9.5, 0, 5.2, 90), (9.5, 0, 7.4, 90))
    e.copia('pianta_vaso', (12.4, 0, 8.2, 10), (12.5, 0, 9.0, 200), (8.6, 0, 12.4, 45))
    e.copia('tavolo', (9.6, 0, 12.5, 0))
    e.copia('mortaio', (10.6, 0.75, 12.5, 190))
    e.copia('cesto', (9.6, 0.75, 12.45, 10))
    e.copia('secchio', (8.5, 0, 11.6, 30))
    e.copia('edera', (12.95, 0.6, 10.4, 90), (7.65, 1.0, 10.2, 270), (7.65, 1.3, 12.1, 270))

    # In fondo a sinistra la camera: due pareti di assi e due tende tirate ai lati.
    e.copia('tramezzo', (1.5, 0, 9, 0), (6.5, 0, 9, 0), *((7, 0, k + 0.5, 90) for k in range(9, 13)))
    e.copia('trave', *((i + 0.5, 3, 9, 0) for i in range(2, 6)))
    e.copia('tenda', (2.5, 0, 9, 0), (5.5, 0, 9, 180))
    e.copia('letto_grande', (2.0, 0, 12.5, 180))
    e.copia('comodino', (3.5, 0, 12.5, 0))
    e.copia('lampada_tavolo', (3.45, 0.6875, 12.6, 20))
    e.copia('libri', (3.6, 0, 11.9, 60))
    e.copia('armadio', (6.35, 0, 12.4, 90))
    e.copia('tappeto_blu', (3.4, 0, 10.4, 2))
    e.copia('quadro', (2.0, 1.9, 12.5, 0))
    # Le luci: il camino fa ombra; due lampade pendono dalle capriate e una dall'arco di mezzo della serra, che resta accesa anche da
    # lontano: attraverso i vetri si vedono le piante. Quella della camera, dietro la tenda, si spegne prima delle altre.
    for i, k, luce, coda in ((5.4, 7, 'luce_lampada', ' luce 1.8 7.5'), (4.2, 10.5, 'luce_camera', '')):
        e.copia('lampada_soffitto', (i, 3.6, k, 25 * i))
        e.copia('catena', (i, 5.5, k, 0))
        e.copia(luce, (i, 3.6, k, 0), coda=coda)
    e.copia('lampada_soffitto', (10.6, 3.6, 7, 265))
    e.copia('luce_serra', (10.6, 3.6, 7, 0))
    e.scrivi()


def fucina():
    """14 × 14 celle di pietra, bassa e larga: la falda davanti scende senza interrompersi fin sopra il portico, che è lungo quanto la
    facciata. La forgia sta nel mezzo, e il suo camino esce dal colmo."""
    e = Edificio('fucina', 14, (-1, -3, 15, 15), ['La Fucina (SNZ-109): la forgia nel mezzo, gli attrezzi attorno, in fondo la branda e la tavola.'])
    lato, alto = 14, 4
    for quale, primo in (('davanti', 2), ('davanti', 10), ('sinistra', 4), ('sinistra', 10), ('destra', 4), ('destra', 9), ('dietro', 2), ('dietro', 10)):
        e.finestra(quale, primo, 1)
    for i in range(1, lato - 1):
        for k in range(1, lato - 1):
            # Assi sotto la branda e sotto la tavola, pietra dove cadono le scintille.
            e.cella('solaio_legno' if k >= 9 and (i <= 4 or i >= 9) else 'pavimento_pietra_scura', i, -1, k)
    for i, k in e.perimetro():
        angolo, vano = i in (0, 13) and k in (0, 13), k == 0 and i in (6, 7)
        e.cella('solaio_legno' if vano else 'muro_pietra_scura', i, -1, k)
        for y in range(3 if vano else 0, alto):
            scura = angolo or y == 0 or y == 3 and 5 <= i <= 8 and k == 0 or k == 0 and i in (5, 8)
            e.muro('muro_pietra_scura' if scura else 'muro_pietra_chiara', i, y, k)
    # Il tetto: quattro falde di 2 m per parte; davanti ce n'è una in più, sul portico, con la stessa pendenza.
    for i in range(-1, lato + 1):
        for j in range(4):
            for k, giro in ((2 * j - 1, 0), (lato - 2 * j, 180)):
                e.cella('tetto_bruno', i, alto + j, k, giro)
                if i in (0, lato - 1) or j == 0 and 0 <= i < lato:
                    e.copia('timpano_legno', (i + 0.5, alto + j, k + 0.5, giro))
        e.cella('tetto_bruno', i, alto - 1, -3, 0)
        if i not in (6, 7):
            e.copia('tetto_bruno_colmo', (i + 0.5, alto + 4, lato / 2, 0))
    for i in (0, lato - 1):
        for j in range(4):
            for k in range(2 * j + 1, lato - 1 - 2 * j):
                e.cella('muro_pietra_chiara' if j < 2 else 'muro_legno', i, alto + j, k)
    for i in range(lato):
        e.cella('trave', i, 2, -3, 0)
        for k in (-3, -2, -1):
            e.cella('sentiero', i, -1, k)
    for i in (0, 4, 9, 13):
        for y in range(3):
            e.cella('pilastro_legno', i, y, -3, 0)
    e.copia('capriata', *((i, alto, lato / 2, 90) for i in (3.3, 10.7)))
    e.porta(6)
    # La forgia: la cappa sale di ferro, e fuori dal colmo continua di pietra.
    e.copia('forgia', (6, 0, 7, 0))
    e.copia('forgia_canna', (6, 5, 7, 0))
    e.copia('camino_grande', (7, 7, 7, 0))
    # SNZ-377: le postazioni a est della forgia, nell'ordine del lavoro e a pochi passi: il mantice, l'incudine (col segno della struttura),
    # il banco sotto la finestra, la vasca e la mola lungo il muro; il passaggio di 2 m resta a ovest.
    e.copia('mantice', (10.1, 0, 7, 180))
    e.copia('crogiolo', (5.0, 0, 9.0, 10))

    # Davanti alla forgia si batte: un'incudine per parte, con la vasca, i ferri e le armi contro i muri.
    e.copia('incudine', (4.5, 0, 4.4, 20), (10.2, 0, 4.4, -20))
    e.copia('lingotti', (4.0, 0, 5.7, 35), (9.4, 0, 9.6, 110))
    e.copia('rastrelliera', (1.5, 0, 1.8, 270), (1.5, 0, 6.9, 270))
    e.copia('banco_lavoro', (11.5, 0, 1.5, 180))
    e.copia('botte_lance', (4.6, 0, 1.5, 0))
    e.copia('manichino', (2.6, 0, 1.55, 190))
    e.copia('legna', (1.5, 0, 4.1, 270), (1.5, 0, 5.1, 270))
    e.copia('scaffale_lingotti', (12.5, 0, 3.5, 90))
    e.copia('vasca', (12.45, 0, 5.8, 90))
    e.copia('carbone', (12.4, 0, 7.4, 80))
    e.copia('mola', (12.15, 0, 8.9, 0))
    e.copia('secchio', (11.6, 0, 6.6, 40), (4.2, 0, 8.4, 10))
    e.copia('attrezzi', (6.2, 1.4, 12.5, 0))
    e.copia('scudo', (1.5, 2.5, 9.1, 270), (12.5, 2.6, 8.0, 90))
    e.copia('spada', (1.5, 1.0, 5.2, 100))

    # In fondo a sinistra la branda di chi guarda il fuoco, a destra la tavola.
    e.copia('branda', (1.55, 0, 12.5, 180))
    e.copia('comodino', (2.6, 0, 12.5, 0))
    e.copia('lampada_tavolo', (2.6, 0.6875, 12.55, 15))
    e.copia('baule', (3.9, 0, 12.5, 0))
    e.copia('libri', (3.9, 0.8, 12.5, 15))
    e.copia('attaccapanni', (1.5, 0.8, 9.9, 270))
    e.copia('pelle', (3.2, 0, 10.8, 10))
    e.copia('tavolo', (10.3, 0, 12.2, 0))
    e.copia('sgabello', (10.4, 0, 11.4, 10), (11.3, 0, 11.35, 40))
    e.copia('pane', (10.5, 0.75, 12.2, 20))
    e.copia('tazza', (10.1, 0.75, 12.0, 30), (11.2, 0.75, 12.0, 200))
    e.copia('candela', (10.9, 0.75, 12.35, 0))
    e.copia('barile', (12.5, 0, 10.5, 20), (12.5, 0, 11.4, 70))
    e.marca('baule', 3, 0, 12)
    e.marca('struttura', 10, 0, 4, ' forge')  # SNZ-27: l'incudine davanti alla forgia apre la Fucina (SNZ-377: quella a est)
    # Sotto il portico ciò che aspetta: il minerale, il carbone, la legna.
    e.copia('carrello', (2.0, 0, -1.5, 12))
    e.copia('legna', (0.6, 0, -0.5, 0), (11.4, 0, -0.5, 0), (12.4, 0, -0.5, 0))
    e.copia('panca', (4.2, 0, -0.55, 0))
    e.copia('barile', (9.3, 0, -0.6, 30), (10.2, 0, -0.55, 75))
    e.copia('insegna_fucina', (12.7, 1.05, -2.5, 90))
    # Le luci: la forgia fa ombra; le due lampade pendono dalle capriate, sulla branda e sulla tavola.
    e.lampada(3.3, 3.6, 10.6, 0, '1.3 6')
    e.lampada(10.7, 3.6, 10.6, 0, '1.3 6')
    e.scrivi()


def laboratorio():
    """14 × 14 celle, il più alto: muri di 8 m, tetto viola a 45° col frontone sulla strada e una vetrata che sale dalla porta al
    colmo. Si entra nella sala alta, con la scala a destra; in fondo si lavora sotto il soppalco, e sopra c'è lo studio."""
    e = Edificio('laboratorio', 14, (-1, -2, 15, 15), ["Il Laboratorio (SNZ-109): la sala col calderone, in fondo i banchi, sul soppalco lo studio dove l'alchimista dorme."])
    lato, alto, colmo = 14, 8, 15
    for quale, primo in (('davanti', 2), ('davanti', 10), ('sinistra', 9), ('destra', 1), ('dietro', 2), ('dietro', 8)):
        e.finestra(quale, primo, 1)
    for quale, primo in (('davanti', 2), ('davanti', 10), ('sinistra', 5), ('sinistra', 10), ('destra', 2), ('destra', 10), ('dietro', 6)):
        e.finestra(quale, primo, 5, 'finestra_alta', 0.5)  # il davanzale a 1 m dal soppalco
    vetrata = {(i, y) for i in (5, 6, 7, 8) for y in range(5, 11)}
    for i in range(1, lato - 1):
        for k in range(1, lato - 1):
            e.cella('muro_pietra_chiara' if i <= 5 and 1 <= k <= 5 else 'solaio_legno', i, -1, k)
    for i, k in e.perimetro():
        angolo, vano = i in (0, 13) and k in (0, 13), k == 0 and i in (6, 7)
        e.cella('solaio_legno' if vano else 'muro_pietra_chiara', i, -1, k)
        for y in range(3 if vano else 0, alto):
            if k == 0 and (i, y) in vetrata:
                e.vetro(i, y, k, 0)
                continue
            palo = angolo or y in (4, 7) or k in (0, 13) and i in (4, 9) or i in (0, 13) and k in (4, 9) or k == 0 and y == 3 and 5 <= i <= 8
            e.muro('muro_pietra_chiara' if y < 1 or angolo and y < 3 else 'muro_legno' if palo else 'muro_intonaco', i, y, k)
    for k in range(-1, lato + 1):
        for j in range(4):
            e.cella('tetto_viola', 2 * j - 1, alto - 1 + 2 * j, k, 90)
            e.cella('tetto_viola', lato - 2 * j, alto - 1 + 2 * j, k, 270)
        e.copia('tetto_viola_colmo', (lato / 2, colmo, k + 0.5, 90))
    e.copia('banderuola', (lato / 2, colmo + 0.25, 0.5, 180))
    for k in (0, lato - 1):
        for j in range(6):
            for i in range(j + 1, lato - 1 - j):
                if (i, alto + j) in vetrata:
                    e.vetro(i, alto + j, k, 0 if k == 0 else 180)
                else:
                    e.cella('muro_legno' if i in (4, 9) or alto + j == 11 else 'muro_intonaco', i, alto + j, k)
    e.porta(6)
    for i in range(5, 9):
        e.cella('sentiero', i, -1, -1)
        e.cella('sentiero', i, -1, -2)
    # La canna fumaria a sinistra, dietro il camino.
    for y in range(11):
        for k in (2, 3, 4) if y < 4 else (3,):
            e.cella('muro_pietra_chiara', -1, y, k)
    e.copia('muro_pietra_chiara', (-0.5, 11, 3.5, 0))
    e.copia('comignolo', (-0.5, 12, 3.5, 0))
    # Le catene che tengono insieme i muri, e reggono le lampade.
    e.copia('trave', *((i + 0.5, 7, k + 0.5, 0) for k in (2, 6) for i in range(1, 13)), *((i + 0.5, 11, 10.5, 0) for i in range(4, 10)))
    # Il soppalco, in fondo: cinque celle, meno l'arrivo della scala, che sale lungo il muro destro dall'ingresso verso il fondo.
    orlo, cima_scala = 8, 10
    e.copia('soppalco', *((i + 0.5, SOPPALCO - 1, k + 0.5, 90) for i in range(1, 13) for k in range(orlo, 13) if i < 11 or k >= cima_scala))
    e.copia('ringhiera', *((i + 0.5, SOPPALCO, orlo + 0.1, 0) for i in range(1, 11)), *((10.9, SOPPALCO, k + 0.5, 90) for k in range(orlo, cima_scala)))
    for pezzo in ('scala', 'scala_parapetto'):
        e.copia(pezzo, (12.5, 0, cima_scala - 0.5, 180))
    e.copia('colonna', (4.3, 0, orlo + 0.75, 0), (8.7, 0, orlo + 0.75, 0))

    # La sala alta: il calderone davanti al camino, le bocce al muro, i vasi sotto le finestre.
    e.copia('camino', (1.5, 0, 2.5, 270))
    e.copia('camino_canna', *((1.49, 4.95 + 1.375 * i, 2.5, 270) for i in range(3)))
    e.copia('sgabello', (3.6, 0, 5.2, 30))
    e.copia('secchio', (5.4, 0, 4.7, 60))
    e.copia('scaffale_pozioni', (1.5, 0, 5.9, 270))
    e.copia('pianta_vaso', (1.6, 0, 1.5, 20), (4.9, 0, 1.5, 70))
    e.copia('cesto', (3.3, 0, 1.4, 10))
    e.copia('banco_alchimia', (11.0, 0, 1.5, 180))
    e.copia('ampolle', (10.8, 0.9375, 1.45, 190))
    e.copia('bilancia', (9.9, 0.9375, 1.4, 170))
    e.copia('pianta_alta', (12.45, 0, 1.55, 40))
    e.copia('tappeto_viola', (7, 0, 3.0, -90))
    # Nel sottoscala, le provviste.
    e.copia('barile', (12.4, 0, 9.4, 20), (11.6, 0, 9.5, 60))
    e.copia('sacchi', (12.4, 0, 8.4, 80))

    # Sotto il soppalco si lavora: i banchi lungo il fondo, la tavola fra le colonne.
    e.copia('banco_alchimia', (1.5, 0, 12.5, 0))
    e.copia('ampolle', (1.6, 0.9375, 12.5, 10))
    # SNZ-377: le postazioni in fila lungo il fondo, nell'ordine del lavoro: il mortaio sul banco, il calderone, l'alambicco.
    e.copia('mortaio', (2.3, 0.9375, 12.3, 40))
    e.copia('calderone', (4.0, 0, 12.3, 15))
    e.marca('struttura', 4, 0, 10, ' laboratory')  # SNZ-28: davanti al calderone si apre il Laboratorio
    e.copia('alambicco', (5.2, 0, 12.45, 0))
    e.copia('speziale', (7.2, 0, 12.5, 0))
    e.copia('scaffale_pozioni', (10.8, 0, 12.5, 0))
    e.copia('semenzaio', (1.5, 0, 9.3, 270))
    e.copia('mazzi_erbe', (1.3, 2.8, 11.6, 270), (1.4, 3.0, 8.6, 270))
    e.copia('tavolo', (6.1, 0, 9.3, 0))
    e.copia('ampolle', (6.0, 0.75, 9.3, 5))
    e.copia('libri', (7.1, 0.75, 9.25, 60))
    e.copia('sgabello', (5.4, 0, 9.4, 20), (7.9, 0, 9.2, 50))

    # Lo studio sul soppalco: i libri lungo il fondo, la scrivania sotto la finestra, il letto nell'angolo che guarda la sala.
    e.piano = SOPPALCO
    e.copia('libreria', (1.5, 0, 12.5, 0), (3.5, 0, 12.5, 0), (8.6, 0, 12.5, 0))
    e.copia('tavolo', (6.5, 0, 12.4, 0))
    e.copia('sedia', (7.0, 0, 11.65, 170))
    e.copia('lampada_tavolo', (6.2, 0.75, 12.45, 20))
    e.copia('libri', (7.6, 0.75, 12.4, 15), (3.5, 0, 9.7, 40))
    e.copia('astrolabio', (12.45, 0, 12.5, 25))
    e.copia('letto_grande', (1.5, 0, 9.2, 90))
    e.copia('comodino', (1.5, 0, 10.6, 270))
    e.copia('candela', (1.5, 0.6875, 10.6, 0))
    e.copia('leggio', (8.8, 0, 8.7, 180))
    e.copia('tappeto_viola', (5.6, 0, 10.1, 3))
    e.copia('carta_stelle', (1.5, 1.7, 8.7, 270), (12.5, 1.6, 12.0, 90))
    e.lampada(7, 3.6, 10.5, 2, '1.4 7')
    e.piano = 0
    # Fuori: l'insegna e due vasi ai lati della porta.
    e.copia('insegna_laboratorio', (9.5, 2.6, -0.5, 0))
    e.copia('pianta_vaso', (5.2, 0, -0.6, 10), (8.8, 0, -0.6, 80))
    e.copia('fioriera', (2.5, 0.5, -0.5, 0), (10.5, 0.5, -0.5, 0))
    # Le luci: il camino fa ombra, il calderone fa luce verde; la lampada della sala non ne ha una sua. La luce verde sta fra il mortaio e il
    # calderone (SNZ-408): sopra il calderone, nella piazza campione da un punto se ne vedevano 9 accese, una più delle 8 (§7.6).
    e.lampada(7, 3.6, 2.5, 2, '')
    e.copia('luce_verde', (2.5, 1.35, 12.3, 0))
    e.lampada(6.2, SOPPALCO - 6 / 16 - 1.75, 11.0, 0, '1.5 6.5', 'luce_camera')
    e.scrivi()


def casa():
    """14 × 14 celle: la gronda bassa e il tetto rosso a 45°, alto quanto i muri due volte. Dentro il soffitto è di assi, a 4 m: il camino e
    la tavola davanti, in fondo la camera dietro una tenda e l'angolo dei più piccoli."""
    e = Edificio('casa', 14, (-1, -2, 15, 15), ['La casa (SNZ-109): davanti il camino e la tavola apparecchiata, in fondo la camera dietro la tenda.'])
    lato, alto, colmo = 14, 5, 12
    for quale, primo in (('davanti', 2), ('davanti', 10), ('sinistra', 10), ('destra', 2), ('destra', 10), ('dietro', 2), ('dietro', 9)):
        e.finestra(quale, primo, 1)
    for i in range(1, lato - 1):
        for k in range(1, lato - 1):
            e.cella('solaio_legno', i, -1, k)
            e.cella('solaio_legno', i, 4, k)
    for i, k in e.perimetro():
        angolo, vano = i in (0, 13) and k in (0, 13), k == 0 and i in (6, 7)
        e.cella('solaio_legno' if vano else 'muro_pietra_chiara', i, -1, k)
        for y in range(3 if vano else 0, alto):
            palo = angolo or y >= 3 or k in (0, 13) and i in (5, 8) or i in (0, 13) and k in (6, 9)
            e.muro('muro_pietra_chiara' if y == 0 else 'muro_legno' if palo else 'muro_intonaco', i, y, k)
    for i in range(-1, lato + 1):
        for j in range(4):
            for k, giro in ((2 * j - 1, 0), (lato - 2 * j, 180)):
                e.cella('tetto_rosso', i, alto - 1 + 2 * j, k, giro)
        e.copia('tetto_colmo', (i + 0.5, colmo, lato / 2, 0))
    for i, giro in ((0, 90), (lato - 1, 270)):
        for j in range(6):
            for k in range(j + 1, lato - 1 - j):
                if j in (2, 3) and k in (6, 7):
                    e.vetro(i, alto + j, k, giro)  # la finestra del sottotetto
                else:
                    e.cella('muro_legno' if k in (5, 8) and j < 4 or j == 4 else 'muro_intonaco', i, alto + j, k)
    e.porta(6)
    # La canna fumaria a sinistra, dietro il camino.
    for y in range(11):
        for k in (2, 3, 4) if y < 3 else (3,):
            e.cella('muro_pietra_chiara', -1, y, k)
    e.copia('comignolo', (-0.5, 11, 3.5, 0))
    e.copia('trave', *((i + 0.5, 3, k + 0.5, 0) for k in (2, 5) for i in range(1, 13)))

    # Davanti a sinistra il camino, con le sedie vicine e il mantello accanto alla porta.
    e.copia('camino', (1.5, 0, 2.5, 270))
    e.copia('pelle', (3.5, 0, 3.4, 85))
    e.copia('sedia', (4.6, 0, 2.6, 110), (4.6, 0, 4.4, 70))
    e.copia('legna', (1.5, 0, 5.6, 270))
    e.copia('quadro', (1.5, 1.9, 7.0, 270))
    e.copia('attaccapanni', (5.3, 0.75, 1.5, 180))
    e.copia('cesto', (3.0, 0, 1.45, 20))
    # Davanti a destra la tavola per quattro, e la cucina lungo il muro.
    e.copia('tappeto_rosso', (9.5, 0, 2.7, 0))
    e.copia('tavolo', (10.0, 0, 3.2, 0))
    e.copia('tavola_apparecchiata', (10.0, 0.75, 3.2, 0))
    e.copia('panca', (10.0, 0, 2.3, 0), (10.0, 0, 4.15, 0))
    e.copia('sedia', (12.05, 0, 3.2, 95))
    e.copia('credenza', (12.5, 0, 6.9, 90))
    e.copia('bancone', (12.5, 0, 7.9, 90))
    e.copia('pane', (12.5, 0.9375, 7.7, 30))
    e.copia('pentole', (12.5, 1.5, 8.6, 90))
    e.copia('sacchi', (12.45, 0, 4.9, 80))

    # In fondo a destra la camera: pareti di assi, e una tenda tirata ai lati.
    e.copia('tramezzo', *((i + 0.5, 0, 9, 0) for i in (5, 6, 11, 12)), *((5, 0, k + 0.5, 90) for k in range(9, 13)))
    e.copia('trave', *((i + 0.5, 3, 9, 0) for i in range(7, 11)))
    e.copia('tenda', (7.5, 0, 9, 0), (10.5, 0, 9, 180))
    e.copia('letto_grande', (6.2, 0, 12.5, 180))
    e.copia('comodino', (7.7, 0, 12.5, 0))
    e.copia('lampada_tavolo', (7.7, 0.6875, 12.55, 20))
    e.copia('baule', (9.9, 0, 12.5, 0))
    e.copia('armadio', (12.5, 0, 12.4, 90))
    e.copia('specchio', (11.6, 0, 12.45, 10))
    e.copia('tappeto_blu', (8.5, 0, 10.2, 0))
    e.copia('quadro', (6.2, 1.9, 12.5, 0))
    e.marca('baule', 9, 0, 12)
    # In fondo a sinistra il letto piccolo, i libri e lo scaffale della dispensa.
    e.copia('letto', (1.55, 0, 12.45, 180))
    e.copia('libreria', (1.5, 0, 8.4, 270))
    e.copia('scaffale', (4.35, 0, 11.4, 90))
    e.copia('sgabello', (2.6, 0, 12.4, 20))
    e.copia('candela', (2.6, 0.5, 12.4, 0))
    e.copia('tappeto_blu', (2.6, 0, 9.4, 270))
    e.copia('barile', (4.4, 0, 12.5, 30))
    e.copia('libri', (2.2, 0, 10.8, 70))
    # Fuori: fiori sotto le finestre, la panca, il rampicante accanto al camino.
    e.copia('fioriera', (2.5, 0.5, -0.5, 0), (10.5, 0.5, -0.5, 0), (14.5, 0.5, 3.5, 270), (14.5, 0.5, 11.5, 270))
    e.copia('panca', (10.1, 0, -1.4, 0))
    e.copia('pianta_vaso', (5.3, 0, -0.6, 30), (8.9, 0, -0.65, 75))
    e.copia('edera', (0.8, 0.3, -0.5, 0), (13.2, 0.2, -0.5, 0), (-0.5, 0.3, 6.5, 270), (-0.5, 1.4, 7.4, 270), (14.5, 0.3, 7.5, 90))
    e.copia('legna', (-0.5, 0, 9.2, 90), (-0.5, 0, 10.2, 90))
    e.copia('barile', (-0.45, 0, 1.3, 15))
    e.copia('insegna_casa', (9.3, 1.0, -0.5, 0))
    # Le luci: il camino fa ombra; una torcia di fronte a chi entra e tre lampade sotto le travi.
    e.copia('torcia', (6, 1.5, 8.375, 0))
    e.lampada(10.5, 2.4, 3.2, 0, '1.5 6.5')
    e.lampada(9.0, 2.4, 11.0, 0, '1.2 5.5', 'luce_camera')
    e.lampada(3.0, 2.4, 10.0, 0, '1.1 5.5', 'luce_camera')
    e.scrivi()


# ---- la piazza ------------------------------------------------------------------------------------------------

def dentro_piazza(x, z):
    """La pianta della piazza: i lotti ai due lati, due radure in fondo, e la casa di fronte a chi arriva dal campo."""
    return 0 <= x < 56 and 0 <= z < 40 or 8 <= x < 48 and 40 <= z < 51 or 16 <= x < 40 and 51 <= z < 58


def piazza():
    """Gli edifici e i pezzi di città, regione e distruttibili visti dal vero, in fondo al sentiero del campo campione. Non è il
    campo base: quello è T-024."""
    s = Livello('prova', 'piazza_campione', 'campo_base', (0, 0, 56, 58), ['La piazza campione (SNZ-6, SNZ-109), a sud di campo_campione: le due botteghe, la Fucina, il Laboratorio e la',
                'casa, in cui si entra; un lotto vuoto, il portale e i nodi.', 'La scrive prova/genera_campioni.py.'], ('ambiente aperto autunno', 'seme 109'))
    r = random.Random(62)
    vie = [((28, 0), (28, 38), 2.6), ((20, 11), (28, 11), 1.8), ((36, 11), (28, 11), 1.8), ((20, 29), (28, 29), 1.8), ((37, 29), (28, 29), 1.8), ((28, 36), (28, 41), 1.4), ((16, 45), (26, 36), 1.3)]

    def lontano(x, z):
        """Quanto manca al selciato."""
        def tratto(a, b):
            lungo = (b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2
            t = min(1, max(0, ((x - a[0]) * (b[0] - a[0]) + (z - a[1]) * (b[1] - a[1])) / lungo))
            return math.hypot(x - a[0] - t * (b[0] - a[0]), z - a[1] - t * (b[1] - a[1]))
        return min([math.hypot(x - 28, (z - 20) / 1.5) - 7] + [tratto(a, b) - largo for a, b, largo in vie])
    celle = [(i, k) for k in range(58) for i in range(56) if dentro_piazza(i, k)]
    lotti = [(38, 42, 46, 49)]
    for i, k in celle:
        d = lontano(i + 0.5, k + 0.5) + r.uniform(-0.35, 0.35)
        lotto = any(x0 <= i < x1 and z0 <= k < z1 for x0, z0, x1, z1 in lotti)
        s.cella('sentiero' if d < 0 else 'terreno_terra' if d < 1 and r.random() < 0.75 or lotto and r.random() < 0.85 else 'terreno_erba', i, -1, k)
    s.edifici = [('bottega_fabbro', 2, 3, 270), ('bottega_erborista', 36, 3, 90), ('fucina', 2, 21, 270), ('laboratorio', 37, 21, 90), ('casa', 20, 40, 0)]
    # Il bordo: la palizzata attorno, aperta a nord per la larghezza del campo, dove il suo bosco fa da sfondo.
    for i, k in celle:
        for a, b, x, z, g in ((0, -1, 0.5, 0.4, 180), (0, 1, 0.5, 0.6, 0), (-1, 0, 0.4, 0.5, 270), (1, 0, 0.6, 0.5, 90)):
            if not dentro_piazza(i + a, k + b) and not (k == 0 and b == -1 and 13 <= i < 43):
                s.copia('palizzata', (i + x, 0, k + z, g))
    s.copia('palizzata', *((x, 0, z, 45 if x < 28 else 135) for x, z in ((8.1, 39.9), (47.9, 39.9), (16.1, 50.9), (39.9, 50.9))))
    for i in range(13, 43):
        if not 25 <= i < 31:
            s.cella('limite', i, 0, 0)
    s.marca('uscita nord', 13, 0, 0, ' larga 30  // tutto il lato: il campo finisce lì')
    s.marca('portale', 15, 0, 45)

    s.copia('lotto_vuoto', (42, 0, 45.5, 90))
    s.copia('portale', (13, 0, 45.5, 270))
    # Una torcia accoglie chi arriva dal campo e una sta in fondo alla piazza: tutte e due nel mezzo, con le luci di due edifici
    # vicini, facevano più delle 8 accese di ARCHITETTURA §7.6.
    s.copia('torcia_palo', (24.6, 0, 3, 0), (32.4, 0, 24.5, 90))
    # Un passaggio basso, 1,6 m, accanto alla casa e fuori dalle vie: per provare ad accovacciarsi (SNZ-112).
    s.copia('stipite_pietra_scura', *((x, 0, z, 0) for x in (36.27, 39.73) for z in (40.5, 41.5)), coda=' scala 0.5333')
    s.copia('architrave_pietra_scura', (36.5, 1.6, 40.5, 0), (36.5, 1.6, 41.5, 0))
    s.copia('barile', (21.6, 0, 6.4, 12), (21.5, 0, 7.35, 352), (34.4, 0, 33.4, 40))
    s.copia('barile_rotto', (22.4, 0, 33.6, 25))
    s.copia('vaso', (33.9, 0, 6.3, 5), (22.6, 0, 38.9, 40))
    s.copia('vaso_rotto', (33.4, 0, 39.1, 15))
    s.copia('cassa', (22.3, 0, 37.2, 12))
    s.copia('nodo_minerale', (12.2, 0, 48.6, 130), (38.2, 0, 47.6, 250), (7, 0, 38.3, 20))
    s.copia('nodo_erba', (20.6, 0, 3.4, 0), (35.2, 0, 22.4, 50), (18.6, 0, 47.4, 20), (45.6, 0, 41.4, 80))
    s.copia('roccia', (10.4, 0, 41.9, 60), (50.4, 0, 38.2, 200), (21.2, 0, 20.2, 100))
    alberi = [(4.2, 1.7), (9.6, 1.8), (17.6, 1.6), (21.8, 1.8), (34.6, 1.7), (38.6, 1.6), (47, 1.8), (52.6, 1.6), (3.4, 38.6), (14.6, 38.8), (41.6, 38.7), (53.4, 38.6),
              (10, 49), (46, 48.8), (39.4, 49.2), (17.8, 54.6), (38.2, 54.8)]
    for i, (x, z) in enumerate(alberi):
        s.copia(('albero_arancio', 'albero_ocra', 'albero_rosso')[i % 3], (x, 0, z, 90 * r.randint(0, 3) + r.randint(-12, 12)), coda=f' scala {n(r.uniform(0.85, 1.1))}')
    s.semine = ['erba_alta 0.5 su terreno_erba', 'foglie_a_terra 0.13 su terreno_erba terreno_terra sentiero', 'ciottoli 0.12 su terreno_terra',
                'fiore_viola 0.015 su terreno_erba', 'fiore_bianco 0.015 su terreno_erba', 'fiore_rosso 0.015 su terreno_erba']
    s.scrivi()


# ---- le scene d'aspetto ---------------------------------------------------------------------------------------

# Gli scatti al secondo del fuoco stanno in un posto solo, nello shader della fiamma.
with open(os.path.join(GIOCO, 'asset', 'materiali', 'fiamma.tres'), encoding='utf-8') as f:
    SCATTI = float(re.search(r'const float SCATTI = ([0-9.]+);', f.read())[1])

# Un fuoco d'interno si spegne da lontano: oltre 16 m non costa niente. Le lampade scritte nei .livello le spegne LevelPlace, a 14.
DA_VICINO = ['distance_fade_enabled = true', 'distance_fade_begin = 12.0', 'distance_fade_shadow = 12.0', 'distance_fade_length = 4.0']


class Scena:
    """Una scena di scenes/visual: il modello, e il fuoco delle torce con la sua luce."""

    def __init__(self, nome, modello):
        self.modello, self.nome, self.risorse, self.sotto, self.nodi = modello, nome, {}, [], []

    def ext(self, tipo, percorso):
        if percorso not in self.risorse:
            self.risorse[percorso] = (tipo, f'{len(self.risorse) + 1}_{os.path.splitext(os.path.basename(percorso))[0]}')
        return f'ExtResource("{self.risorse[percorso][1]}")'

    def sub(self, tipo, nome, righe):
        self.sotto.append(f'[sub_resource type="{tipo}" id="{nome}"]\n' + '\n'.join(righe))
        return f'SubResource("{nome}")'

    def nodo(self, nome, tipo, righe=(), padre='.', istanza=None):
        testa = f'[node name="{nome}"' + (f' type="{tipo}"' if tipo else '') + (f' parent="{padre}"' if padre else '') + (f' instance={istanza}' if istanza else '') + ']'
        self.nodi.append('\n'.join([testa, *righe]))

    def posa(self, x, y, z, gradi=0.0, scala=1.0):
        c, s = math.cos(math.radians(gradi)) * scala, math.sin(math.radians(gradi)) * scala
        return 'transform = Transform3D(' + ', '.join(n(v) for v in (c, 0, s, 0, scala, 0, -s, 0, c, x, y, z)) + ')'

    def fuoco(self, nome, x, y, z, gradi, scala):
        self.nodo(nome, None, [self.posa(x, y, z, gradi, scala)], istanza=self.ext('PackedScene', 'res://scenes/visual/amb_fuoco.tscn'))

    def fiammella(self, torcia, x, y, z, energia, raggio, interno=False):
        """La luce calda di un fuoco, che trema: la muove un'animazione della scena. La stessa animazione dà il vigore alla
        fiamma, così si alzano insieme. Quella di un interno fa ombra."""
        nome = torcia + 'Light'
        # Il passo è quello della fiamma; ogni torcia ha la sua sequenza, e torna al valore da cui parte.
        r = random.Random(torcia)
        tempi = [i / SCATTI for i in range(17)]
        valori = [1.0] + [round(r.uniform(0.94, 1.05), 3) for _ in tempi[2:]] + [1.0]
        anima = self.sub('Animation', f'Animation_{nome}', [
            'resource_name = "flicker"', f'length = {n(tempi[-1])}', 'loop_mode = 1', 'tracks/0/type = "value"', 'tracks/0/imported = false', 'tracks/0/enabled = true',
            'tracks/0/path = NodePath(".:light_energy")', 'tracks/0/interp = 1', 'tracks/0/loop_wrap = true',
            'tracks/0/keys = {\n"times": PackedFloat32Array(' + ', '.join(map(n, tempi)) + '),\n"transitions": PackedFloat32Array(' + ', '.join('1' for _ in tempi)
            + '),\n"update": 0,\n"values": [' + ', '.join(str(round(v * energia, 3)) for v in valori) + ']\n}',
            'tracks/1/type = "value"', 'tracks/1/imported = false', 'tracks/1/enabled = true',
            f'tracks/1/path = NodePath("../{torcia}/Mesh:instance_shader_parameters/vigore")', 'tracks/1/interp = 1', 'tracks/1/loop_wrap = true',
            'tracks/1/keys = {\n"times": PackedFloat32Array(' + ', '.join(map(n, tempi)) + '),\n"transitions": PackedFloat32Array(' + ', '.join('1' for _ in tempi)
            + '),\n"update": 0,\n"values": [' + ', '.join(str(float(v)) for v in valori) + ']\n}'])
        raccolta = self.sub('AnimationLibrary', f'AnimationLibrary_{nome}', [f'_data = {{\n&"flicker": {anima}\n}}'])
        self.nodo(nome, 'OmniLight3D', [self.posa(x, y, z), 'light_color = Color(1, 0.66, 0.36, 1)', f'light_energy = {n(energia)}',
                                        *(['shadow_enabled = true', 'shadow_bias = 0.05'] if interno else []), f'omni_range = {n(raggio)}', 'omni_attenuation = 1.2', *(DA_VICINO if interno else [])])
        self.nodo('Flicker', 'AnimationPlayer', [f'libraries = {{\n&"": {raccolta}\n}}', 'autoplay = "flicker"'], padre=nome)

    def scrivi(self):
        radice = f'instance={self.ext("PackedScene", f"res://asset/modelli/{self.modello}.bbmodel")}'
        testa = f'[gd_scene load_steps={len(self.risorse) + len(self.sotto) + 1} format=3]\n\n'
        risorse = ''.join(f'[ext_resource type="{t}" path="{p}" id="{i}"]\n' for p, (t, i) in self.risorse.items())
        testo = testa + risorse + '\n' + '\n\n'.join(self.sotto) + f'\n\n[node name="{self.nome}" {radice}]\n\n' + '\n\n'.join(self.nodi) + '\n'
        with open(os.path.join(GIOCO, 'scenes', 'visual', f'{self.modello}.tscn'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(testo)


def forgia():
    """Il fuoco della Fucina, la sola luce di quell'interno che fa ombra."""
    s = Scena('Forge', 'amb_forgia')
    s.fuoco('Fire', 1.0, 0.95, -0.1, 0, 2.2)
    s.fuoco('FireSmall', 0.3, 0.97, 0.2, 90, 1.4)
    s.fuoco('FireLow', 1.75, 0.97, -0.35, 200, 1.2)
    s.fiammella('Fire', 1.0, 1.75, -0.1, 3.0, 10, True)
    s.scrivi()


def camino():
    """Il camino, la sola luce dell'interno che fa ombra."""
    s = Scena('Hearth', 'amb_camino')
    s.fuoco('Fire', 1.0, 0.36, -0.1, 0, 1.6)
    s.fuoco('FireSmall', 1.4, 0.3, 0.05, 90, 1.0)
    s.fiammella('Fire', 1.0, 1.0, -0.75, 2.6, 9, True)
    s.scrivi()


if __name__ == '__main__':
    forgia()
    camino()
    bottega_fabbro()
    bottega_erborista()
    fucina()
    laboratorio()
    casa()
    piazza()
